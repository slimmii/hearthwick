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
        public bool Shown => view != null && view.Visible;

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
            view.Visible = show;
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
        /// <summary>The marks' signs, against the map's.</summary>
        const float Sign = 0.8f;
        /// <summary>How many marks on the rim say how far off they are.</summary>
        const int Told = 2;
        double since = 1e9;
        Vector3 here;
        float fwdX, fwdZ = -1f;

        /// <summary>Asks the features for their marks a few times a second, and redraws every frame.</summary>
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
            QueueRedraw();
        }

        /// <summary>A place on the ground to the minimap's frame (px from its middle, up the way the camera looks).</summary>
        Vector2 ToView(float x, float z, float range)
        {
            float dx = x - here.X, dz = z - here.Z;
            // (right on the ground is (-fwdZ, fwdX))
            return new Vector2(dx * -fwdZ + dz * fwdX, -(dx * fwdX + dz * fwdZ)) * (R / range);
        }

        /// <summary>(The world stands still behind the menu, and the feature with it: the map steps aside as the plaque does.)</summary>
        public override void _Process(double delta) { if (Visible && GetTree().Paused) Visible = false; }

        public override void _Draw()
        {
            var tex = World.Feature<MapFeature>()?.Glance;
            if (tex == null) return;
            float range = Feature.Range;
            var vp = GetViewportRect().Size;
            var c = new Vector2(vp.X - Right - R, Top + R);
            // the frame, then the sheet cut round: a polygon whose corners look up the sheet where they lie on the ground
            DrawCircle(c, R + 7f, UiTheme.Cream);
            const int N = 64;
            var pts = new Vector2[N]; var uvs = new Vector2[N];
            float w = 2 * WorldLayout.HalfSize, tall = WorldLayout.MaxZ - WorldLayout.MinZ;
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.Tau * i / N;
                var s = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
                pts[i] = c + s;
                // (back from the frame to the ground: right * sx - fwd * sy)
                float m = range / R, gx = here.X + (-fwdZ * s.X - fwdX * s.Y) * m, gz = here.Z + (fwdX * s.X - fwdZ * s.Y) * m;
                uvs[i] = new Vector2((gx + WorldLayout.HalfSize) / w, (gz - WorldLayout.MinZ) / tall);
            }
            DrawPolygon(pts, new[] { Colors.White }, uvs, tex);
            DrawArc(c, R, 0, Mathf.Tau, N, UiTheme.Brown, 3f, true);
            DrawArc(c, R + 7f, 0, Mathf.Tau, N, UiTheme.Brown, 2f, true);

            var font = GetThemeDefaultFont();
            // north on the rim
            {
                var n = ToView(here.X, here.Z - 1f, 1f).Normalized() * (R + 0.5f);
                DrawCircle(c + n, 9f, UiTheme.Ink);
                var sz = font.GetStringSize("N", HorizontalAlignment.Left, -1, 13);
                DrawString(UiTheme.Bold, c + n + new Vector2(-sz.X * 0.5f, 4.5f), "N", HorizontalAlignment.Left, -1, 13, UiTheme.Cream);
            }

            // the marks: inside, where they are (the other players last, below); beyond the rim, on it toward them with how
            // far (the nearest of those that stand together on the rim)
            var rim = new List<(Vector2 At, Pin Pin)>();
            var players = new List<(Vector2 At, Pin Pin)>();
            for (int i = Pins.Count - 1; i >= 0; i--)
            {
                var p = Pins[i];
                var v = ToView(p.At.X, p.At.Z, range);
                if (v.Length() <= R - 9f)
                {
                    if (p.Sign == MapSign.Player) players.Add((c + v, p));
                    else MapCanvas.DrawSign(this, c + v, p.Sign, Sign);
                    continue;
                }
                var at = v.Normalized() * R;
                int k = rim.FindIndex(x => x.Pin.Sign == p.Sign && x.At.DistanceTo(at) < 15f);
                if (k >= 0) rim[k] = (at, p);
                else rim.Add((at, p));
            }
            // (the farthest first, so the nearer are drawn over them, and the players' over the rest)
            rim.Sort((a, b) => (a.Pin.Sign == MapSign.Player) != (b.Pin.Sign == MapSign.Player)
                ? (a.Pin.Sign == MapSign.Player ? 1 : -1) : b.Pin.Metres.CompareTo(a.Pin.Metres));
            foreach (var (at, pin) in rim)
            {
                var dir = at.Normalized();
                var tip = c + dir * (R + 15f);
                var side = new Vector2(-dir.Y, dir.X);
                DrawColoredPolygon(new[] { tip, c + dir * (R + 7f) + side * 5f, c + dir * (R + 7f) - side * 5f }, UiTheme.Brown);
                MapCanvas.DrawSign(this, c + at, pin.Sign, Sign, pin.Tint);
            }
            // how far, inside the rim next to each sign: the players' first (who, and how far), then the nearest; one that
            // finds no room clear of those already written is moved up or down a line, or left out
            var written = new List<Rect2>();
            int told = 0;
            for (int i = rim.Count - 1; i >= 0; i--)
            {
                var (at, pin) = rim[i];
                if (pin.Sign == MapSign.Paw) continue;
                // (the nearest few only: a rim full of numbers says nothing)
                if (pin.Sign != MapSign.Player && ++told > Told) continue;
                var dir = at.Normalized();
                float metres = pin.Metres;
                string d = metres >= 1000f ? $"{metres / 1000f:0.0} km" : $"{MathF.Round(metres / 10f) * 10f:0} m";
                if (pin.Sign == MapSign.Player && !string.IsNullOrEmpty(pin.Label)) d = $"{pin.Label} {d}";
                const int size = 11;
                var sz = font.GetStringSize(d, HorizontalAlignment.Left, -1, size);
                // (as far in as the text is wide or tall along the way in)
                float inward = 13f + MathF.Abs(dir.X) * sz.X * 0.5f + MathF.Abs(dir.Y) * size * 0.5f;
                var foot = c + at - dir * inward + new Vector2(-sz.X * 0.5f, size * 0.4f);
                Rect2? place = null;
                float line = (foot.Y < c.Y ? 1f : -1f) * (size + 2f);   // (toward the middle first)
                foreach (float dy in new[] { 0f, line, 2f * line, -line })
                {
                    var r = new Rect2(foot + new Vector2(0f, dy - size), new Vector2(sz.X, size + 3f));
                    if (!written.Exists(w => w.Intersects(r))) { place = r; break; }
                }
                if (place is not Rect2 spot) continue;
                written.Add(spot);
                foot = spot.Position + new Vector2(0f, size);
                DrawStringOutline(font, foot, d, HorizontalAlignment.Left, -1, size, 4, UiTheme.Cream);
                DrawString(font, foot, d, HorizontalAlignment.Left, -1, size, UiTheme.Ink);
            }

            // the other players, over every other sign, each with the way they face and their name under them
            foreach (var (at, p) in players)
            {
                Vector2? facing = float.IsNaN(p.Yaw) ? null : ToView(here.X - Mathf.Sin(p.Yaw), here.Z - Mathf.Cos(p.Yaw), 1f);
                MapCanvas.DrawSign(this, at, p.Sign, Sign, p.Tint, facing);
            }
            foreach (var (at, p) in players)
            {
                if (string.IsNullOrEmpty(p.Label)) continue;
                const int ns = 11;
                var sz = font.GetStringSize(p.Label, HorizontalAlignment.Left, -1, ns);
                var foot = at + new Vector2(-sz.X * 0.5f, 10f * Sign + ns + 1f);
                DrawStringOutline(font, foot, p.Label, HorizontalAlignment.Left, -1, ns, 4, UiTheme.Cream);
                DrawString(font, foot, p.Label, HorizontalAlignment.Left, -1, ns, UiTheme.Ink);
            }

            // you, an arrow the way you face
            float yaw = World.Player.Facing;
            var fwd = ToView(here.X - Mathf.Sin(yaw), here.Z - Mathf.Cos(yaw), 1f).Normalized();
            var right = new Vector2(-fwd.Y, fwd.X);
            var arrow = new[] { c + fwd * 10f, c - fwd * 6f + right * 6.5f, c - fwd * 3f, c - fwd * 6f - right * 6.5f };
            DrawColoredPolygon(arrow, Colors.White);
            DrawPolyline(new[] { arrow[0], arrow[1], arrow[2], arrow[3], arrow[0] }, UiTheme.Ink, 1.8f, true);
        }
    }
}
