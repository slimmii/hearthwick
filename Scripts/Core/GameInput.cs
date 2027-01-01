// Input actions (defined here in code, not in project.godot, so a feature can add its own with Define), the pointer
// position (tracked from motion events so injected input from the stream viewer or MCP moves it too) and the mouse
// capture, which respects remote viewing (the stream viewer locks its own browser pointer instead of the desktop's).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Core
{
    public static class GameInput
    {
        public const string Forward = "move_forward", Back = "move_back", Left = "move_left", Right = "move_right";
        public const string Jump = "jump", Sprint = "sprint", Walk = "walk", Interact = "interact", Cancel = "cancel";
        public const string CamLeft = "cam_left", CamRight = "cam_right", CamZoomIn = "cam_zoom_in", CamZoomOut = "cam_zoom_out";
        public const string Whistle = "whistle", Rotate = "rotate", Customize = "customize", ToggleHud = "toggle_hud";
        public const string Undo = "undo", Redo = "redo", Screenshot = "screenshot", Emote = "emote", Map = "map";
        public const string LevelUp = "level_up", LevelDown = "level_down", Skip = "skip", Plot = "plot", Accept = "accept";
        /// <summary>Takes away what is chosen (build mode).</summary>
        public const string Delete = "delete";
        /// <summary>The next thing in reach becomes the one the interact key uses (GameWorld.InReach).</summary>
        public const string CycleFocus = "cycle_focus";

        /// <summary>The pointer in viewport pixels (real or injected).</summary>
        public static Vector2 Pointer;
        /// <summary>Typing into a text field (the chat, a name, an address...): the game's actions are let go as the keys
        /// come in, so they only type. Set by whoever opens a field to type in, and true by itself whenever an editable
        /// text field has the keyboard focus.</summary>
        public static bool Typing { get => typing || FieldFocused; set => typing = value; }
        static bool typing;
        /// <summary>An editable text field has the keyboard focus (kept by the InputTracker).</summary>
        public static bool FieldFocused { get; private set; }
        static readonly List<string> gameActions = new();
        /// <summary>The app wants the pointer locked (mouse look). The stream tells its viewers.</summary>
        public static bool WantsPointerLock { get; private set; }
        /// <summary>A stream viewer is connected: never grab the desktop's pointer.</summary>
        public static bool RemoteViewing;

        public static void Setup()
        {
            Define(Forward, Key.W, Key.Up);
            Define(Back, Key.S, Key.Down);
            Define(Left, Key.A, Key.Left);
            Define(Right, Key.D, Key.Right);
            Define(Jump, Key.Space);
            Define(Sprint, Key.Shift);
            Define(Walk, Key.Ctrl);
            Define(Interact, Key.E, Key.F);
            Define(Cancel, Key.Escape);
            Define(CamLeft, Key.Q);
            Define(CamRight, Key.Z);
            Define(Whistle, Key.H);
            Define(Rotate, Key.R);
            Define(Customize, Key.C);
            Define(ToggleHud, Key.F1);
            Define(Screenshot, Key.F12);
            Define(Emote, Key.G);
            Define(Map, Key.M);
            Define(Skip, Key.T);
            Define(Plot, Key.P);
            Define(CycleFocus, Key.Tab);
            Define(Accept, Key.Enter, Key.KpEnter);
            Define(Delete, Key.X, Key.Delete);
            Define(LevelUp, Key.Pageup);
            Define(LevelDown, Key.Pagedown);
            foreach (var a in new[] { Undo, Redo }) if (!gameActions.Contains(a)) gameActions.Add(a);
            foreach (var a in new[] { CamZoomIn, CamZoomOut, Undo, Redo }) Names.Own(a);
            if (!InputMap.HasAction(Names.Of(CamZoomIn)))
            {
                InputMap.AddAction(Names.Of(CamZoomIn));
                InputMap.ActionAddEvent(Names.Of(CamZoomIn), new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp });
                InputMap.AddAction(Names.Of(CamZoomOut));
                InputMap.ActionAddEvent(Names.Of(CamZoomOut), new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown });
            }
            if (!InputMap.HasAction(Names.Of(Undo)))
            {
                InputMap.AddAction(Names.Of(Undo));
                InputMap.ActionAddEvent(Names.Of(Undo), new InputEventKey { PhysicalKeycode = Key.Z, CtrlPressed = true });
                InputMap.AddAction(Names.Of(Redo));
                InputMap.ActionAddEvent(Names.Of(Redo), new InputEventKey { PhysicalKeycode = Key.Y, CtrlPressed = true });
            }
        }

        /// <summary>Adds an action bound to physical keys (keeps an existing one).</summary>
        public static void Define(string action, params Key[] keys)
        {
            if (!gameActions.Contains(action)) { gameActions.Add(action); Names.Own(action); }
            if (InputMap.HasAction(Names.Of(action))) return;
            InputMap.AddAction(Names.Of(action), 0.2f);
            foreach (var k in keys) InputMap.ActionAddEvent(Names.Of(action), new InputEventKey { PhysicalKeycode = k });
        }

        /// <summary>What stands on the key of an action: actions go by where a key is (as on a US keyboard), so on an AZERTY one
        /// the key that walks forward is Z.</summary>
        public static string KeyName(string action)
        {
            // (the HUD asks for a score of them every frame: asking the engine once each will do, nothing binds keys anew)
            if (caps.TryGetValue(action, out var had)) return had;
            if (!InputMap.HasAction(Names.Of(action))) return "?";
            foreach (var e in InputMap.ActionGetEvents(Names.Of(action)))
                if (e is InputEventKey k) return caps[action] = NameOf(k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode, k.PhysicalKeycode != Key.None);
            return caps[action] = "?";
        }

        /// <summary>The keyboard the player sits at, when it is not this machine's (Stream/PlayBody.cs): what is on the key at each place.</summary>
        public static void Keyboard(IReadOnlyDictionary<Key, Key> theirs) { layout = theirs; caps.Clear(); names.Clear(); }
        static IReadOnlyDictionary<Key, Key> layout;

        static readonly Dictionary<string, string> caps = new();
        static readonly Dictionary<Key, string> names = new();

        static string NameOf(Key key, bool physical)
        {
            if (names.TryGetValue(key, out var had)) return had;
            var shown = key;
            // (the digits are called digits, also where they are typed with Shift)
            if (physical && layout != null) { if (layout.TryGetValue(key, out var there)) shown = there; }
            else if (physical && key is < Key.Key0 or > Key.Key9 && DisplayServer.GetName() != "headless")
            {
                var here = DisplayServer.KeyboardGetKeycodeFromPhysical(key);
                if (here != Key.None) shown = here;
            }
            string s = OS.GetKeycodeString(shown);
            // (a key with a sign on it: the sign, not its name)
            if (s.Length > 1 && (long)shown is > 32 and < 127) s = ((char)(long)shown).ToString();
            return names[key] = s;
        }

        public static void SetPointerLock(bool locked)
        {
            WantsPointerLock = locked;
            Input.MouseMode = locked && !RemoteViewing ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        // ---- held actions for scripted / MCP input

        static readonly Dictionary<string, double> held = new();

        /// <summary>Presses an action for `seconds` (MCP and scripted tests).</summary>
        public static void Hold(string action, double seconds)
        {
            if (!InputMap.HasAction(Names.Of(action))) return;
            Input.ActionPress(Names.Of(action));
            held[action] = seconds;
        }

        public static void ReleaseHeld()
        {
            foreach (var a in held.Keys) Input.ActionRelease(Names.Of(a));
            held.Clear();
        }

        public static IReadOnlyDictionary<string, double> Held => held;

        // ---- keys pressed by the interface (a click on a key in the HUD is that key)

        static readonly Dictionary<string, double> tapped = new();

        /// <summary>Presses or lets go of an action as its key would: as an event, so whoever listens for those hears it too.</summary>
        public static void Send(string action, bool pressed)
        {
            if (InputMap.HasAction(Names.Of(action))) Feed(new InputEventAction { Action = Names.Of(action), Pressed = pressed, Strength = pressed ? 1f : 0f });
        }

        /// <summary>The names of all the actions.</summary>
        public static IEnumerable<string> Actions => gameActions.Concat(new[] { CamZoomIn, CamZoomOut });
        /// <summary>Whether there is an action of this name.</summary>
        public static bool Has(string action) => InputMap.HasAction(Names.Of(action));

        /// <summary>An event as if it came from the keyboard or the mouse. (Those of the engine reach the program's own window alone: where this
        /// game is one of several in it, it goes to this one.)</summary>
        public static void Feed(InputEvent e)
        {
            if (Copies.Top is not { } top) { Input.ParseInputEvent(e); return; }
            if (e is InputEventAction a) { if (a.Pressed) Input.ActionPress(a.Action, a.Strength); else Input.ActionRelease(a.Action); }
            top.PushInput(e, inLocalCoords: true);
        }

        /// <summary>A short press of an action's key.</summary>
        public static void Tap(string action)
        {
            if (!InputMap.HasAction(Names.Of(action))) return;
            Send(action, true);
            tapped[action] = 0.05;
        }

        /// <summary>Held longer than this, a key is held, not tapped (s).</summary>
        public const double HoldTime = 0.22;
        /// <summary>How long the cycle key is down (s; 0: it is up), and whether it was let go this frame after a tap: a tap
        /// goes round the things in reach, held it opens the wheel.</summary>
        public static double CycleHeld { get; private set; }
        public static bool CycleTapped { get; private set; }

        static void TickCycle(double dt)
        {
            CycleTapped = false;
            bool heard = !Typing && (Only == null || Only.Contains(CycleFocus));
            if (heard && Input.IsActionPressed(Names.Of(CycleFocus))) { CycleHeld += Math.Max(dt, 1e-4); return; }
            CycleTapped = heard && (CycleHeld > 0 && CycleHeld < HoldTime || CycleHeld == 0 && Input.IsActionJustPressed(Names.Of(CycleFocus)));
            CycleHeld = 0;
        }

        /// <summary>The action was pressed this frame, and not by a key typed into a text field. Ask this instead of
        /// Input.IsActionJustPressed: since Godot 4.3 that stays true for the frame even once the action is let go, so
        /// letting go of the keys while typing does not stop it.</summary>
        public static bool JustPressed(string action) => !Typing && (Only == null || Only.Contains(action)) && Input.IsActionJustPressed(Names.Of(action));

        /// <summary>Only these actions are pressed now (null: all of them): in an animal (Hopping/) a player cannot build,
        /// fish, light a fire or open the bag, so the keys that would are not heard.</summary>
        public static HashSet<string> Only;

        /// <summary>JustPressed for whoever set Only: their own keys, which Only keeps from everyone else.</summary>
        public static bool JustPressedAnyway(string action) => !Typing && Input.IsActionJustPressed(Names.Of(action));

        /// <summary>Whether `focus` is a text field the keys type into.</summary>
        internal static void Focused(Control focus) =>
            FieldFocused = focus is LineEdit { Editable: true } or TextEdit { Editable: true } && focus.IsVisibleInTree();

        /// <summary>Lets go of every game action (typing: the keys are the field's).</summary>
        internal static void LetGo()
        {
            foreach (var a in gameActions) if (Input.IsActionPressed(Names.Of(a))) Input.ActionRelease(Names.Of(a));
        }

        internal static void Tick(double dt)
        {
            if (Typing) LetGo();
            TickCycle(dt);
            foreach (var a in new List<string>(tapped.Keys))
                if ((tapped[a] -= dt) <= 0) { tapped.Remove(a); Send(a, false); }
            if (held.Count == 0) return;
            var done = new List<string>();
            foreach (var k in new List<string>(held.Keys))
            {
                held[k] -= dt;
                if (held[k] <= 0) done.Add(k);
            }
            foreach (var k in done) { Input.ActionRelease(Names.Of(k)); held.Remove(k); }
        }
    }

    /// <summary>Tracks the pointer and ticks held actions (a node on the root, first in the frame).</summary>
    public sealed partial class InputTracker : Node
    {
        public override void _Ready() { ProcessPriority = -2000; ProcessMode = ProcessModeEnum.Always; }
        public override void _Input(InputEvent e)
        {
            if (e is InputEventMouse m) GameInput.Pointer = m.Position;
            else if (e is InputEventKey)
            {
                // A key typed into a field: Input already counts its action as pressed, so let go of it here, while the
                // event is dispatched, before a physics step or _Process asks IsActionPressed (JustPressed asks Typing).
                GameInput.Focused(GetViewport().GuiGetFocusOwner());
                if (GameInput.Typing) GameInput.LetGo();
            }
        }
        public override void _Process(double delta)
        {
            GameInput.Focused(GetViewport().GuiGetFocusOwner());
            GameInput.Tick(delta);
        }
    }
}
