// The page of the AI players (F3, or the menu's Play together): whose Claude they think with over the top (signing in is Claude Code's
// own affair, in the browser: Crew/ClaudeCode.cs), who there is on the left with what each is at, and on the right the one picked: what they look like, who
// they are, what they think with, a word only they hear, and the button that calls them in or sends them home. Two sheets more: somebody new
// (the roster, or one of one's own making), and what goes for all of them. In somebody else's game it only says who of the players are AIs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hearthwick.Agents.Crew;
using Hearthwick.Core;
using Hearthwick.Net;
using Hearthwick.UI;
using static Hearthwick.UI.UiTheme;

namespace Hearthwick.Agents
{
    public sealed partial class CrewScreen : Control, IPage
    {
        const string New = "+", All = "*";
        const float Left = 300;
        // (as large as there is room for: with the interface drawn huge the window is some 1140 x 640 of its units)
        static float Right = 610, High = 468;
        public CrewFeature Feature;
        public string Selected { get; private set; }
        VBoxContainer claude, list, sheet;
        HBoxContainer foot;
        ScrollContainer sheetScroll;
        CrewPortraits portraits;
        string claudeSig, listSig, sheetSig, sheetOf, confirming, note;
        double refreshT;
        LineEdit whisper, nameEdit;
        TextEdit persona;
        Label said, pillText;
        // (what somebody of one's own is made of, till they are there)
        string newName = "", newPersona = "";

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            var dim = new ColorRect { Color = new Color(0.1f, 0.08f, 0.05f, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
            dim.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(dim);
            AddChild(portraits = new CrewPortraits { Name = "Portraits" });
            Visible = false;
        }

        Control frame;

        /// <summary>The frame of it, anew each time it opens (in the language now).</summary>
        void Frame()
        {
            frame?.QueueFree();
            var room = GetViewportRect().Size;
            Right = Mathf.Clamp(room.X - Left - 100, 380, 610);
            High = Mathf.Clamp(room.Y - 230, 240, 468);
            var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            center.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(frame = center);
            var col = VBox(10);
            center.AddChild(Panel(col, Box(Cream, Brown, 3, 18, 18, 8)));
            var head = HBox(10);
            head.AddChild(Icon("robot", 30));
            head.AddChild(Title(Loc.T("AI players"), 30));
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            head.AddChild(IconButton("close", Loc.T("Close"), () => Feature.Toggle(false)));
            col.AddChild(head);
            claude = VBox(6);
            col.AddChild(claude);
            var body = HBox(14);
            var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Left, High), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            list = VBox(6);
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            scroll.AddChild(list);
            body.AddChild(scroll);
            sheetScroll = new ScrollContainer { CustomMinimumSize = new Vector2(Right + 14, High - 28), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            sheet = VBox(10);
            sheet.CustomMinimumSize = new Vector2(Right, 0);
            sheetScroll.AddChild(sheet);
            body.AddChild(Panel(sheetScroll, Box(Color.FromHtml("#fffaf0"), UiTheme.Line, 2, 14, 14, 0)));
            col.AddChild(body);
            foot = HBox(16);
            foot.AddChild(Wrapped(Loc.T("They think with Claude, an AI by Anthropic, on your own account, and use it up as you do yourself. They stop when you close the game, and rest while nobody is playing."), Left + Right + 30, 13, Mute));
            col.AddChild(foot);
        }

        public void Open(string select = null)
        {
            Frame();
            confirming = note = null;
            claudeSig = listSig = sheetSig = sheetOf = null;
            Visible = true;
            if (select != null) Selected = Sheet(select);
            Refresh();
        }

        static string Sheet(string id) => id switch { "new" => New, "all" => All, _ => id };

        public void Close()
        {
            Keep();
            Visible = false;
            GetViewport().GuiReleaseFocus();
        }

        public void Select(string id)
        {
            id = Sheet(id);
            if (Selected == id) return;
            Keep();
            Selected = id;
            confirming = note = null;
            listSig = sheetSig = null;
            Refresh();
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;
            refreshT -= delta;
            if (refreshT <= 0) Refresh();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (!Visible || !e.IsPressed() || e.IsEcho() || !e.IsActionPressed(Names.Of(GameInput.Cancel))) return;
            if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) GetViewport().GuiReleaseFocus();
            else Feature.Toggle(false);
            GetViewport().SetInputAsHandled();
        }

