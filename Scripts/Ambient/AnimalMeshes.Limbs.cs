// The legs of the farm animals, the goat, the bear and the dog (tools/blender_sketch/beastgait.py mirrors them): one limb a leg,
// round its joints (Model/BeastFrame.cs's plan of the animal), from inside the trunk down to over the foot, part of one mesh with
// the body; and which bones each point of that mesh goes along with, so a knee bends and the back does (Art/BoneMesh.cs).
using System;
using Godot;
using Hearthwick.Ambient.Model;
using Hearthwick.Art;

namespace Hearthwick.Ambient
{
    public static partial class AnimalMeshes
    {
        // how much deeper than wide a leg is at each of the plan's widths, and how far back its flesh lies there (in half widths):
        // the thigh's mass behind the stifle, the point of the hock behind the hock
        static readonly float[] ForeDeep = { 1.2f, 1.22f, 1.2f, 1.12f, 1.07f, 1.1f, 1.08f, 1.08f, 1.05f }, HindDeep = { 1.35f, 1.4f, 1.42f, 1.3f, 1.25f, 1.28f, 1.14f, 1.08f, 1.05f };
        static readonly float[] ForeBack = { 0f, 0f, -0.05f, -0.1f, 0f, -0.08f, 0f, 0f, 0f }, HindBack = { 0.1f, 0.15f, 0.42f, 0.55f, 0.22f, 0.14f, 0.05f, 0f, 0f };

        /// <summary>A leg of an animal: rows of (y, z, half width, half depth) down its joints, in the body mesh's own frame (whose
        /// origin is the body's middle).</summary>
        sealed class Limb
        {
            public readonly BeastPlan Plan;
            public readonly int Leg;
            /// <summary>Where it stands (x), and the middle of the foot (z).</summary>
            public readonly float X, FootZ;
            readonly float[][] rows;

            public Limb(BeastPlan plan, int leg)
            {
                Plan = plan; Leg = leg; X = plan.X(leg);
                bool fore = leg < 2; var J = plan.Joints(leg);
                float[] w = fore ? plan.ForeW : plan.HindW, deep = fore ? ForeDeep : HindDeep, back = fore ? ForeBack : HindBack;
                (float Y, float Z) M(int i, float t) => (Mathf.Lerp(J[i].Y, J[i + 1].Y, t), Mathf.Lerp(J[i].Z, J[i + 1].Z, t));
                var c = new[] { M(0, -0.42f), J[0], M(0, 0.55f), M(1, 0.1f), M(1, 0.55f), J[2], M(2, 0.5f), J[3], M(3, 0.42f) };
                c[0].Z = J[0].Z - 0.1f * (J[1].Z - J[0].Z);
                var keys = new float[10][];
                for (int i = 0; i < 9; i++) keys[i + 1] = new[] { c[i].Y - plan.Body, c[i].Z + back[i] * w[i], w[i], w[i] * deep[i] };
                keys[0] = new[] { keys[1][0] + w[0] * 0.5f, keys[1][1], 0.004f, 0.004f };
                rows = Smooth(keys, Rich ? 27 : 14);
                FootZ = c[8].Z;
            }

            /// <summary>Its middle and how thick it is at a height over the ground.</summary>
            public (float Z, float W, float D) At(float y)
            {
                y -= Plan.Body;
                int i = 1;
                while (i < rows.Length - 1 && rows[i][0] > y) i++;
                float f = C01((rows[i - 1][0] - y) / Mathf.Max(1e-4f, rows[i - 1][0] - rows[i][0]));
                return (Mathf.Lerp(rows[i - 1][1], rows[i][1], f), Mathf.Lerp(rows[i - 1][2], rows[i][2], f), Mathf.Lerp(rows[i - 1][3], rows[i][3], f));
            }

            /// <summary>col: by the place on it (the body mesh's frame).</summary>
            public void Build(MeshBuilder b, Func<Vector3, Color> col, int seg = 14)
            {
                if (!Rich) seg = Math.Max(7, seg * 2 / 3);
                var g = new Vector3[rows.Length, seg];
                for (int i = 0; i < rows.Length; i++)
                    for (int j = 0; j < seg; j++)
                    {
                        float a = Mathf.Tau * j / seg, x = Mathf.Cos(a), z = Mathf.Sin(a);
                        g[i, j] = V(X + Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.92f) * rows[i][2], rows[i][0], rows[i][1] + Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.92f) * rows[i][3]);
                    }
                b.Grid(g, Colors.White, true, (i, j) => col(g[i, j]), (i, j) => V(X, rows[i][0], rows[i][1]));
            }

