// What taking a record sounds like, made here rather than recorded (engine-free): the count (a soft horn note, a higher one for the
// start), the chime of a ring one rides through (played higher with every ring), a horn call at the end, a longer one for a new
// record, and two low notes for a ride that is over before its end.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Records.Model
{
    public static class RecordSounds
    {
        const int Rate = SeaSounds.Rate;

        /// <summary>A bell-like note.</summary>
        static void Bell(float[] s, double at, double hz, double amp, double life)
        {
            int o = (int)(at * Rate);
            foreach (var (r, a, l) in new[] { (1.0, 1.0, 1.0), (2.0, 0.35, 0.6), (2.76, 0.22, 0.35), (5.4, 0.1, 0.15) })
                for (int i = 0; o + i < s.Length; i++)
                {
                    double t = i / (double)Rate, env = Math.Exp(-t / (life * l)) * Math.Min(1.0, t / 0.003);
                    if (t > 0.05 && env < 3e-4) break;
                    s[o + i] += (float)(amp * a * env * Math.Sin(2 * Math.PI * hz * r * t));
                }
        }

        /// <summary>A horn's note: harmonics that open up with the breath, a slow quaver once it is held.</summary>
        static void Horn(float[] s, double at, double hz, double amp, double len)
        {
            int o = (int)(at * Rate), n = (int)((len + 0.12) * Rate);
            double phase = 0;
            for (int i = 0; i < n && o + i < s.Length; i++)
            {
                double t = i / (double)Rate, on = Math.Min(1.0, t / 0.035), off = t > len ? Math.Max(0.0, 1.0 - (t - len) / 0.12) : 1.0, env = on * off * (0.82 + 0.18 * Math.Exp(-t / 0.12));
                phase += 2 * Math.PI * hz * (1.0 + 0.004 * Math.Sin(2 * Math.PI * 5.2 * t) * Math.Min(1.0, t / 0.4)) / Rate;
                double v = 0;
                for (int k = 1; k <= 8; k++) v += Math.Sin(phase * k) * Math.Pow(0.62, k - 1) * Math.Min(1.0, env * 1.6 / (0.4 + 0.2 * k));
                s[o + i] += (float)(amp * env * v * 0.45);
            }
        }

        const double G4 = 392.0, C5 = 523.25, E5 = 659.26, G5 = 783.99, C6 = 1046.5;

        public static float[] RenderCount() { var s = new float[(int)(Rate * 0.7)]; Horn(s, 0, G4, 0.5, 0.16); return SeaSounds.Echo(s, 3200f, 0.12f, 0.4f); }
        public static float[] RenderGo() { var s = new float[(int)(Rate * 1.4)]; Horn(s, 0, C5, 0.42, 0.55); Horn(s, 0, G5, 0.3, 0.55); return SeaSounds.Echo(s, 3400f, 0.16f, 0.6f); }

        public static float[] RenderRing()
        {
            var s = new float[(int)(Rate * 1.8)];
            Bell(s, 0, C5, 0.32, 0.5); Bell(s, 0.07, E5, 0.3, 0.5); Bell(s, 0.14, G5, 0.3, 0.6); Bell(s, 0.22, C6, 0.32, 0.8);
            return SeaSounds.Echo(s, 5200f, 0.2f, 0.7f);
        }

        public static float[] RenderHome()
        {
            var s = new float[(int)(Rate * 2.2)];
            Horn(s, 0, G4, 0.42, 0.13); Horn(s, 0.17, G4, 0.42, 0.13); Horn(s, 0.34, C5, 0.42, 0.75); Horn(s, 0.34, E5, 0.28, 0.75);
            return SeaSounds.Echo(s, 3400f, 0.2f, 0.8f);
        }

        public static float[] RenderRecord()
        {
            var s = new float[(int)(Rate * 4.2)];
            foreach (var (t, hz, len) in new[] { (0.0, G4, 0.12), (0.16, C5, 0.12), (0.32, E5, 0.12), (0.48, G5, 0.38), (0.94, E5, 0.12), (1.1, G5, 1.3) })
            {
                Horn(s, t, hz, 0.36, len);
                Horn(s, t, hz * 0.5, 0.24, len);
                if (len > 0.3) Horn(s, t, hz == G5 ? E5 : C5, 0.22, len);
            }
            Bell(s, 1.1, C6, 0.16, 1.2); Bell(s, 1.24, C6 * 1.25, 0.13, 1.1); Bell(s, 1.38, C6 * 1.5, 0.12, 1.1); Bell(s, 1.52, C6 * 2, 0.1, 1.2);
            return SeaSounds.Echo(s, 3600f, 0.22f, 0.9f);
        }

        public static float[] RenderLost() { var s = new float[(int)(Rate * 1.5)]; Horn(s, 0, 293.66, 0.4, 0.24); Horn(s, 0.32, 220.0, 0.42, 0.6); return SeaSounds.Echo(s, 2400f, 0.16f, 0.6f); }
    }
}
