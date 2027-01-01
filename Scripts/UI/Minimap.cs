// The minimap (O: near, far, off): a round window on the map's painted sheet (UI/MapFeature.cs) under the plaque with the
// hour and the place's name (UI/Hud.cs), turned
// with the camera so up is the way one looks, an N on its rim. On it the same marks as on the map (IMapMarks: the
// traders' wagons, Nerissa's shack, the sunken places, the stars, one's pets, the other players with their names); a mark
// beyond its edge sits on the rim in its direction with how far it is, so a wagon, a star or a friend can be found by
// walking toward it. Nothing is sent or saved but the choice of near, far or off (user://settings.cfg, as the language is).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;

namespace Hearthwick.UI
{
    [GameFeature("minimap", 331)]
    public sealed partial class MinimapFeature : Node, IGameFeature, IActionSource, IMcpState
    {
        public const string Action = "minimap";
        const string File = "user://settings.cfg";
        /// <summary>How far the minimap sees, from its middle to its rim (metres), near and far; off is the third.</summary>
        public static readonly float[] Ranges = { 140f, 380f };

        GameWorld world;
        MinimapView view;
        /// <summary>0 near, 1 far, 2 off.</summary>
        public int Mode { get; private set; }
        public float Range => Ranges[Math.Min(Mode, Ranges.Length - 1)];
        public bool Shown => view != null && view.On;

        public void Init(GameWorld w)
        {
            world = w;
            GameInput.Define(Action, Key.O);
            var cfg = new ConfigFile();
            if (cfg.Load(File) == Error.Ok) Mode = Math.Clamp((int)cfg.GetValue("hud", "minimap", 0), 0, 2);
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            string next = Mode switch { 0 => Loc.T("Minimap: farther"), 1 => Loc.T("Minimap: off"), _ => Loc.T("Minimap") };
            yield return PlayerAction.Key(Action, next, ActionSlot.Global, 11, more: true);
        }

        /// <summary>Near, far or off, kept.</summary>
        public void Choose(int mode)
        {
            Mode = Math.Clamp(mode, 0, 2);
            var cfg = new ConfigFile();
            cfg.Load(File);
            cfg.SetValue("hud", "minimap", Mode);
            cfg.Save(File);
        }

        public void Tick(double dt)
        {
            if (UiRoot.Instance == null) return;
            if (view == null)
            {
                view = new MinimapView { Name = "Minimap", Feature = this, World = world, MouseFilter = Control.MouseFilterEnum.Ignore };
                UiRoot.Instance.AddScreen(view);
            }
            if (GameInput.JustPressed(Action) && world.Mode == GameMode.Play)
            {
                Choose((Mode + 1) % 3);
            }
            var hud = UiRoot.Instance.Hud;
            bool show = Mode < 2 && world.Mode == GameMode.Play && hud.ShowHud && !hud.PageOpen() && world.Player.ControlsEnabled
                && DisplayServer.GetName() != "headless";
            view.On = show;
            MinimapView.Bottom = show ? MinimapView.Reach : 0f;
            if (show) view.Refresh(dt);
        }

        public string StateKey => "minimap";
        public JsonNode McpState()
        {
            var o = new JsonObject { ["mode"] = Mode switch { 0 => "near", 1 => "far", _ => "off" }, ["range"] = Range, ["shown"] = Shown };
            if (view != null)
            {
                var pins = new JsonArray();
                foreach (var p in view.Pins) pins.Add(new JsonObject { ["sign"] = p.Sign.ToString(), ["label"] = p.Label, ["metres"] = MathF.Round(p.Metres), ["on_rim"] = p.Metres > Range });
                o["pins"] = pins;
            }
            return o;
        }
    }

