// The sunken places off the coast (engine-free): from the seed and the generated seabed, so every game of a world has
// them in the same spots. A wreck on the shelf, which one can reach on a breath; a second one in the deep; a drowned
// town round its chapel; a lighthouse that stands up out of the deep water; and a grotto full of crystals at the bottom
// of the trench. SeaLife/SeaRuinsFeature.cs builds them (meshes: SeaRuinMeshes.cs), the sea's garden and the creatures'
// routes keep off them (Taken), and being at one writes it into the journal.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Core;
using Hearthwick.Diving.Model;
using Hearthwick.World;

namespace Hearthwick.SeaLife.Model
{
    public enum SeaPlaceKind { Wreck, DeepWreck, Town, Lighthouse, Grotto }

    /// <summary>What a place is built of: each thing stands on the seabed where it is, by itself.</summary>
    public enum SeaPartKind { Wreck, Barrel, Chest, Chapel, House, Fountain, Column, Lighthouse, Grotto }

    /// <summary>One of them: the middle of it, the height its floor (a wreck's keel) lies at, the way it faces (yaw y faces
    /// (-sin y, -cos y)), and the circle it takes up.</summary>
    public sealed record SeaPart(SeaPartKind Kind, P2 At, float Y, float Yaw, int Seed, float Radius);

    public sealed class SeaPlace
    {
        public SeaPlaceKind Kind;
        /// <summary>Its id in the journal, and its name (English; shown through Loc.T).</summary>
        public string Id, Name;
        public P2 At;
        public float Ground, Surface, Yaw;
        /// <summary>Everything of it lies within this of the middle.</summary>
        public float Radius;
        /// <summary>One is there within this (metres) of the middle, sideways, and below the height Top.</summary>
        public float Near, Top;
        public readonly List<SeaPart> Parts = new();
        public float Depth => Surface - Ground;
        public string JournalId => "sea:" + Id;
        /// <summary>Written down once Nerissa has told the player about it.</summary>
        public string ToldId => "told:" + JournalId;
        public SeaPart Part(SeaPartKind k) => Parts.FirstOrDefault(p => p.Kind == k);
    }

    public static class SeaPlaces
    {
        /// <summary>How far apart two places lie, and how far off whatever the seed laid out on the coast.</summary>
        public const float Apart = 95f, Off = 70f;
        /// <summary>The wreck on the shelf lies at most this deep: there and back on one breath.</summary>
        public const float WreckDepth = 15.5f;
        /// <summary>How high the lighthouse stands over its floor, and the water left over it.</summary>
        public const float LighthouseHigh = 20.6f, LighthouseOver = 4f;

        static List<SeaPlace> cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The places of the world being played (looked for once per world).</summary>
        public static List<SeaPlace> Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed && cached != null) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static string NameOf(SeaPlaceKind k) => k switch
        {
            SeaPlaceKind.Wreck => Loc.N("The wreck of the Marigold"),
            SeaPlaceKind.DeepWreck => Loc.N("The wreck of the Grey Heron"),
            SeaPlaceKind.Town => Loc.N("Drowned Underholm"),
            SeaPlaceKind.Lighthouse => Loc.N("The drowned lighthouse"),
            _ => Loc.N("The crystal grotto"),
        };

        public static string IdOf(SeaPlaceKind k) => k switch
        {
            SeaPlaceKind.Wreck => "marigold", SeaPlaceKind.DeepWreck => "grey_heron", SeaPlaceKind.Town => "underholm",
            SeaPlaceKind.Lighthouse => "lighthouse", _ => "grotto",
        };

        /// <summary>What a place asks of the seabed: how much room, how deep, how rough it may be there (over the whole
        /// circle; the town's houses are looked at one by one), how far off the coast.</summary>
        readonly record struct Needs(float Radius, float MinDepth, float MaxDepth, float Rough, float From, float To);

        static Needs NeedsOf(SeaPlaceKind k) => k switch
        {
            SeaPlaceKind.Wreck => new(9.5f, 8.5f, WreckDepth, 1.5f, 48f, 110f),
            SeaPlaceKind.DeepWreck => new(9.5f, 27f, 52f, 2.2f, 85f, 225f),
            SeaPlaceKind.Town => new(27f, 24f, 50f, 7f, 95f, 225f),
            SeaPlaceKind.Lighthouse => new(5.5f, LighthouseHigh + LighthouseOver, 44f, 2.4f, 75f, 190f),
            _ => new(10f, 55f, 90f, 4f, 95f, 225f),
        };

