// Small roofs and what the winter hangs on them (sketched in tools/blender_sketch/cablelook.py): a gable roof whose slopes
// sweep up to a steep ridge, a pointed cap over a turret, boards with pointed ends in a gable, snow lying on a slope,
// icicles along an eave. For cabins, towers, wells, stalls, signs; the houses' own roofs are BuildingMesher.Pudgy.cs.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        /// <summary>How far up a swept slope is at t (0 the eave, 1 the ridge): flat at the eave by flare, steeper to the top.</summary>
        internal static float Sweep01(float t, float flare) => (1f - flare) * t + flare * t * t;

        /// <summary>A gable roof along z over the origin of the frame: its eaves at x = -xw and xw, y0 high, its ridge rise over them,
        /// from z0 to z1. Tiles over boards, its gables' edges bound in trim, ridge caps.</summary>
        internal static void SweptGable(MeshBuilder b, float xw, float y0, float rise, float z0, float z1, string mat, Color col, Color trim, int seed, float flare = 0.35f, float th = 0.06f, bool snow = false, float ridge = 0.12f, float size = 1f)
        {
            int rows = Rich ? 4 : 2;
            foreach (int sx in new[] { -1, 1 })
            {
                Vector3 At(float u, float t) => new(sx * xw * (1f - t), y0 + rise * Sweep01(Mathf.Max(t, -0.1f), flare), Mathf.Lerp(z0, z1, sx > 0 ? u : 1f - u));
                var n = new Vector3(sx * rise, xw, 0).Normalized();
                using (b.Of(Finish.Wood))
                    for (int k = 0; k < rows; k++)
                    {
                        float a = k / (float)rows, c = (k + 1f) / rows;
                        b.Fan(Palette.WoodLight, -n, [At(0, a), At(1, a), At(1, c), At(0, c)]);
                    }
                for (int k = 0; k < rows; k++)
                {
                    float a = k / (float)rows, c = (k + 1f) / rows;
                    b.Fan(Rich ? col.Darkened(0.3f) : snow ? RoofSnow : col, n, [At(0, a) + n * th, At(1, a) + n * th, At(1, c) + n * th, At(0, c) + n * th]);
                }
                b.Fan(col.Darkened(0.35f), new Vector3(sx, -0.2f, 0), [At(0, 0), At(1, 0), At(1, 0) + n * th, At(0, 0) + n * th]);
                if (Rich) Tiles(b, At, _ => n, _ => th, mat, col, seed + sx, !snow && size == 1f, snow ? 0.5f : 1f, size);
                if (snow && Rich) SnowLay(b, At, n, _ => th + 0.02f, 0.1f, Math.Max(2, Mathf.CeilToInt((z1 - z0) / 1.2f)), seed + sx + 7);
                using (b.Of(Finish.Wood))
                    foreach (var (z, s) in new[] { (z0, -1f), (z1, 1f) })
                        for (int k = 0; k < rows + 1; k++)
                        {
                            Vector3 Q(float t) => new(sx * xw * (1f - t), y0 + rise * Sweep01(t, flare) + th * 0.4f, z + s * 0.025f);
                            // (the pieces run into each other: every other one is a hair thinner, or their faces lie in one plane there and flicker)
                            b.Beam(Q(k / (rows + 1f)), Q((k + 1f) / (rows + 1f)), (k + (sx > 0 ? 1 : 0)) % 2 == 0 ? 0.05f : 0.044f, 0.12f + th, trim);
                        }
            }
            var top = y0 + rise + th * 0.7f;
            if (Rich) RidgeCaps(b, new[] { new Vector3(0, top, z0 - 0.04f), new Vector3(0, top, z1 + 0.04f) }, Vector3.Up, snow ? RoofSnow : col.Darkened(0.08f), seed, ridge);
            else b.Beam(new Vector3(0, top, z0 - 0.04f), new Vector3(0, top, z1 + 0.04f), ridge * 1.6f, ridge, (snow ? RoofSnow : col).Darkened(0.1f));
        }

        /// <summary>A pointed cap of tiles on four sides over foot (the middle of its eaves), reaching ex and ez out and rise high, swept
        /// up like a witch's hat.</summary>
        internal static void PointedCap(MeshBuilder b, Vector3 foot, float ex, float ez, float rise, string mat, Color col, int seed, bool snow = false, float flare = 0.4f)
        {
            int rows = Rich ? 4 : 2;
            const float to = 0.95f, th = 0.035f;
            for (int i = 0; i < 4; i++)
            {
                float sx = i == 0 ? 1 : i == 1 ? -1 : 0, sz = i == 2 ? 1 : i == 3 ? -1 : 0;
                Vector3 c0 = foot + new Vector3(sx != 0 ? sx * ex : -ex * sz, 0, sz != 0 ? sz * ez : ez * sx), c1 = foot + new Vector3(sx != 0 ? sx * ex : ex * sz, 0, sz != 0 ? sz * ez : -ez * sx);
                var n = new Vector3(sx * rise, (sx != 0 ? ex : ez), sz * rise).Normalized();
                Vector3 At(float u, float t)
                {
                    var e = c0.Lerp(c1, u) - foot;
                    float k = t * to;
                    return foot + new Vector3(e.X * (1f - k), rise * Sweep01(k, flare), e.Z * (1f - k));
                }
                for (int k = 0; k < rows; k++)
                {
                    float a = k / (float)rows, c = (k + 1f) / rows;
                    using (b.Of(Finish.Wood)) b.Fan(Palette.Wood.Darkened(0.2f), -n, [At(0, a), At(1, a), At(1, c), At(0, c)]);
                    b.Fan(Rich ? col.Darkened(0.3f) : snow ? RoofSnow : col, n, [At(0, a) + n * th, At(1, a) + n * th, At(1, c) + n * th, At(0, c) + n * th]);
                }
                if (Rich) Tiles(b, At, _ => n, _ => th, mat, col, seed + i, !snow, snow ? 0.4f : 1f);
                if (snow && Rich) SnowLay(b, At, n, _ => th + 0.015f, 0.07f, 1, seed + i + 9);
            }
        }

        /// <summary>Snow lying on a slope (at, n; lift: how far the roof's surface lies over at), th deep, slid off its eave in rounded
        /// tongues; nu: how many tongues, about.</summary>
        internal static void SnowLay(MeshBuilder b, Func<float, float, Vector3> at, Vector3 n, Func<float, float> lift, float th, int nu, int seed)
        {
            int ns = nu * 4;
            const int nk = 5;
            var g = new Vector3[nk + 1, ns + 1];
            for (int k = 0; k <= nk; k++)
                for (int i = 0; i <= ns; i++)
                {
                    float u = i / (float)ns, up = k / (float)nk;
                    float low = 0.08f + 0.3f * Lip(seed, u * nu * 1.3f);
                    float t = Mathf.Min(1f, low + (1f - low) * up);
                    float ends = Mathf.SmoothStep(0f, 0.08f, u) * Mathf.SmoothStep(1f, 0.92f, u);
                    g[k, i] = at(u, t) + n * (lift(t) + th * (1f - Mathf.Pow(1f - up, 3f)) * ends + 0.006f);
                }
            b.Grid(g, RoofSnow, inside: (k, i) => g[k, i] - n);
        }

        static readonly Color IceC = Palette.Hex("#cfe6f3");

        /// <summary>Icicles along an eave from a to e, long and short, none in places.</summary>
        internal static void Icicles(MeshBuilder b, Vector3 a, Vector3 e, int seed, float most = 0.42f)
        {
            if (!Rich) return;
            using var _ = b.Of(Finish.Glass);
            float ln = a.DistanceTo(e);
            int cnt = (int)(ln / 0.13f);
            for (int i = 0; i < cnt; i++)
            {
                float x = (i + 0.3f + 0.4f * H(seed, i)) / cnt, many = Lip(seed + 3, x * ln * 0.9f);
                if (many < 0.42f) continue;
                float h = most * (0.2f + 0.8f * H(seed + 1, i)) * (many - 0.3f) * 1.6f, r = 0.014f + 0.05f * h;
                var p = a.Lerp(e, x);
                b.Cylinder(p + Vector3.Up * 0.03f, p + Vector3.Down * h, r, 0f, IceC, 5, false, false);
            }
        }

        /// <summary>A gable filled with boards that end in points: its foot from -hw to hw at y0, its top y1 high in the middle (flare as the
        /// roof's over it); u along it, n out of it.</summary>
        internal static void GableBoards(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float hw, float y1, Color col, int seed, float flare = 0f, float width = 0.38f)
        {
            Vector3 P(float x, float y) => c + u * x + Vector3.Up * y;
            float Top(float x) => y1 * Sweep01(Mathf.Clamp(1f - Mathf.Abs(x) / hw, 0f, 1f), flare);
            using var _ = b.Of(Finish.Wood);
            if (!Rich) { b.Fan(col, n, [P(-hw, 0), P(hw, 0), P(0, y1)]); return; }
            int m = Math.Max(4, Mathf.RoundToInt(2f * hw / width));
            float s = hw / m;
            for (int i = 0; i < m; i++)
            {
                float x = -hw + s * (2 * i + 1), h = s * 0.95f, lo = (i & 1) == 0 ? 0f : -0.1f;
                float l = Mathf.Max(Top(x - h), lo + 0.02f), r = Mathf.Max(Top(x + h), lo + 0.02f);
                var k = Tone(col, (H(seed, i) - 0.5f) * 0.2f);
                Span<Vector3> p = [P(x - h, lo), P(x, lo - 0.13f), P(x + h, lo), P(x + h, r), P(x - h, l)];
                Span<Vector2> uv = [new(0, 0), new(h, -0.13f), new(2 * h, 0), new(2 * h, r), new(0, l)];
                b.Fan(k, n, p, uv);
                b.Fan(k.Darkened(0.35f), -u, [p[0], p[4], p[4] - n * 0.05f, p[0] - n * 0.05f]);
            }
            b.Fan(col.Darkened(0.5f), n, [P(-hw, 0) - n * 0.03f, P(hw, 0) - n * 0.03f, P(0, y1) - n * 0.03f]);
        }
    }
}
