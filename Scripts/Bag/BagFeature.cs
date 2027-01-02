// The player's bag (I, or the pause menu): the things they found, each with its picture and what there is to say about
// it (BagScreen.cs). The bag itself is data (Model/Bag.cs). Like the journal it is the player's own and no part of the
// world's save: one file next to the save (*.bag.json), written when it changes, emptied by a real new game, and kept
// while a guest in somebody's world.
// To put something in from another feature: world.Feature<BagFeature>()?.Put("id"), or lay a Pickup in the world.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Bags
{
    [GameFeature("bag", 351)]
    public sealed partial class BagFeature : Node, IGameFeature, IActionSource, IMcpState
    {
        public const string Action = "bag";
        public Bag Bag { get; private set; } = new();
        GameWorld world;
        BagScreen screen;
        int writtenRev = -1;
        bool controlsWere = true, pointerWas;

        static string FilePath => SaveSystem.NothingOwn ? null : System.IO.Path.ChangeExtension(SaveSystem.Path, ".bag.json");

        public void Init(GameWorld w)
        {
            world = w;
            GameInput.Define(Action, Key.I);
            Read();
        }

        // (the world's save only says there is a bag: a game that is loaded keeps it, a real new game empties it)
        public JsonNode Save() => new JsonObject { ["v"] = 1 };
        public void Load(JsonNode data) { }
        public void NewGame()
        {
            // (a save from before there were bags has none: GameWorld.LoadState calls this, and the bag is empty anyway)
            if (SaveSystem.Suspended) return;
            Bag.Clear();
            Write();
        }

        /// <summary>Reads the bag again (the save file changed: an agent's game took on who it plays).</summary>
        public void Reload() => Read();

        void Read()
        {
            Bag = new Bag();
            try
            {
                if (FilePath is string path && System.IO.File.Exists(path)) Bag = Bag.FromJson(JsonNode.Parse(System.IO.File.ReadAllText(path)));
            }
            catch (Exception e) { GD.PrintErr($"[bag] could not read the bag: {e.Message}"); }
            writtenRev = Bag.Revision;
        }

        void Write()
        {
            writtenRev = Bag.Revision;
            if (FilePath is not string path) return;
            try
            {
                var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                using (var fs = System.IO.File.Create(path + ".tmp"))
                using (var jw = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                    Bag.ToJson().WriteTo(jw);
                System.IO.File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) { GD.PrintErr($"[bag] could not write the bag: {e.Message}"); }
        }

        public bool Has(string id) => Bag.Has(id);

        /// <summary>Puts things in the bag and says so (unless <paramref name="quiet"/>: whoever puts it in says it their own way). How many went in.</summary>
        public int Put(string id, int count = 1, bool quiet = false)
        {
            var p = world.Player.GlobalPosition;
            int n = Bag.Put(id, count, world.Time.Day, WorldLayout.RegionAt(new P2(p.X, p.Z)));
            if (n <= 0 || quiet) return n > 0 ? n : 0;
            var item = BagItems.All.Get(id);
            // (how far along it is, once one knows there is a bag)
            world.Toast(Bag.Holds(item) == 1 || Bag.Count(id) == n ? Loc.F("{0}: in your bag ({1})", Loc.T(item.Name), GameInput.KeyName(Action))
                : Loc.F("{0}: {1} of {2}", Loc.T(item.Name), Bag.Count(id), Bag.Holds(item)));
            return n;
        }

        public int Take(string id, int count = 1) => Bag.Take(id, count);

        /// <summary>What a thing is worth, and to whom most.</summary>
        public string Worth(BagItem item)
        {
            var traders = world.Feature<Trade.TradersFeature>();
            if (traders?.Urgent(item) is string now) return Loc.F("Worth {0} coins, triple today to {1}", item.Price, now);
            var keen = traders?.Keenest(item);
            return keen == null ? Loc.F("Worth {0} coins", item.Price) : Loc.F("Worth {0} coins, double to {1}", item.Price, keen);
        }

        public bool IsOpen => screen != null && screen.Visible;

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null) return;
            if (screen == null)
            {
                screen = new BagScreen { Name = "Bag", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (IsOpen && (world.Mode != GameMode.Play || world.Player.Fainted)) Toggle(false);
            if (GameInput.JustPressed(Action) && !GameInput.Typing && (IsOpen || (world.Mode == GameMode.Play && !world.Player.Fainted))) Toggle(!IsOpen);
            if (IsOpen) world.InteractUsed = true;
            if (Bag.Revision != writtenRev) Write();
        }

        /// <summary>Opens or shuts the bag (the player stands still while it is open; the pointer is free).</summary>
        public void Toggle(bool open, string select = null)
        {
            if (screen == null || open == IsOpen) { if (open && select != null) screen?.Select(select); return; }
            if (open)
            {
                controlsWere = world.Player.ControlsEnabled;
                world.Player.ControlsEnabled = false;
                pointerWas = GameInput.WantsPointerLock;
                GameInput.SetPointerLock(false);
                screen.Open(select);
            }
            else
            {
                screen.Close();
                world.Player.ControlsEnabled = controlsWere;
                if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
            }
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (w.Player.Fainted) yield break;
            yield return PlayerAction.Page(Action, Loc.T("Bag"), "bag", 12, news: Bag.Known.Count(e => !e.Seen));
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "bag";
        public JsonNode McpState() => new JsonObject
        {
            ["open"] = IsOpen, ["coins"] = Bag.Coins, ["bag"] = Bag.Size.Id, ["selected"] = IsOpen ? screen.Selected : null,
            ["items"] = new JsonArray(Bag.Known.Select(e => (JsonNode)e.Id).ToArray()),
        };

        JsonObject Listed() => new()
        {
            ["open"] = IsOpen, ["coins"] = Bag.Coins, ["bag"] = Bag.Size.Name, ["holds_times"] = Bag.Size.Halves / 2.0,
            ["bigger_bag"] = Bag.Size.Next is BagSize b ? new JsonObject { ["id"] = b.Id, ["name"] = b.Name, ["cost"] = b.Cost, ["holds_times"] = b.Halves / 2.0, ["sold"] = "at every town shop (shop_buy)" } : null,
            ["items"] = new JsonArray(Bag.Known.Select(e => (JsonNode)new JsonObject
            {
                ["id"] = e.Id, ["name"] = BagItems.All.Get(e.Id).Name, ["about"] = BagItems.All.Get(e.Id).About, ["count"] = e.Count,
                ["room_for"] = Bag.Room(e.Id), ["price"] = BagItems.All.Get(e.Id).Price, ["found_on_day"] = e.Day, ["found_at"] = e.Place, ["seen"] = e.Seen,
            }).ToArray()),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("bag_list", "What the player carries in their bag (the I key): each thing's id, name, what there is to say about it, how many, " +
                "how many more fit, its plain price in coins (0: not for sale; trader_list says who pays what) and when and where it was found; the coins in the purse; which bag it is, how many times as much as the first bag it holds, and the next bigger one the town shops sell. Things lying in the world are picked up with the interact key.", S.Object(), (c, a) => McpToolResult.Json(Listed()));

            r.AddSync("bag_open", "Opens the bag's page (the I key) as a player would (open=false shuts it); select picks a thing by id.", S.Object(
                ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("A thing's id (bag_list)."))), (c, a) =>
            {
                bool open = a.Bool("open", true);
                if (open && c.W.Mode != GameMode.Play) throw new McpToolException("the bag opens while playing (not in the title screen or build mode)");
                Toggle(open, a.Str("select"));
                return McpToolResult.Json(McpState());
            });

            r.AddSync("bag_put", "Puts a thing in the player's bag as if they had found it, or takes it out (for tests). " +
                "Ids: " + string.Join(", ", BagItems.All.Ids.Where(i => !Cooking.Model.Recipes.IsMeal(i))) + "; meals: meal_<herb>_<dish> (" + string.Join(", ", Cooking.Model.Recipes.Dishes.Ids) + ").", S.Object(
                ("id", S.Str("The thing's id.")), ("count", S.Num("How many (default 1).", 1, 99)), ("take", S.Bool("Take it out instead.")), ("coins", S.Num("Coins into the purse as well (negative: out of it).")), ("bag", S.Num("Which bag it is: 0 the first .. 5 the biggest.", 0, 5))), (c, a) =>
            {
                string id = a.ReqStr("id");
                if (!BagItems.All.Has(id)) throw new McpToolException($"no thing '{id}': {string.Join(", ", BagItems.All.Ids.Where(i => !Cooking.Model.Recipes.IsMeal(i)))}");
                if (a.Has("bag")) Bag.Change(BagSizes.At((int)a.Num("bag", 0)));
                int n = (int)a.Num("count", 1);
                int moved = a.Bool("take", false) ? Take(id, n) : Put(id, n);
                if (a.Has("coins")) Bag.Earn((int)a.Num("coins", 0));
                screen?.Refresh();
                var o = Listed();
                o["moved"] = moved;
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
