// The tune one plays on the guitar by a campfire, and the guitar that plays it (engine-free): nothing is recorded, the
// sound is made here, string by string. A slow fingerpicked piece in E minor, in three, the third fret of the two high
// strings held down through every chord (Em7, Cadd9, G, Dsus4, Am7) so they ring on: a sparse opening, the
// arpeggios, a melody over them, and harmonics at the end, which leads back to the start (it loops).
//
// The strings are plucked strings of Karplus-Strong (a loop of delay as long as one period of the note, a little loss
// each time round, so it rings and darkens as it dies away): a burst of soft noise, darker for a gentle pluck, with the
// notch where the finger plucks it; a string plucked again starts over, one the next chord does not want is damped.
// Then a wooden body (two low resonances), a soft top end and a big reverb, and the end's ringing is laid over the
// start, so the loop has no seam. Render takes a fraction of a second; the game does it once, off the main thread.
using System;
using System.Collections.Generic;

namespace Hearthwick.Campfire.Model
{
    public static class GuitarSong
    {
        public const int Rate = 32000;
        public const double Bpm = 72, Beat = 60.0 / Bpm, Eighth = Beat / 2, Bar = Beat * 3;
        /// <summary>The open strings, low E to high e (midi notes).</summary>
        static readonly int[] Open = { 40, 45, 50, 55, 59, 64 };

        public readonly struct Note
        {
            public readonly double T;
            public readonly int String, Fret;
            public readonly float Vel;
            public readonly bool Harmonic;
            public Note(double t, int s, int f, float v, bool h = false) { T = t; String = s; Fret = f; Vel = v; Harmonic = h; }
            public double Hz => 440.0 * Math.Pow(2, (Open[String] + Fret + (Harmonic ? 12 : 0) - 69) / 12.0);
        }

        /// <summary>A chord: the fret of each string (-1 not played), and the bass string and the other one it alternates with.</summary>
        sealed record Chord(string Name, int[] Frets, int Bass, int Bass2);
        static readonly Chord Em7 = new("Em7", new[] { 0, 2, 2, 0, 3, 3 }, 0, 2);
        static readonly Chord Cadd9 = new("Cadd9", new[] { -1, 3, 2, 0, 3, 3 }, 1, 2);
        static readonly Chord G = new("G", new[] { 3, 2, 0, 0, 3, 3 }, 0, 2);
        static readonly Chord Dsus4 = new("Dsus4", new[] { -1, -1, 0, 2, 3, 3 }, 2, 3);
        static readonly Chord D = new("D", new[] { -1, -1, 0, 2, 3, 2 }, 2, 3);
        static readonly Chord Am7 = new("Am7", new[] { -1, 0, 2, 0, 1, 3 }, 1, 2);

        // the sections: two bars a chord
        static readonly Chord[] A = { Em7, Em7, Cadd9, Cadd9, G, G, Dsus4, Dsus4 };
        static readonly Chord[] B = { Am7, Am7, Cadd9, Cadd9, Em7, Em7, Dsus4, D };
        /// <summary>A melody on the high e: per bar, (eighth, fret) pairs.</summary>
        static readonly (int At, int Fret)[][] TuneB =
        {
            new[] { (0, 5), (4, 3) }, new[] { (0, 0), (3, 3) }, new[] { (0, 3), (2, 5), (4, 7) }, new[] { (0, 5), (3, 3) },
            new[] { (0, 2), (2, 3), (4, 0) }, new[] { (0, 3), (3, 0) }, new[] { (0, 3), (3, 2) }, new[] { (0, 2), (4, 0) },
        };
        static readonly (int At, int Fret)[][] TuneEnd =
        {
            new[] { (0, 7), (3, 5) }, new[] { (0, 3), (3, 2) }, new[] { (0, 0), (3, 3) }, new[] { (0, 3) },
            new[] { (0, 7), (2, 5), (4, 3) }, new[] { (0, 3) }, new[] { (0, 2), (3, 0) }, null,
        };

        enum Style { Sparse, Arpeggio, Melody, End }

