// Records over MCP: the book, where the rings are and how a ride goes; beginning one; and for tests, the page, the horse put before a ring.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Records.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Records
{
    public sealed partial class RecordsFeature
    {
        public string StateKey => "records";
        public JsonNode McpState() => new JsonObject
        {
            ["run"] = Run?.State(), ["races_ridden"] = Ridden, ["races"] = Kinds.Count, ["prize"] = MyPrize?.Look.Name, ["page_open"] = IsOpen, ["busy"] = Busy, ["steeds_out"] = steeds.Count,
            ["last"] = Result is { } r ? new JsonObject { ["kind"] = r.Kind.Id, ["name"] = r.Kind.English, ["time"] = RecordBook.Clock(r.Time), ["place"] = r.What.Place, ["record"] = r.What.Record, ["your_best"] = r.What.Better, ["coins"] = r.Kind.Coins(r.What), ["won_the_prize"] = won } : null,
        };

        async Task GoTo(McpCtx c, Vector3 at, float yaw)
        {
            Close();
            Quit();
            if (world.Player.Riding is Horse) world.Feature<HorsesFeature>().Dismount();
            world.Player.Teleport(at + Vector3.Up * 0.1f, yaw);
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
            await c.Frames(6);
        }

        async Task AtOsric(McpCtx c, bool go)
        {
            if (Spot == null) throw new McpToolException("there is no record keeper in this world");
            // (his front is where he looks: who talks to him looks the other way)
            if (go) await GoTo(c, FinishAt, Spot.Yaw + Mathf.Pi);
            if (!AtKeeper()) throw new McpToolException($"stand by {RecordKinds.Towns.Keeper}, the keeper of records, first ({FinishAt.X:0}, {FinishAt.Z:0})");
        }

        /// <summary>The record asked for: its id, or the town one races to; none: the tour.</summary>
        RecordKind KindOf(string id) => Kinds.FirstOrDefault(k => id == null ? k.To == null : k.Id == id || string.Equals(k.Town, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new McpToolException("kind must be one of " + string.Join(", ", Kinds.Select(x => x.Id)));

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("record_list", "The records one can take (a race to every town, and the tour of them all): who keeps each and where, what one has to do, what it pays, the best names and times, whether you rode it (who rode them all gets a horse of their own, `prize`); where the ring of every town is (x, z of its middle and the way through it) and, on a ride, which are done.", S.Object(("limit", S.Num("How many names (default 10)."))), (c, a) =>
            {
                int most = (int)a.Num("limit", 10);
                var me = world.Player.GlobalPosition;
                return McpToolResult.Json(new JsonObject
                {
                    ["records"] = new JsonArray(Kinds.Select(k => (JsonNode)new JsonObject
                    {
                        ["kind"] = k.Id, ["name"] = k.English, ["town"] = k.Town, ["metres"] = Math.Round(k.Metres), ["rules"] = new JsonArray(k.Rules.Select(x => (JsonNode)(k.Town == null ? x : string.Format(x, k.Town))).ToArray()),
                        ["you_rode_it"] = Book.Of(k.Id, Me, out _) != null,
                        ["keeper"] = Spot == null ? null : new JsonObject { ["name"] = k.Keeper, ["x"] = Math.Round(FinishAt.X, 1), ["z"] = Math.Round(FinishAt.Z, 1), ["distance"] = Math.Round(FinishAt.DistanceTo(me), 1) },
                        ["coins"] = new JsonObject { ["for_finishing"] = k.ForFinish, ["more_for_your_best_time"] = k.ForBetter, ["more_for_the_record"] = k.ForRecord },
                        ["why_not_now"] = Problem(k),
                        ["times"] = new JsonArray(Book.Of(k.Id).Take(most).Select((e, i) => (JsonNode)new JsonObject { ["place"] = i + 1, ["name"] = e.Name, ["time"] = RecordBook.Clock(e.Best), ["day"] = e.Day, ["ridden"] = e.Times, ["me"] = e.Key == Me }).ToArray()),
                        ["names"] = Book.Of(k.Id).Count,
                    }).ToArray()),
                    ["prize"] = new JsonObject { ["horse"] = RecordKinds.Prize, ["races_ridden"] = Ridden, ["of"] = Kinds.Count, ["yours"] = MyPrize?.Look.Name },
                    ["rings"] = new JsonArray(TownRings.Get(world.HF).Select(x => (JsonNode)new JsonObject
                    {
                        ["town"] = x.Town.Name, ["x"] = Math.Round(x.At.X, 1), ["z"] = Math.Round(x.At.Z, 1), ["way"] = new JsonArray(Math.Round(x.Way.X, 2), Math.Round(x.Way.Z, 2)), ["half_width"] = Math.Round(x.R, 1),
                        ["done"] = Run is TownsRun { Ride: { } ride } && ride.Rings.ToList().IndexOf(x) is >= 0 and var at ? ride.Passed(at) : null,
                    }).ToArray()),
                    ["run"] = Run?.State(),
                });
            });

            r.Add("record_start", "Takes a record, standing by its keeper (as E by Osric in Hearthwick, then Ride): you are put on Argent, their noble steed, he counts to three, and the clock runs. A race to a town (kind to_...) ends at the ring there; the tour (towns) goes through the ring in every town (record_list), in any order, and back to him. Getting off before the end, for whatever reason, ends the ride. The time goes in the book and coins in your purse.", S.Object(
                ("kind", S.Str("Which record: an id of record_list (default towns, the tour); a town's name will do for the race there.")), ("go", S.Bool("Go to its keeper first."))), async (c, a) =>
            {
                var k = KindOf(a.Str("kind"));
                await AtOsric(c, a.Bool("go", false));
                if (Start(k) is string why) throw new McpToolException(why);
                await c.WaitUntil(() => Run is not { Phase: RunPhase.Counting }, 8, "the start");
                return McpToolResult.Json(new JsonObject { ["run"] = Run?.State(), ["hint"] = (k.To == null ? "you are off! walk_to ring_<town> for every town, then back to records" : $"you are off! walk_to ring_{k.To.Town.Id}: the clock stops as you ride through") + " (or input_hold move_forward with sprint); do not get off" });
            }, mutates: true);

            r.Add("record_leave", "Ends the ride you are on without a time (as getting off does).", S.Object(), async (c, a) =>
            {
                if (Run == null) throw new McpToolException("you are taking no record");
                if (world.Player.Riding is Horse) world.Feature<HorsesFeature>().Dismount();
                await c.WaitUntil(() => Run == null, 5, "the ride to be over");
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("record_view", "For tests: go: keeper, board, tent, or ring with `ring` (its number, 0 on; on a ride the steed is put before it, `back` metres off, looking through it), or finish (the steed some way before the keeper); open: the page (false shuts it), with the race `kind`; enter: writes a time into the book of `kind` (seconds, with `name`), as if somebody had ridden it; `me`: as if you had, handed in as after a ride; clear: empties the book; clock: so many seconds more on the clock of the ride.", S.Object(
                ("go", S.Str("keeper, board, tent, ring or finish.")), ("ring", S.Num("Which ring.")), ("back", S.Num("How far before it (default 14).")), ("open", S.Bool("Open or shut the page.")),
                ("enter", S.Num("A time in seconds.")), ("name", S.Str("Whose.")), ("me", S.Bool("Hand it in as your own.")), ("kind", S.Str("Which record (default towns).")), ("clear", S.Bool("Empties the book.")), ("clock", S.Num("Seconds to add."))), async (c, a) =>
            {
                if (Spot == null) throw new McpToolException("there is no record keeper in this world");
                if (a.Bool("clear", false)) { Book.Read(null); Revision++; }
                if (a.OptNum("enter") is double sec)
                {
                    if (a.Bool("me", false)) { waiting = new Handed { Kind = KindOf(a.Str("kind")), Time = (int)(sec * 100) }; Result = null; won = false; Send(); }
                    else { string n = a.Str("name") ?? "Somebody"; Book.Enter(KindOf(a.Str("kind")).Id, "test:" + n, n, (int)(sec * 100), world.Time.Day); Revision++; }
                }
                if (a.OptNum("clock") is double more && Run is TownsRun { Ride: { } on }) on.Add(more);
                var all = TownRings.Get(world.HF);
                float back = (float)a.Num("back", 14);
                Vector3 G(P2 p) => new(p.X, world.HF.Height(p.X, p.Z), p.Z);
                switch (a.Str("go"))
                {
                    case null: break;
                    case "keeper": await GoTo(c, FinishAt, Spot.Yaw + Mathf.Pi); break;
                    case "board": await GoTo(c, G(Spot.ToWorld(new P2(RecordSpot.Board.X, -2.6f))), Spot.Yaw + Mathf.Pi); break;
                    case "tent": await GoTo(c, G(Spot.ToWorld(new P2(RecordSpot.Stall.X, -5f))), Spot.Yaw + Mathf.Pi); break;
                    case "ring" or "finish":
                        P2 to = Spot.Finish, way;
                        if (a.Str("go") == "ring")
                        {
                            int i = (int)a.Num("ring", 0);
                            if (i < 0 || i >= all.Count) throw new McpToolException($"there are {all.Count} rings: 0 to {all.Count - 1}");
                            (to, way) = (all[i].At, all[i].Way);
                        }
                        else { float y = StartAt().Yaw; way = new P2(-MathF.Sin(y), -MathF.Cos(y)); }
                        var at = G(to - way * back) + Vector3.Up * 0.2f;
                        float yaw = Mathf.Atan2(-way.X, -way.Z);
                        if (world.Player.Riding is Horse h) { h.StandAt(at, yaw, 0f); c.W.Cam.Yaw = yaw; c.W.Cam.Snap(); }
                        else await GoTo(c, at, yaw);
                        break;
                    default: throw new McpToolException("go must be keeper, board, tent, ring or finish");
                }
                if (a.Has("open"))
                {
                    if (!a.Bool("open", true)) Close();
                    else { await AtOsric(c, false); Open(); if (a.Has("kind")) screen?.Select(KindOf(a.Str("kind"))); if (screen == null) throw new McpToolException("there is no screen here"); }
                }
                await c.Frames(6);
                return McpToolResult.Json(McpState());
            }, mutates: true);
        }
    }
}
