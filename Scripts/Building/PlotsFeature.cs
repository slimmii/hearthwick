// Plots the player marks out on open ground (P, or the pause menu): the plots themselves (each a lot like the village's,
// with its sign, stakes and build mode, LotsFeature), their flat pads in the terrain (stamped by World/Plots.cs; the
// features that put things on the ground follow through Events.GroundChanged), saving them, plot mode (PlotController)
// and the MCP tools. Where a plot may go is decided in World/Plots.cs.
//
// Order 95: before the lots (100), so on loading a save the plots are back in the world before the lots read what is
// built on them.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Dwarves.Model;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Building
{
    [GameFeature("plots", 95)]
    public sealed partial class PlotsFeature : Node3D, IGameFeature, IMcpState, IActionSource
    {
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (w.Player.Riding == null && w.Player.Seated == null && (!w.Player.Swimming || w.Player.Mermaid) && !w.Player.OnCliff)
                yield return PlayerAction.Page(GameInput.Plot, Loc.T("Plots"), "hammer", 14);
        }

        /// <summary>The player's plots, in the order they were made.</summary>
        public readonly List<LotSite> Sites = new();
        /// <summary>Ground levelled for something that is no lot to build on (what the towns build together: Projects/): it is kept off as a plot is.</summary>
        public readonly List<LotSite> Grounds = new();
        public PlotController Mode { get; private set; }
        GameWorld world;
        int nextId = 1;
        readonly Random names = new();
        /// <summary>Makes the id of a new plot when set (multiplayer: ids no other player's plot can have).</summary>
        public Func<string> NewId;

        LotsFeature Lots => world.Feature<LotsFeature>();
        HallsFeature Halls => world.Feature<HallsFeature>();
        static readonly string[] RockFirst = { "Copper", "Ember", "Granite", "Lantern", "Flint", "Deep", "Anvil", "Quartz", "Iron", "Candle", "Garnet", "Hammer" }, RockLast = { "hollow", "rest", "delve", "hearth", "nook", "den", "hold", "gallery" };

        public void Init(GameWorld w)
        {
            world = w;
            Mode = new PlotController(this) { Name = "PlotController" };
            AddChild(Mode);
        }

        public override void _ExitTree()
        {
            GroundWork.Forget();
            // the world map is static: leave it as generated
            foreach (var s in Sites.Concat(Grounds)) WorldLayout.RemoveLot(s);
        }

        public void Tick(double dt)
        {
            GroundWork.Step();
            if (world.Mode != GameMode.Play || !GameInput.JustPressed(GameInput.Plot)) return;
            if (world.Player.Riding != null) { world.Toast(Loc.T("Hop off first, then press P to mark out a plot")); return; }
            if (world.Player.Diving && !world.Player.Mermaid) { world.Toast(Loc.T("Not while holding your breath: only a mermaid can build down here")); return; }
            Mode.Enter();
        }

        // ---- making and removing plots

        /// <summary>A name no lot has yet.</summary>
        public string NewName(bool rock = false)
        {
            for (int i = 0; i < 40 && rock; i++)
            {
                var n = RockFirst[names.Next(RockFirst.Length)] + RockLast[names.Next(RockLast.Length)];
                if (!Lots.Lots.Exists(l => l.Site.Name == n)) return n;
            }
            for (int i = 0; i < 40; i++)
            {
                var n = WorldLayout.RandomLotName(names);
                if (!WorldLayout.Lots.Exists(l => l.Name == n)) return n;
            }
            return WorldLayout.RandomLotName(names) + " " + nextId;
        }

        /// <summary>Puts a plot where `s` says (from Plots.Make) if it may go there; returns its lot, or null and why not.</summary>
        public LotNode Create(LotSite s, string name, out Plots.Reason? problem)
        {
            float pad = 0f;
            if (!s.Halls) problem = Plots.Why(s, world.HF, out pad);
            else if (Halls?.Plan is not { } plan) problem = new Plots.Reason(Loc.N("There is no rock to carve here"));
            else { problem = plan.Problem(s, Halls.Rooms.Select(l => l.Site)); pad = plan.StreetOf(s); }
            if (problem != null) return null;
            s.Id = NewId?.Invoke() ?? $"plot_{nextId++}";
            s.Name = string.IsNullOrWhiteSpace(name) ? NewName(s.Halls) : name.Trim();
            s.Region = s.Halls ? HallsPlan.Name : WorldLayout.TownAt(s.Center)?.Name ?? s.Name;
            s.Custom = true;
            var lot = Add(s, pad);
            if (s.Halls) { RockStyle.Hollow(lot.Model); Halls.Dig(lot); }
            Events.Emit(Events.PlotAdded, s);
            Events.Emit(Events.LotChanged, lot);
            return lot;
        }

        /// <summary>Puts a plot someone else marked out into this world (multiplayer), as it was described (Describe).</summary>
        public LotNode Place(JsonObject o)
        {
            var s = SiteFrom(o);
            if (s == null || Lots.Find(s.Id) != null || s.Halls && Halls?.Plan == null) return null;
            var lot = Add(s, (float?)o["pad"] ?? world.HF.Height(s.Center.X, s.Center.Z));
            if (s.Halls) Halls.Dig(lot);
            return lot;
        }

        /// <summary>A plot as its save entry (also what other players get when it is marked out).</summary>
        public JsonObject Describe(LotSite s)
        {
            var o = Ground(s);
            if (s.Halls) o["halls"] = true;   // (rock carved out in the dwarves' halls)
            return o;
        }

        JsonObject Ground(LotSite s) => new()
        {
            ["id"] = s.Id, ["name"] = s.Name, ["x"] = s.Center.X, ["z"] = s.Center.Z, ["w"] = s.Width, ["d"] = s.Depth,
            ["turns"] = s.Turns, ["pad"] = world.HF.LotHeight[s.Id],
        };

        static LotSite SiteFrom(JsonObject o)
        {
            var s = new LotSite
            {
                Id = (string)o["id"], Name = (string)o["name"], Center = new P2((float)o["x"], (float)o["z"]),
                Width = (int)o["w"], Depth = (int)o["d"], Turns = (int)o["turns"], Custom = true, Halls = (bool?)o["halls"] ?? false,
            };
            if (string.IsNullOrEmpty(s.Id)) return null;
            s.Region = s.Halls ? HallsPlan.Name : WorldLayout.TownAt(s.Center)?.Name ?? s.Name;
            return s;
        }

        LotNode Add(LotSite s, float pad, bool collision = true)
        {
            world.HF.LotHeight[s.Id] = pad;
            if (s.Halls) { Sites.Add(s); return Lots.AddLot(s); }   // (nothing of the ground over it changes, nor does the map)
            GroundWork.Finish();
            WorldLayout.AddLot(s);
            Sites.Add(s);
            Reground(Plots.SampleRange(world.HF, s), collision);
            return Lots.AddLot(s);
        }

        /// <summary>Takes a plot away (whatever is built on it too) and gives the land back as it was.</summary>
        public void Remove(LotSite s)
        {
            if (!Sites.Contains(s)) return;
            Remove(s, true);
            Events.Emit(Events.PlotRemoved, s);
        }

        void Remove(LotSite s, bool collision)
        {
            if (!Sites.Contains(s)) return;
            var node = Lots.Find(s.Id);
            if (node != null) Lots.RemoveLot(node);
            Sites.Remove(s);
            if (s.Halls) { world.HF.LotHeight.Remove(s.Id); return; }
            GroundWork.Finish();
            WorldLayout.RemoveLot(s);
            Reground(Plots.SampleRange(world.HF, s), collision);
            world.HF.LotHeight.Remove(s.Id);
        }

        /// <summary>Levels the ground of a site (Plots.Why says where it may go) and keeps it, without a lot on it. collision: false when more
        /// follow (then Terrain.CommitCollision).</summary>
        public void AddGround(LotSite s, float pad, bool collision = true)
        {
            GroundWork.Finish();
            world.HF.LotHeight[s.Id] = pad;
            WorldLayout.AddLot(s);
            Grounds.Add(s);
            Reground(Plots.SampleRange(world.HF, s), collision);
        }

        public void RemoveGround(LotSite s, bool collision = true)
        {
            if (!Grounds.Remove(s)) return;
            GroundWork.Finish();
            WorldLayout.RemoveLot(s);
            Reground(Plots.SampleRange(world.HF, s), collision);
            world.HF.LotHeight.Remove(s.Id);
        }

        void Clear()
        {
            Mode.Exit();
            nextId = 1;
            if (Sites.Count == 0) return;
            foreach (var s in Sites.ToList()) Remove(s, collision: false);
            world.Terrain.CommitCollision();
        }

        /// <summary>Restamps the pads over a range of samples, redraws the ground there and tells the features that put
        /// things on it; anyone who ends up under the new ground is lifted onto it.</summary>
        void Reground((int X0, int Z0, int X1, int Z1) range, bool collision = true)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var change = new GroundChange(world.HF, range);
            Plots.Stamp(world.HF, Grounds.Count == 0 ? Sites : Sites.Concat(Grounds).ToList(), range);
            long tStamp = sw.ElapsedMilliseconds;
            world.Terrain.Refresh(range, collision);
            long tTerrain = sw.ElapsedMilliseconds;
            Events.Emit(Events.GroundChanged, change);
            long tEvents = sw.ElapsedMilliseconds;
            foreach (var body in Bodies(world))
            {
                var p = body.GlobalPosition;
                if (!change.Contains(p.X, p.Z)) continue;
                float g = world.HF.Height(p.X, p.Z);
                if (p.Y < g + 0.05f) body.GlobalPosition = new Vector3(p.X, g + 0.1f, p.Z);
            }
            GD.Print($"[plots] ground changed over {range.X1 - range.X0 + 1} x {range.Z1 - range.Z0 + 1} samples in {sw.ElapsedMilliseconds} ms (pads {tStamp}, terrain {tTerrain - tStamp}, the rest {tEvents - tTerrain})");
        }

        /// <summary>Everybody in the world that is moved by the physics (the engine's own search: going through the tree from C# took
        /// a tenth of a second), but not looked for among the ten thousands of nodes where nobody is.</summary>
        static IEnumerable<CharacterBody3D> Bodies(GameWorld w)
        {
            foreach (var n in w.GetChildren())
            {
                if (n is Terrain or Vegetation or WorldDecor or LotsFeature) continue;
                if (n is CharacterBody3D own) yield return own;
                foreach (var b in n.FindChildren("*", nameof(CharacterBody3D), true, false)) if (b is CharacterBody3D body) yield return body;
            }
        }

        // ---- new game / save / load

        public void NewGame() => Clear();
        public void Load(JsonNode data) { foreach (var _ in Loading(data)) { } }

        public JsonNode Save()
        {
            var arr = new JsonArray();
            foreach (var s in Sites) arr.Add(Describe(s));
            return new JsonObject { ["next"] = nextId, ["plots"] = arr };
        }

        /// <summary>A plot at a time.</summary>
        public IEnumerable<float> Loading(JsonNode data)
        {
            Clear();
            nextId = (int?)data?["next"] ?? 1;
            var plots = data?["plots"] as JsonArray ?? new JsonArray();
            for (int i = 0; i < plots.Count; i++)
            {
                yield return i / (float)plots.Count;
                var n = plots[i];
                if (n is not JsonObject o) continue;
                var s = SiteFrom(o);
                if (s == null || WorldLayout.FindLot(s.Id) != null || Sites.Exists(x => x.Id == s.Id)) continue;
                // (a world whose mountain has no halls: another seed's save)
                if (s.Halls && HallsPlan.Get(world.HF) == null) continue;
                Add(s, (float?)o["pad"] ?? world.HF.Height(s.Center.X, s.Center.Z), collision: false);
            }
            if (Sites.Count > 0) world.Terrain.CommitCollision();
        }

        // ---- MCP

        public string StateKey => "plots";

        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Sites.Count,
            ["mode"] = Mode.Active,
            ["candidate"] = Mode.Candidate is LotSite c ? Describe(c, Mode.Problem) : null,
        };

        static JsonObject Describe(LotSite s, string problem) => new()
        {
            ["center"] = new JsonArray(s.Center.X, s.Center.Z), ["w"] = s.Width, ["d"] = s.Depth, ["turns"] = s.Turns,
            ["front_faces"] = new JsonArray(WorldLayout.FrontDir(s.Turns).X, WorldLayout.FrontDir(s.Turns).Z),
            ["halls"] = s.Halls, ["ok"] = problem == null, ["problem"] = problem,
        };

        static JsonObject RectArgs => S.Object(
            ("from", S.Arr("[x, z] world metres: one corner.", S.Num("c"))), ("to", S.Arr("[x, z]: the opposite corner.", S.Num("c"))),
            ("halls", S.Obj("In place of from / to: a stretch of rock in the dwarves' halls to carve out.", ("side", S.Int("The side of the hall (1 or -1).")), ("terrace", S.Int("Which street: 0 the lowest.", 0, 2)),
                ("along", S.Int("Tiles along the street from its beginning, 0 to 63 (a bay is 8).")), ("tiles", S.Int("So many tiles along the street.")), ("deep", S.Int("So many tiles into the rock (at most 7).")))),
            ("turns", S.Int("Which way the front faces (0 north, 1 west, 2 south, 3 east); default toward the nearest road.", 0, 3)),
            ("name", S.Str("The plot's name (default: a made-up one).")));

        LotSite RectArg(McpArgs a)
        {
            if (a.Obj("halls") is JsonObject h)
            {
                if (Halls?.Plan is not { } plan) throw new McpToolException("this world has no halls");
                return plan.Site((int?)h["side"] == -1 ? -1 : 1, (int?)h["terrace"] ?? 0, (int?)h["along"] ?? 0, (int?)h["tiles"] ?? 8, (int?)h["deep"] ?? HallsPlan.Deep);
            }
            var (x0, z0) = McpArgs.Point(a.Arr("from") ?? throw new McpToolException("missing 'from' [x, z]"), "from");
            var (x1, z1) = McpArgs.Point(a.Arr("to") ?? throw new McpToolException("missing 'to' [x, z]"), "to");
            var (tx0, tz0) = Plots.TileAt((float)Math.Min(x0, x1), (float)Math.Min(z0, z1));
            var (tx1, tz1) = Plots.TileAt((float)Math.Max(x0, x1) - 0.01f, (float)Math.Max(z0, z1) - 0.01f);
            float wx0 = tx0 * WorldLayout.Tile, wz0 = tz0 * WorldLayout.Tile, wx1 = (tx1 + 1) * WorldLayout.Tile, wz1 = (tz1 + 1) * WorldLayout.Tile;
            var pp = world.Player.GlobalPosition;
            int turns = a.OptInt("turns") ?? Plots.FacingRoad(wx0, wz0, wx1, wz1, new P2(pp.X, pp.Z));
            return Plots.Make(tx0, tz0, tx1, tz1, turns);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("plot_mode", "Opens plot mode (as pressing P: a view from above to drag out a new plot) or closes it (open=false).",
                S.Object(("open", S.Bool("Open (default) or close."))), async (c, a) =>
                {
                    if (a.Bool("open", true)) { if (world.Mode == GameMode.Play) Mode.Enter(); }
                    else Mode.Exit();
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["mode"] = world.Mode.ToString() });
                }, mutates: true);

            r.AddSync("plot_check", "Could a plot go over a rectangle of ground (snapped to the 1.5 m tiles)? Says why not, its size in tiles and " +
                "which way it would face.", RectArgs, (c, a) =>
                {
                    var s = RectArg(a);
                    float pad = 0f;
                    var why = s.Halls ? Halls.Plan.Problem(s, Halls.Rooms.Select(l => l.Site))?.English : Plots.Problem(s, world.HF, out pad);
                    var o = Describe(s, why);
                    o["pad_height"] = pad;
                    return McpToolResult.Json(o);
                });

            r.AddSync("plot_create", "Marks out a plot over a rectangle of ground (snapped to the 1.5 m tiles) straight away (no plot mode): " +
                "levels its ground and puts up its sign. Fails with the reason when it cannot go there.", RectArgs, (c, a) =>
                {
                    var lot = Create(RectArg(a), a.Str("name"), out var why) ?? throw new McpToolException(why?.English);
                    var o = LotsFeature.Summary(lot);
                    o["center"] = McpCtx.V3(lot.CenterWorld);
                    o["sign"] = McpCtx.V3(lot.InteractPoint);
                    return McpToolResult.Json(o);
                }, mutates: true);

            r.AddSync("plot_remove", "Removes one of the player's plots (and whatever is built on it); the ground goes back as it was.",
                S.Object(("lot", S.Str("The plot's lot id (lot_list, custom=true)."))), (c, a) =>
                {
                    var s = Sites.FirstOrDefault(x => x.Id == a.ReqStr("lot")) ?? throw new McpToolException("not one of the player's plots");
                    Remove(s);
                    return McpToolResult.Json(new JsonObject { ["removed"] = s.Id, ["plots"] = Sites.Count });
                }, mutates: true);

            r.Add("plot_pointer", "In plot mode, uses the mouse as a player would at world points: action drag (from the first point through " +
                "the others: marks out a rectangle), click or move. Points are [x, z] in world metres, on the ground; in the dwarves' halls [along, deep] in tiles of the street that is " +
                "laid open (deep -1: the face of the rock); street [side, terrace] opens another one first.", S.Object(
                    ("action", S.Str("drag | click | move", "drag", "click", "move")), ("points", S.Arr("[[x, z], ...]", S.Any("point"))),
                    ("seconds", S.Num("Drag duration.", 0, 10)), ("street", S.Arr("[side (1 or -1), terrace (0 to 2)]", S.Any("number")))), async (c, a) =>
                {
                    if (!Mode.Active) throw new McpToolException("not in plot mode (plot_mode)");
                    if (a.Arr("street") is { Count: 2 } st && Mode.Rock) { Mode.GoTo((int)st[0] < 0 ? -1 : 1, Math.Clamp((int)st[1], 0, HallsPlan.Terraces - 1)); await c.Frames(4); }
                    var pts = new List<Vector2>();
                    foreach (var n in a.Arr("points") ?? throw new McpToolException("missing points"))
                    {
                        var (x, z) = McpArgs.Point(n, "points");
                        pts.Add(world.Cam.Camera.UnprojectPosition(Mode.Rock ? Mode.RockPoint((float)x, (float)z) : new Vector3((float)x, world.HF.Height((float)x, (float)z), (float)z)));
                    }
                    await CoreTools.Pointer(c, a.Str("action", "drag"), pts, a.Num("seconds", 0.6));
                    return McpToolResult.Json(McpState() as JsonObject);
                }, mutates: true);
        }
    }
}
