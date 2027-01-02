// Play streamed, the screen of it (PlayStreamed.cs says when; the line to the server is Shared/PlayConnection.cs). It shows the pictures that come
// and sends the keys and the mouse; there is no world behind it (or one's own, in a game without a window beside this one: OwnWorld.cs. It is started once
// the server has room, and at the end it is waited for while it saves). What it does by itself, so that it answers at once:
//   * the pointer: this computer's own, in the shape the game says; locked when the game looks about with the mouse;
//   * typing: while a text field of the game has the keyboard a field of ours lies over it, and what is in it goes there whole;
//   * its own menu (F10, or the tab at the top while the game's menu is open): how fine the picture is, how loud, how the connection does,
//     stopping. Everything else on the screen is the game's.
// F12 keeps a picture here, F11 is full screen. Before the pictures come, when the line breaks and at the end there is a card saying so.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Stream
{
    /// <summary>How fine the picture is: the most lines it has (0: as many as the window), and how much may come over the line for it.</summary>
    public sealed record PlayQuality(string Id, string Name, int Lines, int Kbps)
    {
        public static readonly PlayQuality[] All =
        {
            new("best", Loc.N("Sharpest"), 0, 30000), new("good", Loc.N("Sharp"), 1080, 20000), new("light", Loc.N("Lighter"), 900, 10000), new("least", Loc.N("Slow network"), 720, 5000),
        };
        public static PlayQuality Chosen => Array.Find(All, q => q.Id == PlayStreamed.Get("quality", "good")) ?? All[1];
    }

    public sealed partial class PlayScreen : CanvasLayer
    {
        readonly string address;
        PlayConnection line;
        OwnFiles own;
        /// <summary>One's own world, when that is what one plays in; null: the server's.</summary>
        OwnWorldProcess world;
        /// <summary>Why there is nothing to play in any more: the world here could not begin, or ended.</summary>
        string worldWhy;
        Picture shown;
        PlayState was = (PlayState)(-1);

        Control root;
        TextureRect view;
        ShaderMaterial material;
        readonly ImageTexture[] planes = new ImageTexture[3];
        AudioStreamPlayer speaker;
        AudioStreamGeneratorPlayback sound;
        LineEdit field;
        PanelContainer card, menu;
        VBoxContainer cardCol, menuCol;
        Button tab;
        Label stats, cardNote;

        public PlayScreen(string address) { this.address = address; }
        public PlayScreen() : this("") { }

        string Server => PlayStreamed.ServerName is { Length: > 0 } n && PlayStreamed.Get("address", "") == address ? n : address;

        public override void _Ready()
        {
            root = new Control { Name = "Play", Theme = UiTheme.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
            root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            AddChild(root);
            var back = new ColorRect { Color = Color.FromHtml("#2b1b11"), MouseFilter = Control.MouseFilterEnum.Ignore };
            back.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            root.AddChild(back);
            material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/play_stream.gdshader") };
            view = new TextureRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Visible = false };
            root.AddChild(view);

            field = new LineEdit { Visible = false, ContextMenuEnabled = false };
            field.TextChanged += _ => SendText();
            field.GuiInput += FieldKey;
            root.AddChild(field);

            tab = UiTheme.Button("screen", Loc.T("Picture and sound") + "  (F10)", () => ShowMenu(true), UiTheme.ButtonLook.Plain, 15, new Vector2(0, 36));
            tab.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
            tab.GrowHorizontal = Control.GrowDirection.Both;
            tab.OffsetTop = 10;
            tab.Visible = false;
            root.AddChild(tab);

            menuCol = UiTheme.VBox(12);
            menuCol.CustomMinimumSize = new Vector2(560, 0);
            menu = Centred(menuCol);
            cardCol = UiTheme.VBox(12);
            cardCol.CustomMinimumSize = new Vector2(480, 0);
            card = Centred(cardCol);

            speaker = new AudioStreamPlayer();
            AddChild(speaker);
            Volume(PlayStreamed.Get("volume", 1.0));
            GetTree().Root.SizeChanged += () => resizeIn = 0.4;
            GetTree().AutoAcceptQuit = false;
            // (there is no world here, and more than this nobody sees)
            GetTree().Root.Disable3D = true;
            Engine.MaxFps = 120;
            Begin();
        }

        PanelContainer Centred(Control what)
        {
            var c = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            var p = UiTheme.Panel(what, UiTheme.Box(UiTheme.Cream, UiTheme.Brown, 3, 18, 22, 8));
            p.Visible = false;
            c.AddChild(p);
            root.AddChild(c);
            return p;
        }

        // ---- the line

        void Begin()
        {
            line?.Dispose();
            world?.Dispose();
            (world, worldWhy, ending) = (null, null, 0);
            shown = null; view.Visible = false; field.Visible = false; fieldId = 0; lockWanted = false; gameMenu = false; bye = null;
            was = (PlayState)(-1);
            ShowMenu(false);
            if (!PlayStreamed.Possible) { GD.PrintErr("[play] " + VideoLib.Problem); Card("warning", Loc.T("This computer cannot show the pictures"), Why("video"), over: true); return; }
            own = new OwnFiles(SaveSystem.Path, ProjectSettings.GlobalizePath("user://streamed"), () => Appearance.Random(new Random()).ToJson().ToJsonString());
            string name = "";
            try { name = (string)JsonNode.Parse(own.Look())?["name"] ?? ""; } catch (Exception) { }
            var (host, port) = Net.NetFeature.ParseAddress(address);
            // (asked for from another thread: what is the engine's is looked up here)
            string lang = Loc.Lang;
            PlayWorld drawn = null;
            if (PlayStreamed.Own)
            {
                world = new OwnWorldProcess();
                drawn = new PlayWorld(OwnWorldProcess.Seed, world.Key, Net.NetInfo.ProtocolVersion);
            }
            var mine = world;
            line = new PlayConnection(host, port, own, () =>
            {
                var (w, h) = wanted;
                return new JsonObject { ["name"] = name, ["lang"] = lang, ["width"] = w, ["height"] = h, ["kbps"] = quality.Kbps, ["ui"] = (int)Math.Round(uiScale * 100) };
            }, drawn, mine == null ? null : () => mine.Port);
            uiScale = UiScale.Chosen;
            quality = PlayQuality.Chosen;
            wanted = Wanted();
            pace = new PlayPace();
            (came, cameAt) = (0, Time.GetTicksMsec() / 1000.0);
            GD.Print($"[play] playing streamed at {host}:{port} ({wanted.W} x {wanted.H}, {quality.Kbps} kbit/s){(world == null ? "" : ", in one's own world")}");
            line.Start();
        }

        float uiScale = 1;
        PlayQuality quality = PlayQuality.Chosen;
        (int W, int H) wanted;
        double resizeIn, paceIn;
        PlayPace pace = new();
        double coming, cameAt;
        long came;

        /// <summary>The picture to ask for: the window's own, or as many lines as were chosen at most, of the same shape.</summary>
        (int W, int H) Wanted()
        {
            var s = (Vector2)GetTree().Root.Size;
            float f = Mathf.Min(1f, Mathf.Min((quality.Lines > 0 ? quality.Lines : PlayProtocol.MaxH) / s.Y, PlayProtocol.MaxW / s.X));
            f = Mathf.Max(f, Mathf.Max(PlayProtocol.MinH / s.Y, PlayProtocol.MinW / s.X));
            return (Mathf.RoundToInt(s.X * f) & ~1, Mathf.RoundToInt(s.Y * f) & ~1);
        }

        void Say(string t, params (string Key, JsonNode Value)[] with)
        {
            if (line == null) return;
            var o = new JsonObject { ["t"] = t };
            foreach (var (k, v) in with) o[k] = v;
            line.Say(o);
        }

        /// <summary>What a game that is new to us has to know: what is on our keys.</summary>
        void Introduce()
        {
            var keys = new JsonObject();
            void At(Key k)
            {
                var on = DisplayServer.KeyboardGetKeycodeFromPhysical(k);
                if (on != Key.None && on != k) keys[((long)k).ToString()] = (long)on;
            }
            for (var k = Key.A; k <= Key.Z; k++) At(k);
            foreach (var k in new[] { Key.Minus, Key.Equal, Key.Bracketleft, Key.Bracketright, Key.Backslash, Key.Semicolon, Key.Apostrophe, Key.Comma, Key.Period, Key.Slash, Key.Quoteleft }) At(k);
            Say("keyboard", ("keys", keys));
        }

        public override void _Process(double delta)
        {
            if (line == null) return;
            while (line.Words.TryDequeue(out var m)) Word(m);
            if (line.Newest(shown) is { } p) { shown = p; Show(p); }
            Hear();
            if (world != null) World(delta);
            if (line.State != was) { was = line.State; Turned(); }
            if (cardNote != null && card.Visible && line.State is PlayState.Waiting) cardNote.Text = Loc.F("{0} s", (int)(waited += delta));
            if (line.State == PlayState.Playing && (paceIn -= delta) <= 0)
            {
                paceIn = 0.25;
                double now = Time.GetTicksMsec() / 1000.0;
                if (now - cameAt >= 1) { coming = (line.Bytes - came) * 8 / 1000.0 / (now - cameAt); (came, cameAt) = (line.Bytes, now); }
                if (pace.Step(now, line.Waiting, quality.Kbps, coming)) { GD.Print($"[play] the line: {line.PictureAge:0} ms behind, now {pace.Kbps} kbit/s"); Say("quality", ("kbps", pace.Kbps)); }
            }
            if (resizeIn > 0 && (resizeIn -= delta) <= 0) Resize();
            tab.Visible = gameMenu && !menu.Visible && !card.Visible;
            if (menu.Visible && stats != null && (statsIn -= delta) <= 0) { statsIn = 0.5; Stats(); }
            var mouse = lockWanted && !menu.Visible && !card.Visible && GetWindow().HasFocus() ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
            if (Input.MouseMode != mouse) Input.MouseMode = mouse;
        }

        void Resize()
        {
            var w = Wanted();
            if (w == wanted) return;
            wanted = w;
            Say("size", ("w", w.W), ("h", w.H));
        }

        // ---- one's own world

        double ending;

        void World(double delta)
        {
            if (line.Seated && !world.Started && line.State != PlayState.Over)
            {
                try { world.Start(); }
                catch (Exception e) { GD.PrintErr($"[play] one's own world does not start: {e.Message}"); worldWhy = e.Message; line.Leave(); return; }
            }
            if (world.Started && world.Ended && worldWhy == null && line.State != PlayState.Over)
            {
                // (it is gone: what the game there still has of ours comes home, and that is it)
                worldWhy = world.Trouble is { } t ? Net.NetText.Shown(t) : Loc.T("It ended by itself.");
                GD.PrintErr($"[play] one's own world is gone: {world.Trouble ?? "it ended by itself"}");
                line.Leave();
            }
            if (ending <= 0) return;
            if (!world.Ended && (ending -= delta) > 0) return;
            ending = 0;
            GD.Print(world.Ended ? "[play] one's own world is saved" : "[play] one's own world is still saving");
            Ended();
        }

        /// <summary>What was played is on this computer again.</summary>
        string Back() => world == null ? Loc.T("Your bag, your journal and your friends are back on this computer.") : Loc.T("Your world is saved on this computer, and your bag, your journal and your friends are back on it.");
        string Coming() => world == null ? Loc.T("Your bag, your journal and your friends are coming back to this computer.") : Loc.T("Your world is being saved, and your bag, your journal and your friends are coming back to this computer.");

        double waited, statsIn;

        void Turned()
        {
            switch (line.State)
            {
                case PlayState.Connecting: waited = 0; Card("globe", Loc.F("Looking for {0}...", Server), null); break;
                case PlayState.Waiting when world != null: Card("clock", Loc.T("Your world is waking up..."), Loc.F("It runs on this computer, and {0} draws it for you. That takes about half a minute.", Server), seconds: true); break;
                case PlayState.Waiting: Card("clock", Loc.F("{0} is starting your game...", Server), Loc.T("That takes about half a minute."), seconds: true); break;
                case PlayState.Playing: card.Visible = false; Introduce(); break;
                case PlayState.Broken: LetGo(); Card("warning", Loc.T("The connection is gone. Trying again..."), Loc.T("Your game waits for a minute.")); break;
                case PlayState.Over:
                    LetGo();
                    lockWanted = false;
                    GD.Print($"[play] over: {line.Why} (all of ours home: {line.Home})");
                    if (world is { Ended: false }) { world.Stop(); ending = 40; Card("save", Loc.T("Saving your world..."), null); break; }
                    Ended();
                    break;
            }
        }

        /// <summary>The line is over, and one's own world, if it was that, has stopped.</summary>
        void Ended()
        {
            if (closing) { GetTree().Quit(); return; }
            if (goingHome) { PlayStreamed.Home(GetTree()); return; }
            var (title, text) = worldWhy != null ? (Loc.T("Your world has stopped"), worldWhy)
                : line.Why == "left" && bye == null ? (Loc.T("See you soon!"), Back()) : (Title(line.Why), bye ?? Why(line.Why));
            if (!line.Home) text = (worldWhy == null ? "" : worldWhy + "\n") + Loc.T("Some of what you did last waits at the server: it comes to this computer first thing the next time you play streamed there.");
            Card(line.Why == "left" && worldWhy == null ? "home" : "warning", title, text, over: true);
        }

        static string Title(string why) => why switch
        {
            "taken" => Loc.T("There is no room just now"),
            "unreachable" => Loc.T("Nobody answers"),
            "version" or "noworld" or "worldversion" or "failed" or "files" or "video" => Loc.T("That does not work"),
            _ => Loc.T("The game has stopped"),
        };

        string Why(string why) => why switch
        {
            "taken" => Loc.F("{0} plays streamed there now, and there is room for one at a time.", line?.By ?? "?"),
            "version" when world != null => Loc.T("The server cannot draw your own world yet: the game there is too old."),
            "noworld" => Loc.F("{0} has no world of its own: it only draws the worlds of others. Play in your own.", Server),
            "worldversion" => Loc.T("The game here and the one at the server are not of the same version, so it cannot draw your world."),
            "version" => Loc.T("The server has another way of streaming: the game here or there is too old."),
            "unreachable" => Loc.F("Nobody answers at {0}.", address),
            "failed" => Loc.T("The server could not start a game for you."),
            "files" => Loc.T("Your bag, journal or friends on this computer cannot be read, so nothing was sent."),
            "video" => Loc.T("The video part of the game is missing or does not work here."),
            "shut" => Loc.T("The server was closed.") + " " + Back(),
            "lost" => Loc.T("The connection did not come back."),
            _ => Loc.T("The game at the server ended by itself."),
        };

        // ---- the pictures and the sound

        void Show(Picture p)
        {
            var parts = new[] { (p.Y, p.Width, p.Height), (p.U, (p.Width + 1) / 2, (p.Height + 1) / 2), (p.V, (p.Width + 1) / 2, (p.Height + 1) / 2) };
            for (int i = 0; i < 3; i++)
            {
                var (data, w, h) = parts[i];
                using var img = Image.CreateFromData(w, h, false, Image.Format.R8, data);
                if (planes[i] != null && planes[i].GetWidth() == w && planes[i].GetHeight() == h) { planes[i].Update(img); continue; }
                planes[i] = ImageTexture.CreateFromImage(img);
                material.SetShaderParameter(Names.Of(i == 0 ? "tex_y" : i == 1 ? "tex_u" : "tex_v"), planes[i]);
                if (i == 0) view.Texture = planes[0];
            }
            material.SetShaderParameter(Names.Of("bt601"), p.Bt601);
            material.SetShaderParameter(Names.Of("full"), p.Full);
            var at = At();
            if (view.Position != at.Position || view.Size != at.Size) { view.Position = at.Position; view.Size = at.Size; }
            view.Visible = true;
        }

        /// <summary>Where the picture is on the window (the interface's units).</summary>
        Rect2 At()
        {
            var size = root.Size;
            if (shown == null || size.X < 1 || size.Y < 1) return new Rect2(Vector2.Zero, size);
            float f = Mathf.Min(size.X / shown.Width, size.Y / shown.Height);
            var s = new Vector2(shown.Width, shown.Height) * f;
            return new Rect2((size - s) / 2, s);
        }

        const float Ahead = 0.06f, TooFar = 0.2f;   // seconds of sound kept in hand, and where some is skipped
        int rate, holds;   // (holds: frames the player's buffer takes, which is more than was asked for)

        void Hear()
        {
            while (line.Sound.TryDequeue(out var s))
            {
                if (sound == null || rate != s.Rate)
                {
                    rate = s.Rate;
                    speaker.Stream = new AudioStreamGenerator { MixRate = rate, BufferLength = 0.5f };
                    speaker.Play();
                    sound = (AudioStreamGeneratorPlayback)speaker.GetStreamPlayback();
                    holds = sound.GetFramesAvailable();
                    Silence(Ahead);
                }
                int free = sound.GetFramesAvailable(), held = holds - free;
                // (run dry: a little silence first, so the next late piece is not heard as a gap; too much in hand: it would lag behind the picture)
                if (held <= 0) { Silence(Ahead); free = sound.GetFramesAvailable(); }
                if (held > TooFar * rate) continue;
                var f = new Vector2[Math.Min(free, s.Samples.Length / 2)];
                for (int i = 0; i < f.Length; i++) f[i] = new Vector2(s.Samples[i * 2], s.Samples[i * 2 + 1]) / 32768f;
                if (f.Length > 0) sound.PushBuffer(f);
            }
        }

        void Silence(float seconds) => sound.PushBuffer(new Vector2[Math.Min(sound.GetFramesAvailable(), (int)(seconds * rate))]);

        void Volume(double v) => speaker.VolumeDb = v <= 0.01 ? -80f : Mathf.LinearToDb((float)v);

        // ---- what the game says

        bool lockWanted, gameMenu;
        string bye;
        long fieldId;

        void Word(JsonObject m)
        {
            switch ((string)m["type"])
            {
                case "pointer": lockWanted = (bool?)m["lock"] ?? false; break;
                case "cursor": Input.SetDefaultCursorShape((Input.CursorShape)Math.Clamp((int?)m["shape"] ?? 0, 0, 16)); break;
                case "menu": gameMenu = (bool?)m["open"] ?? false; break;
                case "field": Field(m); break;
                // (the game there cannot open a page here. It says that one is wanted, never which)
                case "setup_page": OS.ShellOpen(Agents.Crew.ClaudeCode.SetupPage); break;
                // (in English, as the game's own messages: said in this game's language where it knows them)
                case "bye": bye = (string)m["why"] is { Length: > 0 } why ? Net.NetText.Shown(why) : null; Stopping(); break;
            }
        }

        // ---- typing

        readonly List<(long N, string Letter)> typed = new();
        long keyN;

        void Field(JsonObject m)
        {
            long id = (long?)m["id"] ?? 0;
            if (id == 0)
            {
                fieldId = 0;
                field.Visible = false;
                field.ReleaseFocus();
                return;
            }
            var at = At();
            float X(string k) => (float?)m[k] ?? 0f;
            field.Position = at.Position + new Vector2(X("x"), X("y")) * at.Size;
            field.Size = new Vector2(X("w"), X("h")) * at.Size;
            field.AddThemeFontSizeOverride("font_size", Math.Max(6, Mathf.RoundToInt(X("px") * at.Size.Y)));
            field.PlaceholderText = (string)m["hint"] ?? "";
            field.AddThemeColorOverride("font_placeholder_color", UiTheme.Mute);
            field.MaxLength = (int?)m["max"] ?? 0;
            field.Alignment = (bool?)m["centre"] == true ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            bool open = (bool?)m["open"] ?? false;
            if ((string)m["text"] is string text)
            {
                // (letters typed since the game looked are still on their way there: they belong in it too)
                if (open) { long upTo = (long?)m["keys"] ?? 0; foreach (var (n, l) in typed) if (n > upTo) text += l; }
                field.Text = text;
                field.CaretColumn = text.Length;
            }
            typed.Clear();
            fieldId = id;
            if (!field.Visible) { field.Visible = true; field.GrabFocus(); }
            if (open) SendText();
        }

        void SendText()
        {
            if (fieldId != 0) Say("text", ("id", fieldId), ("v", field.Text), ("caret", field.CaretColumn));
        }

        /// <summary>The keys that mean something to the game while one types: they go there; all others are the field's.</summary>
        void FieldKey(InputEvent e)
        {
            if (e is not InputEventKey k || k.Keycode is not (Key.Enter or Key.KpEnter or Key.Escape or Key.Tab or Key.Up or Key.Down or Key.Pageup or Key.Pagedown)) return;
            SendKey(k);
            field.AcceptEvent();
        }

        // ---- keys and mouse

        readonly HashSet<Key> held = new();

        void SendKey(InputEventKey k)
        {
            var id = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
            if (k.Pressed) held.Add(id); else held.Remove(id);
            keyN++;
            if (k.Pressed && k.Unicode >= 32 && k.Unicode != 127) { typed.Add((keyN, char.ConvertFromUtf32((int)k.Unicode))); if (typed.Count > 40) typed.RemoveAt(0); }
            Say("gkey", ("d", k.Pressed), ("k", (long)k.Keycode), ("p", (long)k.PhysicalKeycode), ("u", (long)k.Unicode), ("s", k.ShiftPressed), ("c", k.CtrlPressed),
                ("a", k.AltPressed), ("m", k.MetaPressed), ("r", k.Echo), ("n", keyN));
        }

        void LetGo()
        {
            if (held.Count > 0) Say("release");
            held.Clear();
        }

        bool Passing => line?.State == PlayState.Playing && !menu.Visible && !card.Visible;

        public override void _Input(InputEvent e)
        {
            if (e is InputEventKey { Pressed: true, Echo: false } f)
            {
                if (f.Keycode == Key.F10 && line?.State == PlayState.Playing) { ShowMenu(!menu.Visible); GetViewport().SetInputAsHandled(); return; }
                if (f.Keycode == Key.Escape && menu.Visible) { ShowMenu(false); GetViewport().SetInputAsHandled(); return; }
                if (f.Keycode == Key.F11) { FullScreen(); GetViewport().SetInputAsHandled(); return; }
                if (f.Keycode == Key.F12) { Keep(); GetViewport().SetInputAsHandled(); return; }
            }
            if (!Passing) return;
            if (e is InputEventKey k)
            {
                // (a field of ours has the keyboard: what it does not want comes back through FieldKey)
                if (field.Visible && (k.Pressed || !held.Contains(k.PhysicalKeycode))) return;
                if (k.Keycode is Key.F10 or Key.F11 or Key.F12) return;
                SendKey(k);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (e is not InputEventMouse mouse) return;
            if (tab.Visible && tab.GetGlobalRect().HasPoint(mouse.Position)) return;
            var at = At();
            var p = (mouse.Position - at.Position) / at.Size;
            if (e is InputEventMouseMotion move)
            {
                if (Input.MouseMode == Input.MouseModeEnum.Captured) Say("rel", ("dx", move.ScreenRelative.X * ToGame), ("dy", move.ScreenRelative.Y * ToGame));
                else Say("move", ("x", p.X), ("y", p.Y));
            }
            else if (e is InputEventMouseButton b)
            {
                float notch = 100f * (b.Factor > 0 ? b.Factor : 1f);
                switch (b.ButtonIndex)
                {
                    case MouseButton.WheelUp or MouseButton.WheelDown:
                        if (b.Pressed) Say("wheel", ("x", p.X), ("y", p.Y), ("dy", b.ButtonIndex == MouseButton.WheelUp ? -notch : notch));
                        break;
                    case MouseButton.WheelLeft or MouseButton.WheelRight:
                        if (b.Pressed) Say("wheel", ("x", p.X), ("y", p.Y), ("dx", b.ButtonIndex == MouseButton.WheelLeft ? -notch : notch));
                        break;
                    default:
                        int n = b.ButtonIndex switch { MouseButton.Middle => 1, MouseButton.Right => 2, MouseButton.Xbutton1 => 3, MouseButton.Xbutton2 => 4, _ => 0 };
                        Say("btn", ("x", p.X), ("y", p.Y), ("b", n), ("d", b.Pressed), ("dbl", b.DoubleClick));
                        // (a click beside the field we laid over the game's goes to the game, which says what comes of it)
                        break;
                }
            }
            if (!(field.Visible && field.GetGlobalRect().HasPoint(mouse.Position))) GetViewport().SetInputAsHandled();
        }

        /// <summary>Pixels of the mouse here to pixels of the picture there.</summary>
        float ToGame => shown == null ? 1f : shown.Height / Math.Max(1f, GetTree().Root.Size.Y);

        void Keep()
        {
            var dir = ProjectSettings.GlobalizePath("user://screenshots");
            System.IO.Directory.CreateDirectory(dir);
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(System.IO.Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"));
        }

        static void FullScreen()
        {
            bool on = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
            DisplayServer.WindowSetMode(on ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }

        bool closing;

        public override void _Notification(int what)
        {
            if (what == NotificationWMWindowFocusOut) LetGo();
            if (what != NotificationWMCloseRequest) return;
            // (the window is closed: first what is the player's own comes home, at a second click it is just closed)
            if (closing || line == null || (line.State is PlayState.Over && ending <= 0) || line.State is PlayState.Connecting) { line?.Dispose(); GetTree().Quit(); return; }
            if (line.State is PlayState.Over) { closing = true; return; }   // (the world is saving: then it closes)
            Stop(close: true);
        }

        void Stop(bool close = false)
        {
            closing = close;
            Stopping();
            line.Leave();
        }

        void Stopping()
        {
            ShowMenu(false);
            LetGo();
            Card("save", Loc.T("Stopping..."), Coming());
        }

        // ---- the card and the menu

        void Card(string icon, string title, string text, bool over = false, bool seconds = false)
        {
            UiTheme.Clear(cardCol);
            cardNote = null;
            var head = UiTheme.HBox(12);
            head.Alignment = BoxContainer.AlignmentMode.Center;
            head.AddChild(UiTheme.Icon(icon, 30));
            head.AddChild(UiTheme.Title(title, 25));
            cardCol.AddChild(head);
            void Line(string t) { var l = UiTheme.Wrapped(t, 480, 17); l.HorizontalAlignment = HorizontalAlignment.Center; cardCol.AddChild(l); }
            if (text != null) Line(text);
            if (seconds) { cardNote = UiTheme.Label("", 16, UiTheme.Mute); cardNote.HorizontalAlignment = HorizontalAlignment.Center; cardCol.AddChild(cardNote); }
            void Press(string ic, string t, Action a, UiTheme.ButtonLook look) => cardCol.AddChild(UiTheme.Button(ic, t, a, look, 18, new Vector2(480, 48)));
            if (over)
            {
                // (a server without a world: one's own is what it can draw)
                if (line?.Why == "noworld") Press("play", Loc.T("In my own world"), () => PlayStreamed.Go(GetTree(), address, Server, own: true), UiTheme.ButtonLook.Main);
                else Press("play", Loc.T("Play streamed again"), Begin, UiTheme.ButtonLook.Main);
                Press("home", Loc.T("Play on this computer"), () => PlayStreamed.Home(GetTree()), UiTheme.ButtonLook.Plain);
                cardCol.AddChild(AlwaysRow());
                Press("exit", Loc.T("Quit"), () => GetTree().Quit(), UiTheme.ButtonLook.Plain);
            }
            else if (line?.State is not PlayState.Playing) Press("home", Loc.T("Play on this computer"), GoHome, UiTheme.ButtonLook.Plain);
            card.Visible = true;
            card.ResetSize();
        }

        /// <summary>Not waiting any longer: the game there, if there is one, is told so.</summary>
        void GoHome()
        {
            if (line == null || line.State is PlayState.Connecting or PlayState.Over) { line?.Dispose(); PlayStreamed.Home(GetTree()); return; }
            goingHome = true;
            line.Leave();
            Card("save", Loc.T("Stopping..."), Coming());
        }
        bool goingHome;

        Control AlwaysRow() => GameSettings.Row(Loc.T("Start this way"), Loc.T("Every time the game starts."), UiTheme.Choices(16,
            (Loc.T("Always"), PlayStreamed.Always, () => { PlayStreamed.Always = true; Redraw(); }), (Loc.T("Only when I say so"), !PlayStreamed.Always, () => { PlayStreamed.Always = false; Redraw(); })));

        void Redraw() { if (menu.Visible) ShowMenu(true); else if (line == null || line.State == PlayState.Over) { was = (PlayState)(-1); if (line == null) Begin(); } }

        void ShowMenu(bool on)
        {
            if (on) LetGo();
            menu.Visible = on;
            stats = null;
            if (!on) { if (field.Visible) field.GrabFocus(); return; }
            field.ReleaseFocus();
            UiTheme.Clear(menuCol);
            menuCol.AddChild(UiTheme.Title(Loc.T("Picture and sound"), 26));
            var picks = new List<(string, bool, Action)>();
            foreach (var q in PlayQuality.All) picks.Add((Loc.T(q.Name), q == quality, () => { PlayStreamed.Set("quality", q.Id); quality = q; Say("quality", ("kbps", q.Kbps)); Resize(); ShowMenu(true); }));
            menuCol.AddChild(GameSettings.Row(Loc.T("Picture"), Loc.T("Lighter ones help when it stutters."), UiTheme.Choices(15, picks.ToArray())));
            double v = PlayStreamed.Get("volume", 1.0);
            var loud = new List<(string, bool, Action)>();
            foreach (var (n, x) in new[] { (Loc.T("Off"), 0.0), (Loc.T("Soft"), 0.35), (Loc.T("Normal"), 1.0) }) loud.Add((n, Math.Abs(v - x) < 0.05, () => { PlayStreamed.Set("volume", x); Volume(x); ShowMenu(true); }));
            menuCol.AddChild(GameSettings.Row(Loc.T("Sound"), null, UiTheme.Choices(15, loud.ToArray())));
            bool full = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
            menuCol.AddChild(GameSettings.Row(Loc.T("Full screen"), "F11", UiTheme.Choices(15, (Loc.T("On"), full, () => { if (!full) FullScreen(); ShowMenu(true); }), (Loc.T("Off"), !full, () => { if (full) FullScreen(); ShowMenu(true); }))));
            menuCol.AddChild(AlwaysRow());
            menuCol.AddChild(stats = UiTheme.Label("", 14, UiTheme.Mute));
            Stats();
            var row = UiTheme.HBox(12);
            row.AddChild(UiTheme.Button("play", Loc.T("Back to the game"), () => ShowMenu(false), UiTheme.ButtonLook.Main, 18, new Vector2(274, 48)));
            row.AddChild(UiTheme.Button("exit", Loc.T("Stop playing"), () => Stop(), UiTheme.ButtonLook.Plain, 18, new Vector2(274, 48)));
            menuCol.AddChild(row);
            menu.ResetSize();
        }

        int lastPictures;
        long lastBytes;
        ulong lastAt;

        void Stats()
        {
            ulong now = Time.GetTicksMsec();
            double s = Math.Max(0.001, (now - lastAt) / 1000.0);
            int fps = (int)Math.Round((line.Pictures - lastPictures) / s);
            double mbit = (line.Bytes - lastBytes) * 8 / s / 1e6;
            bool known = lastAt != 0 && s < 3;
            (lastPictures, lastBytes, lastAt) = (line.Pictures, line.Bytes, now);
            if (known && shown != null) stats.Text = Loc.F("{0} x {1}, {2} pictures a second, {3} Mbit/s, {4} ms behind", shown.Width, shown.Height, fps, mbit.ToString("0.0"), double.IsNaN(line.PictureAge) ? "?" : Math.Round(line.PictureAge).ToString());
        }

        public override void _ExitTree() { line?.Dispose(); world?.Dispose(); }
    }
}
