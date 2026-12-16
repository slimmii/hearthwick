// The minimap (O: near, far, off): a round window on the map's painted sheet (UI/MapFeature.cs) under the clock, turned
// with the camera so up is the way one looks, an N on its rim. On it the same marks as on the map (IMapMarks: the
// traders' wagons, Nerissa's shack, the sunken places, the stars, one's pets); a mark beyond its edge sits on the rim in
// its direction with how far it is, so a wagon or a star can be found by walking toward it. Nothing is sent or saved
// but the choice of near, far or off (user://settings.cfg, as the language is).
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
                Mode = (Mode + 1) % 3;
                var cfg = new ConfigFile();
                cfg.Load(File);
                cfg.SetValue("hud", "minimap", Mode);
                cfg.Save(File);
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
        /// <summary>The minimap's radius on screen (px), and its middle's gap from the window's top right corner.</summary>
        const float R = 92f, Right = 22f, Top = 66f;
        public const float Reach = Top + 2 * R + 22f;
        /// <summary>A mark, nearest first: where it is, its sign, its label, how far off.</summary>
        public readonly record struct Pin(Vector3 At, MapSign Sign, string Label, float Metres);
        public readonly List<Pin> Pins = new();
        /// <summary>How far down the window the minimap reaches while it shows (px), else 0: what goes in the top right
        /// corner keeps under it (the journal's slips).</summary>
        public static float Bottom;
        /// <summary>The marks' signs, against the map's.</summary>
        const float Sign = 0.8f;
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
                            Pins.Add(new Pin(mk.At, mk.Sign, mk.Label, MathF.Sqrt(dx * dx + dz * dz)));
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
            float w = 2 * WorldLayout.HalfSize, tall = WorldLayout.HalfSize - WorldLayout.MinZ;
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

            // the marks: inside, where they are; beyond the rim, on it toward them with how far (the nearest of those that
            // stand together on the rim)
            var rim = new List<(Vector2 At, MapSign Sign, float Metres)>();
            for (int i = Pins.Count - 1; i >= 0; i--)
            {
                var p = Pins[i];
                var v = ToView(p.At.X, p.At.Z, range);
                if (v.Length() <= R - 9f) { MapCanvas.DrawSign(this, c + v, p.Sign, Sign); continue; }
                var at = v.Normalized() * R;
                int k = rim.FindIndex(x => x.Sign == p.Sign && x.At.DistanceTo(at) < 15f);
                if (k >= 0) rim[k] = (at, p.Sign, p.Metres);
                else rim.Add((at, p.Sign, p.Metres));
            }
            foreach (var (at, sign, metres) in rim)
            {
                var dir = at.Normalized();
                var tip = c + dir * (R + 15f);
                var side = new Vector2(-dir.Y, dir.X);
                DrawColoredPolygon(new[] { tip, c + dir * (R + 7f) + side * 5f, c + dir * (R + 7f) - side * 5f }, UiTheme.Brown);
                MapCanvas.DrawSign(this, c + at, sign, Sign);
                if (sign == MapSign.Paw) continue;
                string d = metres >= 1000f ? $"{metres / 1000f:0.0} km" : $"{MathF.Round(metres / 10f) * 10f:0} m";
                const int size = 11;
                var sz = font.GetStringSize(d, HorizontalAlignment.Left, -1, size);
                // (inside the rim, next to the sign: as far in as the text is wide or tall along the way in)
                float inward = 13f + MathF.Abs(dir.X) * sz.X * 0.5f + MathF.Abs(dir.Y) * size * 0.5f;
                var foot = c + at - dir * inward + new Vector2(-sz.X * 0.5f, size * 0.4f);
                DrawStringOutline(font, foot, d, HorizontalAlignment.Left, -1, size, 4, UiTheme.Cream);
                DrawString(font, foot, d, HorizontalAlignment.Left, -1, size, UiTheme.Ink);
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