    public sealed partial class MinimapView : Control
    {
        public MinimapFeature Feature;
        public GameWorld World;
        /// <summary>The minimap's radius on screen (px), and its gap from the window's top right corner: it hangs under the
        /// middle of the HUD's plaque.</summary>
        const float R = 92f, Right = Hud.Margin + Hud.PlaqueW * 0.5f - R, Top = Hud.PlaqueBottom + 15f;
        public const float Reach = Top + 2 * R + 22f;
        /// <summary>A mark, nearest first: where it is, its sign, its label, how far off, the way it faces (NaN: none) and its colour.</summary>
        public readonly record struct Pin(Vector3 At, MapSign Sign, string Label, float Metres, float Yaw = float.NaN, Color? Tint = null);
        public readonly List<Pin> Pins = new();
        /// <summary>How far down the window the minimap reaches while it shows (px), else 0: what goes in the top right
        /// corner keeps under it (the journal's slips).</summary>
        public static float Bottom;
        /// <summary>Whether it is on the screen. It is made clear, which the renderer skips, and not hidden: what was hidden is painted anew when it comes
        /// back (Godot does so with everything), and that was hundreds of meshes each time a page closed.</summary>
        public bool On { get => on; set { if (on != value) { on = value; Modulate = value ? Colors.White : Colors.Transparent; } } }
        bool on;
        /// <summary>The marks' signs, against the map's.</summary>
        public const float Sign = 0.8f;
        /// <summary>How many marks on the rim say how far off they are.</summary>
        const int Told = 2;
        /// <summary>The size of the marks' texts (px).</summary>
        const int Small = 11;
        double since = 1e9;
        (Texture2D Sheet, Vector2 Corner, float Side)? plan;
        /// <summary>How far it sees in the halls at most: the city is some 100 m across.</summary>
        const float PlanRange = 62f;
        Vector3 here;
        float fwdX, fwdZ = -1f;

        // What it is put together from, one on top of the other. Every piece is drawn once (again only when it changes) and
        // from then on moved and turned: each circle, arc and polygon is a mesh of its own to the graphics card, and to make
        // them all anew every frame, as this once did, took a tenth of the frame.
        Node2D all;
        ShaderMaterial sheet;
        Texture2D shown;
        readonly List<MinimapPiece> fixedTo = new();   // (what stays in the middle: the frame, the sheet, the rim)
        MinimapPiece north, you;
        MinimapText letter;
        Pool<MinimapMark> inside, rim, players;
        Pool<MinimapText> distances, names;
        Vector2 middle = new(float.NaN, 0f);
        float unit;
        Font font;
        // (what lies on the rim and which players are inside, filled anew every frame)
        readonly List<(Vector2 At, Pin Pin)> onRim = new(), others = new();
        readonly List<Rect2> written = new();

        public override void _Ready()
        {
            font = GetThemeDefaultFont();
            Modulate = Colors.Transparent;
            all = new Node2D { Name = "All", Visible = false };
            AddChild(all);
            MinimapPiece Add(Action<MinimapPiece> paint, Material mat = null)
            {
                var p = new MinimapPiece { Paint = paint, Material = mat };
                all.AddChild(p);
                return p;
            }
            sheet = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/minimap.gdshader") };
            fixedTo.Add(Add(p => p.DrawCircle(Vector2.Zero, R + 7f, UiTheme.Cream)));
            fixedTo.Add(Add(p => p.DrawRect(new Rect2(-R, -R, 2 * R, 2 * R), Colors.White), sheet));
            fixedTo.Add(Add(p =>
            {
                p.DrawArc(Vector2.Zero, R, 0, Mathf.Tau, 64, UiTheme.Brown, 3f, true);
                p.DrawArc(Vector2.Zero, R + 7f, 0, Mathf.Tau, 64, UiTheme.Brown, 2f, true);
            }));
            north = Add(p => p.DrawCircle(Vector2.Zero, 9f, UiTheme.Ink));
            all.AddChild(letter = new MinimapText { Font = UiTheme.Bold, Size = 13, Ink = UiTheme.Cream, Edge = null });
            // (the marks inside, those on the rim over them, how far these are, and over all that the other players with
            // their names; within each the farthest first, so the nearer are drawn over them)
            inside = new(all); rim = new(all); distances = new(all); players = new(all); names = new(all);
            you = Add(p =>
            {
                var arrow = new[] { new Vector2(0f, -10f), new Vector2(6.5f, 6f), new Vector2(0f, 3f), new Vector2(-6.5f, 6f) };
                p.DrawColoredPolygon(arrow, Colors.White);
                p.DrawPolyline(new[] { arrow[0], arrow[1], arrow[2], arrow[3], arrow[0] }, UiTheme.Ink, 1.8f, true);
            });
        }

