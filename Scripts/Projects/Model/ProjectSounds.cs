// What the towns' projects sound like, made here rather than recorded (engine-free), as all sounds are: the tower's bell, the
// builders' hammers, the fireworks (a shell leaving its mortar, three bangs, the crackle), and the spring's water.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Projects.Model
{
    public static class ProjectSounds
    {
        const int Rate = SeaSounds.Rate;

        static void Ring(float[] s, int at, double hz, double amp, double life, double attack = 0.002)
        {
            for (int i = 0; at + i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / attack);
                if (t > 0.05 && env < 2e-4) break;
                s[at + i] += (float)(amp * env * Math.Sin(2 * Math.PI * hz * t));
            }
        }

        /// <summary>One stroke of the great bell: a hum an octave under it, the minor third every bell has, and partials that die sooner the higher they are.</summary>
        public static float[] RenderBell()
        {
            var s = new float[(int)(Rate * 6.5)];
            const double f = 196.0;
            foreach (var (r, a, l) in new[] { (0.5, 0.30, 3.2), (1.0, 0.34, 2.4), (1.003, 0.2, 2.5), (1.189, 0.22, 1.7), (1.5, 0.12, 1.2), (2.0, 0.26, 1.3), (2.007, 0.12, 1.2), (2.52, 0.08, 0.7), (3.01, 0.09, 0.5), (4.17, 0.06, 0.28), (5.43, 0.045, 0.16), (6.8, 0.03, 0.09) })
                Ring(s, 0, f * r, a, l);
            var rnd = new Random(5);
            for (int i = 0; i < Rate / 60; i++) s[i] += ((float)rnd.NextDouble() * 2f - 1f) * 0.25f * MathF.Exp(-i / (Rate * 0.003f));
            return SeaSounds.Echo(s, 2600f, 0.22f, 0.8f);
        }

        /// <summary>Two builders at it: seven knocks of a hammer on wood, one now and then on iron.</summary>
        public static float[] RenderHammer()
        {
            var s = new float[(int)(Rate * 1.9)];
            var rnd = new Random(31);
            double t = 0.0;
            for (int k = 0; k < 7; k++)
            {
                int at = (int)(t * Rate);
                double p = 1.0 + 0.12 * rnd.NextDouble(), a = 0.5 + 0.3 * rnd.NextDouble();
                Ring(s, at, 210 * p, 0.5 * a, 0.045); Ring(s, at, 540 * p, 0.3 * a, 0.022); Ring(s, at, 1330 * p, 0.12 * a, 0.012);
                if (k % 3 == 1) { Ring(s, at, 2360, 0.07 * a, 0.12); Ring(s, at, 3710, 0.04 * a, 0.07); }
                for (int i = 0; i < Rate / 90 && at + i < s.Length; i++) s[at + i] += ((float)rnd.NextDouble() * 2f - 1f) * 0.22f * (float)a * MathF.Exp(-i / (Rate * 0.0025f));
                t += k % 2 == 0 ? 0.17 + 0.03 * rnd.NextDouble() : 0.29 + 0.06 * rnd.NextDouble();
            }
            return SeaSounds.Echo(s, 3000f, 0.14f, 0.6f);
        }

        static float[] Noise(int n, int seed, float soft)
        {
            var s = new float[n];
            var rnd = new Random(seed);
            float a = 0f, b = 0f;
            for (int i = 0; i < n; i++) { a += ((float)rnd.NextDouble() * 2f - 1f - a) * soft; b += (a - b) * soft; s[i] = b; }
            return s;
        }

        static void Level(float[] s, float peak)
        {
            float m = 1e-6f;
            foreach (float v in s) m = Math.Max(m, Math.Abs(v));
            for (int i = 0; i < s.Length; i++) s[i] *= peak / m;
        }

        /// <summary>A shell opens, high up: a thump in the chest, the crack before it, and the hills that give it back.</summary>
        public static float[] RenderBang(int which)
        {
            int n = (int)(Rate * 2.6);
            var s = new float[n];
            var low = Noise(n, 11 + which, 0.035f); var mid = Noise(n, 41 + which, 0.2f);
            Level(low, 1f); Level(mid, 1f);
            double f = 62 - 7 * which, phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                phase += 2 * Math.PI * (f + 55 * Math.Exp(-t / 0.03)) / Rate;
                s[i] = 0.9f * (float)Math.Sin(phase) * MathF.Exp(-t / 0.16f) + 0.8f * low[i] * MathF.Exp(-t / 0.3f) + 0.5f * mid[i] * MathF.Exp(-t / 0.035f);
            }
            // (off the hills)
            foreach (var (d, g) in new[] { (0.41f + 0.05f * which, 0.2f), (0.77f, 0.13f), (1.21f + 0.07f * which, 0.08f) })
            {
                int o = (int)(d * Rate);
                float lp = 0f;
                for (int i = n - 1; i >= o; i--) { lp += (s[i - o] - lp) * 0.2f; s[i] += lp * g; }
            }
            Level(s, 0.85f);
            for (int i = 0; i < Rate / 8; i++) s[n - 1 - i] *= i / (Rate / 8f);
            return s;
        }

        /// <summary>A shell leaves its mortar: a hollow cough, and a hiss going up.</summary>
        public static float[] RenderLift()
        {
            int n = (int)(Rate * 1.5);
            var s = new float[n];
            var hiss = Noise(n, 77, 0.6f);
            Level(hiss, 1f);
            Ring(s, 0, 88, 0.8, 0.07, 0.004); Ring(s, 0, 131, 0.35, 0.05, 0.004);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                s[i] += hiss[i] * (0.4f * MathF.Exp(-t / 0.05f) + 0.13f * MathF.Min(1f, t / 0.1f) * MathF.Exp(-t / 0.45f));
                if (t < 1.3f) s[i] += 0.05f * MathF.Sin(2f * MathF.PI * (900f * t + 380f * t * t)) * MathF.Min(1f, t / 0.15f) * MathF.Max(0f, 1f - t / 1.3f);
            }
            Level(s, 0.6f);
            return s;
        }

        /// <summary>Hundreds of little sparks going off one after the other.</summary>
        public static float[] RenderCrackle()
        {
            int n = (int)(Rate * 1.8);
            var s = new float[n];
            var rnd = new Random(93);
            for (int k = 0; k < 210; k++)
            {
                double t = 0.1 + 1.4 * Math.Pow(rnd.NextDouble(), 0.8);
                int at = (int)(t * Rate);
                float amp = 0.15f + 0.6f * MathF.Pow((float)rnd.NextDouble(), 2f), life = Rate * (0.0006f + 0.0016f * (float)rnd.NextDouble());
                for (int i = 0; i < Rate / 60 && at + i < n; i++) s[at + i] += ((float)rnd.NextDouble() * 2f - 1f) * amp * MathF.Exp(-i / life);
            }
            Level(s, 0.55f);
            return s;
        }

        /// <summary>The spring falling into the pool: a loop, seamless (its end runs over into its start).</summary>
        public static float[] RenderSpring()
        {
            int n = Rate * 5, over = Rate / 2;
            var s = new float[n + over];
            var wash = Noise(s.Length, 55, 0.32f);
            Level(wash, 0.22f);
            Array.Copy(wash, s, s.Length);
            var rnd = new Random(8);
            for (int k = 0; k < 420; k++)
            {
                // (a bubble: its note goes up as it closes)
                int at = rnd.Next(s.Length - Rate / 8);
                double hz = 420 + 1500 * Math.Pow(rnd.NextDouble(), 1.6), amp = 0.03 + 0.11 * rnd.NextDouble(), life = 0.012 + 0.03 * rnd.NextDouble(), ph = 0;
                for (int i = 0; i < Rate / 8; i++) { double t = i / (double)Rate; ph += 2 * Math.PI * hz * (1 + 3.5 * t) / Rate; s[at + i] += (float)(amp * Math.Sin(ph) * Math.Exp(-t / life) * Math.Min(1, t / 0.002)); }
            }
            var loop = new float[n];
            for (int i = 0; i < n; i++) { float k = Math.Min(1f, i / (float)over); loop[i] = i < over ? s[i] * k + s[n + i] * (1f - k) : s[i]; }
            Level(loop, 0.6f);
            return loop;
        }
    }
}