        Crew.Crew Mine => NetFeature.Instance?.Role == NetRole.Guest ? null : Feature.Mine;
        List<CrewStand> stands = new();
        CrewStand Current => stands.FirstOrDefault(s => s.Seat.Name == Selected);

        /// <summary>What was typed and not handed over yet.</summary>
        void Keep()
        {
            if (Current is not { } c || persona == null || !IsInstanceValid(persona) || sheetOf != Selected) return;
            string text = persona.Text.Trim();
            if (text != c.Seat.Persona && text.Length > 0) Mine?.Edit(b => { if (b.Seat(c.Seat.Name) is { } s) s.Persona = text; });
        }

        void Refresh()
        {
            refreshT = 0.5;
            if (Mine is not { } crew) { Others(); return; }
            stands = crew.Stands();
            if (Selected != All && Selected != New && Current == null) Selected = stands.Count > 0 ? stands[0].Seat.Name : New;
            portraits.Keep(stands.Select(s => s.Seat.Name));

            var cc = crew.Claude;
            string cs = $"{cc.State}|{cc.Plan}|{cc.Trouble}|{crew.Elsewhere}|{crew.FileTrouble}|{crew.Used:0.00}|{crew.Spent:0.00}";
            if (cs != claudeSig) { claudeSig = cs; BuildClaude(crew); }
            string ls = string.Join("\n", stands.Select(s => $"{s.Seat.Name}|{Doing(s).Text}")) + "#" + Selected;
            if (ls != listSig) { listSig = ls; BuildList(); }
            // (the sheet is built anew only when something on it that one presses changes, never under somebody's typing: the rest is put into it)
            string ss = Selected == All ? "all" + crew.Revision : Selected == New ? "new" + string.Join(",", stands.Select(s => s.Seat.Name)) + note
                : $"{Current.Seat.Name}|{Current.Seat.On}|{Current.Seat.Model}|{Current.Seat.Language}|{cc.State}|{confirming}|{note}";
            if (ss != sheetSig)
            {
                bool same = sheetOf == Selected;
                int at = sheetScroll.ScrollVertical;
                string typed = same && whisper != null && IsInstanceValid(whisper) ? whisper.Text : "";
                sheetSig = ss;
                BuildSheet(crew, same);
                if (same) Callable.From(() => { if (IsInstanceValid(sheetScroll)) sheetScroll.ScrollVertical = at; }).CallDeferred();
                if (typed.Length > 0 && whisper != null) whisper.Text = typed;
            }
            if (Current is { } c && pillText != null && IsInstanceValid(pillText))
            {
                pillText.Text = Doing(c).Text;
                said.Text = Said(c);
            }
        }

        // ---------------------------------------------------------------- somebody else's game

        void Others()
        {
            var ais = NetFeature.Instance?.Others.Select(o => o.PlayerName).Where(CrewFeature.IsAi).OrderBy(n => n).ToList() ?? new();
            string sig = "guest" + string.Join(",", ais);
            if (sig == sheetSig) return;
            sheetSig = sig;
            Clear(claude); Clear(list); Clear(sheet);
            foot.Visible = claude.Visible = list.GetParent<Control>().Visible = false;
            sheetScroll.CustomMinimumSize = new Vector2(Right + 14, 110);
            sheet.AddChild(Wrapped(Loc.T("You are in somebody else's game: whoever hosts it chooses its AI players."), Right, 17));
            sheet.AddChild(Wrapped(ais.Count == 0 ? Loc.T("There are none here now.") : Loc.F("Of the others here these are AI players: {0}", string.Join(", ", ais)), Right, 17, Ink));
        }

        // ---------------------------------------------------------------- whose Claude

