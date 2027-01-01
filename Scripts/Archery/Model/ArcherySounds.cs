// What the archery range sounds like, made here rather than recorded (engine-free): the bow's wood and string as it is drawn, the string
// let go, an arrow in straw and one in the ground, a bell for the gold, and the few people there clapping at the end of a round.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Archery.Model
{
    public static class ArcherySounds
    {
        const int Rate = SeaSounds.Rate;

        /// <summary>Noise through a band (centre, width as a share of it), its loudness over time.</summary>
        static void Hiss(float[] s, double at, double len, double hz, double wide, double amp, Func<double, double> env, int seed)
        {
            var dice = new Random(seed);
            double low = 0, band = 0;
            int o = (int)(at * Rate), n = (int)(len * Rate);
            double f = 2 * Math.Sin(Math.PI * Math.Min(hz, Rate / 6.5) / Rate);
            for (int i = 0; i < n && o + i < s.Length; i++)
            {
                double x = dice.NextDouble() * 2 - 1;
                low += f * band;
                band += f * (x - low - wide * band);
                s[o + i] += (float)(amp * env(i / (double)Rate) * band);
            }
        }

        static void Tone(float[] s, double at, double hz, double bend, double amp, double life)
        {
            int o = (int)(at * Rate);
            double phase = 0;
            for (int i = 0; o + i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.0015);
                if (t > 0.02 && env < 4e-4) break;
                phase += 2 * Math.PI * hz * (1 + bend * Math.Exp(-t / 0.03)) / Rate;
                s[o + i] += (float)(amp * env * Math.Sin(phase));
            }
        }

        /// <summary>The wood creaks as it bends: small ticks that come quicker and higher.</summary>
        public static float[] RenderDraw()
        {
            var s = new float[(int)(Rate * 1.0)];
            var dice = new Random(5);
            double t = 0.03;
            while (t < 0.8)
            {
                double k = t / 0.8, a = 0.05 + 0.07 * k;
                Tone(s, t, 210 + 260 * k + 60 * dice.NextDouble(), 0.1, a, 0.012);
                Hiss(s, t, 0.03, 900 + 700 * k, 0.5, a * 1.4, x => Math.Exp(-x / 0.008), dice.Next());
                t += 0.03 + 0.035 * (1 - k) * dice.NextDouble() + 0.012 * dice.NextDouble();
            }
            Hiss(s, 0, 0.85, 520, 0.7, 0.03, x => Math.Sin(Math.PI * Math.Min(1, x / 0.85)), 8);
            return s;
        }

        /// <summary>The string snaps back, and the arrow is away.</summary>
        public static float[] RenderLoose()
        {
            var s = new float[(int)(Rate * 0.7)];
            Tone(s, 0, 148, 0.7, 0.5, 0.07); Tone(s, 0, 297, 0.4, 0.22, 0.05); Tone(s, 0.002, 452, 0.2, 0.12, 0.035);
            Hiss(s, 0, 0.05, 1900, 0.6, 0.5, x => Math.Exp(-x / 0.009), 3);
            Hiss(s, 0.02, 0.35, 2600, 0.35, 0.13, x => Math.Min(1, x / 0.03) * Math.Exp(-x / 0.09), 4);
            return SeaSounds.Echo(s, 3200f, 0.08f, 0.3f);
        }

        /// <summary>An arrow in tight straw: a soft knock, the shaft humming after.</summary>
        public static float[] RenderThud()
        {
            var s = new float[(int)(Rate * 0.55)];
            Tone(s, 0, 118, 0.9, 0.7, 0.045); Tone(s, 0, 236, 0.5, 0.2, 0.03);
            Hiss(s, 0, 0.12, 1100, 0.9, 0.6, x => Math.Exp(-x / 0.016), 11);
            int o = (int)(0.01 * Rate);
            for (int i = 0; o + i < s.Length; i++) { double t = i / (double)Rate; s[o + i] += (float)(0.12 * Math.Exp(-t / 0.09) * Math.Sin(2 * Math.PI * 64 * t) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 31 * t))); }
            return s;
        }

        /// <summary>... and in the ground.</summary>
        public static float[] RenderGround()
        {
            var s = new float[(int)(Rate * 0.3)];
            Tone(s, 0, 82, 0.6, 0.5, 0.04);
            Hiss(s, 0, 0.14, 600, 1.1, 0.6, x => Math.Exp(-x / 0.02), 12);
            return s;
        }

        /// <summary>The gold: a little bell.</summary>
        public static float[] RenderGold()
        {
            var s = new float[(int)(Rate * 1.3)];
            foreach (var (t, hz) in new[] { (0.0, 1046.5), (0.08, 1318.5) })
                foreach (var (r, a, l) in new[] { (1.0, 0.26, 0.45), (2.0, 0.09, 0.25), (2.76, 0.06, 0.16) }) Tone(s, t, hz * r, 0, a, l);
            return SeaSounds.Echo(s, 5200f, 0.18f, 0.5f);
        }

        /// <summary>A handful of people clapping.</summary>
        public static float[] RenderClap()
        {
            var s = new float[(int)(Rate * 2.8)];
            var dice = new Random(21);
            for (int p = 0; p < 6; p++)
            {
                double t = 0.05 + 0.18 * dice.NextDouble(), every = 0.19 + 0.07 * dice.NextDouble(), hz = 900 + 700 * dice.NextDouble(), loud = 0.35 + 0.25 * dice.NextDouble(), stop = 1.7 + 0.7 * dice.NextDouble();
                while (t < stop)
                {
                    double a = loud * Math.Min(1, (stop - t) / 0.7);
                    Hiss(s, t, 0.05, hz * (0.95 + 0.1 * dice.NextDouble()), 0.55, a, x => Math.Exp(-x / 0.009), dice.Next());
                    t += every * (0.93 + 0.14 * dice.NextDouble());
                }
            }
            return SeaSounds.Echo(s, 3600f, 0.2f, 0.5f);
        }
    }
}
