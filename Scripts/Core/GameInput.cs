// Input actions (defined here in code, not in project.godot, so a feature can add its own with Define), the pointer
// position (tracked from motion events so injected input from the stream viewer or MCP moves it too) and the mouse
// capture, which respects remote viewing (the stream viewer locks its own browser pointer instead of the desktop's).
using System.Collections.Generic;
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
            Define(LevelUp, Key.Pageup);
            Define(LevelDown, Key.Pagedown);
            foreach (var a in new[] { Undo, Redo }) if (!gameActions.Contains(a)) gameActions.Add(a);
            Rebound();
            if (!InputMap.HasAction(CamZoomIn))
            {
                InputMap.AddAction(CamZoomIn);
                InputMap.ActionAddEvent(CamZoomIn, new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp });
                InputMap.AddAction(CamZoomOut);
                InputMap.ActionAddEvent(CamZoomOut, new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown });
            }
            if (!InputMap.HasAction(Undo))
            {
                InputMap.AddAction(Undo);
                InputMap.ActionAddEvent(Undo, new InputEventKey { PhysicalKeycode = Key.Z, CtrlPressed = true });
                InputMap.AddAction(Redo);
                InputMap.ActionAddEvent(Redo, new InputEventKey { PhysicalKeycode = Key.Y, CtrlPressed = true });
            }
        }

        /// <summary>Adds an action bound to physical keys (keeps an existing one).</summary>
        public static void Define(string action, params Key[] keys)
        {
            if (!gameActions.Contains(action)) gameActions.Add(action);
            if (InputMap.HasAction(action)) return;
            InputMap.AddAction(action, 0.2f);
            foreach (var k in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
            Rebound();
        }

        // ---- names, kept: a string handed to Godot where it wants a StringName makes a new (finalizable) one per call

        static readonly Dictionary<string, StringName> names = new();
        static readonly Dictionary<string, string> keyNames = new();

        /// <summary>The action's StringName, made once.</summary>
        public static StringName Name(string action)
        {
            if (!names.TryGetValue(action, out var n)) names[action] = n = new StringName(action);
            return n;
        }

        /// <summary>Goes up whenever what a key cap shows may have changed (bindings, the language): whoever keeps key
        /// names drops them then.</summary>
        public static int Version { get; private set; }

        static void Rebound() { keyNames.Clear(); Version++; }

        static GameInput() { Loc.Changed += Rebound; }

        /// <summary>The name of the first key bound to the action ("?" without one). Kept per action until the bindings or
        /// the language change.</summary>
        public static string KeyName(string action)
        {
            if (keyNames.TryGetValue(action, out var s)) return s;
            s = "?";
            foreach (var e in InputMap.ActionGetEvents(Name(action)))
                if (e is InputEventKey k) { s = OS.GetKeycodeString(k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode); break; }
            return keyNames[action] = s;
        }

        /// <summary>Input.IsActionPressed without a new StringName.</summary>
        public static bool Pressed(string action) => Input.IsActionPressed(Name(action));

        /// <summary>Input.GetActionStrength without a new StringName.</summary>
        public static float Strength(string action) => Input.GetActionStrength(Name(action));

        /// <summary>Input.GetVector without new StringNames.</summary>
        public static Vector2 Vector(string negX, string posX, string negY, string posY) =>
            Input.GetVector(Name(negX), Name(posX), Name(negY), Name(posY));

        public static void SetPointerLock(bool locked)
        {
            WantsPointerLock = locked;
            Input.MouseMode = locked && !RemoteViewing ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        // ---- held actions for scripted / MCP input

        static readonly Dictionary<string, double> held = new();
        static readonly List<string> heldDone = new(), heldKeys = new();

        /// <summary>Presses an action for `seconds` (MCP and scripted tests).</summary>
        public static void Hold(string action, double seconds)
        {
            if (!InputMap.HasAction(action)) return;
            Input.ActionPress(Name(action));
            held[action] = seconds;
        }

        public static void ReleaseHeld()
        {
            foreach (var a in held.Keys) Input.ActionRelease(Name(a));
            held.Clear();
        }

        public static IReadOnlyDictionary<string, double> Held => held;

        /// <summary>The action was pressed this frame, and not by a key typed into a text field. Ask this instead of
        /// Input.IsActionJustPressed: since Godot 4.3 that stays true for the frame even once the action is let go, so
        /// letting go of the keys while typing does not stop it.</summary>
        public static bool JustPressed(string action) => !Typing && Input.IsActionJustPressed(Name(action));

        /// <summary>Whether `focus` is a text field the keys type into.</summary>
        internal static void Focused(Control focus) =>
            FieldFocused = focus is LineEdit { Editable: true } or TextEdit { Editable: true } && focus.IsVisibleInTree();

        /// <summary>Lets go of every game action (typing: the keys are the field's).</summary>
        internal static void LetGo()
        {
            foreach (var a in gameActions) if (Input.IsActionPressed(Name(a))) Input.ActionRelease(Name(a));
        }

        internal static void Tick(double dt)
        {
            if (Typing) LetGo();
            if (held.Count == 0) return;
            var done = heldDone; done.Clear();
            heldKeys.Clear(); heldKeys.AddRange(held.Keys);
            foreach (var k in heldKeys)
            {
                held[k] -= dt;
                if (held[k] <= 0) done.Add(k);
            }
            foreach (var k in done) { Input.ActionRelease(Name(k)); held.Remove(k); }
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