            /// <summary>A ring of locks round it, hanging from a height over the ground.</summary>
            public void Hang(MeshBuilder b, float y, int n, float len, float w, Color c, int seed, float lift)
            {
                var (z, rx, rz) = At(y);
                using (b.PushXf(V(X, 0f, z))) Cuff(b, y - Plan.Body, rx * 0.96f, rz * 0.96f, n, len, w, c, seed, lift);
            }

            /// <summary>A cloven hoof under it, r half as wide.</summary>
            public void Cloven(MeshBuilder b, float r, Color c)
            {
                using (b.PushXf(V(X, 0f, FootZ - 0.02f * r))) Hoof(b, 0.68f * Plan.Joints(Leg)[3].Y - Plan.Body, -Plan.Body, r, c);
            }

            /// <summary>A paw under it: a broad foot, four toes, a claw on each.</summary>
            public void Paw(MeshBuilder b, float r, Color c, Color claw, float claws = 1f)
            {
                using (b.PushXf(V(X, -Plan.Body, Plan.Joints(Leg)[4].Z)))
                {
                    b.Ellipsoid(V(0, r * 0.6f, r * 0.45f), V(r * 1.05f, r * 0.62f, r * 1.32f), c, 8, 14);
                    for (int k = 0; k < 4; k++)
                    {
                        float q = k - 1.5f, z = -r * (0.55f - 0.2f * Mathf.Abs(q)), x = q * r * 0.5f;
                        b.Ellipsoid(V(x, r * 0.42f, z), V(r * 0.29f, r * 0.4f, r * 0.46f), c, 6, 9);
                        float s = r * claws;
                        using (b.Of(Finish.Gloss)) b.Sweep(new[] { V(x * 1.04f, r * 0.34f, z - r * 0.36f), V(x * 1.06f, r * 0.3f, z - r * 0.38f - s * 0.2f), V(x * 1.08f, r * 0.1f, z - r * 0.38f - s * 0.38f) },
                            new[] { r * 0.1f, r * 0.085f, 0f }, new[] { r * 0.1f, r * 0.085f, 0f }, claw, 6);
                    }
                }
            }

            /// <summary>Which bones its points go along with: each joint across the plane that halves its bend, its top with the trunk.</summary>
            public MeshBuilder.Bones Bones(Vector3 p)
            {
                bool fore = Leg < 2; var J = Plan.Joints(Leg); float[] w = fore ? Plan.ForeW : Plan.HindW;
                float y = p.Y + Plan.Body, z = p.Z;
                float Past(int j, float r)
                {
                    Vector2 a = new(J[j].Y - J[j - 1].Y, J[j].Z - J[j - 1].Z), c = new(J[j + 1].Y - J[j].Y, J[j + 1].Z - J[j].Z), u = (a.Normalized() + c.Normalized()).Normalized();
                    return Step01(((y - J[j].Y) * u.X + (z - J[j].Z) * u.Y) / r + 0.5f);
                }
                float top = Step01((y - J[0].Y + 0.1f * w[1]) / (w[1] * 1.3f)), s1 = Past(1, w[3] * 1.7f), s2 = Past(2, w[5] * 1.35f), s3 = Past(3, w[7] * 0.7f), k = 1f - top;
                Span<float> v = stackalloc float[BeastFrame.Count];
                int b = BeastFrame.Leg0 + 4 * Leg;
                v[fore ? BeastFrame.Chest : BeastFrame.Croup] = top;
                v[b] = k * (1f - s1); v[b + 1] = k * s1 * (1f - s2); v[b + 2] = k * s1 * s2 * (1f - s3); v[b + 3] = k * s1 * s2 * s3;
                return MeshBuilder.Bones.Of(v);
            }
        }

        /// <summary>The trunk's points: the croup behind, the chest before, the loin between them.</summary>
        static MeshBuilder.Bones TrunkBones(BeastPlan plan, Vector3 p)
        {
            float h = Step01((p.Z / plan.Hind[0].Z - 0.1f) / 0.9f), f = Step01((p.Z / plan.Fore[0].Z - 0.1f) / 0.9f);
            Span<float> v = stackalloc float[3];
            v[BeastFrame.Loin] = 1f - h - f; v[BeastFrame.Croup] = h; v[BeastFrame.Chest] = f;
            return MeshBuilder.Bones.Of(v);
        }

        /// <summary>Has a body built so far bend at the loin, and stands it on its four legs.</summary>
        static void Legs(MeshBuilder b, BeastPlan plan, Action<Limb> dress)
        {
            b.Skin(p => TrunkBones(plan, p));
            for (int l = 0; l < 4; l++)
            {
                var limb = new Limb(plan, l);
                dress(limb);
                b.Skin(limb.Bones);
            }
        }
    }
}
