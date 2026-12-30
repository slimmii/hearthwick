// The springs one fills a bottle at (engine-free): the lake every river rises in, high up in the mountains (World/Headwaters.cs),
// or the pond it wells up in where no brook could be laid. Where they are follows from the seed and the generated ground, and
// whether their water is touched by the stars from the shared clock: while the northern lights stand over a spring (WorldLayout.NorthernLights),
// what one bottles there is star-touched. So every game agrees and nothing is sent.
// What a bottle of it does in a pan: BagItem.Water, Cooking/Model/Recipes.cs. Filling one: SpringsFeature.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Springs.Model
{
    public sealed class Spring
    {
        public RiverPath River { get; init; }
        /// <summary>The middle of the water, and how high it stands.</summary>
        public P2 At { get; init; }
        public float Level { get; init; }
        /// <summary>A place on the shore to fill a bottle from: as level as there is, dry, within reach of the water.</summary>
        public P2 Stand { get; init; }

        public string Id => "spring_" + River.Name.ToLowerInvariant().Replace(' ', '_').Replace("'", "");
        /// <summary>English, a template: {0} is the river (a name).</summary>
        public string Name => string.Format(Called, River.Name);
        public static readonly string Called = Loc.N("the spring of {0}");

        /// <summary>How far from the middle the water's edge is toward p.</summary>
        public float Shore(P2 p) => River.Brook ? Headwaters.TarnShore(River, p) : River.SpringRadius;
        /// <summary>How far p is from the water's edge (negative: in the water).</summary>
        public float FromWater(P2 p) => (p - At).Length - Shore(p);
    }

    public static class SpringWater
    {
        /// <summary>How far from the water's edge one can stand to fill a bottle, and how far over (or under) the water (metres).</summary>
        public const float Reach = 2.4f, High = 2.2f;
        /// <summary>From how strong the northern lights are on (0 .. 1) the stars touch the water.</summary>
        public const float Lit = 0.12f;

        static List<Spring> cached;
        static Heightfield of;

        /// <summary>The springs of the world being played, a river's each.</summary>
        public static List<Spring> Get(Heightfield hf)
        {
            if (cached != null && ReferenceEquals(of, hf)) return cached;
            var list = new List<Spring>();
            foreach (var r in WorldLayout.Rivers)
            {
                if (r.SpringRadius <= 0f) continue;
                var s = new Spring { River = r, At = r.Spring, Level = hf.SpringLevel(r) };
                list.Add(new Spring { River = r, At = s.At, Level = s.Level, Stand = Shore(hf, s) });
            }
            (cached, of) = (list, hf);
            return list;
        }

        static P2 Shore(Heightfield hf, Spring s)
        {
            var best = s.At; float least = float.MaxValue;
            for (int i = 0; i < 48; i++)
                foreach (float off in new[] { 0.8f, 1.3f, 1.9f })
                {
                    var d = new P2(MathF.Cos(i * MathF.Tau / 48f), MathF.Sin(i * MathF.Tau / 48f));
                    var p = s.At + d * (s.Shore(s.At + d) + off);
                    if (!Dry(hf, p) || MathF.Abs(hf.Height(p.X, p.Z) - s.Level) > High * 0.8f) continue;
                    // (room behind one as well: not the foot of a cliff, nor the edge of one)
                    var back = p + d * 3f;
                    float bad = hf.Steepness(p.X, p.Z) + 0.5f * hf.Steepness(back.X, back.Z) + 4f * off;
                    if (bad < least) { least = bad; best = p; }
                }
            return best;
        }

        static bool Dry(Heightfield hf, P2 p) { float w = hf.WaterAt(p.X, p.Z); return float.IsNaN(w) || w < hf.Height(p.X, p.Z); }

        /// <summary>The spring whose water is within reach of somebody standing here (y: their feet), or null.</summary>
        public static Spring Near(Heightfield hf, float x, float y, float z)
        {
            var p = new P2(x, z);
            foreach (var s in Get(hf))
                if (MathF.Abs(x - s.At.X) < 24f && MathF.Abs(z - s.At.Z) < 24f && s.FromWater(p) < Reach && MathF.Abs(y - s.Level) < High) return s;
            return null;
        }

        /// <summary>How strong the northern lights stand over a spring (0 .. 1).</summary>
        public static float Lights(Spring s, int day, float hour) => WorldLayout.NorthernLights(day, hour) * WorldLayout.Latitude(s.At.Z);
        /// <summary>Do the stars touch its water now?</summary>
        public static bool Touched(Spring s, int day, float hour) => Lights(s, day, hour) > Lit;
    }
}
