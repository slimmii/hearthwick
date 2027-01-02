// Plots the player marks out on open ground: a rectangle of building tiles (1.5 m, on a grid lined up with the world's
// axes) that becomes a lot like the village's own. What a plot may not cover (water, roads, the railway, plazas, fields,
// set pieces, other lots, steep ground), which way it faces (its front toward the nearest road) and its flat pad: stamped
// into the heights from the generated ground and blended into the land around it, leaving roads, the railway, plazas,
// set pieces and the other lots as they are. A plot may lie on the seabed too, all of it deep enough for a house (AtSea,
// SeaProblem): only a mermaid marks one out there (Building/PlotController.cs). Engine-free, so the tests can check it.
using System;
using System.Collections.Generic;
using Hearthwick.SeaLife.Model;

namespace Hearthwick.World
{
    public static class Plots
    {
        /// <summary>A plot's sides, in tiles.</summary>
        public const int MinTiles = 6, MaxTiles = 24;
        /// <summary>The pad is level this far past the plot's edge and meets the old ground again at Blend.</summary>
        public const float Flat = 1.5f, Blend = 9f;
        /// <summary>How much the ground may rise across a plot (the pad levels it to the average).</summary>
        public const float MaxSpread = 2.5f;
        /// <summary>How far a plot keeps from a road's edge (the street lamps stand 1.1 m out), the other lots, a plaza's
        /// rim, a set piece's clearing and a river's bank.</summary>
        public const float RoadGap = 2.5f, LotGap = 2f, PlazaGap = 3f, SiteGap = 3f, RiverGap = 10f;
        /// <summary>And from a town's wall: nobody builds against its foot, and there is room for its stairs.</summary>
        public const float WallGap = 2.5f;
        static readonly float RailGap = Railway.BedHalfWidth + 7f;
        /// <summary>On the seabed: how deep the water is over all of a plot at least (a house of one floor and its roof stay
        /// under), and how much the bottom may rise across it.</summary>
        public const float SeaDepth = 6.5f, SeaSpread = 4.5f;
        const float T = WorldLayout.Tile;

        /// <summary>A plot over the world tiles (tx0, tz0)..(tx1, tz1) (inclusive, any order), its front turned `turns` quarter
        /// turns (WorldLayout.FrontDir). Tile (i, j) covers [i, i + 1] x [j, j + 1] times 1.5 m.</summary>
        public static LotSite Make(int tx0, int tz0, int tx1, int tz1, int turns)
        {
            if (tx1 < tx0) (tx0, tx1) = (tx1, tx0);
            if (tz1 < tz0) (tz0, tz1) = (tz1, tz0);
            int nx = tx1 - tx0 + 1, nz = tz1 - tz0 + 1;
            turns &= 3;
            bool even = (turns & 1) == 0;
            return new LotSite
            {
                Center = new P2((tx0 + tx1 + 1) * 0.5f * T, (tz0 + tz1 + 1) * 0.5f * T),
                Width = even ? nx : nz, Depth = even ? nz : nx, Turns = turns, Custom = true,
            };
        }

        /// <summary>The world tile under a point.</summary>
        public static (int X, int Z) TileAt(float x, float z) => ((int)MathF.Floor(x / T), (int)MathF.Floor(z / T));

        /// <summary>A lot's world rectangle.</summary>
        public static (float X0, float Z0, float X1, float Z1) Bounds(LotSite s)
        {
            var (ex, ez) = WorldLayout.LotExtent(s);
            return (s.Center.X - ex * 0.5f, s.Center.Z - ez * 0.5f, s.Center.X + ex * 0.5f, s.Center.Z + ez * 0.5f);
        }

        /// <summary>Does a plot lie on the seabed (its middle beyond the coast)? What is built there is built under water.</summary>
        public static bool AtSea(LotSite s) => s != null && s.Custom && WorldLayout.CoastDist(s.Center.X, s.Center.Z) < 0f;