        void BuildClaude(Crew.Crew crew)
        {
            Clear(claude);
            var cc = crew.Claude;
            float wide = Left + Right + 20;
            void Strip(string icon, string text, string small, params Control[] with)
            {
                var h = HBox(12);
                h.AddChild(Icon(icon, 26));
                var v = VBox(0);
                v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                float w = wide - 60 - with.Sum(c => c.GetCombinedMinimumSize().X + 12);
                v.AddChild(Wrapped(text, w, 16, Ink));
                if (small != null) v.AddChild(Wrapped(small, w, 13));
                h.AddChild(v);
                foreach (var c in with) { c.SizeFlagsVertical = SizeFlags.ShrinkCenter; h.AddChild(c); }
                claude.AddChild(Panel(h, Box(CreamDark, UiTheme.Line, 1, 12, 10, 0)));
            }
            if (crew.Elsewhere) { Strip("lock", Loc.T("The AI players are in another game of yours that is open on this computer."), null); return; }
            switch (cc.State)
            {
                case ClaudeState.Looking:
                    Strip("search", Loc.T("Looking for Claude on this computer..."), null);
                    break;
                case ClaudeState.Missing:
                    Strip("link", Loc.T("They think with Claude Code, a program by Anthropic that is not on this computer yet."), Loc.T("Install it, then come back here to sign in."),
                        Button("globe", Loc.T("How to install it"), () => OS.ShellOpen(ClaudeCode.SetupPage), ButtonLook.Main, 16), Button("", Loc.T("Look again"), () => { _ = cc.Look(); }, ButtonLook.Plain, 16));
                    break;
                case ClaudeState.SignedOut:
                    Strip("lock", Loc.T("Sign in with your Claude account, and they can come."),
                        cc.Trouble ?? Loc.T("Your browser opens for it. The game never sees your password."),
                        Button("globe", Loc.T("Sign in"), () => { cc.SignIn(); refreshT = 0; }, ButtonLook.Main, 17),
                        Hinted(Button("", Loc.T("Pay by use"), () => { cc.SignIn(console: true); refreshT = 0; }, ButtonLook.Quiet, 14), Loc.T("With a Claude Console account instead of a plan: every step costs money.")));
                    break;
                case ClaudeState.SigningIn:
                    Strip("globe", Loc.T("Your browser is open: sign in there, and come back."), Loc.F("No browser? Type this in a terminal: {0}", ClaudeCode.LoginCommand),
                        Button("close", Loc.T("Cancel"), () => { cc.Cancel(); refreshT = 0; }, ButtonLook.Plain, 16));
                    break;
                case ClaudeState.SignedIn:
                    string what = cc.PayPerUse
                        ? Loc.F("Signed in to Claude, paid by use: {0} since you started the game", Money(crew.Spent))
                        : Loc.F("Signed in to Claude with your {0} plan", CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cc.Plan.Replace('_', ' ')));
                    Strip("check", what, crew.Used is { } u && !cc.PayPerUse ? Loc.F("{0}% of it is used up at the moment, by them and by you", (u * 100).ToString("0")) : null,
                        Hinted(Button("", Loc.T("Another account"), () => { cc.SignIn(); refreshT = 0; }, ButtonLook.Quiet, 14), Loc.T("Sign in with another Claude account (for everything that uses Claude Code on this computer)")));
                    break;
            }
            if (crew.FileTrouble != null) claude.AddChild(Wrapped($"{crew.File}: {crew.FileTrouble}", wide, 13, Accent));
        }