        /// <summary>When each bar starts and its chord (for the hands), and the notes, over one pass (Length seconds).</summary>
        public static readonly List<(double T, string Chord)> Bars = new();
        public static readonly List<Note> Notes = new();
        public static double Length { get; private set; }
        /// <summary>When the strings a chord change damps go quiet, per note index in Notes: -1 none (set with the score).</summary>
        static readonly List<(double T, int String)> Damps = new();

        static GuitarSong() => Compose();

        static float Jit(int a, int b) => (float)(Hash(a, b) - 0.5);
        static double Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (double)0x1000000;
        }

        static void Compose()
        {
            Bars.Clear(); Notes.Clear(); Damps.Clear();
            double t = 0;
            int bar = 0;
            Chord last = null;
            void Section(Chord[] chords, Style style, (int, int)[][] tune = null)
            {
                for (int i = 0; i < chords.Length; i++, bar++)
                {
                    var c = chords[i];
                    bool lastBar = i == chords.Length - 1, second = i % 2 == 1;
                    // (it slows a little into the end of a section, and a lot at the end of the piece)
                    double[] at = new double[7];
                    for (int e = 0; e <= 6; e++)
                    {
                        double stretch = lastBar ? (style == Style.End ? 1.0 + 0.5 * Math.Max(0, e - 1) / 5.0 : 1.0 + 0.12 * Math.Max(0, e - 3) / 3.0) : 1.0;
                        at[e] = e == 0 ? t : at[e - 1] + Eighth * stretch;
                    }
                    Bars.Add((t, c.Name));
                    // a chord change damps the strings it plays otherwise, or not at all
                    if (last != null && last != c)
                        for (int s = 0; s < 6; s++)
                            if (c.Frets[s] != last.Frets[s]) Damps.Add((t - 0.01, s));
                    last = c;
                    int n = 0;
                    void P(int e, int s, float v, int fret = int.MinValue, bool harm = false)
                    {
                        int f = fret == int.MinValue ? c.Frets[s] : fret;
                        if (f < 0) return;
                        double when = at[e] + Jit(bar * 16 + n, 7) * 0.018;
                        float vel = Math.Clamp(v + Jit(bar * 16 + n, 9) * 0.12f, 0.2f, 1f);
                        Notes.Add(new Note(Math.Max(0, when), s, f, vel, harm));
                        n++;
                    }
                    int b = second ? c.Bass2 : c.Bass;
                    switch (style)
                    {
                        case Style.Sparse:
                            P(0, c.Bass, 0.72f);
                            if (!second) { P(3, 5, 0.42f); P(4, 4, 0.38f); }
                            else { P(2, 3, 0.4f); P(4, 5, 0.36f); }
                            break;
                        case Style.Arpeggio:
                            P(0, b, 0.75f);
                            if (!second) { P(1, 3, 0.5f); P(2, 4, 0.52f); P(3, 5, 0.58f); P(4, 4, 0.48f); P(5, 3, 0.44f); }
                            else { P(1, 4, 0.5f); P(2, 3, 0.46f); P(3, 5, 0.56f); P(4, 3, 0.44f); P(5, 4, 0.47f); }
                            break;
                        case Style.Melody:
                        case Style.End:
                        {
                            var line = tune?[i];
                            if (style == Style.End && lastBar)
                            {
                                // harmonics, rolled slowly from the bass up, and left to ring
                                P(0, 0, 0.6f, 0);
                                for (int s = 3; s < 6; s++) P(1 + (s - 3), s, 0.55f, 0, true);
                                break;
                            }
                            P(0, b, 0.74f);
                            P(1, 3, 0.44f); P(2, 4, 0.46f); P(4, 3, 0.4f); P(5, 4, 0.43f);
                            if (line != null) foreach (var (e, f) in line) P(e, 5, 0.66f, f);
                            break;
                        }
                    }
                    t = at[6];
                }
            }
            Section(A, Style.Sparse);
            Section(A, Style.Arpeggio);
            Section(B, Style.Melody, TuneB);
            Section(A, Style.Arpeggio);
            Section(B, Style.Melody, TuneB);
            Section(A, Style.End, TuneEnd);
            // the last harmonics ring a bar and a half before it starts again
            Length = t + Bar * 0.5;
            Notes.Sort((x, y) => x.T.CompareTo(y.T));
        }

