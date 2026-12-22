// The Crystal of the Sea and the giant clam it lies in (sketched in tools/blender_sketch/seacrystal.py): a six-sided
// spindle of sea-blue crystal with small shards round its foot, held in a cup of coral with three pearls; the clam two
// ribbed shells with a wavy lip, pearly inside, a ruffled mantle along the rim and a cushion the crystal stands on.
// Metres, y up. The crystal stands on y = 0. The clam opens along -Z and lies on y = 0; its upper shell is a mesh of its
// own, hinged at Hinge (turned up by Open when it gapes).
using System;
using System.Linq;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Diving
{
    public static class SeaCrystalMeshes
    {
        static readonly Color Deep = Palette.Hex("#1f8fb5"), Sea = Palette.Hex("#45c8d8"), Pale = Palette.Hex("#c9fbf2");
        static readonly Color Coral = Palette.Hex("#f2806b"), CoralTip = Palette.Hex("#ffc2a8"), Pearl = Palette.Hex("#fdf3ea");
        static readonly Color Shell = Palette.Hex("#cbb79e"), ShellDark = Palette.Hex("#8d7564"), Nacre = Palette.Hex("#f8eaee"), NacreDeep = Palette.Hex("#c9b4dc");
        static readonly Color Mantle = Palette.Hex("#7650c4"), MantleTip = Palette.Hex("#38c0cc"), MantleBand = Palette.Hex("#3b7fd0"), MantleEye = Palette.Hex("#7ff2e0");

        /// <summary>Where the shells hinge, how far the upper one gapes (radians), and where the crystal stands, in the
        /// clam's own frame.</summary>
        public static readonly Vector3 Hinge = new(0f, 0.25f, 0.3f);
        public const float Open = 1.15f;
        static readonly Vector3 Seat = new(0f, -0.14f, -0.3f);
        public static Vector3 CrystalAt => Hinge + Seat;

        static ArrayMesh crystal, lower, upper;
        static ShaderMaterial glow;

        /// <summary>The crystal's own material: it shines a little of itself, more at night.</summary>
        public static ShaderMaterial Glow
        {
            get
            {
                if (glow != null) return glow;
                glow = new ShaderMaterial { Shader = Mat.ToonShader };
                glow.SetShaderParameter(Names.Of("rim"), 0.7f);
                glow.SetShaderParameter(Names.Of("emission"), new Color(0.05f, 0.3f, 0.36f));
                glow.SetShaderParameter(Names.Of("night_emission"), 0.4f);
                return glow;
            }
        }

        static float H(int a, int b) => Faceted.H(a, b);
        static Vector3 Round(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));

        public static Node3D NewCrystal()
        {
            var n = new Node3D { Name = "SeaCrystal" };
            n.AddChild(new MeshInstance3D { Mesh = crystal ??= BuildCrystal() });
            return n;
        }

        /// <summary>The same to look at in the bag's own light: not shining, so its faces show.</summary>
        public static Node3D NewCrystalInHand()
        {
            var n = NewCrystal();
            n.GetChild<MeshInstance3D>(0).SetSurfaceOverrideMaterial(0, Mat.Toon);
            return n;
        }

        public static MeshInstance3D NewLower() => new() { Name = "Lower", Mesh = lower ??= BuildLower() };
        public static MeshInstance3D NewUpper() => new() { Name = "Upper", Mesh = upper ??= BuildUpper() };

        static ArrayMesh BuildCrystal()
        {
            var b = new MeshBuilder(Glow);
            var rows = new Vector2[] { new(0.03f, 0.02f), new(0.075f, 0.10f), new(0.088f, 0.17f), new(0.07f, 0.33f), new(0f, 0.46f) };
            var cols = new[] { Deep, Deep, Sea, Sea, Pale };
            b.Turned(Vector3.Zero, rows, Sea, 6, 0.12f, 801, i => cols[i], null, 0.12f);
            for (int k = 0; k < 5; k++)
            {
                var d = Round(Mathf.Tau * k / 5f + 0.5f);
                var foot = d * 0.05f + Vector3.Up * 0.03f;
                var tip = d * (0.12f + 0.05f * H(812, k)) + Vector3.Up * (0.13f + 0.09f * H(811, k));
                b.Limb(new[] { foot, foot.Lerp(tip, 0.55f), tip }, new[] { 0.02f, 0.026f, 0f }, k % 2 == 1 ? Sea : Deep, 5, 0.15f, 820 + k);
            }
            b.Use(Mat.Toon);
            for (int k = 0; k < 6; k++)   // the coral cup: forked fingers
            {
                var d = Round(Mathf.Tau * k / 6f);
                var side = new Vector3(-d.Z, 0f, d.X);
                Vector3 p0 = d * 0.03f + Vector3.Up * 0.005f, p1 = d * 0.10f + Vector3.Up * 0.03f;
                var p2 = d * (0.125f + 0.02f * H(831, k)) + Vector3.Up * (0.10f + 0.03f * H(832, k));
                b.Limb(new[] { p0, p1, p2 }, new[] { 0.022f, 0.019f, 0.009f }, Coral, 5, 0.45f, 840 + k, CoralTip, CoralTip);
                b.Limb(new[] { p1, p1 + d * 0.025f + side * (k % 2 == 1 ? 0.03f : -0.03f) + Vector3.Up * 0.045f }, new[] { 0.014f, 0.007f }, Coral, 5, 0.45f, 850 + k, CoralTip, CoralTip);
            }
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Tau * k / 3f + 0.5f;
                b.Lump(new Vector3(Mathf.Cos(a) * 0.105f, 0.052f, Mathf.Sin(a) * 0.105f), 0.02f, Pearl, 860 + k, 1, 0.03f, 0.8f);
            }
            return b.ToMesh();
        }

        // ---- the clam (tools/blender_sketch/catchlook.py)

        const float R = 0.72f, Bowl = 0.27f, Fan = 1.5f, Folds = 4.5f, Thick = 0.055f;
        static readonly bool Rich = Fittings.Rich;
        /// <summary>A point inside the shells, between the valves: the outside faces away from it, the inside toward it.</summary>
        static readonly Vector3 Middle = new(0f, 0.12f, -0.36f);

        /// <summary>A point of the lower shell (the hinge at the origin): u across the fan (-1..1), v from the hinge (0) to
        /// the lip (1). Five deep folds run out in a zigzag lip.</summary>
        static Vector3 Valve(float u, float v, bool inner)
        {
            float a = u * Fan, f = Mathf.Cos(u * Folds * Mathf.Pi), fold = Mathf.Sign(f) * Mathf.Pow(Mathf.Abs(f), 0.75f), back = Mathf.Max(0f, 1f - v);
            float rad = R * v * (1f - 0.16f * u * u) * (1f + 0.075f * fold * v * v);
            float y = -Bowl * Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Min(v, 1.02f), 0.72f)) * (1f - 0.35f * u * u) + fold * 0.075f * Mathf.Pow(v, 1.6f);
            return new Vector3(Mathf.Sin(a) * rad * 1.12f + u * 0.3f * Mathf.Pow(back, 1.5f), y + (inner ? Thick * (1f - 0.25f * v) : 0f), -Mathf.Cos(a) * rad + 0.05f * back * back * (1f - u * u));
        }

        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 toward, Color c0, Color c1, Color c2)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            if (n.Dot(toward) < 0f) n = -n;
            b.Tri(b.Vert(p0, n, c0, Vector2.Zero), b.Vert(p1, n, c1, Vector2.Zero), b.Vert(p2, n, c2, Vector2.Zero));
        }

        static float Crest(float u) => 0.5f + 0.5f * Mathf.Cos(u * Folds * Mathf.Pi);

        static void AddShell(MeshBuilder b, int seed)
        {
            int U = Rich ? 45 : 18, W = Rich ? 9 : 5;
            foreach (bool inner in new[] { false, true })
                using (b.Of(inner ? Finish.Gloss : Finish.Stone))
                    for (int j = 0; j < W; j++)
                        for (int i = 0; i < U; i++)
                        {
                            float u = (i + 0.5f) / U * 2f - 1f, v = (j + 0.5f) / W, crest = Crest(u);
                            var col = inner ? NacreDeep.Lerp(Nacre, Mathf.Min(1f, v * 0.8f + 0.3f * crest)) : ShellDark.Lerp(Shell, 0.15f + 0.85f * crest);
                            float s = inner ? 0f : (j % 2 == 1 ? 0.07f : -0.05f) + 0.05f * (H(seed + j, i) - 0.5f);   // (growth bands)
                            col = s >= 0f ? col.Lightened(s) : col.Darkened(-s);
                            Vector3 P(int di, int dj) => Valve((i + di) / (float)U * 2f - 1f, Mathf.Pow((j + dj) / (float)W, 0.85f), inner);
                            Vector3 p00 = P(0, 0), p10 = P(1, 0), p11 = P(1, 1), p01 = P(0, 1);
                            var to = inner ? Middle - (p00 + p11) * 0.5f : (p00 + p11) * 0.5f - Middle;
                            Face(b, p00, p10, p11, to, col, col, col);
                            Face(b, p00, p11, p01, to, col, col, col);
                        }
            var lip = Nacre.Lightened(0.2f);
            for (int i = 0; i < U; i++)   // the lip between outside and inside
            {
                float u0 = i / (float)U * 2f - 1f, u1 = (i + 1) / (float)U * 2f - 1f;
                Vector3 a = Valve(u0, 1f, false), c = Valve(u1, 1f, false), d = Valve(u1, 1f, true), e = Valve(u0, 1f, true);
                var to = new Vector3(a.X, 0.2f, a.Z);
                Face(b, a, c, d, to, lip, lip, lip);
                Face(b, a, d, e, to, lip, lip, lip);
            }
            if (!Rich) return;
            // rows of frilled scales stand up along each rib
            var across = new[] { -1f, -0.6f, -0.2f, 0.2f, 0.6f, 1f };
            using (b.Of(Finish.Stone))
                for (int k = 0; k < 5; k++)
                    for (int j = 0; j < 6; j++)
                    {
                        float u = (k - 2) * 2f / Folds, v = 0.4f + 0.108f * j, w = 0.018f + 0.05f * v;
                        var c = Valve(u, v, false);
                        var du = (Valve(u + 0.02f, v, false) - Valve(u - 0.02f, v, false)).Normalized();
                        var dv = (Valve(u, v + 0.02f, false) - Valve(u, v - 0.02f, false)).Normalized();
                        var n = du.Cross(dv); if (n.Y > 0f) n = -n;
                        var col = Shell.Lightened(j % 2 == 1 ? 0.27f : 0.2f); var foot = Shell.Darkened(0.08f);
                        for (int i = 0; i + 1 < across.Length; i++)
                        {
                            Vector3 A(float q) => c + du * w * q + n * (0.004f - 0.012f * q * q);
                            Vector3 T(float q) => c + du * w * 1.12f * q + n * ((0.036f + 0.01f * Mathf.Cos(q * 9f)) * (0.5f + 0.7f * v)) + dv * (0.045f - 0.02f * q * q);
                            Vector3 a0 = A(across[i]), a1 = A(across[i + 1]), t0 = T(across[i]), t1 = T(across[i + 1]);
                            foreach (var to in new[] { (n - dv * 0.3f).Normalized(), (dv + n * 0.6f).Normalized() })   // (lit as the shell is, not as two sides of a leaf)
                                foreach (var (p0, p1, p2, up) in new[] { (a0, a1, t1, false), (a0, t1, t0, true) })
                                    b.Tri(b.Vert(p0, to, foot, Vector2.Zero), b.Vert(p1, to, up ? col : foot, Vector2.Zero), b.Vert(p2, to, col, Vector2.Zero));
                        }
                    }
        }

        /// <summary>The soft ruffled edge of the animal, just inside the lip: striped, spotted with eyes, its rim another colour.</summary>
        static void AddMantle(MeshBuilder b)
        {
            int N = Rich ? 63 : 30;
            var cols = new[] { Mantle.Darkened(0.25f), Mantle, Mantle.Lightened(0.1f), MantleTip };
            float Ruff(int i) => 0.5f + 0.5f * Mathf.Sin(i * 1.05f);
            Vector3 At(int i, float v, float up) => Valve((i / (float)N * 2f - 1f) * 0.95f, v, true) + Vector3.Up * up;
            Vector3 P(int j, int i) => j switch
            {
                0 => At(i, 0.55f, 0.012f), 1 => At(i, 0.7f, 0.05f + 0.01f * Ruff(i)), 2 => At(i, 0.84f, 0.062f + 0.02f * Ruff(i)),
                3 => At(i, 0.95f + 0.03f * Ruff(i), 0.05f + 0.035f * Ruff(i + 2)), _ => At(i, 0.985f + 0.05f * Ruff(i), 0.02f + 0.03f * Ruff(i + 2)),
            };
            using (b.Of(Finish.Wet))
                for (int i = 0; i < N; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        var c = j < 3 && i % 5 is 1 or 2 ? cols[j].Lerp(MantleBand, 0.55f) : cols[j];
                        c = i % 2 == 1 ? c.Lightened(0.06f) : c.Darkened(0.04f);
                        Vector3 p00 = P(j, i), p01 = P(j, i + 1), p11 = P(j + 1, i + 1), p10 = P(j + 1, i);
                        foreach (float side in new[] { 1f, -1f })   // (a flap: seen from both sides)
                        {
                            var to = (Middle - p00) * side;
                            Face(b, p00, p01, p11, to, c, c, c);
                            Face(b, p00, p11, p10, to, c, c, c);
                        }
                    }
                    if (!Rich || i % 3 != 2) continue;
                    b.Lump((P(1, i) + P(2, i)) * 0.5f + Vector3.Up * 0.012f, new Vector3(0.012f, 0.006f, 0.012f), MantleEye, i, 0, 0f);
                    b.Lump(P(3, i) + Vector3.Up * 0.006f, new Vector3(0.009f, 0.006f, 0.009f), MantleTip.Lightened(0.4f), i, 0, 0f);
                }
        }

        static ArrayMesh BuildLower()
        {
            var b = new MeshBuilder();
            using (b.PushXf(Hinge))
            {
                AddShell(b, 871);
                AddMantle(b);
                using (b.Of(Finish.Wet))
                {
                    b.Lump(Seat + Vector3.Down * 0.022f, new Vector3(0.2f, 0.05f, 0.15f), Mantle.Lightened(0.2f), 873, 1, 0.06f);
                    if (Rich)
                        for (int k = 0; k < 11; k++)
                        {
                            float a = Mathf.Tau * k / 11f;
                            b.Lump(Seat + new Vector3(Mathf.Sin(a) * 0.17f, 0.005f + 0.01f * (k % 2), -Mathf.Cos(a) * 0.125f), new Vector3(0.045f, 0.03f, 0.045f), Mantle.Lightened(0.28f + 0.06f * (k % 2)), k, 1, 0.05f);
                        }
                }
                // pearls that lie where they rolled
                using (b.Of(Finish.Gloss))
                    foreach (var (x, z, r) in new[] { (0.27f, -0.36f, 0.034f), (0.32f, -0.29f, 0.022f), (-0.29f, -0.33f, 0.028f) })
                        b.Sphere(new Vector3(x, Valve(Mathf.Atan2(x / 1.12f, -z) / Fan, Mathf.Sqrt(x * x + z * z) / R, true).Y + r * 0.8f, z), r, Pearl, 8, 12);
                b.Limb(new Vector3[] { new(-0.2f, 0f, 0.01f), new(-0.08f, 0.015f, 0.045f), new(0.08f, 0.015f, 0.045f), new(0.2f, 0f, 0.01f) }, new[] { 0.03f, 0.055f, 0.055f, 0.03f }, ShellDark, 7, 0.45f, 883, ShellDark, ShellDark);
            }
            return b.ToMesh();
        }

        /// <summary>The upper shell, shut, the hinge at the origin: the lower one upside down.</summary>
        static ArrayMesh BuildUpper()
        {
            var b = new MeshBuilder();
            using (b.PushXf(new Transform3D(Basis.FromScale(new Vector3(1f, -1f, 1f)), Vector3.Zero)))
            {
                AddShell(b, 881);
                AddMantle(b);
            }
            return b.ToMesh();
        }
    }
}
