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
using Hearthwick.Dwarves.Model;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Building
{
    /// <summary>Why something may not be: an English text (Loc.N) and what goes in it.</summary>
    public readonly record struct Refusal(string Text, params object[] Args)
    {
        public string English => string.Format(System.Globalization.CultureInfo.InvariantCulture, Text, Args ?? Array.Empty<object>());
        public string Shown => Loc.F(Text, Args ?? Array.Empty<object>());
    }

    [GameFeature("lots", 100)]
    public sealed partial class LotsFeature : Node3D, IGameFeature, IMcpState
    {
        public readonly List<LotNode> Lots = new();
        public BuildController Build { get; private set; }
        /// <summary>Who else is building on a lot right now (multiplayer: Net/NetFeature), or null.</summary>
        public Func<LotNode, string> BusyWith;
        /// <summary>Asked after every change to a lot, before it counts, with the furniture that was there (uid and kind): why it may not
        /// be (then the lot is put back as it was), or null. Storage/StorageFeature.cs: what costs something is paid here, and a
        /// chest with things in it stays.</summary>
        public Func<LotNode, IReadOnlyList<(long Uid, string Id)>, Refusal?> Settle;
        public static List<(long Uid, string Id)> Furniture(LotModel m) => m.Props.Select(p => (p.Uid, p.Id)).ToList();
        GameWorld world;

        public LotNode Find(string id) => Lots.FirstOrDefault(l => string.Equals(l.Site.Id, id, StringComparison.OrdinalIgnoreCase));

        public void Init(GameWorld w)
        {
            world = w;
            foreach (var site in WorldLayout.Lots) AddLot(site, rebuild: false);
            // (the dwarves' homes in the rock: they sleep until somebody comes there, LotNode.Rock.cs)
            w.AddChild(Halls = new Node3D { Name = "HallsLots", Visible = false });
            if (HallsPlan.Get(w.HF) is { } plan)
                foreach (var site in plan.Homes) AddLot(site, rebuild: false);
            Build = new BuildController { Name = "BuildController" };
            AddChild(Build);
        }

        /// <summary>What the lots in the dwarves' halls hang under: shown while the camera is in there (Dwarves/HallsFeature.cs), stepped
        /// while a player is.</summary>
        public Node3D Halls { get; private set; }
        public bool StepHalls;

        /// <summary>Puts a lot in the world (its pad height in HF.LotHeight; one in the halls lies at its street's), empty.</summary>
        public LotNode AddLot(LotSite site, bool rebuild = true)
        {
            var lot = new LotNode();
            if (site.Halls) world.HF.LotHeight[site.Id] = HallsPlan.Get(world.HF)?.StreetOf(site) ?? 0f;
            (site.Halls ? Halls : this).AddChild(lot);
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

        public void NewGame() { foreach (var _ in Loading(null)) { } }
        public void Load(JsonNode data) { foreach (var _ in Loading(data)) { } }

        /// <summary>Puts what is built on every lot there (data: as Save wrote it; null: a new game's ready-made houses). A lot's meshes take
        /// a tenth of a second, so they are built off the main thread, all lots at once; what is left for the main thread, a lot at a
        /// time, is to hand them to the card and to make the nodes.</summary>
        public IEnumerable<float> Loading(JsonNode data)
        {
            // (whoever makes meshes off the main thread finds the materials made)
            _ = Mat.Toon; _ = Mat.NightGlow; _ = Mat.Emissive; _ = Mat.Fire;
            foreach (var p in ProcTex.Names) { Mat.Pattern(p); yield return 0f; }
            int seed = data == null ? 1 : 2;
            // (a world from before the dwarves opened their gate: they live in there too)
            var settle = Lots.Where(l => l.Rock && l.Site.Template != null && data?[l.Site.Id] is not JsonObject).ToList();
            foreach (var lot in Lots)
            {
                if (data?[lot.Site.Id] is JsonObject lo)
                {
                    try { lot.Model = LotModel.FromJson(lo); }
                    catch (Exception e) { GD.PrintErr($"[lots] {lot.Site.Id}: bad save data: {e.Message}"); lot.Model = new LotModel(lot.Site.Width, lot.Site.Depth); }
                }
                else
                {
                    // a new game, or a lot the save does not know (a town that came after it was written): its ready-made house
                    lot.Model = new LotModel(lot.Site.Width, lot.Site.Depth);
                    if (lot.Site.Template != null) Templates.Apply(lot.Model, lot.Site.Template, seed);
                }
                if (data != null || lot.Site.Template != null) seed++;
            }
            yield return 0.02f;
            var all = Lots.ToList();
            foreach (var lot in all) lot.StartAway(world.Player.GlobalPosition);
            var made = LotNode.Begin(all);
            int put = 0;
            // (all are begun at once, so the first is long in coming: the bar goes by what is built as well)
            float Done() => 0.02f + 0.98f * (0.5f * put + 0.5f * made.Count(t => t == null || t.IsCompleted)) / all.Count;
            for (; put < all.Count; put++)
            {
                while (!made[put].Wait(10)) yield return Done();
                all[put].Rebuild(made[put].Result);
                made[put] = null;
                yield return Done();
            }
            Villagers.ResidentsFeature.Settle(settle);
        }

        public JsonNode Save()
        {
            var o = new JsonObject();
            foreach (var lot in Lots) o[lot.Site.Id] = lot.Model.ToJson();
            return o;
        }

        public void EnterBuild(LotNode lot) => Build.Enter(lot);

        // ---- MCP

        public string StateKey => "lots";

        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Lots.Count,
            ["building"] = Build.Lot?.Site.Id,
            ["build_tool"] = Build.Lot != null ? Build.Tool.Id : null,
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
            var had = Furniture(lot.Model);
            JsonNode res;
            try
            {
                res = op(lot.Model);
                if (Settle?.Invoke(lot, had) is Refusal no) throw new McpToolException(no.English);
            }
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
                    ["wall"] = r.WallStyle, ["wall_color"] = r.WallColor, ["interior"] = r.InteriorStyle, ["interior_color"] = r.InteriorColor, ["floor"] = r.FloorStyle,
                    // a round room (a tower): its centre grid point, its radius in tiles and how many wall slots it has
                    ["round"] = m.RoundOf(r.Id) is Round rd ? new JsonObject { ["x"] = rd.Cx, ["z"] = rd.Cz, ["r"] = rd.R, ["slots"] = rd.Slots, ["quarters"] = rd.Q, ["igloo"] = m.IsIgloo(rd) } : null,
                });
            }
            return new JsonObject
            {
                ["id"] = lot.Site.Id, ["name"] = lot.Site.Name, ["w"] = m.W, ["d"] = m.D, ["snowy"] = lot.Snowy, ["halls"] = lot.Rock, ["far_triangles"] = lot.FarTriangles, ["rooms"] = rooms,
                ["doors"] = m.Openings.Count(o => o.Value.Kind == "door") + m.ArcOpenings.Count(o => o.Value.Kind == "door"),
                ["windows"] = m.Openings.Count(o => o.Value.Kind == "window") + m.ArcOpenings.Count(o => o.Value.Kind == "window"),
                ["props"] = m.Props.Count, ["fences"] = m.Fences.Count, ["gates"] = m.Fences.Count(f => f.Value.Gate), ["pens"] = m.Pens().Count, ["roof"] = $"{m.RoofShape} {m.RoofMaterial} {m.RoofColor}", ["top_level"] = m.TopLevel,
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("lot_list", "The building lots, nearest first, a page at a time (total says how many there are; for the next page pass back what " +
                "'next' holds, as it is): id, name, region, distance, world centre, size in tiles (1 tile = 1.5 m), which way its front faces, the rooms " +
                "built there (none: an empty lot; lot_get has the rest), custom=true for plots a player marked out, halls=true for those carved out of the rock in the " +
                "dwarves' halls. Lot coordinates: tiles (x, z) with z = 0 the front edge at the road.",
                S.Object(("name", S.Str("Only those with this in their name, id or region.")), ("empty", S.Bool("true: only those nothing is built on; false: only built ones.")),
                    ("limit", S.Int("How many (default 12).", 1, 200)), ("offset", S.Int("How many of the nearest to skip (default 0).", 0, 100000)),
                    ("x", S.Num("Nearest to this point (with z) rather than to you.")), ("z", S.Num("See x."))), (c, a) =>
            {
                if (a.Has("x") != a.Has("z")) throw new McpToolException("give both x and z, or neither");
                var me = world.Player.Here;
                // (a hundredth, as 'next' hands it back: the pages go by one point and keep one order, also for somebody who walks on meanwhile)
                double x = Math.Round(a.Num("x", me.X), 2), z = Math.Round(a.Num("z", me.Z), 2);
                double Dist(LotNode l) => Math.Sqrt((l.CenterWorld.X - x) * (l.CenterWorld.X - x) + (l.CenterWorld.Z - z) * (l.CenterWorld.Z - z));
                string name = a.Str("name")?.Trim();
                bool Named(string t) => t != null && t.Contains(name, StringComparison.OrdinalIgnoreCase);
                var all = Lots.Where(l => string.IsNullOrEmpty(name) || Named(l.Site.Name) || Named(l.Site.Id) || Named(l.Site.Region));
                if (a.Has("empty")) { bool empty = a.Bool("empty", true); all = all.Where(l => l.Model.Rooms.Count == 0 == empty); }
                var found = all.OrderBy(Dist).ThenBy(l => l.Site.Id, StringComparer.Ordinal).ToList();
                int from = a.Int("offset", 0), limit = a.Int("limit", 12);
                var arr = new JsonArray();
                foreach (var l in found.Skip(from).Take(limit))
                {
                    var s = l.Site;
                    var f = WorldLayout.FrontDir(s.Turns);
                    arr.Add(new JsonObject
                    {
                        ["id"] = s.Id, ["name"] = s.Name, ["region"] = s.Region, ["distance"] = Math.Round(Dist(l)), ["center"] = McpCtx.V3(l.CenterWorld),
                        ["w"] = l.Model.W, ["d"] = l.Model.D, ["front_faces"] = new JsonArray(f.X, f.Z),
                        ["rooms"] = new JsonArray(l.Model.Rooms.Values.Select(r => (JsonNode)r.Type).ToArray()),
                        ["custom"] = s.Custom, ["snowy"] = l.Snowy, ["halls"] = l.Rock,
                    });
                }
                var o = new JsonObject { ["total"] = found.Count, ["lots"] = arr };
                if (from + arr.Count < found.Count && arr.Count > 0)
                {
                    var next = new JsonObject { ["offset"] = from + arr.Count, ["limit"] = limit, ["x"] = x, ["z"] = z };
                    if (!string.IsNullOrEmpty(name)) next["name"] = name;
                    if (a.Has("empty")) next["empty"] = a.Bool("empty", true);
                    o["next"] = next;
                }
                return McpToolResult.Compact(o);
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
                    ["props"] = new JsonArray(PropInfos.All.All.Select(p => (JsonNode)($"{p.Id}: {p.W}x{p.D} {p.Place} {p.Category}"
                        + (p.Cost > 0 ? $", costs {p.Cost} coins" : "") + (p.Shows > 0 ? $", shows off {p.Shows} thing{(p.Shows > 1 ? "s" : "")} (store_put)" : "") + (p.Holds > 0 ? $", holds {p.Holds} pockets of things (store_put)" : ""))).ToArray()),
                    ["wall_styles"] = new JsonArray(Styles.Walls.Select(w => (JsonNode)w.Id).ToArray()),
                    ["snow_only"] = "wall style '" + Styles.SnowWall + "' and the template '" + Igloo.Id + "' are built only on lots in the snow (lot_get 'snowy'); " +
                        "a lone round room with snow-block walls is an igloo",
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

            r.AddSync("build_room_update", "Changes a room: type, wall_style, wall_color, interior_style, interior_color, floor_style, floor_color; furnish=true " +
                "refurnishes it; delete=true removes it.", S.Object(
                    ("lot", S.Str("Lot id.")), ("room", S.Int("Room id (lot_get).")), ("type", S.Str("Room type.")), ("wall_style", S.Str("Outside wall style.")),
                    ("wall_color", S.Int("Palette.WallPaint index.")), ("interior_style", S.Str("Inside walls' finish: plain, limewash, panelling, boards, stone, brick.")),
                    ("interior_color", S.Int("Palette.WallPaint index.")), ("floor_style", S.Str("Floor style.")),
                    ("floor_color", S.Int("Palette.WallPaint index.")), ("furnish", S.Bool("Refurnish.")), ("delete", S.Bool("Delete the room."))), (c, a) =>
                {
                    var lot = Lot(a);
                    int id = a.ReqInt("room");
                    return Edit(lot, m =>
                    {
                        if (!m.Rooms.TryGetValue(id, out var room)) throw new McpToolException($"no room {id} (lot_get)");
                        if (a.Bool("delete", false)) { m.DeleteRoom(id); return "deleted"; }
                        if (a.Str("type") is string t) m.SetRoomType(id, t, restyle: true);
                        if (a.Str("wall_style") is string ws)
                        {
                            if (ws == Styles.SnowWall && !lot.Snowy) throw new McpToolException("snow blocks are built only in the snow of the north");
                            room.WallStyle = ws;
                        }
                        if (a.OptInt("wall_color") is int wc) room.WallColor = wc;
                        if (a.Str("interior_style") is string ist) room.InteriorStyle = ist;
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
                        var well = m.StairwellOf(new Prop { Uid = -1, Id = a.ReqStr("id"), Level = a.Int("level", 0), X = a.ReqInt("x"), Z = a.ReqInt("z"), Rot = ((a.Int("rot", 0) % 4) + 4) % 4 });
                        if (p == null && well is { Refused: true })
                            throw new McpToolException(well.Trouble == StairTrouble.Wall ? $"the opening upstairs would be cut by a wall of the floor above ({string.Join(" ", well.Walls)})"
                                : $"something stands upstairs where it comes up (tiles {string.Join(" ", well.Blocked)})");
                        if (p == null) throw new McpToolException("it does not fit there (outside the lot, overlapping, in a stairwell, indoor props need a room's floor, outdoor ones open ground)");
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

            r.AddSync("build_roof", "The lot's roof: shape (gable / hip / flat), material (rooftiles / thatch / slate / shingles / shells: scallops, and a snail shell on a round tower), color (Palette.RoofPaint index).", S.Object(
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
                    if (Templates.All.Get(id) is { NeedsSnow: true } && !lot.Snowy) throw new McpToolException($"the template '{id}' is built only in the snow of the north: pick a lot there (lot_list 'snowy', or a plot north of the snow line)");
                    if (!random && Templates.All.Get(id) is { } known && known.Rock != lot.Rock) throw new McpToolException(lot.Rock ? $"in the rock of the halls only the dwarves' homes are carved: {string.Join(", ", Templates.All.All.Where(t => t.Rock).Select(t => t.Id))}, or random"
                        : $"the template '{id}' is carved only out of the rock of the dwarves' halls (lot_list 'halls')");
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
                var o = new JsonObject { ["done"] = ok };
                if (!ok && Build.WhyNot is Refusal no) o["why"] = no.English;
                o["lot"] = Summary(lot);
                return McpToolResult.Json(o);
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
                    return McpToolResult.Json(new JsonObject { ["tool"] = Build.Tool.Id, ["lot"] = Summary(lot) });
                }, mutates: true);

            r.AddSync("build_tool", "Picks the build tool and what it is set to, as the build panel would: tool (" + string.Join(", ", Build.Tools.Select(t => t.Id)) + "; PaintWall is the outside walls, " +
                "PaintInterior the inside ones; Hand: a click chooses a thing, a drag moves furniture; Ladder: stairs and ladders), fence_style (fence | hedge), room_type, room_shape (rect | round), " +
                "prop (picks the tool that places it; + rot, else it turns its back to a wall by itself; + prop_color), opening_color (doors, shutters), fence_color, wall_style / wall_color, interior_style / interior_color (-1: the room type's), " +
                "floor_style / floor_color, level, roof (on or off), walls_low. With a paint tool, pointing at a room (build_pointer move) shows it painted before the click.", S.Object(
                    ("tool", S.Str("Tool.")), ("fence_style", S.Str("fence | hedge")), ("room_type", S.Str("Room type.")), ("room_shape", S.Str("rect | round (towers)", "rect", "round")), ("prop", S.Str("Prop id.")), ("rot", S.Int("Quarter turns.")),
                    ("prop_color", S.Int("Colour, -1 its own.")), ("opening_color", S.Int("Colour, -1 bare wood.")), ("fence_color", S.Int("Colour, -1 its own.")),
                    ("wall_style", S.Str("Wall style.")), ("wall_color", S.Int("Colour.")), ("interior_style", S.Str("Inside walls' finish.")), ("interior_color", S.Int("Colour, -1 the room type's.")),
                    ("floor_style", S.Str("Floor style.")), ("floor_color", S.Int("Colour.")), ("roof", S.Bool("Show the roof.")), ("walls_low", S.Bool("Cut the walls down to look in.")),
                    ("level", S.Int("Floor.", 0, 2))), (c, a) =>
                {
                    if (Build.Lot == null) throw new McpToolException("not in build mode (build_enter)");
                    void Known(string arg, IEnumerable<string> ids)
                    {
                        if (a.Str(arg) is string id && !ids.Contains(id)) throw new McpToolException($"unknown {arg} '{id}': {string.Join(", ", ids)}");
                    }
                    Known("room_type", RoomTypes.All.All.Select(x => x.Id));
                    Known("wall_style", Styles.Walls.Select(x => x.Id).Append(Styles.SnowWall));
                    Known("interior_style", Styles.Interiors.Select(x => x.Id));
                    Known("floor_style", Styles.Floors.Select(x => x.Id));
                    if (a.Str("room_type") is string rt) Build.RoomType = rt;
                    if (a.Str("room_shape") is string rsh) Build.RoundRoom = rsh == "round";
                    if (a.Str("fence_style") is string fst) Build.FenceStyle = fst == "hedge" ? "hedge" : "fence";
                    if (a.OptInt("rot") is int rot) Build.PropRot = ((rot % 4) + 4) % 4;
                    if (a.OptInt("prop_color") is int pc) Build.PropColor = pc;
                    if (a.OptInt("opening_color") is int oc) Build.OpeningColor = oc;
                    if (a.OptInt("fence_color") is int fec) Build.FenceColor = fec;
                    if (a.Str("wall_style") is string ws) Build.WallStyle = ws;
                    if (a.OptInt("wall_color") is int wc) Build.WallColor = wc;
                    if (a.Str("interior_style") is string ist) Build.InteriorStyle = ist;
                    if (a.OptInt("interior_color") is int ic) Build.InteriorColor = ic;
                    if (a.Str("floor_style") is string fs) Build.FloorStyle = fs;
                    if (a.OptInt("floor_color") is int fc) Build.FloorColor = fc;
                    if (a.OptInt("level") is int lv) Build.SetLevel(lv);
                    if (a.Str("tool") is string t && !Build.SetTool(t)) throw new McpToolException($"no tool '{t}' here: {string.Join(", ", Build.Tools.Where(x => x.Offered(Build.Lot)).Select(x => x.Id))}");
                    string prop = a.Str("prop") ?? (string.Equals(a.Str("tool"), "Ladder", StringComparison.OrdinalIgnoreCase) ? "ladder" : a.Has("rot") ? (Build.Tool as PropTool)?.Held : null);
                    if (prop != null && !Build.HoldProp(prop, keepTurn: a.Has("rot"))) throw new McpToolException($"unknown prop '{prop}' (build_catalog)");
                    if (a.Has("roof")) Build.ShowRoof(a.Bool("roof", true));
                    if (a.Has("walls_low")) Build.CutWalls(a.Bool("walls_low", true));
                    Build.RefreshPage();
                    return McpToolResult.Json(new JsonObject { ["tool"] = Build.Tool.Id, ["level"] = Build.Level, ["prop"] = (Build.Tool as PropTool)?.Held });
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

        /// <summary>Every lot's frame.</summary>
        public void Tick(double dt)
        {
            if (world.Player == null) return;
            Vector3 here = world.Player.GlobalPosition, eye = world.Cam.Camera.GlobalPosition;
            // (a few milliseconds a frame for all houses that change)
            long until = System.Diagnostics.Stopwatch.GetTimestamp() + System.Diagnostics.Stopwatch.Frequency * 3 / 1000;
            LotNode next = null;
            for (int i = 0; i < Lots.Count; i++)
            {
                Lots[i].StepSoon(until);
                if (LotNode.Fetches < LotNode.FetchMost && Lots[i].Wanted(eye) && (next == null || Lots[i].DistanceTo(eye) < next.DistanceTo(eye))) next = Lots[i];
            }
            // (one after the other while there is time, as when one comes riding: what the card is sent all at once, one sees on a slow one)
            if (next != null)
            {
                bool near = next.DistanceTo(eye) < LotNode.Hurry;
                if (near || LotNode.Fetches == 0) next.Fetch(gently: !near);
            }
            bool night = world.Time.Night > 0.35f;
            foreach (var lot in Lots) if (!lot.Rock || StepHalls || lot.PlayerInside) lot.Step((float)dt, world, here, eye, night);
        }
    }
}
