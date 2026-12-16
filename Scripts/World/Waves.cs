// The waves on the water (engine-free): a few trains of swell rolling in from the south onto the coast, a light chop
// on the lakes, nothing on the rivers (they flow: Boats/Model/Rowing.cs Current). Shaders/water.gdshader draws the same
// trains (keep Trains in step with its WAVE table) from the same clock (hw_time, DayNight), so a boat, a swimmer or a
// ring on the water rides the crest one sees. Where they are how big comes from the ground: Build bakes, every 2 m over
// the valley's square, how open the water is (out at sea 1, a lake a little, dying away in the shallows where the surf
// takes over), how deep it is (the surf's bands run in along its contours) and whether it is the sea. Nothing of it is
// sent or saved: it is a function of the seed's ground and the clock.
using System;

namespace Hearthwick.World
{
    public static class Waves
    {
        /// <summary>The trains: direction (x, z: toward the shore, north), wavelength (m), height of the crest (m),
        /// steepness (the crest's sharpness, Gerstner's Q) and phase.</summary>
        public static readonly (float Dx, float Dz, float Length, float Amp, float Q, float Phase)[] Trains =
        {
            (0.12f, -1f, 26f, 0.22f, 0.55f, 0.0f),
            (-0.38f, -1f, 15f, 0.11f, 0.5f, 1.7f),
            (0.55f, -1f, 9f, 0.05f, 0.45f, 4.1f),
            (-0.15f, -1f, 5.5f, 0.025f, 0.4f, 2.3f),
        };
        /// <summary>How fast they run: the deep water's (sqrt(g k)) times this.</summary>
        public const float Pace = 0.75f;
        /// <summary>A lake's chop against the open sea's swell.</summary>
        public const float LakeChop = 0.2f;
        /// <summary>The baked grid: samples every Step m over x, z in [-Half, Half].</summary>
        public const float Step = 2f, Half = 1024f;
        public const int N = 1025;
        /// <summary>The surf's bands are drawn this deep and less (the bake's depth channel is depth / DepthScale).</summary>
        public const float DepthScale = 6f;

        /// <summary>Per sample: the waves' size (0..1), the water's depth (m, 0 on land) and how much of it is sea (0..1).</summary>
        public static float[] Size = Array.Empty<float>(), Depth = Array.Empty<float>(), Sea = Array.Empty<float>();
        public static bool Built => Size.Length == N * N;

        static float S(float x) { x = Math.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>Bakes the grid from the ground (the seed's, as laid out).</summary>
        public static void Build(Heightfield hf)
        {
            var size = new float[N * N];
            var depth = new float[N * N];
            var sea = new float[N * N];
            float lake = hf.LakeLevel;
            System.Threading.Tasks.Parallel.For(0, N, iz =>
            {
                float z = -Half + iz * Step;
                for (int ix = 0; ix < N; ix++)
                {
                    float x = -Half + ix * Step;
                    int i = iz * N + ix;
                    int hi = hf.SampleZ(z) * hf.NX + hf.SampleX(x);
                    float h = hf.Pristine.TryGetValue(hi, out float p) ? p : hf.H[hi];
                    float d = MathF.Max(0f, lake - h);
                    float open = S((-WorldLayout.CoastDist(x, z) + 20f) / 90f);
                    // (fading out at the sheet's south end, where the far sea runs on flat, and at its sides)
                    float edge = S((1000f - z) / 60f) * S((1010f - MathF.Abs(x)) / 50f);
                    size[i] = edge * S((d - 0.15f) / 2.6f) * (LakeChop + (1f - LakeChop) * open);
                    depth[i] = d;
                    sea[i] = open;
                }
            });
            Size = size; Depth = depth; Sea = sea;
        }

        static float At(float[] a, float x, float z)
        {
            if (a.Length != N * N) return 0f;
            float fx = Math.Clamp((x + Half) / Step, 0f, N - 1.001f), fz = Math.Clamp((z + Half) / Step, 0f, N - 1.001f);
            int ix = (int)fx, iz = (int)fz;
            float tx = fx - ix, tz = fz - iz;
            int i = iz * N + ix;
            float a0 = a[i] + (a[i + 1] - a[i]) * tx, a1 = a[i + N] + (a[i + N + 1] - a[i + N]) * tx;
            return a0 + (a1 - a0) * tz;
        }

        /// <summary>How big the waves are here (0 still, 1 the open sea's).</summary>
        public static float SizeAt(float x, float z) => At(Size, x, z);

        /// <summary>The surface's rise over the still water level at (x, z) at clock t (s, as hw_time), and its slope
        /// (d/dx, d/dz). The crests' sideways sway is left out: it is small.</summary>
        public static (float H, float Dx, float Dz) At(float x, float z, double t)
        {
            float s = SizeAt(x, z);
            if (s <= 0.001f) return (0f, 0f, 0f);
            float h = 0f, gx = 0f, gz = 0f;
            foreach (var w in Trains)
            {
                float l = MathF.Sqrt(w.Dx * w.Dx + w.Dz * w.Dz), dx = w.Dx / l, dz = w.Dz / l;
                float k = MathF.Tau / w.Length, om = MathF.Sqrt(9.81f * k) * Pace;
                // (the clock modulo the wave's period keeps the phase exact after hours)
                double period = MathF.Tau / om;
                float tt = (float)(t % period);
                float ph = k * (dx * x + dz * z) - om * tt + w.Phase;
                h += w.Amp * MathF.Sin(ph);
                float c = w.Amp * k * MathF.Cos(ph);
                gx += c * dx; gz += c * dz;
            }
            return (h * s, gx * s, gz * s);
        }

        public static float Height(float x, float z, double t) => At(x, z, t).H;
    }
}
