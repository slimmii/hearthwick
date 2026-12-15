// The traders (who they are and what they pay: Model/Market.cs; where they stand: Model/TraderSpots.cs): each at a wagon
// with a striped canvas and a sign (TradeMeshes.cs), the grocer in the snowy north, the jeweller in a green town inland.
// E opens the page to sell from the bag (TradeScreen.cs). What they pay double for today each player has to themselves:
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
        public override void Interact(PlayerCharacter p) => Feature.Open(this);

        protected override Appearance Looks => Trader.Id == Market.Grocer
            ? new()
            {
                Name = Trader.Name, Skin = 1, Hair = "bun", HairColor = 6, Eyes = "happy", Brows = "soft", Mouth = "grin", Nose = "round", Blush = true,
                Outfit = "apron", OutfitColor = 4, OutfitColor2 = 11, PantsColor = 13, ShoeColor = 13, Hat = "none", Extra = "scarf", ExtraColor = 0, Height = 0.98f, Build = 1.16f,
            }
            : new()
            {
                Name = Trader.Name, Skin = 4, Hair = "curly", HairColor = 0, Eyes = "lashes", EyeColor = 4, Brows = "arched", Mouth = "smile", Nose = "button", Blush = false,
                Outfit = "noble", OutfitColor = 7, OutfitColor2 = 2, PantsColor = 15, ShoeColor = 13, Hat = "beret", HatColor = 7, Extra = "glasses", ExtraColor = 2, Height = 1.05f, Build = 0.92f,
            };
    }

    [GameFeature("traders", 343)]
    public sealed partial class TradersFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        const float Sight = 230f;
        GameWorld world;
        readonly List<(Keeper Who, OmniLight3D Lantern)> stalls = new();
        TradeScreen screen;
        bool controlsWere = true, pointerWas;
        int chat;

        public IEnumerable<Keeper> Keepers => stalls.Select(s => s.Who);
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string DayKey => Market.DayKey(WorldLayout.Seed, Market.Day(world.Time.Day, world.Time.Hour));
        public int Sold(Trader t, string item) => Bag?.Sold(DayKey, t.Id, item) ?? 0;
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
            }
            if (stalls.Count < Market.Traders.Count) GD.PrintErr($"[traders] room for only {stalls.Count} of {Market.Traders.Count} traders");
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
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        // ---------------------------------------------------------------- selling

        /// <summary>Who pays double for a thing ("Pomona in Crowcross"), in the player's language, or null.</summary>
        public string Keenest(BagItem item)
        {
            var s = TraderSpots.Get(world.HF).FirstOrDefault(x => x.Trader.Want(item.Id));
            return s == null ? null : Where(s);
        }

        static string Where(TraderSpot s) => s.Town != null ? Loc.F("{0} in {1}", s.Trader.Name, s.Town.Name) : Loc.F("{0} by the cable car", s.Trader.Name);

        public void Open(Keeper k)
        {
            bool goods = Bag != null && Market.Goods(Bag).Any();
            // (the page is for the eye)
            if (AgentMode.Active) { k.Say("What have you got? trader_list says what I pay, trader_sell sells it."); return; }
            if (screen == null || IsOpen) return;
            k.Wave();
            if (!goods) k.Say(Hungry(k.Trader));
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open(k);
        }

        public void Close()
        {
            if (!IsOpen) return;
            int earned = screen.Earned;
            var k = screen.With;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            if (earned > 0) k.Say(Thanks(k.Trader)[chat++ % 3]);
        }

        static string Hungry(Trader t) => t.Id == Market.Grocer
            ? Loc.N("Nothing grows up here but icicles. Bring me cabbages, pumpkins, apples, anything with a bit of green on it, and I'll pay you double.")
            : Loc.N("Everybody here wants something from the sea, and nobody here can swim. Bring me pearls and mother-of-pearl, and I'll pay you double.");

        static string[] Thanks(Trader t) => t.Id == Market.Grocer
            ? new[] { Loc.N("Soup tonight! Proper soup, with things in it."), Loc.N("Mind the ice on your way out. And come back with more."), Loc.N("You've no idea how long I've been looking at turnips.") }
            : new[] { Loc.N("Oh, look at that shine. I may keep one for myself."), Loc.N("A pleasure. I polish everything twice, so come back tomorrow."), Loc.N("And you simply held your breath? Remarkable.") };

        public (int Count, int Coins) Sell(Trader t, string item, int count)
        {
            if (Bag == null) return (0, 0);
            return Market.Sell(Bag, DayKey, t, item, count);
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var (k, _) in stalls) yield return new MapMark(new Vector3(k.Spot.At.X, k.Spot.Ground, k.Spot.At.Z), $"{k.Trader.Name}, {Loc.T(k.Trader.Trade)}", "trader_" + k.Trader.Id, MapSign.Wagon);
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "trade";
        public JsonNode McpState() => new JsonObject
        {
            ["coins"] = Bag?.Coins ?? 0, ["open"] = IsOpen ? screen.With.Trader.Id : null, ["selected"] = IsOpen ? screen.Selected : null,
            ["near"] = Nearest(3.6f)?.Trader.Id,
        };

        Keeper Nearest(float within) => stalls.Select(s => s.Who).Where(k => k.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within)
            .OrderBy(k => k.GlobalPosition.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault();

        JsonObject Row(Keeper k) => new()
        {
            ["id"] = k.Trader.Id, ["name"] = k.Trader.Name, ["where"] = k.Spot.Town?.Name ?? "by the cable car's valley station", ["x"] = Math.Round(k.Position.X, 1), ["z"] = Math.Round(k.Position.Z, 1),
            ["distance"] = Math.Round(k.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1), ["saying"] = k.Saying,
            ["pays"] = new JsonObject(BagItems.All.All.Where(i => i.Price > 0).Select(i => KeyValuePair.Create(i.Id, (JsonNode)new JsonObject
            {
                ["each"] = Market.Price(k.Trader, i, Sold(k.Trader, i.Id)), ["kind"] = Market.Kind(k.Trader, i, Sold(k.Trader, i.Id)).ToString().ToLowerInvariant(),
                ["double_for_another"] = Market.WantsMore(k.Trader, i, Sold(k.Trader, i.Id)), ["in_bag"] = Bag?.Count(i.Id) ?? 0,
            }))),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("trader_list", "The traders who buy what one finds (harvest_list): where they stand and what they pay for each thing now, in coins. Double for what they want (as many as fit in a bag, " +
                "per day), half for what grows where they live. And the coins in the purse. Sell with trader_sell.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject { ["coins"] = Bag?.Coins ?? 0, ["traders"] = new JsonArray(stalls.Select(s => (JsonNode)Row(s.Who)).ToArray()) }));

            r.Add("trader_sell", "Sells things from the bag to the trader the player stands by. item: what (bag_list), or 'all' for everything that can be sold.", S.Object(
                ("item", S.Str("The thing's id, or 'all'.")), ("count", S.Num("How many (default: all of it).", 1, 99))), async (c, a) =>
            {
                if (Nearest(4.5f) is not Keeper k) throw new McpToolException("no trader here: go to one first (trader_list)");
                string item = a.ReqStr("item");
                var what = item == "all" ? Market.Goods(Bag).Select(e => e.Id).ToList() : new List<string> { item };
                var sold = new JsonObject();
                int coins = 0;
                foreach (var id in what)
                {
                    if (BagItems.All.Get(id) is not { Price: > 0 }) throw new McpToolException($"nobody buys '{id}'");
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
                var k = a.Str("trader") is string id ? stalls.Select(s => s.Who).FirstOrDefault(x => x.Trader.Id == id) : Nearest(6f) ?? stalls.Select(s => s.Who).FirstOrDefault();
                if (k == null) throw new McpToolException("no such trader in this world");
                if (a.Bool("go", false))
                {
                    Close();
                    var at = k.Spot.ToWorld(TraderSpot.Customer);
                    c.W.Player.Teleport(c.W.Terrain.OnGround(at.X, at.Z) + Vector3.Up * 0.1f, k.Spot.Yaw + Mathf.Pi);
                    c.W.Cam.Yaw = k.Spot.Yaw + Mathf.Pi; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                    await c.Frames(6);
                }
                if (a.Bool("open", true))
                {
                    if (Nearest(6f) != k) throw new McpToolException("stand by the trader first (go: true)");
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
