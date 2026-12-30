// The MCP tools that are not tied to a feature: state, screenshots, input, the player, the camera, time, the UI, saving.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Mcp
{
    public static class CoreTools
    {
        public static void Register(McpRegistry r)
        {
            r.AddSync("game_state", "Where everything is: mode, player (position, facing, riding, swimming, appearance name), camera, time of day, " +
                "the interaction in focus, features, and what each feature reports (lots, horses...).", S.Object(), (c, a) =>
            {
                var w = c.W;
                var p = w.Player;
                var o = new JsonObject
                {
                    ["game"] = GameInfo.Title, ["version"] = GameInfo.Version,
                    ["mode"] = w.Mode.ToString(), ["paused"] = w.GetTree().Paused,
                    ["player"] = new JsonObject
                    {
                        ["name"] = p.Appearance.Name, ["position"] = McpCtx.V3(p.GlobalPosition), ["facing_deg"] = Math.Round(Mathf.RadToDeg(p.Facing), 1),
                        ["riding"] = p.Riding?.Name.ToString(), ["swimming"] = p.Swimming, ["on_floor"] = p.IsOnFloor(),
                        ["ground_height"] = Math.Round(w.Terrain.HeightAt(p.GlobalPosition), 2),
                    },
                    ["camera"] = new JsonObject
                    {
                        ["mode"] = w.Cam.Mode.ToString(), ["position"] = McpCtx.V3(w.Cam.Camera.GlobalPosition),
                        ["yaw_deg"] = Math.Round(Mathf.RadToDeg(w.Cam.Yaw), 1), ["pitch_deg"] = Math.Round(Mathf.RadToDeg(w.Cam.Pitch), 1), ["distance"] = Math.Round(w.Cam.Distance, 2),
                    },
                    ["time"] = new JsonObject { ["clock"] = w.Time.Clock, ["hour"] = Math.Round(w.Time.Hour, 2), ["day"] = w.Time.Day, ["frozen"] = w.Time.Frozen },
                    ["focus"] = w.Focus?.InteractPrompt,
                    // what the HUD offers now (Core/PlayerActions.cs), as "[E] Talk to Wren"
                    ["actions"] = new JsonArray(PlayerActions.Collect(w).Select(x => (JsonNode)x.ToString()).ToArray()),
                    ["in_reach"] = w.InReach.Count,
                    ["features"] = new JsonArray(FeatureCatalog.All.Select(e => (JsonNode)e.Id).ToArray()),
                    ["fps"] = Engine.GetFramesPerSecond(),
                    ["stream_viewers"] = Stream.StreamHost.Current?.Viewers ?? 0,
                };
                foreach (var f in w.Features)
                    if (f is IMcpState s)
                    {
                        try { o[s.StateKey] = s.McpState(); } catch (Exception e) { o[s.StateKey] = "error: " + e.Message; }
                    }
                return McpToolResult.Json(o);
            });

            r.Add("get_screenshot", "The game window as a PNG image. hide_ui hides the HUD and menus for the shot; max_width scales it down " +
                "(default 1280); path also saves it.", S.Object(
                    ("max_width", S.Int("Largest width in pixels (default 1280).", 64, 4096)),
                    ("hide_ui", S.Bool("Hide the UI for this shot.")),
                    ("path", S.Str("Also save the PNG here."))), async (c, a) =>
                {
                    bool hide = a.Bool("hide_ui", false);
                    var ui = UiRoot.Instance;
                    bool was = ui?.Visible ?? true;
                    if (hide && ui != null) { ui.Visible = false; await c.Frames(2); }
                    await c.Frames(1);
                    var img = c.M.Screenshot(a.Str("path"));
                    if (hide && ui != null) ui.Visible = was;
                    int maxW = a.Int("max_width", 1280);
                    if (img.GetWidth() > maxW) img.Resize(maxW, (int)(img.GetHeight() * (maxW / (float)img.GetWidth())), Image.Interpolation.Lanczos);
                    var png = img.SavePngToBuffer();
                    return new McpToolResult().AddImage(png, "image/png").AddText($"{img.GetWidth()}x{img.GetHeight()}");
                });

            r.Add("input_hold", "Holds input actions for some seconds, like pressing keys (move_forward, move_back, move_left, move_right, " +
                "jump, sprint, walk, interact, cam_left, cam_right, whistle, emote, customize, cancel, rotate, level_up, level_down). " +
                "Waits until released unless wait=false; returns where the player ended up.", S.Object(
                    ("actions", S.Arr("Action names.", S.Str("action"))),
                    ("seconds", S.Num("How long (default 1).", 0.02, 60)),
                    ("wait", S.Bool("Wait until released (default true)."))), async (c, a) =>
                {
                    var acts = a.StrList("actions") ?? throw new McpToolException("missing actions");
                    double s = a.Num("seconds", 1);
                    foreach (var act in acts)
                    {
                        if (!InputMap.HasAction(act)) throw new McpToolException($"unknown action '{act}' (one of {string.Join(", ", InputMap.GetActions().Where(x => !x.ToString().StartsWith("ui_")))})");
                        GameInput.Hold(act, s);
                    }
                    if (a.Bool("wait", true)) await c.Seconds(s + 0.1);
                    var p = c.W.Player;
                    return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(p.Here), ["focus"] = c.W.Focus?.InteractPrompt, ["mode"] = c.W.Mode.ToString() });
                }, mutates: true);

            r.Add("input_tap", "Taps actions once (pressed for two frames, as input events like a key: e.g. interact, jump, cancel opens the menu).", S.Object(
                ("actions", S.Arr("Action names.", S.Str("action")))), async (c, a) =>
                {
                    foreach (var act in a.StrList("actions") ?? new List<string>())
                    {
                        if (!InputMap.HasAction(act)) throw new McpToolException($"unknown action '{act}'");
                        // as real input events (like a key), so screens that listen for events see them too (Esc opens the menu)
                        Input.ParseInputEvent(new InputEventAction { Action = act, Pressed = true, Strength = 1f });
                        await c.Frames(2);
                        Input.ParseInputEvent(new InputEventAction { Action = act, Pressed = false });
                        await c.Frames(2);
                    }
                    return McpToolResult.Json(new JsonObject { ["mode"] = c.W.Mode.ToString(), ["focus"] = c.W.Focus?.InteractPrompt });
                }, mutates: true);

            r.Add("player_teleport", "Moves the player (or the ridden horse) to a point [x, z] (on the ground) or [x, y, z], or to a lot " +
                "(in front of its sign). facing_deg turns the player (0 = north / -z, 90 = west).", S.Object(
                    ("point", S.Arr("[x, z] or [x, y, z].", S.Num("coordinate"))),
                    ("lot", S.Str("A lot id (lot_list).")),
                    ("facing_deg", S.Num("Facing, degrees."))), async (c, a) =>
                {
                    var w = c.W;
                    Vector3 p;
                    float? facing = a.OptNum("facing_deg") is double fd ? Mathf.DegToRad((float)fd) : null;
                    if (a.Has("lot"))
                    {
                        var site = World.WorldLayout.FindLot(a.Str("lot")) ?? w.Feature<Building.LotsFeature>()?.Find(a.Str("lot"))?.Site ?? throw new McpToolException("unknown lot " + a.Str("lot"));
                        if (site.Halls && Dwarves.Model.HallsPlan.Get(w.HF) is { } halls && w.Feature<Building.LotsFeature>()?.Find(site.Id) is { } home)
                        {
                            // (in the dwarves' halls, under the mountain)
                            p = home.ToGlobal(new Vector3(site.Width * World.WorldLayout.Tile * 0.5f - 1.6f, 0.1f, -2.2f));
                            if (w.Player.Riding != null) throw new McpToolException("not on horseback");
                            w.Player.Teleport(p, facing ?? home.GlobalRotation.Y + Mathf.Pi);
                            return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(w.Player.GlobalPosition) });
                        }
                        var fr = World.WorldLayout.FrontDir(site.Turns);
                        var (ex, ez) = World.WorldLayout.LotExtent(site);
                        float off = ((site.Turns & 1) == 0 ? ez : ex) * 0.5f + 2.2f;
                        // in front of the lot, by its sign (a little left of the middle, seen from the road)
                        var left = new World.P2(fr.Z, -fr.X);
                        p = w.Terrain.OnGround(site.Center.X + fr.X * off + left.X * 2.4f, site.Center.Z + fr.Z * off + left.Z * 2.4f);
                        facing ??= Mathf.Atan2(fr.X, fr.Z);
                    }
                    else p = c.Point(a, "point");
                    p += Vector3.Up * 0.1f;
                    if (w.Player.Riding is Carriages.Carriage) w.Feature<Carriages.CarriagesFeature>().GetOut();
                    if (w.Player.Riding is Horses.Horse mount) mount.StandAt(p, facing ?? mount.Yaw, 0f);
                    else if (w.Player.Riding is Node3D horse) horse.GlobalPosition = p; else w.Player.Teleport(p, facing);
                    if (facing.HasValue) { w.Player.Facing = facing.Value; w.Cam.Yaw = facing.Value; }
                    w.Cam.Snap();
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["position"] = McpCtx.V3(w.Player.GlobalPosition) });
                }, mutates: true);

            r.AddSync("appearance_options", "The character customisation choices (style ids per part, palette sizes).", S.Object(), (c, a) =>
            {
                JsonArray Ids(string[] ids) => new(ids.Select(i => (JsonNode)i).ToArray());
                return McpToolResult.Json(new JsonObject
                {
                    ["hair"] = Ids(CharacterParts.Hair.Ids), ["eyes"] = Ids(CharacterParts.Eyes.Ids), ["brows"] = Ids(CharacterParts.Brows.Ids),
                    ["mouth"] = Ids(CharacterParts.Mouths.Ids), ["nose"] = Ids(CharacterParts.Noses.Ids), ["hat"] = Ids(CharacterParts.Hats.Ids),
                    ["outfit"] = Ids(CharacterParts.Outfits.Ids), ["extra"] = Ids(CharacterParts.Extras.Ids),
                    ["tail"] = Ids(CharacterParts.Tails.Ids), ["tail_pattern"] = Ids(CharacterParts.TailPatterns.Ids),
                    ["mer_top"] = Ids(CharacterParts.MerTops.Ids), ["mer_head"] = Ids(CharacterParts.MerHeads.Ids),
                    ["palettes"] = new JsonObject
                    {
                        ["skin"] = Art.Palette.Skin.Length, ["hair_color"] = Art.Palette.Hair.Length, ["eye_color"] = Art.Palette.Eyes.Length,
                        ["fabric (outfit_color, outfit_color2, pants_color, shoe_color, hat_color, extra_color)"] = Art.Palette.Fabric.Length,
                        ["sea (tail_color, tail_color2, fin_color, mer_top_color, mer_head_color: the look as a mermaid)"] = Art.Palette.Sea.Length,
                    },
                    ["sliders"] = "height 0.9..1.1, build 0.85..1.2, head_size 0.9..1.15",
                });
            });

            r.AddSync("player_appearance", "Gets the player's look, or changes it: pass any appearance fields (as returned), e.g. " +
                "{\"hair\": \"braid\", \"hair_color\": 4}; random=true rolls a new look (seed optional).", S.Object(
                    ("set", S.Any("Appearance fields to change (object).")),
                    ("random", S.Bool("Roll a random look.")),
                    ("seed", S.Int("Seed for random."))), (c, a) =>
                {
                    var p = c.W.Player;
                    if (a.Bool("random", false))
                        p.SetAppearance(p.Appearance.Another(a.OptInt("seed") is int sd ? new Random(sd) : new Random()));
                    if (a.Obj("set") is JsonObject set) p.SetAppearance(p.Appearance.With(set));
                    return McpToolResult.Json(p.Appearance.ToJson());
                }, mutates: true);

            r.Add("camera_set", "The follow camera's angle around the player (yaw_deg: 0 = camera south of the player looking north, " +
                "90 = camera east... ), pitch_deg (above the horizon), distance; or a fixed shot with from=[x,y,z] and at=[x,z]|[x,y,z]; " +
                "follow=true returns to following the player.", S.Object(
                    ("yaw_deg", S.Num("Yaw.")), ("pitch_deg", S.Num("Pitch.", -20, 85)), ("distance", S.Num("Distance.", 1, 400)),
                    ("from", S.Arr("Fixed shot: camera position [x, y, z].", S.Num("c"))), ("at", S.Arr("Fixed shot: look at.", S.Num("c"))),
                    ("follow", S.Bool("Back to the follow camera."))), async (c, a) =>
                {
                    var cam = c.W.Cam;
                    if (a.Has("from"))
                    {
                        var from = c.Point(a, "from");
                        var at = a.Has("at") ? c.Point(a, "at") : c.W.Player.GlobalPosition + Vector3.Up;
                        cam.Shot(from, at);
                    }
                    else
                    {
                        if (a.Bool("follow", false) && c.W.Mode == GameMode.Play) cam.Mode = CamMode.Follow;
                        if (a.OptNum("yaw_deg") is double y) cam.Yaw = Mathf.DegToRad((float)y);
                        if (a.OptNum("pitch_deg") is double pt) cam.Pitch = Mathf.DegToRad((float)pt);
                        if (a.OptNum("distance") is double d) cam.Distance = (float)d;
                        cam.Snap();
                    }
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["mode"] = cam.Mode.ToString(), ["position"] = McpCtx.V3(cam.Camera.GlobalPosition) });
                }, mutates: true);

            r.AddSync("time_set", "Sets the time of day (hour 0..24), the clock speed (minutes_per_hour, default 1) or freezes it.", S.Object(
                ("hour", S.Num("Hour of the day.", 0, 24)), ("minutes_per_hour", S.Num("Real minutes per game hour.", 0.01, 600)), ("frozen", S.Bool("Stop the clock.")),
                ("time_scale", S.Num("Game speed (Engine.TimeScale): 0.1 = slow motion for looking at animations, 1 = normal.", 0.01, 4))), (c, a) =>
                {
                    var t = c.W.Time;
                    if (a.OptNum("time_scale") is double ts) Engine.TimeScale = ts;
                    if (a.OptNum("hour") is double h) t.SetHour((float)h);
                    if (a.OptNum("minutes_per_hour") is double m) t.MinutesPerHour = (float)m;
                    if (a.OptBool("frozen") is bool f) t.Frozen = f;
                    return McpToolResult.Json(new JsonObject { ["clock"] = t.Clock, ["frozen"] = t.Frozen, ["minutes_per_hour"] = t.MinutesPerHour, ["time_scale"] = Engine.TimeScale });
                }, mutates: true);

            r.AddSync("ui_list", "The visible UI widgets (buttons, toggles, text fields, sliders) with their path and text.", S.Object(
                ("filter", S.Str("Only widgets whose text contains this."))), (c, a) =>
                {
                    string filter = a.Str("filter");
                    var arr = new JsonArray();
                    foreach (var (ctrl, path) in Widgets())
                    {
                        string text = TextOf(ctrl);
                        if (filter != null && (text == null || !text.Contains(filter, StringComparison.OrdinalIgnoreCase))) continue;
                        var o = new JsonObject { ["path"] = path, ["type"] = ctrl.GetClass(), ["text"] = text };
                        if (ctrl is BaseButton bb && bb.ToggleMode) o["pressed"] = bb.ButtonPressed;
                        if (ctrl is BaseButton { Disabled: true }) o["disabled"] = true;
                        if (ctrl is Godot.Range rg) { o["value"] = rg.Value; o["min"] = rg.MinValue; o["max"] = rg.MaxValue; }
                        arr.Add(o);
                    }
                    return McpToolResult.Json(new JsonObject { ["widgets"] = arr });
                });

            r.Add("ui_click", "Presses a UI button by its text (exact, else contains; index picks among equal ones) or path (ui_list). " +
                "For a text field pass text to type; for a slider pass value.", S.Object(
                    ("text", S.Str("Button text.")), ("path", S.Str("Widget path.")), ("index", S.Int("Which match (default 0).")),
                    ("set_text", S.Str("Text for a LineEdit.")), ("value", S.Num("Value for a slider."))), async (c, a) =>
                {
                    var list = Widgets().ToList();
                    string text = a.Str("text"), path = a.Str("path");
                    var matches = path != null ? list.Where(x => x.Path == path).ToList()
                        : list.Where(x => string.Equals(TextOf(x.C)?.Trim(), text?.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                    // (in another language a button's English text still finds it)
                    if (matches.Count == 0 && text != null && !Loc.English)
                        matches = list.Where(x => string.Equals(TextOf(x.C)?.Trim(), Loc.T(text.Trim()), StringComparison.OrdinalIgnoreCase)).ToList();
                    if (matches.Count == 0 && text != null) matches = list.Where(x => TextOf(x.C)?.Contains(text, StringComparison.OrdinalIgnoreCase) == true).ToList();
                    int idx = a.Int("index", 0);
                    if (matches.Count <= idx) throw new McpToolException($"no visible widget '{text ?? path}' (ui_list shows them)");
                    var ctrl = matches[idx].C;
                    if (ctrl is LineEdit le) { le.Text = a.Str("set_text") ?? ""; le.EmitSignal(LineEdit.SignalName.TextChanged, le.Text); }
                    else if (ctrl is Godot.Range rg && a.Has("value")) rg.Value = a.Num("value", rg.Value);
                    else if (ctrl is BaseButton bb)
                    {
                        if (bb.ToggleMode) bb.ButtonPressed = !bb.ButtonPressed;
                        else bb.EmitSignal(BaseButton.SignalName.Pressed);
                    }
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject { ["clicked"] = matches[idx].Path, ["mode"] = c.W.Mode.ToString() });
                }, mutates: true);

            r.Add("pointer", "The mouse, as real input events (UI and build tools react as to a person): action move / click / drag / " +
                "down / up / right_drag / wheel, at screen pixels (screen: [[x, y], ...]) or world points (world: [[x, y, z], ...]); a drag goes " +
                "through all points over `seconds`.", S.Object(
                    ("action", S.Str("move | click | drag | down | up | right_drag | wheel", "move", "click", "drag", "down", "up", "right_drag", "wheel")),
                    ("notches", S.Num("wheel: how far, down positive, up negative (default 1).", -50, 50)),
                    ("screen", S.Arr("Screen points [x, y].", S.Any("point"))), ("world", S.Arr("World points [x, y, z].", S.Any("point"))),
                    ("seconds", S.Num("Drag duration (default 0.4).", 0, 10))), async (c, a) =>
                {
                    var pts = new List<Vector2>();
                    if (a.Arr("screen") is JsonArray sa) foreach (var n in sa) { var (x, y) = McpArgs.Point(n, "screen"); pts.Add(UiScale.FromWindow(new Vector2((float)x, (float)y))); }
                    if (a.Arr("world") is JsonArray wa)
                        foreach (var n in wa)
                        {
                            if (n is not JsonArray v || v.Count != 3) throw new McpToolException("world points are [x, y, z]");
                            pts.Add(c.W.Cam.Camera.UnprojectPosition(new Vector3((float)v[0], (float)v[1], (float)v[2])));
                        }
                    if (pts.Count == 0) throw new McpToolException("give screen or world points");
                    if (a.Str("action") == "wheel")
                    {
                        Motion(pts[0], 0); await c.Frames(2);
                        int n = (int)Math.Round(a.Num("notches", 1));
                        var way = n < 0 ? MouseButton.WheelUp : MouseButton.WheelDown;
                        for (int i = 0; i < Math.Abs(n); i++) { Button(pts[0], way, true); Button(pts[0], way, false); await c.Frames(1); }
                        await c.Frames(2);
                    }
                    else await Pointer(c, a.Str("action", "click"), pts, a.Num("seconds", 0.4));
                    return McpToolResult.Json(new JsonObject { ["points"] = new JsonArray(pts.Select(UiScale.ToWindow).Select(p => (JsonNode)new JsonArray(Math.Round(p.X), Math.Round(p.Y))).ToArray()), ["mode"] = c.W.Mode.ToString() });
                }, mutates: true);

            r.AddSync("game_save", "Saves the game (to the save file, or to memory with --save=memory).", S.Object(), (c, a) =>
            {
                SaveSystem.Save(c.W);
                return McpToolResult.Text("saved to " + (SaveSystem.InMemory ? "memory" : SaveSystem.Path));
            }, mutates: true);

            r.Add("game_new", "Starts a new game right away (skips the creator) with a random look (seed) or the current one.", S.Object(
                ("seed", S.Int("Look seed.")), ("keep_look", S.Bool("Keep the current look."))), async (c, a) =>
                {
                    var look = a.Bool("keep_look", false) ? c.W.Player.Appearance : Appearance.Random(a.OptInt("seed") is int s ? new Random(s) : new Random());
                    c.W.GetTree().Paused = false;
                    UiRoot.Instance.Pause.Visible = false;
                    await c.M.StartNewGame(look);
                    await c.Frames(5);
                    return McpToolResult.Json(new JsonObject { ["mode"] = c.W.Mode.ToString(), ["player"] = look.Name });
                }, mutates: true);

            r.Add("wait", "Waits some seconds of game time (things move, the clock runs). An agent stops waiting when someone speaks to it.",
                S.Object(("seconds", S.Num("Seconds.", 0, 120))), async (c, a) =>
            {
                var heard = Agents.AgentMode.Active ? Agents.AgentFeature.Instance : null;
                long since = heard?.Seq ?? 0;
                // (the frames' own time, so it holds under time_scale and in a recording, --write-movie, too)
                double left = a.Num("seconds", 1);
                while (left > 0)
                {
                    if (heard?.SpokenTo(since) == true) return McpToolResult.Text("someone spoke to you: stopped waiting");
                    ulong was = Godot.Time.GetTicksMsec();
                    await c.Frames(1);
                    double dt = c.W.GetProcessDeltaTime();
                    left -= dt > 0 ? dt : (Godot.Time.GetTicksMsec() - was) / 1000.0; // (paused: the clock on the wall)
                }
                return McpToolResult.Text("ok");
            });
        }


        static Vector2 lastPointer;

        static void Motion(Vector2 p, MouseButtonMask mask)
        {
            // (the interface's units to the window's pixels)
            Vector2 px = UiScale.ToWindow(p), was = UiScale.ToWindow(lastPointer);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = px, GlobalPosition = px, Relative = px - was, ButtonMask = mask });
            lastPointer = p;
        }

        static void Button(Vector2 p, MouseButton b, bool down)
        {
            var px = UiScale.ToWindow(p);
            Input.ParseInputEvent(new InputEventMouseButton { Position = px, GlobalPosition = px, ButtonIndex = b, Pressed = down, ButtonMask = down ? (b == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Left) : 0 });
        }

        /// <summary>Injects pointer input (shared by the build tools' MCP helpers).</summary>
        public static async Task Pointer(McpCtx c, string action, List<Vector2> pts, double seconds)
        {
            var btn = action == "right_drag" ? MouseButton.Right : MouseButton.Left;
            var mask = btn == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Left;
            switch (action)
            {
                case "move": foreach (var p in pts) { Motion(p, 0); await c.Frames(2); } break;
                case "down": Motion(pts[0], 0); await c.Frames(2); Button(pts[0], btn, true); await c.Frames(2); break;
                case "up": Motion(pts[^1], mask); await c.Frames(2); Button(pts[^1], btn, false); await c.Frames(2); break;
                case "click":
                    foreach (var p in pts) { Motion(p, 0); await c.Frames(2); Button(p, btn, true); await c.Frames(2); Button(p, btn, false); await c.Frames(3); }
                    break;
                default:
                {
                    Motion(pts[0], 0); await c.Frames(2);
                    Button(pts[0], btn, true); await c.Frames(2);
                    int steps = Math.Max(2, (int)(seconds * 30));
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = (float)i / steps * (pts.Count - 1);
                        int k = Math.Min((int)t, pts.Count - 2);
                        var p = pts.Count == 1 ? pts[0] : pts[k].Lerp(pts[k + 1], t - k);
                        Motion(p, mask);
                        await c.Frames(1);
                    }
                    Button(pts[^1], btn, false); await c.Frames(3);
                    break;
                }
            }
        }

        static string TextOf(Control c) => c switch
        {
            Button b => b.HasMeta("called") ? (string)b.GetMeta("called") : string.IsNullOrEmpty(b.Text) ? b.TooltipText : b.Text,
            LineEdit le => le.Text,
            Label l => l.Text,
            _ => c.TooltipText,
        };

        static IEnumerable<(Control C, string Path)> Widgets()
        {
            var root = UiRoot.Instance?.Root;
            if (root == null) yield break;
            var stack = new Stack<(Node, string)>();
            stack.Push((root, "Root"));
            while (stack.Count > 0)
            {
                var (n, path) = stack.Pop();
                if (n is CanvasItem ci && !ci.IsVisibleInTree()) continue;
                if (n is BaseButton or LineEdit or Godot.Range) yield return ((Control)n, path);
                var kids = n.GetChildren();
                for (int i = kids.Count - 1; i >= 0; i--) stack.Push((kids[i], path + "/" + kids[i].Name));
            }
        }
    }

    /// <summary>A feature that adds a section to game_state.</summary>
    public interface IMcpState
    {
        string StateKey { get; }
        JsonNode McpState();
    }
}
