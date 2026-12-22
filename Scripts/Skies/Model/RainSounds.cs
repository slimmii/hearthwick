// The weather's sounds, made here rather than recorded (engine-free), as the guitar's tune and the sea's are: the rain in
// the open (a soft hiss with drops pattering in it), the rain as it is heard under a roof (dull, drumming), both loops
// without a seam, and thunder, a crack and a long roll that comes back off the mountains. Render* take some tens of
// milliseconds; the game does it once, off the main thread (Skies/Rain.cs).
using System;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.Skies.Model
{
    public static class RainSounds
    {
        public const int Rate = SeaSounds.Rate;
        const float Loop = 7f, Seam = 1f;

        /// <summary>Rain in the open.</summary>
        public static float[] RenderRain() => Looped(roof: false, 5);
        /// <summary>Rain on the roof over one's head.</summary>
        public static float[] RenderRoof() => Looped(roof: true, 6);

        static float Pole(float hz) => 1f - MathF.Exp(-2f * MathF.PI * hz / Rate);

        static float[] Looped(bool roof, int seed)
        {
            var rng = new Random(seed);
            int n = (int)(Rate * Loop), over = (int)(Rate * Seam), all = n + over;
            var s = new float[all];
            // the hiss of thousands of drops: noise between two corners, swelling a little
            float lowK = Pole(roof ? 170f : 650f), topK = Pole(roof ? 900f : 5200f), low = 0f, a = 0f, b = 0f;
            for (int i = 0; i < all; i++)
            {
                float x = (float)rng.NextDouble() * 2f - 1f;
                low += (x - low) * lowK;
                a += (x - low - a) * topK; b += (a - b) * topK;
                float t = i / (float)Rate;
                s[i] = b * (roof ? 1.5f : 0.75f) * (1f + 0.12f * MathF.Sin(t * 1.9f) + 0.08f * MathF.Sin(t * 0.77f + 1f));
            }
            // the drops one hears each by itself: a tick that rings for a moment and falls a little
            int drops = (int)((roof ? 85 : 130) * (Loop + Seam));
            for (int d = 0; d < drops; d++)
            {
                int at = rng.Next(all);
                float near = (float)rng.NextDouble(); near *= near * near;
                float hz = roof ? 180f + 420f * (float)rng.NextDouble() : 900f + 3000f * (float)rng.NextDouble();
                float life = roof ? 0.018f + 0.02f * near : 0.006f + 0.014f * near, amp = (roof ? 0.12f : 0.05f) + 0.32f * near, phase = 0f;
                int len = (int)(life * 6f * Rate);
                for (int i = 0; i < len && at + i < all; i++)
                {
                    float t = i / (float)Rate, env = MathF.Exp(-t / life) * MathF.Min(1f, t / 0.0008f);
                    phase += 2f * MathF.PI * hz * (1f - 0.25f * t / (life * 6f)) / Rate;
                    s[at + i] += amp * env * MathF.Sin(phase);
                }
            }
            // the end runs over into the beginning (at equal power, for it is mostly noise)
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i >= over) { o[i] = s[i]; continue; }
                float w = i / (float)over;
                o[i] = s[i] * MathF.Sin(w * MathF.PI / 2f) + s[n + i] * MathF.Cos(w * MathF.PI / 2f);
            }
            return Peak(o, 0.8f);
        }

        /// <summary>Thunder: near (0 far off, only the roll .. 1 overhead, with a crack before it).</summary>
        public static float[] RenderThunder(float near, int seed)
        {
            var rng = new Random(seed);
            var s = new float[(int)(Rate * 8.5f)];
            // the roll: low noise that swells and dies away again and again
            var claps = new (float At, float Amp, float Life)[7];
            for (int k = 0; k < claps.Length; k++)
                claps[k] = (0.05f + k * (0.35f + 0.5f * (float)rng.NextDouble()), (0.45f + 0.55f * (float)rng.NextDouble()) * MathF.Exp(-k * 0.28f), 0.35f + 0.6f * (float)rng.NextDouble());
            float a = 0f, b = 0f, c = 0f, dc = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, env = 0f;
                foreach (var (at, amp, life) in claps)
                    if (t > at) env += amp * MathF.Min(1f, (t - at) / 0.09f) * MathF.Exp(-(t - at) / life);
                float k = Pole((90f + 130f * near) * (1f + 1.6f * MathF.Exp(-t * 1.6f)));
                float x = (float)rng.NextDouble() * 2f - 1f;
                a += (x - a) * k; b += (a - b) * k; c += (b - c) * k;
                dc += (c - dc) * Pole(24f);
                s[i] = (c - dc) * env * 9f;
            }
            // the crack: a tearing burst of short bangs
            if (near > 0.3f)
                for (int k = 0; k < 9; k++)
                {
                    int at = (int)(Rate * (0.02f + 0.22f * (float)(rng.NextDouble() * rng.NextDouble())));
                    float life = 0.012f + 0.05f * (float)rng.NextDouble(), amp = (near - 0.3f) * (0.4f + 0.6f * (float)rng.NextDouble()), p = 0f, kk = Pole(1500f + 1500f * near);
                    for (int i = 0; i < Rate * life * 6f; i++)
                    {
                        p += ((float)rng.NextDouble() * 2f - 1f - p) * kk;
                        s[at + i] += p * amp * MathF.Exp(-i / (Rate * life));
                    }
                }
            return SeaSounds.Echo(s, 700f + 2600f * near, 0.42f, 0.9f);
        }

        static float[] Peak(float[] s, float to)
        {
            float top = 1e-6f;
            foreach (float v in s) top = MathF.Max(top, MathF.Abs(v));
            for (int i = 0; i < s.Length; i++) s[i] *= to / top;
            return s;
        }
    }
}
