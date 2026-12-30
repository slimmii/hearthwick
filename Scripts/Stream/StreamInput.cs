// (docs/streaming.md): the stream viewer's mouse and keyboard, as Godot input events. The viewer sends JSON:
//   {"t":"move","x","y","b"}  pointer at (x, y) in 0..1 of the picture, b = the browser's buttons mask
//   {"t":"btn","x","y","b","d","dbl"}  button b (browser numbering: 0 left, 1 middle, 2 right, 3 back, 4 forward) down / up
//   {"t":"wheel","x","y","dx","dy"}    wheel (browser pixels: 100 = one notch)
//   {"t":"key","d","code","key","s","c","a","m"}  KeyboardEvent.code (physical), .key (logical), shift / ctrl / alt / meta
//   {"t":"gkey","d","k","p","u","s","c","a","m","r"}  a key from the game's own player side (PlayScreen.cs): Godot's key codes (logical,
//                     physical), the letter it types
//   {"t":"release"}  the viewer lost focus: everything it holds is released
//   {"t":"rel","dx","dy"}  raw mouse movement while the page holds the pointer lock
//                     (browser pixels); a motion event at the last position with that Relative, as a captured mouse gives
// The events go through Input.ParseInputEvent like the scripted tests' (the desktop's own pointer and keyboard are never
// touched); the pointer position is GameInput.Pointer.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;

namespace Hearthwick.Stream
{
    public sealed class StreamInput
    {
        Vector2 last;
        readonly HashSet<MouseButton> buttons = new();
        readonly Dictionary<string, (Key Logical, Key Physical)> keys = new();
        bool forced;

        public void Handle(string json, Viewport root)
        {
            JsonNode m;
            try { m = JsonNode.Parse(json); } catch (Exception) { return; }
            if (m == null) return;
            string t = (string)m["t"];
            switch (t)
            {
                case "move": Move(Pos(m, root)); break;
                case "btn":
                {
                    var pos = Pos(m, root);
                    Move(pos);
                    var b = Button((int?)m["b"] ?? 0);
                    bool down = (bool?)m["d"] ?? false;
                    if (down) buttons.Add(b); else buttons.Remove(b);
                    Input.ParseInputEvent(new InputEventMouseButton
                    {
                        Position = Px(pos), GlobalPosition = Px(pos), ButtonIndex = b, Pressed = down, ButtonMask = Mask(),
                        DoubleClick = down && ((bool?)m["dbl"] ?? false), Factor = 1f,
                    });
                    break;
                }
                case "wheel":
                {
                    var pos = Pos(m, root);
                    Move(pos);
                    float dy = (float?)m["dy"] ?? 0f, dx = (float?)m["dx"] ?? 0f;
                    if (dy != 0f) Wheel(pos, dy < 0f ? MouseButton.WheelUp : MouseButton.WheelDown, Math.Clamp(Math.Abs(dy) / 100f, 0.05f, 4f));
                    if (dx != 0f) Wheel(pos, dx < 0f ? MouseButton.WheelLeft : MouseButton.WheelRight, Math.Clamp(Math.Abs(dx) / 100f, 0.05f, 4f));
                    break;
                }
                case "key": KeyEvent(m); break;
                case "gkey":
                {
                    var logical = (Key)((long?)m["k"] ?? 0);
                    var physical = (Key)((long?)m["p"] ?? 0);
                    Press("g" + (long)physical + "/" + (physical == Key.None ? (long)logical : 0), logical, physical, (uint)((long?)m["u"] ?? 0), m);
                    break;
                }
                case "release": ReleaseAll(); break;
                case "rel":
                {
                    var d = new Vector2((float?)m["dx"] ?? 0f, (float?)m["dy"] ?? 0f);
                    if (d != Vector2.Zero) Input.ParseInputEvent(new InputEventMouseMotion { Position = Px(last), GlobalPosition = Px(last), Relative = d, ScreenRelative = d, ButtonMask = Mask() });
                    break;
                }
            }
        }

        // Releases everything still held and gives the pointer back to the desktop (the last viewer left).
        public void ReleaseAll()
        {
            foreach (var b in new List<MouseButton>(buttons))
                Input.ParseInputEvent(new InputEventMouseButton { Position = Px(last), GlobalPosition = Px(last), ButtonIndex = b, Pressed = false });
            buttons.Clear();
            foreach (var (logical, physical) in keys.Values)
                Input.ParseInputEvent(new InputEventKey { Keycode = logical, PhysicalKeycode = physical, Pressed = false });
            keys.Clear();
        }

        public void Detach()
        {
            ReleaseAll();
            forced = false;
        }

        Vector2 Pos(JsonNode m, Viewport root)
        {
            var size = root.GetVisibleRect().Size;
            float x = Math.Clamp((float?)m["x"] ?? 0f, 0f, 1f), y = Math.Clamp((float?)m["y"] ?? 0f, 0f, 1f);
            return new Vector2(x * size.X, y * size.Y);
        }

        /// <summary>The interface's units to the window's pixels, which an input event counts in (UI/UiScale.cs).</summary>
        static Vector2 Px(Vector2 at) => Hearthwick.UI.UiScale.ToWindow(at);

