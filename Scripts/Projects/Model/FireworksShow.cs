// An evening's fireworks (engine-free): which shells go up, when, from where, how high and what they burst into, from the world's
// seed, the day and how much was in the pot, so that every game shows the same without anything being sent. The show runs on the
// shared clock from nine in the evening (Commons.ShowHour); so many seconds in is all one needs to know (Projects/FireworksNode.cs
// draws it). It begins with a few, tells its story in the middle and ends in a heap.
using System;
using System.Collections.Generic;

namespace Hearthwick.Projects.Model
{
    /// <summary>What a shell bursts into. Peony: a ball of stars. Chrysanthemum: one whose stars leave trails. Willow: gold that hangs down
    /// for a long time. Ring: a ring. Palm: a few thick arms. Crackle: a ball that ends in sparks. Heart: a heart.</summary>
    public enum Burst { Peony, Chrysanthemum, Willow, Ring, Palm, Crackle, Heart }

    /// <summary>One shell. At: seconds into the show it leaves; Slot: which mortar; Lean: how far it drifts sideways and back (metres) on its
    /// way up; High: metres over the stand; Rise: seconds up; Size: how wide it opens (metres); Life: seconds till it is gone;
    /// Hue, Hue2: which of the colours; Seed: its own dice.</summary>
    public readonly record struct Shell(float At, int Slot, float LeanX, float LeanZ, float High, float Rise, Burst Kind, float Size, float Life, int Hue, int Hue2, int Seed)
    {
        public float Opens => At + Rise;
        public float Ends => At + Rise + Life;
    }

    public sealed class FireworksShow
    {
        public const int Hues = 8;
        /// <summary>So many shells can be drawn in the air at once (Densest never gets there).</summary>
        public const int Slots = 46;
        /// <summary>How big a show is, 0 the least there is, 1 a full pot.</summary>
        public float Big { get; }
        /// <summary>So many seconds till the last star is out.</summary>
        public float Length { get; }
        /// <summary>Do the wheels turn (between which seconds)?</summary>
        public bool Wheels => Big >= 0.8f;
        public IReadOnlyList<Shell> Shells { get; }

        public FireworksShow(int seed, int day, int paid, int full)
        {
            Big = Math.Clamp((paid - Commons.LeastShow) / (float)Math.Max(1, full - Commons.LeastShow), 0f, 1f);
            var rnd = new Random(unchecked(seed * 7919 + day * 104729 + 17));
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            var l = new List<Shell>();
            float body = 26f + 58f * Big;
            int count = (int)(14 + 104 * Big), finale = (int)(8 + 40 * Big);
            int palette = rnd.Next(Hues);
            Shell Make(float at, bool last)
            {
                double k = rnd.NextDouble();
                var kind = last ? (k < 0.4 ? Burst.Willow : k < 0.75 ? Burst.Chrysanthemum : Burst.Crackle)
                    : k < 0.3 ? Burst.Peony : k < 0.52 ? Burst.Chrysanthemum : k < 0.66 ? Burst.Willow : k < 0.78 ? Burst.Ring : k < 0.88 ? Burst.Palm : k < 0.96 ? Burst.Crackle : Burst.Heart;
                float size = (kind == Burst.Willow ? R(20, 27) : kind == Burst.Ring ? R(15, 21) : R(15, 25)) * (0.75f + 0.45f * Big);
                float high = R(40, 58) + 30f * Big * R(0.3f, 1f);
                int hue = kind == Burst.Willow ? 0 : kind == Burst.Heart ? 1 : (palette + (int)(at / 9f) + rnd.Next(3)) % Hues;
                return new Shell(at, rnd.Next(10), R(-24, 24), R(-8, 16), high, 1.05f + high * 0.011f, kind, size, kind == Burst.Willow ? R(3.6f, 4.4f) : kind == Burst.Crackle ? R(2.4f, 3f) : R(2f, 2.7f), hue, (hue + 1 + rnd.Next(Hues - 1)) % Hues, rnd.Next(1 << 20));
            }
            // the body: one after the other, now and then two or three together
            float t = 1.5f;
            float gap = (body - 3f) / count;
            for (int i = 0; i < count; i++)
            {
                l.Add(Make(t, false));
                if (rnd.NextDouble() < 0.14 + 0.1 * Big) { l.Add(Make(t + 0.12f, false)); if (rnd.NextDouble() < 0.5) l.Add(Make(t + 0.24f, false)); }
                t += gap * R(0.55f, 1.45f);
            }
            // a breath, then all that is left
            t = MathF.Max(t, body) + 1.6f;
            for (int i = 0; i < finale; i++) { l.Add(Make(t, true)); t += R(0.08f, 0.26f); }
            l.Sort((a, b) => a.At.CompareTo(b.At));
            Shells = l;
            float end = 0f;
            foreach (var s in l) end = MathF.Max(end, s.Ends);
            Length = end + 1f;
        }

        /// <summary>The most shells in the air at one time.</summary>
        public int Densest()
        {
            int most = 0;
            foreach (var s in Shells) { int n = 0; foreach (var o in Shells) if (o.At <= s.At && o.Ends > s.At) n++; most = Math.Max(most, n); }
            return most;
        }
    }
}