        /// <summary>Is p on a player's plot, or in the way of a town's wall (grown by margin, at most 24 m)?</summary>
        public static bool Covers(P2 p, float margin)
        {
            foreach (var l in WorldLayout.LotsAt(p))
                if (l.Custom && WorldLayout.InLot(p, l, margin)) return true;
            return TownWall.All.Count > 0 && TownWall.Near(p, margin + 0.01f) <= margin;
        }

        /// <summary>The quarter turns that face a plot over a world rectangle toward the nearest road (looking up to 40 m out
        /// from each side), else toward `toward`.</summary>
        public static int FacingRoad(float x0, float z0, float x1, float z1, P2 toward)
        {
            var c = new P2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
            int best = -1;
            float bestD = float.MaxValue;
            for (int t = 0; t < 4; t++)
            {
                var dir = WorldLayout.FrontDir(t);
                bool ns = (t & 1) == 0;
                var side = c + dir * (ns ? (z1 - z0) * 0.5f : (x1 - x0) * 0.5f);
                float span = ns ? x1 - x0 : z1 - z0;
                for (float k = 0; k <= 40f && k < bestD; k += 1f)
                {
                    bool hit = false;
                    for (int f = -1; f <= 1 && !hit; f++)
                        hit = WorldLayout.RoadEdgeDist(side + dir * k + dir.Right * (span * 0.35f * f)) < 0.5f;
                    if (hit) { bestD = k; best = t; break; }
                }
            }
            if (best >= 0) return best;
            var to = (toward - c).Normalized;
            float dot = float.MinValue;
            for (int t = 0; t < 4; t++)
            {
                float d = WorldLayout.FrontDir(t).Dot(to);
                if (d > dot) { dot = d; best = t; }
            }
            return best;
        }

        /// <summary>Why a plot cannot go somewhere: an English template and what fills it in. English is what MCP answers and
        /// the tests read, Shown what the player reads (Loc).</summary>
        public readonly struct Reason
        {
            public readonly string Text;
            public readonly object[] Args;
            public Reason(string text, params object[] args) { Text = text; Args = args; }
            public string English => Args == null || Args.Length == 0 ? Text : string.Format(System.Globalization.CultureInfo.InvariantCulture, Text, Args);
            public string Shown => Args == null || Args.Length == 0 ? Loc.T(Text) : Loc.F(Text, Args);
            public override string ToString() => English;
        }

        /// <summary>Why a plot cannot go where it is (null: it can), in English, and the height its pad gets (the average ground).</summary>
        public static string Problem(LotSite s, Heightfield hf, out float pad) => Why(s, hf, out pad)?.English;

