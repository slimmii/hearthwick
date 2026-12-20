// The knock on Emberhold's gate, made here rather than recorded (engine-free), as the sea's sounds are (SeaLife/Model/
// SeaSounds.cs): three blows on a great bronze door, each a dull thump and the door's own low ring, and the hall behind it
// answering for a long time.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Dwarves.Model
{
    public static class HoldSounds
    {
        /// <summary>When the three blows fall (seconds in).</summary>
        public static readonly float[] Blows = { 0.02f, 0.62f, 1.22f };

        public static float[] RenderKnock()
        {
            const int rate = SeaSounds.Rate;
            var s = new float[rate * 5];
            var rnd = new Random(1207);
            for (int k = 0; k < Blows.Length; k++)
            {
                int i0 = (int)(Blows[k] * rate);
                double hard = k == 2 ? 1.0 : 0.82;
                // (a plate's partials, not a bell's: none of them in tune with another)
                foreach (var (hz, amp, life) in new[] { (58.0, 0.9, 0.55), (91.0, 0.7, 0.42), (137.0, 0.42, 0.34), (212.0, 0.22, 0.24), (331.0, 0.1, 0.16) })
                {
                    double w = 2 * Math.PI * hz / rate;
                    for (int i = 0; i0 + i < s.Length; i++)
                    {
                        double t = i / (double)rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.003);
                        if (t > 0.01 && env < 1e-4) break;
                        s[i0 + i] += (float)(hard * amp * env * Math.Sin(w * i));
                    }
                }
                // the blow itself
                for (int i = 0; i < rate / 12; i++) s[i0 + i] += (float)(hard * 0.5 * (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (rate * 0.014)));
            }
            return SeaSounds.Echo(s, 900f, 0.3f, 0.9f);
        }
    }
}