        /// <summary>The chord at t seconds into the piece (looping).</summary>
        public static string ChordAt(double t)
        {
            t = Wrap(t);
            string c = Bars[0].Chord;
            foreach (var b in Bars) { if (b.T > t) break; c = b.Chord; }
            return c;
        }

        /// <summary>Seconds since the last note was plucked at t (looping), and the string it was on.</summary>
        public static (double Since, int String) LastPluck(double t)
        {
            t = Wrap(t);
            int lo = 0, hi = Notes.Count - 1, at = -1;
            while (lo <= hi) { int m = (lo + hi) / 2; if (Notes[m].T <= t) { at = m; lo = m + 1; } else hi = m - 1; }
            if (at < 0) { var l = Notes[^1]; return (t + Length - l.T, l.String); }
            return (t - Notes[at].T, Notes[at].String);
        }

        public static double Wrap(double t) { t %= Length; return t < 0 ? t + Length : t; }

        // ---- the sound

        sealed class GString
        {
            readonly float[] buf = new float[2048];
            int n, idx;
            float g, s = 0.45f, c, apx, apy, prev, damp = 1f;
            public bool On;

            public void Pluck(double hz, float vel, bool harmonic, int rate, Random rnd, float t60)
            {
                double period = rate / hz - 0.5;
                n = (int)Math.Floor(period);
                double d = period - n;
                if (d < 0.1) { n--; d += 1; }
                n = Math.Clamp(n, 2, buf.Length - 1);
                c = (float)((1 - d) / (1 + d));
                g = (float)Math.Pow(10, -3.0 / (t60 * hz));
                s = harmonic ? 0.3f : 0.45f;
                damp = 1f;
                // a burst of noise as long as the period, softened (a finger, not a pick: darker when gentle) and notched where
                // the string is plucked
                float bright = harmonic ? 0.1f : 0.18f + 0.42f * vel, y1 = 0, y2 = 0;
                var ex = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float x = (float)(rnd.NextDouble() * 2 - 1);
                    y1 += bright * (x - y1); y2 += bright * (y1 - y2);
                    ex[i] = y2;
                }
                // (harmonics are smooth: half a sine over the loop, pure as a bell)
                if (harmonic) for (int i = 0; i < n; i++) ex[i] = ex[i] * 0.3f + 0.7f * (float)Math.Sin(Math.PI * 2 * i / n) * 0.5f;
                int m = Math.Max(1, (int)(n * (harmonic ? 0.5 : 0.17)));
                float mean = 0;
                for (int i = 0; i < n; i++) { buf[i] = ex[i] - (i >= m ? ex[i - m] : 0f); mean += buf[i]; }
                mean /= n;
                float peak = 1e-6f;
                for (int i = 0; i < n; i++) { buf[i] -= mean; peak = Math.Max(peak, Math.Abs(buf[i])); }
                float k = vel * vel * 0.9f / peak + 0f;
                for (int i = 0; i < n; i++) buf[i] *= k;
                idx = 0; prev = 0; apx = 0; apy = 0;
                On = true;
            }

            /// <summary>Lays a finger on it: it dies away in a fraction of a second.</summary>
            public void Damp(int rate) => damp = (float)Math.Pow(10, -3.0 / (0.18 * rate));

