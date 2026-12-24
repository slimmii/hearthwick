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

        /// <summary>The horns that greet a guest: three of them, one after the other, a fifth and an octave apart, a long way in.</summary>
        public static float[] RenderHorns()
        {
            const int rate = SeaSounds.Rate;
            var s = new float[(int)(rate * 6.5)];
            foreach (var (from, len, hz, amp) in new[] { (0.0, 1.0, 87.3, 0.7), (0.9, 1.0, 130.8, 0.62), (1.8, 2.7, 87.3, 0.5), (1.84, 2.7, 130.8, 0.45), (1.88, 2.7, 174.6, 0.42) })
            {
                int i0 = (int)(from * rate), n = (int)(len * rate);
                double phase = 0, seed = hz * 0.37;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)rate, u = t / len, blow = Math.Min(1.0, t / 0.16) * Math.Min(1.0, (len - t) / 0.3);
                    // (it is blown up to its note, and trembles a little as it is held)
                    phase += 2 * Math.PI * hz * (1 - 0.035 * Math.Exp(-t / 0.05) + 0.004 * Math.Sin(2 * Math.PI * 4.7 * t + seed) * Math.Min(1.0, t)) / rate;
                    double v = 0, bright = 0.62 + 0.2 * blow * Math.Sin(Math.PI * u);
                    for (int h = 1; h <= 9; h++) v += Math.Pow(bright, h - 1) * Math.Sin(phase * h) / (h == 1 ? 1.6 : 1.0);
                    s[i0 + i] += (float)(amp * 0.4 * blow * v);
                }
            }
            return SeaSounds.Echo(s, 1500f, 0.42f, 0.8f);
        }

        /// <summary>The gate going open or shut, as long as that takes (HoldGate.Turning): the wheel on its ratchet, the bolts, the leaves
        /// grinding over the stone, and the blow as they come home.</summary>
        public static float[] RenderGate(float wheel, float slide)
        {
            const int rate = SeaSounds.Rate;
            var s = new float[(int)(rate * (wheel + slide + 1.6))];
            var rnd = new Random(411);
            void Clank(double at, double hard, double low)
            {
                int i0 = (int)(at * rate);
                foreach (var (r, amp, life) in new[] { (1.0, 0.8, 0.2), (1.63, 0.5, 0.13), (2.71, 0.34, 0.08), (4.2, 0.16, 0.04) })
                    for (int i = 0; i0 + i < s.Length && i < rate; i++) { double t = i / (double)rate; s[i0 + i] += (float)(hard * amp * Math.Exp(-t / life) * Math.Sin(2 * Math.PI * low * r * t)); }
                for (int i = 0; i0 + i < s.Length && i < rate / 20; i++) s[i0 + i] += (float)(hard * 0.4 * (rnd.NextDouble() * 2 - 1) * Math.Exp(-i / (rate * 0.008)));
            }
            for (int k = 0; k < 11; k++) Clank(0.05 + (wheel - 0.35) * k / 10.0, 0.22 + 0.05 * (k % 3), 310 + 24 * (k % 2));
            Clank(wheel - 0.14, 0.9, 74);
            Clank(wheel - 0.02, 0.7, 92);
            float a = 0f, b = 0f, c = 0f;
            for (int i = 0; i < slide * rate; i++)
            {
                double t = i / (double)rate, env = Math.Min(1.0, t / 0.5) * Math.Min(1.0, (slide - t) / 0.35);
                float n = (float)(rnd.NextDouble() * 2 - 1);
                a += (n - a) * 0.055f; b += (a - b) * 0.055f; c += (n - c) * 0.3f;
                double catches = 0.62 + 0.38 * Math.Sin(t * 13 + 2.2 * Math.Sin(t * 5.3)) * Math.Sin(t * 3.1);
                s[(int)(wheel * rate) + i] += (float)(env * catches * (b * 4.2 + c * 0.05));
            }
            Clank(wheel + slide - 0.05, 1.0, 52);
            return SeaSounds.Echo(s, 1800f, 0.28f, 0.9f);
        }

        /// <summary>Picks on rock: three of them, none in step with another, chips rattling down (loops).</summary>
        public static float[] RenderPicks()
        {
            const int Rate = SeaSounds.Rate;
            const float len = 4f;
            var a = new float[(int)(len * Rate)];
            var rnd = new Random(77);
            foreach (var (every, off, pitch, loud) in new[] { (0.8f, 0.05f, 1f, 1f), (1f, 0.42f, 1.22f, 0.75f), (0.6667f, 0.3f, 0.86f, 0.6f) })
                for (float t = off; t < len - 0.01f; t += every)
                {
                    int at = (int)((t + 0.03f * (float)rnd.NextDouble()) * Rate);
                    float l = loud * (0.7f + 0.3f * (float)rnd.NextDouble()), low = 0f;
                    for (int i = 0; i < Rate * 0.4f; i++)
                    {
                        float s = i / (float)Rate, n = (float)rnd.NextDouble() * 2f - 1f;
                        low += (n - low) * 0.3f;
                        float v = 0f;
                        // (iron ringing on stone, the blow itself, what comes loose)
                        foreach (var (f, d, g) in new[] { (2130f, 26f, 0.2f), (3470f, 34f, 0.14f), (5210f, 48f, 0.08f) }) v += g * MathF.Sin(MathF.Tau * f * pitch * s) * MathF.Exp(-d * s);
                        v += low * 1.1f * MathF.Exp(-55f * s) + n * 0.05f * MathF.Exp(-9f * s) * (i % 97 < 30 ? 1f : 0.2f);
                        a[(at + i) % a.Length] += v * l * 0.6f;
                    }
                }
            return a;
        }

        /// <summary>What the city sounds like from anywhere in it, going round: the forges' deep breath, the molten rivers, hammers far off
        /// on other terraces, each to its own time.</summary>
        public static float[] RenderCity()
        {
            const int rate = SeaSounds.Rate, secs = 24;
            int n = rate * secs;
            var s = new float[n];
            var rnd = new Random(77);
            // (noise drawn for a little longer than the round, its end laid under its beginning)
            int lap = rate * 2;
            var bed = new float[n + lap];
            float a = 0f, b = 0f;
            for (int i = 0; i < bed.Length; i++)
            {
                float v = (float)(rnd.NextDouble() * 2 - 1);
                a += (v - a) * 0.03f; b += (a - b) * 0.03f;
                double t = i / (double)rate;
                bed[i] = b * 2.6f * (float)(0.75 + 0.25 * Math.Sin(2 * Math.PI * t * 7 / secs));
            }
            for (int i = 0; i < n; i++) s[i] = i < lap ? bed[i] * i / lap + bed[n + i] * (1f - i / (float)lap) : bed[i];
            // the hammers: so many a round, so their beat goes on over its end
            foreach (var (beats, hz, amp, rest, off) in new[] { (20, 1180.0, 0.05, 5, 0.0), (15, 930.0, 0.06, 4, 0.37), (32, 1460.0, 0.026, 8, 0.11) })
                for (int k = 0; k < beats; k++)
                {
                    if (k % rest >= rest - 2) continue;
                    int i0 = (int)((k + off) * n / beats);
                    double hard = amp * (0.8 + 0.4 * rnd.NextDouble());
                    foreach (var (r, m, life) in new[] { (1.0, 1.0, 0.16), (2.76, 0.5, 0.09), (5.4, 0.2, 0.04), (0.22, 0.8, 0.03) })
                        for (int i = 0; i < rate * 0.8; i++) { double t = i / (double)rate; s[(i0 + i) % n] += (float)(hard * m * Math.Exp(-t / life) * Math.Sin(2 * Math.PI * hz * r * t)); }
                }
            // the hall answers (laid round, so it too goes on over the end)
            var o = new float[n];
            Array.Copy(s, o, n);
            foreach (var (late, much) in new[] { (0.113, 0.32), (0.187, 0.27), (0.31, 0.2), (0.47, 0.14), (0.69, 0.09) })
            {
                int d = (int)(late * rate);
                float low = 0f;
                for (int i = -d; i < n; i++) { low += (s[((i - d) % n + n) % n] - low) * 0.35f; if (i >= 0) o[i] += (float)(much * low); }
            }
            float peak = 0f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) o[i] *= 0.5f / Math.Max(peak, 1e-4f);
            return o;
        }
    }
}
