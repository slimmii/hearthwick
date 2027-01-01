// How an arrow flies (engine-free): off the string as fast as the bow was drawn, down by its weight and aside with the wind; where it
// comes through a target's face, how the bow sways in the hand, and the wind over the range. Places in metres, y up.
using System;
using System.Numerics;

namespace Hearthwick.Archery.Model
{
    public static class ArrowFlight
    {
        /// <summary>How fast it goes (m/s) from a bow drawn all the way, and from one hardly drawn.</summary>
        public const float Fast = 50f, Slow = 20f;
        /// <summary>How long it takes to draw the bow, how little is no shot at all (the arrow stays on the string), how long one holds it
        /// steady, and how long it can be held before it goes by itself (s).</summary>
        public const float DrawTime = 0.85f, Least = 0.22f, Steady = 3.2f, Longest = 9f;
        const float G = 9.81f;
        /// <summary>How much a wind of 1 m/s pushes it aside (m/s2).</summary>
        const float Push = 0.72f;

        /// <summary>How far the bow is drawn after so long (0..1): quickly at first, the last bit slowly.</summary>
        public static float Draw(float held) { float t = Math.Clamp(held / DrawTime, 0f, 1f); return 1f - (1f - t) * (1f - t); }
        public static float Speed(float draw) => Slow + (Fast - Slow) * Math.Clamp(draw, 0f, 1f);

        /// <summary>The way it has to leave the string (its velocity) to come through a point, from a bow drawn all the way in still air; straight
        /// at it where that is too far.</summary>
        public static Vector3 Toward(Vector3 from, Vector3 to, float speed = Fast)
        {
            var d = to - from;
            float x = MathF.Sqrt(d.X * d.X + d.Z * d.Z);
            if (x < 1e-4f) return Vector3.Normalize(d) * speed;
            float v2 = speed * speed, root = v2 * v2 - G * (G * x * x + 2f * d.Y * v2);
            float tan = root < 0f ? d.Y / x : (v2 - MathF.Sqrt(root)) / (G * x), cos = 1f / MathF.Sqrt(1f + tan * tan);
            return new Vector3(d.X / x * cos * speed, tan * cos * speed, d.Z / x * cos * speed);
        }

        /// <summary>What pulls at it all the way: its weight, and the wind (m/s along `across`).</summary>
        public static Vector3 Pull(float wind, Vector3 across) => across * (wind * Push) - new Vector3(0f, G, 0f);

        public static Vector3 At(Vector3 from, Vector3 v, Vector3 pull, float t) => from + v * t + pull * (0.5f * t * t);
        public static Vector3 Way(Vector3 v, Vector3 pull, float t) => v + pull * t;

        /// <summary>When it comes through a plane (a point of it, its normal), or -1: never.</summary>
        public static float Through(Vector3 from, Vector3 v, Vector3 pull, Vector3 at, Vector3 n)
        {
            // n . (from - at) + n . v t + n . pull t2 / 2 = 0
            float c = Vector3.Dot(n, from - at), b = Vector3.Dot(n, v), a = 0.5f * Vector3.Dot(n, pull);
            if (MathF.Abs(a) < 1e-6f) { float t = MathF.Abs(b) < 1e-6f ? -1f : -c / b; return t > 0f ? t : -1f; }
            float q = b * b - 4f * a * c;
            if (q < 0f) return -1f;
            q = MathF.Sqrt(q);
            float t0 = (-b - q) / (2f * a), t1 = (-b + q) / (2f * a);
            if (t0 > t1) (t0, t1) = (t1, t0);
            return t0 > 1e-4f ? t0 : t1 > 1e-4f ? t1 : -1f;
        }

        /// <summary>The wind across the range (m/s, + to the archers' right) at a time (s), at most so hard: it swells and drops over some
        /// seconds and turns round now and then.</summary>
        public static float Wind(double t, float most)
        {
            double slow = Math.Sin(t * 0.11 + 1.3) * 0.62 + Math.Sin(t * 0.23 + 0.4) * 0.38, gust = Math.Sin(t * 0.71) * 0.16 + Math.Sin(t * 1.27 + 2.0) * 0.08;
            return (float)Math.Clamp(slow * 1.15 + gust, -1.0, 1.0) * most;
        }

        /// <summary>How far off the bow points from where one aims (radians, aside and up), `held` seconds into the draw: it comes up wild,
        /// settles, and begins to shake in tired arms. `least`: at its steadiest.</summary>
        public static (float X, float Y) Sway(double t, float held, float least)
        {
            float settle = MathF.Max(0f, 1f - held / 1.1f), tired = MathF.Max(0f, held - Steady);
            float a = least + 0.016f * settle * settle + MathF.Min(0.014f, 0.0032f * tired);
            double w = tired > 0f ? 1.0 + 0.25 * Math.Min(tired, 3f) : 1.0;
            return ((float)(Math.Sin(t * 1.9 * w) * 0.72 + Math.Sin(t * 3.7 * w + 1.1) * 0.38) * a, (float)(Math.Sin(t * 2.3 * w + 0.7) * 0.7 + Math.Sin(t * 4.3 * w) * 0.36) * a);
        }
    }
}
