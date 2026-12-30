// What using the furniture sounds like, made here rather than recorded (engine-free), as the cook's are (Cooking/Model/CookSounds.cs).
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Household.Model
{
    public static class HomeSounds
    {
        const int Rate = SeaSounds.Rate;
        static float[] S(double t) => new float[(int)(Rate * t)];

        static void Ring(float[] s, double from, double hz, double amp, double life)
        {
            for (int i = 0, at = (int)(from * Rate); at + i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.002);
                if (t > 0.01 && env < 1e-4) break;
                s[at + i] += (float)(amp * env * Math.Sin(2 * Math.PI * hz * t));
            }
        }

        /// <summary>A breath of noise between two pitches (0..1: dark to bright), swelling and dying away.</summary>
        static void Hush(float[] s, double from, double len, float amp, float dark, float bright, int seed, float peak = 0.3f)
        {
            var rnd = new Random(seed);
            float a = 0f, b = 0f;
            int at = (int)(from * Rate), n = (int)(len * Rate);
            for (int i = 0; i < n && at + i < s.Length; i++)
            {
                float t = i / (float)n, w = (float)rnd.NextDouble() * 2f - 1f;
                a += (w - a) * bright; b += (a - b) * dark;
                s[at + i] += (a - b) * amp * (t < peak ? t / peak : MathF.Pow((1f - t) / (1f - peak), 1.6f));
            }
        }

        /// <summary>A fire that catches: a soft whoosh and the first crackles.</summary>
        public static float[] RenderLight()
        {
            var s = S(1.3);
            Hush(s, 0.02, 0.9, 0.9f, 0.01f, 0.1f, 3, 0.22f);
            var rnd = new Random(8);
            for (int k = 0; k < 16; k++) Hush(s, 0.25 + 0.95 * rnd.NextDouble(), 0.012, 0.3f + 0.5f * (float)rnd.NextDouble(), 0.2f, 0.8f, 20 + k, 0.05f);
            return s;
        }

        /// <summary>A fire that is put out: a hiss that dies away.</summary>
        public static float[] RenderOut()
        {
            var s = S(1.5);
            Hush(s, 0.0, 1.45, 0.55f, 0.12f, 0.75f, 5, 0.05f);
            Hush(s, 0.0, 0.3, 0.8f, 0.01f, 0.08f, 6, 0.1f);
            return s;
        }

        /// <summary>Pages turned over.</summary>
        public static float[] RenderPage()
        {
            var s = S(2.2);
            foreach (var (t, k) in new[] { (0.05, 1), (0.95, 2), (1.6, 3) }) { Hush(s, t, 0.3, 0.42f, 0.09f, 0.5f, 30 + k, 0.55f); Hush(s, t + 0.27, 0.05, 0.6f, 0.03f, 0.3f, 40 + k, 0.1f); }
            return s;
        }

        /// <summary>A hammer on an anvil, in time with the arm (CharacterRig, RigPose.Hammer).</summary>
        public static float[] RenderClank()
        {
            var s = S(3.4);
            for (int k = 0; k < 4; k++)
            {
                double t = 0.3 + k * 2 * Math.PI / 9;
                double f = k % 2 == 0 ? 1180 : 1215;
                Ring(s, t, f, 0.22, 0.28); Ring(s, t, f * 2.31, 0.13, 0.16); Ring(s, t, f * 4.07, 0.08, 0.07);
                Hush(s, t, 0.03, 0.8f, 0.05f, 0.7f, 60 + k, 0.05f);
            }
            return SeaSounds.Echo(s, 3000f, 0.15f, 0.4f);
        }

        /// <summary>Somebody rummaging: straw, wood, a knock.</summary>
        public static float[] RenderRummage()
        {
            var s = S(1.9);
            for (int k = 0; k < 5; k++) Hush(s, 0.04 + 0.31 * k, 0.26, 0.4f + 0.12f * (k % 2), 0.05f, 0.42f, 80 + k, 0.4f);
            foreach (double t in new[] { 0.3, 0.98, 1.4 }) { Ring(s, t, 210, 0.16, 0.05); Ring(s, t, 340, 0.08, 0.03); }
            return s;
        }

        /// <summary>Water poured, or drunk: a trickle of drops.</summary>
        public static float[] RenderPour()
        {
            var s = S(2.6);
            var rnd = new Random(12);
            Hush(s, 0.1, 2.4, 0.16f, 0.1f, 0.6f, 90, 0.15f);
            for (int k = 0; k < 70; k++)
            {
                double t = 0.12 + 2.2 * rnd.NextDouble(), f = 700 + 1500 * rnd.NextDouble();
                int at = (int)(t * Rate); double ph = 0;
                for (int i = 0; i < Rate / 22 && at + i < s.Length; i++) { double u = i / (Rate / 22.0); ph += 2 * Math.PI * f * (1 + 0.5 * u) / Rate; s[at + i] += (float)(0.09 * Math.Sin(ph) * Math.Sin(Math.PI * u) * (1 - u)); }
            }
            return s;
        }

        /// <summary>Two or three swallows.</summary>
        public static float[] RenderSip()
        {
            var s = S(2.0);
            foreach (double t in new[] { 0.45, 0.95, 1.45 })
            {
                double ph = 0; int at = (int)(t * Rate), n = Rate / 9;
                for (int i = 0; i < n && at + i < s.Length; i++) { double u = i / (double)n; ph += 2 * Math.PI * (190 + 150 * u) / Rate; s[at + i] += (float)(0.4 * Math.Sin(ph) * Math.Pow(Math.Sin(Math.PI * u), 2)); }
                Hush(s, t - 0.1, 0.12, 0.14f, 0.1f, 0.5f, 100 + (int)(t * 10), 0.6f);
            }
            return s;
        }

        /// <summary>Something for the bag, or something found out: two small bells.</summary>
        public static float[] RenderFound()
        {
            var s = S(1.3);
            Ring(s, 0.0, 880, 0.2, 0.22); Ring(s, 0.0, 2640, 0.05, 0.08); Ring(s, 0.1, 1318.5, 0.22, 0.3); Ring(s, 0.1, 3955, 0.05, 0.09);
            return SeaSounds.Echo(s, 3200f, 0.2f, 0.45f);
        }

        /// <summary>Chalk on slate.</summary>
        public static float[] RenderChalk()
        {
            var s = S(1.4);
            for (int k = 0; k < 6; k++) { Hush(s, 0.05 + 0.21 * k, 0.15, 0.3f, 0.25f, 0.85f, 120 + k, 0.2f); Ring(s, 0.05 + 0.21 * k, 1500 + 90 * k, 0.03, 0.02); }
            return s;
        }
    }
}
