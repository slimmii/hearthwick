// What a rune stone sounds like when it wakes (engine-free), made here rather than recorded, as the guitar's tune and the
// sea's bell are: a low hum of the stone that swells while the rune lights up stroke by stroke, a soft glassy chime as
// each stroke is done (going up the scale), and at the end the rune's own note (Rune.Note, one of a pentatonic scale, so
// any two stones heard together sound well; the sea's runes lower, the deeper they lie), with its octave, ringing out. Out in the open a little air round it; in a
// cave a long echo; under the sea dull and far. Render takes some tens of milliseconds: the game does it off the main
// thread, once for each rune and place it is heard in (Runestones/RuneSound.cs).
using System;

namespace Hearthwick.Runestones.Model
{
    public enum RuneRoom { Open, Cave, Sea }

    public static class RuneSounds
    {
        public const int Rate = 22050;
        /// <summary>How long the rune takes to light up, stroke by stroke (seconds), and when the light starts.</summary>
        public const float Trace = 2.4f, Start = 0.35f;
        /// <summary>The stones' hum (D2) and the note a rune's own note counts from (D4).</summary>
        const double Hum = 73.42, Root = 293.66;

        public static float[] Render(Rune r, RuneRoom room)
        {
            int n = (int)(Rate * (Start + Trace + 4.2f));
            var s = new float[n];
            float end = Start + Trace;
            // the hum: swells while it lights, holds a moment, dies away after the last note; two voices a hair apart beat slowly
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double up = Math.Clamp((t - 0.05) / (Start + Trace * 0.8), 0, 1), env = up * up * (3 - 2 * up) * Math.Exp(-Math.Max(0, t - end - 0.4) / 0.9);
                if (env < 1e-4 && t > end) break;
                double w = 2 * Math.PI * Hum * t, w2 = 2 * Math.PI * Hum * 1.004 * t;
                double v = 0.55 * Math.Sin(w) + 0.35 * Math.Sin(w2 + 0.7) + 0.18 * Math.Sin(2 * w) * (0.5 + 0.5 * up) + 0.07 * Math.Sin(3 * w2) * up;
                s[i] += (float)(0.34 * env * v);
            }
            // a chime at the end of every stroke, going up the scale
            var seg = Runes.Segments(r);
            int[] steps = { 0, 2, 4, 7, 9, 12, 14 };
            // (from an octave under the rune's note; the sea's runes, low already, from their note itself)
            int from = r.Note < 0 ? r.Note : r.Note - 12;
            for (int k = 0; k < r.Strokes.Length; k++)
            {
                float to = 0f;
                foreach (var g in seg) if (g.Stroke == k) to = g.To;
                if (k == r.Strokes.Length - 1) break;                 // (the last one is the rune's own note)
                Chime(s, Start + to * Trace, Root * Math.Pow(2, (from + steps[k % steps.Length]) / 12.0), 0.3, 1.1);
            }
            // the rune's own note, and its octave
            Chime(s, end, Root * Math.Pow(2, r.Note / 12.0), 0.75, 2.6);
            Chime(s, end + 0.012f, Root * Math.Pow(2, (r.Note + 12) / 12.0), 0.3, 1.8);
            return room switch
            {
                RuneRoom.Cave => Echo(s, 3600f, 0.55f, 0.82f, 0.9f),
                RuneRoom.Sea => Echo(s, 1300f, 0.45f, 0.78f, 0.8f),
                _ => Echo(s, 6500f, 0.22f, 0.62f, 0.85f),
            };
        }

        /// <summary>A glassy chime struck at `at` seconds: a sine with two soft overtones and one a little off, each dying
        /// at its own pace.</summary>
        static void Chime(float[] s, float at, double hz, double amp, double life)
        {
            int i0 = (int)(at * Rate);
            foreach (var (ratio, a, l) in new[] { (1.0, 1.0, 1.0), (2.0, 0.32, 0.55), (3.0, 0.12, 0.35), (4.16, 0.08, 0.2) })
            {
                double w = 2 * Math.PI * hz * ratio / Rate;
                for (int i = 0; i0 + i < s.Length; i++)
                {
                    double t = i / (double)Rate, env = Math.Exp(-t / (life * l)) * Math.Min(1.0, t / 0.003);
                    if (env < 1e-4) break;
                    s[i0 + i] += (float)(amp * a * env * Math.Sin(w * i));
                }
            }
        }

        /// <summary>The top end taken off at cut (Hz), an echo of wet (four combs, two all-passes; feedback how long it
        /// rings), brought to peak.</summary>
        static float[] Echo(float[] dry, float cut, float wet, float feedback, float peak)
        {
            int n = dry.Length;
            float k = 1f - MathF.Exp(-2f * MathF.PI * cut / Rate), a = 0f, b = 0f;
            var x = new float[n];
            for (int i = 0; i < n; i++) { a += (dry[i] - a) * k; b += (a - b) * k; x[i] = b; }
            var echo = new float[n];
            foreach (var (d, g) in new[] { (1117, 1.0f), (1277, 0.99f), (1423, 0.98f), (1601, 0.97f) })
            {
                var buf = new float[d]; float low = 0f;
                for (int i = 0, p = 0; i < n; i++) { float o = buf[p]; low += (o - low) * 0.5f; buf[p] = x[i] + low * g * feedback; echo[i] += o * 0.25f; if (++p == d) p = 0; }
            }
            foreach (int d in new[] { 389, 127 })
            {
                var buf = new float[d];
                for (int i = 0, p = 0; i < n; i++) { float o = buf[p], v = echo[i] + o * 0.6f; echo[i] = o - v * 0.6f; buf[p] = v; if (++p == d) p = 0; }
            }
            float top = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                // (faded out at the very end, so it never stops with a click)
                float fade = Math.Min(1f, (n - i) / (Rate * 0.5f));
                x[i] = (x[i] * (1f - wet) + echo[i] * wet * 1.6f) * fade;
                top = MathF.Max(top, MathF.Abs(x[i]));
            }
            for (int i = 0; i < n; i++) x[i] *= peak / top;
            return x;
        }
    }
}
