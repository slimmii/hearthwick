// What the towns build together: a clock tower, hot springs, an evening of fireworks. Whoever likes picks one and says where it is to
// come (SiteController.cs, F2) and puts in the first stone; from then on anybody gives coins for it at its board (GiveScreen.cs), and it goes
// up piece by piece, scaffolding first, as far as the money goes (Model/Projects.cs says which piece comes when, ProjectNode.cs puts
// them up). It is there to spend a full purse on, and what stands in the end belongs to everybody.
//
// The projects are the living world's (SharedWorld): the authority keeps them and saves them with the world, a follower asks (project_do)
// and is told what came of it (project_did); each that changed goes to everybody as it is (project), a newcomer gets all (projects). The
// purses are each player's own files: coins leave the purse as one asks and come back if they were not taken, one request on its way at
// a time, asked again with the same number when no answer comes (as with the chests: Storage/StorageFeature.cs, which also keeps what is
// owed to those who gave for something that was given up). Their ground is levelled as a plot's is (PlotsFeature.AddGround).
// The fireworks go up at nine in the evening if the pot is full or somebody who gave says so; the show is a function of the shared
// clock (Model/FireworksShow.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Projects.Model;
using Hearthwick.Storage;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Projects
{
    [GameFeature("projects", 356)]
    public sealed partial class ProjectsFeature : Node3D, IGameFeature, IActionSource, IMapMarks, IMcpState
    {
        public const string Action = "projects";
        /// <summary>Asked again after so many seconds without an answer.</summary>
        const double Patience = 4;
        /// <summary>So long one sits in the hot water till it does one good, and how good (as a dish of so many stars).</summary>
        public const float SoakTime = 20f;
        const int SoakStars = 2;
        /// <summary>From so near (m) one has seen the fireworks, and so much given to one thing is a deed.</summary>
        const float WatchFrom = 500f;
        public const int Generous = 2000;

        GameWorld world;
        GiveScreen screen;
        bool controlsWere = true, pointerWas;
        readonly HashSet<int> known = new();
        readonly Dictionary<string, ProjectNode> nodes = new();

        public Commons Commons { get; } = new();
        public SiteController Sites { get; private set; }
        /// <summary>Goes up whenever anything about a project changed.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        PlotsFeature Plots_ => world.Feature<PlotsFeature>();
        static double Clock => Time.GetTicksMsec() / 1000.0;
        /// <summary>A number of coins as one reads it: 40,000 (in Dutch 40.000).</summary>
        public static string Count(int n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", Loc.T(","));
        public ProjectNode NodeOf(string id) => id != null && nodes.TryGetValue(id, out var n) ? n : null;
        public IEnumerable<ProjectNode> Nodes => nodes.Values;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Projects";
            GameInput.Define(Action, Key.F2);
            AddChild(Sites = new SiteController(this) { Name = "SiteController" });
            SharedWorld.On("project_do", Do);
            SharedWorld.OnEvent("project_did", Did);
            SharedWorld.OnEvent("project", d => { var o = JsonNode.Parse(d); if ((string)o["gone"] is string gone) Gone(gone); else if (Project.FromJson(o) is { } p) Set(p); });
            SharedWorld.OnEvent("projects", d =>
            {
                var all = Commons.Read(JsonNode.Parse(d));
                foreach (var id in nodes.Keys.Where(k => all.All(p => p.Id != k)).ToList()) Gone(id);
                var had = nodes.Keys.ToHashSet();
                foreach (var p in all) Set(p, false);
                world.Terrain.CommitCollision();
                foreach (var n in nodes.Values) if (!had.Contains(n.P.Id)) n.Now();
            });
            SharedWorld.OnEvent("project_news", News);
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (w.Player.Riding == null && !w.Player.Swimming) yield return PlayerAction.Page(Action, Loc.T("Build together"), "scaffold", 15) with { Short = Loc.T("Together") };
            if (Soaker() is { } pool) yield return PlayerAction.Note(soaked ? Loc.T("Your legs feel light") : Loc.T("Sit back: the hot water does you good"), 5);
        }

        // ---------------------------------------------------------------- the world's

        public JsonNode Save() => Commons.ToJson();

        public void Load(JsonNode data) { foreach (var _ in Loading(data)) { } }

        public IEnumerable<float> Loading(JsonNode data)
        {
            Reset();
            if (data == null) yield break;
            Commons.Next(data);
            foreach (var p in Commons.Read(data).ToList()) { Set(p, false); yield return 0.1f; }
            if (nodes.Count == 0) yield break;
            world.Terrain.CommitCollision();
            int at = 0, all = nodes.Count;
            foreach (var n in nodes.Values.ToList())
            {
                foreach (float f in n.Rising()) yield return 0.1f + 0.9f * (at + f) / all;
                at++;
            }
        }

        public void NewGame() => Reset();

        void Reset()
        {
            Close();
            Sites.Exit();
            GiveBack();
            foreach (var id in nodes.Keys.ToList()) Gone(id, false);
            if (Commons.All.Count > 0) world.Terrain.CommitCollision();
            Commons.Clear();
            known.Clear();
            answered.Clear();
            shows.Clear();
            soak = 0f; soaked = false;
            Revision++;
        }

        /// <summary>A project is there, or is otherwise than it was.</summary>
        void Set(Project p, bool collision = true)
        {
            int at = Commons.All.FindIndex(q => q.Id == p.Id);
            if (at >= 0) Commons.All[at] = p; else Commons.All.Add(p);
            if (!nodes.TryGetValue(p.Id, out var node))
            {
                Plots_.AddGround(p.Site, p.Pad, collision);
                AddChild(node = nodes[p.Id] = new ProjectNode(this, p));
                world.Interactables.Add(node.Board);
            }
            else
            {
                p.Site = node.P.Site;   // (the ground is levelled for that one)
                node.Update(p);
            }
            Revision++;
        }

        void Gone(string id, bool collision = true)
        {
            Commons.All.RemoveAll(p => p.Id == id);
            Revision++;
            if (!nodes.Remove(id, out var node)) return;
            if (screen?.With == node) Close();
            world.Interactables.Remove(node.Board);
            Plots_.RemoveGround(node.P.Site, collision);
            node.QueueFree();
        }

        // ---------------------------------------------------------------- asking

        sealed class Want
        {
            public string Req = Guid.NewGuid().ToString("N")[..10], Op, Id, Kind;
            public int Coins, Turns;
            public float X, Z;
            public JsonObject ToJson(string owner) => new() { ["req"] = Req, ["op"] = Op, ["id"] = Id, ["kind"] = Kind, ["n"] = Coins, ["x"] = X, ["z"] = Z, ["turns"] = Turns, ["owner"] = owner };
        }

        Want waiting;
        double asked;
        (int, bool) session;
        /// <summary>Why the last thing asked did not happen (English; null: it did), and the project it was about.</summary>
        public string LastWhy { get; private set; }
        public string LastId { get; private set; }
        public bool Busy => waiting != null;

        /// <summary>Why nothing of a kind can be founded there (null: it can; pad: how high its ground will lie).</summary>
        public Plots.Reason? Why(ProjectKind k, LotSite s, out float pad)
        {
            pad = 0f;
            if (Commons.Problem(k) is { } not) return not;
            if (Plots.AtSea(s)) return new Plots.Reason(Loc.N("On dry land only"));
            return Plots.Why(s, world.HF, out pad);
        }

        /// <summary>Founds one on a site (Commons.SiteOf), for the coins of the first stone. Why not (English, Loc.N), or null: on its way.</summary>
        public Plots.Reason? Found(ProjectKind k, LotSite s)
        {
            if (Bag is not Bag bag || Busy) return new Plots.Reason(Loc.N("One moment..."));
            if (Why(k, s, out _) is { } not) return not;
            if (bag.Coins < k.First) return new Plots.Reason(Loc.N("The first stone costs {0} coins"), k.First);
            bag.Earn(-k.First);
            Ask(new Want { Op = "found", Kind = k.Id, Coins = k.First, X = s.Center.X, Z = s.Center.Z, Turns = s.Turns });
            return null;
        }

        /// <summary>Gives coins for one. Why not (English, Loc.N), or null: on its way.</summary>
        public string Give(Project p, int coins)
        {
            if (Bag is not Bag bag || Busy) return Loc.N("One moment...");
            if (p.Finished) return Loc.N("It is finished: it needs no more coins");
            coins = Math.Min(coins, Math.Min(bag.Coins, p.Left));
            if (coins <= 0) return p.Left == 0 ? Loc.N("The pot is full") : Loc.N("Your purse is empty");
            bag.Earn(-coins);
            Ask(new Want { Op = "give", Id = p.Id, Coins = coins });
            return null;
        }

        /// <summary>Gives one up again: everybody gets back what they gave. Why not, or null: on its way.</summary>
        public string Drop(Project p)
        {
            if (Busy) return Loc.N("One moment...");
            if (Commons.DropProblem(p, Me) is string why) return why;
            Ask(new Want { Op = "drop", Id = p.Id });
            return null;
        }

        /// <summary>The fireworks go up this evening as they are (or, on: false, not yet). Why not, or null: on its way.</summary>
        public string Tonight(Project p, bool on)
        {
            if (Busy) return Loc.N("One moment...");
            if (Commons.TonightProblem(p, Me) is string why) return why;
            Ask(new Want { Op = on ? "tonight" : "not_tonight", Id = p.Id });
            return null;
        }

        void Ask(Want w) { waiting = w; Send(); }

        void Send()
        {
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = waiting.ToJson(Me).ToJsonString();
            if (!SharedWorld.Ask("project_do", arg)) Do(world.Player, arg);
        }

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting == null || (string)o["req"] != waiting.Req) return;
            var w = waiting;
            waiting = null;
            int n = (int?)o["n"] ?? 0;
            LastWhy = (string)o["why"];
            LastId = (string)o["id"] ?? w.Id;
            if (w.Coins > n) Bag?.Earn(w.Coins - n);
            Revision++;
            if (n == 0) return;
            var j = world.Feature<Journal.JournalFeature>();
            if (w.Op == "found") j?.Deed("first_stone");
            if (w.Op == "give" && ((int?)o["given"] ?? 0) >= Generous) j?.Deed("benefactor");
        }

        /// <summary>Into another game, or out of one: what was on its way is in the purse again.</summary>
        void GiveBack()
        {
            if (waiting == null) return;
            if (waiting.Coins > 0) Bag?.Earn(waiting.Coins);
            waiting = null;
        }

        // ---------------------------------------------------------------- answering, as the game that keeps them (alone: this one)

        readonly Dictionary<string, (string Req, string Answer)> answered = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string req = (string)o["req"], op = (string)o["op"], owner = (string)o["owner"], name = who.DisplayName ?? "";
            int coins = (int?)o["n"] ?? 0;
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(owner)) return;
            if (answered.TryGetValue(owner, out var last) && last.Req == req) { SharedWorld.Tell(who, "project_did", last.Answer); return; }
            int n = 0, day = world.Time.Day;
            string why = null;
            var p = Commons.Get((string)o["id"]);
            if (op == "found")
            {
                if (ProjectKinds.Get((string)o["kind"]) is not { } k || coins != k.First) why = Loc.N("Nobody can build that here");
                else
                {
                    var site = Commons.SiteOf(k, new P2((float?)o["x"] ?? 0f, (float?)o["z"] ?? 0f), (int?)o["turns"] ?? 0);
                    if (Why(k, site, out float pad) is { } not) why = not.English;
                    else
                    {
                        p = Commons.Found(k, site, pad, owner, name, day);
                        n = coins;
                        Set(p);
                        Spread(p);
                        Tell("founded", p, name);
                    }
                }
            }
            else if (p == null) why = Loc.N("It is not there any more");
            else switch (op)
            {
                case "give":
                    n = Commons.Give(p, owner, name, coins, day);
                    if (n == 0) { why = Loc.N("The pot is full"); break; }
                    Set(p); Spread(p);
                    if (p.Finished) Tell("finished", p, name);
                    else if (p.Kind.Pot && p.Left == 0) Tell("full", p, name);
                    break;
                case "drop":
                    if ((why = Commons.DropProblem(p, owner)) != null) break;
                    n = 1;
                    foreach (var g in p.Givers) world.Feature<StorageFeature>()?.Repay(g.Key, g.Coins);
                    Tell("dropped", p, name);
                    Gone(p.Id);
                    SharedWorld.Tell(null, "project", new JsonObject { ["gone"] = p.Id }.ToJsonString());
                    break;
                case "tonight" or "not_tonight":
                    if ((why = Commons.TonightProblem(p, owner)) != null) break;
                    n = 1;
                    p.Tonight = op == "tonight";
                    Set(p); Spread(p);
                    if (p.Tonight) Tell("tonight", p, name);
                    break;
            }
            var answer = new JsonObject { ["req"] = req, ["n"] = n, ["why"] = why, ["id"] = p?.Id, ["given"] = p?.GivenBy(owner) ?? 0 }.ToJsonString();
            answered[owner] = (req, answer);
            SharedWorld.Tell(who, "project_did", answer);
        }

        void Spread(Project p) => SharedWorld.Tell(null, "project", p.ToJson().ToJsonString());

        // ---- what everybody hears

        void Tell(string what, Project p, string by)
        {
            var s = new JsonObject { ["what"] = what, ["kind"] = p.Kind.Id, ["by"] = by, ["at"] = WorldLayout.ShowRegion(WorldLayout.RegionAt(p.Site.Center)) }.ToJsonString();
            SharedWorld.Tell(null, "project_news", s);
            News(s);
        }

        void News(string data)
        {
            var o = JsonNode.Parse(data);
            if (ProjectKinds.Get((string)o["kind"]) is not { } k || SharedWorld.LocalAbsent) return;
            string by = (string)o["by"], the = Loc.T(k.The);
            world.Toast((string)o["what"] switch
            {
                "founded" when k.Pot => Loc.F("{0} puts up a stand for {1}. Everybody can give something for it!", by, the),
                "founded" => Loc.F("{0} laid the first stone of {1}. Everybody can give something for it!", by, the),
                "finished" => Loc.F("It is finished: {0}! The last coins came from {1}", the, by),
                "full" => Loc.F("The pot is full: {0} go up at nine this evening!", the),
                "tonight" => Loc.F("{0} says it: {1} go up at nine this evening!", by, the),
                "soon" => Loc.F("In an hour {0} go up. Find a good place to watch!", the),
                _ => Loc.F("{0} gave up {1}. Everybody gets back what they gave", by, the),
            });
        }

        // ---------------------------------------------------------------- the fireworks

        readonly Dictionary<string, (int Day, int Paid, FireworksShow Show)> shows = new();
        int hourWas = -1;

        /// <summary>The show of today, as it was (or is) paid for.</summary>
        public FireworksShow ShowOf(Project p)
        {
            if (shows.TryGetValue(p.Id, out var s) && s.Day == p.ShowDay && s.Paid == p.ShowPaid) return s.Show;
            var made = new FireworksShow(WorldLayout.Seed, p.ShowDay, p.ShowPaid, p.Cost);
            shows[p.Id] = (p.ShowDay, p.ShowPaid, made);
            return made;
        }

        /// <summary>So many seconds into its show it is (null: there is none now).</summary>
        public double? ShowAt(Project p)
        {
            if (!p.Kind.Pot || p.ShowDay != world.Time.Day || p.ShowDay == 0) return null;
            double t = (world.Time.Hour - Commons.ShowHour) * 60.0 * world.Time.MinutesPerHour;
            return t < 0 || t > ShowOf(p).Length ? null : t;
        }

        void Fires()
        {
            var pot = Commons.All.Find(p => p.Kind.Pot);
            int hour = (int)world.Time.Hour;
            if (pot != null && hour == (int)Commons.ShowHour - 1 && hourWas == hour - 1 && Commons.Lit(pot))
            {
                FireworksNode.Warm();
                News(new JsonObject { ["what"] = "soon", ["kind"] = pot.Kind.Id }.ToJsonString());
            }
            hourWas = hour;
            // (slept through, the pot keeps till tomorrow)
            if (!SharedWorld.Follower && pot != null && world.Time.Hour >= Commons.ShowHour && world.Time.Hour < Commons.ShowHour + 0.2f && pot.ShowDay != world.Time.Day && Commons.Lit(pot))
            {
                Commons.Light(pot, world.Time.Day);
                Set(pot); Spread(pot);
            }
            if (pot == null || ShowAt(pot) is not double t || t < 12 || SharedWorld.LocalAbsent || world.Mode != GameMode.Play) return;
            var me = world.Player.GlobalPosition;
            if (me.DistanceTo(new Vector3(pot.Site.Center.X, pot.Pad, pot.Site.Center.Z)) < WatchFrom && !Caves.Caverns.InHalls(me.X, me.Y, me.Z) && !world.Player.Diving) world.Feature<Journal.JournalFeature>()?.Deed("fireworks");
        }

        // ---------------------------------------------------------------- the hot springs

        float soak;
        bool soaked;

        /// <summary>The pool the player sits in (null: none).</summary>
        ProjectNode Soaker()
        {
            if (world.Player?.Sitting != true) return null;
            foreach (var n in nodes.Values) if (n.P.Kind.Id == ProjectKinds.Springs && n.Soaking(world.Player.GlobalPosition + Vector3.Up * 0.2f)) return n;
            return null;
        }

        void Soak(float dt)
        {
            if (nodes.Count == 0 || Soaker() == null) { soak = 0f; soaked = false; return; }
            if (soaked || (soak += dt) < SoakTime || Bag is not Bag bag) return;
            soaked = true;
            world.Feature<Journal.JournalFeature>()?.Deed("soak");
            if (!bag.Meals.CanEat(Boost.Walk, SoakStars)) return;
            bag.Meals.Eat(Boost.Walk, SoakStars, true);
            bag.Touch();
            world.Player.Meals = bag.Meals;
            var r = bag.Meals.Get(Boost.Walk);
            world.Toast(Loc.F("{0}: {1} ({2})", Loc.T("A good soak"), Meals.Does(Boost.Walk, r.Stars), Cooking.CookingFeature.Clock(r.Left)));
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new GiveScreen { Name = "Give", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "projects", all ??= Commons.ToJson().ToJsonString());
                known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            }
            else if (known.Count > 0) known.Clear();
            if (waiting != null && session != (SharedWorld.MyId, SharedWorld.Follower)) GiveBack();
            if (waiting != null && Clock - asked > Patience) Send();
            Fires();
            foreach (var n in nodes.Values) n.Step((float)delta);
            Soak((float)delta);
            Gallery();
            if (GameInput.JustPressed(Action) && world.Mode == GameMode.Play && UiRoot.Instance?.Hud?.PageOpen() != true) Enter();
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted || !IsInstanceValid(screen.With)) Close();
            else world.InteractUsed = true;
        }

        float galleryIn;
        /// <summary>Up on a clock tower's gallery is a deed.</summary>
        void Gallery()
        {
            if ((galleryIn -= 0.016f) > 0f || SharedWorld.LocalAbsent) return;
            galleryIn = 0.5f;
            foreach (var n in nodes.Values)
                if (n.P.Kind.Id == ProjectKinds.Tower && n.Has("gallery") && world.Player.IsOnFloor() && n.ToLocal(world.Player.GlobalPosition) is var at && at.Y > ProjectMeshes.GalleryY - 0.3f && Mathf.Abs(at.X) < 4f && Mathf.Abs(at.Z) < 4f)
                    world.Feature<Journal.JournalFeature>()?.Deed("gallery");
        }

        /// <summary>Opens the choosing of a place (F2). Says why it does not.</summary>
        public void Enter()
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play) return;
            if (p.Riding != null) { world.Toast(Loc.T("Hop off first")); return; }
            if (p.Swimming || p.Diving) { world.Toast(Loc.T("On dry land only")); return; }
            if (Caves.Caverns.InHalls(p.GlobalPosition.X, p.GlobalPosition.Y, p.GlobalPosition.Z)) { world.Toast(Loc.T("Go outside first: it is to stand under the sky")); return; }
            Sites.Enter();
        }

        // ---------------------------------------------------------------- the page

        public bool IsOpen => screen != null && screen.Visible;

        public void Open(ProjectNode n)
        {
            if (AgentMode.Active) { world.Toast($"You are at the board of {n.P.Kind.The}: project_list says how far it is, project_give puts coins in."); return; }
            if (screen == null || IsOpen) return;
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open(n);
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var n in nodes.Values)
                yield return new MapMark(n.GlobalPosition, n.P.Finished || n.P.Kind.Pot ? Loc.T(n.P.Kind.Name) : Loc.F("{0} ({1}%)", Loc.T(n.P.Kind.Name), (int)(n.P.Share * 100)), n.P.Id,
                    n.P.Kind.Id switch { ProjectKinds.Tower => MapSign.Clock, ProjectKinds.Springs => MapSign.Springs, _ => MapSign.Rocket });
        }
    }
}
