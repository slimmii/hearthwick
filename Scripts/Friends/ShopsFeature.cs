// The town shops (where: Model/Shops.cs): a market stall on every town's plaza (GiftMeshes.cs: its awning in the town's
// colour, snow on it in the north), its wares on the counter and the shelves, and whoever keeps it behind the counter. E
// opens the page to buy gifts with the coins in the purse (ShopScreen.cs); they go into the bag, to be given to the
// villagers and residents (FriendsFeature.cs). Each shop sells one of every kind of gift's two, the next town the other; and three
// of the six herbs one cooks with (Cooking/), which hang in bunches along the front of the awning. And every one of them sells the next
// bigger bag than one has (Bag/Model/BagSizes.cs); one stands beside the stall; and glass bottles, to keep something in (spring water, so far: Springs/).
// The purse and the bag are each player's own, so nothing is sent and nothing is in the world's save. The map shows them.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Cooking;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Friends.Model;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Friends
{
    /// <summary>Whoever keeps a gift shop.</summary>
    public sealed partial class ShopKeeper : Stander
    {
        public ShopsFeature Feature;
        public ShopSpot Spot;
        public override string Called => Spot.Name;
        protected override string Over => Loc.F("{0}, gifts and herbs", Spot.Name);
        public override float InteractRadius => 3f;
        public override string InteractPrompt => Loc.F("Buy gifts and herbs from {0}", Spot.Name);
        public override string InteractVerb => Loc.T("See the wares");
        public override void Interact(PlayerCharacter p) => Feature.Open(this);

        protected override Appearance Looks
        {
            get
            {
                var a = Appearance.Random(new Random(unchecked(Spot.Town.Seed * 53 + Spot.Index * 7 + 11)));
                a.Name = Spot.Name;
                a.Outfit = "apron";
                return a;
            }
        }
    }

    [GameFeature("shops", 344)]
    public sealed partial class ShopsFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        const float Sight = 230f;
        /// <summary>How near one comes before the page's pictures are made (m).</summary>
        const float Near = 9f;
        static bool Blind => World.Sight.Blind || AgentMode.Active;
        GameWorld world;
        readonly List<(ShopKeeper Who, OmniLight3D Lantern)> shops = new();
        ShopScreen screen;
        bool controlsWere = true, pointerWas;
        int chat;
        /// <summary>The stall whose page has all its pictures, and for which bag.</summary>
        (ShopKeeper, BagSize) ready;

        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public bool IsOpen => screen != null && screen.Visible;
        public IEnumerable<ShopKeeper> Keepers => shops.Select(s => s.Who);

        /// <summary>What they say (English, Loc.N): to whoever comes, and after they bought something, in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("Welcome! Looking for a present for somebody special?"), Loc.N("Everybody loves a present. The trick is knowing what they love."),
            Loc.N("Have a look round. Everything here is wrapped for free!"),
            Loc.N("Smell that? Picked this morning. One sprig of it, a fire and a fish, and you will not know yourself."),
        };
        static readonly string[] Thanks =
        {
            Loc.N("They'll be ever so pleased, I'm sure."), Loc.N("Wrapped with a bow. Off you go!"), Loc.N("Come back soon. I get new ones in every morning."),
        };

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Shops";
            var shapes = new StaticShapes(GetWorld3D());
            foreach (var spot in Shops.Get(w.HF))
            {
                var xf = new Transform3D(new Basis(Vector3.Up, spot.Yaw), new Vector3(spot.At.X, spot.Ground, spot.At.Z));
                bool snow = WorldLayout.Snowy(spot.At);
                var stall = new MeshInstance3D { Name = "Stall" + spot.Town.Id, Mesh = GiftMeshes.Stall(spot.Index, snow), Transform = xf, VisibilityRangeEnd = 500f };
                AddChild(stall);
                // the wares, on the counter and the shelves
                for (int i = 0; i < spot.Wares.Length && i < GiftMeshes.WareSpots.Length; i++)
                {
                    if (GiftMeshes.New(spot.Wares[i]) is not Node3D ware) continue;
                    var (at, yaw) = GiftMeshes.WareSpots[i];
                    ware.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)).Scaled(Vector3.One * GiftMeshes.WareScale), at);
                    foreach (var m in ware.GetChildren().OfType<MeshInstance3D>()) m.VisibilityRangeEnd = 120f;
                    stall.AddChild(ware);
                }
                // the herbs, head down from the awning's front
                var herbs = spot.Wares.Where(Recipes.Herbs.Has).ToArray();
                for (int i = 0; i < GiftMeshes.HerbSpots.Length && herbs.Length > 0; i++)
                {
                    var (at, turn, size) = GiftMeshes.HerbSpots[i];
                    stall.AddChild(new MeshInstance3D
                    {
                        Name = "Herbs" + i, Mesh = CookingMeshes.Of(herbs[i % herbs.Length]), VisibilityRangeEnd = 60f,
                        Transform = new Transform3D(new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, Mathf.Pi) * Basis.FromScale(Vector3.One * size), at),
                    });
                }
                // a few glass bottles on the counter
                foreach (var (at, turn) in GiftMeshes.BottleSpots)
                    stall.AddChild(new MeshInstance3D
                    {
                        Name = "Bottle", Mesh = Springs.SpringMeshes.Of(BagItems.GlassBottle), VisibilityRangeEnd = 60f,
                        Transform = new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * 1.05f), at),
                    });
                // a bag to show, beside the stall: another one in every town
                var bag = BagSizes.At(1 + spot.Index % (BagSizes.All.Count - 1));
                float tall = BagMeshes.Size(bag.Id).Height;
                stall.AddChild(new MeshInstance3D { Name = "Bag", Mesh = BagMeshes.Of(bag.Id), Transform = new Transform3D(new Basis(Vector3.Up, 0.3f), GiftMeshes.BagAt), VisibilityRangeEnd = 120f });
                shapes.Box(xf * new Transform3D(new Basis(Vector3.Up, 0.3f), GiftMeshes.BagAt + Vector3.Up * tall * 0.5f), new Vector3(0.5f, tall, 0.36f));
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(0f, 0.48f, -0.57f)), new Vector3(2.8f, 0.96f, 0.5f));
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(0f, 1.25f, 0.6f)), new Vector3(2.8f, 2.5f, 0.4f));
                foreach (int sx in new[] { -1, 1 }) shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(sx * 1.33f, 0.5f, -0.05f)), new Vector3(0.14f, 1f, 1.45f));
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3(1.95f, 0.31f, 0f)), new Vector3(0.6f, 0.62f, 0.5f));
                var k = spot.ToWorld(ShopSpot.Keeper);
                var keeper = new ShopKeeper { Name = "Shop_" + spot.Town.Id, Feature = this, Spot = spot, Rest = spot.Yaw, Position = new Vector3(k.X, w.HF.Height(k.X, k.Z), k.Z) };
                AddChild(keeper);
                shapes.Cylinder(k.X, keeper.Position.Y, k.Z, 0.28f, 1.5f);
                w.Interactables.Add(keeper);
                var lantern = new OmniLight3D
                {
                    Position = xf * GiftMeshes.LanternAt, LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.3f, OmniRange = 6f, Visible = false,
                    ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 25f,
                };
                AddChild(lantern);
                shops.Add((keeper, lantern));
            }
            if (shops.Count < WorldLayout.Towns.Count) GD.PrintErr($"[shops] room for only {shops.Count} of {WorldLayout.Towns.Count} shops");
        }

        public void NewGame() { chat = 0; Close(); foreach (var (k, _) in shops) k.Hush(); }
        public void Load(JsonNode data) => NewGame();

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new ShopScreen { Name = "Shop", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            ShopKeeper by = null;
            foreach (var (k, lantern) in shops)
            {
                float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(k.GlobalPosition) : 0f;
                bool show = far < Sight;
                if (k.Visible != show) k.Visible = show;
                k.Rig.Animate = far < 100f;
                lantern.Visible = show && world.Time.Night > 0.3f;
                if (!show) continue;
                k.Step(dt, world);
                if (k.Position.DistanceSquaredTo(world.Player.GlobalPosition) < Near * Near) by = k;
            }
            if (!IsOpen)
            {
                // (whoever walks up to a stall finds its pictures ready: one a frame, for the one they stand by)
                if (by != null && screen != null && !Blind && world.Mode == GameMode.Play && ready != (by, Bag?.Size) && !screen.Prepare(by)) ready = (by, Bag?.Size);
                return;
            }
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        // ---------------------------------------------------------------- buying

        /// <summary>What a shop sells this player: its gifts and herbs, and, the same in every shop, glass bottles and the next bigger bag than theirs.</summary>
        public string[] WaresOf(ShopKeeper k) => Bag?.Size.Next is BagSize b ? [.. k.Spot.Wares, BagItems.GlassBottle, b.Id] : [.. k.Spot.Wares, BagItems.GlassBottle];
        /// <summary>A thing a shop sells, a bag among them.</summary>
        public static BagItem Ware(string id) => BagSizes.Get(id)?.Ware ?? BagItems.All.Get(id);

        /// <summary>Why one cannot buy a thing now (English, Loc.N), or null.</summary>
        public string Problem(string item)
        {
            if (Bag == null || Ware(item) is not { Cost: > 0 } i) return Loc.N("That is not for sale here");
            var bag = BagSizes.Get(item);
            if (bag != null && bag != Bag.Size.Next) return Loc.N("That is not for sale here");
            if (bag == null && Bag.Room(item) <= 0) return Loc.N("There's no more room for that in your bag");
            if (Bag.Coins < i.Cost) return Loc.N("Not enough coins");
            return null;
        }

        /// <summary>Buys things (as many as there are coins and room for): how many.</summary>
        public int Buy(ShopKeeper k, string item, int count = 1)
        {
            int n = 0;
            for (; n < count && Problem(item) == null && WaresOf(k).Contains(item); n++)
            {
                if (BagSizes.Get(item) is BagSize bigger) { Bag.Earn(-bigger.Cost); NewBag(bigger); return 1; }
                Bag.Earn(-BagItems.All.Get(item).Cost);
                world.Feature<BagFeature>().Put(item);
            }
            return n;
        }

        void NewBag(BagSize b)
        {
            BagItem apple = BagItems.All.Get(BagItems.Apple);
            int had = Bag.Holds(apple);
            Bag.Change(b);
            world.Toast(Loc.F("{0}: {1} apples go in now, not {2}, and more of everything else", Loc.T(b.Name), Bag.Holds(apple), had));
            if (b == BagSizes.Biggest) world.Feature<Journal.JournalFeature>()?.Deed("strongpack");
        }

        public void Open(ShopKeeper k)
        {
            if (AgentMode.Active) { k.Say("Have a look! shop_list says what I sell, shop_buy buys it."); return; }
            if (screen == null || IsOpen) return;
            k.Wave();
            k.Say(Hello[chat++ % Hello.Length]);
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open(k);
        }

        public void Close()
        {
            if (!IsOpen) return;
            int bought = screen.Bought;
            var k = screen.With;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            if (bought > 0) k.Say(Thanks[chat++ % Thanks.Length]);
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var (k, _) in shops)
                yield return new MapMark(new Vector3(k.Spot.At.X, k.Spot.Ground, k.Spot.At.Z), Loc.F("{0}'s gifts and herbs", k.Spot.Name), k.Spot.Id, MapSign.Shop);
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "shop";
        public JsonNode McpState() => new JsonObject
        {
            ["coins"] = Bag?.Coins ?? 0, ["open"] = IsOpen ? screen.With.Spot.Id : null, ["selected"] = IsOpen ? screen.Selected : null, ["near"] = Nearest(3.6f)?.Spot.Id,
        };

        ShopKeeper Nearest(float within) => Keepers.Where(k => k.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within)
            .OrderBy(k => k.GlobalPosition.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault();

        Vector3 Front(ShopKeeper k)
        {
            var p = k.Spot.ToWorld(ShopSpot.Customer);
            return new Vector3(p.X, world.HF.Height(p.X, p.Z), p.Z);
        }

        JsonObject Row(ShopKeeper k)
        {
            var front = Front(k);
            return new JsonObject
            {
                ["id"] = k.Spot.Id, ["keeper"] = k.Spot.Name, ["town"] = k.Spot.Town.Name, ["x"] = Math.Round(front.X, 1), ["z"] = Math.Round(front.Z, 1),
                ["distance"] = Math.Round(k.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1), ["saying"] = k.Saying,
                ["wares"] = new JsonArray(WaresOf(k).Select(Ware).Select(i => (JsonNode)new JsonObject
                {
                    ["id"] = i.Id, ["name"] = i.Name, ["cost"] = i.Cost, ["kind"] = BagSizes.Get(i.Id) != null ? "bag" : Recipes.Herbs.Has(i.Id) ? "herb" : i.Id == BagItems.GlassBottle ? "bottle" : Gifts.KindOf(i).ToString().ToLowerInvariant(), ["in_bag"] = Bag?.Count(i.Id) ?? 0, ["room"] = BagSizes.Get(i.Id) != null ? 1 : Bag?.Room(i.Id) ?? 0, ["holds_times"] = BagSizes.Get(i.Id) is BagSize b ? b.Halves / 2.0 : null,
                }).ToArray()),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("shop_list", "The town shops (gifts and herbs), nearest first: who keeps each, where one stands to buy (x, z), and what it sells (each of the six kinds of gift has two: every shop sells one of them, " +
                "the next town the other; and three of the six herbs one cooks with, the next town the other three) for how many coins; and in every shop glass bottles (kind bottle: to keep something in, such as spring water, spring_list) and (kind bag) the next bigger bag than the player has, which holds more of everything (holds_times: compared with the first bag); and the coins in the purse. Buy with shop_buy, give gifts with gift_give, cook with cook.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject
                {
                    ["coins"] = Bag?.Coins ?? 0,
                    ["shops"] = new JsonArray(Keepers.OrderBy(k => k.GlobalPosition.DistanceTo(world.Player.GlobalPosition)).Select(k => (JsonNode)Row(k)).ToArray()),
                }));

            r.Add("shop_buy", "Buys gifts, herbs, glass bottles or a bigger bag at the shop the player stands by, with the coins in the purse; what one buys goes into the bag, and everything goes over into a new bag. item: its id (shop_list), count: how many (default 1).", S.Object(
                ("item", S.Str("Its id.")), ("count", S.Num("How many (default 1).", 1, 48))), async (c, a) =>
            {
                if (Nearest(4.5f) is not ShopKeeper k) throw new McpToolException("no shop here: go to one first (shop_list)");
                string item = a.ReqStr("item");
                if (!WaresOf(k).Contains(item)) throw new McpToolException($"{k.Spot.Name} does not sell '{item}' (sells: {string.Join(", ", WaresOf(k))})");
                if (Problem(item) is string why) throw new McpToolException(Loc.T(why));
                int n = Buy(k, item, (int)a.Num("count", 1));
                await c.Frames(2);
                return McpToolResult.Json(new JsonObject { ["shop"] = k.Spot.Id, ["item"] = item, ["bought"] = n, ["spent"] = n * Ware(item).Cost, ["coins"] = Bag.Coins, ["in_bag"] = Bag.Count(item), ["bag"] = Bag.Size.Name });
            }, mutates: true);

            r.Add("shop_open", "Opens a shop's page as the interact key does (for tests). shop: its id or town (shop_list); go: puts the player in front of it first. open=false shuts it; open left out with go only goes there.", S.Object(
                ("shop", S.Str("Its id or town.")), ("go", S.Bool("Go there first.")), ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("Pick a thing by id."))), async (c, a) =>
            {
                if (!a.Bool("open", true) && !a.Bool("go", false)) { Close(); return McpToolResult.Json(McpState()); }
                var k = a.Str("shop") is string q ? Keepers.FirstOrDefault(x => x.Spot.Id == q || string.Equals(x.Spot.Town.Name, q, StringComparison.OrdinalIgnoreCase) || x.Spot.Town.Id == q) : Nearest(6f) ?? Keepers.FirstOrDefault();
                if (k == null) throw new McpToolException("no such shop in this world");
                if (a.Bool("go", false))
                {
                    Close();
                    float yaw = k.Spot.Yaw + Mathf.Pi;
                    c.W.Player.Teleport(Front(k) + Vector3.Up * 0.1f, yaw);
                    c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                    await c.Frames(6);
                }
                if (a.Bool("open", true))
                {
                    if (Nearest(6f) != k) throw new McpToolException("stand by the shop first (go: true)");
                    Open(k);
                    if (a.Str("select") is string pick) screen.Select(pick);
                }
                await c.Frames(2);
                var o = (JsonObject)McpState();
                o["shop"] = Row(k);
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
