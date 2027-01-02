// Esc while playing: the menu, the world standing still behind it (with others in the game it goes on: only your keys stop).
// On the left what one comes for most, on (Resume, the green one), save, quit. On the right a tab at a time (MenuTabs.All):
// the pages of the game and what one can do anywhere, as tiles made from the list of what one can do (PlayerActions), so a
// new page or deed is there by itself; the settings (GameSettings); playing together; the keys (KeyHelp). A new tab is one
// Add.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.UI
{
    /// <summary>A tab of the menu: what it is called, and what fills it (into the column, Width wide).</summary>
    public sealed class MenuTab : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        public string Icon { get; init; }
        public Action<PauseMenu, VBoxContainer> Fill { get; init; }
        /// <summary>Is there anything on it now (null: always)?</summary>
        public Func<bool> There { get; init; }
    }

    public static class MenuTabs
    {
        public static readonly Registry<MenuTab> All = new();

        static MenuTabs()
        {
            All.Add(new MenuTab { Id = "pages", Name = Loc.N("Your things"), Icon = "bag", Fill = (m, col) => m.Pages(col) });
            All.Add(new MenuTab { Id = "settings", Name = Loc.N("Settings"), Icon = "tools", Fill = (m, col) => m.Settings(col) });
            All.Add(new MenuTab { Id = "together", Name = Loc.N("Play together"), Icon = "people", Fill = (m, col) => m.Together(col), There = () => Net.NetFeature.Instance != null });
            All.Add(new MenuTab { Id = "keys", Name = Loc.N("Controls"), Icon = "help", Fill = (m, col) => m.Keys(col) });
        }
    }

    public sealed partial class PauseMenu : Control, IPage
    {
        /// <summary>The width of a tab's column, and the height the menu has where the window leaves it.</summary>
        public const float Wide = 640f, High = 500f;
        VBoxContainer side, sheet;
        HBoxContainer tabs;
        ScrollContainer scroll;
        PanelContainer panel;
        string tab;
        /// <summary>What the player could do as the menu opened (it closes, and does it).</summary>
        List<PlayerAction> actions = new();

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.06f, 0.04f, 0.35f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            var row = UiTheme.HBox(20);
            side = UiTheme.VBox(8);
            side.CustomMinimumSize = new Vector2(220, 0);
            row.AddChild(side);
            row.AddChild(UiTheme.Rule(upright: true));
            var right = UiTheme.VBox(12);
            tabs = UiTheme.HBox(5);
            right.AddChild(tabs);
            scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
            var inset = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            inset.AddThemeConstantOverride("margin_right", 12);   // (room for the scroll bar)
            sheet = UiTheme.VBox(12);
            sheet.CustomMinimumSize = new Vector2(Wide, 0);
            inset.AddChild(sheet);
            scroll.AddChild(inset);
            right.AddChild(scroll);
            row.AddChild(right);
            panel = UiTheme.Panel(row, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 2, 22, 22, 10));
            var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            centre.SetAnchorsPreset(LayoutPreset.FullRect);
            centre.AddChild(panel);
            AddChild(centre);
            Resized += Fit;
        }

        void Fit()
        {
            float high = Mathf.Min(High, GetViewportRect().Size.Y - 2 * Hud.Margin - 36);
            side.CustomMinimumSize = new Vector2(220, high);
            scroll.CustomMinimumSize = new Vector2(Wide + 12, high - 58);
        }

        static Net.NetFeature Net_ => Net.NetFeature.Instance;
        /// <summary>With others in the world (hosting counts at once, before the server has welcomed us).</summary>
        /// <summary>This game draws the player's own world, which runs on their own computer (Stream/OwnWorld.cs); else null.</summary>
        static Stream.OwnWorldFeature Own => Stream.OwnWorldFeature.Instance is { Mine: true } o ? o : null;
        static bool Online => Net_ is { Role: not Net.NetRole.None };

        public void Open() => Open(null);

        /// <summary>Opens the menu (at a tab: by its id), or draws it anew.</summary>
        public void Open(string at)
        {
            var w = GameWorld.Current;
            if (!Visible) { actions = PlayerActions.Collect(w); tab = null; }
            tab = at ?? tab ?? MenuTabs.All.All[0].Id;
            Visible = true;
            Draw(w);
            GameInput.SetPointerLock(false);
            // with others in the world it goes on: only this player's keys stop
            GetTree().Paused = !Online;
            GameInput.Typing = Online;
        }

        void Draw(GameWorld w)
        {
            UiTheme.Clear(side); UiTheme.Clear(tabs); UiTheme.Clear(sheet);
            side.AddChild(UiTheme.Title(Loc.T(Online ? "Menu" : "Paused"), 32));
            side.AddChild(UiTheme.Wrapped(Hud.When(w), 220, 15));
            side.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
            Button Side(string icon, string text, Action press, UiTheme.ButtonLook look = UiTheme.ButtonLook.Plain, float high = 44)
            {
                var b = UiTheme.Button(icon, text, press, look, 18, new Vector2(220, high));
                b.Alignment = HorizontalAlignment.Left;
                side.AddChild(b);
                return b;
            }
            Side("play", Loc.T("Resume"), Close, UiTheme.ButtonLook.Main, 52);
            // (one's own world that runs on one's own computer, played streamed: it is saved there)
            if (Own is { } mine) Side("save", Loc.T("Save game"), mine.AskSave);
            else if (Net_ is not { Role: Net.NetRole.Guest })
                Side("save", Loc.T("Save game"), () => { SaveSystem.Save(w); w.Toast(Loc.T("Game saved")); });
            Side("help", Loc.T("I am stuck"), Stuck);
            side.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
            // (played streamed: there is nothing here to go back to, what is the player's own goes home to their computer)
            if (Stream.PlayBody.Active) Side("exit", Loc.T("Stop playing"), () => { Close(); Stream.PlayBody.Instance?.Leave(); });
            else
            {
                if (Net_ is { Role: Net.NetRole.Guest } net) Side("exit", Loc.F("Leave {0}", net.ServerName), () => { Close(); net.Leave(); });
                Side("home", Loc.T("Quit to title"), () => { Close(); SaveSystem.Save(w); Main.Instance.ShowTitle(); });
                Side("exit", Loc.T("Quit game"), () => { SaveSystem.Save(w); GetTree().Quit(); });
            }

            foreach (var t in MenuTabs.All.All)
            {
                if (t.There != null && !t.There()) continue;
                var b = UiTheme.Button(t.Icon, Loc.T(t.Name), () => Open(t.Id), t.Id == tab ? UiTheme.ButtonLook.On : UiTheme.ButtonLook.Quiet, 17, new Vector2(0, 44));
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                b.Alignment = HorizontalAlignment.Left;
                tabs.AddChild(b);
            }
            MenuTabs.All.GetOrFirst(tab).Fill(this, sheet);
            Fit();
        }

        /// <summary>Stuck somewhere: what will happen, and the button that does it (World/Storm.cs, Rescue).</summary>
        void Stuck()
        {
            var w = GameWorld.Current;
            if (w.Feature<Storm>() is not { } storm) return;
            var at = w.Player.Here;
            string town = (WorldLayout.NearestTown(new P2(at.X, at.Z)) ?? WorldLayout.Hearthwick).Name;
            UiTheme.Clear(sheet);
            sheet.AddChild(UiTheme.Section(Loc.T("I am stuck")));
            sheet.AddChild(UiTheme.Wrapped(Loc.F("Is there no way out of where you are? Close your eyes, and you wake up on the plaza of {0}, the nearest town.", town), Wide, 17));
            sheet.AddChild(UiTheme.Wrapped(Loc.T("You keep everything you have with you. The horse you ride is brought after you, a boat drifts back to its mooring."), Wide, 16));
            string why = storm.RescueProblem();
            var b = UiTheme.Button("home", Loc.F("Wake up in {0}", town), () => { Close(); storm.Rescue(); }, UiTheme.ButtonLook.Main, 18, new Vector2(300, 48));
            b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            b.Disabled = why != null;
            sheet.AddChild(b);
            if (why != null) sheet.AddChild(UiTheme.Wrapped(why, Wide, 16));
        }

        /// <summary>Closes the menu and then does what its key does.</summary>
        void Do(PlayerAction a) { Close(); GameInput.Tap(a.Inputs[0]); }

        // ---- the tabs

        internal void Pages(VBoxContainer col)
        {
            void Tiles(string name, ActionSlot slot, Vector2 size, int px, int columns)
            {
                var of = actions.Where(a => a.Slot == slot && a.Inputs.Length > 0 && a.Inputs[0] != GameInput.Cancel).ToList();
                if (of.Count == 0) return;
                col.AddChild(UiTheme.Section(name));
                var grid = new GridContainer { Columns = columns };
                grid.AddThemeConstantOverride("h_separation", 8);
                grid.AddThemeConstantOverride("v_separation", 8);
                foreach (var a in of) grid.AddChild(UiTheme.ActionTile(a, size, px, () => Do(a)));
                col.AddChild(grid);
            }
            Tiles(Loc.T("Pages"), ActionSlot.Page, new Vector2(121, 100), 36, 5);
            Tiles(Loc.T("What you can do"), ActionSlot.Deed, new Vector2(121, 90), 26, 5);
            if (sheet.GetChildCount() == 0) col.AddChild(UiTheme.Wrapped(Loc.T("Nothing to open just now."), Wide, 16));
        }

        internal void Settings(VBoxContainer col) => GameSettings.Fill(col, inGame: true, () => Open(), () => { Visible = false; GraphicsScreen.Show(() => { Visible = true; Open(); }); });

        internal void Keys(VBoxContainer col)
        {
            var two = UiTheme.HBox(24);
            var cols = new[] { UiTheme.VBox(6), UiTheme.VBox(6) };
            var lines = new int[2];
            foreach (var c in cols) { c.CustomMinimumSize = new Vector2((Wide - 24) * 0.5f, 0); two.AddChild(c); }
            foreach (var (group, of) in KeyHelp.Now(actions))
            {
                int k = lines[0] <= lines[1] ? 0 : 1;
                if (lines[k] > 0) cols[k].AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
                cols[k].AddChild(UiTheme.Section(group));
                foreach (var (text, inputs) in of) cols[k].AddChild(KeyRow(text, inputs));
                lines[k] += of.Count + 2;
            }
            col.AddChild(two);
        }

        static Control KeyRow(string text, string[] inputs)
        {
            var h = UiTheme.HBox(4);
            foreach (var i in inputs)
            {
                var cap = UiTheme.KeyCap(PlayerAction.CapText(i), 13);
                cap.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                h.AddChild(cap);
            }
            float caps = h.GetCombinedMinimumSize().X + 12;
            h.AddChild(UiTheme.Wrapped(text, (Wide - 24) * 0.5f - caps, 14, UiTheme.Ink));
            return h;
        }

        internal void Together(VBoxContainer col)
        {
            var net = Net_;
            void Text(string t, int size = 16) => col.AddChild(UiTheme.Wrapped(t, Wide, size));
            void Press(string icon, string text, Action press, UiTheme.ButtonLook look = UiTheme.ButtonLook.Plain)
            {
                var b = UiTheme.Button(icon, text, press, look, 17, new Vector2(300, 42));
                b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                col.AddChild(b);
            }
            // the game's own AI players (Agents/CrewFeature.cs)
            void Crew()
            {
                if (Agents.CrewFeature.Instance is not { There: true } crew) return;
                col.AddChild(UiTheme.Section(Loc.T("AI players")));
                Text(Loc.T("Let characters who think for themselves live in your valley. They stop when you close the game."));
                Press("robot", Loc.T("Choose the AI players"), () => { Close(); crew.Toggle(true); });
            }
            var own = Own;
            bool alone = own != null ? !own.IsOpen : net.Role != Net.NetRole.Guest && !net.OpenToOthers;
            if (alone)
            {
                Text(Loc.T("You play by yourself. Open your village and others on your network can walk in, build along and meet your neighbours; they find it under Join a game."));
                Press("globe", Loc.T("Open to network"), () =>
                {
                    if (own != null) { own.AskOpen(true); return; }
                    var err = net.Host();
                    GameWorld.Current.Toast(err != null ? Net.NetText.Shown(err) : Loc.F("Others can join at {0}", net.JoinAddress));
                    Open();
                });
                if (net.Role == Net.NetRole.None) { Crew(); return; }
            }
            var others = net.Others.ToList();
            col.AddChild(UiTheme.Section(Loc.T("Who is here")));
            if (others.Count == 0) Text(Loc.T("Nobody else is here yet"));
            foreach (var o in others)
            {
                var h = UiTheme.HBox(8);
                bool ai = Agents.CrewFeature.IsAi(o.PlayerName);
                h.AddChild(UiTheme.Icon(ai ? "robot" : "people", 20));
                h.AddChild(UiTheme.Label(ai ? Loc.F("{0} (AI player)", o.PlayerName) : o.PlayerName, 17));
                col.AddChild(h);
            }
            if (net.Role != Net.NetRole.Host && own == null) return;
            if (alone) { Crew(); return; }
            col.AddChild(UiTheme.Section(Loc.T("Your village is open")));
            string at = own != null ? own.Address : net.JoinAddress;
            Address(col, Loc.F("Others join at {0}", at), at);
            if (own != null) { Press("close", Loc.T("Close to network"), () => own.AskOpen(false)); Crew(); return; }
            Press("close", Loc.T("Close to network"), () => { Agents.AgentGatewayFeature.Instance?.Close(); net.CloseToOthers(keep: Agents.CrewFeature.Instance?.Wanted == true); Open(); });
            Crew();

            // AI agents (docs/agents.md): open the gateway, or say where they join and close it
            var ag = Agents.AgentGatewayFeature.Instance;
            if (ag == null) return;
            col.AddChild(UiTheme.Section(Loc.T("AI agents")));
            if (!ag.Open)
            {
                Press("robot", Loc.T("Let AI agents join"), () =>
                {
                    var err = ag.OpenGateway();
                    if (err == null) DisplayServer.ClipboardSet(ag.ClaudeCommand());
                    GameWorld.Current.Toast(err ?? Loc.F("AI agents join at {0} (the command to add it is on the clipboard)", ag.Url));
                    Open();
                });
                return;
            }
            Address(col, Loc.F("AI agents join at {0}", ag.Url), ag.ClaudeCommand());
            var names = string.Join(", ", ag.Players.Select(p => p.Name));
            if (names.Length > 0) Text(Loc.F("Playing: {0}", names));
            Press("close", Loc.T("Send the AI agents home"), () => { ag.Close(); Open(); });
        }

        /// <summary>A line with a button that puts what one needs of it on the clipboard.</summary>
        static void Address(VBoxContainer col, string text, string copy)
        {
            var h = UiTheme.HBox(8);
            h.AddChild(UiTheme.IconButton("copy", Loc.T("Copy"), () => { DisplayServer.ClipboardSet(copy); GameWorld.Current?.Toast(Loc.T("Copied")); }, 32));
            h.AddChild(UiTheme.Label(text, 16));
            col.AddChild(h);
        }

        public void Close()
        {
            if (Visible) GameInput.Typing = false;
            Visible = false;
            GetTree().Paused = false;
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
        }
    }
}
