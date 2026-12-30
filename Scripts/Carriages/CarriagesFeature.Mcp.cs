// The carriages over MCP: what there is and what it costs, buying one from Axel, hitching, driving, riding along.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Carriages.Model;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Carriages
{
    public sealed partial class CarriagesFeature
    {
        public string StateKey => "carriages";
        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Book.All.Count, ["mine"] = Book.Has(Me), ["aboard"] = Aboard?.Entry.Number, ["driving"] = Driven != null, ["seat"] = Seat >= 0 ? Seat : null,
            ["speed"] = Aboard != null ? Math.Round(Aboard.MoveSpeed, 2) : null, ["page_open"] = IsOpen,
        };

        JsonObject Describe(CarriageEntry e)
        {
            var c = NodeOf(e.Number);
            var o = new JsonObject
            {
                ["number"] = e.Number, ["kind"] = e.Kind.Id, ["name"] = e.Kind.Name, ["paint"] = CarriageKinds.Paints[e.Paint].Name, ["owner"] = e.OwnerName, ["mine"] = e.Owner == Me, ["seats"] = e.Kind.Seats.Length,
                ["horse"] = Horses.FirstOrDefault(h => h.Id == e.Horse)?.Look.Name, ["in_shed"] = e.Shed ? true : null,
            };
            if (c == null) return o;
            var riders = new JsonArray();
            if (Aboard == c) riders.Add(new JsonObject { ["who"] = "me", ["seat"] = Seat, ["drives"] = Driven == c });
            foreach (var x in SharedWorld.Others) if (x is RemotePlayer r && SeatOf(r) is { } s && s.In == c) riders.Add(new JsonObject { ["who"] = r.PlayerName, ["seat"] = s.Seat, ["drives"] = s.Seat == 0 });
            o["position"] = McpCtx.V3(c.GlobalPosition); o["yaw"] = Math.Round(c.Yaw, 3); o["speed"] = Math.Round(c.MoveSpeed, 2);
            o["distance"] = Math.Round(c.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1);
            o["riders"] = riders; o["free_seat"] = FreeSeat(c) >= 0; o["i_may_drive"] = MayDrive(c);
            return o;
        }

        Carriage Pick(McpArgs a, Func<Carriage, bool> which = null)
        {
            if (a.OptNum("number") is double n) return NodeOf((int)n) ?? throw new McpToolException($"no carriage {n:0} stands anywhere (carriage_list)");
            return nodes.Values.Where(which ?? (_ => true)).OrderBy(c => c.GlobalPosition.DistanceSquaredTo(world.Player.GlobalPosition)).FirstOrDefault() ?? throw new McpToolException("there is no such carriage (carriage_list)");
        }

        async Task Answered(McpCtx c)
        {
            await c.WaitUntil(() => !Busy, 12, "the cartwright's answer");
            if (LastWhy != null) throw new McpToolException(LastWhy);
        }

        async Task GoTo(McpCtx c, Vector3 at, Vector3 look)
        {
            Close();
            GetOut();
            world.Feature<HorsesFeature>().Dismount();
            var d = look - at;
            float yaw = Mathf.Atan2(-d.X, -d.Z);
            world.Player.Teleport(at + Vector3.Up * 0.1f, yaw);
            c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
            await c.Frames(6);
        }

        async Task AtAxel(McpCtx c, bool go)
        {
            if (Yard == null) throw new McpToolException("there is no cartwright in this world");
            if (go) await GoTo(c, YardFront(), axel.GlobalPosition);
            if (!AtYard()) throw new McpToolException($"stand by {CarriageYard.Cartwright}, the cartwright, first (the yard: {YardFront().X:0}, {YardFront().Z:0})");
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("carriage_list", "The carriages: what Axel, the cartwright, sells (kind, coins, seats) and where the yard is; and every carriage in the world, nearest first: its number, whose it is, the horse before it, who sits in it, whether there is a free seat.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject
                {
                    ["coins"] = Bag?.Coins ?? 0, ["cartwright"] = Yard == null ? null : new JsonObject { ["name"] = CarriageYard.Cartwright, ["x"] = Math.Round(YardFront().X, 1), ["z"] = Math.Round(YardFront().Z, 1), ["distance"] = Math.Round(YardFront().DistanceTo(world.Player.GlobalPosition), 1) },
                    ["for_sale"] = new JsonArray(CarriageKinds.All.Select(k => (JsonNode)new JsonObject { ["kind"] = k.Id, ["name"] = k.Name, ["cost"] = k.Price, ["seats"] = k.Seats.Length, ["about"] = k.About, ["why_not"] = BuyProblem(k) }).ToArray()),
                    ["paints"] = new JsonArray(CarriageKinds.Paints.Select(p => (JsonNode)p.Name).ToArray()),
                    ["carriages"] = new JsonArray(Book.All.OrderBy(e => NodeOf(e.Number)?.GlobalPosition.DistanceSquaredTo(world.Player.GlobalPosition) ?? float.MaxValue).Select(e => (JsonNode)Describe(e)).ToArray()),
                }));

            r.Add("carriage_buy", "Buys a carriage from Axel, the cartwright, standing by them, with the coins in the purse: it is put in the yard. Hitch a horse to it with carriage_hitch.", S.Object(
                ("kind", S.Str("gig (for two), wagon or landau (for six).")), ("paint", S.Str("A paint's name (carriage_list) or its number.")), ("go", S.Bool("Go there first."))), async (c, a) =>
            {
                await AtAxel(c, a.Bool("go", false));
                var k = CarriageKinds.Get(a.ReqStr("kind")) ?? throw new McpToolException("kind must be one of " + string.Join(", ", CarriageKinds.All.Select(x => x.Id)));
                int paint = 0;
                if (a.Str("paint") is string q && !int.TryParse(q, out paint)) paint = Array.FindIndex(CarriageKinds.Paints, p => p.Name.Equals(q, StringComparison.OrdinalIgnoreCase));
                if (paint < 0 || paint >= CarriageKinds.Paints.Length) throw new McpToolException("no such paint (carriage_list)");
                if (Buy(k, paint) is string why) throw new McpToolException(why);
                await Answered(c);
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["bought"] = Describe(Book.Get(LastNumber)), ["coins"] = Bag.Coins });
            }, mutates: true);

            r.Add("carriage_hitch", "Hitches one of your horses to your carriage (as T by it), or lets it out (off=true). A horse farther off walks to it by itself (from 60 m at most: whistle first).", S.Object(
                ("number", S.Num("Which carriage (default the nearest of yours).")), ("horse", S.Str("The horse's id (default the one ridden last, or the nearest).")), ("off", S.Bool("Let the horse out.")), ("go", S.Bool("Go to the carriage first."))), async (c, a) =>
            {
                bool off = a.Bool("off", false);
                var e = off && !a.Has("number") && Driven != null ? Driven : Pick(a, x => x.Entry.Owner == Me);
                if (a.Bool("go", false) && Aboard != e) await GoTo(c, e.Beside(0), e.GlobalPosition);
                float d = e.GlobalPosition.DistanceTo(world.Player.GlobalPosition);
                if (d > 9f) throw new McpToolException($"the carriage is {d:0} m away: go to it first");
                var h = a.Str("horse") is string id ? Horses.FirstOrDefault(x => x.Id == id || x.Look.Name == id) ?? throw new McpToolException("no such horse (horse_list)") : world.Player.Riding as Horse ?? HorseFor(e);
                if ((off ? Unhitch(e) : Hitch(e, h)) is string why) throw new McpToolException(why);
                await Answered(c);
                await c.WaitUntil(() => off ? e.Horse == null : e.Horse != null && !e.Backing, 30, off ? "the horse to be let out" : "the horse to come to the shafts");
                return McpToolResult.Json(Describe(e.Entry));
            }, mutates: true, timeout: 50);

            r.Add("carriage_board", "Gets into a carriage in reach (as E by it): on the box, at the reins, if you may drive it (yours, or its owner sits in it; drive=false sits in the back), else on a free seat behind whoever drives. Driving goes as riding a horse does; guitar_play plays on the way.", S.Object(
                ("number", S.Num("Which carriage (default the nearest).")), ("drive", S.Bool("Take the reins (default: if you may).")), ("seat", S.Num("A seat behind the driver's.")), ("go", S.Bool("Go to it first."))), async (c, a) =>
            {
                var e = Pick(a);
                if (Aboard != null) throw new McpToolException("you sit in a carriage already (carriage_leave)");
                if (world.Player.Riding != null) throw new McpToolException("get off what you ride first");
                if (a.Bool("go", false)) await GoTo(c, e.Beside(1), e.GlobalPosition);
                float d = e.InteractPoint.DistanceTo(world.Player.GlobalPosition);
                if (d > e.InteractRadius + 2f) throw new McpToolException($"the carriage is {d:0} m away: go to it first");
                bool drive = a.Bool("drive", !a.Has("seat") && MayDrive(e));
                if (drive)
                {
                    if (!MayDrive(e)) throw new McpToolException(e.Horse == null ? "there is no horse before it (carriage_hitch)" : HasDriver(e) ? "somebody drives it: drive=false" : "only its owner drives it, or somebody they take along");
                    Drive(e);
                }
                else if (!GetIn(e, a.Has("seat") ? (int)a.Num("seat", 1) : null)) throw new McpToolException("there is no free seat in it");
                await c.Frames(5);
                return McpToolResult.Json(Describe(e.Entry));
            }, mutates: true);

            r.Add("carriage_leave", "Gets out of the carriage you sit in or drive (as E).", S.Object(), async (c, a) =>
            {
                if (Aboard is not { } e) throw new McpToolException("you sit in no carriage");
                if (Driven != null) world.Feature<HorsesFeature>().Dismount(); else GetOut();
                await c.Frames(5);
                return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(world.Player.GlobalPosition), ["carriage"] = Describe(e.Entry) });
            }, mutates: true);

            r.Add("carriage_keep", "At the cartwright's yard, with a carriage of yours: do=bring has it brought there from wherever it stands (free), do=sell sells it for half of what it cost.", S.Object(
                ("number", S.Num("Which carriage.")), ("do", S.Str("bring or sell.")), ("go", S.Bool("Go there first."))), async (c, a) =>
            {
                await AtAxel(c, a.Bool("go", false));
                int n = (int)(a.OptNum("number") ?? throw new McpToolException("which carriage? (number: carriage_list)"));
                string what = a.ReqStr("do");
                if ((what switch { "bring" => Bring(n), "sell" => Sell(n), _ => throw new McpToolException("do must be bring or sell") }) is string why) throw new McpToolException(why);
                await Answered(c);
                await c.Frames(3);
                return McpToolResult.Json(new JsonObject { ["coins"] = Bag.Coins, ["carriage"] = Book.Get(n) is { } e ? Describe(e) : null });
            }, mutates: true);

            r.Add("carriage_open", "Opens the cartwright's page as the interact key does (for tests). go: stands the player there first; open=false shuts it; select: a kind, or own:<number>; paint: a number.", S.Object(
                ("go", S.Bool("Go there first.")), ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("What to pick.")), ("paint", S.Num("The paint."))), async (c, a) =>
            {
                if (!a.Bool("open", true) && !a.Bool("go", false)) { Close(); return McpToolResult.Json(McpState()); }
                await AtAxel(c, a.Bool("go", false));
                if (a.Bool("open", true))
                {
                    Open();
                    if (screen == null) throw new McpToolException("there is no screen here");
                    if (a.Str("select") is string pick) screen.Select(pick);
                    if (a.OptNum("paint") is double p) screen.Paint = (int)p;
                }
                await c.Frames(4);
                return McpToolResult.Json(McpState());
            }, mutates: true);
        }
    }
}
