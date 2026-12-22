// A debug view of sitting: run with --seat-gallery[=ids] and every seat prop (Building/Model/Seating.cs) is set out on a
// stage, a row each, three times over with a small, a middling and a big character sitting on every place of it (a
// backless seat: one place each way round), seated exactly as the game seats them (World/Seats.cs). For checking that
// nobody sinks into a seat, hovers over it or puts their legs through it.
//   ids: chair, stool, bench, bench_cushion, log_bench, picnic_table, school_desk (default all), joined with '+'
//   --seat-gallery-at=x,z        where the stage stands (default 0,-60)
//   --seat-gallery-view=deg      the camera's angle round the stage (0 from the front, 90 from the right side)
//   --seat-gallery-zoom=k, --seat-gallery-pitch=deg, --seat-gallery-focus=y
//   --seat-gallery-size=0|1|2    only the small, middling or big sitters (close-ups from the side)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("seat_gallery", 902)]
    public sealed partial class SeatGallery : Node3D, IGameFeature
    {
        GameWorld world;
        bool active;
        Vector3 camFrom, camTo;
        double held;

        static readonly (string Label, string Id, int Color)[] Kinds =
        {
            ("chair", "chair", -1), ("stool", "stool", -1), ("bench", "bench", -1), ("bench_cushion", "bench", 4), ("log_bench", "log_bench", -1),
            ("picnic_table", "picnic_table", 2), ("school_desk", "school_desk", -1),
        };

        static Appearance Look(int size, int i)
        {
            var outfits = new[] { "dress", "tunic", "robe", "armor", "apron", "farmer", "vest", "smith" };
            // (short hair, so the side view shows where the hips and the back are)
            var hairs = new[] { "short", "bun", "spiky", "bob", "short", "curly", "bun", "spiky" };
            var a = new Appearance
            {
                Name = "Sitter", Skin = i % 5, Hair = hairs[i % hairs.Length], HairColor = (i * 3) % 8, Outfit = outfits[i % outfits.Length],
                OutfitColor = (i * 5) % 12, OutfitColor2 = (i * 7 + 3) % 12, PantsColor = 13, ShoeColor = 12,
                Height = size switch { 0 => 0.85f, 1 => 1f, _ => 1.15f },
                Build = size switch { 0 => 0.85f, 1 => 1f, _ => 1.25f },
                HeadSize = size switch { 0 => 0.9f, 1 => 1.05f, _ => 1.15f },
            };
            if (i % 4 == 1) a.Extra = "cape";
            return a;
        }

        public void Init(GameWorld w)
        {
            if (!Args.Has("seat-gallery")) return;
            world = w;
            string filter = Args.Get("seat-gallery", "") ?? "";
            var want = filter.Split('+', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var kinds = Kinds.Where(k => want.Count == 0 || want.Contains(k.Label)).ToList();
            if (kinds.Count == 0) { GD.PrintErr($"[seat_gallery] nothing matches '{filter}'"); return; }
            var at = (Args.Get("seat-gallery-at", "0,-60") ?? "0,-60").Split(',');
            var origin = new Vector2(float.Parse(at[0], CultureInfo.InvariantCulture), float.Parse(at[1], CultureInfo.InvariantCulture));
            const float dx = 3.4f, dz = 3.6f;
            float width = 3 * dx, depth = kinds.Count * dz;
            float y = world.Terrain.HeightAt(origin.X, origin.Y) + 0.25f;
            var stage = new MeshBuilder();
            stage.RoundBox(new Vector3(0, -0.1f, depth * 0.5f - dz * 0.5f), new Vector3(width + 1.5f, 0.2f, depth + 1.5f), 0.06f, Palette.Hex("#e9dcc2"));
            var props = new MeshBuilder();
            int n = 0, only = (int)Args.GetFloat("seat-gallery-size", -1);
            for (int r = 0; r < kinds.Count; r++)
                for (int c = 0; c < 3; c++)
                {
                    if (only >= 0 && c != only) continue;
                    var (label, id, color) = kinds[r];
                    var pos = new Vector3(origin.X + (1 - c) * dx, y, origin.Y + r * dz);
                    var xf = new Transform3D(Basis.Identity, pos);
                    using (props.PushXf(xf)) PropMeshes.Build(props, id, color, 1 + c);
                    props.Use(Mat.Toon); props.UvScale = 1f;
                    long key = r * 10 + c;
                    Seats.AddProp(this, id, color, xf, key: key);
                    // every place once: a backless seat's first place sat on facing front, the next facing back
                    var seats = Seats.Near(pos, 2.5f).Where(s => ReferenceEquals(s.Owner, this) && s.Key.Item1 == key).ToList();
                    foreach (var g in seats.GroupBy(s => s.Key.Item2))
                    {
                        var s = g.FirstOrDefault(x => x.Turned == (g.Key % 2 == 1 && g.Count() > 1)) ?? g.First();
                        var rig = new CharacterRig { Name = $"Sitter{n}", Still = true };
                        AddChild(rig);
                        rig.Build(Look(c, r * 3 + c + n++ * 5));
                        rig.Pose = RigPose.Sit;
                        rig.SitReach = s.Reach;
                        rig.GlobalPosition = s.RigAt(rig);
                        rig.Rotation = new Vector3(0, s.Yaw, 0);
                        Seats.Claim(s, rig);
                    }
                    if (c == (only >= 0 ? only : 1))
                    {
                        var l = new Label3D
                        {
                            Text = label, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.004f, OutlineSize = 10,
                            Modulate = Colors.White, OutlineModulate = new Color(0, 0, 0, 0.85f), NoDepthTest = true,
                        };
                        AddChild(l);
                        l.GlobalPosition = pos + new Vector3(0, 1.9f, 0);
                    }
                }
            var sm = stage.ToInstance("Stage");
            AddChild(sm);
            sm.GlobalPosition = new Vector3(origin.X, y, origin.Y);
            AddChild(props.ToInstance("SeatProps"));
            GD.Print($"[seat_gallery] {kinds.Count} kinds, {n} sitters");

            float view = Mathf.DegToRad(Args.GetFloat("seat-gallery-view", 25f));
            float pitch = Mathf.DegToRad(Args.GetFloat("seat-gallery-pitch", kinds.Count > 1 ? 30f : 14f));
            float zoom = Mathf.Max(0.2f, Args.GetFloat("seat-gallery-zoom", 1f));
            float dist = (kinds.Count > 1 ? 4f + depth * 1.1f : only >= 0 ? 4f : 8.5f) / zoom;
            camTo = new Vector3(origin.X + (only >= 0 ? (1 - only) * dx : 0f), y + Args.GetFloat("seat-gallery-focus", 0.7f), origin.Y + depth * 0.5f - dz * 0.5f);
            var dir = new Vector3(Mathf.Sin(view), 0, -Mathf.Cos(view));
            camFrom = camTo + dir * (Mathf.Cos(pitch) * dist) + Vector3.Up * (Mathf.Sin(pitch) * dist);
            active = true;
            GameWorld.Current.AfterStart(Apply);
        }

        void Apply() => world?.Cam?.Shot(camFrom, camTo);

        public override void _Process(double delta)
        {
            if (!active || world == null || world.Mode != GameMode.Play) return;
            held += delta;
            if (held < 4.0) Apply();
        }

        public override void _ExitTree() => Seats.RemoveOf(this);
    }
}
