// Where the sea's creatures swim (engine-free): closed loops through the water, from the seed and the generated seabed,
// clear of the ground, the surface, the sunken places and the storm. Where along its loop a creature is follows from
// the shared clock, so every game sees the same ones in the same places and nothing about them is sent or saved. What
// keeps to one spot (an octopus in a ruin, the sea horses in the grass, a cloud of jellyfish) is a SeaHome.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.SeaLife.Model
{
    public enum SeaCreature { Shoal, Turtle, Ray, Whale, Jellyfish, Octopus, Seahorse }

    /// <summary>A closed way through the water, with what swims it.</summary>
    public sealed class SeaRoute
    {
        public SeaCreature Kind;
        public int Seed;
        /// <summary>Metres a second along it.</summary>
        public float Speed;
        public (float X, float Y, float Z)[] Points;
        /// <summary>Metres from the first point to each, and all the way round.</summary>
        public float[] Along;
        public float Length;

        /// <summary>Where one is `metres` along, the curve smooth through the points.</summary>
        public (float X, float Y, float Z) At(double metres)
        {
            float s = (float)(metres % Length);
            if (s < 0f) s += Length;
            int lo = 0, hi = Points.Length;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (Along[m] <= s) lo = m; else hi = m; }
            int n = Points.Length;
            float end = lo + 1 < n ? Along[lo + 1] : Length, t = (s - Along[lo]) / MathF.Max(1e-4f, end - Along[lo]);
            var a = Points[(lo + n - 1) % n]; var b = Points[lo]; var c = Points[(lo + 1) % n]; var d = Points[(lo + 2) % n];
            float F(float p0, float p1, float p2, float p3) =>
                0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
            return (F(a.X, b.X, c.X, d.X), F(a.Y, b.Y, c.Y, d.Y), F(a.Z, b.Z, c.Z, d.Z));
        }

        /// <summary>Where it is at this moment of the shared clock (seconds).</summary>
        public (float X, float Y, float Z) Now(double clock) => At(clock * Speed + (Seed & 1023));

        public void Measure()
        {
            Along = new float[Points.Length];
            float s = 0f;
            for (int i = 0; i < Points.Length; i++)
            {
                Along[i] = s;
                var a = Points[i]; var b = Points[(i + 1) % Points.Length];
                s += MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));
            }
            Length = s;
        }
    }

    /// <summary>Where something stays: on the ground there, or (jellyfish) round a point in the water.</summary>
    public sealed record SeaHome(SeaCreature Kind, float X, float Y, float Z, float Yaw, int Seed);

    public sealed class SeaRoutes
    {
        public readonly List<SeaRoute> Routes = new();
        public readonly List<SeaHome> Homes = new();

        static SeaRoutes cached;
        static int cachedSeed = int.MinValue;

        public static SeaRoutes Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed && cached != null) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        /// <summary>How far a creature keeps off the ground and the surface, and how many of them there are.</summary>
        public static (float Ground, float Surface, int Count) Room(SeaCreature k) => k switch
        {
            SeaCreature.Shoal => (1.6f, 1.6f, 34),
            SeaCreature.Turtle => (1.3f, 1.2f, 12),
            SeaCreature.Ray => (2.2f, 3f, 9),
            SeaCreature.Whale => (4f, 2.6f, 1),
            SeaCreature.Jellyfish => (2.5f, 3f, 16),
            SeaCreature.Seahorse => (0f, 0f, 16),
            _ => (0f, 0f, 5),
        };

        public static float Depth(Heightfield hf, float x, float z)
        {
            float w = hf.WaterAt(x, z);
            return float.IsNaN(w) ? -1f : w - hf.Height(x, z);
        }

        /// <summary>The highest ground within r of a point.</summary>
        static float High(Heightfield hf, float x, float z, float r)
        {
            float h = hf.Height(x, z);
            for (int k = 0; k < 6; k++) { float a = MathF.Tau * k / 6f; h = MathF.Max(h, hf.Height(x + MathF.Cos(a) * r, z + MathF.Sin(a) * r)); }
            return h;
        }

        static bool Open(Heightfield hf, float x, float z, float need, float off) =>
            WorldLayout.Inside(x, z, WorldLayout.EdgeMargin + 8f) && Depth(hf, x, z) >= need && WorldLayout.ShoreStorm(x, z) <= 0f && WorldLayout.LaidOutDist(x, z) > off;

        /// <summary>A loop round (cx, cz), a by b metres, at a height of its own between the ground and the surface (high: 0 low
        /// over the ground .. 1 under the surface), or null when the water is too shallow somewhere on it.</summary>
        static SeaRoute Loop(Heightfield hf, SeaCreature kind, Random rnd, float cx, float cz, float a, float b, float high, float speed)
        {
            var (g, s, _) = Room(kind);
            int n = Math.Max(10, (int)(MathF.PI * (a + b) / 9f)), seed = rnd.Next();
            float turn = ((float)rnd.NextDouble() - 0.5f) * 0.5f;
            var p = new (float X, float Y, float Z)[n];
            for (int i = 0; i < n; i++)
            {
                float t = MathF.Tau * i / n, r = 1f + 0.16f * MathF.Sin(2f * t + seed % 7) + 0.1f * MathF.Sin(3f * t + seed % 5);
                float lx = MathF.Cos(t) * a * r, lz = MathF.Sin(t) * b * r;
                float x = cx + lx * MathF.Cos(turn) + lz * MathF.Sin(turn), z = cz - lx * MathF.Sin(turn) + lz * MathF.Cos(turn);
                if (!Open(hf, x, z, g + s + 0.8f, 30f) || SeaPlaces.Taken(hf, x, z, 3f)) return null;
                float lo = High(hf, x, z, 4f) + g, hi = hf.WaterAt(x, z) - s;
                if (hi < lo) return null;
                p[i] = (x, lo + (hi - lo) * Math.Clamp(high + 0.12f * MathF.Sin(2f * t + seed % 11), 0f, 1f), z);
            }
            // (no sudden climbs: each point's height is drawn toward its neighbours', never into the ground)
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++)
                {
                    float lo = High(hf, p[i].X, p[i].Z, 4f) + g, hi = hf.WaterAt(p[i].X, p[i].Z) - s;
                    p[i].Y = Math.Clamp((p[i].Y * 2f + p[(i + 1) % n].Y + p[(i + n - 1) % n].Y) / 4f, lo, hi);
                }
            var route = new SeaRoute { Kind = kind, Seed = seed, Speed = speed * (rnd.Next(2) == 0 ? 1f : -1f), Points = p };
            route.Measure();
            // (and between the points: the curve cuts corners)
            for (float m = 0f; m < route.Length; m += 2f)
            {
                var q = route.At(m);
                if (q.Y - hf.Height(q.X, q.Z) < g * 0.5f || hf.WaterAt(q.X, q.Z) - q.Y < s * 0.6f) return null;
            }
            return route;
        }

        /// <summary>The whale's round: out along the coast in the deep water and back further out, over the longest stretch of
        /// coast that has room for it.</summary>
        static SeaRoute WhaleRoute(Heightfield hf, Random rnd)
        {
            const float step = 20f;
            (float X, float Z0, float Z1)? Band(float x)
            {
                float c = WorldLayout.CoastZ(x), near = -1f, far = -1f;
                for (float o = 100f; o <= 225f; o += 8f)
                {
                    bool ok = Open(hf, x, c + o, 17f, 40f) && Depth(hf, x, c + o) > 17f && !SeaPlaces.Taken(hf, x, c + o, 9f);
                    if (ok) { if (near < 0f) near = o; far = o; } else if (near >= 0f) break;
                }
                return far - near >= 30f ? (x, c + near + 4f, c + far - 4f) : null;
            }
            List<(float X, float Z0, float Z1)> best = new(), run = new();
            for (float x = -760f; x <= 780f; x += step)
            {
                if (Band(x) is (float, float, float) b && x < 780f) { run.Add(b); continue; }
                if (run.Count > best.Count) best = run.ToList();
                run.Clear();
            }
            if (best.Count < 6) return null;
            var pts = new List<(float X, float Y, float Z)>();
            float Y(float x, float z) { float lo = High(hf, x, z, 9f) + 4f, hi = hf.WaterAt(x, z) - 2.6f; return lo > hi ? hi : lo + (hi - lo) * 0.62f; }
            // (evened out along the way, so it does not zigzag)
            float Mean(int i, bool far) { float s = 0f; int c = 0; for (int k = Math.Max(0, i - 2); k <= Math.Min(best.Count - 1, i + 2); k++) { s += far ? best[k].Z1 : best[k].Z0; c++; } return s / c; }
            for (int i = 0; i < best.Count; i++) { float z = Math.Clamp(Mean(i, false), best[i].Z0, best[i].Z1 - 20f); pts.Add((best[i].X, Y(best[i].X, z), z)); }
            for (int i = best.Count - 1; i >= 0; i--) { float z = Math.Clamp(Mean(i, true), best[i].Z0 + 20f, best[i].Z1); pts.Add((best[i].X, Y(best[i].X, z), z)); }
            var arr = pts.ToArray();
            for (int pass = 0; pass < 4; pass++)
                for (int i = 0; i < arr.Length; i++)
                {
                    float lo = High(hf, arr[i].X, arr[i].Z, 9f) + 4f, hi = hf.WaterAt(arr[i].X, arr[i].Z) - 2.6f;
                    float y = (arr[i].Y * 2f + arr[(i + 1) % arr.Length].Y + arr[(i + arr.Length - 1) % arr.Length].Y) / 4f;
                    arr[i].Y = lo > hi ? hi : Math.Clamp(y, lo, hi);
                }
            var r = new SeaRoute { Kind = SeaCreature.Whale, Seed = rnd.Next(), Speed = 2.6f, Points = arr };
            r.Measure();
            return r;
        }

        public static SeaRoutes Find(Heightfield hf)
        {
            var all = new SeaRoutes();
            var rnd = new Random(WorldLayout.Seed * 7919 + 4111);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            if (WhaleRoute(hf, rnd) is SeaRoute whale) all.Routes.Add(whale);
            foreach (var kind in new[] { SeaCreature.Shoal, SeaCreature.Turtle, SeaCreature.Ray })
            {
                int want = Room(kind).Count, got = 0;
                for (int i = 0; i < 1500 && got < want; i++)
                {
                    float x = R(-760f, 760f);
                    // (two shoals in three and most turtles over the shelf and its edge, the rays over the deep)
                    float o = kind == SeaCreature.Ray ? R(90f, 220f) : rnd.NextDouble() < 0.66 ? R(45f, 95f) : R(95f, 215f);
                    var (a, b, high, speed) = kind switch
                    {
                        SeaCreature.Shoal => (R(10f, 24f), R(6f, 12f), R(0.15f, 0.75f), R(0.9f, 1.6f)),
                        SeaCreature.Turtle => (R(16f, 34f), R(8f, 16f), R(0.2f, 0.9f), R(0.7f, 0.95f)),
                        _ => (R(24f, 44f), R(12f, 22f), R(0.1f, 0.6f), R(1.3f, 1.9f)),
                    };
                    if (all.Routes.Any(q => q.Kind == kind && MathF.Abs(q.Points[0].X - x) < (kind == SeaCreature.Shoal ? 26f : 70f) && i < 900)) continue;
                    if (Loop(hf, kind, rnd, x, WorldLayout.CoastZ(x) + o, a, b, high, speed) is not SeaRoute r) continue;
                    all.Routes.Add(r); got++;
                }
            }
            // clouds of jellyfish in the deep water
            for (int i = 0, got = 0; i < 1500 && got < Room(SeaCreature.Jellyfish).Count; i++)
            {
                float x = R(-760f, 760f), z = WorldLayout.CoastZ(x) + R(85f, 220f);
                if (!Open(hf, x, z, 18f, 40f) || SeaPlaces.Taken(hf, x, z, 4f) || all.Homes.Any(h => Dist(h, x, z) < 45f)) continue;
                float lo = High(hf, x, z, 8f) + 6f, hi = hf.WaterAt(x, z) - 7f;
                if (hi < lo) continue;
                all.Homes.Add(new SeaHome(SeaCreature.Jellyfish, x, R(lo, hi), z, 0f, rnd.Next())); got++;
            }
            // sea horses on the shelf, where one can see them on a breath
            for (int i = 0, got = 0; i < 3000 && got < Room(SeaCreature.Seahorse).Count; i++)
            {
                float x = R(-760f, 760f), z = WorldLayout.CoastZ(x) + R(30f, 80f), d = Depth(hf, x, z);
                if (d < 2.5f || d > 13f || !Open(hf, x, z, 2.5f, 12f) || SeaPlaces.Taken(hf, x, z, 1f)) continue;
                if (WorldLayout.SeaFloorAt(x) is WorldLayout.SeaFloor.Canyon || MathF.Abs(High(hf, x, z, 2f) - hf.Height(x, z)) > 1f || all.Homes.Any(h => Dist(h, x, z) < 40f)) continue;
                all.Homes.Add(new SeaHome(SeaCreature.Seahorse, x, hf.Height(x, z), z, R(0f, MathF.Tau), rnd.Next())); got++;
            }
            // an octopus by every ruin: beside a wreck's chest, by the town's fountain, at the lighthouse's foot, in the grotto
            foreach (var p in SeaPlaces.Get(hf))
            {
                var (x, z) = p.Kind switch { SeaPlaceKind.Town => (-4.6f, 2.2f), SeaPlaceKind.Lighthouse => (2.2f, -6.2f), SeaPlaceKind.Grotto => (3.3f, 2.6f), _ => (6.4f, -2.4f) };
                var at = SeaPlaces.Put(p.At, p.Yaw, x, z);
                float y = hf.Height(at.X, at.Z);
                if (p.Kind == SeaPlaceKind.Grotto) y = MathF.Max(y, p.Parts[0].Y);
                // (it looks outward, at whoever comes)
                var to = at - p.At;
                all.Homes.Add(new SeaHome(SeaCreature.Octopus, at.X, y, at.Z, MathF.Atan2(-to.X, -to.Z), rnd.Next()));
            }
            return all;
        }

        static float Dist(SeaHome h, float x, float z) => MathF.Sqrt((h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z));

        // ---------------------------------------------------------------- the tests

        /// <summary>What is wrong with a world's sunken places and routes (Tests/ModelTest --sea).</summary>
        public static List<string> Check(Heightfield hf)
        {
            var bad = new List<string>();
            var places = SeaPlaces.Get(hf);
            foreach (var k in Enum.GetValues<SeaPlaceKind>()) if (places.All(p => p.Kind != k)) bad.Add($"no {k}");
            foreach (var p in places)
            {
                foreach (var part in p.Parts)
                {
                    float d = Depth(hf, part.At.X, part.At.Z);
                    if (d < 5f) bad.Add($"{p.Id}'s {part.Kind} is in {d:0.0} m of water");
                    if (WorldLayout.Storm(part.At.X, part.At.Z) > 0f) bad.Add($"{p.Id}'s {part.Kind} is in the storm");
                }
                if (p.Kind == SeaPlaceKind.Wreck && p.Depth > SeaPlaces.WreckDepth) bad.Add($"the wreck lies {p.Depth:0.0} m down");
                if (p.Kind == SeaPlaceKind.Grotto && p.Depth < 55f) bad.Add($"the grotto lies only {p.Depth:0.0} m down");
            }
            var r = Get(hf);
            foreach (var kind in new[] { SeaCreature.Shoal, SeaCreature.Turtle, SeaCreature.Ray, SeaCreature.Whale })
            {
                int n = r.Routes.Count(q => q.Kind == kind), want = Room(kind).Count;
                if (n < (want + 1) / 2) bad.Add($"only {n} of {want} {kind}");
            }
            foreach (var kind in new[] { SeaCreature.Jellyfish, SeaCreature.Seahorse })
                if (r.Homes.Count(h => h.Kind == kind) < Room(kind).Count / 2) bad.Add($"only {r.Homes.Count(h => h.Kind == kind)} {kind}");
            foreach (var q in r.Routes)
            {
                var (g, s, _) = Room(q.Kind);
                float worst = float.MaxValue; (float X, float Y, float Z) at = default; bool storm = false;
                for (float m = 0f; m < q.Length; m += 2f)
                {
                    var p = q.At(m);
                    float c = MathF.Min(p.Y - hf.Height(p.X, p.Z) - g * 0.35f, hf.WaterAt(p.X, p.Z) - p.Y - s * 0.5f);
                    if (float.IsNaN(c)) c = -99f;
                    if (c < worst) { worst = c; at = p; }
                    storm |= WorldLayout.Storm(p.X, p.Z) > 0.25f;
                }
                if (worst < 0f) bad.Add($"a {q.Kind} comes {-worst:0.0} m too near the ground or the surface at {at.X:0}, {at.Z:0}");
                if (storm) bad.Add($"a {q.Kind} swims into the storm");
            }
            return bad;
        }
    }
}
