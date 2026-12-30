// The falls of the brooks the rivers come from (World/Headwaters.cs says where they are; the water between them is
// Terrain.BuildWater's). It is spring water: a thread of it running down the rock (Shaders/cascade.gdshader, as the queens'
// cascades at Pearlspire), with a breath of spray under a high one (Shaders/spray.gdshader), and a trickle to hear from nearby. In
// the snowy north most of a fall is frozen: strands of ice hang from the lip down the rock on either side of the thread, some of
// them down to the pool. Sketched in tools/blender_sketch/brookfall.py. The stones round them are Vegetation.Brooks'. All of it
// follows from the ground and the clock: nothing is sent or saved.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Nereids;
using Hearthwick.Nereids.Model;
using Hearthwick.SeaLife;

namespace Hearthwick.World
{
    [GameFeature("brooks", 12)]
    public sealed partial class BrooksFeature : Node3D, IGameFeature
    {
        /// <summary>From how far they are drawn; how much of that the spray is.</summary>
        const float Seen = 1000f, SprayTo = 140f;
        const float Gravity = 9.8f;

        sealed record Fall(Vector3 Foot, float Heard, float Loud);

        GameWorld world;
        readonly List<Fall> falls = new();
        /// <summary>The falls one hears at the same time, at most: the nearest.</summary>
        readonly AudioStreamPlayer3D[] sounds = new AudioStreamPlayer3D[2];
        readonly Fall[] at = new Fall[2];
        static Task<Godot.AudioStreamWav> roar;
        double since = 1.0;
        /// <summary>The ice, built off the main thread and hung up one fall a frame.</summary>
        readonly Queue<(Baked Ice, Vector3 At, float Far, string Name)> frozen = new();

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Brooks";
            if (DisplayServer.GetName() == "headless") return;
            bool plain = GraphicsFeature.Started.PlainShapes;
            var water = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/cascade.gdshader"), RenderPriority = 1 };
            water.SetShaderParameter(Names.Of("billow"), 0.22f);
            int seed = 0;
            _ = Mat.Toon;
            foreach (var b in WorldLayout.Rivers)
                foreach (var f in b.Falls)
                {
                    var rock = new Rock(w.HF, f);
                    float half = Thread(f), far = f.Drop < 6f ? Seen * 0.35f : Seen;
                    var lip = new Vector3(f.At.X, f.Top, f.At.Z);
                    void Put(string name, Mesh mesh, Material mat, Vector3 where, float far, Aabb? box)
                    {
                        var mi = new MeshInstance3D
                        {
                            Name = name + seed, Mesh = mesh, MaterialOverride = mat, Position = where, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                            VisibilityRangeEnd = far, VisibilityRangeEndMargin = far * 0.1f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
                        };
                        if (box is { } bb) mi.CustomAabb = bb;
                        AddChild(mi);
                    }
                    Put("Fall", Water(rock, half, plain ? 3 : 5, Mathf.Clamp((int)(f.Drop * (plain ? 0.6f : 1.2f)), 5, 40)), water, lip, far, null);
                    var foot = lip + rock.Way * rock.Out(0f, 0f) + Vector3.Down * f.Drop;
                    if (f.Drop > 7f)
                    {
                        float rise = 0.8f + 0.05f * f.Drop, reach = 0.9f;
                        var spray = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/spray.gdshader"), RenderPriority = 2 };
                        spray.SetShaderParameter(Names.Of("rise"), rise);
                        spray.SetShaderParameter(Names.Of("rate"), 0.5f);
                        spray.SetShaderParameter(Names.Of("dense"), 0.2f);
                        Put("Spray", PalaceCascades.Puffs(plain ? 4 : 9, reach, 0.6f, 71 + seed), spray, foot + Vector3.Up * 0.05f, SprayTo, new Aabb(new Vector3(-3f, -1f, -3f), new Vector3(6f, rise + 3f, 6f)));
                    }
                    if (WorldLayout.Snow(f.At.X, f.At.Z) > 0.5f)
                    {
                        int s = 100 + seed * 13;
                        frozen.Enqueue((new Baked(() => Ice(rock, half, s, plain)).Start(), lip, far, "Ice" + seed));
                    }
                    if (f.Drop > 1.4f) falls.Add(new Fall(foot, 16f + 1.3f * Mathf.Min(f.Drop, 25f), Mathf.LinearToDb(0.09f + 0.012f * Mathf.Min(f.Drop, 25f))));
                    seed++;
                }
            for (int i = 0; i < sounds.Length; i++)
                AddChild(sounds[i] = new AudioStreamPlayer3D { Name = "Roar" + i, UnitSize = 5f, PitchScale = 1.35f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, AttenuationFilterCutoffHz = 5000f });
        }

        /// <summary>Half how wide the water of a fall is.</summary>
        internal static float Thread(BrookFall f) => 0.22f + 0.2f * Mathf.Min(f.HalfWidth, 2.5f);