        static Button Hinted(Button b, string hint) { b.TooltipText = hint; return b; }
        static T Pale<T>(T field) where T : Control { field.AddThemeColorOverride("font_placeholder_color", Mute); return field; }
        static string Money(double usd) => "$" + usd.ToString("0.00", CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- who there is

        (string Text, string Back, string Ink) Doing(CrewStand s)
        {
            const string green = "#3f7a33", greenB = "#e3f1dc", amber = "#9a5a12", amberB = "#fbe6c4", grey = "#7a5a40", greyB = "#efe5d6", blue = "#3d6488", blueB = "#dfe9f3";
            string at = s.Until?.ToString("HH:mm");
            return s.Mood switch
            {
                CrewMood.Playing => (Loc.T("In the valley"), greenB, green),
                CrewMood.Coming => (Loc.T("On the way..."), blueB, blue),
                CrewMood.Going => (Loc.T("Saying goodbye..."), blueB, blue),
                CrewMood.Resting when s.Why == "budget" => (Loc.T("Resting: the budget is spent"), amberB, amber),
                CrewMood.Resting => (Loc.F("Resting until {0}: the plan is used up", s.Until is { } u && u.Date != DateTime.Today ? u.ToString("d/M HH:mm", CultureInfo.InvariantCulture) : at), amberB, amber),
                CrewMood.Trouble => (Loc.F("Something is wrong: again at {0}", at), amberB, amber),
                _ when s.Seat.On && Mine?.Claude.State != ClaudeState.SignedIn => (Loc.T("Waiting for Claude"), amberB, amber),
                _ when s.Seat.On => (Loc.T("Comes along"), blueB, blue),
                _ => (Loc.T("At home"), greyB, grey),
            };
        }

        Control Pill(CrewStand s, int size, out Label text)
        {
            var (t, back, ink) = Doing(s);
            text = Label(t, size, Color.FromHtml(ink));
            text.AddThemeFontOverride("font", Bold);
            text.ClipText = false;
            var box = Box(Color.FromHtml(back), Color.FromHtml(back), 0, 10, 8, 0);
            box.ContentMarginTop = box.ContentMarginBottom = 2;
            var pill = Panel(text, box);
            pill.MouseFilter = text.MouseFilter = MouseFilterEnum.Ignore;
            pill.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            return pill;
        }

        Control Row(string id, Control picture, string name, Control under)
        {
            bool on = id == Selected;
            var h = HBox(10);
            h.MouseFilter = MouseFilterEnum.Ignore;
            h.AddChild(picture);
            var v = VBox(3);
            v.MouseFilter = MouseFilterEnum.Ignore;
            v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            v.AddChild(Title(name, 17));
            if (under != null) v.AddChild(under);
            h.AddChild(v);
            var row = Panel(h, Box(on ? HoneyLight : new Color(0, 0, 0, 0), on ? Brown : new Color(0, 0, 0, 0), 2, 12, 7, 0)).Called(name);
            row.MouseFilter = MouseFilterEnum.Stop;
            row.MouseDefaultCursorShape = CursorShape.PointingHand;
            row.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Select(id); };
            return row;
        }

        void BuildList()
        {
            Clear(list);
            foreach (var s in stands)
                list.AddChild(Row(s.Seat.Name, Framed(portraits.Of(s.Seat.Name, Feature.LookOf(s.Seat.Name)), 54), s.Seat.Name, Pill(s, 12, out _)));
            if (stands.Count > 0) list.AddChild(Rule());
            list.AddChild(Row(New, Icon("plus", 26), Loc.T("Somebody new"), null));
            if (stands.Count > 0) list.AddChild(Row(All, Icon("people", 26), Loc.T("For all of them"), null));
        }

        // ---------------------------------------------------------------- the sheet on the right

        void BuildSheet(Crew.Crew crew, bool same)
        {
            string typing = same && persona != null && IsInstanceValid(persona) ? persona.Text : null;
            Clear(sheet);
            persona = null; whisper = nameEdit = null; pillText = said = null;
            sheetOf = Selected;
            if (Selected == New) BuildNew(crew);
            else if (Selected == All) BuildAll(crew);
            else BuildOne(crew, Current, typing);
            if (note != null) sheet.AddChild(Wrapped(Loc.T(note), Right, 14, Accent));
            sheetScroll.ScrollVertical = 0;
        }

        static string Said(CrewStand s) =>
            s.Mood == CrewMood.Trouble && s.Why != null ? s.Why : string.IsNullOrEmpty(s.Said) ? "" : "“" + (s.Said.Length > 230 ? s.Said[..230] + "…" : s.Said) + "”";

