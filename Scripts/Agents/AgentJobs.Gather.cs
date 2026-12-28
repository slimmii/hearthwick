// The job gather: the day's finds (Trade/HarvestFeature.cs) of some kinds, the nearest first, one after the other, and then to a trader with
// them if that was asked. What lies where it knows as harvest_list tells it, no more: which oyster has a pearl one sees when it is open. For
// oysters it swims out over them and dives, with an eye on the breath; whoever has the Crystal of the Sea does it as a mermaid, and only
// she gets at the great clams. Crystals (in the caves) and edelweiss (up the mountains) want climbing and finding: those are left to the agent.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Diving;
using Hearthwick.Mcp;
using Hearthwick.Trade;
using Hearthwick.Trade.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        const string Oyster = "oyster";
        static readonly string[] far = { BagItems.GlowCrystal, BagItems.Edelweiss };

        /// <summary>What a find is called before one has it.</summary>
        static string Shown(Find x) => x.Kind == FindKind.Oyster ? Oyster : x.Item;

        /// <summary>A kind of find by id or name, as an agent may write it.</summary>
        static string KindOf(string q)
        {
            string k = q.Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
            foreach (string t in new[] { k, k.TrimEnd('s'), k.EndsWith("ies") ? k[..^3] + "y" : k, k.EndsWith("es") ? k[..^2] : k })
            {
                if (t is Oyster || t == BagItems.Pearl || t == BagItems.Nacre) return Oyster;
                foreach (string id in HarvestFeature.Kinds) if (id == t || BagItems.All.Get(id).Name.Equals(t.Replace('_', ' '), StringComparison.OrdinalIgnoreCase)) return id;
            }
            throw new McpToolException($"nothing called '{q}' to gather: {string.Join(", ", HarvestFeature.Kinds.Where(i => i != BagItems.Pearl && i != BagItems.Nacre && !far.Contains(i)).Append(Oyster))}");
        }

        void RegisterGather(McpRegistry r)
        {
            r.Add("gather", "A job: goes round picking up the day's finds of the kinds you name, the nearest first (walks there, picks, on to the next), till it has count of them, your bag is full of them or there " +
                "are none left near; with sell_to it then walks to that trader and sells them. Oysters it dives for by itself (a black pearl only a mermaid gets, so have the Crystal of the Sea). Not for glow crystals and edelweiss: those are up to you (harvest_list, harvest_pick). " +
                "It keeps going while you talk, look or wait; with no arguments it waits for the job again, stop ends it.", S.Object(
                    ("items", S.Arr("What: ids from harvest_list, e.g. [\"honey\", \"pumpkin\"], or [\"oyster\"]. Left out: whatever is ripe near you on land.", S.Str("id"))),
                    ("count", S.Int("How many in all (default: as many as the bag has room for).", 1, 200)),
                    ("radius", S.Num("How far from where you are now to look, metres (default 200).", 10, 2500)),
                    ("sell_to", S.Str("Then sell them to this trader (name or id from trader_list), or 'best': whoever pays most for them.")), WaitArg), (c, a) => Tool(c, a, "gather", () =>
                {
                    var h = W.Feature<HarvestFeature>() ?? throw new McpToolException("there is nothing to gather in this world");
                    if (Bag == null) throw new McpToolException("you have no bag");
                    var kinds = a.Node("items") is JsonValue one && one.TryGetValue(out string text) ? text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(KindOf).ToHashSet() : a.StrList("items")?.Select(KindOf).ToHashSet();
                    if (kinds != null && kinds.FirstOrDefault(k => far.Contains(k)) is string no) throw new McpToolException($"{no} is not to be had by walking: find your own way there (harvest_list), then harvest_pick");
                    if (kinds?.Contains(BagItems.BlackPearl) == true && W.Feature<BagFeature>()?.Has(BagItems.SeaCrystal) != true) throw new McpToolException("the great clams open only for a mermaid: you need the Crystal of the Sea for black pearls");
                    var buyer = a.Str("sell_to") is { Length: > 0 } to && to.ToLowerInvariant() != "best" ? BuyerOf(to) : null;
                    bool sell = a.Str("sell_to") is { Length: > 0 };
                    int count = a.Int("count", 999);
                    float radius = (float)a.Num("radius", 200);
                    return j => Gather(j, h, kinds, count, radius, sell, buyer);
                }), mutates: true, timeout: 280);
        }

        Buyer BuyerOf(string q)
        {
            var known = W.Feature<TradersFeature>()?.Buyers.Where(b => b.Known()).ToList() ?? new List<Buyer>();
            return known.FirstOrDefault(b => b.Trader.Id.Equals(q, StringComparison.OrdinalIgnoreCase)) ?? known.FirstOrDefault(b => b.Trader.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                   ?? throw new McpToolException($"no trader '{q}' that you know of (trader_list)");
        }

        async Task<string> Gather(Job j, HarvestFeature h, HashSet<string> kinds, int count, float radius, bool sell, Buyer buyer)
        {
            await OnFoot(j);
            if (P.Riding != null) throw new McpToolException("you are in a boat: boat_leave first");
            var start = f.Me;
            var skip = new HashSet<int>();
            var got = new HashSet<string>();   // (the kinds it has some of now: what is sold)
            int failed = 0, day = h.Today.Day;
            string why = null;
            // (an oyster is worth a dive as long as either of what may be in it goes in the bag)
            bool Room(Find x) => x.Kind == FindKind.Oyster ? Bag.Room(BagItems.Nacre) > 0 && Bag.Room(BagItems.Pearl) > 0 : Bag.Room(x.Item) > 0;
            bool Wanted(Find x) => (kinds == null ? !h.InSea(x) && !far.Contains(x.Item) : kinds.Contains(Shown(x))) && h.There(x) && !skip.Contains(x.Id) && Flat(h.LiesAt(x) - start) <= radius;
            while (why == null)
            {
                if (j.All >= count) { why = null; break; }
                if (h.Today.Day != day) { skip.Clear(); day = h.Today.Day; }
                var near = h.Finds.Where(Wanted).ToList();
                var next = near.Where(Room).OrderBy(x => Flat(h.LiesAt(x) - f.Me)).FirstOrDefault();
                if (next == null)
                {
                    // (full of them before it began: those are for selling then)
                    foreach (var x in near) if (Bag.Count(x.Item) > 0) got.Add(x.Item);
                    why = near.Count > 0 ? $"your bag is full of {string.Join(" and ", near.Select(Shown).Distinct())}" : skip.Count > 0 ? "no more within reach here" : j.All > 0 ? $"no more within {radius:0} m of where you began" : $"there is none within {radius:0} m (harvest_list has all there is today)";
                    break;
                }
                j.Doing = $"on the way to {Shown(next)} ({Flat(h.LiesAt(next) - f.Me):0} m)";
                string item = next.Item;
                int had = Bag.Count(item);
                string no = h.InSea(next) ? await Under(j, h, next) : await Walk(j, () => h.GoTo(next), 0.7f, Shown(next), () => h.There(next));
                if (no == "it is gone") continue;
                if (no == null && !h.InReach(next, 0.4f)) no = "one does not get near enough to it";
                if (no == null)
                {
                    if (!h.InSea(next)) await f.FaceTowards(j.C, h.LiesAt(next));
                    no = h.Take(next) is string s ? string.Format(System.Globalization.CultureInfo.InvariantCulture, s, BagItems.All.Get(item).Name) : null;
                    for (int i = 0; no == null && i < 120 && h.Pending(next); i++) await j.C.Frames(1);
                    if (no == null && Bag.Count(item) <= had) no = "someone was quicker";
                }
                if (no == null) { j.Add(item); got.Add(item); failed = 0; await j.C.Frames(6); continue; }
                skip.Add(next.Id);
                if (no == "someone was quicker") continue;
                j.Note($"{Shown(next)} at ({next.At.X:0}, {next.At.Z:0}): {no}");
                if (++failed >= 4) why = "four in a row could not be got at (see notes)";
            }
            await Surface(j);
            if (sell && got.Count > 0) await Sell(j, got, buyer);
            else if (sell) j.Note("nothing gathered, so nothing sold");
            if (j.All == 0 && !j.More.ContainsKey("sold")) throw new McpToolException(why ?? "nothing gathered");
            return why;
        }

        /// <summary>To a trader with what was gathered.</summary>
        async Task Sell(Job j, HashSet<string> got, Buyer buyer)
        {
            var tf = W.Feature<TradersFeature>();
            // (what the way costs: a coin for every twenty metres, or it would cross the valley for three more)
            int Worth(Buyer b) => got.Sum(id => tf.Reckon(b, BagItems.All.Get(id), Bag.Count(id)));
            buyer ??= tf.Buyers.Where(b => b.Known() && !b.Trader.Home).OrderByDescending(b => Worth(b) - Flat(b.At - f.Me) / 20f).FirstOrDefault() ?? throw new McpToolException("no trader to sell to");
            string name = buyer.Trader.Name;
            j.Doing = $"on the way to {name} in {buyer.Place}, to sell";
            j.More["trader"] = name;
            if (!tf.By(buyer) && await Walk(j, () => buyer.Who.IsInsideTree() ? buyer.At + (buyer.Front - buyer.At) * 0.8f : buyer.Front, 1f, name, null, false, 900) is string no) throw new McpToolException($"gathered, but could not walk to {name}: {no}");
            for (int i = 0; i < 90 && !tf.By(buyer); i++) await j.C.Frames(1);
            if (!tf.By(buyer)) throw new McpToolException($"gathered, but {name} is not in reach at {buyer.Place}");
            await f.FaceTowards(j.C, buyer.At);
            var sold = new JsonObject();
            int coins = 0;
            foreach (string id in got)
            {
                if (!Market.Buys(buyer.Trader, BagItems.All.Get(id))) { j.Note($"{name} does not buy {id}"); continue; }
                var (n, c) = tf.Sell(buyer.Trader, id, 999);
                if (n > 0) { sold[id] = n; coins += c; }
            }
            j.More["sold"] = sold; j.More["earned"] = coins; j.More["coins"] = Bag.Coins;
        }

        // ---------------------------------------------------------------- one of them (harvest_pick)

        /// <summary>The find harvest_pick is asked for: by id, else the nearest (of a kind). Null: none.</summary>
        public Find FindFor(HarvestFeature h, McpArgs a)
        {
            var there = h.Finds.Where(h.There);
            if (a.Has("id")) return there.FirstOrDefault(x => x.Id == a.Int("id", -1));
            return there.Where(x => a.Str("item") is not { } i || Shown(x) == i).OrderBy(x => Flat(h.LiesAt(x) - f.Me)).FirstOrDefault();
        }

        /// <summary>The last stretch to a find that is near. Null when it is in reach, or why not.</summary>
        public async Task<string> Reach(McpCtx c, HarvestFeature h, Find x)
        {
            float d = Flat(h.LiesAt(x) - f.Me);
            if (d > 60f) return $"it is {d:0} m away: walk_to its x, z first, or let gather do it";
            if (P.Riding != null) return $"it is {d:0.0} m away, and you are riding: get off first";
            var j = new Job { Name = "harvest_pick", C = c };
            if (h.InSea(x)) return await Under(j, h, x);
            if (await Walk(j, () => h.GoTo(x), 0.7f, Shown(x), () => h.There(x), most: 60) is string no) return no;
            await f.FaceTowards(c, h.LiesAt(x));
            return h.InReach(x, 0.4f) ? null : "one does not get near enough to it on foot";
        }

        // ---------------------------------------------------------------- under water

        const float NearShell = 1.4f;

        /// <summary>Over a shell, and down to it. Null when it is in reach, or why not.</summary>
        async Task<string> Under(Job j, HarvestFeature h, Find x)
        {
            var at = h.LiesAt(x);
            var mer = W.Feature<MermaidFeature>();
            bool clam = x.Kind == FindKind.Clam;
            // (from one of a bed to the next one stays under)
            if (!P.Diving || Flat(at - P.GlobalPosition) > (P.Mermaid ? 60f : 14f))
            {
                await Surface(j);
                if (Flat(at - f.Me) > 3f && await Walk(j, () => new Vector3(at.X, f.Me.Y, at.Z), 2.2f, Shown(x), () => h.There(x)) is string no) return no;
            }
            if (!P.Mermaid && mer != null && mer.Problem() == null)
            {
                if (mer.Use() == null) await j.C.WaitUntil(() => !mer.Turning, 10, "the crystal");
            }
            if (clam && !P.Mermaid) return "a great clam opens only for a mermaid, and you could not turn into one here";
            j.Doing = $"diving for {Shown(x)}";
            float reach = clam ? 2.4f : NearShell;
            var last = P.GlobalPosition;
            float stuck = 0f, spent = 0f;
            int bumps = 0;
            try
            {
                while (true)
                {
                    if (!h.There(x)) return "it is gone";
                    if (P.Fainted) return "you fainted";
                    var to = at + Vector3.Up * 0.5f;
                    var d = to - P.GlobalPosition;
                    // up for air while there is enough of it left to get there
                    float deep = Mathf.Max(P.DiveDepth, 0f);
                    if (P.Diving && !P.Mermaid && P.Air < 0.18f + deep / 1.6f / Player.PlayerCharacter.AirTime)
                    {
                        await Surface(j);
                        await j.C.WaitUntil(() => P.Air > 0.98f, 12, "getting one's breath back");
                        continue;
                    }
                    if (h.InReach(x) && d.Length() < reach + 0.6f) return null;
                    if (!P.Swimming && !P.Diving) return "the water is too shallow to swim there";
                    float flat = Flat(d);
                    W.Cam.Yaw = Mathf.Atan2(-d.X, -d.Z);
                    // (the way down goes by the camera's pitch, as steep as a player can look; steeper with the key for down)
                    W.Cam.Pitch = Mathf.Clamp(0.3f - Mathf.Atan2(d.Y, Mathf.Max(flat, 0.3f)), -0.35f, 1.2f);
                    bool up = bumps > 0 && stuck < 0f;
                    Hold(GameInput.Forward, flat > 0.35f);
                    Hold(GameInput.Walk, !up && (!P.Diving || d.Y < -0.4f && -d.Y > flat * 1.1f));
                    Hold(GameInput.Jump, up || P.Diving && d.Y > 0.6f && d.Y > flat);
                    await j.C.Frames(1);
                    float dt = (float)W.GetProcessDeltaTime();
                    spent += dt; stuck += dt;
                    if (P.GlobalPosition.DistanceTo(last) > 0.5f) { last = P.GlobalPosition; if (stuck > 0f) stuck = 0f; }
                    else if (stuck > 2.5f) { stuck = -1.2f; if (++bumps > 4) return "something is in the way down to it"; }
                    if (spent > 90f) return "it took too long to dive to";
                }
            }
            finally { LetGo(); }
        }

        /// <summary>Up to the surface, if under it.</summary>
        async Task Surface(Job j)
        {
            if (!P.Diving) return;
            Hold(GameInput.Jump, true);
            try { await j.C.WaitUntil(() => !P.Diving, 60, "coming up"); }
            finally { LetGo(); }
        }
    }
}