        /// <summary>Why a plot cannot go where it is (null: it can), and the height its pad gets (the average ground).</summary>
        public static Reason? Why(LotSite s, Heightfield hf, out float pad)
        {
            pad = 0;
            if (Math.Min(s.Width, s.Depth) < MinTiles) return new Reason(Loc.N("Too small: a plot is at least {0} × {0} tiles"), MinTiles);
            if (Math.Max(s.Width, s.Depth) > MaxTiles) return new Reason(Loc.N("Too big: a plot is at most {0} × {0} tiles"), MaxTiles);
            var (x0, z0, x1, z1) = Bounds(s);
            if (!WorldLayout.Inside(x0, z0, 100f) || !WorldLayout.Inside(x1, z1, 100f)) return new Reason(Loc.N("Too far out: the land ends here"));
            if (WorldLayout.Storm(x0, z0) > 0f || WorldLayout.Storm(x1, z0) > 0f || WorldLayout.Storm(x0, z1) > 0f || WorldLayout.Storm(x1, z1) > 0f)
                return new Reason(Loc.N("Too near the storm: the land ends here"));
            var wild = WildProblem(x0, z0, x1, z1, hf);
            if (wild != null) return wild;
            var (ex, ez) = WorldLayout.LotExtent(s);
            foreach (var o in WorldLayout.Lots)
            {
                if (o == s) continue;
                var (ox, oz) = WorldLayout.LotExtent(o);
                float gx = MathF.Abs(o.Center.X - s.Center.X) - (ex + ox) * 0.5f, gz = MathF.Abs(o.Center.Z - s.Center.Z) - (ez + oz) * 0.5f;
                if (o.Project != null && gx < LotGap && gz < LotGap) return new Reason(Loc.N("Too close to what is being built together here"));
                if (gx < 0 && gz < 0) return new Reason(Loc.N("That's {0}'s land"), o.Name);
                if (gx < LotGap && gz < LotGap) return new Reason(Loc.N("Too close to {0}"), o.Name);
            }
            foreach (var st in WorldLayout.Rail.Stations)
                if (WorldLayout.LotDist(st.PlatformCenter, s) < 32f) return new Reason(Loc.N("Too close to {0} Station"), st.Name);
            // every metre over the plot, its edges included: what is there and how high the ground is
            var cable = Hearthwick.CableCar.CableLine.Get(hf);
            var shack = Hearthwick.Shack.Model.ShackSpot.Get(hf);
            var traders = Hearthwick.Trade.Model.TraderSpots.Get(hf);
            var shops = Hearthwick.Friends.Model.Shops.Get(hf);
            var yard = Hearthwick.Carriages.Model.CarriageYard.Get(hf);
            var records = Hearthwick.Records.Model.RecordSpot.Get(hf);
            var range = Hearthwick.Archery.Model.ArcherySpot.Get(hf);
            var leap = Hearthwick.Soaring.Model.SoarSpot.Get(hf);
            bool sea = AtSea(s);
            if (sea && SeaLifeProblem(x0, z0, x1, z1, hf) is Reason life) return life;
            // the rune stones (Runestones/Model/RuneStones.cs), and the ground the pad would blend into round one
            foreach (var st in Hearthwick.Runestones.Model.RuneStones.Get(hf))
            {
                if (st.Cave >= 0) continue;
                var off = new P2(MathF.Max(0f, MathF.Max(x0 - st.At.X, st.At.X - x1)), MathF.Max(0f, MathF.Max(z0 - st.At.Z, st.At.Z - z1)));
                if (off.Length < Blend + Hearthwick.Runestones.Model.RuneStone.Clear) return new Reason(Loc.N("Too close to a rune stone"));
            }
            // (nor does a pad's blend reach into the dwarves' grounds)
            if (WorldLayout.Hold is DwarfHold hold && new P2(MathF.Max(0f, MathF.Max(x0 - hold.At.X, hold.At.X - x1)), MathF.Max(0f, MathF.Max(z0 - hold.At.Z, hold.At.Z - z1))).Length < DwarfHold.Grounds + Blend)
                return new Reason(Loc.N("Too close to {0}"), DwarfHold.Name);
            // (nor into the nereids')
            if (WorldLayout.Palace is NereidPalace palace && NearPalace(palace, x0, z0, x1, z1))
                return new Reason(Loc.N("Too close to {0}"), NereidPalace.Name);
            // (a wall round a town: its foot, and the ground a pad would blend into under it)
            if (TownWall.All.Count > 0)
                for (float x = x0; x <= x1 + 0.01f; x += T) for (float z = z0; z <= z1 + 0.01f; z += T)
                    if (TownWall.Near(new P2(x, z), WallGap) < WallGap) return new Reason(Loc.N("Too close to the town wall"));
            float lo = float.MaxValue, hi = float.MinValue, sum = 0;
            int nx = Math.Max(2, (int)MathF.Ceiling(x1 - x0) + 1), nz = Math.Max(2, (int)MathF.Ceiling(z1 - z0) + 1);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    var p = new P2(x0 + (x1 - x0) * i / (nx - 1), z0 + (z1 - z0) * j / (nz - 1));
                    var why = sea ? SeaProblem(p, hf) : PointProblem(p, hf);
                    if (why != null) return why;
                    if (cable != null && cable.Blocks(p, 8f)) return new Reason(Loc.N("Too close to the cable car"));
                    if (shack != null && (p - shack.At).Length < Hearthwick.Shack.Model.ShackSpot.Clear + 10f) return new Reason(Loc.N("Too close to the shack on the beach"));
                    foreach (var t in traders) if ((p - t.At).Length < Hearthwick.Trade.Model.TraderSpot.Clear) return new Reason(Loc.N("Too close to a trader's wagon"));
                    foreach (var t in shops) if ((p - t.At).Length < Hearthwick.Friends.Model.ShopSpot.Clear) return new Reason(Loc.N("Too close to a shop"));
                    if (yard?.Near(p, 6f) == true) return new Reason(Loc.N("Too close to the cartwright's yard"));
                    if (records?.Near(p, 6f) == true) return new Reason(Loc.N("Too close to the record keeper"));
                    if (leap?.Near(p, 9f) == true) return new Reason(Loc.N("Too close to Falka's platform"));
                    if (Hearthwick.Sledding.Model.SledRun.Blocks(p, 8f)) return new Reason(Loc.N("Too close to the sled run"));
                    if (range?.Near(p, 6f) == true) return new Reason(Loc.N("Too close to the archery range"));
                    float h = hf.Height(p.X, p.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); sum += h;
                }
            if (hi - lo > (sea ? SeaSpread : MaxSpread)) return new Reason(sea ? Loc.N("The seabed is too steep here") : Loc.N("The ground is too steep here"));
            pad = sum / (nx * nz);
            if (!sea) pad = MathF.Max(1.6f, pad);
            return null;
        }

