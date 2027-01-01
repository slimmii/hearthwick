// The gliding contest over MCP: the flights and the book, beginning one, flying from column to column (an agent's way to steer, and a test's), giving up;
// and for tests going to places, writing in the book, opening the page.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Soaring.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Soaring
{
    public sealed partial class SoaringFeature
    {
        static double Bearing(float yaw) => Math.Round(Mathf.PosMod(-Mathf.RadToDeg(yaw), 360f));

        public string StateKey => "soaring";
        public JsonNode McpState() => new JsonObject
        {
            ["page_open"] = IsOpen, ["busy"] = Busy, ["flight"] = RunState(), ["may_go_back_up"] = MayRise, ["falka"] = Falka == null ? null : Falka.Flying ? "flying" : Falka.Busy ? "on her mark" : Falka.Away ? "where she came down" : "on the platform",
            ["last"] = Result is { } r ? new JsonObject { ["kind"] = r.Kind.Id, ["metres"] = r.Metres, ["hers"] = r.Hers, ["won"] = r.Won, ["columns"] = r.Caught, ["coins"] = r.Coins, ["your_best"] = r.Book?.Better, ["record"] = r.Book?.Record, ["place_on_the_board"] = r.Book?.Place } : null,
        };

        JsonNode RunState()
        {
            if (Run is not { } r) return null;
            var me = world.Player.GlobalPosition;
            return new JsonObject
            {
                ["kind"] = r.Kind.Id, ["phase"] = r.Phase.ToString(), ["seconds"] = Math.Round(r.T, 1), ["metres"] = Math.Round(r.Metres), ["hers"] = Math.Round(r.HerMetres), ["she_is_down"] = r.SheIsDown, ["columns_flown_through"] = r.Caught,
                ["height_over_ground"] = Math.Round(me.Y - world.Terrain.HeightAt(me)), ["heading"] = Bearing(world.Player.Facing),
                ["columns_ahead"] = new JsonArray(r.Ahead().Take(9).Select(u =>
                {
                    var d = u.Now(Mathf.Max(0f, r.T)) - new P2(me.X, me.Z);
                    return (JsonNode)new JsonObject { ["column"] = u.Index, ["band"] = u.Band, ["distance"] = Math.Round(d.Length), ["bearing"] = Bearing(Mathf.Atan2(-d.X, -d.Z)), ["wanders"] = u.Drift > 0f ? u.Drift : null };
                }).ToArray()),
            };
        }

        async Task GoTo(McpCtx c, Vector3 at, float yaw)
        {
            Close();
            Quit();
            world.Player.Teleport(at + Vector3.Up * 0.1f, yaw);
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
            await c.Frames(6);
        }

        async Task AtFalka(McpCtx c, bool go)
        {
            if (Spot == null) throw new McpToolException("there is no gliding contest in this world");
            if (go) await GoTo(c, CustomerAt, KeeperYaw + Mathf.Pi);
            if (!AtKeeper(6.5f)) throw new McpToolException(Falka.Away ? $"{SoarKinds.Keeper} is not back on her platform yet" : $"stand with {SoarKinds.Keeper} on her platform first ({CustomerAt.X:0}, {CustomerAt.Z:0}, on the highest summit)");
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("soar_list", "The gliding contest on the highest summit: where Falka's platform is, the flights one can challenge her to (the purse for whoever comes down beyond her, why not now), the farthest flights of each, and the one you are on. Every 100 metres from the platform are worth a coin.", S.Object(("limit", S.Num("How many names of each (default 5)."))), (c, a) =>
            {
                int most = (int)a.Num("limit", 5);
                var me = world.Player.GlobalPosition;
                return McpToolResult.Json(new JsonObject
                {
                    ["platform"] = Spot == null ? null : new JsonObject { ["keeper"] = SoarKinds.Keeper, ["summit"] = WorldLayout.Peaks[0].Name, ["x"] = Math.Round(CustomerAt.X, 1), ["y"] = Math.Round(CustomerAt.Y, 1), ["z"] = Math.Round(CustomerAt.Z, 1), ["distance"] = Math.Round(CustomerAt.DistanceTo(me), 1), ["course"] = Bearing(Spot.Course), ["metres_flying_straight_on"] = Math.Round(Spot.Far) },
                    ["flights"] = new JsonArray(SoarKinds.All.Select(k => (JsonNode)new JsonObject
                    {
                        ["kind"] = k.Id, ["name"] = k.Name, ["about"] = k.About, ["purse"] = k.Purse, ["pays_half_now"] = Halved(k), ["why_not_now"] = Problem(k),
                        ["farthest"] = new JsonArray(Book.Of(k.Id).Take(most).Select((e, i) => (JsonNode)new JsonObject { ["place"] = i + 1, ["name"] = e.Name, ["metres"] = e.Best, ["flown"] = e.Times, ["won"] = e.Won, ["me"] = e.Key == Me }).ToArray()),
                    }).ToArray()),
                    ["flight"] = RunState(),
                });
            });

            r.Add("soar_start", "Begins a flight against Falka (on her platform on the highest summit): gosling, falcon or eagle. You both leap off with a racing wing; whoever comes down the farthest from the platform wins. It waits till you are in the air. Then fly from column to column of rising air with soar_fly: each lifts you once, and a wing that is higher gets farther. One comes about every 15 seconds, so go on at once.", S.Object(("kind", S.Str("gosling, falcon or eagle (default gosling).")), ("go", S.Bool("Go there first."))), async (c, a) =>
            {
                var k = SoarKinds.Get(a.Str("kind") ?? "gosling") ?? throw new McpToolException("kind must be one of " + string.Join(", ", SoarKinds.All.Select(x => x.Id)));
                await AtFalka(c, a.Bool("go", false));
                if (Start(k) is string why) throw new McpToolException(why);
                var run = Run;
                await c.WaitUntil(() => Run != run || run.Phase == SoarPhase.Air, 20, "the leap");
                if (Run != run) throw new McpToolException("the flight did not begin");
                // (toward the nearest column till told otherwise)
                world.Player.GlideTo = Spot.Course;
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("soar_fly", "In a flight against Falka: steers to a column of rising air (column: its number in columns_ahead) and waits till you have flown through it or past it; or with bearing flies that way for so many seconds. With neither: to the nearest column ahead. Tells what lies ahead then. The flight ends where you land, and says what it came to.", S.Object(("column", S.Num("The number of a column ahead.")), ("bearing", S.Num("Or: fly this way (compass degrees).")), ("seconds", S.Num("How long with bearing (default 8).")), ("fast", S.Bool("On the speed bar: faster, and it sinks a lot more."))), async (c, a) =>
            {
                if (Run is not { } run) throw new McpToolException("you are not on a flight (soar_start)");
                var p = world.Player;
                await c.WaitUntil(() => Run != run || run.Phase != SoarPhase.Count && run.Phase != SoarPhase.Run, 20, "the leap");
                if (a.OptNum("bearing") is double deg)
                {
                    p.GlideTo = -Mathf.DegToRad((float)deg);
                    double end = Clock + Math.Clamp(a.Num("seconds", 8), 1, 60);
                    while (Run == run && run.Phase == SoarPhase.Air && Clock < end) await c.Frames(2);
                }
                else
                {
                    Updraft to = a.OptNum("column") is double n ? run.Ahead().FirstOrDefault(u => u.Index == (int)n) ?? throw new McpToolException("there is no such column ahead (game_state.soaring, columns_ahead)")
                        : run.Ahead().Where(u => { float off = Mathf.Abs(Mathf.AngleDifference(p.Facing, run.To(u))); return off < 1.1f; }).FirstOrDefault();
                    if (to == null) { p.GlideTo = Spot.Course; for (int i = 0; i < 240 && Run == run && run.Phase == SoarPhase.Air; i++) await c.Frames(2); }
                    while (to != null && Run == run && run.Phase == SoarPhase.Air && !run.Lift.Spent(to) && Spot.Metres(to.At.X, to.At.Z) > run.Metres - 12f)
                    {
                        p.GlideTo = run.To(to);
                        await c.Frames(1);
                    }
                    if (Run == run && run.Phase == SoarPhase.Air) p.GlideTo = p.Facing;
                }
                // (down: till she is as well, and the book is written)
                if (Run == run && run.Phase == SoarPhase.Down) await c.WaitUntil(() => Run != run, 12, "Falka to come down");
                for (int f = 0; f < 120 && Run == null && Result is { Book: null }; f++) await c.Frames(1);
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 120);

            r.Add("soar_leave", "Gives up the flight you are on: it pays nothing (in the air the wing folds: you fall).", S.Object(), async (c, a) =>
            {
                if (Run == null) throw new McpToolException("you are not on a flight");
                GiveUp();
                await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("soar_view", "For tests: go: falka, platform (its middle, facing out), board, lip, summit (the gangway before one) or back (seen from behind); open: the page (false shuts it), kind: the flight picked there; enter: writes so many metres into the book (with name, kind, won); clear: empties the book; up: taken back up as with T.", S.Object(
                ("go", S.Str("falka, platform, board, lip, summit or back.")), ("open", S.Bool("Open or shut the page.")), ("kind", S.Str("A flight.")), ("enter", S.Num("Metres.")), ("name", S.Str("Whose.")), ("won", S.Bool("Won it.")), ("clear", S.Bool("Empties the book.")), ("up", S.Bool("Back up."))), async (c, a) =>
            {
                if (Spot == null) throw new McpToolException("there is no gliding contest in this world");
                var k = SoarKinds.Get(a.Str("kind") ?? "gosling") ?? throw new McpToolException("no such flight");
                if (a.Bool("clear", false)) { Book.Read(null); Revision++; }
                if (a.OptNum("enter") is double far) { string n = a.Str("name"); Book.Enter(k.Id, n == null ? Me : "test:" + n, n ?? world.Player.Appearance.Name, (int)far, a.Bool("won", false), world.Time.Day); Revision++; }
                float summit = Spot.Yaw + Spot.Hand * Mathf.Pi * 0.5f;
                switch (a.Str("go"))
                {
                    case null: break;
                    case "falka": await GoTo(c, CustomerAt, KeeperYaw + Mathf.Pi); break;
                    case "platform": await GoTo(c, On(new P2(0f, -5f)), Spot.Yaw); break;
                    case "lip": await GoTo(c, On(new P2(0f, -11.3f)), Spot.Yaw); break;
                    case "board": await GoTo(c, Put(new P2(SoarSpot.Board.X + 2.6f, SoarSpot.Board.Z)), summit + Mathf.Pi); break;
                    case "summit": { var p = Spot.Place(new P2(SoarSpot.HalfW + 3.4f, SoarMeshes.WayZ)); await GoTo(c, new Vector3(p.X, world.HF.Height(p.X, p.Z) + 0.3f, p.Z), summit + Mathf.Pi); break; }
                    case "back": await GoTo(c, On(new P2(0f, -0.6f)), Spot.Yaw); break;
                    default: throw new McpToolException("go must be falka, platform, board, lip, summit or back");
                }
                if (a.Bool("up", false)) { if (!MayRise) throw new McpToolException("nobody brings you back up now"); Rise(); await c.WaitUntil(() => rising < 0f, 5, "the way up"); }
                if (a.Has("open"))
                {
                    if (!a.Bool("open", true)) Close();
                    else { await AtFalka(c, false); Open(); if (screen == null) throw new McpToolException("there is no screen here"); screen.Select(k); }
                }
                await c.Frames(6);
                var at = world.Player.GlobalPosition;
                var s = (JsonObject)McpState();
                s["meshes_to_come"] = toCome.Count; s["hand"] = Spot.Hand; s["height_over_planks"] = Math.Round(at.Y - Spot.Floor, 2);
                s["local"] = Spot.Local(new P2(at.X, at.Z)) is var l ? new JsonArray(Math.Round(l.X, 2), Math.Round(l.Z, 2)) : null;
                return McpToolResult.Json(s);
            }, mutates: true);
        }
    }
}
