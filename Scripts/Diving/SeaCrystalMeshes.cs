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
        static readonly Color Shell = Palette.Hex("#b9a48e"), ShellDark = Palette.Hex("#8f7a6a"), Nacre = Palette.Hex("#f6e6ea"), NacreDeep = Palette.Hex("#cdb9dc");
        static readonly Color Mantle = Palette.Hex("#6a4fb0"), MantleTip = Palette.Hex("#3fb6c9");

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
                glow.SetShaderParameter("rim", 0.7f);
                glow.SetShaderParameter("emission", new Color(0.05f, 0.3f, 0.36f));
                glow.SetShaderParameter("night_emission", 0.4f);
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

        // ---- the clam

        const float R = 0.72f, Bowl = 0.26f, Ribs = 4.5f, Fan = 1.48f, Thick = 0.035f;
        /// <summary>A point inside the shells, between the valves: the outside faces away from it, the inside toward it.</summary>
        static readonly Vector3 Middle = new(0f, 0.12f, -0.36f);

        /// <summary>A point of the lower shell (the hinge at the origin): u across the fan (-1..1), v from the hinge (0) to
        /// the lip (1).</summary>
        static Vector3 Valve(float u, float v, bool inner)
        {
            float a = u * Fan, rad = R * v * (1f - 0.14f * u * u), rib = Mathf.Cos(u * Ribs * Mathf.Pi);
            float y = -Bowl * Mathf.Sin(Mathf.Pi * Mathf.Pow(v, 0.75f)) * (1f - 0.35f * u * u) + rib * 0.055f * v * v;
            return new Vector3(Mathf.Sin(a) * rad * 1.12f, y + (inner ? Thick * (1f - 0.7f * v) : 0f), -Mathf.Cos(a) * rad + 0.06f * v * rib);
        }

        static void Face(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 toward, Color c0, Color c1, Color c2)
        {
            var n = (p1 - p0).Cross(p2 - p0);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            if (n.Dot(toward) < 0f) n = -n;
            b.Tri(b.Vert(p0, n, c0, Vector2.Zero), b.Vert(p1, n, c1, Vector2.Zero), b.Vert(p2, n, c2, Vector2.Zero));
        }

        static void AddShell(MeshBuilder b, int seed)
        {
            const int U = 18, V = 6;
            foreach (bool inner in new[] { false, true })
                for (int j = 0; j < V; j++)
                    for (int i = 0; i < U; i++)
                    {
                        float u = (i + 0.5f) / U * 2f - 1f, v = (j + 0.5f) / V, crest = 0.5f + 0.5f * Mathf.Cos(u * Ribs * Mathf.Pi);
                        var col = inner ? NacreDeep.Lerp(Nacre, v) : ShellDark.Lerp(Shell, 0.25f + 0.75f * crest);
                        if (!inner && j % 2 == 1) col = col.Darkened(0.07f);   // (growth bands)
                        float s = (H(seed, j * 41 + i + (inner ? 900 : 0)) - 0.5f) * 0.07f;
                        col = s >= 0f ? col.Lightened(s) : col.Darkened(-s);
                        Vector3 P(int di, int dj) => Valve((i + di) / (float)U * 2f - 1f, (j + dj) / (float)V, inner);
                        Vector3 p00 = P(0, 0), p10 = P(1, 0), p11 = P(1, 1), p01 = P(0, 1);
                        var to = inner ? Middle - (p00 + p11) * 0.5f : (p00 + p11) * 0.5f - Middle;
                        Face(b, p00, p10, p11, to, col, col, col);
                        Face(b, p00, p11, p01, to, col, col, col);
                    }
            for (int i = 0; i < U; i++)   // the lip between outside and inside
            {
                float u0 = i / (float)U * 2f - 1f, u1 = (i + 1) / (float)U * 2f - 1f;
                Vector3 a = Valve(u0, 1f, false), c = Valve(u1, 1f, false), d = Valve(u1, 1f, true), e = Valve(u0, 1f, true);
                var to = new Vector3(a.X, 0.2f, a.Z);
                Face(b, a, c, d, to, Nacre, Nacre, Nacre);
                Face(b, a, d, e, to, Nacre, Nacre, Nacre);
            }
        }

        /// <summary>The soft ruffled edge of the animal, just inside the lip.</summary>
        static void AddMantle(MeshBuilder b)
        {
            const int N = 36;
            Vector3 Out(int i) => Valve((i / (float)N * 2f - 1f) * 0.94f, 0.84f, true) + Vector3.Up * (0.05f + 0.02f * Mathf.Sin(i * 2.3f));
            Vector3 In(int i) => Valve((i / (float)N * 2f - 1f) * 0.94f, 0.64f, true) + Vector3.Up * 0.03f;
            for (int i = 0; i < N; i++)
            {
                var c = i % 2 == 1 ? Mantle : Mantle.Lightened(0.1f);
                foreach (float side in new[] { 1f, -1f })   // (a flap: seen from both sides)
                {
                    var to = (Middle - In(i)) * side;
                    Face(b, In(i), In(i + 1), Out(i + 1), to, c, c, MantleTip);
                    Face(b, In(i), Out(i + 1), Out(i), to, c, MantleTip, MantleTip);
                }
            }
        }

        static ArrayMesh BuildLower()
        {
            var b = new MeshBuilder();
            using (b.PushXf(Hinge))
            {
                AddShell(b, 871);
                AddMantle(b);
                b.Lump(Seat + Vector3.Down * 0.02f, new Vector3(0.16f, 0.045f, 0.105f), Mantle.Lightened(0.22f), 873, 1, 0.06f);
                b.Limb(new Vector3[] { new(-0.16f, 0f, 0f), new(0f, 0.01f, 0.03f), new(0.16f, 0f, 0f) }, new[] { 0.035f, 0.05f, 0.035f }, ShellDark, 6, 0.45f, 883, ShellDark, ShellDark);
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
