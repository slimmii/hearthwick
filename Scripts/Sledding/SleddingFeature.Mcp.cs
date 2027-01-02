// The sled run over MCP: the races and the book, beginning or joining one (an agent's sled is ridden for it, as it says how), giving up; and for tests going to places,
// writing in the book, opening the page, being put on a sled anywhere along the run.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Records.Model;
using Hearthwick.Sledding.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Sledding
{
    public sealed partial class SleddingFeature
    {
        public string StateKey => "sledding";
        public JsonNode McpState() => Run == null ? null : new JsonObject
        {
            ["page_open"] = IsOpen, ["busy"] = Busy, ["waiting"] = MeetState(Waiting), ["racing"] = Racing?.Meet.Phase == SledPhase.Over ? null : MeetState(Racing), ["ride"] = RideState(), ["may_go_once_more"] = MayAgain,
            ["last"] = Result is { } r ? new JsonObject { ["kind"] = r.Kind.Id, ["time"] = RecordBook.Clock(r.Time), ["place"] = r.Place, ["flags"] = r.Flags, ["of_flags"] = r.All, ["coins"] = r.Coins, ["your_best"] = r.Book?.Better, ["record"] = r.Book?.Record } : null,
        };

        JsonNode MeetState(SledView v) => v == null ? null : new JsonObject
        {
            ["id"] = v.Meet.Id, ["kind"] = v.Kind.Id, ["phase"] = v.Meet.Phase.ToString(), ["leaves_in_s"] = v.Meet.Phase == SledPhase.Gather ? Math.Round(Math.Max(0, v.Until - Clock)) : null, ["seconds"] = v.Off ? Math.Round(v.T, 1) : null,
            ["riders"] = new JsonArray(v.Meet.Riders.Where(x => !x.Gone).Select(x => (JsonNode)new JsonObject { ["name"] = x.Name, ["me"] = x.Net == MyNet, ["time"] = x.Time > 0 ? RecordBook.Clock(x.Time) : null, ["flags"] = x.Time > 0 ? x.Flags : null }).ToArray()),
            ["ride_along"] = v.Rides is { IsCompletedSuccessfully: true } t ? new JsonArray(t.Result.Select((x, i) => (JsonNode)new JsonObject { ["name"] = SledKinds.Riders[i], ["time"] = v.Off && v.T >= x.Time ? RecordBook.Clock(Hundredths(x.Time)) : null, ["metres"] = Math.Round(x.At(Mathf.Max(0f, v.Off ? v.T : 0f)).S) }).ToArray()) : null,
        };

        JsonNode RideState() => Ride is not { } r ? null : new JsonObject
        {
            ["seconds"] = r.Race.Off ? Math.Round(r.Race.T, 2) : null, ["metres"] = Math.Round(r.Sled.S, 1), ["of"] = Math.Round(Run.Length), ["off_the_middle"] = Math.Round(r.Sled.D, 1), ["speed"] = Math.Round(r.Sled.Speed, 1), ["in_the_air"] = r.Sled.InAir, ["longest_flight_s"] = Math.Round(r.Flew, 2),
            ["flags"] = r.Flags, ["next_flags"] = r.Next, ["down"] = r.Down, ["ridden_for_you"] = r.Auto > 0f ? Math.Round(r.Auto, 2) : null,
        };

        static float StyleOf(string how) => how switch
        {
            null or "brisk" => 0.68f, "careful" => 0.45f, "daring" => 0.55f + 0.4f * GD.Randf(),
            _ => throw new McpToolException("how must be careful, brisk or daring"),
        };

        async Task GoTo(McpCtx c, Vector3 at, float yaw)
        {
            Close();
            GiveUp();
            world.Player.Teleport(at + Vector3.Up * 0.1f, yaw);
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
            await c.Frames(6);
        }

        async Task AtSigne(McpCtx c, bool go)
        {
            if (Run == null) throw new McpToolException("there is no sled run in this world");
            if (go) await GoTo(c, CustomerAt, KeeperYaw + Mathf.Pi);
            if (!AtKeeper(8f)) throw new McpToolException($"stand with {SledKinds.Keeper} at the foot of the sled run first ({CustomerAt.X:0}, {CustomerAt.Z:0})");
        }

        async Task Wait(McpCtx c, Func<bool> cond, double s, string what)
        {
            if (AgentMode.Active && world.Feature<AgentFeature>() is { } a) await a.WaitFor(c, cond, s, what); else await c.WaitUntil(cond, s, what);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("sled_list", $"The sled run down the northern mountains: where {SledKinds.Keeper} keeps it, the races (the purse for who is down first, where they start), the best times of each, the race that waits for who comes along, and the one you are in. Every pair of flags you go between is worth a coin.", S.Object(("limit", S.Num("How many names of each (default 5)."))), (c, a) =>
            {
                int most = (int)a.Num("limit", 5);
                if (Run == null) throw new McpToolException("there is no sled run in this world");
                return McpToolResult.Json(new JsonObject
                {
                    ["keeper"] = new JsonObject { ["name"] = SledKinds.Keeper, ["x"] = Math.Round(CustomerAt.X, 1), ["z"] = Math.Round(CustomerAt.Z, 1), ["distance"] = Math.Round(CustomerAt.DistanceTo(world.Player.GlobalPosition), 1) },
                    ["run"] = new JsonObject { ["name"] = SledRun.Name, ["metres"] = Math.Round(Run.Length), ["down"] = Math.Round(Run.Drop), ["ramps"] = Run.Ramps.Count },
                    ["why_not_now"] = Problem(),
                    ["races"] = new JsonArray(SledKinds.All.Select(k => (JsonNode)new JsonObject
                    {
                        ["kind"] = k.Id, ["name"] = k.Name, ["about"] = k.About, ["purse"] = k.Purse, ["metres"] = Math.Round(Run.Length - SledKinds.StartOf(k, Run)), ["flags_today"] = SledKinds.Flags(k, Run, WorldLayout.Seed, Today).Count, ["pays_half_now"] = Halved(k),
                        ["fastest"] = new JsonArray(Book.Of(k.Id).Take(most).Select((e, i) => (JsonNode)new JsonObject { ["place"] = i + 1, ["name"] = e.Name, ["time"] = RecordBook.Clock(e.Best), ["raced"] = e.Times, ["me"] = e.Key == Me }).ToArray()),
                    }).ToArray()),
                    ["now"] = McpState(),
                });
            });

            r.Add("sled_start", $"Begins a race down the sled run (by {SledKinds.Keeper}), or joins the one that is about to start: mitten (from halfway), fox or icicle. With others about it waits 20 seconds for who comes along (now: does not). You are brought to the start, all are counted down together, and your sled is ridden for you the way you say. It returns as soon as you are off: a run takes about a minute and a half (sled_ride waits for the end).", S.Object(("kind", S.Str("mitten, fox or icicle (default: the race that waits, else mitten).")), ("how", S.Str("careful, brisk or daring (default brisk): daring is the fastest when it goes well.")), ("now", S.Bool("Do not wait for anybody else.")), ("go", S.Bool("Go there first.")), ("by_hand", S.Bool("For tests: the keys steer."))), async (c, a) =>
            {
                var k = SledKinds.Get(a.Str("kind") ?? Waiting?.Kind.Id ?? "mitten") ?? throw new McpToolException("kind must be one of " + string.Join(", ", SledKinds.All.Select(x => x.Id)));
                float how = StyleOf(a.Str("how"));
                await AtSigne(c, a.Bool("go", false));
                refused = null;
                Style = how;
                if (!InWaiting && Start(k) is string why) throw new McpToolException(why);
                await c.WaitUntil(() => refused != null || InWaiting || Ride != null || Lifting, 5, "the race");
                if (refused != null) throw new McpToolException(refused);
                if (a.Bool("now", false)) GoNow();
                await Wait(c, () => Ride is { Race.Off: true } || Ride == null && !InWaiting && !Lifting && Racing?.Meet.Of(MyNet) == null, 120, "the start");
                if (Ride is not { } ride) throw new McpToolException("the race left without you");
                ride.Auto = a.Bool("by_hand", false) ? 0f : how;
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 130);

            r.Add("sled_ride", "On the way down: changes how your sled is ridden (how), and waits till you are down and it is written in the book. Tells how it went.", S.Object(("how", S.Str("careful, brisk or daring.")), ("wait", S.Bool("Wait till you are down (default true)."))), async (c, a) =>
            {
                if (Ride is not { } ride) throw new McpToolException("you are not in a race (sled_start)");
                if (a.Str("how") is { } how) ride.Auto = Style = StyleOf(how);
                if (a.Bool("wait", true))
                {
                    await Wait(c, () => Ride != ride || ride.Down, 170, "the finish");
                    await c.WaitUntil(() => Ride == null && handed == null || Ride != ride && Ride != null, 20, "the end of the run");
                }
                return McpToolResult.Json(McpState());
            }, mutates: true, timeout: 200);

            r.Add("sled_leave", "Gives up the race you are in, or does not go along with the one that waits: it pays nothing.", S.Object(), async (c, a) =>
            {
                if (Ride == null && !InWaiting) throw new McpToolException("you are in no race");
                GiveUp();
                await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("sled_view", "For tests: go: signe, shed, fire, board, finish, start, half (the gate halfway), ramp, leap, top, or along (at: metres along the run, side: metres to its right); open: the page (false shuts it), kind: the race picked there; enter: writes so many seconds into the book (with name, kind); clear: empties the book; at with a ride on: puts the sled there.", S.Object(
                ("go", S.Str("A place.")), ("at", S.Num("Metres along the run.")), ("side", S.Num("Metres to the right of its middle.")), ("speed", S.Num("With at, on a ride: how fast.")), ("nth", S.Num("Which ramp (0..).")), ("back", S.Num("Metres back up the run from there.")), ("uphill", S.Bool("Look up the run.")), ("open", S.Bool("Open or shut the page.")), ("kind", S.Str("A race.")), ("enter", S.Num("Seconds.")), ("name", S.Str("Whose.")), ("clear", S.Bool("Empties the book."))), async (c, a) =>
            {
                if (Run == null) throw new McpToolException("there is no sled run in this world");
                var k = SledKinds.Get(a.Str("kind") ?? "mitten") ?? throw new McpToolException("no such race");
                if (a.Bool("clear", false)) { Book.Read(null); Revision++; }
                if (a.OptNum("enter") is double secs) { string n = a.Str("name"); Book.Enter(k.Id, n == null ? Me : "test:" + n, n ?? world.Player.Appearance.Name, (int)(secs * 100), world.Time.Day); Revision++; }
                async Task Along(float s, float d)
                {
                    bool up = a.Bool("uphill", false);
                    s += up ? (float)a.Num("back", 0) : -(float)a.Num("back", 0);
                    var p = Run.At(s, d);
                    await GoTo(c, new Vector3(p.X, world.HF.Height(p.X, p.Z) + 0.2f, p.Z), Run.Yaw(s) + (up ? Mathf.Pi : 0f));
                }
                float side = (float)a.Num("side", 0);
                if (Ride is { } ride && a.OptNum("at") is double to) { ride.Sled.Place((float)to, side); ride.Sled.Shove((float)a.Num("speed", 8)); while (ride.Next < ride.Race.Flags.Count && ride.Race.Flags[ride.Next].S < to) ride.Next++; }
                else switch (a.Str("go"))
                {
                    case null: break;
                    case "signe": await GoTo(c, CustomerAt, KeeperYaw + Mathf.Pi); break;
                    case "shed": await GoTo(c, On(0f, -5.5f), Run.PlaceYaw + Mathf.Pi); break;
                    case "fire": await GoTo(c, On(-2.2f, -2.8f), Run.PlaceYaw + Mathf.Pi * 0.5f * (Run.Hand > 0 ? -1f : 1f)); break;
                    case "board": await GoTo(c, On(4.1f, -2.4f), Run.PlaceYaw + Mathf.Pi + 0.5f * Run.Hand); break;
                    case "finish": await Along(Run.Length, side); break;
                    case "start": case "top": await Along(0f, side); break;
                    case "half": await Along(SledKinds.StartOf(SledKinds.Mitten, Run), side); break;
                    case "ramp": { if (Run.Ramps.Count == 0) throw new McpToolException("no ramps here"); var rp = Run.Ramps[Math.Clamp((int)a.Num("nth", 0), 0, Run.Ramps.Count - 1)]; await Along(rp.S - rp.Length, side); break; }
                    case "leap": await Along(Run.Leap, side); break;
                    case "along": await Along((float)a.Num("at", 0), side); break;
                    default: throw new McpToolException("go must be signe, shed, fire, board, finish, start, half, ramp, leap, top or along");
                }
                if (a.Has("open"))
                {
                    if (!a.Bool("open", true)) Close();
                    else { await AtSigne(c, false); Open(); if (screen == null) throw new McpToolException("there is no screen here"); screen.Select(k); }
                }
                await c.Frames(6);
                var at = world.Player.GlobalPosition;
                var s = (JsonObject)McpState();
                s["meshes_to_come"] = toCome.Count; s["hand"] = Run.Hand; s["leap_at"] = Math.Round(Run.Leap); s["ramps_at"] = new JsonArray(Run.Ramps.Select(x => (JsonNode)Math.Round(x.S)).ToArray());
                if (Run.Find(new P2(at.X, at.Z), out float along, out float across)) { s["along"] = Math.Round(along, 1); s["across"] = Math.Round(across, 1); }
                return McpToolResult.Json(s);
            }, mutates: true);
        }
    }
}