        TextEdit Character(string text, float high)
        {
            var t = new TextEdit { Text = text, WrapMode = TextEdit.LineWrappingMode.Boundary, CustomMinimumSize = new Vector2(Right, high), ScrollFitContentHeight = false };
            t.AddThemeColorOverride("font_color", Ink);
            Pale(t).AddThemeColorOverride("caret_color", Ink);
            t.AddThemeFontSizeOverride("font_size", 15);
            t.AddThemeStyleboxOverride("normal", Box(Colors.White, Edge, 2, 8, 8, 0));
            t.AddThemeStyleboxOverride("focus", Box(Colors.White, Accent, 2, 8, 8, 0));
            t.TextChanged += () =>
            {
                if (t.Text.Length <= CrewBook.MaxPersona) return;
                int l = t.GetCaretLine(), c = t.GetCaretColumn();
                t.Text = t.Text[..CrewBook.MaxPersona];
                t.SetCaretLine(l); t.SetCaretColumn(c);
            };
            return t;
        }

        void BuildOne(Crew.Crew crew, CrewStand s, string typing)
        {
            string name = s.Seat.Name;
            var top = HBox(16);
            var pic = VBox(6);
            pic.AddChild(Framed(portraits.Of(name, Feature.LookOf(name)), 150));
            pic.AddChild(Button("brush", Loc.T("Change their look"), () => Feature.DressUp(name), ButtonLook.Plain, 14));
            top.AddChild(pic);
            var v = VBox(8);
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            float w = Right - 190;
            if (Feature.Known(name)) v.AddChild(Title(name, 26));
            else
            {
                nameEdit = new LineEdit { Text = name, MaxLength = CrewBook.MaxName, CustomMinimumSize = new Vector2(w, 40), TooltipText = Loc.T("Type a new name and press Enter") };
                nameEdit.AddThemeFontSizeOverride("font_size", 22);
                void Done(string t)
                {
                    if (t.Trim() == name) return;
                    note = Feature.Rename(name, t);
                    if (note == null) Selected = CrewBook.CleanName(t);
                    listSig = sheetSig = null; refreshT = 0;
                }
                nameEdit.TextSubmitted += Done;
                v.AddChild(nameEdit);
            }
            v.AddChild(Pill(s, 14, out pillText));
            if (s.Seat.On) v.AddChild(Button("home", Loc.T("Send them home"), () => { Keep(); note = Feature.Call(name, false); refreshT = 0; }, ButtonLook.Plain, 17, new Vector2(220, 42)));
            else
            {
                bool can = crew.Claude.State == ClaudeState.SignedIn && !crew.Elsewhere;
                var b = Button("play", Loc.T("Let them come"), () => { Keep(); note = Feature.Call(name, true); refreshT = 0; }, can ? ButtonLook.Main : ButtonLook.Plain, 18, new Vector2(220, 44));
                b.Disabled = !can;
                b.TooltipText = can ? "" : Loc.T("Sign in to Claude first (at the top)");
                v.AddChild(b);
                if (Tight(crew) is { } tight) v.AddChild(Wrapped(tight, w, 12, Accent));
            }
            foreach (var b in v.GetChildren().OfType<Button>()) b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            said = Wrapped(Said(s), w, 14);
            said.AddThemeFontOverride("font", Italic);
            said.MaxLinesVisible = 5;
            v.AddChild(said);
            top.AddChild(v);
            sheet.AddChild(top);

            sheet.AddChild(Section(Loc.F("Who they are: {0} is...", name)));
            persona = Character(typing ?? s.Seat.Persona, 104);
            persona.FocusExited += Keep;
            sheet.AddChild(persona);

            sheet.AddChild(Section(Loc.T("What they think with")));
            Models(sheet, s.Seat.Model, m => { Keep(); crew.Edit(b => { if (b.Seat(name) is { } x) x.Model = m; }); refreshT = 0; });

            sheet.AddChild(Section(Loc.T("What they speak")));
            Speech(sheet, s.Seat.Language, Loc.T("As the others"), l => { Keep(); Feature.SetLanguage(name, l); refreshT = 0.2; });

            sheet.AddChild(Section(Loc.T("Whisper something to them")));
            var row = HBox(8);
            whisper = Pale(new LineEdit { MaxLength = 400, PlaceholderText = Loc.T("Only they hear it, and they do not know whose voice it is"), CustomMinimumSize = new Vector2(0, 38), SizeFlagsHorizontal = SizeFlags.ExpandFill });
            void Speak()
            {
                if (string.IsNullOrWhiteSpace(whisper.Text)) return;
                crew.Whisper(name, whisper.Text);
                whisper.Text = "";
                GameWorld.Current?.Toast(s.Mood == CrewMood.Playing ? Loc.F("{0} will hear it in a moment", name) : Loc.F("{0} will hear it when they come", name));
            }
            whisper.TextSubmitted += _ => Speak();
            row.AddChild(whisper);
            row.AddChild(Button("chat", Loc.T("Whisper"), Speak, ButtonLook.Plain, 15));
            sheet.AddChild(row);

            bool sure = confirming == name;
            var rid = Button("trash", sure ? Loc.T("Yes, take them off the list") : Loc.T("Take them off the list"), () =>
            {
                if (!sure) { confirming = name; refreshT = 0; return; }
                confirming = null;
                persona = null;
                crew.Edit(b => b.Seats.RemoveAll(x => x.Name == name));
                Selected = null;
                refreshT = 0;
            }, sure ? ButtonLook.Danger : ButtonLook.Quiet, 14);
            rid.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            sheet.AddChild(rid);
            if (sure) sheet.AddChild(Wrapped(Loc.T("What they have and what they wrote down is kept: whoever you add by the same name is them again."), Right, 13));
        }