        /// <summary>What a plot up in the mountains keeps off (null: nothing in the way): the caves (the pad's blend must not
        /// change the ground over a cave or at its mouth), the goats' ledges and the cairns on the summits. Ledges and shelves
        /// are fair ground otherwise; how steep it is decides the rest.</summary>
        /// <summary>Does a pad over this rectangle (its blend included) reach into the nereids' palace's grounds?</summary>
        static bool NearPalace(NereidPalace palace, float x0, float z0, float x1, float z1)
        {
            for (int i = 0; i <= 2; i++)
                for (int j = 0; j <= 2; j++)
                    if (palace.Near(x0 + (x1 - x0) * i * 0.5f, z0 + (z1 - z0) * j * 0.5f, Blend)) return true;
            return false;
        }

        static Reason? WildProblem(float x0, float z0, float x1, float z1, Heightfield hf)
        {
            float g = Blend + 3f;
            if (WorldLayout.Into(x0, z0) < -g && WorldLayout.Into(x1, z0) < -g && WorldLayout.Into(x0, z1) < -g && WorldLayout.Into(x1, z1) < -g) return null;
            float RectDist(P2 p) => new P2(MathF.Max(0f, MathF.Max(x0 - p.X, p.X - x1)), MathF.Max(0f, MathF.Max(z0 - p.Z, p.Z - z1))).Length;
            foreach (var c in Hearthwick.Caves.CaveLayout.Get(hf).Caves)
                if (x1 > c.MinX - g && x0 < c.MaxX + g && z1 > c.MinZ - g && z0 < c.MaxZ + g) return new Reason(Loc.N("Too close to the cave"));
            foreach (var h in Cliffs.Herds(hf))
                if (RectDist(h.At) < h.Radius + 4f) return new Reason(Loc.N("That's where the mountain goats live"));
            foreach (var pk in WorldLayout.Peaks)
                if (RectDist(pk.At) < Blend + 2f) return new Reason(Loc.N("Too close to the cairn on {0}"), pk.Name);
            return null;
        }

