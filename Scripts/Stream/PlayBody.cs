// A game that plays for somebody who plays streamed (--play-body, started by PlayStreamedFeature on the server's machine): the ordinary
// game, joined to the server's world as a guest, with a stream (StreamHost) whose one viewer is the server's gateway. What is different here:
//   * the stream is up before the world is built, so the player sees the loading screen;
//   * the player's screen is told what it does itself, so that it answers at once: the text field one types in (where it lies, what is in it:
//     their own field lies over it, and what they type comes back whole), the pointer's shape, whether the menu is open;
//   * it takes on their window's size, their keyboard's letters, the quality they choose;
//   * nothing is shown on the screen it has (Unseen): the stream takes each picture straight from the card, and showing them on a screen that
//     is not there meant reading them back a second time, slowly (80 ms a picture);
//   * leaving is quitting: there is no title screen, no saving, no game of one's own (Leave); the player's files (bag, journal, friends) lie
//     beside the --save it was given, how they look is written there too, and the gateway sends them home.
// The messages are in docs/streaming.md.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.UI;

namespace Hearthwick.Stream
{
    public sealed partial class PlayBody : Node
    {
        public static bool Active => Args.Has("play-body");
        public static PlayBody Instance { get; private set; }

        /// <summary>In the environment: what proves to the player's own world that they are its owner (OwnWorld.cs). Key: the same, taken out of it.</summary>
        public const string OwnerKey = "HW_OWNER_KEY";
        public static string Key { get; private set; }
        /// <summary>It is the player's own world this game draws, which runs on their computer.</summary>
        public static bool InOwnWorld => Active && Args.Has("in-own-world");

        StreamHost host;
        int parent;
        double parentCheck, lookIn = 5;
        string lookWritten;
        long keyHeard;
        bool leaving, everIn;
        double outFor;

        /// <summary>Before the world is built (Main).</summary>
        public static void Start(SceneTree tree)
        {
            if (InOwnWorld)
            {
                Key = System.Environment.GetEnvironmentVariable(OwnerKey);
                System.Environment.SetEnvironmentVariable(OwnerKey, null);
                // (the line to it may break and be made again, and it may still be waking up when this game is ready)
                (Net.NetInfo.Patience, Net.NetInfo.Attempts) = (75000, 1200);
            }
            StreamHost.StartOnLaunch(tree, Args.All);
            var b = new PlayBody { Name = "PlayBody", ProcessMode = ProcessModeEnum.Always, parent = (int)Args.GetFloat("play-body", 0) };
            Instance = b;
            tree.Root.CallDeferred(Node.MethodName.AddChild, b);
        }

        public override void _Ready()
        {
            host = StreamHost.Current;
            if (host == null) { GD.PrintErr("[play] no stream: quitting"); GetTree().Quit(1); return; }
            host.Listener = Hear;
            host.Stereo = true;
        }

        // ---- what the player's side says

        bool Hear(string text)
        {
            if (StreamServer.TryParse(text) is not JsonObject m) return false;
            switch ((string)m["t"])
            {
                case "gkey": keyHeard = (long?)m["n"] ?? keyHeard; return false;   // (and it is a key)
                case "again": fieldId = 0; shape = -1; menu = null; host.Again(); return true;
                case "size": Resize((int?)m["w"] ?? 0, (int?)m["h"] ?? 0); return true;
                case "quality": host.Kbps = (int?)m["kbps"] ?? host.Kbps; return true;
                case "keyboard":
                {
                    var d = new Dictionary<Key, Key>();
                    if (m["keys"] is JsonObject keys)
                        foreach (var (at, on) in keys) if (long.TryParse(at, out long k)) d[(Key)k] = (Key)(long)on;
                    GameInput.Keyboard(d);
                    return true;
                }
                case "text": Typed((long?)m["id"] ?? 0, (string)m["v"] ?? "", (int?)m["caret"] ?? -1); return true;
                case "quit": Leave(null, tell: false); return true;
                default: return false;
            }
        }

        void Resize(int w, int h)
        {
            w = Math.Clamp(w, PlayProtocol.MinW, PlayProtocol.MaxW) & ~1;
            h = Math.Clamp(h, PlayProtocol.MinH, PlayProtocol.MaxH) & ~1;
            var win = GetTree().Root;
            if (win.Size == new Vector2I(w, h)) return;
            win.Mode = Window.ModeEnum.Windowed;
            win.Size = new Vector2I(w, h);
            win.Position = Vector2I.Zero;
        }

        /// <summary>The page that says how to install Claude Code is opened on the player's own computer, where it is to go (Agents/CrewScreen.cs).</summary>
        public void ShowSetupPage() => host.Say(new JsonObject { ["type"] = "setup_page" });

        /// <summary>One stops playing: the game quits, and what is the player's own goes home.</summary>
        public void Leave(string why = null, bool tell = true)
        {
            if (leaving) return;
            leaving = true;
            GD.Print($"[play] leaving{(why == null ? "" : ": " + why)}");
            if (tell) host.Say(new JsonObject { ["type"] = "bye", ["why"] = why });
            WriteLook();
            // (a moment for what was picked up just now to be written down, and for the word to go out)
            // Then the player is let go: closing a world takes seconds, and is nothing they have to wait for.
            GetTree().CreateTimer(0.3, processAlways: true).Timeout += () => host.Say(new JsonObject { ["type"] = "written" });
            GetTree().CreateTimer(0.6, processAlways: true).Timeout += () => GetTree().Quit();
        }

        // ---- what the player's side should know

