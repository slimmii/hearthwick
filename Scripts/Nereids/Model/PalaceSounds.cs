// The knock on Pearlspire's gate, made here rather than recorded (engine-free), as the sea's sounds are (SeaLife/Model/
// SeaSounds.cs) and Emberhold's knock (Dwarves/Model/HoldSounds.cs): three blows of a gold ring on a door of mother-of-pearl,
// each a warm, round knock with a clear ring over it, the halls answering long and soft; then, behind the gate, a shimmer of
// shell chimes before the voice. And what goes on there all the time: the rush of the queens' cascades, and far voices in
// the water over the palace.
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Nereids.Model
{
    public static class PalaceSounds
    {
        /// <summary>When the three blows fall, and when the chimes begin and have died away (seconds in).</summary>
        public static readonly float[] Blows = { 0.02f, 0.5f, 0.98f };
        public const float ChimeFrom = 1.65f, ChimeTo = 2.7f;

        /// <summary>A cascade falling into the sea, from near its foot: a deep rush and a bright hiss over it, both never quite the
        /// same (six seconds that go round: its end runs over into its beginning).</summary>
        public static float[] RenderFall()
        {
            const int rate = SeaSounds.Rate, n = rate * 6, over = rate / 2;
            var s = new float[n + over];
            var rnd = new Random(77);
            float low = 0f, low2 = 0f, mid = 0f, body = 0f, top = 1e-6f;
            for (int i = 0; i < s.Length; i++)
            {
                double t = 2 * Math.PI * i / n;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                low += (w - low) * 0.035f; low2 += (low - low2) * 0.05f; mid += (w - mid) * 0.42f; body += (mid - body) * 0.12f;
                float swell = 1f + 0.16f * (float)Math.Sin(3 * t) + 0.1f * (float)Math.Sin(7 * t + 1.3), hiss = 1f + 0.2f * (float)Math.Sin(5 * t + 0.7) + 0.1f * (float)Math.Sin(13 * t);
                s[i] = low2 * 5.2f * swell + (mid - body) * 0.3f * hiss + body * 0.75f * swell;
            }
            var x = new float[n];
            for (int i = 0; i < n; i++)
            {
                float f = i < over ? i / (float)over : 1f;
                x[i] = i < over ? s[i] * MathF.Sqrt(f) + s[n + i] * MathF.Sqrt(1f - f) : s[i];
                top = MathF.Max(top, MathF.Abs(x[i]));
            }
            for (int i = 0; i < n; i++) x[i] *= 0.8f / top;
            return x;
        }

        const double SongBar = 6.4;
        /// <summary>What one hears in the water over the palace: far voices on a slow round of four chords, one of them singing over the
        /// others, on the hum of the deep (some twenty-six seconds that go round: what still rings at its end rings on over its
        /// beginning).</summary>
        public static float[] RenderSong()
        {
            const int rate = SeaSounds.Rate;
            int n = (int)(rate * SongBar * 4), tail = rate * 4;
            var s = new float[n + tail];
            var rnd = new Random(1207);
            // a voice on a soft "oo": its overtones as strong as the mouth lets them through, a little vibrato once it has settled
            void Voice(double at, double len, double hz, double amp, double open)
            {
                int i0 = (int)(at * rate), m = (int)(len * rate);
                double ph = rnd.NextDouble() * 6.28, beat = 4.6 + 0.8 * rnd.NextDouble(), off = 1 + 0.004 * (rnd.NextDouble() - 0.5), vp = rnd.NextDouble() * 6.28;
                static double Peak(double f, double at, double wide) { double d = (f - at) / wide; return 1 / (1 + d * d); }
                Span<float> a = stackalloc float[8];
                int parts = 0;
                for (int h = 1; h <= 8 && h * hz < 3600; h++, parts++)
                {
                    double f = h * hz;
                    a[h - 1] = (float)((0.12 + Peak(f, 380 + 240 * open, 150) + 0.5 * Peak(f, 760 + 330 * open, 170) + 0.14 * Peak(f, 2700, 300)) / Math.Pow(h, 0.9));
                }
                for (int i = 0; i < m && i0 + i < s.Length; i++)
                {
                    double t = i / (double)rate, u = i / (double)m;
                    ph += 2 * Math.PI * hz * off * (1 + 0.0055 * Math.Min(1, t / 1.4) * Math.Sin(2 * Math.PI * beat * t + vp)) / rate;
                    float env = (float)(amp * Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.75)), 1.5)), v = 0f;
                    for (int h = 0; h < parts; h++) v += a[h] * MathF.Sin((float)(ph * (h + 1) % (2 * Math.PI)));
                    s[i0 + i] += env * v;
                }
            }
            double[][] chords = { new[] { 146.8, 293.7, 370.0, 440.0 }, new[] { 123.5, 246.9, 293.7, 370.0 }, new[] { 98.0, 246.9, 293.7, 392.0 }, new[] { 110.0, 277.2, 329.6, 440.0 } };
            for (int c = 0; c < 4; c++)
                foreach (double hz in chords[c])
                    for (int k = 0; k < 2; k++) Voice(Math.Max(0, c * SongBar + 0.5 * rnd.NextDouble()), SongBar + 1.6, hz, hz < 200 ? 0.34 : 0.2, 0.1);
            foreach (var (at, len, hz) in new[] { (1.6, 2.6, 587.3), (3.9, 3.4, 740.0), (7.6, 2.2, 659.3), (9.5, 3.8, 587.3), (14.2, 2.4, 493.9), (16.3, 1.9, 587.3), (18.0, 3.2, 784.0), (20.9, 2.0, 740.0), (22.6, 3.6, 659.3) })
                Voice(at, len, hz, 0.2, 0.45);
            var x = SeaSounds.Echo(s, 1500f, 0.62f, 1f);
            var loop = new float[n];
            for (int i = 0; i < n; i++) loop[i] = x[i] + (i < tail ? x[n + i] : 0f);
            // the hum: the slowest noise there is, coming and going with the swell far above
            float low = 0f, low2 = 0f; const int over = rate;
            var hum = new float[n + over];
            for (int i = 0; i < hum.Length; i++) { low += ((float)(rnd.NextDouble() * 2 - 1) - low) * 0.022f; low2 += (low - low2) * 0.03f; hum[i] = low2; }
            float most = 1e-6f, top = 1e-6f;
            foreach (float v in hum) most = MathF.Max(most, MathF.Abs(v));
            for (int i = 0; i < n; i++)
            {
                float f = i < over ? i / (float)over : 1f, h = i < over ? hum[i] * MathF.Sqrt(f) + hum[n + i] * MathF.Sqrt(1f - f) : hum[i];
                loop[i] += 0.34f / most * h * (1f + 0.35f * MathF.Sin(2 * MathF.PI * 5f * i / n));
                top = MathF.Max(top, MathF.Abs(loop[i]));
            }
            for (int i = 0; i < n; i++) loop[i] *= 0.8f / top;
            return loop;
        }

        public static float[] RenderKnock()
        {
            const int rate = SeaSounds.Rate;
            var s = new float[rate * 5];
            var rnd = new Random(9203);
            void Tone(double at, double hz, double amp, double life, double attack = 0.002)
            {
                int i0 = (int)(at * rate);
                double w = 2 * Math.PI * hz / rate;
                for (int i = 0; i0 + i < s.Length; i++)
                {
                    double t = i / (double)rate, env = Math.Exp(-t / life) * Math.Min(1.0, t / attack);
                    if (t > 0.01 && env < 1e-4) break;
                    s[i0 + i] += (float)(amp * env * Math.Sin(w * i));
                }
            }
            for (int k = 0; k < Blows.Length; k++)
            {
                double hard = k == 1 ? 0.8 : 1.0;
                // the door (low, round and short), the ring on it (clear, nearly in tune)
                foreach (var (hz, amp, life) in new[] { (72.0, 0.6, 0.2), (118.0, 0.4, 0.14), (392.0, 0.26, 0.5), (785.0, 0.12, 0.36), (1180.0, 0.05, 0.22) })
                    Tone(Blows[k], hz, hard * amp, life);
                int i0 = (int)(Blows[k] * rate);
                for (int i = 0; i < rate / 40; i++) s[i0 + i] += (float)(hard * 0.18 * (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (rate * 0.003)));
            }
            // the chimes: small shells of a pentatonic set, one after another and a little apart, each with the high partial a
            // little bell has
            double[] notes = { 2349.3, 2093.0, 1760.0, 1568.0, 1318.5, 1568.0, 1760.0 };
            for (int k = 0; k < notes.Length; k++)
            {
                double at = ChimeFrom + (ChimeTo - ChimeFrom - 0.35) * k / (notes.Length - 1) + 0.03 * rnd.NextDouble();
                double amp = 0.1 * (1.0 - 0.06 * k);
                Tone(at, notes[k], amp, 0.55, 0.004);
                Tone(at, notes[k] * 2.76, amp * 0.3, 0.18, 0.004);
            }
            return SeaSounds.Echo(s, 3600f, 0.5f, 0.85f);
        }
    }
}
