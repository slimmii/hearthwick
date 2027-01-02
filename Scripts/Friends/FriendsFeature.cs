// Making friends: R in front of a villager or the resident of a house (IBefriendable) opens the gift page (GiftScreen.cs),
// where one picks something from the bag to give them, once a day each. How much it counts goes by their taste
// (Model/Tastes.cs: a kind they love, one they like, one they do not care for, and one gift they love most of all); a
// hundred points is a heart, five hearts at most, and at every new heart they give a present back (Model/Gifts.cs:
// Present), or keep it until there is room in the bag. Gifts are bought in the town shops (ShopsFeature.cs) with the coins
// the traders paid; what one found or caught counts for half.
// Friendship is each player's own, as the bag is: a file next to the save (*.friends.json), kept as a guest, emptied by a
// real new game, never sent. Who somebody is goes by the person (IBefriendable.FriendId), so becoming somebody
// (Player/BecomeFeature.cs) takes no friends along. What they say about a gift everybody hears: the game that walks them
// says it (request friend_say, a line of a fixed set, so nobody makes them say anything else). The parcel flying to them
// and back, the hearts and the hearts over their head are this game's alone.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Friends.Model;
using Hearthwick.Mcp;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Friends
{
    [GameFeature("friends", 352)]
    public sealed partial class FriendsFeature : Node3D, IGameFeature, IActionSource, IMcpState
    {
        public const string GiveKey = GameInput.Rotate;
        /// <summary>The parcel's flight, seconds; how long after a new heart the present comes.</summary>
        const float FlyTime = 0.9f, PresentAfter = 3.4f;

        public Friendship Book { get; private set; } = new();
        GameWorld world;
        GiftScreen screen;
        Hearts hearts;
        Node3D row;
        readonly MeshInstance3D[] rowHearts = new MeshInstance3D[Friendship.MaxHearts];
        int writtenRev = -1;
        bool controlsWere = true, pointerWas;
        float holdT;
        readonly Random rnd = new();
        readonly List<Flight> flights = new();
        readonly List<(float T, Action Do)> later = new();
        /// <summary>Whose present is on its way (no second one is offered meanwhile), and when to offer one again that did not fit.</summary>
        readonly HashSet<string> giving = new();
        readonly Dictionary<string, float> retry = new();

        sealed class Flight
        {
            public MeshInstance3D Node;
            public Func<Vector3> From, To;
            public float T;
        }

        static string FilePath => SaveSystem.NothingOwn ? null : System.IO.Path.ChangeExtension(SaveSystem.Path, ".friends.json");
        public int TradeDay => Market.Day(world.Time.Day, world.Time.Hour);
        public static string KeyOf(IBefriendable f) => f?.FriendId is string id ? Friendship.Key(WorldLayout.Seed, id) : null;
        public Friend Of(IBefriendable f) => Book.Get(KeyOf(f));
        Bag Bag => world.Feature<BagFeature>()?.Bag;
        public bool IsOpen => screen != null && screen.Visible;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Friends";
            hearts = new Hearts { Name = "Hearts" };
            AddChild(hearts);
            row = new Node3D { Name = "HeartRow", Visible = false };
            AddChild(row);
            for (int i = 0; i < rowHearts.Length; i++)
            {
                rowHearts[i] = new MeshInstance3D { Position = new Vector3((i - 2) * 0.115f, 0f, 0f), Scale = Vector3.One * 0.42f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                row.AddChild(rowHearts[i]);
            }
            Read();
            SharedWorld.On("friend_say", Said);
        }

        // (the world's save only says there are friends: a game that is loaded keeps them, a real new game forgets them)
        public JsonNode Save() => new JsonObject { ["v"] = 1 };
        public void Load(JsonNode data) => Reset();
        public void NewGame()
        {
            Reset();
            if (SaveSystem.Suspended) return;
            Book.Clear();
            Write();
        }

        void Reset()
        {
            Close();
            later.Clear();
            giving.Clear();
            retry.Clear();
            foreach (var f in flights) f.Node.QueueFree();
            flights.Clear();
            hearts?.Clear();
        }

        /// <summary>Reads the friends again (the save file changed: an agent's game took on who it plays).</summary>
        public void Reload() => Read();

        void Read()
        {
            Book = new Friendship();
            try
            {
                if (FilePath is string path && System.IO.File.Exists(path)) Book = Friendship.FromJson(JsonNode.Parse(System.IO.File.ReadAllText(path)));
            }
            catch (Exception e) { GD.PrintErr($"[friends] could not read the friends: {e.Message}"); }
            writtenRev = Book.Revision;
        }

        void Write()
        {
            writtenRev = Book.Revision;
            if (FilePath is not string path) return;
            try
            {
                var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                using (var fs = System.IO.File.Create(path + ".tmp"))
                using (var jw = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                    Book.ToJson().WriteTo(jw);
                System.IO.File.Move(path + ".tmp", path, true);
            }
            catch (Exception e) { GD.PrintErr($"[friends] could not write the friends: {e.Message}"); }
        }

        // ---------------------------------------------------------------- who is about

        static bool Alive(IBefriendable f) => f is GodotObject g && IsInstanceValid(g) && f.FriendId != null;

        /// <summary>Somebody by their FriendId, in this game.</summary>
        public IBefriendable Find(string id) => world.Interactables.OfType<IBefriendable>().FirstOrDefault(f => Alive(f) && f.FriendId == id);

        IBefriendable Focused => world.Focus is IBefriendable f && Alive(f) && f.CanTakeGift && world.Player.Riding == null && !world.Player.Fainted ? f : null;

        /// <summary>What is in the bag that one could give (the shops' gifts first).</summary>
        public List<BagEntry> Giftable => Bag == null ? new List<BagEntry>() : Bag.Known.Where(e => Gifts.Giftable(BagItems.All.Get(e.Id)) && e.Count > 0).ToList();

        /// <summary>Why this cannot be given to them now (English, Loc.N), or null.</summary>
        public string Problem(IBefriendable f, string item)
        {
            if (!Alive(f) || !f.CanTakeGift) return Loc.N("They can't take anything just now");
            if (Book.GaveToday(KeyOf(f), TradeDay)) return Loc.N("{0} had a gift from you today");
            if (item == null) return Giftable.Count == 0 ? Loc.N("Nothing in your bag to give: the town shops sell gifts") : null;
            if (BagItems.All.Get(item) is not BagItem bi || !Gifts.Giftable(bi)) return Loc.N("That is no gift");
            if (Bag == null || !Bag.Has(item)) return Loc.N("That is not in your bag");
            return null;
        }

        // ---------------------------------------------------------------- giving

        /// <summary>Gives them a thing from the bag: it flies to them, they say what they think of it, and a new heart
        /// brings a present back. Null: it could not be given (Problem).</summary>
        public GiftResult? Give(IBefriendable f, string item)
        {
            if (Problem(f, item) != null) return null;
            var bi = BagItems.All.Get(item);
            var tastes = Tastes.Of(f.TasteSeed);
            string key = KeyOf(f);
            if (Book.Give(key, f.FriendName, tastes, bi, TradeDay) is not GiftResult res) return null;
            Bag.Take(item);
            var kind = Gifts.KindOf(bi);
            var body = f.Body;
            Fly(() => world.Player.GlobalPosition + Vector3.Up * 1.05f, () => body.GlobalPosition + Vector3.Up * 1.05f);
            Speak(f, null, null, 7);
            // (a new heart: its present comes after they have said what they think, not before)
            bool heart = res.HeartsAfter > res.HeartsBefore;
            if (heart) giving.Add(key);
            Later(FlyTime - 0.1f, () =>
            {
                if (!IsInstanceValid(body)) { giving.Remove(key); return; }
                Speak(f, LineOf(res.Taste), kind, 7);
                int n = res.Taste switch { Taste.Favourite => 7, Taste.Loved => 5, Taste.Liked => 3, Taste.Neutral => 1, _ => 0 };
                if (n > 0) hearts.Rise(body, 1.9f, n);
                string name = f.FriendName, what = kind is GiftKind k ? Loc.T(Gifts.Called(k)) : "";
                world.Toast(res.Taste switch
                {
                    _ when res.Points == 0 && res.Taste != Taste.Disliked => Loc.F("{0} and you are already the best of friends.", name),
                    Taste.Favourite => Loc.F("{0} loved it more than anything! (+{1})", name, res.Points),
                    Taste.Loved => Loc.F("{0} loves {1}! (+{2})", name, what, res.Points),
                    Taste.Liked => Loc.F("{0} likes {1}. (+{2})", name, what, res.Points),
                    Taste.Neutral => Loc.F("{0} was pleased. (+{1})", name, res.Points),
                    _ => Loc.F("{0} doesn't care for {1}: no friendship for that.", name, what),
                });
                if (heart)
                {
                    world.Toast(Loc.F("You and {0}: {1} of {2} hearts!", name, res.HeartsAfter, Friendship.MaxHearts));
                    Later(PresentAfter, () => { giving.Remove(key); Present(f, false); });
                }
            });
            return res;
        }

        /// <summary>They give the present they owe for a heart, if there is room for it in the bag.</summary>
        void Present(IBefriendable f, bool kept)
        {
            if (!Alive(f) || !f.CanTakeGift) return;
            string key = KeyOf(f);
            if (Book.Get(key) is not Friend fr || fr.Owed == 0 || giving.Contains(key)) return;
            var tastes = Tastes.Of(f.TasteSeed);
            int heart = fr.Owed;
            var (item, count) = Gifts.Present(heart, f.FriendHome, tastes);
            if (Bag == null || Bag.Room(item) < count)
            {
                world.Toast(Loc.F("{0} has a present for you, but there is no room for it in your bag.", f.FriendName));
                retry[key] = 30f;
                return;
            }
            giving.Add(key);
            Speak(f, kept ? "kept" : "present", null, 5);
            var body = f.Body;
            Later(1.1f, () => Fly(() => body.GlobalPosition + Vector3.Up * 1.05f, () => world.Player.GlobalPosition + Vector3.Up * 1.05f));
            Later(1.1f + FlyTime, () =>
            {
                giving.Remove(key);
                if (Book.Get(key) is not { Owed: > 0 }) return;
                if (world.Feature<BagFeature>()?.Put(item, count) <= 0) return;
                Book.Gave(key, heart == 2 ? tastes.Loves : heart == 4 ? tastes.Likes : null);
                if (IsInstanceValid(body)) hearts.Rise(body, 1.9f, 3);
            });
        }

        void Later(float t, Action a) => later.Add((t, a));

        void Fly(Func<Vector3> from, Func<Vector3> to)
        {
            var node = new MeshInstance3D { Mesh = GiftMeshes.ParcelMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(node);
            flights.Add(new Flight { Node = node, From = from, To = to });
        }

        void StepFlights(float dt)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                f.T += dt / FlyTime;
                Vector3 a, b;
                try { a = f.From(); b = f.To(); }
                catch (ObjectDisposedException) { f.T = 1f; a = b = Vector3.Zero; }
                if (f.T >= 1f) { f.Node.QueueFree(); flights.RemoveAt(i); continue; }
                float k = Mathf.SmoothStep(0f, 1f, f.T);
                var at = a.Lerp(b, k) + Vector3.Up * 0.5f * Mathf.Sin(Mathf.Pi * f.T);
                float s = Mathf.Lerp(0.9f, 0.55f, f.T) * Mathf.Min(1f, f.T * 6f);
                f.Node.GlobalTransform = new Transform3D(new Basis(Vector3.Up, f.T * 5f).Scaled(Vector3.One * Mathf.Max(s, 0.01f)), at + Vector3.Down * 0.08f);
                f.Node.Visible = true;
            }
        }

        // ---------------------------------------------------------------- what they say (everybody hears it)

        /// <summary>The lines, by what they are said for (English, Loc.N): a taste's line names the kind of thing ({0}).</summary>
        static readonly Dictionary<string, string[]> lines = new()
        {
            ["favourite"] = new[] { Loc.N("Oh! This is the thing I love most in the whole world! How did you know?"), Loc.N("For me? I've wanted one of these for ever so long!") },
            ["loved"] = new[] { Loc.N("Oh, I do love {0}! Thank you!"), Loc.N("You know me so well. I adore {0}.") },
            ["liked"] = new[] { Loc.N("How kind! I'm fond of {0}."), Loc.N("That's lovely, thank you. I do like {0}.") },
            ["neutral"] = new[] { Loc.N("Oh, thank you. That's very thoughtful."), Loc.N("How nice of you to think of me.") },
            ["disliked"] = new[] { Loc.N("Oh... thank you. I'm not one for {0}, really."), Loc.N("That's kind of you. I don't much care for {0}, though.") },
            ["present"] = new[] { Loc.N("Wait, I have something for you too. Here!"), Loc.N("We're proper friends now. Take this, I'd like you to have it.") },
            ["kept"] = new[] { Loc.N("There you are! I kept this for you."), Loc.N("I've been saving something for you. Here!") },
        };

        static string LineOf(Taste t) => t switch
        {
            Taste.Favourite => "favourite", Taste.Loved => "loved", Taste.Liked => "liked", Taste.Neutral => "neutral", _ => "disliked",
        };

        /// <summary>They stop for this player for a while and (line: one of lines' keys) say something.</summary>
        void Speak(IBefriendable f, string line, GiftKind? kind, double hold)
        {
            Conversation.Start(f.Body);
            string arg = $"{f.FriendId}\n{line}\n{kind?.ToString() ?? ""}\n{hold.ToString("0.0", CultureInfo.InvariantCulture)}";
            if (!SharedWorld.Ask("friend_say", arg)) Said(world.Player, arg);
        }

        /// <summary>The game that walks them: who asked, and "id\nline\nkind\nseconds".</summary>
        void Said(IAvatar who, string arg)
        {
            var p = arg.Split('\n');
            if (p.Length < 4 || Find(p[0]) is not IBefriendable f) return;
            f.Hold(who, double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? Math.Clamp(h, 0, 30) : 6);
            if (!lines.TryGetValue(p[1], out var set)) return;
            string template = set[rnd.Next(set.Length)];
            f.Say(template.Contains("{0}") && Enum.TryParse<GiftKind>(p[2], out var k) ? SpokenLine.Pack(null, template, SpokenLine.Thing + Gifts.Called(k)) : template, 5);
        }

        // ---------------------------------------------------------------- the page

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (IsOpen || Focused is not IBefriendable f) yield break;
            string why = Problem(f, null);
            yield return PlayerAction.Key(GiveKey, Loc.F("Give {0} a gift", f.FriendName), ActionSlot.Focus, -80, why == null ? null : Loc.F(why, f.FriendName)) with { Short = Loc.T("Give a gift"), About = f.FriendName };
        }

        public void Open(IBefriendable f)
        {
            if (screen == null || IsOpen || !Alive(f)) return;
            if (AgentMode.Active) { world.Toast("gift_give gives a thing from the bag; friend_list says what they think of what"); return; }
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            holdT = 0f;
            screen.Open(f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        /// <summary>The page's give button.</summary>
        public void GiveFromPage(string item)
        {
            var f = screen.With;
            Close();
            Give(f, item);
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = (float)delta;
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new GiftScreen { Name = "Gifts", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (Book.Revision != writtenRev) Write();
            for (int i = 0; i < later.Count; i++)
            {
                var (t, a) = later[i];
                if ((t -= dt) > 0f) { later[i] = (t, a); continue; }
                later.RemoveAt(i--);
                a();
            }
            foreach (var k in retry.Keys.ToList()) if ((retry[k] -= dt) <= 0f) retry.Remove(k);
            StepFlights(dt);
            hearts.Step(dt);

            var focus = Focused;
            if (!IsOpen && focus != null && world.Mode == GameMode.Play && GameInput.JustPressed(GiveKey)) Open(focus);
            // a present they kept until there was room for it
            if (!IsOpen && focus != null && Of(focus) is { Owed: > 0 } && !giving.Contains(KeyOf(focus)) && !retry.ContainsKey(KeyOf(focus))) Present(focus, true);
            ShowRow(IsOpen ? null : focus);

            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted || !Alive(screen.With) || !screen.With.CanTakeGift
                || screen.With.Body.GlobalPosition.DistanceTo(world.Player.GlobalPosition) > 6f) { Close(); return; }
            world.InteractUsed = true;
            // (they wait while one chooses)
            if ((holdT -= dt) <= 0f) { holdT = 5f; Speak(screen.With, null, null, 8); }
        }

        /// <summary>The hearts over the head of whoever is in focus (over the interact marker; not while they speak): full for each heart, pale for the rest.</summary>
        void ShowRow(IBefriendable f)
        {
            row.Visible = f != null && !f.Speaking;
            if (!row.Visible) return;
            int n = Of(f)?.Hearts ?? 0;
            for (int i = 0; i < rowHearts.Length; i++) rowHearts[i].Mesh = Hearts.HeartMesh(i < n ? Hearts.Pink : Pale);
            var cam = GetViewport()?.GetCamera3D();
            var basis = cam != null ? cam.GlobalBasis.Orthonormalized() : Basis.Identity;
            row.GlobalTransform = new Transform3D(basis, f.Body.GlobalPosition + Vector3.Up * 2.2f);
        }

        static readonly Color Pale = Palette.Hex("#f3d9cf");

        // ---------------------------------------------------------------- MCP

        public string StateKey => "friends";
        public JsonNode McpState() => new JsonObject
        {
            ["open"] = IsOpen ? screen.With.FriendName : null, ["selected"] = IsOpen ? screen.Selected : null, ["friends"] = Book.All.Count(f => f.Points > 0),
            ["focus"] = Focused is IBefriendable f ? Row(f) : null,
        };

        /// <summary>What the player knows of somebody's tastes (and nothing they do not).</summary>
        JsonObject Knows(IBefriendable f)
        {
            var fr = Of(f);
            var t = Tastes.Of(f.TasteSeed);
            var o = new JsonObject();
            foreach (var k in Gifts.Kinds)
                if (fr?.Known.Contains(k) == true) o[k.ToString().ToLowerInvariant()] = t.Of(k).ToString().ToLowerInvariant();
            if (fr?.KnowsFavourite == true) o["favourite"] = t.Favourite;
            return o;
        }

        JsonObject Row(IBefriendable f)
        {
            var fr = Of(f);
            return new JsonObject
            {
                ["id"] = f.FriendId, ["name"] = f.FriendName, ["kind"] = f is Resident ? "resident" : "villager",
                ["distance"] = Math.Round(f.Body.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1), ["x"] = Math.Round(f.Body.GlobalPosition.X, 1), ["z"] = Math.Round(f.Body.GlobalPosition.Z, 1),
                ["hearts"] = fr?.Hearts ?? 0, ["points"] = fr?.Points ?? 0, ["to_next_heart"] = fr == null ? Friendship.PerHeart : fr.Hearts >= Friendship.MaxHearts ? 0 : Friendship.PerHeart - fr.Toward,
                ["gave_today"] = Book.GaveToday(KeyOf(f), TradeDay), ["present_owed"] = (fr?.Owed ?? 0) > 0, ["can_take_a_gift"] = f.CanTakeGift, ["known_tastes"] = Knows(f),
            };
        }

        IEnumerable<IBefriendable> Near(float within) => world.Interactables.OfType<IBefriendable>().Where(f => Alive(f) && f.Body.Visible)
            .Select(f => (f, d: f.Body.GlobalPosition.DistanceTo(world.Player.GlobalPosition))).Where(x => x.d < within).OrderBy(x => x.d).Select(x => x.f);

        /// <summary>Somebody by id or name, the nearest first.</summary>
        IBefriendable Named(string q) => Find(q) ?? Near(float.MaxValue).FirstOrDefault(f => string.Equals(f.FriendName, q, StringComparison.OrdinalIgnoreCase));

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("friend_list", "The villagers and residents near the player (within 40 m, nearest first) and how good friends the player is with each: hearts (0..5, " + Friendship.PerHeart + " points each), " +
                "whether they had a gift from the player today (one a day each), whether a present is owed, and what the player has learnt of their tastes (by kind of gift: loved, liked, neutral, disliked; and the favourite gift once given). " +
                "Also every friend the player has made, and what in the bag can be given (gift_give). Gifts are bought in the town shops (shop_list); things found or caught count for half; a gift they do not care for counts for nothing.", S.Object(), (c, a) =>
                McpToolResult.Json(new JsonObject
                {
                    ["near"] = new JsonArray(Near(40f).Select(f => (JsonNode)Row(f)).ToArray()),
                    ["friends"] = new JsonArray(Book.All.Where(f => f.Points > 0).OrderByDescending(f => f.Points).Select(f => (JsonNode)new JsonObject
                    {
                        ["id"] = f.Id[(f.Id.IndexOf('/') + 1)..], ["name"] = f.Name, ["hearts"] = f.Hearts, ["points"] = f.Points, ["gifts"] = f.Gifts, ["presents"] = f.Presents,
                    }).ToArray()),
                    ["giftable"] = new JsonObject(Giftable.Select(e => KeyValuePair.Create(e.Id, (JsonNode)new JsonObject
                    {
                        ["count"] = e.Count, ["kind"] = Gifts.KindOf(BagItems.All.Get(e.Id)).ToString().ToLowerInvariant(), ["bought"] = Gifts.Bought(BagItems.All.Get(e.Id)),
                    }))),
                }));

            r.Add("gift_give", "Gives a thing from the bag to a villager or resident the player stands by (as R and the gift page do): to = their name or id (friend_list), item = the thing's id. " +
                "One gift a day each. Says how they took it, the points and hearts; at a new heart they give a present back a few seconds later. go: stands the player in front of them first; open: opens the gift page instead (for tests).", S.Object(
                ("to", S.Str("Their name or id.")), ("item", S.Str("The thing's id (bag_list).")), ("go", S.Bool("Go there first.")), ("open", S.Bool("Open the page instead."))), async (c, a) =>
            {
                var f = a.Str("to") is string q ? Named(q) : Focused ?? Near(4f).FirstOrDefault();
                if (f == null) throw new McpToolException("nobody of that name here (friend_list)");
                if (a.Bool("go", false))
                {
                    Close();
                    var at = f.Body.GlobalPosition;
                    var from = world.Player.GlobalPosition - at;
                    from.Y = 0f;
                    var dir = from.LengthSquared() > 0.01f ? from.Normalized() : Vector3.Back;
                    float yaw = Mathf.Atan2(dir.X, dir.Z);
                    c.W.Player.Teleport(at + dir * 1.4f + Vector3.Up * 0.1f, yaw);
                    c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                    Speak(f, null, null, 8);
                    await c.Frames(6);
                }
                if (f.Body.GlobalPosition.DistanceTo(world.Player.GlobalPosition) > f.InteractRadius + 1.5f) throw new McpToolException($"stand by {f.FriendName} first (walk_to them; they are {f.Body.GlobalPosition.DistanceTo(world.Player.GlobalPosition):0} m away)");
                if (a.Bool("open", false))
                {
                    Open(f);
                    if (a.Str("item") is string pick) screen.Select(pick);
                    await c.Frames(2);
                    return McpToolResult.Json(McpState());
                }
                string item = a.ReqStr("item");
                if (Problem(f, item) is string why) throw new McpToolException(Loc.F(why, f.FriendName));
                var res = Give(f, item).Value;
                await c.Frames(2);
                return McpToolResult.Json(new JsonObject
                {
                    ["to"] = f.FriendName, ["item"] = item, ["taste"] = res.Taste.ToString().ToLowerInvariant(), ["points"] = res.Points, ["found_counts_half"] = !res.Bought,
                    ["hearts_before"] = res.HeartsBefore, ["hearts"] = res.HeartsAfter, ["present_coming"] = res.HeartsAfter > res.HeartsBefore, ["friend"] = Row(f),
                });
            }, mutates: true);

            r.AddSync("friend_note", "Sets how good friends the player is with somebody (for tests): to = name or id, points (0.." + Friendship.Max + "); forget = forget today's gift, so another may be given; clear = forget every friend.", S.Object(
                ("to", S.Str("Their name or id.")), ("points", S.Num("Friendship points.", 0, Friendship.Max)), ("forget", S.Bool("Forget today's gift.")), ("clear", S.Bool("Forget everybody."))), (c, a) =>
            {
                if (a.Bool("clear", false)) { Book.Clear(); return McpToolResult.Json(McpState()); }
                var f = a.Str("to") is string q ? Named(q) : Focused ?? Near(4f).FirstOrDefault();
                if (f == null) throw new McpToolException("nobody of that name here (friend_list)");
                if (a.Has("points")) Book.Set(KeyOf(f), f.FriendName, (int)a.Num("points", 0));
                if (a.Bool("forget", false)) Book.Forget(KeyOf(f));
                return McpToolResult.Json(Row(f));
            }, mutates: true);
        }
    }
}
