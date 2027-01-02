// The player's journal (J): the fish they caught (and let go), the farm animals they led, the dogs that became their
// friends, what they met and found in the sea, what they found to sell and who bought it, and the deeds they did. The book itself is data (Model/JournalBook.cs); this feature keeps it, writes things
// down as they happen, and shows it (JournalScreen.cs: the book; JournalCard: the slip of paper that scribbles a new
// entry in the corner of the screen).
// The journal is the player's own, so it is not part of the world's save (which a guest gets from the host, and which
// the server keeps for everyone): it is one file next to the save, written whenever something is added. A new game
// starts a new one.
// To write something new down from another feature: world.Feature<JournalFeature>()?.Deed("id") for a deed (add it to
// Deeds.All), or Note(kind, id, name) for a thing.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Mcp;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Journal
{
    [GameFeature("journal", 350)]
    public sealed partial class JournalFeature : Node, IGameFeature, IMcpState, IActionSource
    {
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            yield return PlayerAction.Page(Action, Loc.T("Journal"), "journal", 11);
        }

        public const string Action = "journal";
        /// <summary>The towns the player set foot in (for the traveller's deed): entries of this kind, not shown as a page.</summary>
        public const string Place = "place";

        public JournalBook Book { get; private set; } = new();
        GameWorld world;
        /// <summary>The sunken places of this sea, for the sea's chapter.</summary>
        public IReadOnlyList<SeaLife.Model.SeaPlace> SunkenPlaces => world?.Feature<SeaLife.SeaRuinsFeature>()?.Places ?? Array.Empty<SeaLife.Model.SeaPlace>();
        /// <summary>Whoever buys things in this world, for the trade's chapter.</summary>
        public IReadOnlyList<Trade.Buyer> Buyers => world?.Feature<Trade.TradersFeature>()?.Buyers ?? Array.Empty<Trade.Buyer>();
        /// <summary>The runes whose stones the player was told of and has not woken yet, for the runes' chapter.</summary>
        public IEnumerable<string> ToldRunes => world?.Feature<Runestones.RuneStonesFeature>() is Runestones.RuneStonesFeature rs
            ? rs.Stones.Where(n => !Book.Has(JournalBook.Rune, n.Rune.Id) && rs.Told(n.Stone)).Select(n => n.Rune.Id) : Enumerable.Empty<string>();
        JournalScreen screen;
        JournalCard card;
        float pollIn;
        int writtenRev = -1;
        bool controlsWere = true;

        static string FilePath => SaveSystem.NothingOwn ? null : System.IO.Path.ChangeExtension(SaveSystem.Path, ".journal.json");

        public void Init(GameWorld w)
        {
            world = w;
            GameInput.Define(Action, Key.J);
            Read();
        }

        // the world's save only says there is a journal: so a game that is loaded keeps its book, and only a new game
        // starts a new one (not a guest's "new game" on joining someone: their own save is suspended meanwhile)
        public JsonNode Save() => new JsonObject { ["v"] = 1 };
        public void Load(JsonNode data) { }
        public void NewGame()
        {
            if (SaveSystem.Suspended) return;
            Book.Clear();
            Write();
        }

        /// <summary>Reads the book again (the save file changed: an agent's game took on who it plays).</summary>
        public void Reload() => Read();

        void Read()
        {
            Book = new JournalBook();
            try
            {
                if (FilePath is string path && System.IO.File.Exists(path)) Book = JournalBook.FromJson(JsonNode.Parse(System.IO.File.ReadAllText(path)));
            }
            catch (Exception e) { GD.PrintErr($"[journal] could not read the journal: {e.Message}"); }
            writtenRev = Book.Revision;
        }

        void Write()
        {
            writtenRev = Book.Revision;
            if (FilePath is not string path) return;
            try { System.IO.File.WriteAllText(path, Book.ToJson().ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true })); }
            catch (Exception e) { GD.PrintErr($"[journal] could not write the journal: {e.Message}"); }
        }

        string Here()
        {
            var p = world.Player.GlobalPosition;
            if (world.Feature<Caves.CavesFeature>()?.PlayerCave is Caves.Cave cave) return cave.Name;
            if (Caves.Caverns.InHalls(p.X, p.Y + 0.5f, p.Z)) return Dwarves.Model.HallsPlan.Name;
            return WorldLayout.RegionAt(new P2(p.X, p.Z));
        }

        // ---------------------------------------------------------------- writing things down

        /// <summary>Writes a thing down (once: count false) and shows the slip of paper when it is new.</summary>
        public Noted Note(string kind, string id, string name, string place = null, float size = 0f, string look = null, bool count = false, bool hold = false)
        {
            var n = Book.Note(kind, id, name, world.Time.Day, world.Time.Hour, place ?? Here(), size, look, count);
            if ((kind != Place || JournalBook.OfTheSea(n.Entry)) && (n.New || hold)) card?.Show(n, hold);
            return n;
        }

        /// <summary>One of the player's dogs was given a new name: its page goes by that name now.</summary>
        public void RenameDog(string old, string name)
        {
            if (Book.Rename(JournalBook.Dog, old, name, name)) Write();
        }

        /// <summary>A fish was caught: one more of its kind in the book, and whatever deeds that makes.</summary>
        public Noted NoteFish(FishSpecies s, float cm, string place, bool snowy)
        {
            var n = Note(JournalBook.Fish, s.Id, s.Name, place, cm, count: true, hold: true);
            if (FishKinds.TimeOf(world.Time.Hour) == Times.Night) Deed("night_fisher");
            if (snowy) Deed("frost_fisher");
            CheckDue();
            return n;
        }

        /// <summary>The player stood at a trader's.</summary>
        public void Met(Trade.Model.Trader t, string place) => SoldTo(t, place, 0);

        /// <summary>A trader paid them.</summary>
        public void SoldTo(Trade.Model.Trader t, string place, int coins)
        {
            var n = Book.Paid(t.Id, t.Name, world.Time.Day, world.Time.Hour, place ?? Here(), coins);
            if (n.New) card?.Show(n, false);
            CheckDue();
        }

        /// <summary>Something was done (Deeds.All): written down the first time.</summary>
        public void Deed(string id)
        {
            if (Book.Has(JournalBook.Deed, id) || Deeds.All.Get(id) is not Deed d) return;
            Note(JournalBook.Deed, id, d.Name);
        }

        void CheckDue() { foreach (var id in Deeds.Due(Book)) Deed(id); }

        /// <summary>The fish is back in the water: the slip that was held up while it was shown goes too.</summary>
        public void HideCard() => card?.Release();

        /// <summary>Looks at what the player is up to, once a second.</summary>
        void Poll()
        {
            var p = world.Player;
            if (world.Mode == GameMode.Build) Deed("builder");
            if (world.Mode != GameMode.Play) return;
            if (p.Swimming) Deed("swimmer");
            if (p.Riding is Horses.Horse) Note(JournalBook.Animal, "horse", JournalBook.AnimalName("horse"));
            if (p.Riding is Trains.TrainCar) Deed("passenger");
            if (p.Riding is CableCar.CableCabin) Deed("cable_car");
            // the animals on the player's rope
            if (world.Feature<AmbientFeature>() is AmbientFeature amb)
                foreach (var a in amb.Animals)
                {
                    if (a.LedBy != p) continue;
                    string kind = a.Kind == "piglet" ? "pig" : a.Kind;
                    if (JournalBook.Led.Contains(kind)) Note(JournalBook.Animal, kind, JournalBook.AnimalName(kind));
                }
            // a mountain goat one got close to (they are wild: no rope)
            if (!Book.Has(JournalBook.Animal, "goat") && world.Feature<AmbientFeature>() is AmbientFeature wild)
                foreach (var a in wild.Animals)
                    if (a is Goat && a.Visible && a.GlobalPosition.DistanceSquaredTo(p.GlobalPosition) < 6.5f * 6.5f) { Note(JournalBook.Animal, "goat", JournalBook.AnimalName("goat")); break; }
            // a polar bear one came face to face with, in its cave
            if (!Book.Has(JournalBook.Animal, "polar_bear") && world.Feature<AmbientFeature>() is AmbientFeature caveLife)
                foreach (var a in caveLife.Animals)
                    if (a is PolarBear && a.Visible && a.GlobalPosition.DistanceSquaredTo(p.GlobalPosition) < 8f * 8f) { Note(JournalBook.Animal, "polar_bear", JournalBook.AnimalName("polar_bear")); break; }
            // the caves: a place each, once one is well inside
            if (world.Feature<Caves.CavesFeature>() is Caves.CavesFeature caves && caves.PlayerCave is Caves.Cave cv && caves.PlayerDepth > 14f)
            {
                if (Note(Place, JournalBook.CaveId(cv.Name), cv.Name, cv.Name).New) world.Toast(cv.Name);
                Deed("caver");
                if (caves.Layout.Caves.All(q => Book.Has(Place, JournalBook.CaveId(q.Name)))) Deed("every_cave");
            }
            // climbing, and the summits (a place each, like the towns)
            if (p.OnCliff && p.Climbed > 4f) Deed("climber");
            if (WorldLayout.NearestPeak(new P2(p.GlobalPosition.X, p.GlobalPosition.Z), out float toPeak) is Peak pk && toPeak < WorldLayout.SummitRadius + 2f
                && p.GlobalPosition.Y > pk.Height - 1.5f && p.IsOnFloor())
            {
                if (Note(Place, JournalBook.PeakId(pk.Name), pk.Name, pk.Name).New) world.Toast(Loc.F("The summit of {0}: {1:0} m", pk.Name, pk.Height));
                Deed("summit");
                if (WorldLayout.Peaks.All(q => Book.Has(Place, JournalBook.PeakId(q.Name)))) Deed("every_peak");
            }
            // the dogs that are the player's (by name, as the dogs themselves have it)
            if (world.Feature<DogsFeature>() is DogsFeature dogs)
                foreach (var d in dogs.Dogs)
                    if (d.OwnerName != null && d.OwnerName == p.Appearance.Name && !string.IsNullOrEmpty(d.DogName) && dogs.Naming != d)
                        Note(JournalBook.Dog, d.DogName, d.DogName, look: d.Look + (d.Pup ? ",pup" : ""));
            // towns
            var at = new P2(p.GlobalPosition.X, p.GlobalPosition.Z);
            foreach (var t in WorldLayout.Towns)
                if ((at - t.Center).Length < t.Radius * 0.7f) Note(Place, t.Id, t.Name, t.Name);
            if (WorldLayout.Towns.Count > 0 && WorldLayout.Towns.All(t => Book.Has(Place, t.Id))) Deed("traveller");
            // what they found to sell, and what they have made of it
            if (world.Feature<Bags.BagFeature>()?.Bag is Bags.Bag bag)
            {
                foreach (var i in bag.Known.ToList())
                    if (BagItems.All.Get(i.Id) is { Price: > 0, Cost: 0, Fish: null } item) Note(JournalBook.Goods, i.Id, item.Name, string.IsNullOrEmpty(i.Place) ? null : i.Place);
                if (bag.Coins >= 1000) Deed("full_purse");
            }
            if (world.Time.Aurora > 0.35f) Deed("northern_lights");
            if (world.Feature<Skies.WeatherFeature>()?.BowSeen == true) Deed("rainbow");
            CheckDue();
        }

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null || world?.Player == null) return;
            if (screen == null)
            {
                screen = new JournalScreen { Name = "Journal", Visible = false, Feature = this };
                UiRoot.Instance.AddScreen(screen);
                card = new JournalCard { Name = "JournalCard" };
                UiRoot.Instance.AddScreen(card);
            }
            if (GameInput.JustPressed(Action) && !GameInput.Typing && (world.Mode == GameMode.Play || screen.Visible)) Toggle(!screen.Visible);
            if (screen.Visible && world.Mode != GameMode.Play) Toggle(false);
            if (screen.Visible) world.InteractUsed = true;         // (E turns no door handles while one reads)
            card.BookOpen = screen.Visible;
            pollIn -= (float)dt;
            if (pollIn <= 0f)
            {
                pollIn = 1f;
                Poll();
                if (Book.Revision != writtenRev) Write();
            }
        }

        /// <summary>Opens or shuts the book (the player stands still while reading).</summary>
        public void Toggle(bool open, string section = null)
        {
            if (screen == null || open == screen.Visible) { if (open && section != null) screen?.Go(section); return; }
            if (open) { controlsWere = world.Player.ControlsEnabled; world.Player.ControlsEnabled = false; screen.Open(section); }
            else { world.Player.ControlsEnabled = controlsWere; screen.Visible = false; if (Book.Revision != writtenRev) Write(); }
        }

        public bool IsOpen => screen != null && screen.Visible;

        // ---------------------------------------------------------------- MCP

        public string StateKey => "journal";
        public JsonNode McpState() => new JsonObject
        {
            ["open"] = IsOpen, ["section"] = screen?.Section, ["page"] = screen?.Spread ?? 0,
            ["fish"] = Book.Count(JournalBook.Fish), ["animals"] = Book.Count(JournalBook.Animal), ["dogs"] = Book.Count(JournalBook.Dog),
            ["sea"] = Book.Count(JournalBook.Sea), ["sunken_places"] = Book.Of(Place).Count(JournalBook.OfTheSea),
            ["finds"] = Book.Count(JournalBook.Goods), ["traders"] = Book.Count(JournalBook.Trader), ["runes"] = Book.Count(JournalBook.Rune),
            ["deeds"] = Book.Count(JournalBook.Deed), ["unseen"] = Book.Entries.Count(e => !e.Seen && (e.Kind != Place || JournalBook.OfTheSea(e))),
        };

        static JsonObject EntryJson(JournalEntry e)
        {
            var o = new JsonObject { ["kind"] = e.Kind, ["id"] = e.Id, ["name"] = e.Name, ["day"] = e.Day, ["hour"] = Math.Round(e.Hour, 1), ["place"] = e.Place, ["seen"] = e.Seen };
            if (e.Kind == JournalBook.Trader) o["coins_earned"] = e.Count;
            if (e.Kind == JournalBook.Fish) { o["count"] = e.Count; o["biggest_cm"] = e.Best; }
            return o;
        }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("journal_get", "The player's journal: the fish caught (how many of each kind, the biggest, when and where first), the farm " +
                "animals led on a rope (and the horse ridden), the dogs befriended, the things found to sell and the traders met (and what they paid in all), the runes woken at the standing stones, the towns visited and the deeds done. 'missing' lists what " +
                "is not in it yet: the fish, the things to sell and the runes with where to look for them, the deeds with what they take.",
                S.Object(("missing", S.Bool("also list what is not found yet (default false)"))), (c, a) =>
            {
                var o = (JsonObject)McpState();
                foreach (var kind in new[] { JournalBook.Fish, JournalBook.Animal, JournalBook.Dog, JournalBook.Sea, JournalBook.Goods, JournalBook.Trader, JournalBook.Rune, JournalBook.Deed, Place })
                {
                    var arr = new JsonArray();
                    foreach (var e in Book.Of(kind)) arr.Add(EntryJson(e));
                    o[kind + "_entries"] = arr;
                }
                if (a.Bool("missing", false))
                {
                    var fish = new JsonArray();
                    foreach (var s in FishKinds.All.All) if (!Book.Has(JournalBook.Fish, s.Id)) fish.Add(new JsonObject { ["id"] = s.Id, ["name"] = s.Name, ["where"] = s.Where });
                    var deeds = new JsonArray();
                    foreach (var d in Deeds.All.All) if (!Book.Has(JournalBook.Deed, d.Id)) deeds.Add(new JsonObject { ["id"] = d.Id, ["name"] = d.Name, ["how"] = d.How });
                    o["missing_finds"] = new JsonArray(JournalBook.Finds.Where(i => !Book.Has(JournalBook.Goods, i.Id)).Select(i => (JsonNode)new JsonObject { ["id"] = i.Id, ["name"] = i.Name, ["where"] = i.Where }).ToArray());
                    o["missing_runes"] = new JsonArray(Runestones.Model.Runes.All.All.Where(r => !Book.Has(JournalBook.Rune, r.Id)).Select(r => (JsonNode)new JsonObject { ["id"] = r.Id, ["name"] = r.Name, ["meaning"] = r.Meaning, ["where"] = r.Where }).ToArray());
                    o["missing_fish"] = fish; o["missing_deeds"] = deeds;
                }
                return McpToolResult.Json(o);
            });
            reg.AddSync("journal_open", "Opens the journal (the J key) at a chapter, or shuts it. Chapters: fish, animals, sea, trade, runes, deeds. 'page' turns to a " +
                "spread of that chapter (0 is the first). Take a screenshot to see it: new entries scribble themselves in over a second or two.",
                S.Object(("open", S.Bool("false shuts it (default true)")), ("section", S.Str("the chapter", "fish", "animals", "sea", "trade", "runes", "deeds")), ("page", S.Num("the spread, from 0", 0, 20))), (c, a) =>
            {
                if (screen == null) throw new McpToolException("the journal is not ready yet (the game has to be playing)");
                bool open = a.Bool("open", true);
                if (open && c.W.Mode != GameMode.Play) throw new McpToolException("the journal opens while playing (not in the title screen or build mode)");
                Toggle(open, a.Str("section"));
                if (open && a.Has("page")) screen.Turn((int)a.Num("page", 0), absolute: true);
                return McpToolResult.Json(McpState());
            });
            reg.AddSync("journal_note", "Writes something in the journal as if it had happened (for looking at the journal's pages without playing " +
                "for hours): a fish by its species id with a length, an animal (sheep, pig, cow, horse, goat), a dog by name, a creature of the sea (turtle, seahorse, octopus, jellyfish, ray, whale) or a sunken place (sea:marigold...), something to sell (find: apple...), a trader (with coins they paid), a rune (rune: hearth...; rune_list), a deed " +
                "by id, or 'everything'. 'clear' empties the journal first.",
                S.Object(("kind", S.Str("what to write down", "fish", "animal", "dog", "sea", "find", "trader", "rune", "deed", "everything")), ("id", S.Str("the species, animal kind, dog's name or deed id")),
                    ("coins", S.Num("what a trader paid", 0, 100000)), ("cm", S.Num("a fish's length (default: a middling one)", 1, 300)), ("clear", S.Bool("empty the journal first (default false)")),
                    ("seen", S.Bool("mark what is written as already seen, so it does not scribble itself in (default false)"))), (c, a) =>
            {
                if (a.Bool("clear", false)) Book.Clear();
                string kind = a.Str("kind", ""), id = a.Str("id", "");
                var before = Book.Entries.Count;
                void FishOf(FishSpecies s, float cm) => Book.Note(JournalBook.Fish, s.Id, s.Name, world.Time.Day, world.Time.Hour, Here(), cm);
                switch (kind)
                {
                    case "fish":
                        if (FishKinds.All.Get(id) is not FishSpecies sp) throw new McpToolException($"no fish '{id}' (fish_list with species: true lists them)");
                        float cm = (float)a.Num("cm", MathF.Round((sp.MinCm + sp.MaxCm) * 0.5f));
                        NoteFish(sp, cm, Here(), false);
                        break;
                    case "animal":
                        if (!JournalBook.Animals.Contains(id)) throw new McpToolException("an animal is one of: " + string.Join(", ", JournalBook.Animals));
                        Note(JournalBook.Animal, id, JournalBook.AnimalName(id));
                        break;
                    case "dog":
                        if (id.Length == 0) throw new McpToolException("a dog needs a name (id)");
                        Note(JournalBook.Dog, id, id, look: (Math.Abs(id.GetHashCode()) % AnimalMeshes.DogLooks) + (id.Length % 3 == 0 ? ",pup" : ""));
                        break;
                    case "sea":
                        if (SunkenPlaces.FirstOrDefault(q => q.JournalId == id) is SeaLife.Model.SeaPlace lies) Note(Place, lies.JournalId, lies.Name, lies.Name);
                        else if (JournalBook.SeaLife.Contains(id)) Note(JournalBook.Sea, id, JournalBook.SeaName(id));
                        else throw new McpToolException("what the sea has: " + string.Join(", ", JournalBook.SeaLife.Concat(SunkenPlaces.Select(q => q.JournalId))));
                        break;
                    case "find":
                        if (JournalBook.Finds.FirstOrDefault(q => q.Id == id) is not BagItem find) throw new McpToolException("something to sell is one of: " + string.Join(", ", JournalBook.Finds.Select(q => q.Id)));
                        Note(JournalBook.Goods, id, find.Name);
                        break;
                    case "trader":
                        if (Trade.Model.Market.Traders.Get(id) is not { } who) throw new McpToolException("a trader is one of: " + string.Join(", ", Trade.Model.Market.Traders.Ids));
                        SoldTo(who, Buyers.FirstOrDefault(b => b.Trader == who)?.Place, (int)a.Num("coins", 0));
                        break;
                    case "rune":
                        if (Runestones.Model.Runes.All.Get(id) is not { } rune) throw new McpToolException("a rune is one of: " + string.Join(", ", Runestones.Model.Runes.All.Ids));
                        Note(JournalBook.Rune, rune.Id, rune.Name);
                        break;
                    case "deed":
                        if (Deeds.All.Get(id) == null) throw new McpToolException("no deed '" + id + "': " + string.Join(", ", Deeds.All.All.Select(d => d.Id)));
                        Deed(id);
                        break;
                    case "everything":
                    {
                        int i = 0;
                        foreach (var s in FishKinds.All.All) { if (i++ % 4 != 3) FishOf(s, MathF.Round(s.MinCm + (s.MaxCm - s.MinCm) * (0.2f + 0.6f * ((i * 37) % 10) / 10f))); }
                        foreach (var k in JournalBook.Animals.Take(3)) Book.Note(JournalBook.Animal, k, JournalBook.AnimalName(k), world.Time.Day, world.Time.Hour, Here(), count: false);
                        foreach (var (n, l) in new[] { ("Biscuit", "0"), ("Pepper", "1,pup"), ("Snowy", "3") }) Book.Note(JournalBook.Dog, n, n, world.Time.Day, world.Time.Hour, Here(), look: l, count: false);
                        foreach (var k in JournalBook.SeaLife.Take(4)) Book.Note(JournalBook.Sea, k, JournalBook.SeaName(k), world.Time.Day, world.Time.Hour, Here(), count: false);
                        foreach (var q in SunkenPlaces.Take(3)) Book.Note(Place, q.JournalId, q.Name, world.Time.Day, world.Time.Hour, q.Name, count: false);
                        foreach (var q in JournalBook.Finds) if (i++ % 5 != 4) Book.Note(JournalBook.Goods, q.Id, q.Name, world.Time.Day, world.Time.Hour, Here(), count: false);
                        foreach (var b in Buyers.Take(4)) Book.Paid(b.Trader.Id, b.Trader.Name, world.Time.Day, world.Time.Hour, b.Place, 37 * (i++ % 7));
                        foreach (var r in Runestones.Model.Runes.All.All) if (i++ % 3 != 2) Book.Note(JournalBook.Rune, r.Id, r.Name, world.Time.Day, world.Time.Hour, Here(), count: false);
                        foreach (var d in Deeds.All.All.Take(9)) Book.Note(JournalBook.Deed, d.Id, d.Name, world.Time.Day, world.Time.Hour, Here(), count: false);
                        break;
                    }
                    default:
                        if (!a.Bool("clear", false)) throw new McpToolException("kind is one of: fish, animal, dog, sea, find, trader, rune, deed, everything");
                        break;
                }
                if (a.Bool("seen", false)) foreach (var e in Book.Entries.ToList()) Book.MarkSeen(e);
                screen?.Refresh();
                var o = (JsonObject)McpState();
                o["added"] = Book.Entries.Count - before;
                return McpToolResult.Json(o);
            });
        }
    }
}
