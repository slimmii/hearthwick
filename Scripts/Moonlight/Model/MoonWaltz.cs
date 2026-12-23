// The waltz the elves dance to (engine-free), made here as every sound of the game is: small bells carry the tune, a harp plucks
// the bass and the chords, and a few high notes fall like drops. One round of the dance long (LilyNight.RoundSeconds: sixteen
// bars, four to a figure), and it runs on into itself: what still rings at the end rings on over the beginning, so it loops
// without a seam. Render takes a few tens of milliseconds, off the main thread (LilyElvesFeature.cs).
using System;

namespace Hearthwick.Moonlight.Model
{
    public static class MoonWaltz
    {
        public const int Rate = 22050;

        /// <summary>The chords, a bar each: the bass note and the two of the after beats (MIDI).</summary>
        static readonly int[][] Chords =
        {
            // they sway
            new[] { 43, 59, 62 }, new[] { 40, 59, 64 }, new[] { 45, 60, 64 }, new[] { 38, 60, 66 },
            // they twirl
            new[] { 43, 59, 62 }, new[] { 47, 59, 63 }, new[] { 40, 59, 64 }, new[] { 48, 60, 64 },
            // they hop
            new[] { 48, 60, 64 }, new[] { 43, 59, 62 }, new[] { 45, 60, 64 }, new[] { 38, 60, 66 },
            // they fly
            new[] { 43, 59, 62 }, new[] { 48, 60, 67 }, new[] { 38, 60, 66 }, new[] { 38, 57, 60 },
        };
        /// <summary>The tune: note (0 rests) and its beats, bar by bar.</summary>
        static readonly (int Note, float Beats)[] Tune =
        {
            (74, 1), (79, 1.5f), (78, .5f),   (76, 2), (74, 1),   (72, 1), (76, 1.5f), (74, .5f),   (69, 2), (74, 1),
            (71, .5f), (74, .5f), (79, .5f), (83, .5f), (79, .5f), (74, .5f),   (75, .5f), (78, .5f), (83, 2),   (79, .5f), (76, .5f), (71, .5f), (76, .5f), (79, 1),   (76, 3),
            (79, 1), (76, 1), (72, 1),   (74, 1), (71, 1), (67, 1),   (72, .5f), (74, .5f), (76, 1), (81, 1),   (78, 1), (74, 1), (0, 1),
            (83, 1.5f), (81, .5f), (79, 1),   (84, 2), (79, 1),   (81, 1), (78, 1), (74, 1),   (76, .5f), (74, .5f), (72, .5f), (69, .5f), (66, .5f), (72, .5f),
        };

        static double Hz(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

        public static float[] Render()
        {
            int n = (int)MathF.Round(Rate * LilyNight.RoundSeconds);
            var s = new float[n];
            float beat = LilyNight.Beat;
            for (int bar = 0; bar < Chords.Length; bar++)
            {
                float t0 = bar * 3 * beat;
                var c = Chords[bar];
                Harp(s, t0, c[0], 0.30, 1.6);
                for (int k = 1; k <= 2; k++)
                {
                    // (the after beats a little late, and rolled)
                    Harp(s, t0 + k * beat + 0.012f, c[1], 0.12, 0.9);
                    Harp(s, t0 + k * beat + 0.035f, c[2], 0.12, 0.9);
                }
                // drops
                for (int k = 0; k < 3; k++)
                {
                    int d = (bar * 7 + k * 5) % 9;
                    if (d < 4) Bell(s, t0 + (k + 0.5f) * beat, c[1 + (d & 1)] + 36, 0.035, 0.5);
                }
            }
            float at = 0f;
            foreach (var (note, beats) in Tune)
            {
                if (note > 0) { Bell(s, at * beat, note, 0.26, 0.8 + 0.35 * beats); Bell(s, at * beat + 0.006f, note + 12, 0.05, 0.6); }
                at += beats;
            }
            return Room(s);
        }

        /// <summary>A small bell under a felt hammer: a sine, its octave, and two bright overtones that are soon gone.</summary>
        static void Bell(float[] s, float at, int note, double amp, double life)
        {
            double hz = Hz(note);
            foreach (var (ratio, a, l) in new[] { (1.0, 1.0, 1.0), (2.0, 0.18, 0.6), (4.0, 0.22, 0.22), (6.7, 0.06, 0.08) }) Add(s, at, hz * ratio, amp * a, life * l, 0.002);
        }

        /// <summary>A plucked string: its harmonics, the higher the sooner gone.</summary>
        static void Harp(float[] s, float at, int note, double amp, double life)
        {
            double hz = Hz(note);
            for (int k = 1; k <= 7 && hz * k < 6000; k++) Add(s, at, hz * k * (1 + 0.0002 * k * k), amp * Math.Abs(Math.Sin(Math.PI * k * 0.29)) / Math.Pow(k, 1.15), life / (0.55 + 0.45 * k), 0.004);
        }

        static void Add(float[] s, float at, double hz, double amp, double life, double attack)
        {
            if (hz > Rate * 0.45) return;
            int i0 = (int)(at * Rate), len = (int)(Math.Min(life * 6.0, 6.0) * Rate);
            // (a turning phasor: no sine for every sample)
            double w = 2 * Math.PI * hz / Rate, cr = Math.Cos(w), ci = Math.Sin(w), x = 1, y = 0, fall = Math.Exp(-1.0 / (life * Rate)), env = amp;
            int rise = Math.Max(1, (int)(attack * Rate));
            for (int i = 0; i < len; i++)
            {
                (x, y) = (x * cr - y * ci, x * ci + y * cr);
                env *= fall;
                s[(i0 + i) % s.Length] += (float)(env * y * (i < rise ? i / (double)rise : 1.0));
            }
        }

        /// <summary>The night air over the water: a soft echo, itself run round the loop until it repeats, and the whole to 0.8.</summary>
        static float[] Room(float[] dry)
        {
            int n = dry.Length;
            var wet = new float[n];
            foreach (var (delay, g) in new[] { (1557, 0.80f), (1867, 0.78f), (2269, 0.76f), (2689, 0.74f) })
            {
                var line = new float[delay];
                float low = 0f;
                // (twice round: by the second time what it rings with is the end of the round before)
                for (int pass = 0, p = 0; pass < 2; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float o = line[p];
                        low += (o - low) * 0.45f;
                        line[p] = dry[i] + low * g;
                        if (++p == delay) p = 0;
                        if (pass == 1) wet[i] += o * 0.25f;
                    }
            }
            float top = 1e-6f;
            for (int i = 0; i < n; i++) { dry[i] = dry[i] * 0.85f + wet[i] * 0.3f; top = MathF.Max(top, MathF.Abs(dry[i])); }
            for (int i = 0; i < n; i++) dry[i] *= 0.8f / top;
            return dry;
        }
    }
}
