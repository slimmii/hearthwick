// What a roof is covered with, tile by tile (sketched in tools/blender_sketch/houselook.py): courses of clay tiles, slates,
// shingles or straw laid from the eave up, each tile a shade of its own and mossy in patches, over the roof's own sheet
// (BuildingMesher.Pudgy.cs, .Arcs.cs); half round tiles along ridges and hips, a saddle of straw held by hazel rods on a
// thatched one; carved bargeboards with a turned finial on a gable, rafters' ends under the eaves, dormers, a weathercock.
// All of it is left out where shapes are plain (GraphicsPreset.PlainShapes): there the sheet has the pattern of its tiles.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        /// <summary>Houses dressed in full: tiles, stones, bricks, leaves one by one.</summary>
        internal static readonly bool Rich = !World.GraphicsFeature.Started.PlainShapes;

        /// <summary>A roof covering: how wide a tile is, how much of its length shows, how thick its lower edge is (metres), how unruly
        /// they lie, what they are made of.</summary>
        readonly record struct TileKind(float W, float H, float Lip, float Wild, Finish Of);
        static readonly Dictionary<string, TileKind> TileKinds = new()
        {
            ["rooftiles"] = new(0.36f, 0.36f, 0.055f, 0.5f, Finish.Clay), ["slate"] = new(0.42f, 0.34f, 0.035f, 0.8f, Finish.Stone),
            ["shingles"] = new(0.3f, 0.42f, 0.045f, 1.3f, Finish.Wood), ["thatch"] = new(0.24f, 1.25f, 0.11f, 1.6f, Finish.Straw),
        };
        /// <summary>Is this covering laid tile by tile (shells have their own: Scallops)?</summary>
        internal static bool Tiled(string mat) => Rich && TileKinds.ContainsKey(mat);

        internal static readonly Color MossC = Palette.Hex("#7d9a46"), MossDark = Palette.Hex("#5c7a3c"), MossLight = Palette.Hex("#a3b758");
        static readonly Color ClayPale = Palette.Hex("#e8b06a"), ShinglePale = Palette.Hex("#c9b48c"), SlatePale = Palette.Hex("#8fa3b8"), StrawPale = Palette.Hex("#f0d890");

        internal static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A smooth value noise, 0..1, one hill to a unit or so.</summary>
        internal static float Patch(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z), k = unchecked(seed * 7919) & 0xffff;
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(H(ix + k, iz), H(ix + 1 + k, iz), fx), Mathf.Lerp(H(ix + k, iz + 1), H(ix + 1 + k, iz + 1), fx), fz);
        }

        /// <summary>A tile's own shade: a little lighter or darker than its neighbours, a few bleached, a few burnt; mossy ones in
        /// patches, more of them low on the roof.</summary>
        static Color TileColour(string mat, Color col, int seed, int k, float t, Vector3 p, bool moss)
        {
            float h1 = H(seed, k), h2 = H(seed + 1, k), h3 = H(seed + 2, k);
            var c = Tone(col, (h1 - 0.5f) * (mat == "thatch" ? 0.16f : 0.26f));
            c = c.Lerp(mat switch { "rooftiles" => ClayPale, "shingles" => ShinglePale, "slate" => SlatePale, _ => StrawPale }, 0.2f * h2);
            if (h3 < 0.07f) c = c.Darkened(0.22f);
            if (moss && Patch(p.X / 1.7f + p.Y, p.Z / 1.7f - p.Y, seed + 5) > 0.64f + 0.3f * t) c = c.Lerp(h2 < 0.5f ? MossDark : MossC, 0.3f + 0.4f * h1);
            return c.Darkened(0.1f * (1f - t));
        }

        /// <summary>A slope laid in courses from the eave up. at(u, t): its underside (t 0 at the eave .. 1 at the top), normal(u) its
        /// normal there, lift(t) how far its surface lies over at; upTo: no tiles past this t (what lies under snow); size: of the tiles (small roofs).</summary>
        internal static void Tiles(MeshBuilder b, Func<float, float, Vector3> at, Func<float, Vector3> normal, Func<float, float> lift, string mat, Color col, int seed, bool moss = true, float upTo = 1f, float size = 1f)
        {
            var kind = TileKinds[mat];
            if (size != 1f) kind = kind with { W = kind.W * size, H = kind.H * size, Lip = kind.Lip * size };
            UseToon(b);
            using var _ = b.Of(kind.Of);
            bool straw = mat == "thatch";
            float slope = at(0.5f, 0f).DistanceTo(at(0.5f, 1f));
            int rows = Math.Max(1, Mathf.RoundToInt(slope / kind.H));
            float over = 0.07f * size / slope;
            var cuts = new List<float>();
            Span<Vector2> shape = stackalloc Vector2[4];
            Span<Vector3> top = stackalloc Vector3[6], rim = stackalloc Vector3[4];
            Span<Vector2> uv = stackalloc Vector2[6];
            for (int r = 0; r < rows; r++)
            {
                float t0 = r / (float)rows, t1 = (r + 1f) / rows;
                if (t0 > upTo) break;
                // the joints of this course, every other one half a tile over; shingles and straw of all widths
                float wide = 0f;
                var was = at(0f, t0);
                for (int i = 1; i <= 4; i++) { var q = at(i * 0.25f, t0); wide += was.DistanceTo(q); was = q; }
                int cnt = Math.Max(1, Mathf.RoundToInt(wide / kind.W));
                cuts.Clear();
                cuts.Add(0f);
                for (int i = (r & 1) == 0 ? 1 : 0; i < cnt; i++)
                {
                    float x = (i + ((r & 1) == 0 ? 0f : 0.5f) + (mat == "rooftiles" ? 0f : (H(seed + r * 13, i) - 0.5f) * 0.45f * kind.Wild)) / cnt;
                    if (x > cuts[^1] + 0.25f / cnt && x < 1f - 0.25f / cnt) cuts.Add(x);
                }
                cuts.Add(1f);
                bool eave = straw && r == 0;
                float low = t0 - over * (eave ? 1.6f : 1f);
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    float u0 = cuts[i], u1 = cuts[i + 1];
                    int k = r * 97 + i;
                    float J(int q) => (H(seed + 7, k * 5 + q) - 0.5f) * kind.Wild;
                    float l0 = lift(Mathf.Max(0f, t0)) + kind.Lip * (1f + 0.35f * J(0)) + (eave ? 0.05f : 0f), l1 = lift(t1) + 0.012f;
                    var n = normal((u0 + u1) * 0.5f);
                    Vector3 P(float x, float y) => at(u0 + (u1 - u0) * x, low + (t1 - low) * y) + n * (l0 + (l1 - l0) * y);
                    var c = TileColour(mat, col, seed, k, t0, P(0.5f, 0f), moss);
                    int m;
                    switch (mat)
                    {
                        case "rooftiles": shape[0] = new(0.985f, 0.34f); shape[1] = new(0.74f, 0.07f); shape[2] = new(0.26f, 0.07f); shape[3] = new(0.015f, 0.34f); m = 4; break;
                        case "slate": shape[0] = new(0.985f, 0.12f + 0.06f * J(1)); shape[1] = new(0.9f, 0.02f); shape[2] = new(0.12f, 0.02f + 0.05f * J(2)); shape[3] = new(0.015f, 0.14f); m = 4; break;
                        case "shingles": shape[0] = new(0.97f, 0.05f + 0.1f * Mathf.Abs(J(1))); shape[1] = new(0.03f, 0.05f + 0.1f * Mathf.Abs(J(2))); m = 2; break;
                        default: shape[0] = new(1f, 0.07f + 0.05f * J(1)); shape[1] = new(0.55f + 0.2f * J(2), 0f); shape[2] = new(0f, 0.07f + 0.05f * J(3)); m = 3; break;
                    }
                    top[0] = P(0f, 1f); top[1] = P(1f, 1f);
                    float tw = (u1 - u0) * wide, th = (t1 - low) * slope, off = H(seed, k) * 5f;
                    uv[0] = new(off, th); uv[1] = new(off + tw, th);
                    for (int q = 0; q < m; q++) { rim[q] = top[2 + q] = P(shape[q].X, shape[q].Y); uv[2 + q] = new(off + shape[q].X * tw, shape[q].Y * th); }
                    b.Fan(c, n, top[..(m + 2)], uv[..(m + 2)]);
                    // its lower edge, down to the course below
                    var d = c.Darkened(0.3f);
                    var drop = n * (kind.Lip * 1.15f + (eave ? 0.12f : 0f));
                    var down = P(0.5f, 0f) - P(0.5f, 1f);
                    for (int q = 0; q + 1 < m; q++) b.Fan(d, down, [rim[q], rim[q + 1], rim[q + 1] - drop, rim[q] - drop]);
                }
            }
        }

        // ------------------------------------------------------------------ ridges

        /// <summary>Half round tiles laid along a ridge or a hip (path), each over the next; up: away from the roof.</summary>
        internal static void RidgeCaps(MeshBuilder b, IReadOnlyList<Vector3> path, Vector3 up, Color col, int seed, float r = 0.2f, Finish of = Finish.Clay)
        {
            using var _ = b.Of(of);
            const int m = 5;
            Span<Vector3> A = stackalloc Vector3[m + 1], E = stackalloc Vector3[m + 1];
            float whole = 0f;
            for (int i = 0; i + 1 < path.Count; i++) whole += path[i].DistanceTo(path[i + 1]);
            int cnt = Math.Max(1, Mathf.RoundToInt(whole / 0.46f));
            Vector3 At(float s)
            {
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    float l = path[i].DistanceTo(path[i + 1]);
                    if (s <= l || i + 2 == path.Count) return path[i] + (path[i + 1] - path[i]) * (s / l);
                    s -= l;
                }
                return path[^1];
            }
            for (int i = 0; i < cnt; i++)
            {
                Vector3 a = At(whole * i / cnt - 0.03f), e = At(whole * (i + 1) / cnt + 0.05f), d = (e - a).Normalized(), sd = d.Cross(up).Normalized(), u = sd.Cross(d);
                var c = Tone(col, (H(seed, i) - 0.5f) * 0.22f);
                for (int j = 0; j <= m; j++)
                {
                    float t = -0.18f + (Mathf.Pi + 0.36f) * j / m;
                    var q = sd * Mathf.Cos(t) + u * Mathf.Sin(t);
                    A[j] = a + q * (r * 1.12f); E[j] = e + q * (r * 0.94f);
                }
                for (int j = 0; j < m; j++) b.Fan(Tone(c, 0.06f * (2 - Math.Abs(j - 2))), (A[j] + E[j + 1]) * 0.5f - (a + e) * 0.5f, [A[j], A[j + 1], E[j + 1], E[j]]);
                // (the mortar they lie in, down to the tiles: from low down one would look through under them)
                foreach (int j in new[] { 0, m }) { var o = sd * (j == 0 ? 1f : -1f); b.Fan(c.Darkened(0.3f), o, [A[j], E[j], E[j] - u * (r * 0.9f) - o * r * 0.2f, A[j] - u * (r * 0.9f) - o * r * 0.2f]); }
                if (i == 0) b.Fan(c.Darkened(0.25f), -d, A);
                else for (int j = 0; j < m; j++) b.Fan(c.Darkened(0.25f), -d, [A[j], A[j + 1], a + (A[j + 1] - a) * 0.75f, a + (A[j] - a) * 0.75f]);
                if (i == cnt - 1) b.Fan(c.Darkened(0.25f), d, E);
            }
        }

        /// <summary>The saddle on a thatched ridge from r0 to r1: a thick block of straw cut in points down both slopes (sides: how a
        /// slope goes down, per metre across), held by hazel rods.</summary>
        internal static void StrawRidge(MeshBuilder b, Vector3 r0, Vector3 r1, float across, float drop, Color col, int seed)
        {
            float ln = r0.DistanceTo(r1);
            var d = (r1 - r0) / ln;
            var level = Vector3.Up.Cross(d).Normalized();
            int cnt = Math.Max(2, Mathf.RoundToInt(ln / 0.42f));
            var rod = Palette.Hex("#8a6238");
            var crest = Vector3.Up * 0.52f;
            foreach (int sd in new[] { -1, 1 })
            {
                var dn = (level * (sd * across) + Vector3.Down * drop).Normalized();
                var n = (level * (sd * drop) + Vector3.Up * across).Normalized();
                var off = n * (RoofTh + Bump(0.92f) + 0.1f);
                using (b.Of(Finish.Straw))
                    for (int i = 0; i < cnt; i++)
                    {
                        Vector3 a = r0 + d * (ln * i / cnt), e = r0 + d * (ln * (i + 1) / cnt), mid = (a + e) * 0.5f;
                        var c = Tone(col.Lightened(0.08f), (H(seed, i * 2 + sd) - 0.5f) * 0.12f);
                        Vector3 A = a + dn * 0.5f + off, E = e + dn * 0.5f + off, M = mid + dn * 0.78f + off;
                        b.Fan(c, n, [a + crest, e + crest, E, M, A], [new(0f, 1f), new(0.42f, 1f), new(0.42f, 0.4f), new(0.21f, 0f), new(0f, 0.4f)]);
                        b.Fan(c.Darkened(0.28f), dn, [A, M, M - n * 0.1f, A - n * 0.1f]);
                        b.Fan(c.Darkened(0.28f), dn, [M, E, E - n * 0.1f, M - n * 0.1f]);
                    }
                foreach (float y in new[] { 0.16f, 0.42f }) b.Limb(r0 + dn * y + off + n * 0.02f, r1 + dn * y + off + n * 0.02f, 0.022f, 0.022f, rod, 4);
                for (int i = 0; i < cnt; i++)
                {
                    Vector3 a = r0 + d * (ln * i / cnt), e = r0 + d * (ln * (i + 1) / cnt);
                    if ((i & 1) == 1) (a, e) = (e, a);
                    b.Limb(a + dn * 0.16f + off + n * 0.025f, e + dn * 0.42f + off + n * 0.025f, 0.018f, 0.018f, rod, 4);
                }
            }
            // its two ends
            foreach (int end in new[] { -1, 1 })
            {
                var p = end < 0 ? r0 : r1;
                Vector3 D(int s) => (level * (s * across) + Vector3.Down * drop).Normalized() * 0.5f + (level * (s * drop) + Vector3.Up * across).Normalized() * (RoofTh + Bump(0.92f) + 0.1f);
                using (b.Of(Finish.Straw)) b.Fan(col.Darkened(0.12f), d * end, [p + crest, p + D(1), p + D(1) - Vector3.Up * 0.3f, p + D(-1) - Vector3.Up * 0.3f, p + D(-1)]);
            }
        }

        // ------------------------------------------------------------------ edges

        /// <summary>A gable's edge from the eave (e) up to the ridge (r): the roof's own end, and over it a board that follows its puff,
        /// its lower edge carved in scallops. n: the slope's normal, way: away from the house.</summary>
        internal static void Barge(MeshBuilder b, Vector3 e, Vector3 r, Vector3 n, Vector3 way, Color col, Color trim, int nt)
        {
            Vector3 P(float t, float y, float o) => e.Lerp(r, t) + n * y + way * o;
            const float lo = -0.13f, hi = 0.17f, o1 = 0.1f;
            for (int i = 0; i < nt; i++)
            {
                float t0 = i / (float)nt, t1 = (i + 1f) / nt;
                b.Fan(col.Darkened(0.3f), way, [P(t0, 0.05f, 0.02f), P(t1, 0.05f, 0.02f), P(t1, RoofTh + Bump(t1) + 0.05f, 0.02f), P(t0, RoofTh + Bump(t0) + 0.05f, 0.02f)]);
            }
            using var _ = b.Of(Finish.Wood);
            float ln = e.DistanceTo(r);
            Vector2[] along = { new(0f, 0f), new(0f, ln), new(0.3f, ln), new(0.3f, 0f) };
            b.Fan(trim, way, [P(0, lo, o1), P(1, lo, o1), P(1, hi, o1), P(0, hi, o1)], along);
            b.Fan(trim.Lightened(0.12f), n, [P(0, hi, 0f), P(1, hi, 0f), P(1, hi, o1), P(0, hi, o1)], along);
            b.Fan(trim.Darkened(0.25f), -n, [P(0, lo, -0.02f), P(1, lo, -0.02f), P(1, lo, o1), P(0, lo, o1)], along);
            // (a hair before the eave's board, which runs in behind it)
            var q = (e - r) * (0.005f / ln);
            b.Fan(trim, e - r, [P(0, lo, -0.02f) + q, P(0, lo, o1) + q, P(0, hi, o1) + q, P(0, hi, -0.02f) + q]);
            int cnt = Mathf.RoundToInt(ln / 0.27f);
            var c = trim.Darkened(0.08f);
            for (int i = 0; i < cnt; i++)
            {
                float t = (i + 0.5f) / cnt, w = 0.46f / cnt;
                foreach (int s in new[] { 1, -1 })
                    b.Fan(c, way * s, [P(t - w, -0.12f, 0.085f), P(t + w, -0.12f, 0.085f), P(t + w * 0.72f, -0.21f, 0.085f), P(t, -0.25f, 0.085f), P(t - w * 0.72f, -0.21f, 0.085f)]);
            }
        }

        /// <summary>A turned post where two bargeboards meet: a ball and a spike over it, a drop under it.</summary>
        internal static void Finial(MeshBuilder b, Vector3 p, Color col)
        {
            using var _ = b.Of(Finish.Wood);
            b.Turned(p, new Vector2[] { new(0f, -0.62f), new(0.07f, -0.52f), new(0.045f, -0.42f), new(0.085f, -0.3f), new(0.085f, 0.42f), new(0.05f, 0.5f), new(0.11f, 0.62f), new(0.075f, 0.74f), new(0f, 0.92f) }, col, 6, 0.5f, 3);
        }

        /// <summary>The eave of a slope: the board that closes it, and the rafters' ends under it, out from the walls (at t = wall).</summary>
        internal static void Eave(MeshBuilder b, Func<float, float, Vector3> at, Vector3 n, float wall, Color board, int seed)
        {
            Vector3 a = at(0f, 0f), e = at(1f, 0f), up = n * (RoofTh + 0.02f), way = at(0.5f, 0f) - at(0.5f, 0.2f);
            float ln = a.DistanceTo(e);
            b.Fan(board, way, [a - n * 0.03f, e - n * 0.03f, e + up, a + up], [new(0f, 0f), new(0f, ln), new(0.34f, ln), new(0.34f, 0f)]);
            int cnt = Math.Max(2, Mathf.RoundToInt(ln / 0.62f));
            float was = b.Bevel;
            b.Bevel = 0f;
            for (int i = 0; i < cnt; i++)
            {
                float u = (i + 0.5f) / cnt;
                b.Beam(at(u, 0.015f) - n * 0.07f, at(u, wall) - n * 0.07f, 0.108f, 0.14f, Tone(Palette.Wood, (H(seed, i) - 0.5f) * 0.12f));
            }
            b.Bevel = was;
        }

        // ------------------------------------------------------------------ what stands on it

        /// <summary>A cushion of moss on a face that looks along n.</summary>
        internal static void MossTuft(MeshBuilder b, Vector3 p, Vector3 n, float r, int seed)
        {
            var axis = Vector3.Up.Cross(n);
            var turn = axis.LengthSquared() > 1e-10f ? new Basis(axis.Normalized(), Mathf.Acos(Mathf.Clamp(n.Y, -1f, 1f))) : Basis.Identity;
            using (b.PushXf(new Transform3D(turn, p)))
            {
                var c = H(seed, 5) < 0.45f ? MossC : MossDark;
                b.Lump(Vector3.Zero, new Vector3(r * 1.1f, r * 0.5f, r * 0.9f), c, seed, 1, 0.2f, 0.75f, buried: q => q.Y < 0f);
                b.Lump(new Vector3(r * 0.8f, 0f, r * (H(seed, 6) - 0.5f)), new Vector3(r * 0.55f, r * 0.34f, r * 0.5f), c.Darkened(0.1f), seed + 1, 0, 0.2f, 0.75f, buried: q => q.Y < 0f);
            }
        }

        /// <summary>A window with a little roof of its own, standing out of a slope: p the middle of its foot on the slope's surface, way
        /// the way it looks (level).</summary>
        internal static void Dormer(MeshBuilder b, Vector3 p, Vector3 way, Color roof, string mat, Color wall, int seed, bool snow)
        {
            const float w = 1.15f, h = 0.95f, hw = w * 0.5f, rise = 0.46f;
            var u = Vector3.Up.Cross(way).Normalized();
            float back = -(h + 0.62f) / RoofPitch - 0.35f;
            Vector3 Q(float x, float y, float o) => p + u * x + Vector3.Up * y + way * o;
            UseToon(b);
            b.Fan(wall, way, [Q(-hw, -0.2f, 0), Q(hw, -0.2f, 0), Q(hw, h, 0), Q(0, h + rise - 0.06f, 0), Q(-hw, h, 0)]);
            foreach (int sd in new[] { -1, 1 })
            {
                b.Fan(wall.Darkened(0.08f), u * sd, [Q(sd * hw, -0.2f, 0), Q(sd * hw, h, 0), Q(sd * hw, h, back), Q(sd * hw, -0.2f, back * 0.1f)]);
                b.Beam(Q(sd * (hw - 0.05f), -0.15f, 0.03f), Q(sd * (hw - 0.05f), h, 0.03f), 0.13f, 0.08f, Beam);
                b.Beam(Q(sd * 0.33f, 0.1f, 0.04f), Q(sd * 0.33f, 0.88f, 0.04f), 0.07f, 0.07f, Made.Frame);
            }
            b.Slab(Q(0, h - 0.02f, 0.034f), u, way, new Vector3(w + 0.04f, 0.13f, 0.076f), Beam);
            b.Slab(Q(0, 0.06f, 0.065f), u, way, new Vector3(w + 0.12f, 0.1f, 0.13f), Made.Frame);
            b.Slab(Q(0, 0.86f, 0.04f), u, way, new Vector3(0.72f, 0.07f, 0.08f), Made.Frame);
            b.Use(Mat.NightGlow);
            using (b.Of(Finish.Glass)) b.Fan(WindowLight(seed), way, [Q(-0.31f, 0.14f, 0.012f), Q(0.31f, 0.14f, 0.012f), Q(0.31f, 0.84f, 0.012f), Q(-0.31f, 0.84f, 0.012f)]);
            UseToon(b);
            Panes(b, Q(0, 0.14f, 0f), u, way, 0.62f, 0.7f, 0.016f, seed, true);
            var trim = Tiled(mat) ? mat : "rooftiles";
            if (trim == "thatch") trim = "shingles";
            var tile = snow ? RoofSnow : mat == "thatch" ? Palette.Wood : roof;
            foreach (int sd in new[] { -1, 1 })
            {
                Vector3 e0 = Q(sd * (hw + 0.2f), h - 0.16f, 0.24f), e1 = Q(sd * (hw + 0.2f), h - 0.16f, back), r0 = Q(0, h + rise, 0.24f), r1 = Q(0, h + rise, back);
                SmallSlope(b, e0, e1, r0, r1, tile, trim, seed + sd * 3, !snow);
                b.Beam(e0 + way * 0.02f, r0 + way * 0.02f, 0.05f, 0.14f, Beam);
            }
            RidgeCaps(b, new[] { Q(0, h + rise + 0.05f, 0.28f), Q(0, h + rise + 0.05f, back) }, Vector3.Up, tile.Darkened(0.1f), seed, 0.12f);
        }

        /// <summary>A little tiled slope (a dormer's, a hood's): the eave from e0 to e1, the ridge from r0 to r1.</summary>
        internal static void SmallSlope(MeshBuilder b, Vector3 e0, Vector3 e1, Vector3 r0, Vector3 r1, Color col, string mat, int seed, bool moss)
        {
            var n = (e1 - e0).Cross(r0 - e0).Normalized();
            if (n.Y < 0f) n = -n;
            const float th = 0.05f;
            b.Fan(Palette.Wood.Darkened(0.2f), -n, [e0, e1, r1, r0]);
            b.Fan(col.Darkened(0.3f), n, [e0 + n * th, e1 + n * th, r1 + n * th, r0 + n * th]);
            Tiles(b, (a, t) => e0.Lerp(e1, a).Lerp(r0.Lerp(r1, a), t), _ => n, _ => th, mat, col, seed, moss);
        }

        /// <summary>A gilded cock over an arrow, on a pole at p.</summary>
        internal static void Weathercock(MeshBuilder b, Vector3 p, Vector3 along)
        {
            Color iron = Palette.Hex("#3e4049"), gold = Palette.Gold, comb = Palette.Hex("#d9553f");
            using var _ = b.Of(Finish.Metal);
            b.Limb(p, p + Vector3.Up * 1f, 0.022f, 0.016f, iron, 5);
            b.Lump(p + Vector3.Up * 0.42f, 0.06f, gold, 3, 0, 0f);
            const float y = 0.62f;
            b.Limb(p + along * -0.42f + Vector3.Up * y, p + along * 0.36f + Vector3.Up * y, 0.014f, 0.014f, iron, 4);
            var side = along.Cross(Vector3.Up).Normalized();
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 Q(float x, float yy) => p + along * x + Vector3.Up * (y + yy) + side * (0.012f * s);
                var way = side * s;
                // (what lies on the body is a hair out of it)
                Vector3 O(float x, float yy) => Q(x, yy) + way * 0.003f;
                b.Fan(gold, way, [Q(-0.6f, 0), Q(-0.4f, 0.09f), Q(-0.44f, 0), Q(-0.4f, -0.09f)]);
                b.Fan(gold, way, [Q(0.34f, 0), Q(0.5f, 0.1f), Q(0.46f, 0), Q(0.5f, -0.1f)]);
                b.Fan(gold, way, [Q(-0.02f, 0.2f), Q(0.1f, 0.17f), Q(0.22f, 0.27f), Q(0.2f, 0.42f), Q(0.08f, 0.34f), Q(-0.05f, 0.36f), Q(-0.12f, 0.28f)]);
                b.Fan(gold, way, [Q(-0.12f, 0.28f), Q(-0.05f, 0.36f), Q(-0.09f, 0.5f), Q(-0.17f, 0.5f), Q(-0.17f, 0.4f)]);
                b.Fan(comb, way, [O(-0.17f, 0.47f), O(-0.26f, 0.43f), O(-0.17f, 0.41f)]);
                b.Fan(comb, way, [O(-0.17f, 0.5f), O(-0.09f, 0.5f), O(-0.08f, 0.58f), O(-0.13f, 0.55f), O(-0.17f, 0.59f)]);
                b.Fan(gold.Darkened(0.12f), way, [O(0.18f, 0.28f), O(0.3f, 0.3f), O(0.38f, 0.42f), O(0.33f, 0.55f), O(0.22f, 0.5f), O(0.18f, 0.4f)]);
                b.Fan(iron, way, [O(0.02f, 0), O(0.06f, 0), O(0.07f, 0.2f), O(0.03f, 0.2f)]);
            }
        }
    }
}
