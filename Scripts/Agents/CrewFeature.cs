// The game's own AI players (docs/agents.md): characters who think with Claude and live in the valley as players, for as long as the
// game they are in is open. Whoever hosts has them: in one's own game one picks and dresses them on a page (CrewScreen.cs: F3, the menu's
// Play together), at a dedicated server whoever runs it does (--crew-dir, --crew, tools/agents.py). Crew/ is the engine-free part that runs
// them; this is its place in the game:
//  - it says whether anybody is there to play with (people, not AI players, who did something in the last Away minutes): without, they go
//    home and cost nothing;
//  - it has the game hosted for them, which lets nobody else in (NetFeature.Host with open: false) till the player opens it;
//  - it tells every game which of the players are AIs (event "crew"), so nobody has to guess.
// In one's own world that is played streamed (Stream/OwnWorld.cs) they are run by that world's game, on the player's own computer, and the page is
// in the game that draws it: CrewFeature.Far.cs is what goes between the two.
// Flags: --crew-dir=folder (a dedicated server: where crew.json lies and the logs go; default <world>.crew when --crew is given),
// --crew=Larkspur,Teasel:opus (who plays, put into its crew.json), --crew-away=minutes, --no-crew (none of this).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Crew;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.UI;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    [GameFeature("crew", 965)]
    public sealed partial class CrewFeature : Node, IGameFeature, IActionSource, IMcpState
    {
        public static CrewFeature Instance { get; private set; }
        public const string Action = "crew";
        /// <summary>What they take of the computer's memory, in GB, about: the first of them (a copy of the game without a window), and each who
        /// shares that copy. A fifth begins another (GatewayOptions.PerProgram).</summary>
        public const double FirstGb = 0.8, NextGb = 0.3;
        public const int MaxPlaying = 8;

        GameWorld world;
        CrewScreen screen;
        bool controlsWere = true, pointerWas;
        Crew.Crew crew;
        /// <summary>A gateway for them may be made with these (worked out on the main thread; null: the game is not hosted).</summary>
        volatile GatewayOptions bodies;
        double stepT, emptyFor;
        string toldAll;
        readonly HashSet<int> told = new();
        static HashSet<string> others = new(StringComparer.OrdinalIgnoreCase);

        public void Init(GameWorld w)
        {
            world = w;
            Instance = this;
            ProcessMode = ProcessModeEnum.Always;
            GameInput.Define(Action, Key.F3);
            SharedWorld.OnEvent("crew", d => others = (JsonNode.Parse(d) as JsonArray ?? new()).Select(n => (string)n).ToHashSet(StringComparer.OrdinalIgnoreCase));
            // (who builds stands still for hours)
            Events.On(Events.LotChanged, o => { if (o is LotNode lot && NetFeature.Instance?.BuilderOf(lot.Site.Id) is int id && seen.TryGetValue(id, out var s)) seen[id] = s with { When = Clock }; });
            InitFar();
            w.AfterStart(() => { if (NetFeature.Instance != null) NetFeature.Instance.ChatLine += Spoke; });
        }

        public override void _ExitTree()
        {
            crew?.Stop();
            crew = null;
            if (Instance == this) Instance = null;
        }

        /// <summary>This game can have AI players of its own (not an agent's body, nor one drawn for somebody in a server's world).</summary>
        public bool There => !AgentMode.Active && (!Stream.PlayBody.Active || Far) && !Args.Has("no-crew");
        /// <summary>A server, whose crew is its own affair (not one's own world, which only runs as one does).</summary>
        static bool Server => Net.Dedicated.Active && !Stream.OwnWorldFeature.Hosting;
        bool Guest => NetFeature.Instance?.Role == NetRole.Guest;

        /// <summary>A player of this name thinks with an AI, as far as the host's game said.</summary>
        public static bool IsAi(string name) => name != null && others.Contains(name);

        // ---------------------------------------------------------------- the crew

        static string Home => ProjectSettings.GlobalizePath("user://agents/crew");

        /// <summary>The crew of this game, made when it is first needed (a page to show, somebody to come), or null where there is none.</summary>
        public ICrew Mine => Far ? far ??= new FarCrew(o => SharedWorld.Ask("crew_do", o.ToJsonString())) : Guest ? null : Own();

        Crew.Crew Own() => crew != null || !There || Guest || Server ? crew : crew = Make(Home, server: false);

        Crew.Crew Make(string dir, bool server)
        {
            var c = new Crew.Crew(new CrewOptions
            {
                Dir = dir, Work = Path.Combine(OS.GetCacheDir(), "hearthwick-agents", server ? "server" : "own"), Log = m => GD.Print(m), Server = server,
                Grace = TimeSpan.FromMinutes(server ? 3 : 0.2),
                // (a dedicated server speaks no language of its own)
                Language = server ? null : () => GameLanguage,
                Open = () =>
                {
                    if (bodies is not { } o) return (null, null, "the game is not ready for them");
                    o.Token = McpServerSettings.GenerateToken();
                    var g = new AgentGateway(o);
                    string err = g.Start();
                    return (err == null ? g : null, o.Token, err);
                },
            });
            c.Start();
            return c;
        }

        /// <summary>A dedicated server's (Main, once its world is open).</summary>
        public void OpenFromArgs()
        {
            if (!There || !Args.Has("crew-dir") && !Args.Has("crew")) return;
            string dir = Args.Get("crew-dir") is { Length: > 0 } d ? Path.GetFullPath(d) : Path.ChangeExtension(Net.Dedicated.WorldPath, ".crew");
            crew = Make(dir, server: true);
            if (Args.Get("crew") is { Length: > 0 } names)
                crew.Edit(b =>
                {
                    foreach (var s in b.Seats) s.On = false;
                    foreach (var n in names.Split(',')) Seat(b, n.Split(':')[0], n.Contains(':') ? n[(n.IndexOf(':') + 1)..].Trim() : null, on: true);
                });
            string who = string.Join(", ", crew.Book.Seats.Where(x => x.On).Select(x => x.Name));
            GD.Print($"[crew] AI players of this server: {crew.File} ({(who.Length > 0 ? who : "none yet: tools/agents.py start")})");
        }

        /// <summary>Somebody's place in the book: the one there is, or a new one (whose character is the roster's, if the name is).</summary>
        static CrewSeat Seat(CrewBook b, string name, string model, bool on)
        {
            if (CrewBook.CleanName(name) is not { } n) return null;
            var s = b.Seat(n);
            if (s == null) b.Seats.Add(s = new CrewSeat { Name = n, Persona = Loc.T(CrewText.Roster.FirstOrDefault(r => r.Name.Equals(n, StringComparison.OrdinalIgnoreCase)).Persona ?? CrewText.Roster[b.Seats.Count % CrewText.Roster.Length].Persona) });
            if (!string.IsNullOrEmpty(model)) s.Model = model;
            s.On = on;
            return s;
        }

        int wantedAt = -1;
        bool wanted;
        /// <summary>There are AI players who are to play in this game now.</summary>
        public bool Wanted
        {
            get
            {
                if (crew == null) return false;
                if (crew.Revision != wantedAt) { wantedAt = crew.Revision; wanted = crew.Book.Seats.Any(s => s.On); }
                return wanted;
            }
        }

        bool Playing => world.Ready && !Main.Instance.Busy && world.Mode is not GameMode.Title;

        void Step(double dt)
        {
            var net = NetFeature.Instance;
            if (net == null || !There) return;
            if (!Playing || Guest)
            {
                // (to the title, into another's game: theirs is over)
                bodies = null;
                if (crew != null && !Server) { var c = crew; crew = null; wantedAt = -1; wanted = false; if (IsOpen) Toggle(false); _ = Task.Run(c.Stop); }
                if (!Guest && others.Count > 0) others.Clear();
                if (Far && Playing) StepFar();
                return;
            }
            // (only a game that is kept calls them by itself: not a try-out)
            if (crew == null && !Server && world.Mode == GameMode.Play && !triedAuto)
            {
                triedAuto = true;
                if (Args.Get("save") != "memory" && ComesByItself()) _ = Own();
            }
            if (Stream.OwnWorldFeature.Hosting) TellOwner();
            if (crew == null) { Tell(net); return; }
            if (Wanted && crew.Claude.State == ClaudeState.SignedIn && !crew.Elsewhere)
            {
                emptyFor = 0;
                if (net.Role == NetRole.None && world.Mode == GameMode.Play && net.Host(open: false) is string err) { GD.PrintErr($"[crew] {err}"); return; }
                if (bodies == null && net.Online) bodies = Bodies(net);
            }
            else if (!Wanted && crew.Stands().All(s => s.Mood == CrewMood.Home))
            {
                // (the last of them is home and nobody else can come in: the game is the player's alone again)
                emptyFor += dt;
                if (emptyFor > 3 && !Net.Dedicated.Active && net.Role == NetRole.Host && !net.OpenToOthers && AgentGatewayFeature.Instance?.Open != true) { net.Leave(); bodies = null; }
            }
            if (!Net.Dedicated.Active) world.Player.NoteStand();
            crew.Here(net.Online && bodies != null && AnybodyThere(net));
            Tell(net);
        }

        bool triedAuto;

        static bool ComesByItself()
        {
            try { return File.Exists(Path.Combine(Home, "crew.json")) && CrewBook.Load(Path.Combine(Home, "crew.json")) is { Auto: true } b && b.Seats.Any(s => s.On); }
            catch (Exception) { return false; }
        }

        GatewayOptions Bodies(NetFeature net)
        {
            var o = AgentGatewayFeature.ThisGame(net);
            (o.Port, o.MaxAgents, o.Spares) = (FreePort(), MaxPlaying, 0);
            // (who they are in one's own game is not who they are at a server on the same computer, whose valley may be another)
            if (!Server) (o.Dir, o.Arrive) = (Home, Stream.OwnWorldFeature.Hosting ? ArriveFar : Arrive);
            return o;
        }

        /// <summary>In one's own game they come to where the player is (asked by the gateway, from a thread of its own).</summary>
        Task<JsonObject> Arrive()
        {
            var t = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
            Callable.From(() =>
            {
                try { t.TrySetResult(ByThePlayer()); }
                catch (Exception e) { t.TrySetException(e); }
            }).CallDeferred();
            return t.Task;
        }

        JsonObject ByThePlayer()
        {
            if (!Playing || NetFeature.Instance is not { } net) return null;
            bool Taken(Vector3 at) => net.Others.Any(o => new Vector3(o.Latest.X, o.Latest.Y, o.Latest.Z).DistanceTo(at) < 0.9f);
            if (world.Player.Company(Taken) is not { } place) return null;
            return new JsonObject { ["position"] = new JsonArray(place.At.X, place.At.Y, place.At.Z), ["facing"] = place.Yaw, ["beside"] = net.MyName };
        }

        static int FreePort()
        {
            var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            l.Start();
            int p = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return p;
        }

        /// <summary>Tells every game who of the players are AIs (and a newcomer).</summary>
        void Tell(NetFeature net)
        {
            if (!net.Online || SharedWorld.Follower) { if (!net.Online) { told.Clear(); toldAll = null; } return; }
            var names = (crew?.Playing ?? Array.Empty<string>()).Concat(AgentGatewayFeature.Instance?.Players.Select(p => p.Name) ?? Array.Empty<string>()).Where(n => n != null).OrderBy(n => n).ToList();
            string all = new JsonArray(names.Select(n => (JsonNode)n).ToArray()).ToJsonString();
            if (all != toldAll) { toldAll = all; others = names.ToHashSet(StringComparer.OrdinalIgnoreCase); told.Clear(); }
            foreach (var o in SharedWorld.Others) if (told.Add(o.NetId)) SharedWorld.Tell(o, "crew", all);
            SharedWorld.KeepPresent(told);
        }

        // ---------------------------------------------------------------- whether anybody is there

        /// <summary>Somebody who has done nothing this long does not count: they left the game on and went off.</summary>
        static double Away => Args.GetFloat("crew-away", 20) * 60;
        static double Clock => Time.GetTicksMsec() / 1000.0;
        double localAt;
        readonly Dictionary<int, (Vector3 At, float Yaw, bool Building, double When)> seen = new();

        public override void _Input(InputEvent e) => localAt = Clock;

        /// <summary>The page that says how to install Claude Code, on the player's own computer.</summary>
        public static void ShowSetupPage() { if (Stream.PlayBody.Instance is { } body) body.ShowSetupPage(); else OS.ShellOpen(ClaudeCode.SetupPage); }

        void Spoke(string name, string text)
        {
            if (name == null || NetFeature.Instance is not { } net) return;
            if (name == net.MyName) localAt = Clock;
            foreach (var o in net.Others) if (o.PlayerName == name && seen.TryGetValue(o.NetId, out var s)) seen[o.NetId] = s with { When = Clock };
        }

        bool AnybodyThere(NetFeature net)
        {
            bool any = !net.Hidden && Clock - localAt < Away;
            var mine = crew.Playing;
            foreach (var o in net.Others)
            {
                if (IsAi(o.PlayerName) || mine.Contains(o.PlayerName)) continue;
                var at = new Vector3(o.Latest.X, o.Latest.Y, o.Latest.Z);
                // (a train, a cabin or a carriage carries somebody round who is asleep at the keys)
                bool carried = (o.Latest.Flags & StateFlags.OnTrain) != 0;
                if (!seen.TryGetValue(o.NetId, out var s) || !carried && (s.At.DistanceTo(at) > 0.3f || Mathf.Abs(Mathf.AngleDifference(s.Yaw, o.Latest.Facing)) > 0.1f) || s.Building != o.Building)
                    seen[o.NetId] = s = (at, o.Latest.Facing, o.Building, Clock);
                any |= Clock - s.When < Away;
            }
            if (seen.Count > net.Others.Count()) foreach (var id in seen.Keys.Where(id => net.Others.All(o => o.NetId != id)).ToList()) seen.Remove(id);
            return any;
        }

        /// <summary>The player is in the game but has been off for so long that the AI players went home.</summary>
        public bool AwayNow => crew != null && Clock - localAt >= Away;

        // ---------------------------------------------------------------- who they are

        string PlayersDir => Path.Combine(Server ? ProjectSettings.GlobalizePath("user://agents") : Home, "players");

        public Appearance LookOf(string name) => farLooks.TryGetValue(name, out var l) ? l.Clone() : AgentTools.LookOf(PlayersDir, name);

        /// <summary>They have been in the valley: there is a journal and a notebook of theirs, and their name is theirs for good.</summary>
        public bool Known(string name) => Far ? far?.Known(name) == true : crew != null && File.Exists(Path.Combine(crew.Dir, name + ".json"));

        /// <summary>Gives them this look: at once where they are in the game, else for when they come.</summary>
        public void SetLook(string name, Appearance look)
        {
            look = look.Clone();
            look.Name = name;
            if (Far) { farLooks[name] = look; SharedWorld.Ask("crew_do", new JsonObject { ["do"] = "look", ["name"] = name, ["look"] = look.ToJson() }.ToJsonString()); return; }
            AgentFeature.SaveLook(AgentTools.IdentityFile(PlayersDir, name), look);
            _ = crew?.Dress(name, look.ToJson());
        }

        /// <summary>Somebody new in the book. Null, or why not.</summary>
        public string Add(string name, string persona, string model = null)
        {
            if (Mine is not { } c) return Loc.N("Only who hosts the game chooses its AI players");
            if (CrewBook.CleanName(name) is not { } n) return Loc.N("They need a name");
            if (c.Book.Seat(n) != null) return Loc.N("There is somebody of that name already");
            if (n.Equals(world.Player.Appearance.Name, StringComparison.OrdinalIgnoreCase)) return Loc.N("That is your own name");
            c.Edit(b => { var s = Seat(b, n, model, on: false); if (persona != null) s.Persona = persona; });
            return null;
        }

        /// <summary>Another name, as long as they have never been in the valley. Null, or why not.</summary>
        public string Rename(string from, string to)
        {
            if (Mine is not { } c || CrewBook.CleanName(to) is not { } n) return Loc.N("They need a name");
            if (n == from) return null;
            if (Known(from)) return Loc.N("They have lived in the valley by that name");
            if (c.Book.Seat(n) is { } had && !had.Name.Equals(from, StringComparison.OrdinalIgnoreCase)) return Loc.N("There is somebody of that name already");
            var look = LookOf(from);
            c.Edit(b => { if (b.Seat(from) is { } s) s.Name = n; });
            SetLook(n, look);
            return null;
        }

        /// <summary>The game's own language, which they speak where nobody chose another (in English words).</summary>
        static string GameLanguage => Loc.Lang == "nl" ? "Dutch" : "English";

        /// <summary>What one of them is to speak with people ("" : as the others), or all of them (name null; "": as the game). Who plays
        /// hears of it within a second.</summary>
        public void SetLanguage(string name, string language)
        {
            string l = string.Join(" ", (language ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            if (l.Length > CrewBook.MaxLanguage) l = l[..CrewBook.MaxLanguage].Trim();
            // ("Nederlands", typed, is the one in the list)
            if (CrewText.Languages.FirstOrDefault(x => x.Name.Equals(l, StringComparison.OrdinalIgnoreCase) || x.Id.Equals(l, StringComparison.OrdinalIgnoreCase)).Id is { } id) l = id;
            Mine?.Edit(b => { if (name == null) b.Language = l; else if (b.Seat(name) is { } s) s.Language = l; });
        }

        /// <summary>Calls them into the game, or sends them home.</summary>
        public string Call(string name, bool come)
        {
            if (Mine is not { } c) return Loc.N("Only who hosts the game chooses its AI players");
            if (come && c.Book.Seats.Count(s => s.On && s.Name != name) >= MaxPlaying) return Loc.N("There are as many in the valley as there can be");
            c.Edit(b => { if (b.Seat(name) is { } s) { s.On = come; s.Until = null; } });
            localAt = Clock;
            return null;
        }

        // ---------------------------------------------------------------- the page

        public bool IsOpen => screen != null && screen.Visible;

        public override void _Process(double dt)
        {
            stepT += dt;
            if (stepT < 0.5) return;
            try { Step(stepT); }
            catch (Exception e) { GD.PrintErr($"[crew] {e}"); }
            stepT = 0;
        }

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null || !There) return;
            if (IsOpen && world.Mode != GameMode.Play) Toggle(false);
            if (GameInput.JustPressed(Action) && (world.Mode == GameMode.Play || IsOpen)) Toggle(!IsOpen);
            if (IsOpen) world.InteractUsed = true;
        }

        /// <summary>Opens or shuts the page (the player stands still while it is open; the pointer is free).</summary>
        public void Toggle(bool open, string select = null)
        {
            if (!There || open && world.Mode != GameMode.Play) return;
            if (screen == null)
            {
                if (!open || UiRoot.Instance == null) return;
                screen = new CrewScreen { Name = "Crew", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (open == IsOpen) { if (open && select != null) screen.Select(select); return; }
            if (open)
            {
                _ = Mine?.Claude.Look();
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

        /// <summary>The character creator on one of them; the page is there again after it.</summary>
        public void DressUp(string name)
        {
            if (UiRoot.Instance?.Creator is not { } creator) return;
            Toggle(false);
            world.SetMode(GameMode.Creator);
            void Back(string who) { world.SetMode(GameMode.Play); Toggle(true, who); }
            creator.OpenFor(LookOf(name), Loc.F("What {0} looks like", name), look =>
            {
                SetLook(name, look);
                // (the creator has a field for the name as well)
                string who = name;
                if (CrewBook.CleanName(look.Name) is { } n && n != name)
                {
                    if (Rename(name, n) is { } err) world.Toast(Loc.T(err));
                    else who = n;
                }
                Back(who);
            }, () => Back(name));
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (There) yield return PlayerAction.Page(Action, Loc.T("AI players"), "robot", 18);
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "crew";

        public JsonNode McpState()
        {
            ICrew crew = Far ? far : this.crew;
            if (crew == null) return new JsonObject { ["page"] = IsOpen, ["ai_players"] = Names() };
            return new JsonObject
            {
                ["page"] = IsOpen, ["claude"] = crew.Claude.State.ToString(), ["plan"] = crew.Claude.Plan, ["trouble"] = crew.Claude.Trouble, ["elsewhere"] = crew.Elsewhere,
                ["spent"] = Math.Round(crew.Spent, 3), ["used"] = crew.Used, ["ai_players"] = Names(), ["file"] = crew.File, ["auto"] = crew.Book.Auto, ["language"] = crew.Book.Language, ["say_max"] = crew.Book.SayMax,
                ["players"] = new JsonArray(crew.Stands().Select(s => (JsonNode)new JsonObject
                {
                    ["name"] = s.Seat.Name, ["on"] = s.Seat.On, ["mood"] = s.Mood.ToString(), ["why"] = s.Why, ["model"] = s.Seat.Model, ["language"] = s.Seat.Language, ["steps"] = s.Steps, ["said"] = s.Said,
                }).ToArray()),
            };
        }

        static JsonArray Names() => new(others.Select(n => (JsonNode)n).ToArray());

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("crew_state", "This game's own AI players (the page of F3): who is signed in to Claude, who they are and how each stands. arrival: also where somebody would come in now.", S.Object(("arrival", S.Bool("Where somebody would come in now."))), (c, a) =>
            {
                var s = McpState() as JsonObject;
                if (a.Bool("arrival", false)) s["arrival"] = ByThePlayer();
                return McpToolResult.Json(s);
            });

            r.AddSync("crew_open", "Opens the page of the AI players (open=false shuts it); select: one of them, or 'new' or 'all' for its other two sheets; dress: opens the character creator on them.", S.Object(
                ("open", S.Bool("Open (default) or shut.")), ("select", S.Str("A name, new or all.")), ("dress", S.Bool("The character creator."))), (c, a) =>
            {
                Toggle(a.Bool("open", true), a.Str("select"));
                if (a.Bool("dress", false)) DressUp(a.ReqStr("select"));
                return McpToolResult.Json(McpState() as JsonObject);
            });

            r.AddSync("crew_set", "Changes one of this game's AI players (or adds them). come: true calls them into the game, which starts Claude and costs tokens of whoever is signed in; false sends them home.", S.Object(
                ("name", S.Str("Who.")), ("persona", S.Str("Their character: what comes after '<name> is'.")), ("model", S.Str("sonnet | opus | haiku")), ("come", S.Bool("Into the game, or home.")),
                ("remove", S.Bool("Takes them off the list.")), ("whisper", S.Str("Something only they hear.")), ("rename", S.Str("Another name (who has never played).")),
                ("language", S.Str("What they speak with people, in English (Dutch, French...): with name this one (empty: as the others), without it all of them (empty: as the game).")), ("say_max", S.Int("All: the most characters they say in one line of the chat (20..500; 0: no limit).")), ("auto", S.Bool("All: they come by themselves.")), ("cap", S.Num("All: a break past this share of the plan, 0..1.")), ("budget", S.Num("All: a break past so many dollars."))), (c, a) =>
            {
                var m = (Server ? crew : Mine) ?? throw new McpToolException("this game has no AI players of its own");
                string err = null;
                if (a.Str("name") is { Length: > 0 } name)
                {
                    if (m.Book.Seat(name) == null) err = Add(name, a.Str("persona"), a.Str("model"));
                    else m.Edit(b => { var s = b.Seat(name); if (a.Str("persona") is { } p) s.Persona = p; if (a.Str("model") is { } mo) s.Model = mo; });
                    if (err == null && a.Str("rename") is { } to) { err = Rename(name, to); if (err == null) name = to; }
                    if (err == null && a.Has("come")) err = Call(name, a.Bool("come", false));
                    if (err == null && a.Str("language") is { } own) SetLanguage(name, own);
                    if (a.Str("whisper") is { } w) m.Whisper(m.Book.Seat(name)?.Name ?? name, w);
                    if (a.Bool("remove", false)) m.Edit(b => b.Seats.RemoveAll(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
                }
                else if (a.Str("language") is { } all) SetLanguage(null, all);
                if (err != null) throw new McpToolException(err);
                m.Edit(b => { if (a.OptInt("say_max") is int most) b.SayMax = CrewBook.CleanSay(most); if (a.Has("auto")) b.Auto = a.Bool("auto", false); if (a.OptNum("cap") is double cap) b.Cap = Math.Clamp(cap, 0.05, 1); if (a.OptNum("budget") is double bu) b.Budget = Math.Max(0, bu); });
                return McpToolResult.Json(McpState() as JsonObject);
            }, mutates: true);
        }
    }
}
