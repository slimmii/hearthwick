// The throne of Emberhold's king, which is the fortress: its back a wall of windows between two pillars, its arms the
// ramparts either side of the court with a great bastion at the end of each, a forge's mouth in the bastions' fronts out of
// which molten metal runs into the gorge; the walls, towers and halls of its wings on the terraces beside it (where these
// stand: Model/HoldPlan.cs). And the stone wardens along the causeway.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.World;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;
using R = (float X0, float X1, float Z0, float Z1, float Y);

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        /// <summary>Another turn of the frame about the vertical through a point: faces are built looking along -Z.</summary>
        static IDisposable Facing(MeshBuilder b, float x, float z, float yaw) => b.PushXf(V(x, 0f, z), yaw);

        /// <summary>Four corners round (x, z), hw across and hd in, at y.</summary>
        static R Round(float x, float z, float hw, float hd, float y) => (x - hw, x + hw, z - hd, z + hd, y);

        /// <summary>A rib up a face that looks along -Z: its half widths, how far out, at its foot and its head.</summary>
        static void Rib(MeshBuilder b, float x0, float w0, float y0, float z0, float x1, float w1, float y1, float z1, float back, int seed, float course = 2.8f)
        {
            Vector3[] lo = { V(x0 - w0, y0, z0), V(x0 + w0, y0, z0), V(x0 + w0, y0, back), V(x0 - w0, y0, back) }, hi = { V(x1 - w1, y1, z1), V(x1 + w1, y1, z1), V(x1 + w1, y1 + 0.8f, back), V(x1 - w1, y1 + 0.8f, back) };
            var m = (lo[0] + lo[2] + hi[0] + hi[2]) * 0.25f;
            // (its front in courses, its sides plain, nothing behind)
            Wall(b, lo[0], lo[1], hi[1], hi[0], RockL, seed, m, course, 9f);
            Quad(b, lo[1], lo[2], hi[2], hi[1], RockL.Darkened(0.06f), m); Quad(b, lo[3], lo[0], hi[0], hi[3], RockL.Darkened(0.06f), m);
            Quad(b, hi[0], hi[1], hi[2], hi[3], RockL.Lightened(0.08f), m);
        }

        // ---------------------------------------------------------------- towers

        static readonly float[][] TierShare = { new[] { 1f }, new[] { 0.62f, 0.38f }, new[] { 0.5f, 0.3f, 0.2f } };

        /// <summary>A dwarves' tower: square, leaning in, a fin of stone up each corner, tall windows (none at the back), a ledge
        /// and battlements to every tier. Returns the height of its top.</summary>
        static float Keep(MeshBuilder b, float x, float z, float half, float y0, float y1, int seed, int tiers)
        {
            float y = y0, w = half;
            bool small = half < 5f;
            for (int t = 0; t < tiers; t++)
            {
                float h = (y1 - y0) * TierShare[tiers - 1][t], w1 = w * 0.92f, f = w * 0.2f, f1 = w1 * 0.2f;
                Frus(b, Round(x, z, w, w, y), Round(x, z, w1, w1, y + h - 0.05f), Rock, seed + t * 11, course: 2.2f, block: Mathf.Max(1.8f, w * 0.7f));
                foreach (int sx in Sides)
                    foreach (int sz in Sides)
                    {
                        R lo = (Mathf.Min(sx * (w - f), sx * (w + 0.5f * f)), Mathf.Max(sx * (w - f), sx * (w + 0.5f * f)), Mathf.Min(sz * (w - f), sz * (w + 0.5f * f)), Mathf.Max(sz * (w - f), sz * (w + 0.5f * f)), y);
                        R hi = (Mathf.Min(sx * (w1 - f1), sx * (w1 + 0.4f * f1)), Mathf.Max(sx * (w1 - f1), sx * (w1 + 0.4f * f1)), Mathf.Min(sz * (w1 - f1), sz * (w1 + 0.4f * f1)), Mathf.Max(sz * (w1 - f1), sz * (w1 + 0.4f * f1)), y + h * 0.94f);
                        using (b.PushXf(V(x, 0f, z))) Plain(b, lo, hi, RockL);
                    }
                int rows = Math.Max(1, (int)((h - 2.4f) / 5f));
                float tall = Mathf.Min(3.6f, (h - 2.2f) / rows * 0.66f);
                foreach (int face in new[] { 0, 1, 3 })
                    using (Facing(b, x, z, face * 90f))
                        for (int r = 0; r < rows; r++)
                        {
                            float up = 1.4f + (h - 2.4f) * (r + 0.5f) / rows, k = w + (w1 - w) * up / h;
                            if (k < 4.4f) Slit(b, 0f, y + up, -k, Mathf.Min(1.1f, 0.22f * w), tall);
                            else foreach (int s in Sides) Slit(b, s * 0.4f * k, y + up, -k, Mathf.Min(1.1f, 0.22f * w), tall);
                        }
                y += h;
                float o = w1 + (small ? 0.7f : 1f), e = o - 0.45f;
                Plain(b, Round(x, z, w1 + 0.1f, w1 + 0.1f, y - 1f), Round(x, z, o, o, y), RockD, bottom: true);
                Plain(b, Round(x, z, o, o, y), Round(x, z, o, o, y + 0.7f), RockL);
                y += 0.7f;
                float mw = small ? 1f : 1.3f, mh = small ? 1.3f : 1.7f;
                Merlons(b, x - e, z - e, x + e, z - e, y, seed + 40 + t * 5, mw, mh, 0.7f); Merlons(b, x + e, z - e, x + e, z + e, y, seed + 41 + t * 5, mw, mh, 0.7f);
                Merlons(b, x + e, z + e, x - e, z + e, y, seed + 42 + t * 5, mw, mh, 0.7f); Merlons(b, x - e, z + e, x - e, z - e, y, seed + 43 + t * 5, mw, mh, 0.7f);
                w = w1 * 0.74f;
            }
            return y;
        }

        // ---------------------------------------------------------------- the back of the throne

        /// <summary>The tops of the pillars (the right one, x below 0, first).</summary>
        static readonly float[] PillarTop = { 98f, 90f };
        /// <summary>The lights in the pillars' crowns.</summary>
        public static readonly Vector3[] PillarLights = Sides.Select(s => new Vector3(s * HoldPlan.PillarX, PillarTop[s < 0 ? 0 : 1] + 6.4f, HoldPlan.PillarZ)).ToArray();

        /// <summary>The back of the throne: a wall of windows between two pillars, stepping up to the middle.</summary>
        public static void ThroneBack(MeshBuilder b)
        {
            // (behind the gate's arch and his seat: what closes the wall)
            // (open where the passage runs in; its back is in the rock, where the round hall lies)
            const float wx = 14f, wz = 6f, top0 = 34f, hx = Model.HallsPlan.PassHalf + 0.3f, hy = Model.HallsPlan.PassH + 0.3f;
            var core = V(0f, 16f, 20f);
            foreach (int s in Sides)
            {
                Quad(b, V(s * hx, -1f, wz), V(s * wx, -1f, wz), V(s * wx, top0, wz), V(s * hx, top0, wz), RockD, core);
                Quad(b, V(s * wx, -1f, wz), V(s * wx, -1f, 30f), V(s * wx, top0, 30f), V(s * wx, top0, wz), RockD, core);
            }
            Quad(b, V(-hx, hy, wz), V(hx, hy, wz), V(hx, top0, wz), V(-hx, top0, wz), RockD, core);
            Quad(b, V(-wx, top0, wz), V(wx, top0, wz), V(wx, top0, 30f), V(-wx, top0, 30f), RockD.Lightened(0.08f), core);
            foreach (int s in Sides)
            {
                for (int k = 0; k < 2; k++)
                {
                    float a = k == 0 ? 13f : 24f, c = k == 0 ? 24f : 37.5f, top = k == 0 ? 80f : 72f;
                    const float z = 17.6f;
                    // (its face in courses; its sides and back are behind the pillars and in the rock)
                    Vector3 p0 = V(s * a, k == 0 ? 24f : -2f, 15f), p1 = V(s * c, k == 0 ? 24f : -2f, 15f), p2 = V(s * c, top, 18f), p3 = V(s * a, top, 18f), back = V(0f, 0f, 12f), mid = (p0 + p2) * 0.5f + V(0f, 0f, 6f);
                    Wall(b, p0, p1, p2, p3, Rock, 310 + k * 5 + s, mid, 3f, 4.5f);
                    Quad(b, p1, p1 + back, p2 + back, p2, Rock, mid); Quad(b, p0, p0 + back, p3 + back, p3, Rock, mid); Quad(b, p0 + back, p1 + back, p2 + back, p3 + back, RockD, mid);
                    Plain(b, Span(0f, s, a, c, z - 0.8f, 30f, top - 2f), Span(0f, s, a, c, z - 1.6f, 30f, top), RockD, bottom: true);
                    Plain(b, Span(0f, s, a, c, z - 1.8f, 30f, top), Span(0f, s, a, c, z - 1.8f, 30f, top + 1f), RockL, bottom: true);
                    Merlons(b, Mathf.Min(s * a, s * c), z - 1.24f, Mathf.Max(s * a, s * c), z - 1.24f, top + 1f, 320 + k, 1.6f, 2.2f, 1f);
                    foreach (float x in k == 0 ? new[] { 18.8f, 22f } : new[] { 26.6f, 30.4f, 34.2f })
                        foreach (float y in k == 0 ? new[] { 63.5f, 71.5f } : new[] { 58f, 65.6f }) Slit(b, s * x, y, 15f + 3f * y / top - 0.1f, 1.3f, 4.6f);
                    foreach (float x in k == 0 ? new[] { 24f } : new[] { 28.5f, 32.3f })
                        Rib(b, s * x, 0.7f, 0f, 14f, s * x, 0.6f, top - 2f, 16.2f, 18.4f, 330, 3f);
                }
                Pillar(b, s * HoldPlan.PillarX, HoldPlan.PillarZ, 340 + s, PillarTop[s < 0 ? 0 : 1]);
            }
        }

        /// <summary>A pillar of the throne's back: a tower in three tiers, ribs up its faces, rows of windows, a crown of fins with
        /// a light in it.</summary>
        static void Pillar(MeshBuilder b, float x, float z, int seed, float top)
        {
            float y = -6f, w = HoldPlan.PillarHalf;
            float[] share = { 0.5f, 0.29f, 0.21f };
            for (int t = 0; t < 3; t++)
            {
                float hh = (top + 6f) * share[t], w1 = w * 0.93f;
                Frus(b, Round(x, z, w, w, y), Round(x, z, w1, w1, y + hh - 0.05f), Rock, seed + t * 7, course: 2.9f, block: 3.8f);
                foreach (int f in new[] { 0, 1, 3 })
                    using (Facing(b, x, z, f * 90f))
                    {
                        foreach (float rx in new[] { -0.86f, -0.34f, 0.34f, 0.86f })
                            Rib(b, rx * w, 0.8f, y, -w - 0.9f, rx * w1, 0.65f, y + hh - 1.8f, -w1 - 0.6f, -w1 + 0.4f, seed + 30 + f, 5.8f);
                        for (int r = 0, n = Math.Max(1, (int)((hh - 6f) / 7.5f)); r < n; r++)
                        {
                            float yy = y + hh - 5.4f - r * 7.5f;
                            if (yy >= 8f) Slit(b, 0f, yy, -(w + (w1 - w) * (yy - y) / hh), 1.35f, 4.4f);
                        }
                    }
                y += hh;
                Plain(b, Round(x, z, w1, w1, y - 1.6f), Round(x, z, w1 + 1.4f, w1 + 1.4f, y), RockD, bottom: true);
                Plain(b, Round(x, z, w1 + 1.4f, w1 + 1.4f, y), Round(x, z, w1 + 1.4f, w1 + 1.4f, y + 1f), RockL);
                y += 1f; w = w1 * 0.84f;
            }
            foreach (int sx in Sides)
                foreach (int sz in Sides)
                {
                    Vector3 P(float a, float c, float up) => V(x + sx * w * a, y + up, z + sz * w * c);
                    Hexa(b, new[] { P(0.5f, 0.5f, 0f), P(1.1f, 0.5f, 0f), P(1.1f, 1.1f, 0f), P(0.5f, 1.1f, 0f) }, new[] { P(0.42f, 0.42f, 8f), P(0.6f, 0.42f, 8f), P(0.6f, 0.6f, 8f), P(0.42f, 0.6f, 8f) }, RockL, seed + 60, 2.4f, 9f);
                }
            On(b, Mat.NightGlow, () => b.Turned(V(x, y, z), new Vector2[] { new(1.8f, 0f), new(2.4f, 1.6f), new(2.4f, 4.6f), new(0f, 8.2f) }, Lit, 6, 0f, seed), true);
            b.Turned(V(x, y, z), new Vector2[] { new(3.4f, 5.8f), new(0f, 11f) }, Bronze, 8, 0.2f, seed + 1);
        }

        // ---------------------------------------------------------------- its arms

        /// <summary>The bastions' fronts: their middle across, how far out they lean at a height over their foot; the forge's
        /// mouths in them (heights over the court).</summary>
        const float EndMid = 28.4f;
        static float EndFace(float y, float foot) => -39.4f + 2.2f * (y - foot) / (20f - foot);

        /// <summary>The middle of a forge's mouth, where its light is.</summary>
        public static Vector3 Mouth(int s, float foot) => V(s * EndMid, -0.6f, EndFace(0f, foot) - 1.6f);

        /// <summary>How high the metal stands in the basins, over the ground round them.</summary>
        public const float MetalUp = 1.35f;

        /// <summary>The metal that runs out of a bastion's mouth, over its lip and down into its basin (at, half its width), and lies
        /// in the basin: UV.x how far from its middle (0..1), UV.y how far along it (metres), COLOR.a how much of it falls, COLOR.r 0 in the basin.
        /// Drawn by molten.gdshader.</summary>
        public static Mesh Molten(HoldPlan plan, int s)
        {
            int i = s < 0 ? 0 : 1;
            float foot = plan.ArmFoot[i], level = plan.BasinY[i] + MetalUp, z = EndFace(0f, foot) - 0.05f, x = s * EndMid;
            var way = new List<(float Z, float Y, float W)>
            {
                (z - 0.35f, -4.35f, 2.5f), (z - 2.4f, -4.4f, 2.5f), (z - 4f, -4.45f, 2.45f), (z - 4.75f, -4.75f, 2.4f), (z - 5.2f, -5.5f, 2.3f), (z - 5.5f, -7f, 2.15f),
            };
            for (int k = 1; k <= 5; k++) way.Add((z - 5.5f - 0.35f * k / 5f, Mathf.Lerp(-7f, level - 0.3f, k / 5f), Mathf.Lerp(2.1f, 2.5f, k / 5f)));
            var b = new MeshBuilder();
            const int across = 4;
            float run = 0f;
            var rows = new int[way.Count, across + 1];
            for (int k = 0; k < way.Count; k++)
            {
                var (az, ay, w) = way[k];
                var (bz, by, _) = way[Math.Min(k + 1, way.Count - 1)];
                var (cz, cy, _) = way[Math.Max(k - 1, 0)];
                if (k > 0) run += new Vector2(az - cz, ay - cy).Length();
                var n = V(0f, cz - bz, by - cy).Normalized();
                if (n.Y < 0f && n.Z > 0f) n = -n;
                for (int j = 0; j <= across; j++)
                {
                    float u = j * 2f / across - 1f;
                    // (thicker in the middle: it bulges)
                    rows[k, j] = b.Vert(V(x + u * w, ay, az) + n * (0.55f * (1f - u * u)), n, new Color(1f, 1f, 1f, Mathf.Clamp((run - 3f) / 3f, 0f, 1f)), new Vector2(Mathf.Abs(u), run));
                }
                for (int j = 0; j < across && k > 0; j++) { b.Tri(rows[k - 1, j], rows[k - 1, j + 1], rows[k, j + 1]); b.Tri(rows[k - 1, j], rows[k, j + 1], rows[k, j]); }
            }
            // the pool
            var at = V(s * HoldPlan.BasinX, level, HoldPlan.BasinZ);
            int mid = b.Vert(at, Vector3.Up, new Color(0f, 1f, 1f, 0f), Vector2.Zero);
            const int sides = 16;
            var ring = new int[sides];
            for (int k = 0; k < sides; k++) { float a = Mathf.Tau * k / sides; ring[k] = b.Vert(at + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (HoldPlan.BasinR + 0.5f), Vector3.Up, new Color(0f, 1f, 1f, 0f), new Vector2(1f, HoldPlan.BasinR)); }
            for (int k = 0; k < sides; k++) b.Tri(mid, ring[k], ring[(k + 1) % sides]);
            return b.ToMesh();
        }

        /// <summary>An arm of the throne: a rampart along the court with the great bastion at its end, the forge's mouth in the
        /// bastion's front, the basin its metal runs into (the metal itself: Molten).</summary>
        public static void ThroneArm(MeshBuilder b, HoldPlan plan, int s)
        {
            float foot = plan.ArmFoot[s < 0 ? 0 : 1];
            Frus(b, (20.5f, 37f, -24f, 14f, foot), (20.5f, 34.6f, -24f, 14f, 22.6f), Rock, 360 + s, s, 2.8f, 4.2f);
            Plain(b, (20f, 35.2f, -24f, 14f, 21.6f), (19.6f, 35.8f, -24f, 14f, 23.4f), RockD, s, bottom: true);
            Plain(b, (19.4f, 36f, -24f, 14f, 23.4f), (19.4f, 36f, -24f, 14f, 24.6f), RockL, s);
            // the inner face, over the court: buttresses, tall windows between them (x runs along the court, out of the
            // mountain on the right, into it on the left)
            using (Facing(b, s * 20.5f, 0f, s * 90f))
                for (int i = 0; i < 5; i++)
                {
                    float x = s * (-1.6f + i * 5.2f);
                    Rib(b, x, 0.9f, 0f, -1.5f, x, 0.7f, 20.4f, -0.8f, 0.3f, 366 + i);
                    if (i == 4) continue;
                    x += s * 2.6f;
                    Slit(b, x, 13.4f, -0.02f, 1.2f, 6.2f);
                    Gem(b, V(x, 6f, 0f), 1.2f, 1.6f, 0.5f, Bronze);
                }
            // the bastion
            Frus(b, (17.8f, 39.6f, -39.4f, -21.6f, foot), (18.8f, 37.2f, -37.2f, -21.6f, 20f), Rock, 372 + s, s, 2.8f, 4.2f);
            foreach (float x in new[] { 18.6f, 38f })
                Hexa(b, new[] { V(s * (x - 1.5f), foot, -40.6f), V(s * (x + 1.5f), foot, -40.6f), V(s * (x + 1.5f), foot, -36f), V(s * (x - 1.5f), foot, -36f) },
                    new[] { V(s * (x - 1.2f), 20.05f, -38.2f), V(s * (x + 1.2f), 20.05f, -38.2f), V(s * (x + 1.2f), 20.05f, -35f), V(s * (x - 1.2f), 20.05f, -35f) }, RockL, 380, 2.8f, 9f);
            Corbels(b, Mathf.Min(s * 17.4f, s * 38.6f), Mathf.Max(s * 17.4f, s * 38.6f), 21.8f, -37.4f, 384, 1.1f, 1.8f, 1.5f);
            foreach (int yaw in new[] { 90, -90 })
                using (Facing(b, yaw * s > 0 ? s * 18.8f : s * 37.4f, 0f, yaw)) Corbels(b, yaw < 0 ? -38f : 22f, yaw < 0 ? -22f : 38f, 21.8f, 0f, 386, 1.1f, 1.8f, 1.3f);
            Plain(b, (17f, 39f, -39f, -21f, 21.8f), (17f, 39f, -39f, -21f, 23.2f), RockL, s, bottom: true);
            Plain(b, (17.6f, 38.4f, -38.4f, -21.6f, 23.2f), (17.6f, 38.4f, -38.4f, -21.6f, 25.6f), Rock, s);
            Merlons(b, s * 17.8f, -38.2f, s * 38.2f, -38.2f, 25.6f, 390 + s, 1.5f, 1.9f, 0.9f); Merlons(b, s * 38f, -38.2f, s * 38f, -22f, 25.6f, 393 + s, 1.5f, 1.9f, 0.9f); Merlons(b, s * 18f, -38.2f, s * 18f, -22f, 25.6f, 396 + s, 1.5f, 1.9f, 0.9f);
            // its front: windows, a rune on a shield of bronze, the forge's mouth
            float xm = s * EndMid;
            float F(float y) => EndFace(y, foot);
            foreach (float dx in new[] { -6.4f, 6.4f }) { Slit(b, xm + dx, 14.6f, F(14.6f), 1.3f, 4.8f); Slit(b, xm + dx, 5.4f, F(5.4f), 1.3f, 4.8f); }
            b.Cylinder(V(xm, 13.6f, F(13.6f) + 0.4f), V(xm, 13.6f, F(13.6f) - 0.7f), 3.7f, 3.4f, BronzeD, 8, smooth: false);
            b.Cylinder(V(xm, 13.6f, F(13.6f) - 0.6f), V(xm, 13.6f, F(13.6f) - 0.9f), 2.9f, 2.9f, Bronze, 8, smooth: false);
            RuneAt(b, V(xm, 13.6f, F(13.6f) - 1f), 2f, s < 0 ? "rock" : "peak");
            if (s > 0) Crack(b, V(17.8f, foot, -39.4f), V(39.6f, foot, -39.4f), V(37.2f, 20f, -37.2f), V(18.8f, 20f, -37.2f), 0.9f, 0.96f, 0.68f, 0.45f, 397, V(28f, 0f, -30f), 0.5f);
            float z = F(0f) - 0.05f;
            Vector2[] mouth = { new(-3.2f, -4.6f), new(-3.2f, 0.6f), new(-1.7f, 3f), new(1.7f, 3f), new(3.2f, 0.6f), new(3.2f, -4.6f) }, big = { new(-4.6f, -5.6f), new(-4.6f, 1.2f), new(-2.4f, 4.6f), new(2.4f, 4.6f), new(4.6f, 1.2f), new(4.6f, -5.6f) };
            Vector3 heart = V(xm, 0f, z + 3f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 P(Vector2 q, float o) => V(xm + q.X, q.Y, z + o);
                Vector2 a = mouth[i], c = mouth[i + 1], d = big[i + 1], e = big[i];
                Quad(b, P(a, -1.5f), P(c, -1.5f), P(d, -1.5f), P(e, -1.5f), i % 2 == 1 ? BronzeL : Bronze, heart);
                Quad(b, P(d, -1.5f), P(e, -1.5f), P(e, 1f), P(d, 1f), BronzeD, heart);
                var m = (P(a, -0.7f) + P(c, -0.7f)) * 0.5f;
                Quad(b, P(a, -1.5f), P(c, -1.5f), P(c, 0f), P(a, 0f), Deep, m + (m - V(xm, 0f, m.Z)));
                On(b, Mat.Emissive, () => Tri(b, V(xm, -1f, z - 0.3f), P(a, -0.3f), P(c, -0.3f), i is 0 or 4 ? Coal : Ember, heart));
            }
            On(b, Mat.Emissive, () => Tri(b, V(xm, -1f, z - 0.3f), V(xm - 3.2f, -4.6f, z - 0.3f), V(xm + 3.2f, -4.6f, z - 0.3f), Fire, heart));
            foreach (float dx in new[] { -1.6f, 0f, 1.6f }) b.Box(V(xm + dx, 0f, z - 0.8f), V(0.36f, 6.4f, 0.36f), Palette.Iron);
            Plain(b, (xm - 3.6f, xm + 3.6f, z - 3.4f, z + 1f, -7.4f), (xm - 4.4f, xm + 4.4f, z - 4.4f, z + 1f, -4.6f), AshL, bottom: true);
            if (!plan.Pours(s < 0 ? 0 : 1)) return;
            // the basin
            float r = HoldPlan.BasinR, deep = plan.BasinY[s < 0 ? 0 : 1] - plan.BasinFoot[s < 0 ? 0 : 1];
            Color[] rows = { RockD, RockD, RockL };
            b.Turned(V(s * HoldPlan.BasinX, plan.BasinY[s < 0 ? 0 : 1], HoldPlan.BasinZ), new Vector2[] { new(r + 1.1f + 0.14f * (1.7f + deep), -deep), new(r + 1.1f, 1.7f), new(r, 1.8f) }, RockD, 12, 0.2f, 396, i => rows[i], wobble: 0.05f);
        }

        // ---------------------------------------------------------------- the wings

        /// <summary>A stretch of a terrace's wall: battered blocks, buttresses, corbels under battlements, windows.</summary>
        public static void Rampart(MeshBuilder b, HoldWall w, int seed)
        {
            float len = Mathf.Sqrt((w.X1 - w.X0) * (w.X1 - w.X0) + (w.Z1 - w.Z0) * (w.Z1 - w.Z0)), h = w.Y - w.Foot, bat = Mathf.Min(2.2f, h * 0.07f), y = w.Y;
            using var along = b.PushXf(V(w.X0, 0f, w.Z0), Mathf.RadToDeg(Mathf.Atan2(-(w.Z1 - w.Z0), w.X1 - w.X0)));
            Hexa(b, new[] { V(0f, w.Foot, -bat), V(len, w.Foot, -bat), V(len, w.Foot, 4.5f), V(0f, w.Foot, 4.5f) }, new[] { V(0f, y - 0.05f, 0f), V(len, y - 0.05f, 0f), V(len, y - 0.05f, 4.5f), V(0f, y - 0.05f, 4.5f) }, Rock, seed, 2.6f, 3.8f);
            int n = Math.Max(1, Mathf.RoundToInt(len / 7.5f));
            for (int i = 0; i <= n; i++) Rib(b, len * i / n, 1.2f, w.Foot, -bat - 1.3f, len * i / n, 0.9f, y - 1.4f, -0.9f, 0.5f, seed + 7 + i, 2.6f);
            Corbels(b, 0f, len, y, 0f, seed + 20, 0.9f, 1.5f, 1.2f);
            Plain(b, (0f, len, -1.3f, 4.5f, y), (0f, len, -1.3f, 4.5f, y + 0.9f), RockL, bottom: true);
            Merlons(b, 0f, -0.8f, len, -0.8f, y + 0.9f, seed + 21, 1.4f, 1.8f, 0.8f);
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 3; k++)
                {
                    float yy = y - 5.5f - k * 7f;
                    if (yy > w.Foot + 6f) Slit(b, len * (i + 0.5f) / n, yy, -bat * (y - yy) / h, 1.1f, 3.8f);
                }
        }

        /// <summary>A hall on a terrace: buttresses, tall windows, a steep roof of stone slabs stepping up to its ridge.</summary>
        public static void Hall(MeshBuilder b, HoldHall h, int seed)
        {
            float x = h.X, z = h.Z, hw = h.HalfL, hd = h.HalfD, y = h.Y, eaves = y + h.Wall;
            Frus(b, Round(x, z, hw, hd, y), Round(x, z, hw - 0.3f, hd - 0.3f, eaves), Rock, seed, course: 2.2f, block: 3.2f);
            int n = Math.Max(2, Mathf.RoundToInt(hw * 2f / 4.6f));
            for (int i = 0; i <= n; i++)
            {
                float xx = x - hw + 2f * hw * i / n;
                Plain(b, (xx - 0.8f, xx + 0.8f, z - hd - 1.1f, z - hd + 0.5f, y), (xx - 0.6f, xx + 0.6f, z - hd - 0.5f, z - hd + 0.5f, eaves - 0.06f), RockL);
            }
            for (int i = 0; i < n; i++) Slit(b, x - hw + 2f * hw * (i + 0.5f) / n, y + h.Wall * 0.5f, z - hd + 0.1f, 1.3f, h.Wall * 0.6f);
            const int m = 4;
            var under = V(x, eaves - 4f, z);
            for (int k = 0; k < m; k++)
            {
                float o0 = 1f - k / (float)m, o1 = 1f - (k + 1f) / m, y0 = eaves + h.Roof * k / m - 0.2f, y1 = y0 + h.Roof / m + 0.5f, xa = x - hw - 0.6f, xb = x + hw + 0.6f;
                foreach (int sz in Sides)
                {
                    float za = z + sz * (hd * o0 + 0.9f), zb = z + sz * hd * o1, zc = z + sz * hd * o0;
                    Quad(b, V(xa, y0, za), V(xb, y0, za), V(xb, y1, zb), V(xa, y1, zb), Shade(RockD, 0.05f * (k % 2)), under);
                    Quad(b, V(xa, y0, za), V(xb, y0, za), V(xb, y0, zc), V(xa, y0, zc), Deep, V(x, y0 + 5f, z + sz * hd * 0.5f));
                }
            }
            foreach (int sx in Sides)
            {
                Tri(b, V(x + sx * (hw + 0.1f), eaves, z - hd), V(x + sx * (hw + 0.1f), eaves, z + hd), V(x + sx * (hw + 0.1f), eaves + h.Roof, z), Rock, under);
                using (Facing(b, x + sx * (hw + 0.1f), z, -sx * 90f)) RuneAt(b, V(0f, eaves + h.Roof * 0.36f, -0.06f), 1.3f, "hearth");
            }
        }

        /// <summary>The walls, towers and halls of one wing.</summary>
        public static void Wing(MeshBuilder b, HoldPlan plan, int s)
        {
            // (paved: the ground under it may lie lower)
            foreach (var w in DwarfHold.Wards)
            {
                if (w.X0 * s < 0f) continue;
                const int nx = 6, nz = 6;
                float z0 = w.Z0 + 4f, dx = (w.X1 - w.X0) / nx, dz = (w.Z1 - z0) / nz;
                Plain(b, (w.X0 + 0.05f, w.X1 - 0.05f, z0, w.Z1, w.Y - 1.2f), (w.X0 + 0.05f, w.X1 - 0.05f, z0, w.Z1, w.Y + 0.05f), RockD);
                for (int j = 0; j < nz && !solid; j++)
                    for (int i = 0; i < nx; i++)
                        b.Box(V(w.X0 + dx * (i + 0.5f), w.Y + 0.06f, z0 + dz * (j + 0.5f)), V(dx - 0.12f, 0.1f, dz - 0.12f), Shade(Ash, (H(690 + s, j * nx + i) - 0.5f) * 0.16f), bottom: false);
            }
            for (int i = 0; i < plan.Walls.Count; i++) if (plan.Walls[i].X0 * s > 0f) Rampart(b, plan.Walls[i], 500 + i * 30);
            for (int i = 0; i < plan.Bastions.Count; i++) { var k = plan.Bastions[i]; if (k.X * s > 0f) Keep(b, k.X, k.Z, k.Half, k.Foot, k.Top, 620 + i * 30, k.Tiers); }
            for (int i = 0; i < plan.Halls.Count; i++) if (plan.Halls[i].X * s > 0f) Hall(b, plan.Halls[i], 700 + i);
        }

        // ---------------------------------------------------------------- the wardens

        /// <summary>A stone dwarf on guard, twelve metres tall: a square helmet with a crest, a beard in locks to his belt, both
        /// hands on the head of an axe grounded before him.</summary>
        static void Warden(MeshBuilder b, int seed)
        {
            foreach (int s in Sides)
            {
                Plain(b, (0.35f, 2.3f, -2.2f, 1f, 0f), (0.5f, 2.1f, -1.5f, 1f, 1.5f), AshD, s); Frus(b, (0.4f, 2.2f, -1.3f, 1.1f, 1.4f), (0.3f, 2.3f, -1.4f, 1.2f, 3f), Ash, seed + s, s, 1.6f, 3f);
                Frus(b, (1.7f, 4.1f, -1.8f, 1.6f, 6f), (1.7f, 3.4f, -1f, 1.3f, 8f), AshL, seed + 2 + s, s, 1.1f, 2f, bottom: true); Plain(b, (1.6f, 4.2f, -1.95f, 1.7f, 5.8f), (1.6f, 4.2f, -1.95f, 1.7f, 6.2f), Bronze, s, bottom: true);
                b.Limb(new[] { V(s * 3.1f, 6.2f, -0.3f), V(s * 3f, 4.6f, -1f), V(s * 0.5f, 5.3f, -2.7f) }, new[] { 0.95f, 0.85f, 0.7f }, Ash, 6, 0f, seed + 4 + s, twist: 0f);
                Plain(b, (0.05f, 1f, -3.5f, -2.3f, 4.7f), (0.05f, 0.9f, -3.4f, -2.3f, 5.9f), AshL, s, bottom: true);
                // brow, eye, cheek plate, moustache
                Hexa(b, new[] { V(0f, 8.55f, -2f), V(s * 1.6f, 8.8f, -1.8f), V(s * 1.6f, 8.8f, -1f), V(0f, 8.55f, -1f) }, new[] { V(0f, 9.05f, -2f), V(s * 1.7f, 9.35f, -1.8f), V(s * 1.7f, 9.35f, -1f), V(0f, 9.05f, -1f) }, AshL, seed, 9f, 9f, bottom: true);
                Quad(b, V(s * 0.4f, 8.15f, -1.63f), V(s * 1.3f, 8.3f, -1.6f), V(s * 1.3f, 8.85f, -1.6f), V(s * 0.4f, 8.65f, -1.63f), Deep, V(s, 8.4f, 2f)); Plain(b, (1.3f, 1.85f, -1.5f, 1f, 7f), (1.35f, 1.9f, -1.8f, 1f, 9.5f), AshD, s, bottom: true);
                b.Limb(new[] { V(s * 0.1f, 7.55f, -2.1f), V(s * 1f, 7.2f, -2.3f), V(s * 1.9f, 6.7f, -2f), V(s * 2.3f, 7f, -1.8f) }, new[] { 0.42f, 0.46f, 0.3f, 0.05f }, AshL, 5, 0f, seed + 9, twist: 0f);
            }
            Frus(b, (-2.4f, 2.4f, -1.6f, 1.5f, 2.8f), (-2f, 2f, -1.3f, 1.5f, 4.4f), AshD, seed + 10, course: 1.6f, block: 1.6f, bottom: true); Plain(b, (-2.2f, 2.2f, -1.55f, 1.6f, 4.3f), (-2.2f, 2.2f, -1.55f, 1.6f, 5f), Bronze, top: BronzeL, bottom: true);
            Frus(b, (-2f, 2f, -1.2f, 1.5f, 4.9f), (-2.7f, 2.7f, -1.4f, 1.6f, 7.4f), Ash, seed + 12, course: 1.3f, block: 1.8f);
            Frus(b, (-1.35f, 1.35f, -1.5f, 1.2f, 7f), (-1.45f, 1.45f, -1.6f, 1.2f, 9.2f), Ash, seed + 14, course: 3f, block: 3f); Plain(b, (-0.42f, 0.42f, -2.5f, -1.4f, 7.55f), (-0.22f, 0.22f, -1.9f, -1.4f, 8.8f), AshL, bottom: true);
            for (int i = -2; i <= 2; i++) { int a = Math.Abs(i); Strand(b, V(i * 0.52f, 7.4f, -1.7f + 0.1f * a), V(i * 0.34f, 4.5f + 0.5f * a, -2.3f + 0.12f * a), 0.36f, 0.26f, 0.4f, i % 2 != 0 ? AshL : Ash, seed + 20 + i); }
            Frus(b, (-1.95f, 1.95f, -2f, 1.5f, 9.2f), (-1.9f, 1.9f, -2f, 1.5f, 9.9f), Bronze, seed + 15, course: 3f, block: 9f, bottom: true); Frus(b, (-1.8f, 1.8f, -1.85f, 1.4f, 9.9f), (-0.9f, 0.9f, -0.9f, 0.8f, 11.4f), Ash, seed + 16, course: 1.4f, block: 2f);
            Plain(b, (-0.2f, 0.2f, -2.1f, 1.6f, 9.6f), (-0.2f, 0.2f, -1.1f, 1.1f, 12f), BronzeL);
            // the axe, its head on the ground
            b.Cylinder(V(0f, 0.3f, -2.95f), V(0f, 6.2f, -2.95f), 0.26f, 0.24f, AshD, 6, smooth: false); b.Turned(V(0f, 0f, -2.95f), new Vector2[] { new(0.26f, 6f), new(0.55f, 6.3f), new(0f, 7f) }, Bronze, 6, 0.2f, seed);
            foreach (int s in Sides)
            {
                Vector3[] q = { V(0f, 0.5f, -2.95f), V(0f, 2.5f, -2.95f), V(s * 1.7f, 3.1f, -2.95f), V(s * 2.2f, 1.6f, -2.95f), V(s * 1.7f, 0.1f, -2.95f) };
                foreach (float dz in new[] { -0.22f, 0.22f })
                    for (int i = 1; i <= 3; i++)
                        Tri(b, q[0] + V(0f, 0f, dz), q[i] + V(0f, 0f, dz * (i == 1 ? 1f : 0.3f)), q[i + 1] + V(0f, 0f, dz * 0.3f), i != 2 ? AshL : AshL.Lightened(0.12f), V(s, 1.5f, -2.95f - dz * 8f));
            }
        }
    }
}
