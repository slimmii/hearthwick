// What a flight sounds like, made here rather than recorded (engine-free): the cry of a falcon as Falka leaps, and the rush of a column of rising
// air with a shimmer of small bells climbing in it. The count, the start and the fanfares are the record keeper's (Records/Model/RecordSounds.cs).
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Soaring.Model
{
    public static class SoarSounds
    {
        const int Rate = SeaSounds.Rate;

        /// <summary>Twice "kee-aarr": a shrill note that falls, hoarse at its edges.</summary>
        public static float[] RenderCry()
        {
            var s = new float[(int)(Rate * 2.2)];
            var dice = new Random(5);
            foreach (var (at, amp, len) in new[] { (0.0, 0.34, 0.62), (0.72, 0.22, 0.5) })
            {
                double phase = 0, rough = 0;
                int o = (int)(at * Rate), n = (int)(len * Rate);
                for (int i = 0; i < n && o + i < s.Length; i++)
                {
                    double u = i / (double)n, t = i / (double)Rate;
                    double hz = 1900 + 900 * Math.Min(1.0, u / 0.12) - 1250 * Math.Pow(Math.Max(0.0, u - 0.12), 1.3) + 40 * Math.Sin(2 * Math.PI * 31 * t);
                    rough += (dice.NextDouble() * 2 - 1 - rough) * 0.25;
                    phase += 2 * Math.PI * hz * (1 + 0.02 * rough) / Rate;
                    double env = Math.Min(1.0, t / 0.025) * Math.Pow(1 - u, 0.7);
                    s[o + i] += (float)(amp * env * (Math.Sin(phase) + 0.4 * Math.Sin(2 * phase) + 0.18 * Math.Sin(3 * phase) + 0.25 * rough));
                }
            }
            return SeaSounds.Echo(s, 4200f, 0.3f, 1.1f);
        }

        /// <summary>Air that rushes up: noise through a band that climbs, and bells after one another over it.</summary>
        public static float[] RenderRise()
        {
            var s = new float[(int)(Rate * 2.6)];
            var dice = new Random(11);
            double low = 0, band = 0;
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate, env = Math.Min(1.0, t / 0.12) * Math.Exp(-Math.Max(0.0, t - 0.5) / 0.55);
                double f = 2 * Math.Sin(Math.PI * Math.Min(3200.0, 260 + 1500 * t) / Rate), x = dice.NextDouble() * 2 - 1;
                low += f * band; double high = x - low - 0.55 * band; band += f * high;
                s[i] = (float)(0.3 * env * band);
            }
            double[] notes = { 523.25, 659.26, 783.99, 1046.5, 1318.5, 1568.0 };
            for (int k = 0; k < notes.Length; k++)
            {
                int o = (int)((0.03 + 0.085 * k) * Rate);
                for (int i = 0; o + i < s.Length; i++)
                {
                    double t = i / (double)Rate, env = Math.Exp(-t / 0.45) * Math.Min(1.0, t / 0.004);
                    if (t > 0.1 && env < 4e-4) break;
                    s[o + i] += (float)(0.13 * env * (Math.Sin(2 * Math.PI * notes[k] * t) + 0.3 * Math.Sin(2 * Math.PI * notes[k] * 2.01 * t)));
                }
            }
            return SeaSounds.Echo(s, 5200f, 0.24f, 0.8f);
        }
    }
}
