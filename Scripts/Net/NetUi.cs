// The multiplayer screens: the join panel (the title screen's "Join a game": the games found on the network, LanDiscovery,
// and an address to type) and the chat (Enter while playing with others: a line to type in, and the last lines said,
// bottom left). NetFeature adds them once the UI exists.
using System;
using System.Text.RegularExpressions;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Net
{
    /// <summary>What the server and the connection say (Net/Shared, engine-free, sends English) as this game shows it: the
    /// fixed messages through Loc, the ones with a name or an address in them recognised and filled into a template.</summary>
    public static class NetText
    {
        static readonly (Regex, string)[] Patterns =
        {
            (new Regex(@"^(.+) joined$"), Loc.N("{0} joined")),
            (new Regex(@"^(.+) left$"), Loc.N("{0} left")),
            (new Regex(@"^Joined (.+)$"), Loc.N("Joined {0}")),
            (new Regex(@"^Others can join at (.+)$"), Loc.N("Others can join at {0}")),
            (new Regex(@"^Connecting to (.+)\.\.\.$"), Loc.N("Connecting to {0}...")),
            (new Regex(@"^No game answered at (.+)$"), Loc.N("No game answered at {0}")),
            (new Regex(@"^Can't connect to (\S+) \((.+)\)$"), Loc.N("Can't connect to {0} ({1})")),
            (new Regex(@"^Can't connect to (\S+)$"), Loc.N("Can't connect to {0}")),
            (new Regex(@"^Can't reach (.+)$"), Loc.N("Can't reach {0}")),
            (new Regex(@"^Unknown address (.+)$"), Loc.N("Unknown address {0}")),
            (new Regex(@"^Could not open the game: (.+)$"), Loc.N("Could not open the game: {0}")),
            (new Regex(@"^The host runs another version of Hearthwick \(protocol (\d+), yours (\d+)\)$"), Loc.N("The host runs another version of Hearthwick (protocol {0}, yours {1})")),
            (new Regex(@"^The host plays world (-?\d+): start Hearthwick with --world-seed=-?\d+ to join$"), Loc.N("The host plays world {0}: start Hearthwick with --world-seed={0} to join")),
        };

        // what Net/Shared says without a name in it (kept there in English; listed here for tools/lang_check.py)
        static readonly string[] Fixed =
        {
            Loc.N("Lost the connection to the host"), Loc.N("The host closed the game"), Loc.N("The host refused the connection"),
            Loc.N("Could not open a network socket"), Loc.N("The game is full"),
        };

        public static string Shown(string english)
        {
            if (string.IsNullOrEmpty(english) || Loc.English) return english;
            if (Loc.Has(english)) return Loc.T(english);
            foreach (var (re, template) in Patterns)
            {
                var m = re.Match(english);
                if (!m.Success) continue;
                var args = new object[m.Groups.Count - 1];
                for (int i = 0; i < args.Length; i++) args[i] = m.Groups[i + 1].Value;
                return Loc.F(template, args);
            }
            return english;
        }
    }

    public sealed partial class JoinPanel : Control
    {
        LineEdit address;
        Label status, searching, title, near, hint;
        Button join, back;
        VBoxContainer found;
        LanDiscovery lan;
        string shown = "";
        double looked;
        static string LastPath => ProjectSettings.GlobalizePath("user://net_last_join.txt");

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var col = UiTheme.VBox(12);
            col.CustomMinimumSize = new Vector2(440, 0);
            var t = title = UiTheme.Label("Join a game", 34);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(t);
            near = UiTheme.Label("On your network", 20, UiTheme.Brown);
            near.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(near);
            found = UiTheme.VBox(6);
            col.AddChild(found);
            searching = UiTheme.Label("Looking for games...", 16, UiTheme.Ink);
            searching.HorizontalAlignment = HorizontalAlignment.Center;
            searching.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(searching);
            hint = UiTheme.Label("Or type the address the host sees in their pause menu\n(Open to network):", 16, UiTheme.Ink);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            col.AddChild(hint);
            address = new LineEdit { PlaceholderText = "192.168.1.20", CustomMinimumSize = new Vector2(0, 44) };
            address.AddThemeFontSizeOverride("font_size", 22);
            address.TextSubmitted += _ => Go();
            col.AddChild(address);
            status = UiTheme.Label("", 16, UiTheme.Accent);
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(status);
            var row = UiTheme.HBox(12);
            row.Alignment = BoxContainer.AlignmentMode.Center;
            join = UiTheme.Button("link", "Join", Go, UiTheme.ButtonLook.Main, 20, new Vector2(180, 48));
            row.AddChild(join);
            row.AddChild(back = UiTheme.Button("left", "Back", Back, UiTheme.ButtonLook.Plain, 20, new Vector2(180, 48)));
            col.AddChild(row);
            var panel = UiTheme.Panel(col, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8));
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            center.AddChild(panel);
            AddChild(center);
            Visible = false;
        }

        public void Open()
        {
            try { if (System.IO.File.Exists(LastPath)) address.Text = System.IO.File.ReadAllText(LastPath).Trim(); }
            catch (Exception) { }
            status.Text = "";
            Relabel();
            Visible = true;
            lan?.Dispose();
            lan = new LanDiscovery();
            if (address.Text.Length > 0) { var (h, pt) = NetFeature.ParseAddress(address.Text); lan.Also(h, pt); }
            looked = 0;
            shown = null;
            Refresh();
            UiRoot.Instance?.Title.Close();
            address.GrabFocus();
            address.CaretColumn = address.Text.Length;
        }

        /// <summary>The panel's texts in the language now (it may have changed on the title screen since it was made).</summary>
        void Relabel()
        {
            title.Text = Loc.T("Join a game");
            near.Text = Loc.T("On your network");
            hint.Text = Loc.T("Or type the address the host sees in their pause menu\n(Open to network):");
            join.Text = Loc.T("Join");
            back.Text = Loc.T("Back");
        }

        public void Close()
        {
            Visible = false;
            lan?.Dispose();
            lan = null;
        }

        public override void _ExitTree() { lan?.Dispose(); lan = null; }

        /// <summary>The games found, a row each (rebuilt only when what is found changes).</summary>
        void Refresh()
        {
            var games = lan?.Games ?? new System.Collections.Generic.List<LanGame>();
            string key = string.Join("|", System.Linq.Enumerable.Select(games, g => $"{g.Join}/{g.Name}/{g.Players}/{g.Seed}/{g.Protocol}"));
            if (key == shown) return;
            shown = key;
            foreach (var c in found.GetChildren()) c.QueueFree();
            foreach (var g in games)
            {
                var row = UiTheme.HBox(10);
                var info = UiTheme.VBox(0);
                info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                info.AddChild(UiTheme.Label(g.Name, 20, UiTheme.Ink));
                string what = (g.Dedicated ? Loc.F("{0} of {1} playing, server", g.Players, g.Max) : Loc.F("{0} of {1} playing", g.Players, g.Max)) + " · " + g.Join;
                if (!g.Compatible) what += " · " + Loc.T("another version of Hearthwick");
                else if (g.Seed != World.WorldLayout.Seed) what += " · " + Loc.F("world {0}", g.Seed);
                info.AddChild(UiTheme.Label(what, 14, g.Compatible ? UiTheme.Brown : UiTheme.Accent));
                row.AddChild(info);
                var b = UiTheme.Button("play", Loc.T("Join"), () => Go(g.Join), UiTheme.ButtonLook.Plain, 17, new Vector2(100, 40));
                b.Disabled = !g.Compatible;
                row.AddChild(b);
                found.AddChild(row);
            }
        }

        void Go() => Go(address.Text.Trim());

        void Go(string a)
        {
            var net = NetFeature.Instance;
            if (net == null || net.Connecting) return;
            try { System.IO.File.WriteAllText(LastPath, a); } catch (Exception) { }
            var look = Main.SavedLook() ?? Characters.Appearance.Random(new Random());
            Main.Instance.Join(a, look);
        }

        void Back()
        {
            Close();
            Main.Instance.ShowTitle();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            var net = NetFeature.Instance;
            if (net == null) return;
            if (net.Online) { Close(); return; }
            looked += delta;
            lan?.Poll(delta);
            Refresh();
            int n = found.GetChildCount();
            searching.Visible = n == 0;
            searching.Text = lan == null || !lan.Started ? Loc.T("Can't look on the network") : looked < 3 ? Loc.T("Looking for games...") : Loc.T("No games found on your network yet");
            status.Text = NetText.Shown(net.Status) ?? "";
            status.AddThemeColorOverride("font_color", net.Connecting ? UiTheme.Ink : UiTheme.Accent);
            join.Disabled = net.Connecting;
        }

        public override void _Input(InputEvent e)
        {
            if (Visible && e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { Back(); GetViewport().SetInputAsHandled(); }
        }
    }

    public sealed partial class ChatBox : Control
    {
        VBoxContainer lines;
        LineEdit input;
        PanelContainer inputPanel;
        public bool IsOpen => inputPanel.Visible;
        ulong closedFrame;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            var col = UiTheme.VBox(4);
            col.SetAnchorsPreset(LayoutPreset.BottomLeft);
            col.GrowVertical = GrowDirection.Begin;
            col.Position = new Vector2(18, -250);
            col.CustomMinimumSize = new Vector2(460, 0);
            col.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(col);
            lines = UiTheme.VBox(2);
            lines.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(lines);
            input = new LineEdit { PlaceholderText = "Say something (Enter sends, Esc closes)", CustomMinimumSize = new Vector2(440, 38), MaxLength = 200 };
            input.AddThemeFontSizeOverride("font_size", 18);
            input.TextSubmitted += Submit;
            input.GuiInput += e =>
            {
                if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { Close(); input.AcceptEvent(); }
            };
            inputPanel = UiTheme.Panel(input, UiTheme.Box(new Color(UiTheme.Cream, 0.95f), UiTheme.Brown, 2, 10, 6, 3));
            inputPanel.Visible = false;
            col.AddChild(inputPanel);
        }

        /// <summary>Opens the line to type in (not in the same frame the last line was sent: that Enter is not a new one).</summary>
        public void Open()
        {
            if (IsOpen || Engine.GetProcessFrames() == closedFrame) return;
            inputPanel.Visible = true;
            input.PlaceholderText = Loc.T("Say something (Enter sends, Esc closes)");
            input.Text = "";
            input.GrabFocus();
            GameInput.Typing = true;
            GameInput.SetPointerLock(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            inputPanel.Visible = false;
            input.ReleaseFocus();
            GameInput.Typing = false;
            closedFrame = Engine.GetProcessFrames();
            var w = GameWorld.Current;
            if (w != null && w.Mode == GameMode.Play) GameInput.SetPointerLock(w.Cam.MouseLook);
        }

        void Submit(string text)
        {
            NetFeature.Instance?.Say(text);
            Close();
        }

        public void Clear()
        {
            Close();
            foreach (var c in lines.GetChildren()) { lines.RemoveChild(c); c.QueueFree(); }
        }

        /// <summary>A line said (name: null for news from the server). It fades after a while.</summary>
        public void Add(string name, string text)
        {
            // (news from the server comes in English: shown in this game's language)
            var l = UiTheme.Label(name == null ? NetText.Shown(text) : $"{name}: {text}", 17, name == null ? new Color("#ffe9b8") : Colors.White, outline: true);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.CustomMinimumSize = new Vector2(440, 0);
            l.MouseFilter = MouseFilterEnum.Ignore;
            lines.AddChild(l);
            var tw = CreateTween();
            tw.TweenInterval(12.0);
            tw.TweenProperty(l, "modulate:a", 0.0, 1.5);
            tw.TweenCallback(Callable.From(() => { if (IsInstanceValid(l)) l.QueueFree(); }));
            while (lines.GetChildCount() > 7) { var old = lines.GetChild(0); lines.RemoveChild(old); old.QueueFree(); }
        }
    }
}