        public static List<SeaPlace> Find(Heightfield hf)
        {
            var found = new List<SeaPlace>();
            var rnd = new Random(WorldLayout.Seed * 7919 + 9241);
            // (the grotto has only the trench, the town needs the most room: they choose first)
            foreach (var kind in new[] { SeaPlaceKind.Grotto, SeaPlaceKind.Town, SeaPlaceKind.Lighthouse, SeaPlaceKind.Wreck, SeaPlaceKind.DeepWreck })
            {
                var n = NeedsOf(kind);
                SeaPlace best = null;
                float bestScore = float.MaxValue;
                foreach (float ease in new[] { 1f, 1.5f, 2.2f })
                {
                    for (int i = 0; i < 2600; i++)
                    {
                        float x = kind == SeaPlaceKind.Grotto ? WorldLayout.TrenchX + ((float)rnd.NextDouble() * 2f - 1f) * 38f : ((float)rnd.NextDouble() * 2f - 1f) * 720f;
                        float o = n.From + (float)rnd.NextDouble() * (n.To - n.From), z = WorldLayout.CoastZ(x) + o;
                        float turn = (float)rnd.NextDouble();
                        var at = new P2(x, z);
                        if (found.Any(p => (p.At - at).Length < Apart / ease)) continue;
                        if (Rough(hf, at, n, ease) is not float rough) continue;
                        float depth = Depth(hf, at);
                        // the lighthouse stands where the shelf ends; the others lie wherever the ground is most level
                        float score = kind switch
                        {
                            SeaPlaceKind.Lighthouse => o * 0.05f + rough,
                            SeaPlaceKind.Grotto => rough - depth * 0.15f,
                            SeaPlaceKind.Wreck => rough + MathF.Abs(depth - 12.5f) * 0.12f,
                            _ => rough,
                        };
                        if (score >= bestScore) continue;
                        if (Lay(hf, kind, at, n.Radius, turn, ease) is not SeaPlace place) continue;
                        best = place; bestScore = score;
                    }
                    if (best != null) break;
                }
                if (best != null) found.Add(best);
            }
            found.Sort((a, b) => a.Kind.CompareTo(b.Kind));
            return found;
        }

        static float Depth(Heightfield hf, P2 p)
        {
            float w = hf.WaterAt(p.X, p.Z);
            return float.IsNaN(w) ? -1f : w - hf.Height(p.X, p.Z);
        }

        /// <summary>How much the seabed rises and falls over the circle a place takes up, or null when it cannot be here.</summary>
        static float? Rough(Heightfield hf, P2 at, Needs n, float ease)
        {
            if (!WorldLayout.Inside(at.X, at.Z, WorldLayout.EdgeMargin + n.Radius + 12f)) return null;
            float d = Depth(hf, at);
            if (d < n.MinDepth || d > n.MaxDepth) return null;
            if (WorldLayout.LaidOutDist(at.X, at.Z) < Off + n.Radius) return null;
            float h0 = hf.Height(at.X, at.Z), lo = h0, hi = h0;
            foreach (float r in new[] { 0.55f, 1f })
                for (int k = 0; k < 10; k++)
                {
                    float a = MathF.Tau * (k + r) / 10f, x = at.X + MathF.Cos(a) * n.Radius * r, z = at.Z + MathF.Sin(a) * n.Radius * r;
                    if (float.IsNaN(hf.WaterAt(x, z))) return null;
                    float h = hf.Height(x, z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                    if (hi - lo > n.Rough * ease) return null;
                }
            for (int k = 0; k < 8; k++)
            {
                float a = MathF.Tau * k / 8f, r = n.Radius + 8f;
                if (WorldLayout.ShoreStorm(at.X + MathF.Cos(a) * r, at.Z + MathF.Sin(a) * r) > 0f) return null;
            }
            if (CrystalSpot.Get(hf) is CrystalSpot c && (c.At - at).Length < n.Radius + 25f) return null;
            return hi - lo;
        }

        /// <summary>A point of a frame at `at` turned by yaw (x right, z back) in the world.</summary>
        public static P2 Put(P2 at, float yaw, float x, float z)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new P2(at.X + x * c + z * s, at.Z - x * s + z * c);
        }

