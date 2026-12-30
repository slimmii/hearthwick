// The tools of the furniture in the houses (HouseholdFeature.cs): use_list, use_object, game_state.household.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Household.Model;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Household
{
    public sealed partial class HouseholdFeature
    {
        Vector3 Me => world.Player.GlobalPosition;

        public string StateKey => "household";
        public JsonNode McpState() => new JsonObject
        {
            ["using"] = with?.Prop.Id, ["page"] = IsOpen, ["near"] = Nearest()?.Key, ["horse_fed_seconds"] = Math.Round(world.Player.Fodder), ["kinds_used"] = KindsUsed,
        };

        UseSpot Nearest() => Spots.Where(s => Reaches(s, Me)).OrderBy(s => s.At.Origin.DistanceTo(Me)).FirstOrDefault();

        JsonObject Row(UseSpot s)
        {
            var o = Said(s);
            foreach (var k in o.Where(e => e.Value == null).Select(e => e.Key).ToList()) o.Remove(k);
            return o;
        }

        JsonObject Said(UseSpot s) => new()
        {
            ["object"] = s.Key, ["prop"] = s.Prop.Id, ["name"] = s.Info.Name, ["does"] = s.Does, ["kind"] = s.Use.Kind.ToString().ToLowerInvariant(),
            ["lot"] = s.LotId, ["level"] = s.Prop.Level, ["x"] = Math.Round(s.At.Origin.X, 1), ["z"] = Math.Round(s.At.Origin.Z, 1),
            ["distance"] = Math.Round(s.At.Origin.DistanceTo(Me), 1), ["in_reach"] = Reaches(s, Me),
            ["burns"] = s.Use.Kind is UseKind.Fire or UseKind.Lamp ? !s.Out : null, ["done_today"] = s.Use.Daily ? Spent(s.Use.Group) : null,
            ["boost"] = s.Use.Kind == UseKind.Good ? s.Use.Boost.ToString().ToLowerInvariant() : null, ["written"] = State.Text(s.LotId, s.Prop.Uid),
        };

        /// <summary>The furniture a tool means (its key, its id or its name: the one in reach, else the nearest, those with something left today first).</summary>
        public UseSpot Meant(string q, bool far)
        {
            bool Is(UseSpot s) => s.Key == q || s.Prop.Id == q || string.Equals(s.Info.Name, q, StringComparison.OrdinalIgnoreCase);
            var s = far || q != null ? Spots.Where(s => q == null || Is(s)).OrderBy(s => Reaches(s, Me) ? 0 : 1).ThenBy(s => s.At.Origin.DistanceTo(Me)).FirstOrDefault() : Nearest();
            return s ?? throw new McpToolException(q != null ? $"nothing called '{q}' in the houses near you (use_list)" + Elsewhere(q) : "nothing in reach to use: walk up to it first (use_list)");
        }

        /// <summary>The nearest house farther off that has one, in words ("" when none does).</summary>
        string Elsewhere(string q)
        {
            var id = PropInfos.All.All.FirstOrDefault(p => p.Id == q || string.Equals(p.Name, q, StringComparison.OrdinalIgnoreCase))?.Id;
            if (id == null) return "";
            var l = lots.Lots.Where(l => !l.Sea && l.Model.Props.Any(p => p.Id == id)).OrderBy(l => l.CenterWorld.DistanceTo(Me)).FirstOrDefault();
            return l == null ? $"; no house has a {PropInfos.Get(id).Name} (build_prop {id} puts one in yours)" : $"; the nearest is in {l.Site.Name}, {l.CenterWorld.DistanceTo(Me):0} m away (walk_to {l.Site.Id})";
        }

        public bool InReach(UseSpot s) => Reaches(s, Me);

        /// <summary>The furniture a tool means, with the player at it.</summary>
        async Task<UseSpot> At(McpCtx c, McpArgs a)
        {
            bool go = a.Bool("go", false);
            var s = Meant(a.Str("object"), go);
            if (go)
            {
                Close(); Stop();
                // (in front of it, or beside or behind it where that is another room)
                for (int i = 0; i < 4; i++)
                {
                    float turn = new[] { 0f, 1f, -1f, 2f }[i] * Mathf.Pi / 2f, yaw = s.At.Basis.GetEuler().Y + turn;
                    float off = (i is 1 or 2 ? s.Info.W : s.Info.D) * BuildingDims.Tile * 0.5f + (s.Low ? -0.6f : 0.35f);
                    var stand = s.At.Origin + new Basis(Vector3.Up, yaw) * new Vector3(0f, 0.1f, -off);
                    if (!s.InRoom(stand)) continue;
                    world.Player.Teleport(stand, yaw + Mathf.Pi);
                    c.W.Cam.Yaw = yaw + Mathf.Pi; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                    break;
                }
                await c.Frames(8);
            }
            if (!Reaches(s, Me)) throw new McpToolException($"the {s.Info.Name} is {s.At.Origin.DistanceTo(Me):0.#} m away{(s.InRoom(Me) ? "" : ", in another room")}: walk up to it first (x {s.At.Origin.X:0.#}, z {s.At.Origin.Z:0.#})");
            return s;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("use_list", "The things in the houses near the player that can be used, nearest first, with what each does: fires and lamps to put out or light, books (mark a rune stone on the map once a day), a globe (a cave), " +
                "desks (write a letter to a friend), chalkboards, tables (eat a dish: it lasts longer), counters (sell at half price), and furniture that once a day gives something for the bag or a boost. done_today: its group has given its share till six tomorrow morning.",
                S.Object(("within", S.Num("Metres (default 20).", 1, 40)), ("prop", S.Str("Only this kind (its id or name); none near: it says where the nearest is.")), ("limit", S.Int("How many (default 30).", 1, 300))), (c, a) =>
            {
                string p = a.Str("prop");
                var found = Spots.Where(s => s.At.Origin.DistanceTo(Me) <= a.Num("within", 20) && (p == null || p == s.Prop.Id || string.Equals(p, s.Info.Name, StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(s => s.At.Origin.DistanceTo(Me)).ToList();
                int limit = a.Int("limit", 30);
                var o = new JsonObject
                {
                    ["objects"] = new JsonArray(found.Take(limit).Select(s => (JsonNode)Row(s)).ToArray()),
                    ["could_write_to"] = new JsonArray(Pals.Select(f => (JsonNode)new JsonObject { ["id"] = f.Id, ["name"] = f.Name, ["hearts"] = f.Hearts }).ToArray()),
                };
                if (found.Count > limit) o["more"] = found.Count - limit;
                if (found.Count == 0 && p != null && Elsewhere(p) is { Length: > 0 } where) o["elsewhere"] = where[2..];
                return McpToolResult.Compact(o);
            });

            r.Add("use_object", "Uses a thing in a house at the player's side, as the interact key does (use_list). object: which (its key or its prop id; default the nearest in reach). to: for a desk, the friend the letter goes to (name or id). " +
                "text: for a chalkboard, the line (empty wipes it). item, count: for a counter what to sell, for a table the dish to eat. It takes a few seconds, standing still. page: opens the page of a desk, table, counter or board instead (for tests).", S.Object(
                ("object", S.Str("Which.")), ("to", S.Str("Whom a letter goes to.")), ("text", S.Str("What to write on the board.")), ("item", S.Str("What to sell or eat (bag_list).")), ("count", S.Num("How many to sell (default 1).", 1, 999)),
                ("go", S.Bool("Go there first (for tests).")), ("page", S.Bool("Open its page, or shut it (false).")), ("wait", S.Bool("Wait till it is done (default true; false: to look at it)."))), async (c, a) =>
            {
                if (a.Has("page") && !a.Bool("page", true)) { Close(); await c.Frames(2); return McpToolResult.Json(McpState()); }
                var s = await At(c, a);
                int coins = Bag.Coins, things = Bag.Entries.Sum(e => e.Count);
                string says = null, why;
                // (it is put down when one is pushed or still slides a step: once more then, and if that fails too it says so)
                async Task<string> Through(Func<string> begin)
                {
                    int before = uses;
                    for (int go = 0; ; go++)
                    {
                        if (begin() is string no) return no;
                        if (!a.Bool("wait", true)) return null;
                        await c.WaitUntil(() => with == null || reading, 12f, s.Info.Name);
                        if (uses != before) return null;
                        if (go == 1) return "you were pushed or moved before it was done: stand still and try again";
                        await c.Frames(12);
                    }
                }
                void Heard(object o) => says = says == null ? (string)o : says + " " + (string)o;
                Events.On(Events.Toast, Heard);
                try
                {
                    if (a.Bool("page", false)) why = Begin(s);
                    else if (s.Use.Kind is UseKind.Give or UseKind.Good && Spent(s.Use.Group))
                        why = $"the {s.Info.Name} has nothing more for you today: what it and others like it give (use_list: done_today) is there again tomorrow from six in the morning";
                    else switch (s.Use.Kind)
                    {
                        case UseKind.Counter:
                            int n = Sell(a.ReqStr("item"), (int)a.Num("count", 1));
                            why = n == 0 ? "nothing of that in the bag to sell (bag_list)" : null;
                            Used(s);
                            break;
                        case UseKind.Table: why = Eat(a.ReqStr("item")); if (why == null) Used(s); break;
                        case UseKind.Letter:
                            string to = a.ReqStr("to");
                            why = await Through(() => Begin(s, to: Pals.FirstOrDefault(f => f.Id == to || string.Equals(f.Name, to, StringComparison.OrdinalIgnoreCase))?.Id ?? to));
                            break;
                        case UseKind.Board: why = Begin(s, text: a.Str("text") ?? throw new McpToolException("text: what to write on it (empty wipes it)")); break;
                        case UseKind.Fire or UseKind.Lamp or UseKind.Look: why = Begin(s); break;
                        default:
                            why = await Through(() => Begin(s));
                            break;
                    }
                    if (why != null) throw new McpToolException(why);
                    if (a.Bool("wait", true)) await c.WaitUntil(() => with == null || reading, 12f, s.Info.Name);
                    await c.Frames(6);
                }
                finally { Events.Off(Events.Toast, Heard); }
                var o = new JsonObject { ["used"] = s.Prop.Id, ["says"] = says ?? (s.Use.Kind == UseKind.Counter ? $"sold for {Bag.Coins - coins} coins" : null) ?? (IsOpen ? screen.Says : null) ?? (s.Use.Kind switch { UseKind.Fire => s.Out ? "the fire is out" : "the fire burns", UseKind.Lamp => s.Out ? "the light is out" : "the light burns", UseKind.Board => "it is on the board for all to read", _ => null }), ["coins"] = Bag.Coins, ["coins_got"] = Bag.Coins - coins, ["things_got"] = Bag.Entries.Sum(e => e.Count) - things };
                if (Spots.FirstOrDefault(x => x.Key == s.Key) is UseSpot now) o["object"] = Row(now);
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