        /// <summary>Asks the features for their marks a few times a second, and puts everything in its place every frame.</summary>
        public void Refresh(double dt)
        {
            var pl = World.Player;
            here = pl.Here;
            var f = World.Cam.Forward;
            fwdX = f.X; fwdZ = f.Z;
            since += dt;
            if (since > 0.25)
            {
                since = 0;
                Pins.Clear();
                foreach (var feat in World.Features)
                    if (feat is IMapMarks mm)
                        foreach (var mk in mm.MapMarks(World))
                        {
                            float dx = mk.At.X - here.X, dz = mk.At.Z - here.Z;
                            Pins.Add(new Pin(mk.At, mk.Sign, mk.Label, MathF.Sqrt(dx * dx + dz * dz), mk.Yaw, mk.Tint));
                        }
                Pins.Sort((a, b) => a.Metres.CompareTo(b.Metres));
            }
            // (in the dwarves' halls a plan of the city, not the mountain over it: looked for a few times a second)
            if (since == 0) plan = World.Feature<Dwarves.HallsFeature>()?.SheetFor(here);
            var tex = plan?.Sheet ?? World.Feature<MapFeature>()?.Glance;
            all.Visible = tex != null;
            if (tex != null) Lay(tex);
        }

        /// <summary>A place on the ground to the minimap's frame (px from its middle, up the way the camera looks).</summary>
        Vector2 ToView(float x, float z, float range)
        {
            float dx = x - here.X, dz = z - here.Z;
            // (right on the ground is (-fwdZ, fwdX))
            return new Vector2(dx * -fwdZ + dz * fwdX, -(dx * fwdX + dz * fwdZ)) * (R / range);
        }

        /// <summary>(The world stands still behind the menu, and the feature with it: the map steps aside as the plaque does.)</summary>
        public override void _Process(double delta) { if (On && GetTree().Paused) On = false; }

        void Lay(Texture2D tex)
        {
            float range = plan == null ? Feature.Range : Math.Min(Feature.Range, PlanRange * (Feature.Mode + 1));
            var c = new Vector2(GetViewportRect().Size.X - Right - R, Top + R);
            if (c != middle) { middle = c; foreach (var p in fixedTo) p.Position = c; }
            // (the interface grew with the window: letters are drawn at the size they show)
            if (unit != UiScale.Unit)
            {
                unit = UiScale.Unit;
                letter.QueueRedraw();
                foreach (var t in distances.Made) t.QueueRedraw();
                foreach (var t in names.Made) t.QueueRedraw();
            }
            // the sheet, where one stands in its middle
            float w = plan?.Side ?? 2 * WorldLayout.HalfSize, tall = plan?.Side ?? WorldLayout.MaxZ - WorldLayout.MinZ;
            var corner = plan?.Corner ?? new Vector2(-WorldLayout.HalfSize, WorldLayout.MinZ);
            if (tex != shown) sheet.SetShaderParameter(Names.Of("sheet"), shown = tex);
            sheet.SetShaderParameter(Names.Of("view"), new Vector4((here.X - corner.X) / w, (here.Z - corner.Y) / tall, fwdX, fwdZ));
            sheet.SetShaderParameter(Names.Of("span"), new Vector2(range / w, range / tall));
            // north on the rim
            var n = c + ToView(here.X, here.Z - 1f, 1f).Normalized() * (R + 0.5f);
            north.Position = n;
            letter.Say("N", font);
            letter.Put(n + new Vector2(-letter.Width * 0.5f, 4.5f));

            // the marks: inside, where they are (the other players last, below); beyond the rim, on it toward them with how
            // far (the nearest of those that stand together on the rim)
            onRim.Clear(); others.Clear();
            for (int i = Pins.Count - 1; i >= 0; i--)
            {
                var p = Pins[i];
                var v = ToView(p.At.X, p.At.Z, range);
                if (v.Length() <= R - 9f)
                {
                    if (p.Sign == MapSign.Player) others.Add((c + v, p));
                    else inside.Next(MinimapMark.Key(p.Sign, null)).Put(c + v, p.Sign, null);
                    continue;
                }
                var at = v.Normalized() * R;
                int k = -1;
                for (int j = 0; j < onRim.Count && k < 0; j++) if (onRim[j].Pin.Sign == p.Sign && onRim[j].At.DistanceTo(at) < 15f) k = j;
                if (k >= 0) onRim[k] = (at, p);
                else onRim.Add((at, p));
            }
            // (the farthest first, so the nearer are drawn over them, and the players' over the rest)
            onRim.Sort((a, b) => (a.Pin.Sign == MapSign.Player) != (b.Pin.Sign == MapSign.Player)
                ? (a.Pin.Sign == MapSign.Player ? 1 : -1) : b.Pin.Metres.CompareTo(a.Pin.Metres));
            foreach (var (at, pin) in onRim) rim.Next(MinimapMark.Key(pin.Sign, pin.Tint)).Put(c + at, pin.Sign, pin.Tint, MinimapMark.Point.Out, at.Normalized());
            // how far, inside the rim next to each sign: the players' first (who, and how far), then the nearest; one that
            // finds no room clear of those already written is moved up or down a line, or left out
            written.Clear();
            int told = 0;
            for (int i = onRim.Count - 1; i >= 0; i--)
            {
                var (at, pin) = onRim[i];
                if (pin.Sign == MapSign.Paw) continue;
                // (the nearest few only: a rim full of numbers says nothing)
                if (pin.Sign != MapSign.Player && ++told > Told) continue;
                var dir = at.Normalized();
                var t = distances.Next();
                t.Say(pin.Sign == MapSign.Player ? pin.Label : null, pin.Metres, font);
                // (as far in as the text is wide or tall along the way in)
                float inward = 13f + MathF.Abs(dir.X) * t.Width * 0.5f + MathF.Abs(dir.Y) * Small * 0.5f;
                var foot = c + at - dir * inward + new Vector2(-t.Width * 0.5f, Small * 0.4f);
                if (Room(foot, t.Width, foot.Y < c.Y ? 1f : -1f) is not Rect2 spot) { distances.Back(); continue; }
                written.Add(spot);
                t.Put(spot.Position + new Vector2(0f, Small));
            }
            // the other players, over every other sign, each with the way they face and their name under them
            foreach (var (at, p) in others)
            {
                if (float.IsNaN(p.Yaw)) players.Next(MinimapMark.Key(p.Sign, p.Tint)).Put(at, p.Sign, p.Tint);
                else players.Next(MinimapMark.Key(p.Sign, p.Tint)).Put(at, p.Sign, p.Tint, MinimapMark.Point.Faces, ToView(here.X - Mathf.Sin(p.Yaw), here.Z - Mathf.Cos(p.Yaw), 1f).Normalized());
            }
            foreach (var (at, p) in others)
            {
                if (string.IsNullOrEmpty(p.Label)) continue;
                var t = names.Next();
                t.Say(p.Label, font);
                t.Put(at + new Vector2(-t.Width * 0.5f, 10f * Sign + Small + 1f));
            }
            inside.Done(); rim.Done(); distances.Done(); players.Done(); names.Done();

            // you, an arrow the way you face
            float yaw = World.Player.Facing;
            you.Transform = MinimapPiece.Toward(ToView(here.X - Mathf.Sin(yaw), here.Z - Mathf.Cos(yaw), 1f).Normalized(), c);
        }

