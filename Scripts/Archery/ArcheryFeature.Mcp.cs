// The archery range over MCP: what there is to shoot and to buy, the book, the round one is shooting; buying, beginning, an arrow (an agent's:
// it says how far off the gold it aims and how long it holds the bow, the wind and the sway of the hand are everybody's), giving up; and for
// tests going to places, writing in the book, opening the page.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Archery.Model;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Archery
{
    public sealed partial class ArcheryFeature
    {
        public string StateKey => "archery";
        public JsonNode McpState() => new JsonObject
        {
            ["bow"] = HasBow, ["arrows"] = ArrowsLeft, ["page_open"] = IsOpen, ["busy"] = Busy, ["round"] = RoundState(),
            ["last"] = Result is { } r ? new JsonObject { ["kind"] = r.Kind.Id, ["hit"] = r.Hit, ["place"] = r.Place, ["won"] = r.Won, ["coins"] = r.Coins, ["your_best"] = r.Book?.Better, ["record"] = r.Book?.Record, ["place_on_the_board"] = r.Book?.Place } : null,
        };

        JsonNode RoundState()
        {
            if (Round is not { } r) return null;
            static JsonNode Of(ArcherScore s) => new JsonObject { ["name"] = s.Name, ["arrows"] = new JsonArray(s.Arrows.Select(x => (JsonNode)x).ToArray()), ["coins"] = s.Coins };
            return new JsonObject
            {
                ["kind"] = r.Kind.Id, ["phase"] = r.Phase.ToString(), ["lane"] = r.Lane, ["arrow"] = Math.Min(ArcheryKinds.Sheaf, r.Match.Me.Arrows.Count + 1), ["distance"] = ArcherySpot.Distances[r.Match.MyTarget], ["wind"] = Math.Round(Wind, 1),
                ["you"] = Of(r.Match.Me), ["others"] = new JsonArray(r.Match.Rivals.Select(Of).ToArray()), ["place"] = r.Match.Place(r.Match.Me),
                ["last_arrow"] = r.Last is { } l ? new JsonObject { ["coins"] = l.Worth, ["hit"] = r.LastEnd.Hit, ["right"] = r.LastEnd.Hit ? Math.Round(r.LastEnd.X, 2) : null, ["up"] = r.LastEnd.Hit ? Math.Round(r.LastEnd.Y, 2) : null } : null,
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

        async Task AtRobyn(McpCtx c, bool go)
        {
            if (Spot == null) throw new McpToolException("there is no archery range in this world");
            if (go) await GoTo(c, CustomerAt, Spot.Yaw + Mathf.Pi);
            if (!AtKeeper(6.5f) && (world.Player.GlobalPosition.DistanceTo(LineAt(1)) > 3f)) throw new McpToolException($"stand by {ArcheryKinds.Keeper}'s booth first ({CustomerAt.X:0}, {CustomerAt.Z:0})");
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("archery_list", "The archery range in the woods: where it is, what Robyn sells, the rounds one can shoot (the purse for the winner, how hard the wind blows, why not now), the best archers of each, and the round you are shooting. Every ring of a target is worth coins: 5 the gold in the middle, 1 the rim.", S.Object(("limit", S.Num("How many names of each (default 5)."))), (c, a) =>
            {
                int most = (int)a.Num("limit", 5);
                var me = world.Player.GlobalPosition;
                return McpToolResult.Json(new JsonObject
                {
                    ["range"] = Spot == null ? null : new JsonObject { ["keeper"] = ArcheryKinds.Keeper, ["x"] = Math.Round(CustomerAt.X, 1), ["z"] = Math.Round(CustomerAt.Z, 1), ["distance"] = Math.Round(CustomerAt.DistanceTo(me), 1), ["signpost"] = new JsonArray(Math.Round(Spot.Sign.X, 1), Math.Round(Spot.Sign.Z, 1)) },
                    ["for_sale"] = new JsonArray(new JsonObject { ["item"] = BagItems.Bow, ["what"] = $"a longbow with {ArcheryKinds.Sheaf} arrows", ["coins"] = ArcheryKinds.SetCost, ["why_not"] = NoSale(BagItems.Bow) }, new JsonObject { ["item"] = BagItems.Arrow, ["what"] = $"{ArcheryKinds.Sheaf} arrows", ["coins"] = ArcheryKinds.SheafCost, ["why_not"] = NoSale(BagItems.Arrow) }),
                    ["you_have"] = new JsonObject { ["bow"] = HasBow, ["arrows"] = ArrowsLeft, ["coins"] = Bag?.Coins },
                    ["rounds"] = new JsonArray(ArcheryKinds.All.Select(k => (JsonNode)new JsonObject
                    {
                        ["kind"] = k.Id, ["name"] = k.Name, ["about"] = k.About, ["purse"] = k.Purse, ["wind_at_most"] = k.Wind, ["pays_half_now"] = Halved(k), ["why_not_now"] = Problem(k),
                        ["best"] = new JsonArray(Book.Of(k.Id).Take(most).Select((e, i) => (JsonNode)new JsonObject { ["place"] = i + 1, ["name"] = e.Name, ["coins"] = e.Best, ["shot"] = e.Times, ["won"] = e.Won, ["me"] = e.Key == Me }).ToArray()),
                    }).ToArray()),
                    ["round"] = RoundState(),
                });
            });

            r.Add("archery_buy", "Buys from Robyn at the archery range (walk up to her booth first): bow (a longbow with nine arrows, yours for good) or arrow (nine more). An arrow that hits comes back to you, one that misses is gone.", S.Object(("item", S.Str("bow or arrow.")), ("go", S.Bool("Go there first."))), async (c, a) =>
            {
                string id = a.Str("item") ?? (HasBow ? BagItems.Arrow : BagItems.Bow);
                if (id is not (BagItems.Bow or BagItems.Arrow)) throw new McpToolException("item must be bow or arrow");
                await AtRobyn(c, a.Bool("go", false));
                if (Buy(id) is string why) throw new McpToolException(why);
                return McpToolResult.Json(new JsonObject { ["bought"] = id, ["arrows"] = ArrowsLeft, ["coins_left"] = Bag.Coins });
            }, mutates: true);

            r.Add("archery_start", "Begins a round at the archery range (by Robyn's booth, with a bow and nine arrows): practice, hazel, forest or master. You are put on a lane; then shoot nine times with archery_shoot, three arrows each at 12, 20 and 30 metres. What you hit is yours in coins, and whoever of the three hits the most takes the purse.", S.Object(("kind", S.Str("practice, hazel, forest or master (default hazel).")), ("go", S.Bool("Go there first."))), async (c, a) =>
            {
                var k = ArcheryKinds.Get(a.Str("kind") ?? "hazel") ?? throw new McpToolException("kind must be one of " + string.Join(", ", ArcheryKinds.All.Select(x => x.Id)));
                await AtRobyn(c, a.Bool("go", false));
                if (Start(k) is string why) throw new McpToolException(why);
                await c.WaitUntil(() => Round is not { Phase: ArcheryPhase.Coming }, 8, "the line");
                return McpToolResult.Json(new JsonObject { ["round"] = RoundState(), ["hint"] = "archery_shoot now, nine times; the wind pushes the arrow to where it blows (+ to your right), about 2 cm for every m/s at 12 m, 6 at 20 m, 13 at 30 m: aim as much against it" });
            }, mutates: true);

            r.Add("archery_shoot", "Shoots your next arrow in the round you are in. right, up: how far off the middle of the gold you aim, in metres at the target (minus: left, down), to make up for the wind; hold: how long you hold the bow drawn (s): it is drawn after 0.85, steadiest from 1.1 to 3.2, then your arms begin to shake. Waits till the arrow is there and says where it hit. After the ninth it waits for the end of the round.", S.Object(("right", S.Num("Metres to the right of the gold (default 0).")), ("up", S.Num("Metres above it (default 0).")), ("hold", S.Num("Seconds (default 1.8)."))), async (c, a) =>
            {
                if (Round is not { } round) throw new McpToolException("you are not shooting a round (archery_start)");
                await c.WaitUntil(() => Round != round || round.Phase == ArcheryPhase.Ready, 12, "the arrow on the string");
                if (Round != round) return McpToolResult.Json(McpState());
                int n = round.Match.Me.Arrows.Count;
                float wind = Wind;
                if (round.AimBy((float)a.Num("right", 0), (float)a.Num("up", 0), (float)a.Num("hold", 1.8)) is string why) throw new McpToolException(why);
                await c.WaitUntil(() => Round != round || round.Match.Me.Arrows.Count > n, 20, "the arrow to be there");
                if (n + 1 >= ArcheryKinds.Sheaf) await c.WaitUntil(() => Round != round, 30, "the others' last arrows");
                // (a guest's round is written down by the game that keeps the world: wait for its answer a moment)
                for (int f = 0; f < 120 && Round == null && Result is { Book: null, Kind.Purse: > 0 }; f++) await c.Frames(1);
                var s = (JsonObject)McpState();
                s["wind_then"] = Math.Round(wind, 1);
                return McpToolResult.Json(s);
            }, mutates: true);

            r.Add("archery_leave", "Gives up the round you are shooting: it pays nothing.", S.Object(), async (c, a) =>
            {
                if (Round == null) throw new McpToolException("you are not shooting a round");
                GiveUp();
                await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("archery_view", "For tests: go: booth, line, targets, board, lanes (behind the archers), sign or path; open: the page (false shuts it), kind: the round picked there; enter: writes so many coins into the book (with name, kind, won); clear: empties the book; gather: takes all arrows away.", S.Object(
                ("go", S.Str("booth, line, targets, board, lanes, sign or path.")), ("open", S.Bool("Open or shut the page.")), ("kind", S.Str("A round.")), ("enter", S.Num("Coins hit.")), ("name", S.Str("Whose.")), ("won", S.Bool("Won it.")), ("clear", S.Bool("Empties the book.")), ("gather", S.Bool("No arrows."))), async (c, a) =>
            {
                if (Spot == null) throw new McpToolException("there is no archery range in this world");
                var k = ArcheryKinds.Get(a.Str("kind") ?? "hazel") ?? throw new McpToolException("no such round");
                if (a.Bool("clear", false)) { Book.Read(null); Revision++; }
                if (a.Bool("gather", false)) Arrows.Gather(null);
                if (a.OptNum("enter") is double hit) { string n = a.Str("name"); Book.Enter(k.Id, n == null ? Me : "test:" + n, n ?? world.Player.Appearance.Name, (int)hit, a.Bool("won", false), world.Time.Day); Revision++; }
                switch (a.Str("go"))
                {
                    case null: break;
                    case "booth": await GoTo(c, CustomerAt, Spot.Yaw + Mathf.Pi); break;
                    case "board": await GoTo(c, On(new P2(ArcherySpot.Board.X, 3.2f)), Spot.Yaw + Mathf.Pi); break;
                    case "line": await GoTo(c, LineAt(2), Spot.Yaw); break;
                    case "lanes": await GoTo(c, On(new P2(0f, 3f)), Spot.Yaw); break;
                    case "targets": await GoTo(c, On(new P2(0f, -8f)), Spot.Yaw); break;
                    case "sign": { var d = Spot.Path[^2] - Spot.Path[^1]; await GoTo(c, Ground(Spot.Path[^1]), Mathf.Atan2(-d.X, -d.Z)); break; }
                    case "path": { int i = Spot.Path.Length / 2; var d = Spot.Path[Math.Max(0, i - 1)] - Spot.Path[i]; await GoTo(c, Ground(Spot.Path[i]), Mathf.Atan2(-d.X, -d.Z)); break; }
                    default: throw new McpToolException("go must be booth, line, targets, board, lanes, sign or path");
                }
                if (a.Has("open"))
                {
                    if (!a.Bool("open", true)) Close();
                    else { await AtRobyn(c, false); Open(); if (screen == null) throw new McpToolException("there is no screen here"); screen.Select(k); }
                }
                await c.Frames(6);
                var at = world.Player.GlobalPosition;
                var s = (JsonObject)McpState();
                s["flying"] = Arrows.Flying; s["arrows_about"] = Arrows.Count; s["wind"] = Math.Round(Wind, 2); s["meshes_to_come"] = toCome.Count;
                s["local"] = Spot.Local(new P2(at.X, at.Z)) is var l ? new JsonArray(Math.Round(l.X, 2), Math.Round(l.Z, 2)) : null;
                return McpToolResult.Json(s);
            }, mutates: true);
        }
    }
}
