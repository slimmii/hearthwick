// The knock on Tidecoil's gate, made here rather than recorded (engine-free), as the sea's sounds are (SeaLife/Model/
// SeaSounds.cs) and Emberhold's knock (Dwarves/Model/HoldSounds.cs): three blows of a gold ring on a verdigris door, each a
// bright clank over the door's own low ring, the halls in the rock answering long and wet, and a hiss behind the gate
// before the voice.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Nagas.Model
{
    public static class NagaSounds
    {
        /// <summary>When the three blows fall, and when the hiss swells and is gone (seconds in).</summary>
        public static readonly float[] Blows = { 0.02f, 0.5f, 0.98f };
        public const float HissFrom = 1.75f, HissTo = 2.75f;

        public static float[] RenderKnock()
        {
            const int rate = SeaSounds.Rate;
            var s = new float[rate * 5];
            var rnd = new Random(9203);
            for (int k = 0; k < Blows.Length; k++)
            {
                int i0 = (int)(Blows[k] * rate);
                double hard = k == 1 ? 0.8 : 1.0;
                // the ring on the plate (bright, none of the partials in tune), the door under it (low and short)
                foreach (var (hz, amp, life) in new[] { (186.0, 0.5, 0.42), (417.0, 0.42, 0.33), (731.0, 0.3, 0.26), (1187.0, 0.18, 0.18), (1733.0, 0.09, 0.12), (66.0, 0.7, 0.3), (103.0, 0.45, 0.22) })
                {
                    double w = 2 * Math.PI * hz / rate;
                    for (int i = 0; i0 + i < s.Length; i++)
                    {
                        double t = i / (double)rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.002);
                        if (t > 0.01 && env < 1e-4) break;
                        s[i0 + i] += (float)(hard * amp * env * Math.Sin(w * i));
                    }
                }
                for (int i = 0; i < rate / 20; i++) s[i0 + i] += (float)(hard * 0.45 * (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (rate * 0.006)));
            }
            // the hiss: noise with its low end taken off, swelling and dying away
            int h0 = (int)(HissFrom * rate), h1 = (int)(HissTo * rate);
            float low = 0f;
            for (int i = h0; i < h1; i++)
            {
                float n = (float)(rnd.NextDouble() * 2 - 1);
                low += (n - low) * 0.25f;
                double u = (i - h0) / (double)(h1 - h0), env = Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.6)), 1.5);
                s[i] += (float)(0.32 * env * (n - low));
            }
            return SeaSounds.Echo(s, 2600f, 0.45f, 0.9f);
        }
    }
}