        /// <summary>What a plot on the seabed keeps off at a point: water too shallow for a house, the sunken places, the crystal's
        /// spot, and what stands in the water off the coast (the port's pier, the lighthouse).</summary>
        static Reason? SeaProblem(P2 p, Heightfield hf)
        {
            float w = hf.WaterAt(p.X, p.Z);
            if (float.IsNaN(w) || WorldLayout.CoastDist(p.X, p.Z) > -12f) return new Reason(Loc.N("Too close to the beach"));
            if (w - hf.Height(p.X, p.Z) < SeaDepth) return new Reason(Loc.N("The water is too shallow here: a roof would stick out"));
            if (SeaPlaces.Taken(hf, p.X, p.Z, 5f)) return new Reason(Loc.N("Too close to the sunken ruins"));
            if (Hearthwick.Diving.Model.CrystalSpot.Get(hf) is { } c && (c.At - p).Length < 12f) return new Reason(Loc.N("Something hums in the sand here: better leave it be"));
            if (WorldLayout.SiteAt(p, SiteGap) is SceneSite site) return new Reason(Loc.N("Too close to the {0}"), SiteName(site));
            return null;
        }

        /// <summary>Who lives where a plot on the seabed would go: the sea horses and the octopuses at home (those that
        /// swim about find their way over a house: SeaCreaturesFeature.Over).</summary>
        static Reason? SeaLifeProblem(float x0, float z0, float x1, float z1, Heightfield hf)
        {
            float Off(float x, float z) => new P2(MathF.Max(0f, MathF.Max(x0 - x, x - x1)), MathF.Max(0f, MathF.Max(z0 - z, z - z1))).Length;
            foreach (var h in SeaRoutes.Get(hf).Homes)
            {
                if (h.Kind == SeaCreature.Seahorse && Off(h.X, h.Z) < 3f) return new Reason(Loc.N("That's where the sea horses live"));
                if (h.Kind == SeaCreature.Octopus && Off(h.X, h.Z) < 4f) return new Reason(Loc.N("That's where an octopus lives"));
            }
            return null;
        }

