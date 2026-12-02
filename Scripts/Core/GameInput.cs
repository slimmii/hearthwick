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

        /// <summary>The pointer in viewport pixels (real or injected).</summary>
        public static Vector2 Pointer;
        /// <summary>Typing into a text field (chat): the game's actions are let go every frame so keys only type.</summary>
        public static bool Typing;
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
            Define(Accept, Key.Enter, Key.KpEnter);
            Define(LevelUp, Key.Pageup);
            Define(LevelDown, Key.Pagedown);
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
        }

        public static string KeyName(string action)
        {
            foreach (var e in InputMap.ActionGetEvents(action))
                if (e is InputEventKey k) return OS.GetKeycodeString(k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode);
            return "?";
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
            if (!InputMap.HasAction(action)) return;
            Input.ActionPress(action);
            held[action] = seconds;
        }

        public static void ReleaseHeld()
        {
            foreach (var a in held.Keys) Input.ActionRelease(a);
            held.Clear();
        }

        public static IReadOnlyDictionary<string, double> Held => held;

        internal static void Tick(double dt)
        {
            if (Typing)
                foreach (var a in gameActions) if (Input.IsActionPressed(a)) Input.ActionRelease(a);
            if (held.Count == 0) return;
            var done = new List<string>();
            foreach (var k in new List<string>(held.Keys))
            {
                held[k] -= dt;
                if (held[k] <= 0) done.Add(k);
            }
            foreach (var k in done) { Input.ActionRelease(k); held.Remove(k); }
        }
    }

    /// <summary>Tracks the pointer and ticks held actions (a node on the root, first in the frame).</summary>
    public sealed partial class InputTracker : Node
    {
        public override void _Ready() { ProcessPriority = -2000; ProcessMode = ProcessModeEnum.Always; }
        public override void _Input(InputEvent e)
        {
            if (e is InputEventMouse m) GameInput.Pointer = m.Position;
        }
        public override void _Process(double delta) => GameInput.Tick(delta);
    }
}
