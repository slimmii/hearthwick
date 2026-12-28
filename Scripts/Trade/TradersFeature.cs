// The traders (who they are and what they pay: Model/Market.cs; where they stand: Model/TraderSpots.cs): each at a wagon
// with a striped canvas and a sign (TradeMeshes.cs), their looks and lines in TraderFolk.cs. E opens the page to sell from
// the bag (TradeScreen.cs). Nerissa buys too, at her shack (Shack/ShackFeature.cs): E talks to her, R sells, once one has
// met her. What they pay double for today each player has to themselves:
// the purse and the day's sales are in the bag (Bag/Model/Bag.cs), so nothing is sent and nothing is in the world's save.
// The map shows their wagons.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Trade
{
    /// <summary>Whoever keeps a wagon.</summary>
    public sealed partial class Keeper : Stander
    {
        public TradersFeature Feature;
        public TraderSpot Spot;
        public Trader Trader => Spot.Trader;
        public override string Called => Trader.Name;
        protected override string Over => $"{Trader.Name}, {Loc.T(Trader.Trade)}";
        public override float InteractRadius => 3f;
        public override string InteractPrompt => Loc.F("Sell to {0}", Trader.Name);
        public override string InteractVerb => Loc.T("Sell");
        public override void Interact(PlayerCharacter p) => Feature.Open(this);

        protected override Appearance Looks => TraderFolk.Of(Trader.Id).Looks;
    }

    /// <summary>Somebody who buys and where they stand: a keeper at their wagon, or Nerissa on her porch.</summary>
    public sealed class Buyer
    {
        public Trader Trader;
        public Stander Who;
        /// <summary>Who and where, in the player's language ("Pomona in Crowcross"), and the place for the MCP.</summary>
        public Func<string> Shown;
        public string Place;
        /// <summary>Where a customer stands, and the way they face there.</summary>
        public Vector3 Front;
        public float Yaw;
        /// <summary>Does the player know of them?</summary>
        public Func<bool> Known = () => true;
        /// <summary>Where they are (whoever is only made once somebody comes near: where one would stand before them).</summary>
        public Vector3 At => Who.IsInsideTree() ? Who.GlobalPosition : Front;
    }

    [GameFeature("traders", 343)]
    public sealed partial class TradersFeature : Node3D, IGameFeature, IActionSource, IMapMarks, IMcpState
    {
        const float Sight = 230f;
        GameWorld world;
        readonly List<(Keeper Who, OmniLight3D Lantern)> stalls = new();
        /// <summary>Everybody who buys: whoever keeps a wagon, then Nerissa.</summary>
        readonly List<Buyer> buyers = new();
        TradeScreen screen;
        bool controlsWere = true, pointerWas;
        int chat;

        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string DayKey => Market.DayKey(WorldLayout.Seed, Market.Day(world.Time.Day, world.Time.Hour));
        public int Sold(Trader t, string item) => Bag?.Sold(DayKey, t.Id, item) ?? 0;
        public IReadOnlyList<Buyer> Buyers => buyers;

        // ---- what is wanted most today (Market.Wanted), on the notice boards (NoticeFeature.cs)
        Notice today; string todayOf;
        /// <summary>What somebody pays triple for today (null: nobody is here to want anything).</summary>
        public Notice Today
        {
            get
            {
                if (todayOf != DayKey) { todayOf = DayKey; today = Market.Wanted(WorldLayout.Seed, Market.Day(world.Time.Day, world.Time.Hour), stalls.Select(s => s.Who.Trader)); }
                return today;
            }
        }
        /// <summary>The player has read today's notice.</summary>
        public bool Heard => Bag?.NewsOf == DayKey;
        public void Hear() => Bag?.ReadNews(DayKey);
        /// <summary>Somebody else who buys, at a stall of another feature (Dwarves/MineFeature.cs).</summary>
        public void Add(Buyer b) => buyers.Add(b);
        public Buyer Find(Trader t) => buyers.FirstOrDefault(b => b.Trader == t);

        public PriceKind KindOf(Trader t, BagItem i) => Market.Kind(t, i, Sold(t, i.Id), Today);
        public int Total(Trader t, BagItem i, int count) => Market.Total(t, i, Sold(t, i.Id), count, Today);
        /// <summary>What they would pay for so many, as far as the player can know (the notice only once it was read, or they stand there).</summary>
        public int Reckon(Buyer b, BagItem i, int count) => Market.Buys(b.Trader, i) ? Market.Total(b.Trader, i, Sold(b.Trader, i.Id), count, Told(b)) : 0;
        /// <summary>Does the player stand by them, near enough to sell?</summary>
        public bool By(Buyer b) => b.Known() && b.At.DistanceTo(world.Player.GlobalPosition) < 4.5f;
        public bool IsOpen => screen != null && screen.Visible;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Traders";
            var shapes = new StaticShapes(GetWorld3D());
            foreach (var spot in TraderSpots.Get(w.HF))
            {
                var xf = new Transform3D(new Basis(Vector3.Up, spot.Yaw), new Vector3(spot.At.X, spot.Ground, spot.At.Z));
                AddChild(new MeshInstance3D { Name = "Wagon" + spot.Trader.Id, Mesh = TradeMeshes.Wagon(spot.Trader.Id), Transform = xf, VisibilityRangeEnd = 500f });
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(0f, 0.75f, 0.03f)), new Vector3(2.6f, 1.5f, 1.3f));
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(0f, 2f, 0f)), new Vector3(2.8f, 1f, 1.5f));
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(1.75f, 0.3f, 0.02f)), new Vector3(0.9f, 0.6f, 0.6f));
                var at = spot.ToWorld(TraderSpot.Keeper);
                var keeper = new Keeper { Name = spot.Trader.Id, Feature = this, Spot = spot, Rest = spot.Yaw, Position = new Vector3(at.X, w.HF.Height(at.X, at.Z), at.Z) };
                AddChild(keeper);
                shapes.Cylinder(at.X, keeper.Position.Y, at.Z, 0.28f, 1.5f);
                w.Interactables.Add(keeper);
                var lantern = new OmniLight3D
                {
                    Position = xf * (TradeMeshes.LanternAt + new Vector3(0f, -0.1f, -0.2f)), LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.4f, OmniRange = 6.5f, Visible = false,
                    ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 25f,
                };
                AddChild(lantern);
                stalls.Add((keeper, lantern));
                var front = spot.ToWorld(TraderSpot.Customer);
                buyers.Add(new Buyer
                {
                    Trader = spot.Trader, Who = keeper, Place = spot.Town?.Name ?? "by the cable car's valley station", Front = new Vector3(front.X, w.HF.Height(front.X, front.Z), front.Z), Yaw = spot.Yaw + Mathf.Pi,
                    Shown = () => spot.Town != null ? Loc.F("{0} in {1}", spot.Trader.Name, spot.Town.Name) : Loc.F("{0} by the cable car", spot.Trader.Name),
                });
            }
            int wagons = Market.Traders.All.Count(t => !t.Home);
            if (stalls.Count < wagons) GD.PrintErr($"[traders] room for only {stalls.Count} of {wagons} traders");
            if (w.Feature<Shack.ShackFeature>() is { Her: not null } shack)
                buyers.Add(new Buyer
                {
                    Trader = Market.Traders.Get(Market.Nerissa), Who = shack.Her, Place = "her shack on the beach", Front = shack.Porch, Yaw = shack.PorchYaw, Known = () => shack.Met,
                    Shown = () => Loc.F("{0} on the beach", Shack.Nerissa.HerName),
                });
        }

        public void NewGame() { chat = 0; foreach (var (k, _) in stalls) k.Hush(); }
        public void Load(JsonNode data) => NewGame();

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new TradeScreen { Name = "Trade", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            foreach (var (k, lantern) in stalls)
            {
                float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(k.GlobalPosition) : 0f;
                bool show = far < Sight;
                if (k.Visible != show) k.Visible = show;
                k.Rig.Animate = far < 100f;
                lantern.Visible = show && world.Time.Night > 0.3f;
                if (show) k.Step(dt, world);
            }
            // (talking is what the interact key is for at Nerissa's)
            if (!IsOpen && world.Mode == GameMode.Play && GameInput.JustPressed(SideKey) && Aside(world.Focus) is Buyer b) Open(b);
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        // ---------------------------------------------------------------- selling

        /// <summary>Who pays triple for a thing today, as far as the player has read, or null (they have enough of it, too).</summary>
        public string Urgent(BagItem item) => Heard && Today is Notice n && n.Item == item && KindOf(n.Trader, item) == PriceKind.Triple ? Find(n.Trader).Shown() : null;

        /// <summary>Who pays double for a thing ("Pomona in Crowcross"), as far as the player knows, in their language, or null.</summary>
        public string Keenest(BagItem item)
        {
            string all = null;
            foreach (var b in buyers.Where(b => b.Trader.Want(item.Id) && b.Known())) all = all == null ? b.Shown() : Loc.F("{0} or {1}", all, b.Shown());
            return all;
        }

        /// <summary>What sells to somebody whose interact key does something else.</summary>
        const string SideKey = GameInput.Rotate;
        Buyer Aside(IInteractable focus) => focus is Stander and not (Keeper or Dwarves.Miner) ? buyers.FirstOrDefault(b => b.Who == focus && b.Known()) : null;

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Aside(w.Focus) is Buyer b) yield return PlayerAction.Key(SideKey, Loc.F("Sell to {0}", b.Trader.Name), ActionSlot.Focus, -90) with { Short = Loc.T("Sell") };
        }

        public void Open(Keeper k) => Open(buyers.First(b => b.Who == k));

        public void Open(Buyer b)
        {
            bool goods = Bag != null && Market.Goods(Bag, b.Trader).Any();
            // (the page is for the eye)
            if (AgentMode.Active) { b.Who.Say("What have you got? trader_list says what I pay, trader_sell sells it."); return; }
            if (screen == null || IsOpen) return;
            if (Today?.Trader == b.Trader) Hear();
            world.Feature<Journal.JournalFeature>()?.Met(b.Trader, b.Place);
            b.Who.Wave();
            if (!goods) b.Who.Say(TraderFolk.Of(b.Trader.Id).Hungry);
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open(b);
        }

        public void Close()
        {
            if (!IsOpen) return;
            int earned = screen.Earned;
            var b = screen.With;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            if (earned > 0) b.Who.Say(TraderFolk.Of(b.Trader.Id).Thanks[chat++ % 3]);
        }

        public (int Count, int Coins) Sell(Trader t, string item, int count)
        {
            if (Bag == null) return (0, 0);
            bool urgent = BagItems.All.Get(item) is BagItem i && KindOf(t, i) == PriceKind.Triple;
            var sold = Market.Sell(Bag, DayKey, t, item, count, Today);
            if (sold.Count > 0 && world.Feature<Journal.JournalFeature>() is { } journal)
            {
                journal.SoldTo(t, Find(t)?.Place, sold.Coins);
                if (urgent) { Hear(); journal.Deed("wanted"); }
            }
            return sold;
        }

        // ---------------------------------------------------------------- the map

        public static string MarkOf(Trader t) => "trader_" + t.Id;

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var (k, _) in stalls)
            {
                string who = $"{k.Trader.Name}, {Loc.T(k.Trader.Trade)}";
                if (Heard && Today is Notice n && n.Trader == k.Trader && KindOf(n.Trader, n.Item) == PriceKind.Triple) who = Loc.F("{0} pays triple: {1}", k.Trader.Name, Loc.T(n.Item.Name));
                yield return new MapMark(new Vector3(k.Spot.At.X, k.Spot.Ground, k.Spot.At.Z), who, MarkOf(k.Trader), MapSign.Wagon);
            }
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "trade";
        public JsonNode McpState() => new JsonObject
        {
            ["coins"] = Bag?.Coins ?? 0, ["open"] = IsOpen ? screen.With.Trader.Id : null, ["selected"] = IsOpen ? screen.Selected : null,
            ["near"] = Nearest(3.6f)?.Trader.Id, ["wanted_today"] = WantedJson(),
        };

        /// <summary>Today's notice, once the player has read it (notice_read).</summary>
        public JsonNode WantedJson() => !Heard || Today is not Notice n ? null : new JsonObject
        {
            ["item"] = n.Item.Id, ["trader"] = n.Trader.Id, ["name"] = n.Trader.Name, ["where"] = Find(n.Trader).Place, ["each"] = Market.Price(n.Item, PriceKind.Triple),
            ["for_another"] = Market.WantsMore(n.Trader, n.Item, Sold(n.Trader, n.Item.Id)), ["until"] = "six in the morning",
        };
        /// <summary>The notice as far as this trader's prices show it: to whoever has read it, or stands there and asks.</summary>
        Notice Told(Buyer b) => Heard || Nearest(6f) == b ? Today : null;

        Buyer Nearest(float within) => buyers.Where(b => b.Known() && b.At.DistanceTo(world.Player.GlobalPosition) < within)
            .OrderBy(b => b.At.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault();

        /// <summary>What they want, and what they pay for what is in the bag (anything else: its plain price, or half of it where it comes from).</summary>
        JsonObject Row(Buyer b) => new()
        {
            ["id"] = b.Trader.Id, ["name"] = b.Trader.Name, ["where"] = b.Place, ["x"] = Math.Round(b.Front.X, 1), ["z"] = Math.Round(b.Front.Z, 1),
            ["distance"] = Math.Round(b.At.DistanceTo(world.Player.GlobalPosition), 1), ["saying"] = b.Who.Saying,
            ["wants"] = new JsonObject(b.Trader.Wants.Select(BagItems.All.Get).Select(i => KeyValuePair.Create(i.Id, (JsonNode)new JsonObject
            {
                ["each"] = Market.Price(b.Trader, i, Sold(b.Trader, i.Id), Told(b)), ["double_for_another"] = Market.WantsMore(b.Trader, i, Sold(b.Trader, i.Id)),
            }))),
            ["for_your_bag"] = new JsonObject((Bag == null ? Enumerable.Empty<BagEntry>() : Market.Goods(Bag, b.Trader)).Select(e => KeyValuePair.Create(e.Id, (JsonNode)new JsonObject
            {
                ["count"] = e.Count, ["each"] = Market.Price(b.Trader, BagItems.All.Get(e.Id), Sold(b.Trader, e.Id), Told(b)), ["kind"] = Market.Kind(b.Trader, BagItems.All.Get(e.Id), Sold(b.Trader, e.Id), Told(b)).ToString().ToLowerInvariant(),
            }))),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("trader_list", "The traders who buy what one finds (harvest_list) and catches (fish_keep): where they stand, what they want and what they pay for it now, in coins, and what they pay for what is in the bag. " +
                "Double for what they want (so many of each per day: double_for_another; a bigger bag does not raise it), the plain price (bag_list) for anything else, half for what comes from where they live; triple for the one thing on the notice boards (wanted_today, once it was read: notice_read). And the coins in the purse. Sell with trader_sell.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject { ["coins"] = Bag?.Coins ?? 0, ["wanted_today"] = WantedJson(), ["traders"] = new JsonArray(buyers.Where(b => b.Known()).Select(b => (JsonNode)Row(b)).ToArray()) }));

            r.Add("trader_sell", "Sells things from the bag to the trader the player stands by. item: what (bag_list), or 'all' for everything that can be sold.", S.Object(
                ("item", S.Str("The thing's id, or 'all'.")), ("count", S.Num("How many (default: all of it).", 1, 99))), async (c, a) =>
            {
                if (Nearest(4.5f) is not Buyer k) throw new McpToolException("no trader here: go to one first (trader_list)");
                string item = a.ReqStr("item");
                var what = item == "all" ? Market.Goods(Bag, k.Trader).Select(e => e.Id).ToList() : new List<string> { item };
                var sold = new JsonObject();
                int coins = 0;
                foreach (var id in what)
                {
                    if (BagItems.All.Get(id) is not { Price: > 0 }) throw new McpToolException($"nobody buys '{id}'");
                    if (!Market.Buys(k.Trader, BagItems.All.Get(id))) throw new McpToolException($"{k.Trader.Name} will not hear of buying a fish");
                    var (n, got) = Sell(k.Trader, id, (int)a.Num("count", 99));
                    if (n > 0) { sold[id] = n; coins += got; }
                }
                await c.Frames(2);
                return McpToolResult.Json(new JsonObject { ["to"] = k.Trader.Id, ["sold"] = sold, ["earned"] = coins, ["coins"] = Bag.Coins });
            }, mutates: true);

            r.Add("trade_open", "Opens a trader's page as the interact key does (for tests). go: puts the player in front of that trader's wagon first. open=false shuts it; open left out with go only goes there.", S.Object(
                ("trader", S.Str("who", Market.Traders.Ids)), ("go", S.Bool("Go there first.")), ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("Pick a thing by id."))), async (c, a) =>
            {
                if (!a.Bool("open", true) && !a.Bool("go", false)) { Close(); return McpToolResult.Json(McpState()); }
                var k = a.Str("trader") is string id ? buyers.FirstOrDefault(x => x.Trader.Id == id) : Nearest(6f) ?? buyers.FirstOrDefault();
                if (k == null) throw new McpToolException("no such trader in this world");
                if (a.Bool("go", false))
                {
                    Close();
                    c.W.Player.Teleport(k.Front + Vector3.Up * 0.1f, k.Yaw);
                    c.W.Cam.Yaw = k.Yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                    await c.Frames(6);
                }
                if (a.Bool("open", true))
                {
                    if (Nearest(6f) != k) throw new McpToolException("stand by the trader first (go: true; Nerissa: only once one has met her, see shack)");
                    Open(k);
                    if (a.Str("select") is string pick) screen.Select(pick);
                }
                await c.Frames(2);
                var o = (JsonObject)McpState();
                o["trader"] = Row(k);
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