        /// <summary>Room for a text with its foot here, or a line or two toward the middle of the minimap (which way down that is), or a
        /// line the other way; null when others are written in all of these.</summary>
        Rect2? Room(Vector2 foot, float width, float toward)
        {
            const float line = Small + 2f;
            for (int i = 0; i < 4; i++)
            {
                float dy = i switch { 0 => 0f, 1 => line, 2 => 2f * line, _ => -line } * toward;
                var r = new Rect2(foot + new Vector2(0f, dy - Small), new Vector2(width, Small + 3f));
                bool free = true;
                foreach (var w in written) if (w.Intersects(r)) { free = false; break; }
                if (free) return r;
            }
            return null;
        }

        /// <summary>Pieces of a kind on a layer of their own, made as they are needed and kept: ask for one after the other
        /// (each is drawn over those before it), then say that was all. Pieces that do not all look the same are asked for by what they
        /// look like (a key): one that looks like it already is moved to its place in the row. Were they only handed out in turn, one
        /// more mark at the front would have all those after it painted anew, some hundreds of buffers in one frame.</summary>
        sealed class Pool<T> where T : Node2D, new()
        {
            readonly Node2D layer;
            public readonly List<T> Made = new();
            readonly List<int> keys = new();
            int used, showing;

            public Pool(Node parent) { layer = new Node2D(); parent.AddChild(layer); }

            public T Next(int key = 0)
            {
                int k = used;
                while (k < keys.Count && keys[k] != key) k++;
                if (k == Made.Count)
                {
                    var t = new T { Modulate = Colors.Transparent };
                    layer.AddChild(t); Made.Add(t); keys.Add(key);
                }
                if (k != used)
                {
                    var t = Made[k];
                    Made.RemoveAt(k); keys.RemoveAt(k);
                    Made.Insert(used, t); keys.Insert(used, key);
                    layer.MoveChild(t, used);
                    // (from among those that do not show: one more of them does now)
                    if (k >= showing) { t.Modulate = Colors.White; showing++; }
                }
                else if (used >= showing) { Made[used].Modulate = Colors.White; showing++; }
                return Made[used++];
            }

