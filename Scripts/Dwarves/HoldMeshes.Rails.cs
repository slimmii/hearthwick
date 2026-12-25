// The mine's rails and the cart one rides in (Model/MinePlan.Rails.cs says where they lie, MineFeature.Rails.cs lays them and rides).
// Sketched in tools/blender_sketch/dwarfmine.py (view ride).
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves.Model;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        /// <summary>Rails and sleepers along a way on the floor.</summary>
        internal static void Rails(MeshBuilder b, MineWay way, bool sleepers = true, float lift = 0f)
        {
            if (solid || way.Points.Count < 2) return;
            // (a straight stretch is its two ends)
            var p = new List<Vector3>();
            foreach (var (x, y, z) in way.Points)
            {
                var q = V(x, y + lift, z);
                if (p.Count > 1 && (p[^1] - p[^2]).Normalized().Dot((q - p[^1]).Normalized()) > 0.99995f) p[^1] = q; else p.Add(q);
            }
            Vector3 Side(int i) { var t = p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]; return V(t.Z, 0f, -t.X).Normalized(); }
            float d = 0.25f;
            for (int i = 0; i + 1 < p.Count; i++)
            {
                Vector3 s0 = Side(i), s1 = Side(i + 1);
                foreach (int q in Sides)
                {
                    b.Beam(p[i] + s0 * (0.41f * q) + V(0f, 0.115f, 0f), p[i + 1] + s1 * (0.41f * q) + V(0f, 0.115f, 0f), 0.06f, 0.1f, Iron);
                    b.Beam(p[i] + s0 * (0.41f * q) + V(0f, 0.17f, 0f), p[i + 1] + s1 * (0.41f * q) + V(0f, 0.17f, 0f), 0.034f, 0.02f, Steel);
                }
                float l = p[i].DistanceTo(p[i + 1]);
                for (; sleepers && d < l; d += 0.5f)
                {
                    var o = p[i].Lerp(p[i + 1], d / l); var s = s0.Lerp(s1, d / l);
                    float h = H((int)(o.X * 97f + o.Z * 31f), 3);
                    float up = 0.041f + 0.012f * h;      // (where two ways meet their sleepers lie over each other)
                    b.Beam(o - s * (0.56f + 0.05f * h) + V(0f, up, 0f), o + s * (0.61f - 0.05f * h) + V(0f, up, 0f), 0.17f, 0.08f, Shade(WoodD, (h - 0.5f) * 0.24f));
                }
                d -= l;
            }
        }

        /// <summary>What a cart stops at where the rails end: across them, looking along -Z.</summary>
        internal static void Bumper(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                b.Beam(V(s * 0.41f, 0f, 0f), V(s * 0.41f, 0.52f, 0f), 0.12f, 0.12f, WoodD);
                if (solid) continue;
                b.Beam(V(s * 0.41f, 0.06f, 0.4f), V(s * 0.41f, 0.42f, 0.04f), 0.08f, 0.08f, WoodD);
                b.Sphere(V(s * 0.41f, 0.42f, -0.12f), 0.035f, Gold, 5, 7);
            }
            b.Beam(V(-0.62f, 0.42f, -0.05f), V(0.62f, 0.42f, -0.05f), 0.16f, 0.12f, RedC);
        }

        /// <summary>The top of the cushion one sits on, in the cart's own frame.</summary>
        internal static readonly Vector3 CartSeat = V(0f, 0.41f, 0.17f);
        internal const float CartWheel = 0.145f, CartAxle = 0.33f;

        /// <summary>The cart one rides in, looking along -Z: a tub of boards bound in iron, short enough for the bends, a cushion, a brake, a lantern.</summary>
        internal static void RideCart(MeshBuilder b)
        {
            static Vector3 L(int x, int z, float t) => V(x * (0.35f + 0.13f * t), 0.27f + 0.5f * t, z * (0.44f + 0.14f * t));
            var c = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            var mid = V(0f, 0.5f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var ((ax, az), (cx, cz)) = (c[i], c[(i + 1) % 4]);
                var o = V((ax + cx) / 2f, 0f, (az + cz) / 2f);
                for (int k = 0; k < 3; k++)
                {
                    float t0 = k / 3f + 0.02f, t1 = (k + 1) / 3f - 0.02f, th = 0.02f + 0.012f * H(i, k);
                    Vector3 q0 = L(ax, az, t0), q1 = L(cx, cz, t0), q2 = L(cx, cz, t1), q3 = L(ax, az, t1);
                    var w = Shade((i + k) % 2 == 0 ? WoodM : WoodL, (H(i * 3 + k, 5) - 0.5f) * 0.16f);
                    Quad(b, q0 + o * th, q1 + o * th, q2 + o * th, q3 + o * th, w, mid);
                    Quad(b, q0 - o * th, q1 - o * th, q2 - o * th, q3 - o * th, w.Darkened(0.25f), mid + o * 3f);
                }
                b.Beam(L(ax, az, -0.05f), L(ax, az, 1.04f), 0.075f, 0.075f, Iron);
                b.Beam(L(ax, az, 1f), L(cx, cz, 1f), 0.07f, 0.06f, Bronze);
                b.Sphere(L(ax, az, 1.1f), 0.05f, Gold, 6, 8);
                if (Fittings.Rich) foreach (float t in new[] { 0.17f, 0.83f }) foreach (float u in new[] { 0.14f, 0.86f }) b.Sphere(L(ax, az, t).Lerp(L(cx, cz, t), u) + o * 0.035f, 0.02f, Gold, 4, 6);
            }
            b.Box(V(0f, 0.27f, 0f), V(0.74f, 0.06f, 0.92f), WoodD); b.Box(V(0f, 0.215f, 0f), V(0.4f, 0.07f, 1.06f), Iron);
            using (b.Of(Finish.Cloth)) b.RoundBox(V(0f, 0.355f, 0.2f), V(0.6f, 0.12f, 0.4f), 0.045f, RedC);
            b.Cylinder(V(0f, 0.55f, -0.535f), V(0f, 0.55f, -0.585f), 0.13f, 0.13f, Bronze, 10);
            b.Beam(V(0f, 0.47f, -0.6f), V(0f, 0.63f, -0.6f), 0.025f, 0.02f, Gold); b.Beam(V(0f, 0.61f, -0.6f), V(0.06f, 0.55f, -0.6f), 0.025f, 0.02f, Gold); b.Beam(V(0f, 0.57f, -0.6f), V(0.06f, 0.51f, -0.6f), 0.025f, 0.02f, Gold);
            b.Beam(V(0.52f, 0.3f, 0.05f), V(0.6f, 0.98f, -0.1f), 0.04f, 0.05f, Iron); b.Sphere(V(0.605f, 1f, -0.105f), 0.05f, RedC, 6, 8);
            Lantern(b, V(-0.34f, 0.79f, -0.6f), 0.45f);
        }

        /// <summary>One of its axles with the wheels on it (they go round).</summary>
        internal static void CartWheels(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                b.Cylinder(V(s * 0.36f, 0f, 0f), V(s * 0.45f, 0f, 0f), CartWheel, CartWheel, Iron, 12); b.Cylinder(V(s * 0.34f, 0f, 0f), V(s * 0.37f, 0f, 0f), 0.175f, 0.175f, Iron, 12);
                b.Cylinder(V(s * 0.45f, 0f, 0f), V(s * 0.48f, 0f, 0f), 0.06f, 0.045f, Gold, 6);
                b.Beam(V(s * 0.455f, -0.11f, 0f), V(s * 0.455f, 0.11f, 0f), 0.025f, 0.02f, Steel);
            }
        }
    }
}