            public float Tick()
            {
                if (!On) return 0f;
                float o = buf[idx];
                float lp = (1 - s) * o + s * prev; prev = o;
                float ap = c * lp + apx - c * apy; apx = lp; apy = ap;
                buf[idx] = ap * g * damp;
                if (++idx >= n) idx = 0;
                return o;
            }
        }

        sealed class Biquad
        {
            readonly float b0, b2, a1, a2; float x1, x2, y1, y2;
            public Biquad(double hz, double q, int rate)
            {
                double w = 2 * Math.PI * hz / rate, al = Math.Sin(w) / (2 * q), a0 = 1 + al;
                b0 = (float)(al / a0); b2 = (float)(-al / a0); a1 = (float)(-2 * Math.Cos(w) / a0); a2 = (float)((1 - al) / a0);
            }
            public float Tick(float x) { float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }

        /// <summary>Freeverb's room: eight damped combs side by side, four allpasses after.</summary>
        sealed class Reverb
        {
            static readonly int[] CombLen = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 }, ApLen = { 556, 441, 341, 225 };
            readonly float[][] comb, ap; readonly int[] ci, ai; readonly float[] store;
            const float Feedback = 0.86f, Damping = 0.32f;
            public Reverb(int rate)
            {
                comb = new float[CombLen.Length][]; ci = new int[CombLen.Length]; store = new float[CombLen.Length];
                for (int i = 0; i < CombLen.Length; i++) comb[i] = new float[Math.Max(1, CombLen[i] * rate / 44100)];
                ap = new float[ApLen.Length][]; ai = new int[ApLen.Length];
                for (int i = 0; i < ApLen.Length; i++) ap[i] = new float[Math.Max(1, ApLen[i] * rate / 44100)];
            }
            public float Tick(float x)
            {
                float o = 0, inp = x * 0.03f;
                for (int i = 0; i < comb.Length; i++)
                {
                    var b = comb[i]; float y = b[ci[i]];
                    store[i] = y * (1 - Damping) + store[i] * Damping;
                    b[ci[i]] = inp + store[i] * Feedback;
                    if (++ci[i] >= b.Length) ci[i] = 0;
                    o += y;
                }
                for (int i = 0; i < ap.Length; i++)
                {
                    var b = ap[i]; float bo = b[ai[i]];
                    float y = -o + bo; b[ai[i]] = o + bo * 0.5f;
                    if (++ai[i] >= b.Length) ai[i] = 0;
                    o = y;
                }
                return o;
            }
        }

        /// <summary>One pass of the piece, mono, -1..1 (its loudest at 0.9), made to loop: the ringing past the end is laid over
        /// the start. Always the same samples.</summary>
        public static float[] Render(int rate = Rate)
        {
            int len = (int)(Length * rate), tail = 5 * rate;
            var output = new float[len + tail];
            var strings = new GString[6];
            for (int i = 0; i < 6; i++) strings[i] = new GString();
            var rnd = new Random(1207);
            var lowBody = new Biquad(105, 3.5, rate); var midBody = new Biquad(215, 3.0, rate);
            var room = new Reverb(rate);
            var pre = new float[(int)(0.025 * rate)];
            int pi = 0, ni = 0, di = 0;
            float soft = 0, hp = 0, hpx = 0;
            float softK = (float)(1 - Math.Exp(-2 * Math.PI * 5200.0 / rate));
            var damps = new List<(double T, int String)>(Damps);
            damps.Sort((a, b) => a.T.CompareTo(b.T));
            for (int i = 0; i < output.Length; i++)
            {
                double t = (double)i / rate;
                while (di < damps.Count && damps[di].T <= t) { strings[damps[di].String].Damp(rate); di++; }
                while (ni < Notes.Count && Notes[ni].T <= t)
                {
                    var nt = Notes[ni++];
                    float t60 = (nt.Harmonic ? 9f : 7.5f) - 0.75f * nt.String;
                    strings[nt.String].Pluck(nt.Hz, nt.Vel, nt.Harmonic, rate, rnd, t60);
                }
                float dry = 0;
                for (int s = 0; s < 6; s++) dry += strings[s].Tick();
                // the wooden body, a soft top, no rumble
                dry += 0.5f * lowBody.Tick(dry) + 0.35f * midBody.Tick(dry);
                soft += softK * (dry - soft);
                hp = 0.996f * (hp + soft - hpx); hpx = soft;
                float x = hp;
                float wet = room.Tick(pre[pi]);
                pre[pi] = x; if (++pi >= pre.Length) pi = 0;
                output[i] = 0.78f * x + 0.55f * wet;
            }
            var loop = new float[len];
            Array.Copy(output, loop, len);
            for (int i = 0; i < tail; i++) loop[i % len] += output[len + i];
            float peak = 1e-6f;
            foreach (var v in loop) peak = Math.Max(peak, Math.Abs(v));
            float k = 0.9f / peak;
            for (int i = 0; i < len; i++) loop[i] *= k;
            return loop;
        }
    }
}