        /// <summary>The lowest and highest ground under a box (half w by half l) at `at`, turned by yaw.</summary>
        static (float Lo, float Hi) Under(Heightfield hf, P2 at, float yaw, float w, float l)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    var p = Put(at, yaw, i * w * 0.5f, j * l * 0.5f);
                    float h = hf.Height(p.X, p.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                }
            return (lo, hi);
        }

        static SeaPlace Lay(Heightfield hf, SeaPlaceKind kind, P2 at, float radius, float turn, float ease)
        {
            float ground = hf.Height(at.X, at.Z), yaw = turn * MathF.Tau;
            var place = new SeaPlace
            {
                Kind = kind, Id = IdOf(kind), Name = NameOf(kind), At = at, Ground = ground, Surface = hf.WaterAt(at.X, at.Z), Yaw = yaw, Radius = radius,
                Near = radius + 3f, Top = ground + 14f,
            };
            // what stands here: on the highest ground under it (a little sunk in), its footings reaching 3 m down
            bool Stand(SeaPartKind k, float x, float z, float turned, float hw, float hl, int seed, float sink = 0.3f)
            {
                var p = Put(at, yaw, x, z);
                var (lo, hi) = Under(hf, p, yaw + turned, hw, hl);
                if (hi - lo > 2.5f * MathF.Min(ease, 1.3f) || float.IsNaN(hf.WaterAt(p.X, p.Z))) return false;
                place.Parts.Add(new SeaPart(k, p, hi - sink, yaw + turned, seed, MathF.Sqrt(hw * hw + hl * hl)));
                return true;
            }
            switch (kind)
            {
                case SeaPlaceKind.Wreck:
                case SeaPlaceKind.DeepWreck:
                {
                    // along the slope (the bow and the stern as level as can be)
                    float best = float.MaxValue;
                    for (int k = 0; k < 12; k++)
                    {
                        float y = yaw + MathF.PI * k / 12f;
                        P2 a = Put(at, y, 0f, -7.5f), b = Put(at, y, 0f, 7.5f);
                        float d = MathF.Abs(hf.Height(a.X, a.Z) - hf.Height(b.X, b.Z));
                        if (d < best) { best = d; place.Yaw = y; }
                    }
                    yaw = place.Yaw;
                    var (lo, hi) = Under(hf, at, yaw, 1.5f, 6f);
                    place.Parts.Add(new SeaPart(SeaPartKind.Wreck, at, (lo + hi) * 0.5f - 0.7f, yaw, kind == SeaPlaceKind.Wreck ? 0 : 1, 9.5f));
                    place.Top = ground + 9f;
                    foreach (var (x, z, k) in new[] { (5.2f, 1.5f, SeaPartKind.Barrel), (6.1f, 2.6f, SeaPartKind.Barrel), (4.6f, -1.6f, SeaPartKind.Chest), (5.6f, 5.2f, SeaPartKind.Barrel), (-5f, 4.2f, SeaPartKind.Barrel) })
                        Stand(k, x, z, x * 1.7f + z, 0.5f, 0.5f, (int)(x * 10f + z), k == SeaPartKind.Chest ? 0.12f : 0.18f);
                    break;
                }
                case SeaPlaceKind.Town:
                {
                    place.Near = 22f;
                    place.Top = ground + 17f;
                    // the square with its fountain in the middle, the chapel behind it with its door to the square, the
                    // houses round about (some may not find ground level enough: then they are not there)
                    if (!Stand(SeaPartKind.Fountain, 0f, 0f, 0f, 3f, 3f, 1) || !Stand(SeaPartKind.Chapel, 0f, 16.5f, 0f, 4.2f, 7f, 2, 0.15f)) return null;
                    int houses = 0;
                    foreach (var (x, z, t, s) in new[] { (-14f, 8f, -MathF.PI / 2f, 300), (14f, 7.5f, MathF.PI / 2f, 340), (-14.5f, -5f, -1.45f, 380), (13.5f, -6.5f, 1.8f, 420), (-6.5f, -15.5f, MathF.PI, 460), (6f, -17f, 2.95f, 500) })
                        if (Stand(SeaPartKind.House, x, z, t, 3f, 3.5f, s)) houses++;
                    if (houses < 4) return null;
                    foreach (var (x, z) in new[] { (-5.5f, 6.5f), (5.5f, 6.5f), (-5.5f, -5.5f), (5.5f, -5.5f), (-8f, 0.5f), (8f, 0.5f) })
                        Stand(SeaPartKind.Column, x, z, 0f, 0.6f, 0.6f, 600 + (int)(x * 7f + z * 3f));
                    break;
                }
                case SeaPlaceKind.Lighthouse:
                    if (!Stand(SeaPartKind.Lighthouse, 0f, 0f, 0f, 4f, 4f, 3)) return null;
                    place.Top = place.Parts[0].Y + 21f;
                    if (place.Top + LighthouseOver * 0.75f > place.Surface) return null;
                    break;
                default:
                {
                    // (its ways in look along the trench and up to the coast)
                    place.Yaw = yaw = 0f;
                    var (lo, hi) = Under(hf, at, 0f, 6f, 6f);
                    place.Parts.Add(new SeaPart(SeaPartKind.Grotto, at, (lo + hi * 2f) / 3f - 0.1f, 0f, 4, 13.6f));
                    place.Near = 8f; place.Top = ground + 12.5f;
                    break;
                }
            }
            return place;
        }

        /// <summary>Is there something of a sunken place within `margin` of here?</summary>
        public static bool Taken(Heightfield hf, float x, float z, float margin)
        {
            foreach (var pl in Get(hf))
            {
                float dx = x - pl.At.X, dz = z - pl.At.Z, r = pl.Radius + 14f + margin;
                if (dx * dx + dz * dz > r * r) continue;
                foreach (var p in pl.Parts)
                {
                    float ax = x - p.At.X, az = z - p.At.Z, pr = p.Radius + margin;
                    if (ax * ax + az * az < pr * pr) return true;
                }
            }
            return false;
        }

        /// <summary>The place one is at, if any.</summary>
        public static SeaPlace At(Heightfield hf, float x, float y, float z)
        {
            foreach (var p in Get(hf))
                if ((p.At - new P2(x, z)).Length < p.Near && y < p.Top) return p;
            return null;
        }
    }
}
