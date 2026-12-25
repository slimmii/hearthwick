// The mine's sounds, made here rather than recorded (engine-free), as the hold's are (HoldSounds.cs): a pick on rock, a block that
// comes down, a gem that comes loose, the bell that calls the lift and the lift on its way.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Dwarves.Model
{
    public static class MineSounds
    {
        const int Rate = SeaSounds.Rate;

        static void Ring(float[] s, int at, double hz, double amp, double life)
        {
            for (int i = 0; at + i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.0008);
                if (t > 0.01 && env < 1e-4) break;
                s[at + i] += (float)(amp * env * Math.Sin(2 * Math.PI * hz * t));
            }
        }

        /// <summary>One blow: iron on stone, its short ring, a few chips.</summary>
        public static float[] RenderPick()
        {
            var s = new float[Rate];
            var rnd = new Random(12);
            foreach (var (hz, amp, life) in new[] { (1870.0, 0.3, 0.05), (2940.0, 0.2, 0.034), (4630.0, 0.1, 0.02), (240.0, 0.75, 0.03), (128.0, 0.6, 0.045) }) Ring(s, 0, hz, amp, life);
            float low = 0f;
            for (int i = 0; i < Rate / 6; i++) { float n = (float)rnd.NextDouble() * 2f - 1f; low += (n - low) * 0.35f; s[i] += low * 1.3f * MathF.Exp(-i / (Rate * 0.016f)); }
            for (int k = 0; k < 7; k++) Ring(s, (int)((0.06 + 0.32 * rnd.NextDouble()) * Rate), 1500 + 2600 * rnd.NextDouble(), 0.05, 0.006);
            return SeaSounds.Echo(s, 1700f, 0.24f, 0.85f);
        }

        /// <summary>A block breaks up and comes down.</summary>
        public static float[] RenderCrumble()
        {
            var s = new float[(int)(Rate * 1.5)];
            var rnd = new Random(44);
            float a = 0f, b = 0f;
            for (int i = 0; i < Rate; i++)
            {
                float t = i / (float)Rate, n = (float)rnd.NextDouble() * 2f - 1f;
                a += (n - a) * 0.09f; b += (a - b) * 0.07f;
                s[i] += (b * 5f + a * 0.4f) * MathF.Exp(-t * 6.5f) * MathF.Min(1f, t / 0.01f);
            }
            Ring(s, 0, 74, 0.8, 0.12);
            for (int k = 0; k < 26; k++)
            {
                double t = 0.03 + 0.75 * Math.Pow(rnd.NextDouble(), 1.4), big = rnd.NextDouble();
                Ring(s, (int)(t * Rate), 260 + 900 * (1 - big), 0.34 * (0.3 + 0.7 * big) * (1 - t), 0.012 + 0.016 * big);
            }
            return SeaSounds.Echo(s, 1300f, 0.26f, 0.9f);
        }

        /// <summary>A gem comes loose: three notes of glass, going up.</summary>
        public static float[] RenderGem()
        {
            var s = new float[(int)(Rate * 1.8)];
            int k = 0;
            foreach (double hz in new[] { 1174.7, 1568.0, 2349.3 })
            {
                int at = (int)(0.075 * k++ * Rate);
                Ring(s, at, hz, 0.4, 0.34); Ring(s, at, hz * 2.76, 0.13, 0.12); Ring(s, at, hz * 1.003, 0.2, 0.42);
            }
            return SeaSounds.Echo(s, 4200f, 0.3f, 0.6f);
        }

        /// <summary>The bell that calls the cage: two strokes.</summary>
        public static float[] RenderBell()
        {
            var s = new float[(int)(Rate * 2.4)];
            foreach (double at in new[] { 0.0, 0.34 })
                foreach (var (r, amp, life) in new[] { (1.0, 0.5, 0.75), (2.0, 0.3, 0.5), (2.41, 0.24, 0.32), (3.02, 0.14, 0.2), (4.5, 0.08, 0.1) }) Ring(s, (int)(at * Rate), 784 * r, amp, life);
            return SeaSounds.Echo(s, 3000f, 0.22f, 0.7f);
        }

        /// <summary>A piece of track drops into place: two rails, a knock of wood.</summary>
        public static float[] RenderRail()
        {
            var s = new float[Rate];
            foreach (double at in new[] { 0.0, 0.085 }) foreach (var (hz, amp, life) in new[] { (940.0, 0.32, 0.13), (1530.0, 0.2, 0.09), (2710.0, 0.12, 0.05), (165.0, 0.6, 0.04) }) Ring(s, (int)(at * Rate), hz * (at > 0 ? 1.07 : 1.0), amp * (at > 0 ? 0.7 : 1.0), life);
            return SeaSounds.Echo(s, 2200f, 0.24f, 0.75f);
        }

        /// <summary>The cart rolling: iron wheels on iron, a joint every so often (goes round).</summary>
        public static float[] RenderCart()
        {
            const int secs = 2;
            int n = Rate * secs, lap = Rate / 4;
            var s = new float[n];
            var rnd = new Random(31);
            float a = 0f, b = 0f, c = 0f;
            var bed = new float[n + lap];
            for (int i = 0; i < bed.Length; i++) { float x = (float)rnd.NextDouble() * 2f - 1f; a += (x - a) * 0.03f; b += (x - b) * 0.16f; c += (b - c) * 0.1f; bed[i] = a * 2.2f + (b - c) * 0.35f; }
            for (int i = 0; i < n; i++) s[i] = i < lap ? bed[i] * i / lap + bed[n + i] * (1f - i / (float)lap) : bed[i];
            for (int k = 0; k < secs * 4; k++)
                foreach (double late in new[] { 0.0, 0.07 })
                {
                    int at = (int)((k / 4.0 + late) * Rate);
                    foreach (var (hz, m, life) in new[] { (190.0, 0.5, 0.03), (820.0, 0.16, 0.03), (1410.0, 0.08, 0.02) })
                        for (int i = 0; i < Rate / 5; i++) { double t = i / (double)Rate; s[(at + i) % n] += (float)(m * Math.Exp(-t / life) * Math.Sin(2 * Math.PI * hz * t)); }
                }
            float peak = 0f;
            foreach (float v in s) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) s[i] *= 0.6f / Math.Max(peak, 1e-4f);
            return s;
        }

        /// <summary>The cage under way: the winch's low hum and the chain over its wheels, link by link (goes round).</summary>
        public static float[] RenderLift()
        {
            const int secs = 3;
            int n = Rate * secs;
            var s = new float[n];
            var rnd = new Random(9);
            float a = 0f, b = 0f;
            int lap = Rate / 2;
            var bed = new float[n + lap];
            for (int i = 0; i < bed.Length; i++) { a += ((float)rnd.NextDouble() * 2f - 1f - a) * 0.05f; b += (a - b) * 0.08f; bed[i] = b * 2.4f; }
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                s[i] = (i < lap ? bed[i] * i / lap + bed[n + i] * (1f - i / (float)lap) : bed[i]) + (float)(0.1 * Math.Sin(2 * Math.PI * 55 * t) + 0.05 * Math.Sin(2 * Math.PI * 82 * t));
            }
            for (int k = 0; k < secs * 9; k++)
            {
                int at = k * n / (secs * 9);
                double hard = 0.1 + 0.05 * rnd.NextDouble() + (k % 9 == 0 ? 0.08 : 0);
                foreach (var (hz, m, life) in new[] { (690.0, 1.0, 0.035), (1130.0, 0.6, 0.025), (1820.0, 0.35, 0.015) })
                    for (int i = 0; i < Rate / 5; i++) { double t = i / (double)Rate; s[(at + i) % n] += (float)(hard * m * Math.Exp(-t / life) * Math.Sin(2 * Math.PI * hz * t)); }
            }
            float peak = 0f;
            foreach (float v in s) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) s[i] *= 0.6f / Math.Max(peak, 1e-4f);
            return s;
        }
    }
}
