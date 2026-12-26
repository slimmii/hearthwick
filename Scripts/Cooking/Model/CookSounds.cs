// What cooking sounds like, made here rather than recorded (engine-free), as the mine's are (Dwarves/Model/MineSounds.cs): the
// sizzle of a pan (a loop), the little tune when a dish is done, and somebody eating it.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Cooking.Model
{
    public static class CookSounds
    {
        const int Rate = SeaSounds.Rate;

        /// <summary>Fat in a hot pan: a hiss that comes and goes, and spits. It goes round without a seam (its end runs over into its start).</summary>
        public static float[] RenderSizzle()
        {
            int n = Rate * 3, over = Rate / 4;
            var s = new float[n + over];
            var rnd = new Random(71);
            float a = 0f, b = 0f, swell = 0.6f, to = 0.6f;
            for (int i = 0; i < s.Length; i++)
            {
                if (i % (Rate / 12) == 0) to = 0.35f + 0.5f * (float)rnd.NextDouble();
                swell += (to - swell) * 0.0006f;
                float w = (float)rnd.NextDouble() * 2f - 1f;
                a += (w - a) * 0.55f; b += (a - b) * 0.12f;
                s[i] = (a - b) * 0.16f * swell;
            }
            for (int k = 0; k < 90; k++)
            {
                int at = rnd.Next(s.Length - Rate / 50);
                float amp = 0.08f + 0.3f * MathF.Pow((float)rnd.NextDouble(), 3f), life = Rate * (0.0008f + 0.002f * (float)rnd.NextDouble());
                for (int i = 0; i < Rate / 50; i++) s[at + i] += ((float)rnd.NextDouble() * 2f - 1f) * amp * MathF.Exp(-i / life);
            }
            var loop = new float[n];
            for (int i = 0; i < n; i++) { float k = Math.Min(1f, i / (float)over); loop[i] = i < over ? s[i] * k + s[n + i] * (1f - k) : s[i]; }
            return loop;
        }

        static void Ring(float[] s, int at, double hz, double amp, double life)
        {
            for (int i = 0; at + i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.002);
                if (t > 0.01 && env < 1e-4) break;
                s[at + i] += (float)(amp * env * Math.Sin(2 * Math.PI * hz * t));
            }
        }

        /// <summary>Done: a spoon on the rim of the pan, three notes going up.</summary>
        public static float[] RenderDone()
        {
            var s = new float[(int)(Rate * 1.6)];
            int k = 0;
            foreach (double hz in new[] { 659.3, 880.0, 1318.5 })
            {
                int at = (int)(0.11 * k++ * Rate);
                Ring(s, at, hz, 0.34, 0.26); Ring(s, at, hz * 2.0, 0.1, 0.16); Ring(s, at, hz * 3.98, 0.05, 0.05);
            }
            return SeaSounds.Echo(s, 3200f, 0.2f, 0.5f);
        }

        /// <summary>Three spoonfuls.</summary>
        public static float[] RenderEat()
        {
            var s = new float[(int)(Rate * 2.4)];
            var rnd = new Random(19);
            for (int bite = 0; bite < 3; bite++)
            {
                double t0 = 0.12 + 0.72 * bite;
                Ring(s, (int)(t0 * Rate), 1900 + 160 * bite, 0.1, 0.03);
                for (int c = 0; c < 3; c++)
                {
                    int at = (int)((t0 + 0.2 + 0.13 * c) * Rate), len = Rate / 14;
                    float low = 0f, amp = 0.55f - 0.12f * c;
                    for (int i = 0; i < len && at + i < s.Length; i++)
                    {
                        float t = i / (float)len, n = (float)rnd.NextDouble() * 2f - 1f;
                        low += (n - low) * 0.13f;
                        s[at + i] += low * amp * MathF.Sin(MathF.PI * t) * (0.6f + 0.4f * MathF.Sin(i * 0.02f));
                    }
                }
            }
            return s;
        }
    }
}