        void Move(Vector2 pos)
        {
            Hearthwick.Core.GameInput.Pointer = pos;
            forced = true;
            if (pos == last) return;
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Px(pos), GlobalPosition = Px(pos), Relative = Px(pos) - Px(last), ButtonMask = Mask() });
            last = pos;
        }

        void Wheel(Vector2 pos, MouseButton b, float factor)
        {
            Input.ParseInputEvent(new InputEventMouseButton { Position = Px(pos), GlobalPosition = Px(pos), ButtonIndex = b, Pressed = true, Factor = factor, ButtonMask = Mask() });
            Input.ParseInputEvent(new InputEventMouseButton { Position = Px(pos), GlobalPosition = Px(pos), ButtonIndex = b, Pressed = false, Factor = factor, ButtonMask = Mask() });
        }

        MouseButtonMask Mask()
        {
            MouseButtonMask mask = 0;
            foreach (var b in buttons)
                mask |= b switch
                {
                    MouseButton.Left => MouseButtonMask.Left,
                    MouseButton.Right => MouseButtonMask.Right,
                    MouseButton.Middle => MouseButtonMask.Middle,
                    MouseButton.Xbutton1 => MouseButtonMask.MbXbutton1,
                    MouseButton.Xbutton2 => MouseButtonMask.MbXbutton2,
                    _ => 0,
                };
            return mask;
        }

        static MouseButton Button(int browser) => browser switch
        {
            1 => MouseButton.Middle,
            2 => MouseButton.Right,
            3 => MouseButton.Xbutton1,
            4 => MouseButton.Xbutton2,
            _ => MouseButton.Left,
        };

        void KeyEvent(JsonNode m)
        {
            string code = (string)m["code"] ?? "";
            string key = (string)m["key"] ?? "";
            bool ctrl = (bool?)m["c"] ?? false, meta = (bool?)m["m"] ?? false;
            Key physical = Physical(code);
            Key logical = physical;
            uint unicode = 0;
            if (key.Length == 1 || (key.Length == 2 && char.IsSurrogatePair(key, 0)))
            {
                int cp = char.ConvertToUtf32(key, 0);
                if (cp < 128 && char.IsLetter((char)cp)) logical = Key.A + (char.ToUpperInvariant((char)cp) - 'A');
                else if (cp >= '0' && cp <= '9') logical = Key.Key0 + (cp - '0');
                if (!ctrl && !meta) unicode = (uint)cp;
            }
            Press(code, logical, physical, unicode, m);
        }

        void Press(string code, Key logical, Key physical, uint unicode, JsonNode m)
        {
            bool down = (bool?)m["d"] ?? false;
            bool shift = (bool?)m["s"] ?? false, ctrl = (bool?)m["c"] ?? false, alt = (bool?)m["a"] ?? false, meta = (bool?)m["m"] ?? false;
            if (physical == Key.None && logical == Key.None && unicode == 0) return;
            if (down) keys[code] = (logical, physical);
            else if (keys.Remove(code, out var held)) (logical, physical) = held;
            Input.ParseInputEvent(new InputEventKey
            {
                Keycode = logical, PhysicalKeycode = physical, Unicode = down ? unicode : 0, Pressed = down,
                Echo = down && ((bool?)m["r"] ?? false),
                ShiftPressed = shift, CtrlPressed = ctrl, AltPressed = alt, MetaPressed = meta,
            });
        }

        // KeyboardEvent.code -> the Godot key at that position (US layout names, as the browser's codes).
        static Key Physical(string code)
        {
            if (code.Length == 4 && code.StartsWith("Key", StringComparison.Ordinal)) return Key.A + (code[3] - 'A');
            if (code.Length == 6 && code.StartsWith("Digit", StringComparison.Ordinal)) return Key.Key0 + (code[5] - '0');
            if (code.StartsWith("Numpad", StringComparison.Ordinal) && code.Length == 7 && char.IsDigit(code[6])) return Key.Kp0 + (code[6] - '0');
            if (code.Length >= 2 && code[0] == 'F' && int.TryParse(code[1..], out int f) && f >= 1 && f <= 12) return Key.F1 + (f - 1);
            return code switch
            {
                "Escape" => Key.Escape, "Tab" => Key.Tab, "Backspace" => Key.Backspace, "Enter" => Key.Enter, "NumpadEnter" => Key.KpEnter,
                "Insert" => Key.Insert, "Delete" => Key.Delete, "Home" => Key.Home, "End" => Key.End, "PageUp" => Key.Pageup, "PageDown" => Key.Pagedown,
                "ArrowLeft" => Key.Left, "ArrowRight" => Key.Right, "ArrowUp" => Key.Up, "ArrowDown" => Key.Down,
                "ShiftLeft" or "ShiftRight" => Key.Shift, "ControlLeft" or "ControlRight" => Key.Ctrl, "AltLeft" or "AltRight" => Key.Alt,
                "MetaLeft" or "MetaRight" => Key.Meta, "CapsLock" => Key.Capslock, "Space" => Key.Space,
                "Minus" => Key.Minus, "Equal" => Key.Equal, "BracketLeft" => Key.Bracketleft, "BracketRight" => Key.Bracketright,
                "Backslash" => Key.Backslash, "Semicolon" => Key.Semicolon, "Quote" => Key.Apostrophe, "Comma" => Key.Comma,
                "Period" => Key.Period, "Slash" => Key.Slash, "Backquote" => Key.Quoteleft,
                "NumpadAdd" => Key.KpAdd, "NumpadSubtract" => Key.KpSubtract, "NumpadMultiply" => Key.KpMultiply,
                "NumpadDivide" => Key.KpDivide, "NumpadDecimal" => Key.KpPeriod,
                _ => Key.None,
            };
        }
    }
}
