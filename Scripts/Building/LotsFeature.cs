// The building lots of the world (WorldLayout.Lots): creates a LotNode for each (and for the plots the player marks out
// later, PlotsFeature), gives the village its starting houses on a new game, saves / loads what is built, owns build
// mode (BuildController) and the MCP building tools.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Building
{
    [GameFeature("lots", 100)]
    public sealed partial class LotsFeature : Node3D, IGameFeature, IMcpState
    {
        public readonly List<LotNode> Lots = new();
        public BuildController Build { get; private set; }
        /// <summary>Who else is building on a lot right now (multiplayer: Net/NetFeature), or null.</summary>
        public Func<LotNode, string> BusyWith;
        GameWorld world;

        public LotNode Find(string id) => Lots.FirstOrDefault(l => string.Equals(l.Site.Id, id, StringComparison.OrdinalIgnoreCase));

        public void Init(GameWorld w)
        {
            world = w;
            foreach (var site in WorldLayout.Lots) AddLot(site, rebuild: false);
            Build = new BuildController { Name = "BuildController" };
            AddChild(Build);
            // (started here rather than in Prepare: the features before this one build on all the cores themselves)
            StartPrepared();
        }

        /// <summary>Puts a lot in the world (its pad height in HF.LotHeight), empty.</summary>
        public LotNode AddLot(LotSite site, bool rebuild = true)
        {
            var lot = new LotNode();
            AddChild(lot);
            lot.Setup(site, world.HF.LotHeight[site.Id]);
            if (rebuild) lot.Rebuild();
            Lots.Add(lot);
            world.Interactables.Add(lot);
            return lot;
        }

        /// <summary>Takes a lot (a player's plot) out of the world again.</summary>
        public void RemoveLot(LotNode lot)
        {
            if (Build.Lot == lot) Build.Exit(save: false);
            Build.Forget(lot.Site.Id);
            Lots.Remove(lot);
            world.Interactables.Remove(lot);
            lot.QueueFree();
        }

        // ---- building every lot at once (a new game, a loaded one)

        /// <summary>A lot's model and its meshes' data, worked out on a worker thread (Failed: making the model threw).</summary>
        sealed record Job(LotModel Model, Exception Failed, (BuildingMeshes, Exception) Built);

        /// <summary>What StartPrepared started for the lots of these sites: a new game's houses, or the save's (Saved: its lots).</summary>
        Task<Job>[] prepared;
        LotSite[] preparedSites;
        Task<JsonNode> preparedSave;
        bool preparedNew;

        /// <summary>Starts working out the lots' models and meshes on worker threads (at Init): a new game's (nothing to load),
        /// or with --continue the save's, so that NewGame / Load find them ready.</summary>
        void StartPrepared()
        {
            if (Net.Dedicated.Active || Args.Get("join") is { Length: > 0 }) return;
            var sites = WorldLayout.Lots.ToArray();
            if (Args.Has("continue") && SaveSystem.Exists)
            {
                if (SaveSystem.InMemory) return;
                string path = SaveSystem.Path;
                var save = Task.Run(() =>
                {
                    try { return JsonNode.Parse(System.IO.File.ReadAllText(path))?["features"]?["lots"]; }
                    catch { return null; }
                });
                preparedSites = sites;
                prepared = Start(sites, i =>
                {
                    var data = save.Result;
                    if (data == null) throw new InvalidOperationException("no lots in the save");
                    return SavedModel(sites[i], data, i);
                });
                preparedSave = save;
                preparedNew = false;
                return;
            }
            preparedSites = sites;
            prepared = Start(sites, NewModels(sites));
            preparedNew = true;
        }

        /// <summary>The jobs StartPrepared started, when they are for these lots and this kind of start (else null); once.</summary>
        Task<Job>[] TakePrepared(bool isNew, JsonNode data)
        {
            var jobs = prepared; var sites = preparedSites;
            prepared = null; preparedSites = null;
            if (jobs == null || isNew != preparedNew || sites.Length != Lots.Count) return null;
            for (int i = 0; i < sites.Length; i++) if (Lots[i].Site != sites[i]) return null;
            if (!isNew)
            {
                // (the save's lots, as read by StartPrepared: the same as what is loaded now?)
                Task.WaitAll(jobs);
                var saved = preparedSave?.Result;
                preparedSave = null;
                if (saved == null || data == null || !JsonNode.DeepEquals(saved, data)) return null;
                if (jobs.Any(j => j.Result.Failed != null)) return null;
            }
            return jobs;
        }

        static Func<int, LotModel> NewModels(LotSite[] sites)
        {
            // every lot's ready-made house from its own seed (in the lots' order, as one after another)
            var seeds = new int[sites.Length];
            int seed = 1;
            for (int i = 0; i < sites.Length; i++) if (sites[i].Template != null) seeds[i] = seed++;
            return i =>
            {
                var m = new LotModel(sites[i].Width, sites[i].Depth);
                if (sites[i].Template != null) Templates.Apply(m, sites[i].Template, seeds[i]);
                return m;
            };
        }

        public void NewGame()
        {
            var sites = Lots.Select(l => l.Site).ToArray();
            RebuildAll("new game", TakePrepared(true, null) ?? Start(sites, NewModels(sites)));
        }

        /// <summary>The model of the i-th lot in a save's lots (it throws on bad data: Load says so).</summary>
        static LotModel SavedModel(LotSite site, JsonNode data, int i)
        {
            if (data?[site.Id] is JsonObject lo) return LotModel.FromJson(lo);
            // a lot the save does not know (a town that came after it was written): its ready-made house
            var m = new LotModel(site.Width, site.Depth);
            if (site.Template != null) Templates.Apply(m, site.Template, i + 2);
            return m;
        }

        /// <summary>Starts working out the lots' models (model(i)) and their meshes, each lot's on a worker thread of its own
        /// (the mesher shares nothing but the materials, made beforehand).</summary>
        static Task<Job>[] Start(LotSite[] sites, Func<int, LotModel> model)
        {
            Mat.Warm();
            // (the static tables are set up here, not by two workers at once)
            foreach (var t in new[] { typeof(Templates), typeof(Furnisher), typeof(RandomBuilding), typeof(BuildingMesher), typeof(PropMeshes), typeof(PropInfos),
                typeof(Seating), typeof(Styles), typeof(HomeNav), typeof(Palette), typeof(MeshBuilder), typeof(Faceted) })
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(t.TypeHandle);
            var snowy = sites.Select(s => WorldLayout.Snowy(s.Center)).ToArray();
            var jobs = new Task<Job>[sites.Length];
            for (int i = 0; i < sites.Length; i++)
            {
                int k = i;
                jobs[k] = Task.Run(() =>
                {
                    LotModel m;
                    try { m = model(k); }
                    catch (Exception e) { return new Job(null, e, default); }
                    return new Job(m, null, LotNode.MeshesOf(m, snowy[k]));
                });
            }
            return jobs;
        }

        /// <summary>Gives every lot its job's model and puts what it draws in the world: on the main thread one lot after
        /// another, in their order, each as soon as its job is done, the way LotNode.Rebuild puts one there.</summary>
        void RebuildAll(string why, Task<Job>[] jobs)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            double waited = 0;
            for (int i = 0; i < jobs.Length; i++)
            {
                var w0 = sw.Elapsed.TotalMilliseconds;
                var job = jobs[i].Result;
                waited += sw.Elapsed.TotalMilliseconds - w0;
                if (job.Failed != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(job.Failed).Throw();
                Lots[i].Model = job.Model;
                Lots[i].Rebuild(job.Built, lodsAfter: 0.5);   // (their levels of detail once they all stand)
            }
            GD.Print($"[lots] rebuilt {jobs.Length} lots in {sw.ElapsedMilliseconds} ms ({why}; {waited:0} ms of it waiting for the meshes)");
        }

        public JsonNode Save()
        {
            var o = new JsonObject();
            foreach (var lot in Lots) o[lot.Site.Id] = lot.Model.ToJson();
            return o;
        }

        public void Load(JsonNode data)
        {
            var jobs = TakePrepared(false, data);
            if (jobs == null)
            {
                for (int i = 0; i < Lots.Count; i++)
                {
                    var lot = Lots[i];
                    if (data?[lot.Site.Id] is JsonObject)
                    {
                        try { lot.Model = SavedModel(lot.Site, data, i); }
                        catch (Exception e) { GD.PrintErr($"[lots] {lot.Site.Id}: bad save data: {e.Message}"); lot.Model = new LotModel(lot.Site.Width, lot.Site.Depth); }
                    }
                    else lot.Model = SavedModel(lot.Site, data, i);
                }
                var models = Lots.Select(l => l.Model).ToArray();
                jobs = Start(Lots.Select(l => l.Site).ToArray(), i => models[i]);
            }
            RebuildAll("loaded", jobs);
        }

        public void EnterBuild(LotNode lot) => Build.Enter(lot);

        // ---- MCP

        public string StateKey => "lots";

        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Lots.Count,
            ["building"] = Build.Lot?.Site.Id,
            ["build_tool"] = Build.Lot != null ? Build.Tool.ToString() : null,
            ["nearest"] = Lots.OrderBy(l => l.CenterWorld.DistanceTo(world.Player.GlobalPosition)).Select(l => l.Site.Id).FirstOrDefault(),
        };

        static JsonObject RectSchema(string d) => S.Obj(d, ("x", S.Int("Left tile.")), ("z", S.Int("Front tile (0 = the lot's front edge, at the road).")), ("w", S.Int("Width in tiles.")), ("d", S.Int("Depth in tiles.")));

        LotNode Lot(McpArgs a)
        {
            string id = a.Str("lot") ?? Build.Lot?.Site.Id ?? throw new McpToolException("missing 'lot' (lot_list)");
            return Find(id) ?? throw new McpToolException($"unknown lot '{id}' (lot_list)");
        }

        static Rect RectArg(McpArgs a, string name = "rect")
        {
            var o = a.Obj(name) ?? throw new McpToolException($"missing '{name}' {{x, z, w, d}}");
            return new Rect((int)o["x"], (int)o["z"], (int?)o["w"] ?? 1, (int?)o["d"] ?? 1);
        }

        /// <summary>Applies an edit with an undo snapshot, rebuilds, reports.</summary>
        McpToolResult Edit(LotNode lot, Func<LotModel, JsonNode> op)
        {
            var before = lot.Model.ToJson();
            JsonNode res;
            try { res = op(lot.Model); }
            catch (McpToolException) { lot.Model = LotModel.FromJson(before); throw; }
            Build.PushUndo(lot, before);
            lot.Rebuild();
            Events.Emit(Events.LotChanged, lot);
            return McpToolResult.Json(new JsonObject { ["result"] = res, ["lot"] = Summary(lot) });
        }

        public static JsonObject Summary(LotNode lot)
        {
            var m = lot.Model;
            var rooms = new JsonArray();
            foreach (var r in m.Rooms.Values)
            {
                var b = m.Bounds(r.Id);
                rooms.Add(new JsonObject
                {
                    ["id"] = r.Id, ["type"] = r.Type, ["level"] = m.LevelOf(r.Id), ["tiles"] = m.TileCount(r.Id),
                    ["bounds"] = b is Rect bb ? new JsonObject { ["x"] = bb.X, ["z"] = bb.Z, ["w"] = bb.W, ["d"] = bb.D } : null,
                    ["wall"] = r.WallStyle, ["wall_color"] = r.WallColor, ["floor"] = r.FloorStyle,
                    // a round room (a tower): its centre grid point, its radius in tiles and how many wall slots it has
                    ["round"] = m.RoundOf(r.Id) is Round rd ? new JsonObject { ["x"] = rd.Cx, ["z"] = rd.Cz, ["r"] = rd.R, ["slots"] = rd.Slots, ["quarters"] = rd.Q } : null,
                });
            }
            return new JsonObject
            {
                ["id"] = lot.Site.Id, ["name"] = lot.Site.Name, ["w"] = m.W, ["d"] = m.D, ["rooms"] = rooms,
                ["doors"] = m.Openings.Count(o => o.Value.Kind == "door") + m.ArcOpenings.Count(o => o.Value.Kind == "door"),
                ["windows"] = m.Openings.Count(o => o.Value.Kind == "window") + m.ArcOpenings.Count(o => o.Value.Kind == "window"),
                ["props"] = m.Props.Count, ["fences"] = m.Fences.Count, ["gates"] = m.Fences.Count(f => f.Value.Gate), ["pens"] = m.Pens().Count, ["roof"] = $"{m.RoofShape} {m.RoofMaterial} {m.RoofColor}", ["top_level"] = m.TopLevel,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("lots_perf", "For tuning the buildings' drawing: rooms_always=true draws every lot's rooms (their floors and props) " +
                "even while the doors are shut and nobody is inside (false: only when they can be seen); lod_bias sets the level of detail " +
                "bias of every lot's geometry (1 normal, a big number keeps the full meshes). Says how many lots show their rooms.",
                S.Object(("rooms_always", S.Bool("Draw closed rooms too.")), ("lod_bias", S.Num("Level of detail bias (1 normal).", 0.01, 100000))), (c, a) =>
            {
                if (a.OptBool("rooms_always") is bool ra) { LotNode.RoomsAlways = ra; foreach (var lot in Lots) lot.ShowRooms(); }
                if (a.OptNum("lod_bias") is double bias)
                    foreach (var lot in Lots)
                        foreach (var g in lot.FindChildren("*", "GeometryInstance3D", true, false))
                            ((GeometryInstance3D)g).LodBias = (float)bias;
                return McpToolResult.Json(new JsonObject { ["rooms_always"] = LotNode.RoomsAlways, ["rooms_shown"] = Lots.Count(l => l.RoomsShown), ["lots"] = Lots.Count });
            });

            r.AddSync("lot_list", "Every building lot: id, name, region, world centre, size in tiles (1 tile = 1.5 m), which way its front faces, " +
                "what is built, and custom=true for plots the player marked out. Lot coordinates: tiles (x, z) with z = 0 the front edge at the road.", S.Object(), (c, a) =>
            {
                var arr = new JsonArray();
                foreach (var lot in Lots)
                {
                    var s = lot.Site;
                    var f = WorldLayout.FrontDir(s.Turns);
                    var o = Summary(lot);
                    o["region"] = s.Region; o["center"] = McpCtx.V3(lot.CenterWorld); o["front_faces"] = new JsonArray(f.X, f.Z); o["template"] = s.Template; o["custom"] = s.Custom;
                    arr.Add(o);
                }
                return McpToolResult.Json(new JsonObject { ["lots"] = arr });
            });

            r.AddSync("lot_get", "One lot in detail: rooms, openings (edge ids like H0:3,3 = horizontal edge on level 0 at tile line z=3 below tile x=3; " +
                "V0:3,4 = vertical edge on grid line x=3 next to tile z=4), props (uid, id, tile, rotation).", S.Object(("lot", S.Str("Lot id."))), (c, a) =>
            {
                var lot = Lot(a);
                var o = Summary(lot);
                o["openings"] = new JsonArray(lot.Model.Openings.Select(kv => (JsonNode)new JsonObject { ["edge"] = kv.Key.ToString(), ["kind"] = kv.Value.Kind }).ToArray());
                o["fence_list"] = new JsonArray(lot.Model.Fences.Select(kv => (JsonNode)new JsonObject { ["edge"] = kv.Key.ToString(), ["gate"] = kv.Value.Gate, ["open"] = kv.Value.Open, ["style"] = kv.Value.Style }).ToArray());
                o["pen_list"] = new JsonArray(lot.Model.Pens().Select(pn => (JsonNode)new JsonObject
                {
                    ["tiles"] = pn.Tiles.Count, ["a_tile"] = new JsonArray(pn.Tiles.Min().X, pn.Tiles.Min().Z),
                    ["gates"] = new JsonArray(pn.Gates.Select(g => (JsonNode)g.ToString()).ToArray()),
                }).ToArray());
                o["prop_list"] = new JsonArray(lot.Model.Props.Select(p => (JsonNode)new JsonObject { ["uid"] = p.Uid, ["id"] = p.Id, ["level"] = p.Level, ["x"] = p.X, ["z"] = p.Z, ["rot"] = p.Rot }).ToArray());
                return McpToolResult.Json(o);
            });

            r.AddSync("build_catalog", "What can be built: room types, props (id, footprint, placement, category), wall / floor styles, roof shapes and " +
                "materials, palette sizes, templates.", S.Object(), (c, a) =>
            {
                return McpToolResult.Json(new JsonObject
                {
                    ["room_types"] = new JsonArray(RoomTypes.All.All.Select(t => (JsonNode)$"{t.Id} ({t.Name})").ToArray()),
                    ["props"] = new JsonArray(PropInfos.All.All.Select(p => (JsonNode)$"{p.Id}: {p.W}x{p.D} {p.Place} {p.Category}").ToArray()),
                    ["wall_styles"] = new JsonArray(Styles.Walls.Select(w => (JsonNode)w.Id).ToArray()),
                    ["floor_styles"] = new JsonArray(Styles.Floors.Select(w => (JsonNode)w.Id).ToArray()),
                    ["roof_shapes"] = new JsonArray(Styles.RoofShapes.Select(w => (JsonNode)w.Id).ToArray()),
                    ["roof_materials"] = new JsonArray(Styles.RoofMaterials.Select(w => (JsonNode)w.Id).ToArray()),
                    ["templates"] = new JsonArray(Templates.All.All.Select(t => (JsonNode)t.Id).ToArray()),
                    ["wall_paint_colors"] = Art.Palette.WallPaint.Length, ["roof_colors"] = Art.Palette.RoofPaint.Length, ["fabric_colors"] = Art.Palette.Fabric.Length,
                });
            });

            r.Add("build_enter", "Opens build mode on a lot (as pressing E at its sign). build_exit leaves it.", S.Object(("lot", S.Str("Lot id."))), async (c, a) =>
            {
                var lot = Lot(a);
                Build.Enter(lot);
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["mode"] = world.Mode.ToString(), ["lot"] = lot.Site.Id });
            }, mutates: true);

            r.Add("build_exit", "Leaves build mode.", S.Object(), async (c, a) =>
            {
                Build.Exit();
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["mode"] = world.Mode.ToString() });
            }, mutates: true);

            r.AddSync("build_room", "Draws a room (a rectangle of tiles) on a lot's level (0 ground floor; upper floors only above rooms). Walls, " +
                "a door and windows come automatically; furnish=true also furnishes it. shape=round makes a tower: a circle in the square at the " +
                "rectangle's corner, as wide as its short side (an even number of tiles); where another room meets it, that quarter gets straight walls and the rest stays round.", S.Object(
                    ("lot", S.Str("Lot id.")), ("rect", RectSchema("Tiles.")), ("level", S.Int("Floor (default 0).", 0, 2)),
                    ("type", S.Str("Room type (build_catalog), default living.")), ("furnish", S.Bool("Furnish it.")),
                    ("shape", S.Str("rect (default) | round", "rect", "round"))), (c, a) =>
                {
                    var lot = Lot(a);
                    return Edit(lot, m =>
                    {
                        bool round = a.Str("shape", "rect") == "round";
                        int id = round ? m.AddRoundRoom(a.Int("level", 0), RectArg(a), a.Str("type", "living")) : m.AddRoom(a.Int("level", 0), RectArg(a), a.Str("type", "living"));
                        if (id == 0 && round) throw new McpToolException("a round room must fit on the lot (and, upstairs, stand wholly on rooms)");
                        if (id == 0) throw new McpToolException("no tile of that rectangle can hold a room (outside the lot, or nothing below on an upper floor)");
                        if (a.Bool("furnish", false)) Furnisher.Furnish(m, id, (int)(id * 13));
                        return id;
                    });
                }, mutates: true);

            r.AddSync("build_erase", "Removes the tiles of a rectangle on a level (and everything above them).", S.Object(
                ("lot", S.Str("Lot id.")), ("rect", RectSchema("Tiles.")), ("level", S.Int("Floor.", 0, 2))), (c, a) =>
                {
                    var lot = Lot(a);
                    return Edit(lot, m => { m.EraseTiles(a.Int("level", 0), RectArg(a)); return "erased"; });
                }, mutates: true);

            r.AddSync("build_room_update", "Changes a room: type, wall_style, wall_color, interior_color, floor_style, floor_color; furnish=true " +
                "refurnishes it; delete=true removes it.", S.Object(
                    ("lot", S.Str("Lot id.")), ("room", S.Int("Room id (lot_get).")), ("type", S.Str("Room type.")), ("wall_style", S.Str("Outside wall style.")),
                    ("wall_color", S.Int("Palette.WallPaint index.")), ("interior_color", S.Int("Palette.WallPaint index.")), ("floor_style", S.Str("Floor style.")),
                    ("floor_color", S.Int("Palette.WallPaint index.")), ("furnish", S.Bool("Refurnish.")), ("delete", S.Bool("Delete the room."))), (c, a) =>
                {
                    var lot = Lot(a);
                    int id = a.ReqInt("room");
                    return Edit(lot, m =>
                    {
                        if (!m.Rooms.TryGetValue(id, out var room)) throw new McpToolException($"no room {id} (lot_get)");
                        if (a.Bool("delete", false)) { m.DeleteRoom(id); return "deleted"; }
                        if (a.Str("type") is string t) m.SetRoomType(id, t, restyle: true);
                        if (a.Str("wall_style") is string ws) room.WallStyle = ws;
                        if (a.OptInt("wall_color") is int wc) room.WallColor = wc;
                        if (a.OptInt("interior_color") is int ic) room.InteriorColor = ic;
                        if (a.Str("floor_style") is string fs) room.FloorStyle = fs;
                        if (a.OptInt("floor_color") is int fc) room.FloorColor = fc;
                        if (a.Bool("furnish", false)) Furnisher.Furnish(m, id, System.Environment.TickCount);
                        return id;
                    });
                }, mutates: true);

            r.AddSync("build_opening", "Puts a door or window in a wall edge, or removes one (kind=remove). The edge: {x, z, vertical, level}: " +
                "vertical=false is the wall on grid line z in front of tile (x, z); vertical=true the wall on grid line x left of tile (x, z). " +
                "In a round room's wall: slot (0 faces the lot front, counting on toward +x), with x, z the room's centre (lot_get: round).", S.Object(
                    ("lot", S.Str("Lot id.")), ("x", S.Int("x.")), ("z", S.Int("z.")), ("vertical", S.Bool("Vertical edge.")), ("level", S.Int("Floor.", 0, 2)),
                    ("slot", S.Int("A round room's wall slot (then x, z are its centre).")),
                    ("kind", S.Str("door | window | remove", "door", "window", "remove")), ("color", S.Int("Door / shutter colour (Palette.Fabric), -1 natural."))), (c, a) =>
                {
                    var lot = Lot(a);
                    var e = new Edge(a.Int("level", 0), a.ReqInt("x"), a.ReqInt("z"), a.Bool("vertical", false));
                    string kind = a.Str("kind", "door");
                    if (a.OptInt("slot") is int slot)
                    {
                        var sl = new ArcSlot(e.Level, e.X, e.Z, slot);
                        return Edit(lot, m =>
                        {
                            if (kind == "remove") return m.RemoveArcOpening(sl) ? "removed" : throw new McpToolException("no opening there");
                            if (!m.SetArcOpening(sl, kind, null, a.Int("color", -1))) throw new McpToolException($"{sl}: no round room with that centre and slot (lot_get: round)");
                            return sl.ToString();
                        });
                    }
                    return Edit(lot, m =>
                    {
                        if (kind == "remove") return m.RemoveOpening(e) ? "removed" : throw new McpToolException("no opening there");
                        if (!m.SetOpening(e, kind, null, a.Int("color", -1))) throw new McpToolException($"{e} is not a wall{(kind == "window" ? " on the outside" : "")}");
                        return e.ToString();
                    });
                }, mutates: true);

            r.AddSync("build_fence", "Fences and hedges on a lot's ground (style): rect {x, z, w, d} puts a fence round those tiles (a pen: open ground closed in by " +
                "fences, gates and house walls); or one edge {x, z, vertical} as in build_opening, with kind fence | gate | remove (a gate replaces " +
                "the fence piece there). Animals led into a pen stay in it (animal_lead).", S.Object(
                    ("lot", S.Str("Lot id.")), ("rect", RectSchema("Tiles to fence in.")), ("x", S.Int("Edge x.")), ("z", S.Int("Edge z.")), ("vertical", S.Bool("Vertical edge.")),
                    ("kind", S.Str("fence | gate | remove", "fence", "gate", "remove")), ("style", S.Str("fence (pickets, the default) | hedge", "fence", "hedge")),
                    ("color", S.Int("Paint (Palette.Fabric), -1 natural wood / leaf green."))), (c, a) =>
                {
                    var lot = Lot(a);
                    int color = a.Int("color", -1);
                    string style = a.Str("style", "fence") == "hedge" ? "hedge" : "fence";
                    return Edit(lot, m =>
                    {
                        if (a.Has("rect")) return m.FenceRect(RectArg(a), color, style) > 0 ? $"{m.Fences.Count} pieces, {m.Pens().Count} pens" : throw new McpToolException("no fence could go there (open ground only)");
                        var e = new Edge(0, a.ReqInt("x"), a.ReqInt("z"), a.Bool("vertical", false));
                        string kind = a.Str("kind", "fence");
                        if (kind == "remove") return m.RemoveFence(e) ? "removed" : throw new McpToolException("no fence there");
                        if (!m.SetFence(e, kind == "gate", color, m.Fences.ContainsKey(e) ? null : style)) throw new McpToolException($"{e} is not open ground on the lot's grid");
                        return e.ToString();
                    });
                }, mutates: true);

            r.Add("gate_set", "Opens or shuts a gate in a lot's fence (as pressing E next to it): the gate's edge {x, z, vertical}; open omitted flips it.", S.Object(
                ("lot", S.Str("Lot id.")), ("x", S.Int("Edge x.")), ("z", S.Int("Edge z.")), ("vertical", S.Bool("Vertical edge.")), ("open", S.Bool("Open (true) or shut."))), async (c, a) =>
                {
                    var lot = Lot(a);
                    var e = new Edge(0, a.ReqInt("x"), a.ReqInt("z"), a.Bool("vertical", false));
                    if (!lot.Model.Fences.TryGetValue(e, out var f) || !f.Gate) throw new McpToolException($"no gate at {e} (lot_get fence_list)");
                    bool open = lot.SetGate(e, a.OptBool("open"), world.Player.GlobalPosition);
                    await c.Frames(30);
                    return McpToolResult.Json(new JsonObject { ["edge"] = e.ToString(), ["open"] = open, ["at"] = McpCtx.V3(lot.Gates.First(g => g.Edge == e).InteractPoint) });
                }, mutates: true);

            r.AddSync("build_prop", "Places a prop (build_catalog) with its footprint's corner on tile (x, z), rotation in quarter turns (0: its " +
                "front faces the lot front, 1: faces -x / left, 2: the back, 3: +x).", S.Object(
                    ("lot", S.Str("Lot id.")), ("id", S.Str("Prop id.")), ("x", S.Int("x.")), ("z", S.Int("z.")), ("level", S.Int("Floor.", 0, 2)),
                    ("rot", S.Int("Quarter turns.", 0, 3)), ("color", S.Int("Palette.Fabric index or -1."))), (c, a) =>
                {
                    var lot = Lot(a);
                    return Edit(lot, m =>
                    {
                        var p = m.AddProp(a.ReqStr("id"), a.Int("level", 0), a.ReqInt("x"), a.ReqInt("z"), a.Int("rot", 0), a.Int("color", -1));
                        if (p == null) throw new McpToolException("it does not fit there (outside the lot, overlapping, indoor props need a room's floor, outdoor ones open ground)");
                        return p.Uid;
                    });
                }, mutates: true);

            r.AddSync("build_prop_remove", "Removes props by uid (lot_get).", S.Object(("lot", S.Str("Lot id.")), ("uids", S.Arr("Prop uids.", S.Int("uid")))), (c, a) =>
            {
                var lot = Lot(a);
                return Edit(lot, m =>
                {
                    int n = 0;
                    foreach (var u in a.Arr("uids") ?? new JsonArray()) if (m.RemoveProp((long)u)) n++;
                    return n;
                });
            }, mutates: true);

            r.AddSync("build_furnish", "Furnishes one room (room id) or every room of the lot.", S.Object(("lot", S.Str("Lot id.")), ("room", S.Int("Room id (omit: all)."))), (c, a) =>
            {
                var lot = Lot(a);
                return Edit(lot, m =>
                {
                    if (a.OptInt("room") is int id) return Furnisher.Furnish(m, id, System.Environment.TickCount);
                    Furnisher.FurnishAll(m, System.Environment.TickCount);
                    return m.Props.Count;
                });
            }, mutates: true);

            r.AddSync("build_roof", "The lot's roof: shape (gable / hip / flat), material (rooftiles / thatch / slate / shingles), color (Palette.RoofPaint index).", S.Object(
                ("lot", S.Str("Lot id.")), ("shape", S.Str("Shape.")), ("material", S.Str("Material.")), ("color", S.Int("Colour index."))), (c, a) =>
                {
                    var lot = Lot(a);
                    return Edit(lot, m =>
                    {
                        if (a.Str("shape") is string s) m.RoofShape = s;
                        if (a.Str("material") is string mt) m.RoofMaterial = mt;
                        if (a.OptInt("color") is int col) m.RoofColor = col;
                        return $"{m.RoofShape} {m.RoofMaterial} {m.RoofColor}";
                    });
                }, mutates: true);

            r.AddSync("build_template", "Replaces what is on the lot with a ready-made building (build_catalog templates). The template 'random' rolls " +
                "a whole building by chance (shape, floors, towers, rooms, looks, furniture, garden): another one for every seed, any seed when omitted.", S.Object(
                ("lot", S.Str("Lot id.")), ("template", S.Str("Template id.")), ("seed", S.Int("Furnishing seed; for 'random', which building."))), (c, a) =>
                {
                    var lot = Lot(a);
                    string id = a.ReqStr("template");
                    bool random = string.Equals(id, RandomBuilding.Id, StringComparison.OrdinalIgnoreCase);
                    int seed = a.OptInt("seed") ?? (random ? System.Environment.TickCount : 1);
                    return Edit(lot, m => !Templates.Apply(m, id, seed) ? throw new McpToolException("unknown template")
                        : random ? new JsonObject { ["template"] = id, ["seed"] = seed, ["built"] = RandomBuilding.Describe(m) } : (JsonNode)id);
                }, mutates: true);

            r.AddSync("build_clear", "Empties a lot.", S.Object(("lot", S.Str("Lot id."))), (c, a) =>
            {
                var lot = Lot(a);
                return Edit(lot, m => { m.Clear(); return "cleared"; });
            }, mutates: true);

            r.AddSync("build_undo", "Undoes (or with redo=true redoes) the last build edit on the lot.", S.Object(("lot", S.Str("Lot id.")), ("redo", S.Bool("Redo instead."))), (c, a) =>
            {
                var lot = Lot(a);
                bool ok = a.Bool("redo", false) ? Build.Redo(lot) : Build.Undo(lot);
                return McpToolResult.Json(new JsonObject { ["done"] = ok, ["lot"] = Summary(lot) });
            }, mutates: true);

            r.Add("build_pointer", "Uses the current build tool with the mouse (as a player would) at lot tile coordinates on the current " +
                "floor: [x, z] in tiles, fractions allowed (the centre of tile (2, 3) is [2.5, 3.5]; a wall edge is e.g. [2.5, 3.0]). " +
                "action click or drag (through the points). Pick the tool first with build_tool.", S.Object(
                    ("action", S.Str("click | drag | move", "click", "drag", "move")), ("tiles", S.Arr("[[x, z], ...] in tile units.", S.Any("point"))),
                    ("seconds", S.Num("Drag duration.", 0, 10))), async (c, a) =>
                {
                    var lot = Build.Lot ?? throw new McpToolException("not in build mode (build_enter)");
                    var pts = new List<Vector2>();
                    float y = Build.Level == 0 ? BuildingDims.Foundation : BuildingDims.FloorY(Build.Level);
                    foreach (var n in a.Arr("tiles") ?? throw new McpToolException("missing tiles"))
                    {
                        var (tx, tz) = McpArgs.Point(n, "tiles");
                        var wp = lot.LocalToWorld(new Vector3((float)tx * BuildingDims.Tile, y, (float)tz * BuildingDims.Tile));
                        pts.Add(world.Cam.Camera.UnprojectPosition(wp));
                    }
                    await CoreTools.Pointer(c, a.Str("action", "click"), pts, a.Num("seconds", 0.5));
                    return McpToolResult.Json(new JsonObject { ["tool"] = Build.Tool.ToString(), ["lot"] = Summary(lot) });
                }, mutates: true);

            r.AddSync("build_tool", "Picks the build tool and its option as the build panel would: tool (Room, Erase, Door, Window, Prop, Remove, " +
                "PaintWall, PaintFloor, Furnish, Roof, Templates, Fence, Gate, Ladder: a click stands a ladder, rot turns it), fence_style (fence | hedge), room_type, room_shape (rect | round), prop (+ rot), wall_style / wall_color, floor_style / floor_color, level.", S.Object(
                    ("tool", S.Str("Tool.")), ("fence_style", S.Str("fence | hedge")), ("room_type", S.Str("Room type.")), ("room_shape", S.Str("rect | round (towers)", "rect", "round")), ("prop", S.Str("Prop id.")), ("rot", S.Int("Prop rotation.", 0, 3)),
                    ("wall_style", S.Str("Wall style.")), ("wall_color", S.Int("Colour.")), ("floor_style", S.Str("Floor style.")), ("floor_color", S.Int("Colour.")),
                    ("level", S.Int("Floor.", 0, 2))), (c, a) =>
                {
                    if (Build.Lot == null) throw new McpToolException("not in build mode (build_enter)");
                    if (a.Str("room_type") is string rt) Build.RoomType = rt;
                    if (a.Str("room_shape") is string rsh) Build.RoundRoom = rsh == "round";
                    if (a.Str("fence_style") is string fst) Build.FenceStyle = fst == "hedge" ? "hedge" : "fence";
                    if (a.Str("prop") is string pid) Build.PropId = pid;
                    if (a.OptInt("rot") is int rot) Build.PropRot = rot;
                    if (a.Str("wall_style") is string ws) Build.WallStyle = ws;
                    if (a.OptInt("wall_color") is int wc) Build.WallColor = wc;
                    if (a.Str("floor_style") is string fs) Build.FloorStyle = fs;
                    if (a.OptInt("floor_color") is int fc) Build.FloorColor = fc;
                    if (a.OptInt("level") is int lv) Build.SetLevel(lv);
                    if (a.Str("tool") is string t) Build.SetTool(Enum.Parse<BuildTool>(t, true));
                    return McpToolResult.Json(new JsonObject { ["tool"] = Build.Tool.ToString(), ["level"] = Build.Level });
                }, mutates: true);

            r.Add("camera_focus", "Frames a lot from above at an angle for a screenshot (yaw_deg around it, pitch_deg, distance), or a world point. " +
                "In play mode this leaves the camera fixed until camera_set follow=true.", S.Object(
                    ("lot", S.Str("Lot id.")), ("point", S.Arr("[x, z] instead of a lot.", S.Num("c"))), ("yaw_deg", S.Num("Around it (0: from the lot's front).")),
                    ("pitch_deg", S.Num("Above the horizon (default 35).")), ("distance", S.Num("Metres."))), async (c, a) =>
                {
                    Vector3 center; float yaw0 = 0, dist;
                    if (a.Has("point")) { center = c.Point(a, "point"); dist = (float)a.Num("distance", 25); }
                    else
                    {
                        var lot = Lot(a);
                        center = lot.CenterWorld + Vector3.Up * 2f;
                        var f = WorldLayout.FrontDir(lot.Site.Turns);
                        yaw0 = Mathf.Atan2(f.X, f.Z);
                        dist = (float)a.Num("distance", Math.Max(lot.Site.Width, lot.Site.Depth) * WorldLayout.Tile * 1.25f);
                    }
                    float yaw = yaw0 + Mathf.DegToRad((float)a.Num("yaw_deg", 0)), pitch = Mathf.DegToRad((float)a.Num("pitch_deg", 35));
                    if (world.Mode == GameMode.Plot)
                    {
                        world.Cam.OrbitCenter = center; world.Cam.OrbitPan = Vector2.Zero;
                        world.Cam.Yaw = yaw; world.Cam.Pitch = pitch; world.Cam.Distance = dist; world.Cam.Snap();
                    }
                    else if (world.Mode == GameMode.Build)
                    {
                        world.Cam.Yaw = yaw; world.Cam.Pitch = pitch; world.Cam.Distance = dist; world.Cam.Snap();
                    }
                    else
                    {
                        var from = center + new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch)) * dist;
                        world.Cam.Shot(from, center);
                    }
                    await c.Frames(4);
                    return McpToolResult.Json(new JsonObject { ["camera"] = McpCtx.V3(world.Cam.Camera.GlobalPosition) });
                }, mutates: true);
        }

        static readonly List<Vector3> noOpeners = new();

        /// <summary>Every lot's frame (LotNode.Step): one loop with a distance test, the door openers asked once.</summary>
        public void Tick(double dt)
        {
            if (world.Player == null) return;
            var openers = DoorOpeners.Headless ? noOpeners : DoorOpeners.Positions();
            bool night = world.Time.Night > 0.35f;
            foreach (var lot in Lots) lot.Step((float)dt, world, night, openers);
        }
    }
}
