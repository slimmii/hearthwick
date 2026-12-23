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
using Hearthwick.Core;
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
        public PlotController Mode { get; private set; }
        GameWorld world;
        int nextId = 1;
        readonly Random names = new();
        /// <summary>Makes the id of a new plot when set (multiplayer: ids no other player's plot can have).</summary>
        public Func<string> NewId;

        LotsFeature Lots => world.Feature<LotsFeature>();

        public void Init(GameWorld w)
        {
            world = w;
            Mode = new PlotController(this) { Name = "PlotController" };
            AddChild(Mode);
        }

        public override void _ExitTree()
        {
            // the world map is static: leave it as generated
            foreach (var s in Sites) WorldLayout.RemoveLot(s);
        }

        public void Tick(double dt)
        {
            if (world.Mode != GameMode.Play || !GameInput.JustPressed(GameInput.Plot)) return;
            if (world.Player.Riding != null) { world.Toast(Loc.T("Hop off first, then press P to mark out a plot")); return; }
            if (world.Player.Diving && !world.Player.Mermaid) { world.Toast(Loc.T("Not while holding your breath: only a mermaid can build down here")); return; }
            Mode.Enter();
        }

        // ---- making and removing plots

        /// <summary>A name no lot has yet.</summary>
        public string NewName()
        {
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
            problem = Plots.Why(s, world.HF, out float pad);
            if (problem != null) return null;
            s.Id = NewId?.Invoke() ?? $"plot_{nextId++}";
            s.Name = string.IsNullOrWhiteSpace(name) ? NewName() : name.Trim();
            s.Region = WorldLayout.TownAt(s.Center)?.Name ?? s.Name;
            s.Custom = true;
            var lot = Add(s, pad);
            Events.Emit(Events.PlotAdded, s);
            Events.Emit(Events.LotChanged, lot);
            return lot;
        }

        /// <summary>Puts a plot someone else marked out into this world (multiplayer), as it was described (Describe).</summary>
        public LotNode Place(JsonObject o)
        {
            var s = SiteFrom(o);
            if (s == null || WorldLayout.FindLot(s.Id) != null) return null;
            var lot = Add(s, (float?)o["pad"] ?? world.HF.Height(s.Center.X, s.Center.Z));
            return lot;
        }

        /// <summary>A plot as its save entry (also what other players get when it is marked out).</summary>
        public JsonObject Describe(LotSite s) => new()
        {
            ["id"] = s.Id, ["name"] = s.Name, ["x"] = s.Center.X, ["z"] = s.Center.Z, ["w"] = s.Width, ["d"] = s.Depth,
            ["turns"] = s.Turns, ["pad"] = world.HF.LotHeight[s.Id],
        };

        static LotSite SiteFrom(JsonObject o)
        {
            var s = new LotSite
            {
                Id = (string)o["id"], Name = (string)o["name"], Center = new P2((float)o["x"], (float)o["z"]),
                Width = (int)o["w"], Depth = (int)o["d"], Turns = (int)o["turns"], Custom = true,
            };
            if (string.IsNullOrEmpty(s.Id)) return null;
            s.Region = WorldLayout.TownAt(s.Center)?.Name ?? s.Name;
            return s;
        }

        LotNode Add(LotSite s, float pad, bool collision = true)
        {
            world.HF.LotHeight[s.Id] = pad;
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
            Plots.Stamp(world.HF, Sites, range);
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

        /// <summary>Everybody under a node that is moved by the physics (the engine's own search: going through the tree from C# took
        /// a tenth of a second).</summary>
        static IEnumerable<CharacterBody3D> Bodies(Node n) => n.FindChildren("*", nameof(CharacterBody3D), true, false).OfType<CharacterBody3D>();

        // ---- new game / save / load

        public void NewGame() => Clear();

        public JsonNode Save()
        {
            var arr = new JsonArray();
            foreach (var s in Sites) arr.Add(Describe(s));
            return new JsonObject { ["next"] = nextId, ["plots"] = arr };
        }

        public void Load(JsonNode data)
        {
            Clear();
            nextId = (int?)data?["next"] ?? 1;
            foreach (var n in data?["plots"] as JsonArray ?? new JsonArray())
            {
                if (n is not JsonObject o) continue;
                var s = SiteFrom(o);
                if (s == null || WorldLayout.FindLot(s.Id) != null) continue;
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
            ["ok"] = problem == null, ["problem"] = problem,
        };

        static JsonObject RectArgs => S.Object(
            ("from", S.Arr("[x, z] world metres: one corner.", S.Num("c"))), ("to", S.Arr("[x, z]: the opposite corner.", S.Num("c"))),
            ("turns", S.Int("Which way the front faces (0 north, 1 west, 2 south, 3 east); default toward the nearest road.", 0, 3)),
            ("name", S.Str("The plot's name (default: a made-up one).")));

        LotSite RectArg(McpArgs a)
        {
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
                    var why = Plots.Problem(s, world.HF, out float pad);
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
                "the others: marks out a rectangle), click or move. Points are [x, z] in world metres, on the ground.", S.Object(
                    ("action", S.Str("drag | click | move", "drag", "click", "move")), ("points", S.Arr("[[x, z], ...]", S.Any("point"))),
                    ("seconds", S.Num("Drag duration.", 0, 10))), async (c, a) =>
                {
                    if (!Mode.Active) throw new McpToolException("not in plot mode (plot_mode)");
                    var pts = new List<Vector2>();
                    foreach (var n in a.Arr("points") ?? throw new McpToolException("missing points"))
                    {
                        var (x, z) = McpArgs.Point(n, "points");
                        pts.Add(world.Cam.Camera.UnprojectPosition(new Vector3((float)x, world.HF.Height((float)x, (float)z), (float)z)));
                    }
                    await CoreTools.Pointer(c, a.Str("action", "drag"), pts, a.Num("seconds", 0.6));
                    return McpToolResult.Json(McpState() as JsonObject);
                }, mutates: true);
        }
    }
}
