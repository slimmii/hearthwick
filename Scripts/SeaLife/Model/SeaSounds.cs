// Two sounds under the sea, made here rather than recorded (engine-free), as the guitar's tune is (Campfire/Model/
// GuitarSong.cs): the drowned chapel's bell, struck once, and a whale's call, a few long slides. Both come through a lot
// of water: no top end, and a long soft echo. Render* take some tens of milliseconds; the game does it once, off the
// main thread.
using System;

namespace Hearthwick.SeaLife.Model
{
    public static class SeaSounds
    {
        public const int Rate = 22050;

        /// <summary>The bell: its partials (hum, prime, tierce, quint, nominal and up), each dying away at its own pace, each
        /// beating a little against a twin as a cast bell's do.</summary>
        public static float[] RenderBell()
        {
            var s = new float[(int)(Rate * 7.5)];
            const double f0 = 293.7;
            foreach (var (ratio, amp, life) in new[] { (0.5, 0.55, 3.4), (1.0, 0.8, 2.6), (1.19, 0.6, 2.1), (1.5, 0.28, 1.5), (2.0, 0.7, 1.4), (2.52, 0.22, 0.9), (2.67, 0.2, 0.8), (3.01, 0.25, 0.6), (4.1, 0.16, 0.35), (5.4, 0.1, 0.2) })
            {
                double w = 2 * Math.PI * f0 * ratio / Rate, w2 = w * 1.0016;
                for (int i = 0; i < s.Length; i++)
                {
                    double t = i / (double)Rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / 0.004);
                    if (env < 1e-4) break;
                    s[i] += (float)(amp * env * (0.7 * Math.Sin(w * i) + 0.3 * Math.Sin(w2 * i + 0.6)));
                }
            }
            return Echo(s, 2400f, 0.34f, 0.8f);
        }

        /// <summary>A whale's call: three slides, low, with a slow tremble and an octave over them.</summary>
        public static float[] RenderWhale()
        {
            var s = new float[(int)(Rate * 9.0)];
            foreach (var (from, len, a, b, c, amp) in new[] { (0.2, 2.3, 180.0, 310.0, 150.0, 0.8), (2.9, 1.5, 240.0, 420.0, 390.0, 0.55), (4.6, 2.6, 360.0, 170.0, 118.0, 0.9) })
            {
                double phase = 0;
                int i0 = (int)(from * Rate), n = (int)(len * Rate);
                for (int i = 0; i < n && i0 + i < s.Length; i++)
                {
                    double u = i / (double)n, t = i / (double)Rate;
                    double hz = (1 - u) * (1 - u) * a + 2 * u * (1 - u) * b + u * u * c;
                    hz *= 1 + 0.012 * Math.Sin(2 * Math.PI * 5.1 * t) * Math.Min(1, u * 3);
                    phase += 2 * Math.PI * hz / Rate;
                    double env = Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.8)), 1.3);
                    s[i0 + i] += (float)(amp * env * (0.72 * Math.Sin(phase) + 0.2 * Math.Sin(2 * phase + 0.4) + 0.08 * Math.Sin(3 * phase)));
                }
            }
            return Echo(s, 1100f, 0.5f, 0.85f);
        }

        /// <summary>Through the water (or a great hall: Dwarves/Model/HoldSounds.cs): the top end taken off at cut (Hz), an
        /// echo of wet (four combs and two all-passes, long and dull), brought to peak.</summary>
        public static float[] Echo(float[] dry, float cut, float wet, float peak)
        {
            int n = dry.Length;
            float k = 1f - MathF.Exp(-2f * MathF.PI * cut / Rate), a = 0f, b = 0f;
            var x = new float[n];
            for (int i = 0; i < n; i++) { a += (dry[i] - a) * k; b += (a - b) * k; x[i] = b; }
            var echo = new float[n];
            foreach (var (d, g) in new[] { (1931, 0.86f), (2213, 0.85f), (2477, 0.84f), (2777, 0.83f) })
            {
                var buf = new float[d]; float low = 0f;
                for (int i = 0, p = 0; i < n; i++) { float o = buf[p]; low += (o - low) * 0.45f; buf[p] = x[i] + low * g; echo[i] += o * 0.25f; if (++p == d) p = 0; }
            }
            foreach (int d in new[] { 347, 113 })
            {
                var buf = new float[d];
                for (int i = 0, p = 0; i < n; i++) { float o = buf[p], v = echo[i] + o * 0.6f; echo[i] = o - v * 0.6f; buf[p] = v; if (++p == d) p = 0; }
            }
            float top = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                // (faded out at the very end, so it never stops with a click)
                float end = Math.Min(1f, (n - i) / (Rate * 0.4f));
                x[i] = (x[i] * (1f - wet) + echo[i] * wet * 1.6f) * end;
                top = MathF.Max(top, MathF.Abs(x[i]));
            }
            for (int i = 0; i < n; i++) x[i] *= peak / top;
            return x;
        }
    }
}