        /// <summary>The rock a fall runs down, from its lip: how far out it is, so many metres to the side and so high over the pool (from
        /// the ground's own heights).</summary>
        sealed class Rock
        {
            const int Rows = 40, Cols = 9;
            public readonly BrookFall F;
            public readonly Vector3 Way, Across;
            readonly float wide;
            readonly float[,] far = new float[Cols, Rows + 1];

            public Rock(Heightfield hf, BrookFall f)
            {
                F = f; Way = new(f.Dir.X, 0f, f.Dir.Z); Across = new(-Way.Z, 0f, Way.X);
                wide = 0.9f + 0.09f * Mathf.Min(f.Drop, 20f);
                float reach = f.To - f.From + 5f;
                for (int c = 0; c < Cols; c++)
                {
                    var side = f.At + new P2(Across.X, Across.Z) * (wide * (2f * c / (Cols - 1) - 1f));
                    int row = 0;
                    for (float x = reach; x > -2f && row <= Rows; x -= 0.1f)
                    {
                        var p = side + f.Dir * x;
                        float h = hf.Height(p.X, p.Z);
                        while (row <= Rows && h >= f.Bottom + f.Drop * row / Rows - 0.05f) far[c, row++] = x;
                    }
                    for (; row <= Rows; row++) far[c, row] = row > 0 ? far[c, row - 1] : 0f;
                }
            }

            public float Out(float u, float y)
            {
                float c = Mathf.Clamp((u / wide + 1f) * 0.5f * (Cols - 1), 0f, Cols - 1.001f), r = Mathf.Clamp(y / F.Drop * Rows, 0f, Rows - 0.001f);
                int ci = (int)c, ri = (int)r;
                return Mathf.Lerp(Mathf.Lerp(far[ci, ri], far[ci + 1, ri], c - ci), Mathf.Lerp(far[ci, ri + 1], far[ci + 1, ri + 1], c - ci), r - ri);
            }
        }