        ulong fieldId;
        string fieldText;
        bool fieldTheirs;
        Rect2 fieldAt;
        int shape = -1;
        bool? menu;

        public override void _Process(double delta)
        {
            if (host == null || leaving) return;
            Unseen();
            if (Engine.MaxFps != host.Fps) Engine.MaxFps = host.Fps;
            parentCheck -= delta;
            if (parent > 0 && parentCheck <= 0)
            {
                parentCheck = 2;
                if (!Alive(parent)) { GD.Print("[play] the server is gone: quitting"); Leave("the server is gone"); return; }
            }
            if (host.Viewers > 0) { TellField(); TellCursor(); TellMenu(); }

            var w = GameWorld.Current;
            if (w == null || !w.Ready || w.Loading) return;
            if ((lookIn -= delta) <= 0) { lookIn = 2; WriteLook(); }
            // out of the server's world (it closed, or would not have us): there is nothing here to go back to
            var net = Net.NetFeature.Instance;
            if (net == null) return;
            if (net.Online) { everIn = true; outFor = 0; }
            else if (!net.Connecting && !Main.Instance.Busy && (outFor += delta) > 1.0) Leave(net.Status ?? (everIn ? "The server closed the game" : "The server did not answer"));
        }

        /// <summary>The window's picture is drawn, but not put on the screen. (Said every frame: the engine puts it back when the window changes size.)</summary>
        void Unseen()
        {
            var view = GetTree().Root.GetViewportRid();
            RenderingServer.ViewportSetUpdateMode(view, RenderingServer.ViewportUpdateMode.Always);
            RenderingServer.ViewportAttachToScreen(view, new Rect2(), (int)DisplayServer.InvalidWindowId);
        }

        static bool Alive(int pid)
        {
            try { return !System.Diagnostics.Process.GetProcessById(pid).HasExited; } catch (Exception) { return false; }
        }

        void WriteLook()
        {
            // (once one is in the world: before that it is the one that came along)
            if (!everIn || GameWorld.Current?.Player?.Appearance is not { } a) return;
            string t = a.ToJson().ToJsonString();
            if (t == lookWritten) return;
            bool first = lookWritten == null;
            lookWritten = t;
            string path = System.IO.Path.ChangeExtension(SaveSystem.Path, ".look.json");
            try
            {
                // (read and written once it may have a field more: that alone is no new look)
                if (first && PlayFiles.Read(path) is string had && Characters.Appearance.FromJson(JsonNode.Parse(had)).ToJson().ToJsonString() == t) return;
                PlayFiles.Write(path, t);
            }
            catch (Exception e) { GD.PrintErr($"[play] could not write the look: {e.Message}"); }
        }

        /// <summary>The text field that has the keyboard: the player's screen lays one of its own over it.</summary>
        void TellField()
        {
            var root = GetTree().Root;
            var le = root.GuiGetFocusOwner() as LineEdit;
            if (le is not { Editable: true } || !le.IsVisibleInTree())
            {
                if (fieldId != 0) { fieldId = 0; host.Say(new JsonObject { ["type"] = "field", ["id"] = 0 }); }
                return;
            }
            var size = root.GetVisibleRect().Size;
            var t = le.GetGlobalTransformWithCanvas();
            var at = new Rect2(t.Origin / size, le.Size * t.Scale / size);
            bool open = le.GetInstanceId() != fieldId;
            // (what one types oneself is not news)
            bool changed = !open && fieldTheirs && le.Text != fieldText;
            if (!open && !changed && at.IsEqualApprox(fieldAt)) return;
            if (open) fieldTheirs = false;
            fieldId = le.GetInstanceId(); fieldAt = at;
            if (open || changed) fieldText = le.Text;
            host.Say(new JsonObject
            {
                ["type"] = "field", ["id"] = (long)fieldId, ["open"] = open, ["x"] = at.Position.X, ["y"] = at.Position.Y, ["w"] = at.Size.X, ["h"] = at.Size.Y,
                ["px"] = le.GetThemeFontSize("font_size") * t.Scale.Y / size.Y, ["text"] = open || changed ? le.Text : null, ["hint"] = le.PlaceholderText,
                ["max"] = le.MaxLength, ["centre"] = le.Alignment == HorizontalAlignment.Center, ["keys"] = keyHeard,
            });
        }

        void Typed(long id, string v, int caret)
        {
            if (GetTree().Root.GuiGetFocusOwner() is not LineEdit le || (long)le.GetInstanceId() != id) return;
            fieldTheirs = true;
            if (le.MaxLength > 0 && v.Length > le.MaxLength) v = v[..le.MaxLength];
            fieldText = v;
            if (le.Text != v)
            {
                le.Text = v;
                le.EmitSignal(LineEdit.SignalName.TextChanged, v);
                // (whoever listens may have put it right)
                if (le.Text != v) fieldText = null;
            }
            le.CaretColumn = caret >= 0 ? caret : le.Text.Length;
        }

        void TellCursor()
        {
            var on = GetTree().Root.GuiGetHoveredControl();
            int s = on == null ? 0 : (int)on.GetCursorShape(on.GetLocalMousePosition());
            if (s == shape) return;
            shape = s;
            host.Say(new JsonObject { ["type"] = "cursor", ["shape"] = s });
        }

        void TellMenu()
        {
            bool open = UiRoot.Instance?.Pause?.Visible == true;
            if (menu == open) return;
            menu = open;
            host.Say(new JsonObject { ["type"] = "menu", ["open"] = open });
        }
    }
}
