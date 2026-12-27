// The tools about what the towns build together (Projects/): what there is and how far it is, founding one, giving for it, the fireworks,
// and for tests going there and setting how much is in the pot.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Projects.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Projects
{
    public sealed partial class ProjectsFeature
    {
        public string StateKey => "projects";
        public JsonNode McpState() => new JsonObject
        {
            ["open"] = IsOpen ? screen.With.P.Id : null, ["choosing"] = Sites.Active, ["soaking"] = soak > 0f,
            ["all"] = new JsonArray(nodes.Values.Select(n => (JsonNode)new JsonObject { ["id"] = n.P.Id, ["kind"] = n.P.Kind.Id, ["share"] = Math.Round(n.P.Share, 3), ["shown"] = Math.Round(n.Shown, 3) }).ToArray()),
        };

        Vector3 Here => world.Player.GlobalPosition;
        bool Reached(ProjectNode n) => new Vector2(n.Board.InteractPoint.X - Here.X, n.Board.InteractPoint.Z - Here.Z).Length() <= n.Board.InteractRadius;

        JsonObject Row(ProjectNode n)
        {
            var p = n.P;
            var o = new JsonObject
            {
                ["project"] = p.Id, ["kind"] = p.Kind.Id, ["name"] = p.Kind.Name, ["where"] = WorldLayout.RegionAt(p.Site.Center), ["x"] = Math.Round(n.BoardStand.X, 1), ["z"] = Math.Round(n.BoardStand.Z, 1),
                ["distance"] = Math.Round(n.BoardStand.DistanceTo(Here)), ["at_its_board"] = Reached(n), ["founded_by"] = p.FounderName, ["finished"] = p.Finished, ["cost"] = p.Cost, ["paid"] = p.Paid, ["left"] = p.Finished ? 0 : p.Left,
                ["you_gave"] = p.GivenBy(Me), ["givers"] = new JsonArray(p.Givers.Take(8).Select(g => (JsonNode)$"{g.Name}: {g.Coins}").ToArray()),
                ["next"] = p.Next is { } next ? new JsonObject { ["what"] = next.Piece.Name, ["coins_more"] = next.Coins } : null,
            };
            if (p.Kind.Pot) o["fireworks"] = ShowAt(p) is double t ? $"going up now ({t:0} of {ShowOf(p).Length:0} s)" : Commons.Lit(p) ? "this evening at nine" : $"not yet: at nine in the evening once the pot is full, or (at least {Commons.LeastShow} coins in it) somebody who gave says so (project_tonight)";
            return o;
        }

        ProjectNode Which(McpArgs a, bool atBoard)
        {
            string q = a.Str("project");
            var n = q != null ? NodeOf(q) ?? nodes.Values.Where(x => x.P.Kind.Id == q || string.Equals(x.P.Kind.Name, q, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.P.Finished ? 1 : 0).FirstOrDefault()
                : nodes.Values.OrderBy(x => x.BoardStand.DistanceTo(Here)).FirstOrDefault();
            if (n == null) throw new McpToolException(q != null ? $"no project '{q}' (project_list)" : "nothing is being built together yet (project_found)");
            if (atBoard && !Reached(n)) throw new McpToolException($"its board is {n.BoardStand.DistanceTo(Here):0} m away: walk up to it first (walk_to x {n.BoardStand.X:0.#}, z {n.BoardStand.Z:0.#})");
            return n;
        }

        async Task Answer(McpCtx c)
        {
            for (int i = 0; i < 900 && Busy; i++) await c.Frames(1);
            await c.Frames(2);
            if (Busy) throw new McpToolException("no answer yet: look at project_list in a moment");
            if (LastWhy != null) throw new McpToolException(LastWhy);
        }

        async Task GoTo(McpCtx c, ProjectNode n)
        {
            Close();
            float yaw = n.GlobalRotation.Y + Mathf.Pi;
            world.Player.Teleport(n.BoardStand + Vector3.Up * 0.1f, yaw);
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
            await c.Frames(6);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("project_list", "What the whole valley builds together: large things nobody pays for alone (a clock tower with a bell and a gallery, hot springs to sit in, an evening of fireworks). Lists those there are (how much is in the pot, " +
                "what comes next and for how many coins more, who gave what, where the board is one gives at: x, z) and the kinds one can found (project_found) with their cost. They go up piece by piece, as far as the money goes; what is finished belongs to everybody.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject
                {
                    ["coins"] = Bag?.Coins ?? 0,
                    ["projects"] = new JsonArray(nodes.Values.OrderBy(n => n.BoardStand.DistanceTo(Here)).Select(n => (JsonNode)Row(n)).ToArray()),
                    ["kinds"] = new JsonArray(ProjectKinds.All.Select(k => (JsonNode)new JsonObject
                    {
                        ["kind"] = k.Id, ["name"] = k.Name, ["what"] = k.About, ["cost"] = Commons.CostOf(k), ["first_stone"] = k.First, ["ground"] = $"{k.Tiles * WorldLayout.Tile:0.#} m a side",
                        ["can_be_founded"] = Commons.Problem(k) is { } why ? why.English : "yes",
                    }).ToArray()),
                }));

            r.Add("project_found", $"Lays the first stone of something to build together (project_list has the kinds): costs the kind's first_stone coins, everybody can give for it from then on. x, z: its middle, on open level ground within {SiteController.Reach:0} m " +
                "of the player, clear of roads, water, houses and plots; turns: which way its front looks (0 north, 1 west, 2 south, 3 east; default toward the road). check=true only says whether it could stand there.", S.Object(
                ("kind", S.Str("clock_tower, hot_springs or fireworks.")), ("x", S.Num("World x.")), ("z", S.Num("World z.")), ("turns", S.Int("0..3.", 0, 3)), ("check", S.Bool("Only look whether it can go there."))), async (c, a) =>
            {
                var k = ProjectKinds.Get(a.ReqStr("kind")) ?? throw new McpToolException("kind is clock_tower, hot_springs or fireworks");
                var at = new P2((float)a.ReqNum("x"), (float)a.ReqNum("z"));
                if (new Vector2(at.X - Here.X, at.Z - Here.Z).Length() > SiteController.Reach) throw new McpToolException($"that is more than {SiteController.Reach:0} m from you: go there first");
                int turns = a.OptInt("turns") ?? 0;
                var s = Commons.SiteOf(k, at, turns);
                if (a.OptInt("turns") == null)
                {
                    var (x0, z0, x1, z1) = Plots.Bounds(s);
                    s = Commons.SiteOf(k, at, Plots.FacingRoad(x0, z0, x1, z1, new P2(Here.X, Here.Z)));
                }
                var why = Why(k, s, out _);
                if (a.Bool("check", false)) return McpToolResult.Json(new JsonObject { ["can_stand_there"] = why == null, ["why_not"] = why?.English, ["x"] = s.Center.X, ["z"] = s.Center.Z, ["turns"] = s.Turns });
                if ((why ?? Found(k, s)) is { } not) throw new McpToolException(not.English);
                await Answer(c);
                return McpToolResult.Json(new JsonObject { ["coins"] = Bag.Coins, ["project"] = Row(NodeOf(LastId)) });
            }, mutates: true);

            r.Add("project_give", "Gives coins for something that is built together, at its board (walk up to it first: project_list has where). More of it stands at once. In a pot of fireworks: the more coins, the bigger the show.", S.Object(
                ("coins", S.Num("How many.", 1, 1000000)), ("project", S.Str("Which (project_list; default the nearest).")), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                var n = Which(a, false);
                if (a.Bool("go", false)) await GoTo(c, n);
                n = Which(a, true);
                if (Give(n.P, (int)a.ReqNum("coins")) is string why) throw new McpToolException(why);
                await Answer(c);
                return McpToolResult.Json(new JsonObject { ["coins"] = Bag.Coins, ["project"] = Row(NodeOf(n.P.Id)) });
            }, mutates: true);

            r.Add("project_tonight", "Says that the fireworks go up this evening at nine with what is in the pot (on=false: not after all). At the stand's board, by somebody who gave something.", S.Object(
                ("on", S.Bool("This evening (default) or not.")), ("project", S.Str("Which (default the nearest).")), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                var n = Which(a, false);
                if (a.Bool("go", false)) await GoTo(c, n);
                n = Which(a, true);
                if (Tonight(n.P, a.Bool("on", true)) is string why) throw new McpToolException(why);
                await Answer(c);
                return McpToolResult.Json(Row(NodeOf(n.P.Id)));
            }, mutates: true);

            r.Add("project_drop", "Gives up something one founded and that is not finished: everybody gets back what they gave. At its board.", S.Object(("project", S.Str("Which (default the nearest).")), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                var n = Which(a, false);
                if (a.Bool("go", false)) await GoTo(c, n);
                n = Which(a, true);
                if (Drop(n.P) is string why) throw new McpToolException(why);
                await Answer(c);
                return McpToolResult.Json(new JsonObject { ["coins"] = Bag?.Coins ?? 0, ["projects"] = nodes.Count });
            }, mutates: true);

            r.Add("project_view", "For tests: shows a project (default the nearest). go: board, side (from a little way off, looking at it), gallery (the tower's), pool (sits down in the hot springs), ladder (at the foot of the scaffold or the gallery's ladder); share: sets how much is paid, 0..1 (by itself, for nothing); " +
                "now: all of it stands at once; page: opens or shuts its page; choose: opens the choosing of a place, kind picks one; show: the fireworks begin now with so many coins. Gives its pieces and triangles.", S.Object(
                ("project", S.Str("Which.")), ("go", S.Str("board, side, gallery, pool or ladder.")), ("share", S.Num("0..1", 0, 1)), ("now", S.Bool("Stands at once.")), ("page", S.Bool("Its page.")), ("choose", S.Bool("The choosing of a place.")), ("kind", S.Str("What to pick there.")),
                ("show", S.Int("Fireworks with so many coins.", 0, 100000))), async (c, a) =>
            {
                if (a.Has("choose"))
                {
                    if (a.Bool("choose", true)) { Enter(); if (a.Str("kind") is string kind) Sites.Pick(ProjectKinds.Get(kind)); } else Sites.Exit();
                    await c.Frames(3);
                    return McpToolResult.Json(McpState());
                }
                var n = Which(a, false);
                if (a.Has("share") && !SharedWorld.Follower)
                {
                    n.P.Paid = (int)Math.Round(a.ReqNum("share") * n.P.Cost);
                    n.P.Done = n.P.Left == 0 && !n.P.Kind.Pot ? Math.Max(1, world.Time.Day) : 0;
                    Set(n.P); Spread(n.P);
                    if (a.Bool("now", false)) n.Now();
                }
                if (a.OptInt("show") is int coins && n.P.Kind.Pot && !SharedWorld.Follower)
                {
                    n.P.Paid = coins;
                    Commons.Light(n.P, world.Time.Day);
                    world.Time.Hour = Commons.ShowHour;
                    Set(n.P); Spread(n.P);
                }
                switch (a.Str("go"))
                {
                    case "board": await GoTo(c, n); break;
                    case "side":
                    {
                        float d = n.P.Kind.Height * 0.9f + 9f;
                        var at = n.ToGlobal(new Vector3(-0.45f * d, 0, -0.9f * d));
                        world.Player.Teleport(world.Terrain.OnGround(at.X, at.Z) + Vector3.Up * 0.1f, 0f);
                        var to = n.GlobalPosition - at;
                        c.W.Cam.Yaw = Mathf.Atan2(-to.X, -to.Z); c.W.Cam.Pitch = -0.12f; c.W.Cam.Snap();
                        await c.Frames(6);
                        break;
                    }
                    case "gallery": world.Player.Teleport(n.ToGlobal(new Vector3(0, ProjectMeshes.GalleryY + 0.1f, -2.45f)), n.GlobalRotation.Y); await c.Frames(4); break;
                    case "pool":
                    {
                        var (at, stand, _) = ProjectMeshes.Soaks().First();
                        world.Player.Teleport(n.ToGlobal(stand), n.GlobalRotation.Y);
                        await c.Frames(4);
                        var seat = Seats.Near(n.ToGlobal(at), 8f).Where(s => s.Name == "hot spring").OrderBy(s => s.At.DistanceTo(n.ToGlobal(at))).FirstOrDefault();
                        if (seat == null || !world.Player.SitOn(seat)) throw new McpToolException("there is no water to sit in yet");
                        await c.Frames(4);
                        break;
                    }
                    case "ladder":
                    {
                        var l = Ladders.All.Where(x => x.Name?.StartsWith(n.P.Id + ":", StringComparison.Ordinal) == true).OrderBy(x => x.Foot.Y).ThenBy(x => x.Name).FirstOrDefault() ?? throw new McpToolException("no ladder there now");
                        var back = new Vector3(Mathf.Sin(l.Yaw), 0, Mathf.Cos(l.Yaw)) * 0.5f;
                        world.Player.Teleport(l.Foot + back + Vector3.Up * 0.05f, l.Yaw);
                        c.W.Cam.Yaw = l.Yaw; c.W.Cam.Snap();
                        await c.Frames(4);
                        break;
                    }
                }
                if (a.Has("page")) { if (a.Bool("page", true)) Open(n); else Close(); await c.Frames(4); }
                var o = Row(n);
                o["shown"] = Math.Round(n.Shown, 3); o["busy"] = n.Busy; o["pieces"] = string.Join(" ", n.Pieces); o["triangles"] = n.Triangles;
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