        /// <summary>The water, running down the rock from the lip: a thread of it, thinner on the way, a second one in it for depth.</summary>
        static Mesh Water(Rock k, float half, int cols, int rows)
        {
            float drop = k.F.Drop, time = Mathf.Sqrt(2f * drop / Gravity) * 1.3f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var idx = new List<int>();
            for (int sheet = 0; sheet < 2; sheet++)
            {
                int first = v.Count;
                for (int i = 0; i <= rows; i++)
                    for (int j = 0; j <= cols; j++)
                    {
                        // (UV.y is how long it has been falling: the rows lie as far apart as it falls in the same time)
                        float t = i / (float)rows, down = drop * t * t, y = drop - down, u = -1f + 2f * j / cols, wide = half * (sheet == 0 ? 1f : 0.7f) * (1f - 0.3f * Mathf.Sin(Mathf.Pi * t));
                        float x = u * wide + 0.09f * Mathf.Sin(y * 0.8f) * Mathf.Min(1f, down);
                        v.Add(k.Across * x + k.Way * (k.Out(x, y) + 0.1f + 0.05f * sheet + 0.08f * (1f - u * u)) + Vector3.Up * (0.03f - down - (i == rows ? 0.1f : 0f)));
                        n.Add((k.Way + Vector3.Up * 0.2f + k.Across * (0.5f * u)).Normalized()); uv.Add(new Vector2(j / (float)cols, t)); uv2.Add(new Vector2(sheet, time));
                    }
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++) { int a = first + i * (cols + 1) + j, c = a + cols + 1; idx.AddRange(new[] { a, a + 1, c + 1, a, c + 1, c }); }
            }
            return PalaceCascades.Made(v, n, uv, uv2, idx);
        }

        static readonly Color IceC = Palette.Hex("#d6ebf7"), IceDeep = Palette.Hex("#8fc3e6"), IceWhite = Palette.Hex("#fafdff");

        /// <summary>The ice of a fall (from its lip): strands on either side of the thread, the longer the nearer to it, small ones along
        /// the lip, and under the ledges of a high one some more. Any thread.</summary>
        static MeshBuilder Ice(Rock k, float half, int seed, bool plain)
        {
            var b = new MeshBuilder { Finish = Finish.Glass, Shade = 0.35f };
            float drop = k.F.Drop, size = Mathf.Min(drop, 11f);   // (spring water: a tall fall is no broader for it)
            int n = 5 + Mathf.RoundToInt(size * 0.45f);
            if (plain) n = n / 2 + 1;
            float big = 0.10f + 0.016f * size, wide = half + 0.35f + 0.075f * size;
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < n; i++)
                {
                    float f = (i + 0.35f + 0.5f * Faceted.H(seed + side, i)) / n, u = side * (half * 0.7f + (wide - half * 0.7f) * f);
                    float ln = Mathf.Min(drop, drop * (1.12f - 0.95f * f) * (0.45f + 0.75f * Faceted.H(seed + 20 + side, i)));
                    Strand(b, k, u, drop + 0.05f, Mathf.Max(0.25f, ln), big * (1.05f - 0.6f * f) * (0.7f + 0.6f * Faceted.H(seed + 40 + side, i)) * (plain ? 1.4f : 1f), seed + i * 7 + side, plain ? 4 : 6);
                }
            if (drop > 6f)
                for (int i = 0; i < (plain ? 2 : 5); i++)
                {
                    float u = (Faceted.H(seed + 60, i) - 0.5f) * 1.6f * wide, y = drop * (0.25f + 0.55f * Faceted.H(seed + 61, i));
                    u += u < 0f ? -half * 0.7f : half * 0.7f;
                    Strand(b, k, u, y, Mathf.Min(y, drop * (0.1f + 0.18f * Faceted.H(seed + 62, i))), big * 0.75f, seed + 90 + i, plain ? 4 : 6);
                }
            return b;
        }

        /// <summary>A strand of ice down the rock from `top` over the pool, r thick at its root; one that gets to the pool stands on it.</summary>
        static void Strand(MeshBuilder b, Rock k, float u, float top, float length, float r, int seed, int seg)
        {
            bool foot = top - length <= 0.06f;
            int rows = Math.Clamp(Mathf.RoundToInt(length / (seg < 6 ? 1.1f : 0.55f)), 3, 22);
            var ring = new int[seg]; var last = new int[seg];
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows, y = top - length * t, body = foot ? 0.62f + 0.38f * Mathf.Abs(2f * t - 0.9f) : Mathf.Pow(1f - t, 0.7f), white = Faceted.H(seed + 5, i);
                float rad = Mathf.Max(0.012f, r * body * (1f + 0.22f * (Faceted.H(seed, i) - 0.5f) + ((i & 1) == 1 ? 0.12f : -0.06f)));
                if (foot) rad += 0.9f * r * Noise.Smooth(0.12f, 0f, y / Mathf.Max(length, 1f));
                float at = u + 0.12f * Mathf.Sin(y * 0.7f + seed) * Mathf.Min(1f, length * 0.2f);
                var c = k.Across * at + k.Way * (k.Out(at, y) + rad * 0.55f) + Vector3.Up * (y - k.F.Drop);
                for (int j = 0; j < seg; j++)
                {
                    float a = Mathf.Tau * j / seg, front = Mathf.Cos(a);
                    var o = k.Across * Mathf.Sin(a) + k.Way * front;
                    var col = IceDeep.Lerp(IceC, 0.35f + 0.65f * front * front).Lerp(IceWhite, 0.9f * white * (0.45f + 0.55f * (1f - t)));
                    ring[j] = b.Vert(c + k.Across * (Mathf.Sin(a) * rad) + k.Way * (front * rad * 0.8f), o, col, new Vector2(j / (float)seg, y));
                }
                if (i > 0) for (int j = 0; j < seg; j++) { int m = (j + 1) % seg; b.Tri(last[j], ring[j], ring[m]); b.Tri(last[j], ring[m], last[m]); }
                (ring, last) = (last, ring);
            }
        }

        public void Tick(double dt)
        {
            if (frozen.Count > 0 && frozen.Peek().Ice.Built)
            {
                var (ice, where, far, name) = frozen.Dequeue();
                AddChild(new MeshInstance3D { Name = name, Mesh = ice.Mesh, Position = where, VisibilityRangeEnd = far, VisibilityRangeEndMargin = far * 0.1f });
            }
            if (falls.Count == 0 || (since += dt) < 0.3) return;
            since = 0.0;
            if (world.Cam?.Camera is not { } cam) return;
            var eye = cam.GlobalPosition;
            // (from under water nothing of them is seen: they would be painted over the surface)
            bool shown = world.Time.Submerged < 0.5f && world.Time.Underground < 0.9f;
            if (Visible != shown) Visible = shown;
            Fall first = null, second = null;
            float d1 = float.MaxValue, d2 = float.MaxValue;
            if (shown)
                foreach (var f in falls)
                {
                    float d = eye.DistanceSquaredTo(f.Foot);
                    if (d > f.Heard * f.Heard) continue;
                    if (d < d1) { second = first; d2 = d1; first = f; d1 = d; }
                    else if (d < d2) { second = f; d2 = d; }
                }
            // (whoever plays one of them already goes on with it)
            if (first != null && first == at[1] || second != null && second == at[0]) (first, second) = (second, first);
            Play(0, first); Play(1, second);
        }

        void Play(int i, Fall f)
        {
            var s = sounds[i];
            if (f == at[i] && (f == null || s.Playing)) return;
            if (f == null) { s.Stop(); at[i] = null; return; }
            if (s.Stream == null)
            {
                if (SeaSound.Get(ref roar, PalaceSounds.RenderFall) is not { } wav) return;
                s.Stream = SeaSound.Looped(wav);
            }
            at[i] = f;
            s.Position = f.Foot; s.MaxDistance = f.Heard; s.VolumeDb = f.Loud;
            s.Play(i * 2.7f);
        }
    }
}