        static Reason? PointProblem(P2 p, Heightfield hf)
        {
            if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) return new Reason(Loc.N("That's in the water"));
            if (WorldLayout.RiverEdgeDist(p) < RiverGap)
            {
                WorldLayout.RiverDist(p, out var river, out _);
                return river?.Name is string rn ? new Reason(Loc.N("Too close to {0}"), rn) : new Reason(Loc.N("Too close to the river"));
            }
            if ((p - WorldLayout.LakeCenter).Length < WorldLayout.LakeRadius * 1.25f + 12f) return new Reason(Loc.N("Too close to {0}"), "Mirror Lake");
            foreach (var r in WorldLayout.Rivers)
                if (r.SpringRadius > 0 && (p - r.Spring).Length < r.SpringRadius + 14f) return new Reason(Loc.N("Too close to the pond"));
            if (WorldLayout.CoastDist(p.X, p.Z) < 30f) return new Reason(Loc.N("Too close to the sea"));
            float rd = WorldLayout.RoadEdgeDist(p, out var road);
            if (road != null && rd < RoadGap) return rd < 0 ? new Reason(Loc.N("That's right on {0}"), road.Name) : new Reason(Loc.N("Too close to {0}"), road.Name);
            if (WorldLayout.RailDist(p) < RailGap) return new Reason(Loc.N("Too close to the railway"));
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            if (pd < PlazaGap) return new Reason(pd < 0 ? Loc.N("That's the town square") : Loc.N("Too close to the town square"));
            if (WorldLayout.FieldAt(p, 1.5f) != null) return new Reason(Loc.N("That's farmland"));
            var site = WorldLayout.SiteAt(p, SiteGap);
            if (site != null)
            {
                string full = "Too close to the " + SiteName(site);
                return Array.IndexOf(SiteReasons, full) >= 0 ? new Reason(full) : new Reason(Loc.N("Too close to the {0}"), SiteName(site));
            }
            return null;
        }

        /// <summary>The set pieces a plot keeps off, as the player reads them (SiteName gives the English).</summary>
        static readonly string[] SiteReasons =
        {
            Loc.N("Too close to the windmill"), Loc.N("Too close to the pasture"), Loc.N("Too close to the shepherd hut"),
            Loc.N("Too close to the cow pasture"), Loc.N("Too close to the camp"), Loc.N("Too close to the picnic"),
            Loc.N("Too close to the dock"), Loc.N("Too close to the duck pond"), Loc.N("Too close to the barn"),
            Loc.N("Too close to the harbour"), Loc.N("Too close to the lighthouse"), Loc.N("Too close to the pig pen"),
        };

        static string SiteName(SceneSite s)
        {
            var n = s.Kind ?? s.Id;
            int cut = n.LastIndexOf('_');
            if (cut > 0 && s.Kind == null && int.TryParse(n[(cut + 1)..], out _)) n = n[..cut];
            return n.Replace('_', ' ');
        }

        /// <summary>How much of a plot's pad the ground at p takes: all of it on and just around the plot, fading out to
        /// Blend metres, and none on a road, the railway, a plaza, a set piece or another lot (the plot keeps its distance
        /// from those, so the fade never reaches into the plot itself).</summary>
        public static float Weight(P2 p, LotSite s)
        {
            float d = WorldLayout.LotDist(p, s);
            if (d >= Blend) return 0f;
            if (d <= 0f) return 1f;
            float w = Noise.Smooth(Blend, Flat, d);
            float re = WorldLayout.RoadEdgeDist(p);
            if (re < RoadGap) w *= Noise.Smooth(1.3f, RoadGap, re);
            float rail = WorldLayout.RailDist(p);
            if (rail < RailGap) w *= Noise.Smooth(Railway.BedHalfWidth + 1.5f, RailGap, rail);
            float pd = WorldLayout.PlazaEdgeDist(p, out _);
            if (pd < PlazaGap) w *= Noise.Smooth(0.5f, PlazaGap, pd);
            var site = WorldLayout.SiteAt(p, SiteGap);
            if (site != null) w *= Noise.Smooth(site.Radius + 0.5f, site.Radius + SiteGap, (p - site.Center).Length);
            if (TownWall.All.Count > 0 && TownWall.Near(p, WallGap) is var wd && wd < WallGap) w *= Noise.Smooth(0.5f, WallGap, wd);
            foreach (var o in WorldLayout.LotsAt(p))
            {
                if (o == s) continue;
                float od = WorldLayout.LotDist(p, o);
                if (od < LotGap) w *= Noise.Smooth(0.3f, LotGap, od);
            }
            return w;
        }

        /// <summary>The heightfield samples a plot's pad can change (its rectangle grown by Blend), inclusive.</summary>
        public static (int X0, int Z0, int X1, int Z1) SampleRange(Heightfield hf, LotSite s)
        {
            var (x0, z0, x1, z1) = Bounds(s);
            float g = Blend + WorldLayout.Cell;
            return (hf.SampleX(x0 - g), hf.SampleZ(z0 - g), Math.Min(hf.NX - 1, hf.SampleX(x1 + g) + 1), Math.Min(hf.NZ - 1, hf.SampleZ(z1 + g) + 1));
        }

        /// <summary>Stamps the pads of `plots` (heights in hf.LotHeight) over a range of samples, starting each sample from
        /// the generated ground (kept in hf.Pristine the first time it changes), so a removed plot leaves the land as it was.</summary>
        public static void Stamp(Heightfield hf, IReadOnlyList<LotSite> plots, (int X0, int Z0, int X1, int Z1) range)
        {
            var near = new List<(LotSite S, float Pad)>();
            float rx0 = Heightfield.WorldX(range.X0), rz0 = Heightfield.WorldZ(range.Z0), rx1 = Heightfield.WorldX(range.X1), rz1 = Heightfield.WorldZ(range.Z1);
            foreach (var s in plots)
            {
                var (a0, b0, a1, b1) = Bounds(s);
                if (a1 + Blend < rx0 || a0 - Blend > rx1 || b1 + Blend < rz0 || b0 - Blend > rz1) continue;
                near.Add((s, hf.LotHeight[s.Id]));
            }
            int n = hf.NX;
            for (int iz = range.Z0; iz <= range.Z1; iz++)
                for (int ix = range.X0; ix <= range.X1; ix++)
                {
                    int i = iz * n + ix;
                    if (!hf.Pristine.TryGetValue(i, out float h))
                    {
                        if (near.Count == 0) continue;
                        hf.Pristine[i] = h = hf.H[i];
                    }
                    var p = new P2(Heightfield.WorldX(ix), Heightfield.WorldZ(iz));
                    foreach (var (s, pad) in near)
                    {
                        float w = Weight(p, s);
                        if (w > 0f) h += (pad - h) * w;
                    }
                    hf.H[i] = h;
                }
        }
    }

    /// <summary>The ground changed over a range of samples (a plot's pad came or went): what the features that put things
    /// on the ground need to set them right (Events.GroundChanged). Made before the change, it remembers the old heights.</summary>
    public sealed class GroundChange
    {
        public readonly Heightfield HF;
        public readonly int IX0, IZ0, IX1, IZ1;
        public readonly float X0, Z0, X1, Z1;
        readonly float[] old;
        readonly int w;

        public GroundChange(Heightfield hf, (int X0, int Z0, int X1, int Z1) r)
        {
            HF = hf;
            (IX0, IZ0, IX1, IZ1) = r;
            X0 = Heightfield.WorldX(IX0); Z0 = Heightfield.WorldZ(IZ0); X1 = Heightfield.WorldX(IX1); Z1 = Heightfield.WorldZ(IZ1);
            w = IX1 - IX0 + 1;
            old = new float[w * (IZ1 - IZ0 + 1)];
            for (int iz = IZ0; iz <= IZ1; iz++)
                Array.Copy(hf.H, iz * hf.NX + IX0, old, (iz - IZ0) * w, w);
        }

        public bool Overlaps(float minX, float minZ, float maxX, float maxZ) => maxX >= X0 && minX <= X1 && maxZ >= Z0 && minZ <= Z1;
        public bool Contains(float x, float z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;

        float Old(int ix, int iz) => old[(Math.Clamp(iz, IZ0, IZ1) - IZ0) * w + Math.Clamp(ix, IX0, IX1) - IX0];

        /// <summary>The ground height at a point before the change (the same triangles as Heightfield.Height).</summary>
        public float OldHeight(float x, float z)
        {
            if (!Contains(x, z)) return HF.Height(x, z);
            float fx = (x + WorldLayout.HalfSize) / WorldLayout.Cell, fz = (z - WorldLayout.MinZ) / WorldLayout.Cell;
            int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
            float tx = fx - ix, tz = fz - iz;
            float h00 = Old(ix, iz), h10 = Old(ix + 1, iz), h01 = Old(ix, iz + 1), h11 = Old(ix + 1, iz + 1);
            if (tx >= tz) return h00 + (h10 - h00) * tx + (h11 - h10) * tz;
            return h00 + (h11 - h01) * tx + (h01 - h00) * tz;
        }

        /// <summary>How far the ground at a point moved up (negative: down).</summary>
        public float Delta(float x, float z) => Contains(x, z) ? HF.Height(x, z) - OldHeight(x, z) : 0f;

        /// <summary>Should whatever stands at a point go (it is on a plot, grown by margin)?</summary>
        public bool Cleared(float x, float z, float margin) => Plots.Covers(new P2(x, z), margin);
    }
}
