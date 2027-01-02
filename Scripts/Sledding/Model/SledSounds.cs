// What sledding sounds like, made here rather than recorded (engine-free): the hiss of runners on packed snow with the wind past one's ears (it goes round and
// round, louder and higher with the speed), the thump of landing behind a ramp, two sleds that bump, and the small bells on a pair of flags one goes between.
// The count, the start and the fanfares are the record keeper's (Records/Model/RecordSounds.cs).
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Sledding.Model
{
    public static class SledSounds
    {
        const int Rate = SeaSounds.Rate;

        /// <summary>Snow under runners: noise through a band that wanders a little, grains in it, and a low rumble. Its end runs over into its beginning.</summary>
        public static float[] RenderRun()
        {
            int n = (int)(Rate * 3.0), over = Rate / 3;
            var s = new float[n + over];
            var dice = new Random(3);
            double low = 0, band = 0, deep = 0, grain = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate, x = dice.NextDouble() * 2 - 1;
                double f = 2 * Math.Sin(Math.PI * (1500 + 350 * Math.Sin(2 * Math.PI * t * 2 / 3.0)) / Rate);
                low += f * band; double high = x - low - 1.1 * band; band += f * high;
                deep += (x - deep) * 0.02;
                if (dice.NextDouble() < 90.0 / Rate) grain = 0.35 + 0.5 * dice.NextDouble();
                grain *= 0.9975;
                s[i] = (float)(0.13 * band * (0.75 + 0.5 * grain) + 0.05 * x * grain + 0.9 * deep);
            }
            var loop = new float[n];
            for (int i = 0; i < n; i++) { float u = i < over ? i / (float)over : 1f; loop[i] = s[i] * MathF.Sqrt(u) + (i < over ? s[n + i] * MathF.Sqrt(1f - u) : 0f); }
            return loop;
        }

        /// <summary>Down again: a soft heavy knock of wood, and snow thrown up.</summary>
        public static float[] RenderLand()
        {
            var s = new float[(int)(Rate * 0.9)];
            var dice = new Random(8);
            double phase = 0, soft = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate, x = dice.NextDouble() * 2 - 1;
                phase += 2 * Math.PI * (62 + 70 * Math.Exp(-t / 0.03)) / Rate;
                soft += (x - soft) * 0.16;
                s[i] = (float)(0.6 * Math.Sin(phase) * Math.Exp(-t / 0.09) + 0.22 * Math.Sin(2 * Math.PI * 310 * t) * Math.Exp(-t / 0.02) + 0.6 * soft * Math.Min(1.0, t / 0.01) * Math.Exp(-t / 0.17));
            }
            return SeaSounds.Echo(s, 1800f, 0.08f, 0.75f);
        }

        /// <summary>Wood against wood.</summary>
        public static float[] RenderBump()
        {
            var s = new float[(int)(Rate * 0.5)];
            foreach (var (at, amp) in new[] { (0.0, 0.5), (0.055, 0.24) })
                for (int i = (int)(at * Rate), k = 0; i < s.Length; i++, k++)
                {
                    double t = k / (double)Rate;
                    s[i] += (float)(amp * (Math.Sin(2 * Math.PI * 236 * t) * Math.Exp(-t / 0.045) + 0.6 * Math.Sin(2 * Math.PI * 517 * t) * Math.Exp(-t / 0.022) + 0.3 * Math.Sin(2 * Math.PI * 1190 * t) * Math.Exp(-t / 0.009)));
                }
            return SeaSounds.Echo(s, 2600f, 0.12f, 0.6f);
        }

        /// <summary>A handful of sleigh bells.</summary>
        public static float[] RenderFlags()
        {
            var s = new float[(int)(Rate * 1.1)];
            var dice = new Random(21);
            double[] notes = { 1568.0, 2093.0, 2637.0, 3136.0 };
            for (int k = 0; k < 9; k++)
            {
                int o = (int)((0.022 * k + 0.012 * dice.NextDouble()) * Rate);
                double hz = notes[k % 4] * (0.994 + 0.012 * dice.NextDouble()), amp = 0.2 * (1 - 0.06 * k);
                for (int i = 0; o + i < s.Length; i++)
                {
                    double t = i / (double)Rate, env = Math.Exp(-t / 0.2) * Math.Min(1.0, t / 0.002);
                    if (t > 0.1 && env < 4e-4) break;
                    s[o + i] += (float)(amp * env * (Math.Sin(2 * Math.PI * hz * t) + 0.35 * Math.Sin(2 * Math.PI * hz * 2.74 * t)));
                }
            }
            return SeaSounds.Echo(s, 6800f, 0.18f, 0.6f);
        }
    }
}