            /// <summary>The last one is not needed after all.</summary>
            public void Back() => used--;

            public void Done()
            {
                // (made clear, not hidden: what was hidden is painted anew when it shows again)
                while (showing > used) Made[--showing].Modulate = Colors.Transparent;
                used = 0;
            }
        }
    }

    /// <summary>A piece of the minimap: painted once, round its own middle, then only moved and turned.</summary>
    internal partial class MinimapPiece : Node2D
    {
        public Action<MinimapPiece> Paint;
        public override void _Draw() => Paint?.Invoke(this);

        /// <summary>What is painted pointing up, there and pointing that way.</summary>
        public static Transform2D Toward(Vector2 dir, Vector2 at) => new(new Vector2(-dir.Y, dir.X), -dir, at);
    }

    /// <summary>A mark's sign (MapCanvas.DrawSign), and behind it a point: out of the rim, or the way somebody faces.</summary>
    internal sealed partial class MinimapMark : Node2D
    {
        public enum Point { None, Out, Faces }

        /// <summary>What marks that look the same have in common.</summary>
        public static int Key(MapSign s, Color? t) => t is Color c ? HashCode.Combine((int)s, c.ToRgba32()) : (int)s;

        MapSign sign = (MapSign)(-1);
        Color? tint;
        Point point;
        MinimapPiece tip;

        public void Put(Vector2 at, MapSign s, Color? t, Point p = Point.None, Vector2 dir = default)
        {
            Position = at;
            if (s != sign || t != tint) { sign = s; tint = t; QueueRedraw(); }
            if (p != point)
            {
                if (tip == null) AddChild(tip = new MinimapPiece { ShowBehindParent = true });
                point = p;
                tip.Visible = p != Point.None;
                tip.Paint = p == Point.Out
                    ? ci => ci.DrawColoredPolygon(new[] { new Vector2(0f, -15f), new Vector2(5f, -7f), new Vector2(-5f, -7f) }, UiTheme.Brown)
                    : ci => MapCanvas.DrawFacing(ci, Vector2.Zero, Vector2.Up, MinimapView.Sign);
                tip.QueueRedraw();
            }
            if (p != Point.None) tip.Transform = MinimapPiece.Toward(dir, Vector2.Zero);
        }

        public override void _Draw() { if ((int)sign >= 0) MapCanvas.DrawSign(this, Vector2.Zero, sign, MinimapView.Sign, tint); }
    }

    /// <summary>A few words on the minimap. The node itself stays where it is and draws them where they belong: letters are set on
    /// whole pixels (and quarters across), so they are written again when they get to another one.</summary>
    internal sealed partial class MinimapText : Node2D
    {
        public Font Font = ThemeDB.FallbackFont;
        public int Size = 11;
        public Color Ink = UiTheme.Ink;
        public Color? Edge = UiTheme.Cream;
        /// <summary>How wide what it says is (px).</summary>
        public float Width { get; private set; }
        string text = "", who;
        int far = -1;
        Vector2 foot, stood = new(float.NaN, 0f);

        /// <summary>What it says, measured in the given font.</summary>
        public void Say(string s, Font measure)
        {
            if (s == text) return;
            text = s; who = null; far = -1;
            Width = measure.GetStringSize(s, HorizontalAlignment.Left, -1, Size).X;
            QueueRedraw();
        }

        /// <summary>How far somebody or something is: to ten metres, from a kilometre on to a hundred.</summary>
        public void Say(string name, float metres, Font measure)
        {
            bool km = metres >= 1000f;
            int f = km ? 1_000_000 + (int)MathF.Round(metres / 100f) : (int)MathF.Round(metres / 10f) * 10;
            if (f == far && name == who) return;
            string d = km ? $"{(f - 1_000_000) / 10f:0.0} km" : $"{f} m";
            Say(string.IsNullOrEmpty(name) ? d : $"{name} {d}", measure);
            far = f; who = name;
        }

        /// <summary>Where it stands: the left end of its foot.</summary>
        public void Put(Vector2 at)
        {
            var step = new Vector2(MathF.Floor(4f * (at.X + 0.125f)), MathF.Floor(at.Y));
            if (step == stood) return;
            stood = step; foot = at;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Edge is Color e) DrawStringOutline(Font, foot, text, HorizontalAlignment.Left, -1, Size, 4, e);
            DrawString(Font, foot, text, HorizontalAlignment.Left, -1, Size, Ink);
        }
    }
}