        static void Models(Container into, string now, Action<string> pick)
        {
            var all = new List<(string Id, string Name, string Hint)>
            {
                ("sonnet", "Sonnet", Loc.T("Clever and lively. A good choice for most.")),
                ("opus", "Opus", Loc.T("The cleverest. Uses up your plan a good deal faster.")),
                ("haiku", "Haiku", Loc.T("Lasts longest, but forgets and muddles more.")),
            };
            if (all.All(m => m.Id != now)) all.Add((now, now, ""));
            into.AddChild(Choices(16, all.Select(m => (m.Name, m.Id == now, (Action)(() => pick(m.Id)))).ToArray()));
            into.AddChild(Wrapped(all.First(m => m.Id == now).Hint, Right, 13));
        }

        /// <summary>The languages to choose from, and a field for any other. first: what goes when none is chosen.</summary>
        static void Speech(Container into, string now, string first, Action<string> pick)
        {
            bool listed = now.Length == 0 || CrewText.Languages.Any(l => l.Id == now);
            var all = new List<(string, bool, Action)> { (first, now.Length == 0, () => pick("")) };
            all.AddRange(CrewText.Languages.Select(l => (l.Name, l.Id == now, (Action)(() => pick(l.Id)))));
            // (they go on in a second row where there is no room: a row of them all is wider than the sheet with the interface drawn huge)
            var row = new HFlowContainer { CustomMinimumSize = new Vector2(Right, 0) };
            row.AddThemeConstantOverride("h_separation", 4);
            row.AddThemeConstantOverride("v_separation", 4);
            foreach (var (text, on, go) in all)
            {
                var b = Button(text, go, 15);
                Look(b, on ? ButtonLook.On : ButtonLook.Plain, 9, 9);
                b.ClipText = false;
                row.AddChild(b);
            }
            into.AddChild(row);
            var other = Pale(new LineEdit { Text = listed ? "" : now, MaxLength = CrewBook.MaxLanguage, PlaceholderText = Loc.T("Another language: type it here"), CustomMinimumSize = new Vector2(300, 36), SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
            // (a click elsewhere ends the typing too: what was clicked must still be there when the button comes up, so the sheet waits a moment)
            void Done() { string t = other.Text.Trim(); if (t != (listed ? "" : now) && (t.Length > 0 || !listed)) pick(t); }
            other.TextSubmitted += _ => Done();
            other.FocusExited += Done;
            into.AddChild(other);
        }

        /// <summary>A word of warning where the computer's memory will not do for one more, or null.</summary>
        static string Tight(Crew.Crew crew)
        {
            double free = FreeGb(), takes = crew.Book.Seats.Count(x => x.On) % new GatewayOptions().PerProgram == 0 ? CrewFeature.FirstGb : CrewFeature.NextGb;
            return free < 0 || free > takes + 1.5 ? null
                : Loc.F("One more takes about {0} GB of memory, and this computer has {1} GB left: it may get slow.", Gb(takes), Gb(free));
        }

        static string Gb(double gb) => gb.ToString("0.#", CultureInfo.CurrentCulture);

        /// <summary>The memory nobody uses, in GB, or -1 where that cannot be told (Godot's "available" leaves out what the system only keeps
        /// files in, on Linux and macOS nearly all there is).</summary>
        static double FreeGb()
        {
            try
            {
                if (OperatingSystem.IsLinux())
                    return System.IO.File.ReadLines("/proc/meminfo").FirstOrDefault(l => l.StartsWith("MemAvailable:")) is { } l ? double.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024 / 1e9 : -1;
                if (OperatingSystem.IsWindows()) return OS.GetMemoryInfo().TryGetValue("available", out var a) ? a.AsDouble() / 1e9 : -1;
            }
            catch (Exception) { }
            return -1;
        }

        void BuildNew(Crew.Crew crew)
        {
            sheet.AddChild(Title(Loc.T("Who is to come and live in the valley?"), 20));
            sheet.AddChild(Wrapped(Loc.F("They walk about, build, fish, trade and talk in the chat like any player. For them the game runs once more, without a window: that takes about {0} GB of memory for the first of them, and {1} GB for each of the next three.", Gb(CrewFeature.FirstGb), Gb(CrewFeature.NextGb)), Right, 14));
            var left = CrewText.Roster.Where(r => crew.Book.Seat(r.Name) == null).ToList();
            if (left.Count > 0)
            {
                sheet.AddChild(Section(Loc.T("They would like to")));
                var grid = new GridContainer { Columns = 2 };
                grid.AddThemeConstantOverride("h_separation", 8);
                grid.AddThemeConstantOverride("v_separation", 8);
                foreach (var (n, p) in left)
                {
                    string id = n, who = p;
                    var b = new Button { CustomMinimumSize = new Vector2((Right - 8) / 2, 62), FocusMode = FocusModeEnum.None }.Called(n);
                    Look(b, ButtonLook.Plain, 12, 8);
                    b.Pressed += () => Added(id, Loc.T(who));
                    var v = VBox(0);
                    v.MouseFilter = MouseFilterEnum.Ignore;
                    v.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 7);
                    v.AddChild(Title(n, 16));
                    v.AddChild(Wrapped(Loc.T(Short(n)), (Right - 8) / 2 - 20, 12));
                    b.AddChild(v);
                    grid.AddChild(b);
                }
                sheet.AddChild(grid);
            }
            sheet.AddChild(Section(Loc.T("Or make somebody up")));
            var name = Pale(new LineEdit { Text = newName, MaxLength = CrewBook.MaxName, PlaceholderText = Loc.T("Their name"), CustomMinimumSize = new Vector2(260, 38), SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
            name.TextChanged += t => newName = t;
            sheet.AddChild(name);
            var who2 = Character(newPersona, 84);
            who2.PlaceholderText = Loc.T("Who they are: what they love, how they talk, what they came for. \"A baker who is afraid of goats and tells everybody about it.\"");
            who2.TextChanged += () => newPersona = who2.Text;
            sheet.AddChild(who2);
            var add = Button("plus", Loc.T("Add them"), () => Added(newName, newPersona.Trim().Length > 0 ? newPersona.Trim() : null), ButtonLook.Plain, 17);
            add.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            sheet.AddChild(add);
        }

        void Added(string name, string who)
        {
            note = Feature.Add(name, who);
            if (note == null)
            {
                Selected = CrewBook.CleanName(name);
                newName = newPersona = "";
            }
            listSig = sheetSig = null;
            refreshT = 0;
        }

        /// <summary>A roster's character in a few words.</summary>
        static string Short(string name) => name switch
        {
            "Larkspur" => Loc.N("A wanderer, curious what lies beyond"),
            "Yarrow" => Loc.N("An angler who knows every creature"),
            "Teasel" => Loc.N("A builder, proud of the finest house around"),
            "Briony" => Loc.N("Warm and sociable, with a dog and a guitar"),
            "Hawthorn" => Loc.N("Raised on a farm, fond of every animal"),
            "Saffron" => Loc.N("A mountaineer, at home above the trees"),
            "Corin" => Loc.N("A traveller who wants to know everybody"),
            "Mabry" => Loc.N("Curious and daring, off to the caves"),
            _ => "",
        };

        void BuildAll(Crew.Crew crew)
        {
            var b = crew.Book;
            sheet.AddChild(Title(Loc.T("For all of them"), 20));
            void Set(string name, string hint, params (string Text, bool On, Action<CrewBook> Pick)[] choices)
            {
                var v = VBox(3);
                v.AddChild(Section(name));
                v.AddChild(Choices(16, choices.Select(c => (c.Text, c.On, (Action)(() => { crew.Edit(c.Pick); refreshT = 0; }))).ToArray()));
                v.AddChild(Wrapped(hint, Right, 13));
                sheet.AddChild(v);
            }
            Set(Loc.T("When you play"), Loc.T("Whether who is in now is there again the next time you start."),
                (Loc.T("They come by themselves"), b.Auto, x => x.Auto = true), (Loc.T("You call them"), !b.Auto, x => x.Auto = false));
            var speech = VBox(3);
            speech.AddChild(Section(Loc.T("What they speak")));
            Speech(speech, b.Language, Loc.T("As the game"), l => { Feature.SetLanguage(null, l); refreshT = 0.2; });
            speech.AddChild(Wrapped(Loc.T("Who is in the valley already changes over in a moment. Whoever speaks another language to them is answered in theirs."), Right, 13));
            sheet.AddChild(speech);
            string line = Loc.T("Good morning! Shall we go fishing by the lake?");
            var lengths = new List<int> { 0, 60, 100, 150, 250 };
            if (!lengths.Contains(b.SayMax)) lengths.Add(b.SayMax);
            Set(Loc.T("The most they say at a time"), Loc.F("In characters, for one line of the chat. \"{0}\" is {1}.", line, line.Length),
                lengths.Select(n => (n == 0 ? Loc.T("No limit") : n.ToString(CultureInfo.InvariantCulture), b.SayMax == n, (Action<CrewBook>)(x => x.SayMax = n))).ToArray());
            if (crew.Claude.PayPerUse)
                Set(Loc.T("The most they may cost"), Loc.T("In dollars, each time you play. Then they rest."),
                    new[] { 2.0, 5, 10, 25 }.Select(d => ("$" + d, Math.Abs(b.Budget - d) < 0.01, (Action<CrewBook>)(x => x.Budget = d))).ToArray());
            else
                Set(Loc.T("Rest once your plan is used for"), Loc.T("Of its five hours or its week, whichever is fuller. The rest stays for you."),
                    new[] { 0.5, 0.65, 0.8, 0.95 }.Select(d => ($"{d * 100:0}%", Math.Abs(b.Cap - d) < 0.01, (Action<CrewBook>)(x => x.Cap = d))).ToArray());
            string me = GameWorld.Current?.Player.Appearance.Name ?? "";
            bool knows = b.Knows.Contains(me);
            Set(Loc.T("When you ask whether they are an AI"), Loc.T("Anybody else who asks in earnest is always told."),
                (Loc.T("They say so"), !knows, x => x.Knows.RemoveAll(k => k == me)), (Loc.T("They stay in their role"), knows, x => { if (!x.Knows.Contains(me)) x.Knows.Add(me); }));
            sheet.AddChild(Section(Loc.T("Something they should all know")));
            var brief = Pale(new LineEdit { Text = b.Brief, MaxLength = 300, PlaceholderText = Loc.T("\"We are building a harbour together by the lake.\""), CustomMinimumSize = new Vector2(Right, 38) });
            void Done() { if (brief.Text.Trim() != b.Brief) crew.Edit(x => x.Brief = brief.Text.Trim()); }
            brief.TextSubmitted += _ => Done();
            brief.FocusExited += Done;
            sheet.AddChild(brief);
            sheet.AddChild(Wrapped(Loc.T("Who is in the valley already hears of this the next time they come."), Right, 13));
        }
    }
}
