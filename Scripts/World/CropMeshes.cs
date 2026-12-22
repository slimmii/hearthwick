// What stands in and round the fields, close up (sketched in tools/blender_sketch/fieldlook.py: crops, wall): lavender in full
// flower, pumpkins on their vine, cabbages, beans up their poles, lettuce, the dry stone wall and the fence. Hundreds of each
// are drawn at once, so a plant stays at a few hundred triangles; the plain ones of NatureMeshes stand in on Lowest.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.World
{
    public static class CropMeshes
    {
        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Silver = Palette.Hex("#7f9a72"), Stalk = Palette.Hex("#7f9a4a"), PodC = Palette.Hex("#9cc65a"), Squash = Palette.Hex("#5f8f3f"), Frost = Palette.Hex("#f4f8fc");
        static readonly Color[] Purple = { Palette.Hex("#9a7ad8"), Palette.Hex("#8a66cc"), Palette.Hex("#b39ae6") }, BeanLeaf = { Palette.Hex("#5fa04a"), Palette.Hex("#78b656"), Palette.Hex("#4c8a42") };

        static float H(int a, int k) => Faceted.H(a, k);

        public static Mesh Lavender(int seed)
        {
            if (!Rich) return NatureMeshes.LavenderBush(seed);
            var b = new MeshBuilder(Foliage.Grass);
            for (int i = 0; i < 12; i++) { float a = i * 2.4f + seed; b.Blade(D(a) * 0.05f, D(a) * (0.29f + 0.09f * H(seed, i)) + Y * (0.2f + 0.13f * H(seed + 1, i)), 0.034f, Vary(Silver, seed, i, 0.22f), 0.1f, 1); }
            const int n = 19;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + 0.3f, d = Mathf.Sqrt((i + 0.5f) / n);
                Vector3 p = D(a) * (d * 0.14f) + Y * 0.06f, t = D(a) * (d * 0.42f) + Y * (0.6f - 0.16f * d * d + 0.1f * H(seed + 2, i));
                b.Blade(p, t, 0.014f, Silver, 0.05f, 1);
                var w = (t - p).Normalized();
                b.Limb(new[] { t - w * 0.05f, t + w * 0.02f, t + w * 0.1f, t + w * 0.21f }, new[] { 0.01f, 0.036f, 0.036f, 0f }, Vary(Purple[i % 3], seed, i, 0.1f), 3, seed: i, twist: 0.7f);
            }
            return b.ToMesh();
        }

        /// <summary>A leaf from q along the level way o, w either side of its rib: it rises, cups and curls over; out: the side one sees.</summary>
        static void Leaf(MeshBuilder b, Vector3 q, Vector3 o, float rise, float len, float w, Color c, Color rib, float curl, Vector3 seen)
        {
            var s = o.Cross(Y);
            Vector3 At(float t, float v) => q + o * (len * t * (1f - 0.12f * t)) + Y * (len * (rise * Mathf.Sin(t * 1.9f) - curl * t * t * t)) + s * (v * w * (t < 0.1f ? 0.3f : t < 0.8f ? 1f : 0.55f)) + (Y - o * 0.3f) * (Mathf.Abs(v) * w * 0.4f);
            foreach (int e in Sides)
            {
                Vector3 r0 = At(0, 0), r1 = At(0.55f, 0), r2 = At(1, 0), e0 = At(0, e), e1 = At(0.55f, e), e2 = At(1, e);
                var n = seen + s * (e * -0.4f);
                b.Fan(c.Lerp(rib, 0.35f), n, [r0, e0, e1, r1]); b.Fan(Tone(c, 0.05f + 0.05f * e), n, [r1, e1, e2, r2]);
            }
            // (the rib itself: a thin pale wedge)
            var up = seen.Normalized() * 0.006f;
            b.Fan(rib, seen, [At(0, 0.12f) + up, At(0, -0.12f) + up, At(0.9f, 0) + up]);
        }

        public static Mesh Cabbage(int seed)
        {
            if (!Rich) return NatureMeshes.CabbagePlant(seed);
            var b = new MeshBuilder(Mat.Toon);
            Color dk = Palette.Hex("#4f8a5a"), md = Palette.Hex("#7ab567"), lt = Palette.Hex("#c3e08c");
            for (int k = 0; k < 6; k++) { var o = D(k * Mathf.Tau / 6f + 0.2f); Leaf(b, o * 0.05f + Y * 0.02f, o, 0.3f, 0.38f, 0.17f, Vary(dk, seed, k, 0.12f), md.Lightened(0.3f), 0.2f, Y + o * 0.2f); }
            for (int k = 0; k < 5; k++) { var o = D(k * Mathf.Tau / 5f + 0.6f); Leaf(b, o * 0.06f + Y * 0.04f, o, 0.66f, 0.27f, 0.15f, Vary(md, seed + 1, k, 0.1f), lt, 0.1f, Y * 0.6f - o * 0.2f); Leaf(b, o * 0.07f + Y * 0.03f, o, 0.66f, 0.27f, 0.15f, md.Darkened(0.08f), md, 0.1f, o - Y * 0.3f); }
            b.Lump(Y * 0.19f, V(0.155f, 0.145f, 0.155f), lt, seed, 1, 0.05f);
            for (int k = 0; k < 3; k++)
            {
                // the outermost leaves of the head, folded over it
                float a = k * 2.1f; Vector3 P(float t, float e) => Y * 0.19f + (D(a + t) * Mathf.Cos(e) + Y * Mathf.Sin(e)) * 0.172f;
                b.Fan(Tone(lt, 0.04f * k - 0.06f), D(a) + Y * 0.4f, [P(-0.9f, 0f), P(0f, -0.1f), P(0.9f, 0f), P(0.6f, 0.9f), P(0f, 1.25f), P(-0.6f, 0.9f)]);
            }
            return b.ToMesh();
        }

        /// <summary>A squash's leaf on its stalk: five lobes, folded along its veins.</summary>
        static void Lobed(MeshBuilder b, Vector3 p, float h, float r, float a, Color col)
        {
            var o = D(a); var c = p + Y * h + o * 0.06f;
            b.Limb(new[] { p, p.Lerp(c, 0.6f) - o * 0.03f, c }, new[] { 0.014f, 0.011f, 0.01f }, Stalk, 3);
            var n = (Y + o * 0.35f).Normalized(); var u = (o - n * o.Dot(n)).Normalized(); var v = n.Cross(u);
            Vector3 P(int i)
            {
                float t = -2.75f + 5.5f * i / 10f, q = r * (i is 0 or 10 ? 0.5f : (i & 1) == 0 ? 1f : 0.72f) * (1.1f - 0.1f * Mathf.Abs(t));
                return c + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * q + n * ((i & 1) == 0 ? -0.12f * r : 0.1f * r);
            }
            for (int i = 0; i < 10; i++) { b.Fan(Tone(col, (i & 1) == 1 ? 0.08f : -0.05f), n, [c, P(i), P(i + 1)]); if ((i & 1) == 0 || i == 9) b.Fan(col.Darkened(0.2f), -n, [c, P(i), P(Math.Min(10, i + 2))]); }
        }

        /// <summary>Still green, and smaller than the ripe ones one picks (Trade/TradeMeshes.cs), so those stand out.</summary>
        public static Mesh Pumpkin(int seed)
        {
            if (!Rich) return NatureMeshes.PumpkinPlant(seed);
            var b = new MeshBuilder(Mat.Toon);
            float s = 0.7f + 0.24f * H(seed, 1); const int ribs = 8;
            var g = new Vector3[6, ribs * 2]; ReadOnlySpan<Vector2> prof = [new(0.1f, 0f), new(0.23f, 0.05f), new(0.28f, 0.16f), new(0.24f, 0.27f), new(0.13f, 0.315f), new(0.02f, 0.27f)];
            for (int i = 0; i < 6; i++) for (int j = 0; j < ribs * 2; j++) g[i, j] = (D(Mathf.Tau * j / (ribs * 2f)) * (prof[i].X * ((j & 1) == 0 ? 0.86f : 1.06f)) + Y * prof[i].Y) * s;
            b.Grid(g, Squash, wrapU: true, inside: (_, _) => Y * (0.15f * s), colorAt: (i, j) => (j & 1) == 0 ? Squash.Darkened(0.2f) : (j & 3) == 1 ? Squash.Lightened(0.22f) : Squash.Lightened(0.04f));
            b.Limb(new[] { V(0, 0.27f, 0) * s, V(0.02f, 0.37f, 0.01f) * s, V(0.09f, 0.43f, 0.03f) * s }, new[] { 0.05f, 0.03f, 0.034f }, Palette.Hex("#8a9a4a"), 5, seed: seed);
            using var _ = b.PushXf(new Transform3D(new Basis(Y, seed * 2.1f), Vector3.Zero));
            b.Tube(new[] { V(0.06f, 0.4f * s, 0.03f), V(0.24f, 0.3f * s, 0.16f), V(0.34f, 0.04f, 0.2f), V(0.5f, 0.03f, 0.06f), V(0.5f, 0.03f, -0.22f), V(0.28f, 0.03f, -0.42f), V(-0.06f, 0.03f, -0.44f), V(-0.34f, 0.04f, -0.36f) }, 0.014f, Palette.Hex("#6b8a3a"), 3, false);
            foreach (var (x, z, h, r, a) in new[] { (0.46f, 0.3f, 0.28f, 0.23f, 0.5f), (0.56f, -0.14f, 0.32f, 0.2f, -0.3f), (0.1f, -0.5f, 0.27f, 0.22f, -1.6f), (-0.4f, -0.34f, 0.32f, 0.25f, -2.4f), (-0.4f, 0.22f, 0.24f, 0.2f, 2.7f) })
                Lobed(b, V(x, 0.02f, z), h, r, a, Vary(Palette.Hex("#4f8f45"), seed, (int)(x * 50f), 0.16f));
            BuildingMesher.Blossom(b, V(0.32f, 0.14f, -0.4f), V(0.3f, 1f, -0.4f).Normalized(), 0.11f, Palette.Hex("#f6b83c"), 3);
            return b.ToMesh();
        }

        /// <summary>Three poles tied at the top, a bean winding up each: leaves in threes, scarlet flowers, pods.</summary>
        public static Mesh Beans(int seed)
        {
            if (!Rich) return NatureMeshes.BeanPoles(seed);
            var b = new MeshBuilder(Mat.Toon);
            var top = Y * 1.82f;
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.Tau / 3f + 0.3f; Vector3 f = D(a) * 0.4f - Y * 0.05f, t = top - D(a) * 0.07f + Y * 0.12f, side = D(a + Mathf.Pi / 2f);
                b.Limb(f, t, 0.026f, 0.019f, Palette.WoodLight, 5, seed: i);
                Vector3 W(float q) => f.Lerp(t, q) + (side * Mathf.Cos(q * 19f + i) + D(a) * Mathf.Sin(q * 19f + i)) * 0.042f;
                var vine = new Vector3[17];
                for (int k = 0; k < vine.Length; k++) vine[k] = W(0.03f + 0.93f * k / 16f);
                b.Tube(vine, 0.01f, Palette.Hex("#6a9a4a"), 3, false);
                for (int k = 0; k < 16; k++)
                {
                    float q = 0.05f + 0.9f * k / 16f, r = 0.2f * (1.1f - 0.45f * q), ao = a + k * 2.4f + i; var o = D(ao); var p = W(q);
                    for (int m = -1; m <= 1; m++) BuildingMesher.LeafOn(b, p + o * 0.03f, D(ao + m * 0.75f) - Y * 0.25f, (Y * 0.75f + o * 0.7f).Normalized(), r * (m == 0 ? 1f : 0.8f), BeanLeaf[(k + m + 3) % 3]);
                    if (k % 3 == 1) foreach (int e in Sides) b.Limb(new[] { p + o * 0.06f + side * (0.02f * e) - Y * 0.02f, p + o * (0.07f + 0.02f * e) - Y * 0.21f }, new[] { 0.015f, 0f }, PodC, 3, seed: k);
                    if (k % 5 == 2) for (int z = 0; z < 2; z++) b.Lump(p + o * 0.11f + Y * (0.06f * z), 0.026f, Palette.Hex("#d9553f"), z, -1, 0.1f);
                }
            }
            using (b.Of(Finish.Straw)) Ring(b, top, 0.05f, 0.022f, Palette.Hex("#c9ab78"), 7, 4);
            return b.ToMesh();
        }

        public static Mesh Lettuce(int seed)
        {
            if (!Rich) return NatureMeshes.Lettuce(seed);
            var b = new MeshBuilder(Mat.Toon);
            for (int i = 0; i < 3; i++)
            {
                bool red = i == 1; var p = V((i - 1) * 0.33f, 0.02f, 0.03f * Mathf.Sin(i * 2f));
                Color c0 = Palette.Hex(red ? "#8a3f4a" : "#8fc24e"), c1 = Palette.Hex(red ? "#b9d06a" : "#c9e87c");
                for (int k = 0; k < 6; k++) { var o = D(k * Mathf.Tau / 6f + i); Leaf(b, p + o * 0.02f, o, 0.5f, 0.17f, 0.085f, Vary(c0, seed + i, k, 0.12f), c1, 0.2f, Y + o * 0.2f); }
                for (int k = 0; k < 4; k++) { var o = D(k * Mathf.Tau / 4f + 0.5f + i); Leaf(b, p + o * 0.02f + Y * 0.02f, o, 1f, 0.11f, 0.065f, c0.Lerp(c1, 0.6f), c1.Lightened(0.2f), 0.15f, Y * 0.5f - o * 0.4f); }
                b.Lump(p + Y * 0.08f, V(0.05f, 0.055f, 0.05f), c1.Lightened(0.1f), i, 0, 0.1f);
            }
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ round the field

        /// <summary>1.5 m of dry stone wall along x: courses of field stones laid through, a coping of stones on edge, moss.</summary>
        public static Mesh Wall(int seed, bool snow)
        {
            if (!Rich) return NatureMeshes.WallRun(seed);
            var b = new MeshBuilder(Mat.Toon);
            using var _ = b.Of(Finish.Stone);
            float y = 0;
            ReadOnlySpan<Vector2> courses = [new(0.29f, 0.6f), new(0.24f, 0.52f)];
            for (int r = 0; r < courses.Length; r++)
            {
                float h = courses[r].X, d = courses[r].Y, x = -0.75f;
                for (int k = 0; x < 0.74f; k++)
                {
                    float w = 0.3f + 0.26f * H(seed + r * 9, k); if (0.75f - x - w < 0.18f) w = 0.75f - x;
                    int sd = seed * 50 + r * 11 + k;
                    var c = StoneOf(sd, 1, null, snow ? 0f : 0.25f);
                    b.RoundBox(V(x + w / 2, y + h / 2, 0.03f * (H(sd, 4) - 0.5f)), V(w - 0.01f, h - 0.01f, d + 0.05f * (H(sd, 5) - 0.5f)), 0.055f, c, 1);
                    x += w;
                }
                y += h;
            }
            float cx = -0.75f;
            for (int k = 0; cx < 0.74f; k++)
            {
                float w = 0.15f + 0.09f * H(seed + 70, k); if (0.75f - cx - w < 0.1f) w = 0.75f - cx;
                int sd = seed * 70 + k; float h = 0.24f + 0.07f * H(sd, 1); var c = StoneOf(sd, 2, null, 0f).Lightened(0.04f);
                b.Lump(V(cx + w / 2 + 0.02f, y + h * 0.42f, 0.02f * (H(sd, 4) - 0.5f)), V(w * 0.6f, h * 0.62f, 0.28f), c, sd, 0, 0.1f, box: 0.6f, colorAt: snow ? n => n.Y > 0.45f ? Frost : c : null);
                cx += w;
            }
            if (!snow) using (b.Of(Finish.Plain))
                for (int i = 0; i < 4; i++)
                {
                    int e = (i & 1) == 0 ? 1 : -1; float x = -0.6f + 1.2f * H(seed + 3, i);
                    b.Lump(V(x, i < 2 ? y + 0.02f : 0.3f, e * (i < 2 ? 0.25f : 0.28f)), V(0.11f + 0.05f * H(seed + 4, i), 0.035f, 0.05f), BuildingMesher.MossDark.Lightened(0.12f), seed + i, 0, 0.3f);
                    Tuft(b, V(-0.65f + 1.3f * H(seed + 5, i), 0f, e * 0.33f), 0.22f, seed + i, null, 4);
                }
            else b.Lump(V(0, 0.02f, 0), V(0.8f, 0.07f, 0.42f), Frost, seed, 0, 0.1f, box: 0.6f);
            return b.ToMesh();
        }

        /// <summary>1.5 m of fence along x: split pales with pointed heads on two rails, a post with a cap at its far end.</summary>
        public static Mesh Fence(int seed, bool snow)
        {
            if (!Rich) return NatureMeshes.FenceRun();
            var b = new MeshBuilder(Mat.Toon);
            var wood = Palette.WoodLight;
            using var _ = b.Of(Finish.Wood);
            foreach (float y in new[] { 0.32f, 0.68f }) b.Limb(V(-0.75f, y + 0.02f * (H(seed, 1) - 0.5f), 0.045f), V(0.75f, y, 0.045f), 0.048f, 0.044f, wood.Darkened(0.12f), 6, seed: seed);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.6f + 0.32f * k + 0.05f * (H(seed + 1, k) - 0.5f), h = 0.84f + 0.08f * H(seed + 2, k), w = 0.066f + 0.012f * H(seed + 3, k), lean = 0.05f * (H(seed + 4, k) - 0.5f); var c = Vary(wood, seed, k, 0.16f);
                Vector3 P(float dx, float y, float z) => V(x + dx * w + lean * y, y, z);
                ReadOnlySpan<Vector3> f = [P(-1, 0.02f, -0.03f), P(1, 0.02f, -0.03f), P(1.05f, h - 0.1f, -0.03f), P(0, h, -0.03f), P(-1.05f, h - 0.1f, -0.03f)], r = [P(-1, 0.02f, 0.01f), P(1, 0.02f, 0.01f), P(1.05f, h - 0.1f, 0.01f), P(0, h, 0.01f), P(-1.05f, h - 0.1f, 0.01f)];
                b.Fan(c, Fwd, f); b.Fan(c.Darkened(0.08f), Z, r);
                for (int i = 1; i < 5; i++) { int j = (i + 1) % 5; b.Fan(snow && i is 2 or 3 && snow ? Frost : c.Lightened(0.06f), i == 1 ? X : i == 4 ? -X : V(i == 2 ? 1 : -1, 1.2f, 0), [f[i], f[j], r[j], r[i]]); }
                foreach (float y in new[] { 0.33f, 0.68f }) b.Rivet(P(0, y, -0.03f), Fwd, 0.012f, Iron);
            }
            b.RoundBox(V(0.75f, 0.46f, 0), V(0.14f, 0.98f, 0.14f), 0.03f, wood.Darkened(0.16f), 1);
            b.RoundBox(V(0.75f, 0.97f, 0), V(0.2f, 0.05f, 0.2f), 0.018f, wood.Darkened(0.06f), 1);
            Turn(b, V(0.75f, 0.99f, 0), snow ? Frost : wood.Darkened(0.1f), 7, 0.07f, 0, 0.045f, 0.03f, 0.065f, 0.08f, 0.045f, 0.13f, 0, 0.15f);
            if (!snow) using (b.Of(Finish.Plain)) for (int i = 0; i < 2; i++) Tuft(b, V(-0.5f + 1.1f * H(seed + 5, i), 0f, i == 0 ? 0.1f : -0.1f), 0.24f, seed + i, null, 4);
            return b.ToMesh();
        }
    }
}
