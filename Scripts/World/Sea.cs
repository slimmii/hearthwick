// Life in the sea off the coast (engine-free): where the pods of dolphins live. A pod has a home out in the water, a
// stretch from the shore that a swimmer reaches (Near to Far metres off the coast), deep enough to dive in and well clear
// of the mist at the world's end (WorldLayout.Storm) all round the water it roams. One candidate along every stretch of
// the coast, some of them taken by the seed, the one nearest each harbour always; at least MinPods in all. Ambient/
// Dolphin.cs is what lives there.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class Sea
    {
        /// <summary>A pod of dolphins: its home, how far round it they roam, how many grown ones and calves.</summary>
        public sealed record Pod(P2 At, float Radius, int Count, int Calves);

        /// <summary>A pod's home lies this far off the coast (metres).</summary>
        public const float Near = 34f, Far = 85f;
        /// <summary>How far round its home a pod roams, and how deep the water at its home is at least.</summary>
        public const float Roam = 30f, HomeDepth = 3f;
        /// <summary>Water a dolphin swims in is at least this deep, and this far off the coast.</summary>
        public const float SwimDepth = 1.6f, Offshore = 14f;
        /// <summary>The fewest pods a world has, and the stretch of coast each candidate stands for.</summary>
        public const int MinPods = 3;
        const float Stretch = 170f;

        /// <summary>How deep the sea is here (0 on land, in a lake or river, or on the near side of the coast).</summary>
        public static float Depth(Heightfield hf, float x, float z)
        {
            if (WorldLayout.CoastDist(x, z) > 0f) return 0f;
            float w = hf.WaterAt(x, z);
            return float.IsNaN(w) ? 0f : MathF.Max(0f, w - hf.Height(x, z));
        }

        /// <summary>May a dolphin swim here? Deep enough, out from the shore, and clear of the mist.</summary>
        public static bool Swims(Heightfield hf, float x, float z) =>
            WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 4f) && WorldLayout.CoastDist(x, z) < -Offshore
            && Depth(hf, x, z) >= SwimDepth && WorldLayout.ShoreStorm(x, z) <= 0f;

        static bool Home(Heightfield hf, P2 p)
        {
            if (Depth(hf, p.X, p.Z) < HomeDepth || !Swims(hf, p.X, p.Z)) return false;
            // the water it roams: clear of the mist all round, and most of it deep enough
            int wet = 0;
            for (int i = 0; i < 32; i++)
            {
                float a = i * MathF.Tau / 32f;
                var q = p + new P2(MathF.Cos(a), MathF.Sin(a)) * Roam;
                if (WorldLayout.ShoreStorm(q.X, q.Z) > 0f) return false;
                if (Swims(hf, q.X, q.Z)) wet++;
            }
            return wet >= 22;
        }

        static List<Pod> cache;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The pods of this world (laid out once per world, on the generated ground).</summary>
        public static List<Pod> Pods(Heightfield hf)
        {
            if (cache != null && cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed) return cache;
            cache = MakePods(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cache;
        }

        /// <summary>The pods laid out afresh.</summary>
        public static List<Pod> MakePods(Heightfield hf)
        {
            var rnd = new Random(WorldLayout.Seed * 31 + 4401);
            var harbours = new List<P2>();
            foreach (var s in WorldLayout.Sites) if (s.Kind == "harbour") harbours.Add(s.Center);
            // one candidate along every stretch of the coast: a home off it that is deep and calm enough
            var found = new List<(P2 At, double Roll, bool Harbour)>();
            float edge = WorldLayout.HalfSize - 120f;
            for (float x0 = -edge; x0 <= edge; x0 += Stretch)
            {
                P2? at = null;
                for (int t = 0; t < 10 && at == null; t++)
                {
                    float x = x0 + (float)(rnd.NextDouble() - 0.5) * Stretch * 0.7f;
                    float off = Near + (float)rnd.NextDouble() * (Far - Near);
                    var p = new P2(x, WorldLayout.CoastZ(x) + off);
                    if (Home(hf, p)) at = p;
                }
                if (at is not P2 home) continue;
                bool byHarbour = false;
                foreach (var h in harbours) if (MathF.Abs(h.X - home.X) < Stretch * 0.5f) byHarbour = true;
                found.Add((home, rnd.NextDouble(), byHarbour));
            }
            // the seed takes some (and every one by a harbour), then the likeliest of the rest up to MinPods
            var take = new List<P2>();
            foreach (var f in found) if (f.Harbour || f.Roll < 0.5) take.Add(f.At);
            found.Sort((a, b) => a.Roll.CompareTo(b.Roll));
            foreach (var f in found)
            {
                if (take.Count >= MinPods) break;
                if (!take.Contains(f.At)) take.Add(f.At);
            }
            take.Sort((a, b) => a.X.CompareTo(b.X));
            var pods = new List<Pod>();
            foreach (var at in take)
            {
                int count = 2 + rnd.Next(3), calves = rnd.NextDouble() < 0.6 ? 1 : 0;
                pods.Add(new Pod(at, Roam, count, calves));
            }
            return pods;
        }
    }
}
