// Where the gliding contest is held (engine-free): a platform of timber on stilts that runs out over the edge of the highest summit, beside the
// cable car's station, from the seed and the generated ground, so in the same place in every game of a world. Its own frame: x across, z from 0
// at its near end to the lip one leaps off at -Deep, over nothing. The summit lies beside its near end, on the side Hand says: there one steps
// onto it. Falka's nook, the board with the farthest flights and the rack are laid out for a summit at +x, and turned over (Place) for one at
// -x. It stands clear of the station, its ropes and the cairn; the course one flies from it, the way one gets the farthest
// (SoarRival.Straight), may bear off to a side of the way it faces, as the station mostly has the valley's side of the summit.
using System;
using System.Collections.Generic;
using Hearthwick.Boats.Model;
using Hearthwick.CableCar;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Soaring.Model
{
    public sealed class SoarSpot
    {
        /// <summary>Half as wide as the platform is, how long it is, how far behind the summit's middle it begins, how high its planks are over the summit.</summary>
        public const float HalfW = 3.6f, Deep = 12f, Behind = 1.5f, Over = 0.16f;
        /// <summary>Falka, who comes to her, the board, the rack with the racing wings, the mast with the windsock: for a summit at +x (Place).</summary>
        public static readonly P2 Keeper = new(-1.15f, -2.3f), Customer = new(0.55f, -1.5f), Board = new(-3.15f, -5.9f), Rack = new(2.95f, -4.75f), Mast = new(3.45f, -11.55f);
        /// <summary>The two marks one leaps from: the player's, hers (on any platform).</summary>
        public static readonly P2 Mark = new(1.45f, -8.2f), HerMark = new(-1.45f, -8.2f);

        /// <summary>So much of its side, from z = 0, is open toward the summit: there one steps onto it.</summary>
        public const float Entry = 3f;

        public P2 At;
        public float Yaw;
        /// <summary>How high its planks are.</summary>
        public float Floor;
        /// <summary>The side of it the summit lies on, where one steps onto it (1: +x, -1: -x).</summary>
        public int Hand = 1;
        /// <summary>The yaw of the course, and how far one gets on it doing nothing else (metres).</summary>
        public float Course, Far;

        public P2 ToWorld(P2 p) => TraderSpot.Place(At, Yaw, p);
        /// <summary>One of the places above, wherever the summit lies.</summary>
        public P2 Place(P2 p) => ToWorld(new P2(Hand * p.X, p.Z));
        public P2 Local(P2 w)
        {
            var d = w - At;
            return new P2(d.Dot(ToWorld(new P2(1f, 0f)) - At), d.Dot(ToWorld(new P2(0f, 1f)) - At));
        }
        /// <summary>The middle of the lip: what is flown is measured from here.</summary>
        public P2 Lip => ToWorld(new P2(0f, -Deep));
        /// <summary>The way the course goes.</summary>
        public P2 Way => new(-MathF.Sin(Course), -MathF.Cos(Course));
        public float Dist(P2 w)
        {
            var p = Local(w);
            float ox = MathF.Max(0f, MathF.Abs(p.X) - HalfW), oz = MathF.Max(0f, MathF.Max(p.Z, -Deep - p.Z));
            return MathF.Sqrt(ox * ox + oz * oz);
        }
        public bool Near(P2 w, float margin) => Dist(w) <= margin;
        /// <summary>Is somebody on its planks?</summary>
        public bool On(float x, float y, float z) => Dist(new P2(x, z)) < 0.3f && y > Floor - 0.6f && y < Floor + 6f;
        /// <summary>How far from the lip a point is: what a flight that ends there measures.</summary>
        public float Metres(float x, float z) => (new P2(x, z) - Lip).Length;

        /// <summary>Circles that cover it.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            for (float z = -2f; z >= -Deep; z -= 3.6f) foreach (float x in new[] { -1.9f, 1.9f }) yield return (ToWorld(new P2(x, z)), 2.7f);
        }

        // ---------------------------------------------------------------- where

        static SoarSpot cached;
        static int cachedSeed = int.MinValue;
        static readonly object finding = new();

        /// <summary>What the place is called.</summary>
        public static readonly string Name = Loc.N("Falka's Leap");
        /// <summary>The platform, if it has been looked for already.</summary>
        public static SoarSpot Known => System.Threading.Volatile.Read(ref cachedSeed) == WorldLayout.Seed ? cached : null;

        /// <summary>The platform of the world being played (looked for once per world), or null: there is no room for one.</summary>
        public static SoarSpot Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            lock (finding)
            {
                if (cachedSeed == WorldLayout.Seed) return cached;
                cached = Find(hf);
                System.Threading.Volatile.Write(ref cachedSeed, WorldLayout.Seed);
                return cached;
            }
        }

        public static SoarSpot Find(Heightfield hf)
        {
            if (WorldLayout.Peaks.Count == 0) return null;
            var peak = WorldLayout.Peaks[0];
            var line = CableLine.Get(hf);
            float top = Moorings.Ground(hf, peak.At.X, peak.At.Z);
            SoarSpot best = null;
            float score = 0f;
            for (int i = 0; i < 48; i++)
            {
                float yaw = i * MathF.Tau / 48f;
                var way = new P2(-MathF.Sin(yaw), -MathF.Cos(yaw));
                foreach (int hand in new[] { 1, -1 })
                    foreach (float aside in new[] { 8.4f, 9.6f, 10.4f })
                    {
                        // (it runs by the summit's middle, which lies to that hand of it)
                        var y = new SoarSpot { Yaw = yaw, Hand = hand, At = peak.At - way * Behind - way.Right * (hand * aside), Floor = top + Over };
                        if (line != null && !y.Clears(line) || !y.Stands(hf)) continue;
                        for (int k = -7; k <= 7; k++)
                        {
                            float course = yaw + k * MathF.Tau / 48f, far = SoarRival.Straight(y, hf, course);
                            // (straight on is the nicest: every step aside has to be worth it)
                            float s = far - 25f * Math.Abs(k);
                            if (s <= score) continue;
                            score = s; best = y; y.Far = far; y.Course = course;
                        }
                    }
            }
            return best;
        }

        /// <summary>Is it clear of the station on the summit, and of the ropes and what hangs from them?</summary>
        bool Clears(CableLine line)
        {
            var side = line.Right;
            for (float z = 0f; z >= -Deep - 20f; z -= 1f)
                for (float x = -HalfW - 1f; x <= HalfW + 1.01f; x += 1.15f)
                {
                    // (before the lip one still flies between what there is: more room)
                    var d = ToWorld(new P2(x, z)) - line.Top;
                    float along = d.Dot(line.Dir), across = MathF.Abs(d.Dot(side)), room = z < -Deep ? 5f : 0.8f;
                    if (along > -CableLine.HallHalfL - 60f && along < CableLine.HallHalfL + 0.4f && across < CableLine.HallHalfW + room) return false;
                }
            return true;
        }

        /// <summary>Does the summit bear its near end, is no rock in its planks, and is there nothing under its lip?</summary>
        bool Stands(Heightfield hf)
        {
            float G(float x, float z) { var p = ToWorld(new P2(x, z)); return Moorings.Ground(hf, p.X, p.Z); }
            for (float x = -HalfW; x <= HalfW + 0.01f; x += 1.2f)
                for (float z = 0f; z >= -Deep; z -= 1.15f)
                {
                    float g = G(x, z);
                    if (g > Floor - 0.1f) return false;
                }
            // (the side one steps on from)
            for (float z = 0f; z >= -Entry; z -= 1f) if (G(Hand * (HalfW + 0.7f), z) < Floor - 0.5f) return false;
            for (float x = -HalfW - 3f; x <= HalfW + 3.01f; x += 1.65f)
            {
                if (Floor - G(x, -Deep - 1f) < 6.5f) return false;
                // (the wing opens falling: what lies before it must fall away faster)
                for (float z = -Deep - 4f; z > -Deep - 60f; z -= 4f) if (Floor - G(x, z) < 8f + 0.2f * (-Deep - z)) return false;
            }
            return true;
        }

        /// <summary>What is wrong with it (for the tests).</summary>
        public static IEnumerable<string> Problems(Heightfield hf)
        {
            if (Get(hf) is not { } y) { yield return "no room for the platform"; yield break; }
            foreach (var (c, r) in y.Footprints())
            {
                foreach (var l in WorldLayout.Lots) if (WorldLayout.LotDist(c, l) < r) yield return $"the platform lies on {l.Name}";
                foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0 && (s.At - c).Length < r + 1.5f) yield return "a rune stone stands in the platform";
            }
            if (WorldLayout.Storm(y.At.X, y.At.Z) > 0.02f || WorldLayout.Storm(y.Lip.X, y.Lip.Z) > 0.02f) yield return "it stands in the storm";
            if (y.Far < 1200f) yield return $"one flies only {y.Far:0} m from it";
            float low = float.MaxValue;
            for (float x = -HalfW; x <= HalfW; x += 1f) { var p = y.ToWorld(new P2(x, -Deep)); low = MathF.Min(low, y.Floor - Moorings.Ground(hf, p.X, p.Z)); }
            if (low < 5f) yield return $"its lip is only {low:0.0} m up";
        }
    }
}
