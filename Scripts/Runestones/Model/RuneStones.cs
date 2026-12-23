// Where the rune stones stand (engine-free): twenty-four menhirs, one for each rune (Runes.cs), each in its own kind of
// place (RuneSetting): by Hearthwick, on a hill, deep in a wood, on a riverbank, on Mirror Lake's shore, on a headland,
// on a beach, by a lonely road, at the fields' edge, out in the snows, in a snowy wood, up on the mountains' shelf, on a
// summit, on a side range, in a cave; and under the sea on the deep floor, on a reef, in a kelp forest, on the sandy
// flats, in a gorge among the deep's tall rocks, by the wreck on the shelf, in drowned Underholm, at the bottom of the
// trench and under a cloud of jellyfish (the shelf's a diver gets to on a breath, the deep ones are a mermaid's). All of it from the seed and the generated ground (not what plots
// stamped in), so every game of a world has them in the same places, and nothing of them is sent or saved but which
// runes a player traced (their journal). They keep off everything the seed laid out and what other features put down,
// and well apart from each other, so finding them is a journey. The world plan, the plants, the plots, the sea garden
// and the caves' dressing keep off them in turn (Clear). Runestones/RuneStonesFeature.cs puts them in the world;
// Tests/ModelTest -- --runes checks them on 30 seeds.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Boats.Model;
using Hearthwick.CableCar;
using Hearthwick.Caves;
using Hearthwick.Diving.Model;
using Hearthwick.Friends.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.Shack.Model;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Runestones.Model
{
    /// <summary>How a stone is dressed: moss at the foot, snow on its shoulders, weed and barnacles, the bare rock of a cave.</summary>
    public enum StoneLook { Green, Snow, Sea, Cave }

    public sealed class RuneStone
    {
        /// <summary>From the stone's face to where one stands to trace its rune.</summary>
        public const float StandOff = 0.32f;
        /// <summary>Nothing else stands within this of its middle.</summary>
        public const float Clear = 3.6f;

        public Rune Rune;
        public string Id => Rune.Id;
        /// <summary>Its middle at the foot, the ground there, and the way its face looks (yaw y faces (-sin y, -cos y)).</summary>
        public P2 At;
        public float Ground, Yaw;
        public int Seed;
        public StoneLook Look;
        /// <summary>In a cave: which (CaveLayout.Caves) and which room of it; -1 elsewhere.</summary>
        public int Cave = -1, Room = -1;
        /// <summary>The middle of the ring the map draws where a stone is told of (the stone lies within HintRadius of it).</summary>
        public P2 Hint;
        /// <summary>Its shape: how tall, half as wide at the foot, half as deep; how it leans (sideways, radians) and tips
        /// (forward), how the top slants and to which side (1, -1), how far it bends aside halfway up.</summary>
        public float Height, Width, Thick, Lean, Tip, Slant, Bend;
        public int Side;

        public P2 Front => new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        /// <summary>Where one stands to trace the rune (facing it).</summary>
        public P2 Stand => At + Front * (Thick + StandOff);
        /// <summary>The journal's place for having been told where it stands.</summary>
        public string ToldId => RuneStones.ToldPrefix + Rune.Id;
        /// <summary>Where the rune is cut on the face: its foot's height over the ground, and metres per rune unit.</summary>
        public float RuneFoot => 0.82f + (Height - 2.75f) * 0.25f;
        public float RuneScale => MathF.Min(0.3f, Width * 0.6f / 1.2f);
        /// <summary>The middle of the rune, over the ground.</summary>
        public float RuneMiddle => RuneFoot + Rune.Middle.Y * RuneScale;

        /// <summary>A point of the stone's own frame (x right, z back; the face is at z = -Thick) in the world.</summary>
        public P2 ToWorld(float x, float z)
        {
            float c = MathF.Cos(Yaw), s = MathF.Sin(Yaw);
            return new P2(At.X + x * c + z * s, At.Z - x * s + z * c);
        }

        /// <summary>The same point of the world in the stone's frame.</summary>
        public (float X, float Z) Local(float x, float z)
        {
            float c = MathF.Cos(Yaw), s = MathF.Sin(Yaw), dx = x - At.X, dz = z - At.Z;
            return (dx * c - dz * s, dx * s + dz * c);
        }

        /// <summary>Is (x, z) within `margin` of the stone's foot?</summary>
        public bool Covers(float x, float z, float margin)
        {
            var (lx, lz) = Local(x, z);
            return MathF.Abs(lx) < Width + margin && lz > -Thick - margin && lz < Thick + margin;
        }
    }

    public static class RuneStones
    {
        /// <summary>The journal's places for stones one was told of start so (then the rune's id).</summary>
        public const string ToldPrefix = "told:rune:";
        /// <summary>How big the ring is the map draws round a stone one was told of.</summary>
        public const float HintRadius = 55f;
        /// <summary>How far apart the stones stand at least (less where a kind of place has no room otherwise).</summary>
        public const float Apart = 200f;

        static List<RuneStone> cached;
        static (int Seed, Heightfield Hf) cachedFor;
        /// <summary>What laying them out found (the tests print it).</summary>
        public static string Report = "";

        /// <summary>The stones of this world (laid out on first use), in Runes.All's order; a kind of place with no room
        /// for a stone has none.</summary>
        public static List<RuneStone> Get(Heightfield hf)
        {
            if (cached != null && cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cached;
        }

        /// <summary>The stones Get last laid out (empty before that).</summary>
        public static List<RuneStone> Current => cached ?? new List<RuneStone>();

        /// <summary>Is (x, z) within `margin` of a stone's foot, or of where one stands to trace it?</summary>
        public static bool Blocks(Heightfield hf, P2 p, float margin)
        {
            foreach (var s in Get(hf))
                if (s.Covers(p.X, p.Z, margin) || (s.Stand - p).Length < 0.6f + margin) return true;
            return false;
        }

        /// <summary>The stone of a rune, or null.</summary>
        public static RuneStone Of(Heightfield hf, string id) => Get(hf).FirstOrDefault(s => s.Rune.Id == id);

        // ------------------------------------------------------------------ laying them out

        /// <summary>The order the kinds of place are looked for in: the ones with least room first.</summary>
        static readonly RuneSetting[] Order =
        {
            RuneSetting.Lake, RuneSetting.Hearth, RuneSetting.Summit, RuneSetting.Cave, RuneSetting.Headland, RuneSetting.Beach,
            RuneSetting.SnowWood, RuneSetting.Snow, RuneSetting.Shelf, RuneSetting.Side, RuneSetting.River, RuneSetting.Road, RuneSetting.Fields,
            RuneSetting.Wood, RuneSetting.Hill,
            // (the sea's: by its places first, then its kinds of floor)
            RuneSetting.Trench, RuneSetting.Drowned, RuneSetting.Wreck, RuneSetting.Jellies, RuneSetting.Gorge, RuneSetting.Reef, RuneSetting.Kelp,
            RuneSetting.Flats, RuneSetting.Deep,
        };

        static float Hash(int seed, int k)
        {
            int h = unchecked(seed * 374761393 + k * 668265263 + WorldLayout.Seed * 1274126177);
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            h ^= (int)((uint)h >> 16);
            return ((uint)h >> 8) / 16777216f;
        }

        /// <summary>The yaw whose face looks along d.</summary>
        static float Facing(P2 d) => MathF.Atan2(-d.X, -d.Z);

        /// <summary>A stone's shape from its seed (tools/blender_sketch/runestones.py: shape).</summary>
        static void Shape(RuneStone s)
        {
            int k = s.Seed;
            s.Height = 2.75f + 0.7f * Hash(k, 1); s.Width = 0.5f + 0.12f * Hash(k, 2); s.Thick = 0.3f + 0.07f * Hash(k, 3);
            s.Lean = (Hash(k, 4) - 0.5f) * 0.12f; s.Tip = (Hash(k, 5) - 0.5f) * 0.08f; s.Slant = 0.25f + 0.3f * Hash(k, 6);
            s.Side = Hash(k, 7) < 0.5f ? 1 : -1; s.Bend = (Hash(k, 9) - 0.5f) * 0.12f;
        }

        sealed class Ctx
        {
            public Heightfield Hf;
            public CableLine Cable;
            public CaveLayout Caves;
            public ShackSpot Shack;
            public CrystalSpot Crystal;
            public List<TraderSpot> Traders;
            public List<ShopSpot> Shops;
            public List<Mooring> Moorings;
            public Harvest.Grounds Finds;
            public List<Cliffs.Herd> Herds;
            public List<P2> Lamps;
            public List<RuneStone> Placed = new();
            /// <summary>Only on the seabed its kind of place asks for (FloorOf), while that is still being tried.</summary>
            public bool Strict;
            public float G(P2 p) => Boats.Model.Moorings.Ground(Hf, p.X, p.Z);
            public float Depth(P2 p) => Boats.Model.Moorings.Depth(Hf, p.X, p.Z);
        }

        public static List<RuneStone> Find(Heightfield hf)
        {
            var c = new Ctx
            {
                Hf = hf, Cable = CableLine.Get(hf), Caves = CaveLayout.Get(hf), Shack = ShackSpot.Get(hf), Crystal = CrystalSpot.Get(hf),
                Traders = TraderSpots.Get(hf), Shops = Shops.Get(hf), Moorings = Moorings.Get(hf), Finds = Harvest.Places(hf), Herds = Cliffs.Herds(hf),
                Lamps = RoadLamps.Spots(),
            };
            var report = new System.Text.StringBuilder();
            foreach (var setting in Order)
            {
                var rune = Runes.For(setting);
                if (rune == null) continue;
                RuneStone got = null;
                // (as far apart as they can be; nearer where a kind of place has no room otherwise; and under the sea on its
                // kind of seabed at any distance before another kind)
                foreach (bool strict in FloorOf(setting) != null ? new[] { true, false } : new[] { false })
                {
                    c.Strict = strict;
                    foreach (float apart in new[] { Apart, Apart * 0.7f, Apart * 0.45f, 0f })
                    {
                        got = Look(c, rune, apart);
                        if (got != null) break;
                    }
                    if (got != null) break;
                }
                c.Strict = false;
                if (got == null) { report.Append($"no {rune.Id}; "); continue; }
                c.Placed.Add(got);
            }
            Report = report.ToString();
            var o = c.Placed.OrderBy(s => s.Rune.Index).ToList();
            return o;
        }

        static RuneStone Look(Ctx c, Rune rune, float apart)
        {
            var rnd = new Random(WorldLayout.Seed * 7919 + 6101 + rune.Index * 131);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int seed = (int)(Hash(rune.Index, 77) * 100000f) + rune.Index;
            var hf = c.Hf;
            RuneStone best = null;
            float bestScore = float.MinValue;

            // could a stone at p with at most this score of its own beat the best so far? (before the dearer checks)
            bool Worth(P2 p, float own)
            {
                float near = c.Placed.Count == 0 ? 1000f : c.Placed.Min(s => (s.At - p).Length);
                return near >= apart && own + 1.5f * MathF.Min(near, 600f) / 600f > bestScore;
            }

            // a stone tried at p, looking along `look` (turned a little either way if the ground in front does not suit);
            // its score: the place's own and how far it is from the others
            void Try(P2 p, P2 look, float own, StoneLook dress, bool mountains = false)
            {
                if (float.IsNaN(own)) return;
                float near = c.Placed.Count == 0 ? 1000f : c.Placed.Min(s => (s.At - p).Length);
                if (near < apart) return;
                float score = own + 1.5f * MathF.Min(near, 600f) / 600f;
                if (score <= bestScore) return;
                // (the valley's stones in the snow wear it)
                if (dress == StoneLook.Green && WorldLayout.Snow(p.X, p.Z) > 0.3f) dress = StoneLook.Snow;
                var s = new RuneStone { Rune = rune, At = p, Ground = c.G(p), Seed = seed, Look = dress };
                Shape(s);
                float yaw0 = Facing(look.Normalized);
                foreach (float turn in new[] { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1.1f, -1.1f })
                {
                    s.Yaw = yaw0 + turn;
                    if (!Room(c, s, mountains)) continue;
                    best = s; bestScore = score;
                    return;
                }
            }

            switch (rune.Setting)
            {
                case RuneSetting.Hearth:
                    // within sight of Hearthwick, on open ground by a road out of it, looking back at its plaza
                    for (int i = 0; i < 2500; i++)
                    {
                        float a = R(0f, MathF.Tau), d = R(120f, 300f);
                        var p = WorldLayout.Plaza + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                        float road = WorldLayout.RoadEdgeDist(p);
                        if (road is < 6f or > 26f || WorldLayout.Snow(p.X, p.Z) > 0f || !Worth(p, 1.6f - d / 600f) || !Valley(c, p)) continue;
                        Try(p, WorldLayout.Plaza - p, 1f - d / 600f + 0.3f * Math.Clamp(Prominence(c, p, 25f), -2f, 2f), StoneLook.Green);
                    }
                    break;
                case RuneSetting.Lake:
                    // on Mirror Lake's shore: dry, the water a few steps behind it
                    for (int i = 0; i < 2500; i++)
                    {
                        float a = R(0f, MathF.Tau), d = R(WorldLayout.LakeRadius - 20f, WorldLayout.LakeRadius + 45f);
                        var p = WorldLayout.LakeCenter + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                        if (!Worth(p, 1f) || !Valley(c, p) || !WaterBehind(c, p, out var away, 3.5f, 10f)) continue;
                        if (c.Moorings.Any(m => (m.At - p).Length < 35f)) continue;
                        Try(p, away, 1f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Hill:
                    // on a bare top in the valley, higher than the ground all round it
                    for (int i = 0; i < 3500; i++)
                    {
                        var p = new P2(R(-850f, 850f), R(-850f, 850f));
                        if (World.Woods.At(p.X, p.Z) > 0.2f || WorldLayout.Snow(p.X, p.Z) > 0f || WorldLayout.Into(p.X, p.Z) > -60f || !Worth(p, 2f) || !Valley(c, p)) continue;
                        float prom = Prominence(c, p, 35f);
                        if (prom < 2.5f) continue;
                        Try(p, Toward(p, WorldLayout.Plaza), MathF.Min(prom, 12f) / 6f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Wood:
                    // in the thick of a wood, off the roads
                    for (int i = 0; i < 4000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-900f, 900f));
                        float w = World.Woods.At(p.X, p.Z);
                        if (w < 0.7f || WorldLayout.Snow(p.X, p.Z) > 0f || !Worth(p, w) || WorldLayout.RoadEdgeDist(p) < 22f || !Valley(c, p)) continue;
                        Try(p, RoadWard(p), w, StoneLook.Green);
                    }
                    break;
                case RuneSetting.River:
                    // on a river's bank, out of the towns and away from the bridges, the water behind it
                    for (int i = 0; i < 4000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-900f, 900f));
                        float edge = WorldLayout.RiverEdgeDist(p);
                        if (edge is < 4f or > 9f || !Worth(p, 1f - MathF.Abs(edge - 5.5f) / 8f) || WorldLayout.RoadEdgeDist(p) < 30f || WorldLayout.TownAt(p, 40f) != null || !Valley(c, p, river: true)) continue;
                        if (!WaterBehind(c, p, out var away, 3f, 11f)) continue;
                        Try(p, away, 1f - MathF.Abs(edge - 5.5f) / 8f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Headland:
                    // high over the sea, the sea behind it
                    for (int i = 0; i < 4000; i++)
                    {
                        float x = R(-900f, 900f), d = R(10f, 80f);
                        var p = new P2(x, WorldLayout.CoastZ(x) - d);
                        float up = c.G(p) - hf.LakeLevel;
                        if (up < 4f || !Worth(p, MathF.Min(up, 20f) / 8f - d / 200f) || !Valley(c, p)) continue;
                        Try(p, Toward(p, new P2(x, WorldLayout.CoastZ(x) - 400f)), MathF.Min(up, 20f) / 8f - d / 200f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Beach:
                    // on the sand above the waves, looking inland with the sea behind it
                    for (int i = 0; i < 4000; i++)
                    {
                        float x = R(-900f, 900f);
                        var p = new P2(x, WorldLayout.CoastZ(x) + R(-28f, 6f));
                        float up = c.G(p) - hf.LakeLevel;
                        if (up is < 0.5f or > 2.6f || !Worth(p, 1f - MathF.Abs(up - 1.2f) / 3f) || !Valley(c, p) || !WaterBehind(c, p, out var away, 4f, 30f)) continue;
                        if (c.Finds.Sand.Any(q => (q - p).Length < 9f)) continue;
                        Try(p, away, 1f - MathF.Abs(up - 1.2f) / 3f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Road:
                    // by a road far from any town
                    for (int i = 0; i < 5000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-900f, 900f));
                        float road = WorldLayout.RoadEdgeDist(p);
                        if (road is < 5f or > 9f) continue;
                        float town = WorldLayout.Towns.Min(t => (t.Center - p).Length - t.Radius);
                        if (town < 110f || !Worth(p, MathF.Min(town, 300f) / 300f) || !Valley(c, p)) continue;
                        Try(p, RoadWard(p), MathF.Min(town, 300f) / 300f, WorldLayout.Snow(p.X, p.Z) > 0.5f ? StoneLook.Snow : StoneLook.Green);
                    }
                    break;
                case RuneSetting.Fields:
                    // at a field's edge
                    for (int i = 0; i < 5000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-900f, 900f));
                        if (WorldLayout.FieldAt(p, 9f) == null || WorldLayout.FieldAt(p, 3.5f) != null || WorldLayout.Snow(p.X, p.Z) > 0f || !Worth(p, 1f) || !Valley(c, p, fields: true)) continue;
                        Try(p, RoadWard(p), 1f, StoneLook.Green);
                    }
                    break;
                case RuneSetting.Snow:
                    // out in the open snow of the north, away from the towns
                    for (int i = 0; i < 4000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-950f, -350f));
                        if (WorldLayout.Snow(p.X, p.Z) < 1f || World.Woods.At(p.X, p.Z) > 0.3f || WorldLayout.Into(p.X, p.Z) > -30f || WorldLayout.TownAt(p, 60f) != null || !Worth(p, 1f) || !Valley(c, p)) continue;
                        if (Ring(p, 30f, q => WorldLayout.Snow(q.X, q.Z)) < 0.95f) continue;
                        Try(p, RoadWard(p), 0.5f + 0.1f * Math.Clamp(Prominence(c, p, 25f), -5f, 5f), StoneLook.Snow);
                    }
                    break;
                case RuneSetting.SnowWood:
                    for (int i = 0; i < 4000; i++)
                    {
                        var p = new P2(R(-900f, 900f), R(-950f, -350f));
                        float w = World.Woods.At(p.X, p.Z);
                        if (w < 0.65f || WorldLayout.Snow(p.X, p.Z) < 1f || !Worth(p, w) || WorldLayout.RoadEdgeDist(p) < 15f || WorldLayout.Into(p.X, p.Z) > -20f || !Valley(c, p)) continue;
                        Try(p, RoadWard(p), w, StoneLook.Snow);
                    }
                    break;
                case RuneSetting.Shelf:
                    // up on the shelf over the northern wall of rock, near its edge, looking out over the valley
                    for (int i = 0; i < 5000; i++)
                    {
                        float x = R(-700f, 700f), into = R(12f, 120f);
                        var p = new P2(x, WorldLayout.MountainFront(x) - into);
                        if (WorldLayout.SideInto(p.X, p.Z) > -40f || !Worth(p, 1f - into / 150f)) continue;
                        float foot = c.G(new P2(x, WorldLayout.MountainFront(x) + 6f));
                        float up = c.G(p) - foot;
                        if (up < 10f || !Heights(c, p)) continue;
                        Try(p, new P2(0f, 1f), 1f - into / 150f, WorldLayout.Snow(p.X, p.Z) > 0.3f || WorldLayout.North(p.X, p.Z) > 0.5f ? StoneLook.Snow : StoneLook.Green, true);
                    }
                    break;
                case RuneSetting.Side:
                    // on a terrace of the ranges along the valley's sides, looking in over it
                    for (int i = 0; i < 5000; i++)
                    {
                        bool east = rnd.NextDouble() < 0.5;
                        float z = R(-700f, 700f), into = R(10f, 150f);
                        float fx = WorldLayout.SideFront(z, east);
                        if (fx > WorldLayout.HalfSize) continue;
                        var p = new P2((fx + into) * (east ? 1f : -1f), z);
                        if (WorldLayout.MountainFront(p.X) - p.Z > -60f || WorldLayout.CoastDist(p.X, p.Z) < 60f || WorldLayout.SideInto(p.X, p.Z) < 8f || !Worth(p, 1f - into / 200f)) continue;
                        float foot = c.G(new P2((fx - 6f) * (east ? 1f : -1f), z));
                        if (c.G(p) - foot < 8f || !Heights(c, p)) continue;
                        Try(p, new P2(east ? -1f : 1f, 0f), 1f - into / 200f, WorldLayout.Snow(p.X, p.Z) > 0.3f ? StoneLook.Snow : StoneLook.Green, true);
                    }
                    break;
                case RuneSetting.Summit:
                    // on a summit's flat top (not the cable car's), a few steps from the cairn toward the valley, its face to
                    // the cairn: one stands between them and sees the valley over the stone
                    foreach (var pk in WorldLayout.Peaks.Where(k => k.Index != 0).OrderBy(k => (k.At - WorldLayout.Plaza).Length))
                        for (int j = 0; j < 12; j++)
                        {
                            var d = Toward(pk.At, WorldLayout.Plaza);
                            float a = MathF.Atan2(d.Z, d.X) + (j % 2 == 0 ? 1 : -1) * ((j + 1) / 2) * 0.5f;
                            var p = pk.At + new P2(MathF.Cos(a), MathF.Sin(a)) * (WorldLayout.SummitRadius * 0.66f);
                            if (WorldLayout.ShoreStorm(p.X, p.Z) > 0f || c.Cable?.Blocks(p, 4f) == true) continue;
                            Try(p, pk.At - p, 2f - pk.Index * 0.05f - j * 0.02f, StoneLook.Snow, true);
                        }
                    break;
                case RuneSetting.Deep:
                    // on the deep floor, out past the drop-off (its face to the coast, as the others under the sea)
                    for (int i = 0; i < 4000; i++)
                    {
                        float x = R(-800f, 800f), coast = WorldLayout.CoastZ(x), lip = WorldLayout.DropOff(x, coast);
                        var p = new P2(x, coast + lip + R(45f, 170f));
                        if (!Worth(p, 1f) || !Seabed(c, p, 24f, 46f, out float depth)) continue;
                        Try(p, new P2(0f, -1f), 1f - MathF.Abs(depth - 32f) / 24f, StoneLook.Sea);
                    }
                    break;
                case RuneSetting.Reef:
                case RuneSetting.Kelp:
                case RuneSetting.Flats:
                    // on the shelf, in a reach of its kind, a dive off a beach
                    for (int i = 0; i < 4000; i++)
                    {
                        float x = Along(rune.Setting, rnd, c.Strict, out bool kind);
                        if (c.Strict && !kind) continue;
                        float coast = WorldLayout.CoastZ(x), lip = WorldLayout.DropOff(x, coast);
                        if (lip - 6f < WorldLayout.ShallowsOut + 4f) continue;
                        var p = new P2(x, coast + R(WorldLayout.ShallowsOut + 4f, lip - 6f));
                        if (!Worth(p, kind ? 3f : 1f) || !Seabed(c, p, 4.5f, 15f, out float depth, beach: 160f, laid: 30f)) continue;
                        Try(p, new P2(0f, -1f), (kind ? 2f : 0f) + 1f - MathF.Abs(depth - 9f) / 12f, StoneLook.Sea);
                    }
                    break;
                case RuneSetting.Gorge:
                    // out in the deep off the canyons, low between the tall rocks (mesas and ridges) where the floor is level (off
                    // another kind of seabed if the canyons have no room: the reef's pinnacles stand as tall)
                    for (int i = 0; i < 5000; i++)
                    {
                        float x = Along(rune.Setting, rnd, c.Strict, out bool kind);
                        if (c.Strict && !kind) continue;
                        float coast = WorldLayout.CoastZ(x), lip = WorldLayout.DropOff(x, coast);
                        var p = new P2(x, coast + lip + R(25f, 170f));
                        if (!Worth(p, kind ? 3.5f : 1.5f)) continue;
                        float sunk = -Prominence(c, p, 16f);
                        if (sunk < 3f || !Seabed(c, p, 28f, 62f, out float depth, walls: true, storm: 20f)) continue;
                        Try(p, new P2(0f, -1f), (kind ? 2f : 0f) + MathF.Min(sunk, 9f) / 6f - MathF.Abs(depth - 45f) / 40f, StoneLook.Sea);
                    }
                    break;
                case RuneSetting.Wreck:
                    // a few strokes off the wreck on the shelf, its back to the ship: one floats in front and sees it beyond
                    foreach (var pl in SeaPlaces.Get(hf).Where(q => q.Kind == SeaPlaceKind.Wreck))
                        for (int i = 0; i < 800; i++)
                        {
                            float a = R(0f, MathF.Tau), d = R(pl.Radius + 3f, pl.Radius + 16f);
                            var p = pl.At + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                            if (!Worth(p, 1f) || !Seabed(c, p, 4.5f, 19f, out _, places: false, crystal: 20f, storm: 12f)) continue;
                            // (its back to the ship, or else beside it)
                            Try(p, p - pl.At, 1f - (d - pl.Radius) / 30f, StoneLook.Sea);
                            Try(p, new P2(pl.At.Z - p.Z, p.X - pl.At.X), 0.6f - (d - pl.Radius) / 30f, StoneLook.Sea);
                            Try(p, new P2(p.Z - pl.At.Z, pl.At.X - p.X), 0.6f - (d - pl.Radius) / 30f, StoneLook.Sea);
                        }
                    break;
                case RuneSetting.Drowned:
                    // in drowned Underholm, by its square, off the houses and columns, best with its back to the fountain and the
                    // chapel beyond it: one floats in front and sees the town over the stone
                    foreach (var pl in SeaPlaces.Get(hf).Where(q => q.Kind == SeaPlaceKind.Town))
                    {
                        var chapel = pl.Part(SeaPartKind.Chapel)?.At ?? pl.At;
                        for (int i = 0; i < 1500; i++)
                        {
                            float a = R(0f, MathF.Tau), d = R(6.5f, 22f);
                            var p = pl.At + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                            if (!Worth(p, 2f) || !Seabed(c, p, 16f, 56f, out _, places: false, crystal: 20f, storm: 12f)) continue;
                            float lined = Toward(p, pl.At).X * Toward(p, chapel).X + Toward(p, pl.At).Z * Toward(p, chapel).Z;
                            // (its back to the town; or its face to the fountain, or along the square, where that is all the room)
                            Try(p, p - pl.At, 1f + lined - d / 40f, StoneLook.Sea);
                            Try(p, pl.At - p, 0.5f - d / 40f, StoneLook.Sea);
                            Try(p, new P2(pl.At.Z - p.Z, p.X - pl.At.X), 0.3f - d / 40f, StoneLook.Sea);
                            Try(p, new P2(p.Z - pl.At.Z, pl.At.X - p.X), 0.3f - d / 40f, StoneLook.Sea);
                        }
                    }
                    break;
                case RuneSetting.Trench:
                    // on the trench's floor, off the grotto, its face up the trench toward the coast
                    for (int i = 0; i < 4000; i++)
                    {
                        float x = WorldLayout.TrenchX + R(-70f, 70f), coast = WorldLayout.CoastZ(x), lip = WorldLayout.DropOff(x, coast);
                        var p = new P2(x, coast + lip + R(-10f, 170f));
                        if (!Worth(p, 2f) || SeaPlaces.Taken(hf, p.X, p.Z, 10f) || !Seabed(c, p, 50f, 100f, out float depth, places: false, crystal: 20f, storm: 12f)) continue;
                        Try(p, new P2(0f, -1f), depth / 75f, StoneLook.Sea);
                    }
                    break;
                case RuneSetting.Jellies:
                    // on the floor under a cloud of jellyfish (SeaRoutes' homes: they drift there)
                    foreach (var home in SeaRoutes.Get(hf).Homes.Where(h => h.Kind == SeaCreature.Jellyfish))
                        for (int j = 0; j < 60; j++)
                        {
                            float a = R(0f, MathF.Tau), d = R(0f, 9f);
                            var p = new P2(home.X, home.Z) + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                            if (!Worth(p, 1f) || !Seabed(c, p, 14f, 60f, out _, storm: 15f)) continue;
                            Try(p, new P2(0f, -1f), 1f - d / 18f - MathF.Abs(home.Y - c.G(p) - 9f) / 40f, StoneLook.Sea);
                        }
                    break;
                case RuneSetting.Cave:
                    return InCave(c, rune, seed, apart);
            }
            if (best != null) best.Hint = HintFor(best);
            return best;
        }

        /// <summary>The middle of the map's ring: the stone somewhere in it, not at its middle.</summary>
        static P2 HintFor(RuneStone s)
        {
            float a = Hash(s.Seed, 41) * MathF.Tau, d = (0.3f + 0.4f * Hash(s.Seed, 42)) * HintRadius;
            return s.At + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
        }

        static P2 Toward(P2 from, P2 to)
        {
            var d = to - from;
            return d.Length < 1e-3f ? new P2(0f, 1f) : d * (1f / d.Length);
        }

        /// <summary>The way to the nearest road (along the ground's fall of RoadEdgeDist).</summary>
        static P2 RoadWard(P2 p)
        {
            const float e = 3f;
            float gx = WorldLayout.RoadEdgeDist(p + new P2(e, 0f)) - WorldLayout.RoadEdgeDist(p - new P2(e, 0f));
            float gz = WorldLayout.RoadEdgeDist(p + new P2(0f, e)) - WorldLayout.RoadEdgeDist(p - new P2(0f, e));
            if (MathF.Abs(gx) + MathF.Abs(gz) < 1e-3f || float.IsNaN(gx + gz) || MathF.Abs(gx) + MathF.Abs(gz) > 100f) return Toward(p, WorldLayout.Plaza);
            return new P2(-gx, -gz).Normalized;
        }

        /// <summary>The least of f round p at r (eight ways).</summary>
        static float Ring(P2 p, float r, Func<P2, float> f)
        {
            float lo = float.MaxValue;
            for (int k = 0; k < 8; k++) lo = MathF.Min(lo, f(p + new P2(MathF.Cos(k * MathF.PI / 4f), MathF.Sin(k * MathF.PI / 4f)) * r));
            return lo;
        }

        /// <summary>How much higher p is than the ground round it at r, on average.</summary>
        static float Prominence(Ctx c, P2 p, float r)
        {
            float sum = 0f;
            for (int k = 0; k < 12; k++) sum += c.G(p + new P2(MathF.Cos(k * MathF.Tau / 12f), MathF.Sin(k * MathF.Tau / 12f)) * r);
            return c.G(p) - sum / 12f;
        }

        /// <summary>Is there water `near` to `far` metres one way from p (and dry ground the other way)? `away` is the way
        /// from the water.</summary>
        static bool WaterBehind(Ctx c, P2 p, out P2 away, float near, float far)
        {
            away = default;
            float sx = 0f, sz = 0f;
            int wet = 0;
            for (int k = 0; k < 16; k++)
            {
                var d = new P2(MathF.Cos(k * MathF.Tau / 16f), MathF.Sin(k * MathF.Tau / 16f));
                for (float r = near; r <= far; r += 1.5f)
                    if (c.Depth(p + d * r) > 0.25f) { sx += d.X; sz += d.Z; wet++; break; }
            }
            if (wet == 0 || wet > 9) return false;
            away = new P2(-sx, -sz);
            if (away.Length < 1e-3f) return false;
            away = away.Normalized;
            return true;
        }

        /// <summary>The valley's ground: in the valley, off the mountains' foot and off everything laid out or put down
        /// there (river, fields: those settings stand nearer them).</summary>
        static bool Valley(Ctx c, P2 p, bool river = false, bool fields = false)
        {
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 40f) || WorldLayout.Into(p.X, p.Z) > -12f) return false;
            if (WorldLayout.RoadEdgeDist(p) < 4.5f || WorldLayout.RailDist(p) < 22f || WorldLayout.PlazaEdgeDist(p, out _) < 14f) return false;
            if (!river && WorldLayout.RiverEdgeDist(p) < 8f) return false;
            if (!fields && WorldLayout.FieldAt(p, 6f) != null) return false;
            if (WorldLayout.LotsAt(p).Any(l => !l.Custom && WorldLayout.LotDist(p, l) < 9f) || WorldLayout.SiteAt(p, 9f) != null) return false;
            if ((WorldLayout.RanchCenter - p).Length < WorldLayout.RanchRadius + 12f) return false;
            if (c.Lamps.Any(q => (q - p).Length < 5f)) return false;
            if (c.Finds.Woods.Any(q => (q - p).Length < 9f) || c.Finds.Bushes.Any(b => (b.At - p).Length < 6f)) return false;
            return true;
        }

        /// <summary>The mountains' ground (shelves, terraces): in the mountains, off the caves' mouths, the cable car, the
        /// goats' ledges, the summits and what grows up there.</summary>
        static bool Heights(Ctx c, P2 p)
        {
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 40f) || !WorldLayout.InMountains(p)) return false;
            if (c.Herds.Any(h => (h.At - p).Length < h.Radius + 12f) || c.Finds.Ledges.Any(q => (q - p).Length < 12f)) return false;
            if (WorldLayout.Peaks.Any(k => (k.At - p).Length < WorldLayout.SummitRadius + 25f)) return false;
            return true;
        }

        /// <summary>Is there room for the stone as it is (its place, its yaw): dry, level ground under it and where one
        /// stands, out of the storm, off whatever else stands there?</summary>
        static bool Room(Ctx c, RuneStone s, bool mountains)
        {
            var hf = c.Hf;
            var p = s.At;
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 30f)) return false;
            if (WorldLayout.ShoreStorm(p.X, p.Z) > 0f || Ring(p, s.Look == StoneLook.Sea ? 10f : 40f, q => -WorldLayout.ShoreStorm(q.X, q.Z)) < 0f) return false;
            if (!mountains && WorldLayout.InMountains(p)) return false;
            // the ground under the stone and in front of it: dry (on the seabed: under water all of it) and level
            bool sea = s.Look == StoneLook.Sea;
            float h = s.Ground, lo = h, hi = h;
            var stand = s.Stand;
            foreach (var q in new[]
            {
                p, s.ToWorld(-s.Width, -s.Thick), s.ToWorld(s.Width, -s.Thick), s.ToWorld(-s.Width, s.Thick), s.ToWorld(s.Width, s.Thick),
                stand, s.ToWorld(-0.5f, -s.Thick - 1.4f), s.ToWorld(0.5f, -s.Thick - 1.4f), s.ToWorld(0f, -s.Thick - 2.2f),
            })
            {
                if (sea ? c.Depth(q) < 4f : c.Depth(q) > 0f || c.Caves.Covered(q.X, q.Z)) return false;
                float g = c.G(q);
                lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
                if (Cliffs.Angle(hf, q.X, q.Z, 0.8f) > (mountains ? 20f : 18f)) return false;
            }
            if (hi - lo > (mountains ? 0.7f : 0.8f)) return false;
            // (under the sea, off whatever of a sunken place lies there: by the wreck, in the drowned town)
            if (sea && (SeaPlaces.Taken(hf, p.X, p.Z, 2.2f) || SeaPlaces.Taken(hf, stand.X, stand.Z, 1.4f) || SeaPlaces.Taken(hf, s.ToWorld(0f, -s.Thick - 1.4f).X, s.ToWorld(0f, -s.Thick - 1.4f).Z, 1f))) return false;
            return Off(c, p, RuneStone.Clear) && Off(c, stand, 1.5f);
        }

        /// <summary>Is p `room` clear of what other features put down: the cable car, the caves' mouths, the shack, the
        /// wagons and shops, the moorings, the beds and bushes of the finds, the summits' cairns?</summary>
        static bool Off(Ctx c, P2 p, float room)
        {
            if (WorldLayout.Hold?.Near(p.X, p.Z, room) == true || WorldLayout.Palace?.Near(p.X, p.Z, room) == true) return false;
            if (c.Cable?.Blocks(p, room + 6f) == true) return false;
            foreach (var cl in c.Cable?.Clearings() ?? Enumerable.Empty<(P2 C, float R)>()) if ((cl.C - p).Length < cl.R + room) return false;
            foreach (var cl in c.Caves.Clearings()) if ((cl.C - p).Length < cl.R + room + 4f) return false;
            if (c.Shack != null && ((c.Shack.At - p).Length < ShackSpot.Clear + room + 8f || (c.Shack.Foot - p).Length < room + 6f)) return false;
            if (c.Traders.Any(t => (t.At - p).Length < TraderSpot.Clear + room + 3f) || c.Shops.Any(t => (t.At - p).Length < ShopSpot.Clear + room + 3f)) return false;
            if (c.Moorings.Any(m => (m.At - p).Length < room + 16f || (m.Bank - p).Length < room + 8f)) return false;
            if (c.Finds.Sand.Any(q => (q - p).Length < room + 3f) || c.Finds.Bushes.Any(b => (b.At - p).Length < room + 2f)) return false;
            foreach (var pk in WorldLayout.Peaks) if ((pk.At - p).Length < 1.8f + room * 0.35f) return false;
            return true;
        }

        /// <summary>Seabed `min` to `max` metres down: level (with no rock standing up round it, unless `walls`), off the
        /// sunken places (unless it is about one of them: then the stone keeps off their parts, Room), the crystal, the
        /// clams, the creatures' homes and what the seed laid out, out of the mist; with a beach within `beach` to swim out
        /// from, if that is asked.</summary>
        static bool Seabed(Ctx c, P2 p, float min, float max, out float depth, float beach = 0f, bool walls = false, bool places = true, float laid = 80f, float crystal = 70f, float storm = 40f)
        {
            var hf = c.Hf;
            depth = 0f;
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 30f) || WorldLayout.ShoreStorm(p.X, p.Z) > 0f || Ring(p, storm, q => -WorldLayout.ShoreStorm(q.X, q.Z)) < 0f) return false;
            float water = hf.WaterAt(p.X, p.Z);
            if (float.IsNaN(water)) return false;
            float g = hf.Height(p.X, p.Z);
            depth = water - g;
            if (depth < min || depth > max || WorldLayout.LaidOutDist(p.X, p.Z) < laid) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = MathF.Tau * k / 8f;
                if (MathF.Abs(hf.Height(p.X + MathF.Cos(a) * 1.6f, p.Z + MathF.Sin(a) * 1.6f) - g) > 0.45f) return false;
                if (!walls && hf.Height(p.X + MathF.Cos(a) * 5f, p.Z + MathF.Sin(a) * 5f) - g > 2.5f) return false;
            }
            if ((places && SeaPlaces.Taken(hf, p.X, p.Z, 25f)) || (c.Crystal != null && (c.Crystal.At - p).Length < crystal)) return false;
            if (SeaRoutes.Get(hf).Homes.Any(h => h.Kind != SeaCreature.Jellyfish && (new P2(h.X, h.Z) - p).Length < 8f)) return false;   // (the octopuses' and sea horses' homes)
            if (c.Finds.Deep.Any(q => (q - p).Length < 12f) || c.Moorings.Any(m => (m.At - p).Length < 40f)) return false;
            return beach <= 0f || World.Beach.Near(hf, p, beach).Any();
        }

        /// <summary>The kind of seabed a kind of place under the sea asks for (the reef, kelp, the sand, the canyons).</summary>
        public static WorldLayout.SeaFloor? FloorOf(RuneSetting setting) => setting switch
        {
            RuneSetting.Reef => WorldLayout.SeaFloor.Reef, RuneSetting.Kelp => WorldLayout.SeaFloor.Kelp,
            RuneSetting.Flats => WorldLayout.SeaFloor.Sand, RuneSetting.Gorge => WorldLayout.SeaFloor.Canyon, _ => null,
        };

        /// <summary>A place along the coast (its x): in a reach of the seabed the kind of place asks for, away from where it
        /// blends into the next (`kind`); unless `strict`, now and then anywhere (where a coast has no room in such a
        /// reach, the stone stands on another kind of seabed rather than nowhere).</summary>
        static float Along(RuneSetting setting, Random rnd, bool strict, out bool kind)
        {
            var want = FloorOf(setting);
            var reaches = WorldLayout.SeaReaches.Where(r => r.Kind == want && MathF.Min(r.X1 - 40f, 820f) > MathF.Max(r.X0 + 40f, -820f)).ToList();
            float x;
            if (reaches.Count > 0 && (strict || rnd.NextDouble() < 0.8))
            {
                var at = reaches[rnd.Next(reaches.Count)];
                float a = MathF.Max(at.X0 + 40f, -820f), b = MathF.Min(at.X1 - 40f, 820f);
                x = a + (float)rnd.NextDouble() * (b - a);
            }
            else x = -820f + (float)rnd.NextDouble() * 1640f;
            kind = WorldLayout.SeaFloorAt(x) == want;
            return x;
        }

        /// <summary>The stone in a cave: in a hall (not the bears' den, not past a chasm) with head room over it, off its
        /// middle toward a wall no tunnel comes in at, its face to the middle.</summary>
        static RuneStone InCave(Ctx c, Rune rune, int seed, float apart)
        {
            RuneStone best = null;
            float bestScore = float.MinValue;
            foreach (var cave in c.Caves.Caves)
            {
                float near = c.Placed.Count == 0 ? 1000f : c.Placed.Min(s => (s.At - cave.Outside).Length);
                if (near < apart * 0.5f) continue;
                foreach (var room in cave.Rooms)
                {
                    if (room.Kind != RoomKind.Hall || room.Index == cave.Den || cave.PastChasm(room.Index) || room.Pit != null) continue;
                    if (MathF.Min(room.RU, room.RV) < 3.4f || room.Height < 3.6f) continue;
                    for (int k = 0; k < 16; k++)
                    {
                        float a = k * MathF.Tau / 16f;
                        var d = new P2(MathF.Cos(a), MathF.Sin(a));
                        float reach = room.RimToward(d);
                        var p = room.At + d * MathF.Min(reach * 0.5f, reach - 2.2f);
                        if ((p - room.At).Length < 1.2f) continue;
                        // (away from where the tunnels come in)
                        bool clear = true;
                        foreach (var t in cave.Tunnels)
                        {
                            if (t.From != room.Index && t.To != room.Index) continue;
                            foreach (var q in t.Path) if ((new P2(q.X, q.Z) - p).Length < 3.2f) { clear = false; break; }
                            if (!clear) break;
                        }
                        if (!clear) continue;
                        var s = new RuneStone { Rune = rune, At = p, Seed = seed, Look = StoneLook.Cave, Cave = cave.Index, Room = room.Index };
                        Shape(s);
                        s.Yaw = Facing(Toward(p, room.At));
                        if (!CaveRoom(cave, room, s)) continue;
                        float score = -MathF.Abs(room.Depth - 1.5f) - 0.002f * (cave.MouthFloor - c.Hf.LakeLevel) + 0.3f * MathF.Min(near, 600f) / 600f + 0.01f * (reach - (p - room.At).Length);
                        if (score > bestScore) { best = s; bestScore = score; }
                    }
                }
            }
            if (best != null)
            {
                var cave = c.Caves.Caves[best.Cave];
                best.Hint = cave.Outside;
            }
            return best;
        }

        /// <summary>Does the stone stand in the room: on the floor (and the place one stands), with a hand's room under
        /// the ceiling, not over a pit? Lowers it to fit under a low roof.</summary>
        static bool CaveRoom(Cave cave, CaveRoom room, RuneStone s)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var q in new[] { s.At, s.ToWorld(-s.Width, -s.Thick), s.ToWorld(s.Width, -s.Thick), s.ToWorld(-s.Width, s.Thick), s.ToWorld(s.Width, s.Thick), s.Stand, s.ToWorld(0f, -s.Thick - 1.5f) })
            {
                float f = cave.FloorAt(q.X, q.Z, room.Floor);
                if (float.IsNaN(f) || MathF.Abs(f - room.Floor) > 0.5f || cave.PitAt(q.X, q.Z, 1f) != null || !room.OnFloor(q.X, q.Z, 0.6f)) return false;
                lo = MathF.Min(lo, f); hi = MathF.Max(hi, f);
            }
            if (hi - lo > 0.4f) return false;
            s.Ground = cave.FloorAt(s.At.X, s.At.Z, room.Floor);
            // head room: the air over every corner of it, up to a little above its top
            float top = s.Height;
            for (float y = 1.2f; y <= s.Height + 0.5f; y += 0.25f)
            {
                bool open = true;
                foreach (var q in new[] { s.At, s.ToWorld(-s.Width * 0.8f, 0f), s.ToWorld(s.Width * 0.8f, 0f), s.ToWorld(0f, -s.Thick), s.ToWorld(0f, s.Thick) })
                    if (cave.Air(q.X, s.Ground + y, q.Z) > -0.25f) { open = false; break; }
                if (!open) { top = y - 0.5f; break; }
            }
            if (top < 2.3f) return false;
            s.Height = MathF.Min(s.Height, top);
            // and room for whoever traces it, standing
            for (float y = 0.3f; y <= 1.9f; y += 0.4f)
                if (cave.Air(s.Stand.X, s.Ground + y, s.Stand.Z) > -0.2f) return false;
            return true;
        }
    }
}
