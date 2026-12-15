// What one puts in a garden on the seabed (PropInfos, category "Sea"): the sea floor's own plants (SeaLife/SeaGardenMeshes.cs)
// at a garden's size, in a colour of one's choice, and a lantern of glowing buds to light the way. The fires of a house
// under water burn sea-green (Flame), its stairs are of pale coral stone. And the sea room's own furniture (RoomTypes
// "sea"): a clam bed, a pearl lamp, a coral shelf, a clam chest, a rock table, a barrel sponge, a sand-dollar rug, a
// shell mirror and a jellyfish lantern. Sketched in Blender first: tools/blender_sketch/searoom.py.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.SeaLife;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        /// <summary>Building for a lot under water (BuildingMesher.Build).</summary>
        [ThreadStatic] public static bool UnderSea;

        static readonly Color SeaStair = Palette.Hex("#dcc6b6");
        static readonly Color ShellLilac = Palette.Hex("#c9a3e6"), ShellPink = Palette.Hex("#f7b5a6"), ShellCream = Palette.Hex("#ffe6cf"),
            SeaPearl = Palette.Hex("#fffaf2"), SpongeY = Palette.Hex("#f2c94c"), SpongeHole = Palette.Hex("#b9862a"), SeaCoral = Palette.Hex("#f0755c"),
            SeaCoralPale = Palette.Hex("#f7a48f"), SeaRockC = Palette.Hex("#5f807f"), PaleStone = Palette.Hex("#eadfce");
        static readonly Color SeaFlameO = Palette.Hex("#2fc4b4"), SeaFlameY = Palette.Hex("#c9fff0"), SeaWarm = new(0.45f, 0.95f, 0.85f);
        static Color FlameOuter => UnderSea ? SeaFlameO : FlameO;
        static Color FlameInner => UnderSea ? SeaFlameY : FlameY;

        static Color TintOf(Color[] a, int seed) => a[(int)((uint)(seed * 2654435761u) % (uint)a.Length)];

        static void SeaPlant(MeshBuilder b, Material mat, float scale, float yaw, Color tint, Func<Mesh> plant)
        {
            b.Use(mat);
            b.UvScale = 1f;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * scale), Vector3.Zero)))
                SeaGardenMeshes.Into(b, tint, plant);
        }

        static void RegisterSea()
        {
            builders["sea_coral"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.35f, s, Pick(c, TintOf(SeaGardenMeshes.CoralTints, s)), () => SeaGardenMeshes.Branching(s % 2 == 0 ? 1 : 4));
            builders["sea_fan"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.3f, 0f, Pick(c, TintOf(SeaGardenMeshes.FanTints, s)), SeaGardenMeshes.Fan);
            builders["sea_table"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.1f, s, Pick(c, TintOf(SeaGardenMeshes.CoralTints, s)), SeaGardenMeshes.Table);
            builders["sea_tubes"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.4f, s, Pick(c, Palette.Hex("#f0cf40")), SeaGardenMeshes.Tubes);
            builders["sea_anemone"] = (b, c, s) => SeaPlant(b, SeaMat.Sway(0.05f, 0.35f), 1.5f, s, Pick(c, TintOf(SeaGardenMeshes.SoftTints, s)), SeaGardenMeshes.Anemone);
            builders["sea_grass"] = (b, c, s) =>
            {
                for (int k = 0; k < 3; k++)
                    using (b.PushXf(new Vector3(0.36f * Mathf.Cos(k * 2.1f + s), 0f, 0.36f * Mathf.Sin(k * 2.1f + s))))
                        SeaPlant(b, SeaMat.Sway(0.16f, 0.7f), 0.9f + 0.15f * k, k + s, Pick(c, Palette.Hex("#62b060")), SeaGardenMeshes.Grass);
            };
            builders["sea_kelp"] = (b, c, s) => SeaPlant(b, SeaMat.Sway(0.5f, 5f), 0.72f, s, Pick(c, Palette.Hex("#6f9a44")), () => SeaGardenMeshes.Kelp(s % 2 == 0 ? 70 : 170));
            builders["sea_shell"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 4.2f, s, Pick(c, Palette.Hex("#ffd9c8")), SeaGardenMeshes.Shell);
            builders["sea_lantern"] = (b, c, s) => SeaPlant(b, SeaMat.Sway(0.06f, 1.4f), 1.5f, s, Pick(c, Palette.Hex("#7ff6ea")), () => SeaGardenMeshes.Lantern(120));
            lights["sea_lantern"] = new PropLight(new Vector3(0, 1.4f, 0), new Color(0.6f, 1f, 0.94f), 2.0f, 7f);
            builders["clam_bed"] = ClamBed;
            builders["pearl_lamp"] = PearlLamp;
            lights["pearl_lamp"] = new PropLight(new Vector3(0, 1.46f, 0), new Color(1f, 0.92f, 0.8f), 1.5f, 5f);
            builders["coral_shelf"] = CoralShelf;
            builders["clam_chest"] = ClamChest;
            builders["rock_table"] = RockTable;
            builders["sponge_pouf"] = SpongePouf;
            builders["sand_dollar_rug"] = SandDollarRug;
            builders["shell_mirror"] = ShellMirror;
            builders["jelly_lantern"] = JellyLantern;
            lights["jelly_lantern"] = new PropLight(new Vector3(0.25f, 1.6f, 0), new Color(0.85f, 0.7f, 1f), 1.6f, 6f);
        }

        // ------------------------------------------------------------------ the sea room's furniture

        static void Shell(MeshBuilder b, Vector3 hinge, Vector3 up, Vector3 outward, float r, Color c, int ribs = 9, float spread = 2.4f, float cup = 0.2f,
            float th = 0.025f, int nu = 16, int nv = 4) => BuildingMesher.Scallop(b, hinge, up.Normalized(), outward.Normalized(), r, c, ribs, spread, cup, th, nu, nv);

        /// <summary>A surface of some thickness: F(u, v) its points, front(u, v) the colour of the side facing along
        /// outward(p), back(u, v) the other side's, th behind.</summary>
        static void TwoSided(MeshBuilder b, Func<float, float, Vector3> F, int nu, int nv, Func<float, float, Color> front, Func<float, float, Color> back, float th, Func<Vector3, Vector3> outward)
        {
            var P = new Vector3[nu + 1, nv + 1]; var N = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) P[i, j] = F(i / (float)nu, j / (float)nv);
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    // (a seam where u wraps: take the neighbours across it)
                    var du = P[i < nu ? i + 1 : 1, j] - P[i > 0 ? i - 1 : nu - 1, j];
                    var dv = P[i, Math.Min(nv, j + 1)] - P[i, Math.Max(0, j - 1)];
                    var n = du.Cross(dv);
                    if (n.LengthSquared() < 1e-10f) n = outward(P[i, j]);
                    n = n.Normalized();
                    if (n.Dot(outward(P[i, j])) < 0) n = -n;
                    N[i, j] = n;
                }
            var f = new int[nu + 1, nv + 1]; var k = new int[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    f[i, j] = b.Vert(P[i, j] + N[i, j] * th, N[i, j], front(i / (float)nu, j / (float)nv), Vector2.Zero);
                    k[i, j] = b.Vert(P[i, j], -N[i, j], back(i / (float)nu, j / (float)nv), Vector2.Zero);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    b.Tri(f[i, j], f[i + 1, j], f[i + 1, j + 1]); b.Tri(f[i, j], f[i + 1, j + 1], f[i, j + 1]);
                    b.Tri(k[i, j], k[i + 1, j + 1], k[i + 1, j]); b.Tri(k[i, j], k[i, j + 1], k[i + 1, j + 1]);
                }
            for (int i = 0; i < nu; i++)
                b.Quad(P[i, nv], P[i + 1, nv], P[i + 1, nv] + N[i + 1, nv] * th, P[i, nv] + N[i, nv] * th, front(i / (float)nu, 1f).Darkened(0.1f));
        }

        /// <summary>A clam's valve lying open side up: fluted, its rim in waves; mother-of-pearl inside.</summary>
        static void ClamBowl(MeshBuilder b, Vector3 c, float rx, float rz, float h, int n, Color shell, float wave, float th)
        {
            Vector3 F(float u, float v)
            {
                float a = u * Mathf.Tau, w = Mathf.Cos(a * n), s = Mathf.Sin(v * Mathf.Pi * 0.5f);
                return c + new Vector3(Mathf.Sin(a) * rx * s * (1f + 0.05f * w * v), h * Mathf.Pow(v, 1.8f) + wave * w * v * v * v, Mathf.Cos(a) * rz * s * (1f + 0.05f * w * v));
            }
            var top = c + Vector3.Up * (h + 0.6f);
            TwoSided(b, F, 56, 8, (u, v) => shell.Lerp(shell.Lightened(0.4f), (0.5f + 0.5f * Mathf.Cos(u * Mathf.Tau * n)) * 0.75f),
                (u, v) => BuildingMesher.Nacre(v * 2f, u * 4f, shell), th, p => (p - top).Normalized());
        }

        /// <summary>Two tiles square: a giant clam open, its lower valve the bed with a sponge mattress, pearl pillows and a
        /// blanket of kelp (in the colour picked), its upper valve stood up behind as the headboard.</summary>
        static void ClamBed(MeshBuilder b, int color, int seed)
        {
            foreach (var (x, z) in new[] { (-0.8f, -0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (0.8f, 0.8f) }) b.Lump(V(x, 0.06f, z), V(0.16f, 0.1f, 0.16f), SeaCoralPale, (int)(x * 10 + z * 3) + 40);
            ClamBowl(b, V(0, 0.06f, 0), 1.3f, 1.25f, 0.5f, 7, ShellLilac, 0.07f, 0.05f);
            b.Lump(V(0, 0.5f, 0.05f), V(1.02f, 0.14f, 1.0f), SpongeY, 11, 2, 0.05f);
            for (int k = 0; k < 14; k++)
            {
                float a = k * 2.4f, r = 0.85f * Mathf.Sqrt((k + 0.5f) / 14f);
                b.Ellipsoid(V(Mathf.Cos(a) * r, 0.635f, Mathf.Sin(a) * r * 0.9f + 0.05f), V(0.05f, 0.012f, 0.05f), SpongeHole, 3, 8);
            }
            foreach (float x in new[] { -0.42f, 0.42f }) b.Lump(V(x, 0.7f, 0.62f), V(0.34f, 0.13f, 0.2f), SeaPearl, 21 + (int)(x * 10), 2, 0.04f);
            var blanket = Pick(color, Palette.Hex("#4fa38f"));
            b.RoundBox(V(0, 0.64f, -0.38f), V(1.9f, 0.12f, 1.05f), 0.06f, blanket, 3);
            for (int k = 0; k < 5; k++) b.RoundBox(V(-0.76f + k * 0.38f, 0.705f, -0.38f), V(0.07f, 0.02f, 1.0f), 0.01f, blanket.Lightened(0.25f), 2);
            Shell(b, V(0, 0.42f, 1.16f), V(0, 0.97f, 0.24f), V(0, -0.24f, 0.97f), 1.55f, ShellLilac, 9, 2.2f, 0.12f, 0.06f, 40, 10);
        }

        static void PearlLamp(MeshBuilder b, int color, int seed)
        {
            b.Lump(V(0, 0.08f, 0), V(0.24f, 0.1f, 0.24f), SeaRockC, 5, 1, 0.15f);
            var coral = Pick(color, SeaCoral);
            b.Limb(new[] { V(0, 0.1f, 0), V(0.06f, 0.6f, 0.02f), V(-0.04f, 1.05f, 0), V(0, 1.32f, 0) }, new[] { 0.07f, 0.055f, 0.05f, 0.045f }, coral, 6, 0.45f, 2);
            b.Limb(new[] { V(0.04f, 0.62f, 0.01f), V(0.2f, 0.82f, 0), V(0.24f, 1.0f, 0.02f) }, new[] { 0.04f, 0.03f, 0.02f }, coral, 5, 0.45f, 3, null, SeaCoralPale);
            b.Limb(new[] { V(-0.02f, 0.85f, 0), V(-0.2f, 1.0f, 0.02f), V(-0.22f, 1.12f, 0) }, new[] { 0.035f, 0.026f, 0.018f }, coral, 5, 0.45f, 4, null, SeaCoralPale);
            Shell(b, V(0, 1.3f, 0.06f), V(0, 0.57f, -0.82f), V(0, -0.82f, -0.57f), 0.36f, ShellCream, 11, 2.6f, 0.3f, 0.025f, 24, 6);
            b.Use(Mat.NightGlow);
            b.Sphere(V(0, 1.46f, -0.04f), 0.15f, SeaPearl, 8, 12);
            b.Use(Mat.Toon);
        }

        /// <summary>Against a wall, tall: two branching coral uprights and three slabs of pale stone, with shells, pearls,
        /// sea glass and a starfish on them.</summary>
        static void CoralShelf(MeshBuilder b, int color, int seed)
        {
            const float dz = 0.2f;
            var coral = Pick(color, Palette.Hex("#e8806f"));
            foreach (var (x, s) in new[] { (-0.55f, 1), (0.55f, 2) })
            {
                b.Limb(new[] { V(x, 0, 0.18f + dz), V(x + 0.04f, 0.7f, 0.2f + dz), V(x - 0.03f, 1.4f, 0.18f + dz), V(x, 2.0f, 0.2f + dz) }, new[] { 0.08f, 0.07f, 0.065f, 0.05f }, coral, 6, 0.45f, s, null, SeaCoralPale);
                float sx = x > 0 ? -1f : 1f;
                int k = 0;
                foreach (float y in new[] { 0.45f, 1.1f, 1.7f })
                    b.Limb(new[] { V(x, y, 0.2f + dz), V(x - sx * 0.05f, y + 0.18f, 0.05f + dz), V(x - sx * 0.1f, y + 0.3f, -0.05f + dz) }, new[] { 0.04f, 0.03f, 0.02f }, coral, 5, 0.45f, s * 10 + k++, null, SeaCoralPale);
            }
            int i = 0;
            foreach (float y in new[] { 0.35f, 0.95f, 1.55f }) b.Lump(V(0, y, 0.05f + dz), V(0.68f, 0.055f, 0.3f), PaleStone, 30 + i++, 1, 0.05f, 0.38f, 0.1f, null, 0.7f);
            b.Cylinder(V(-0.3f, 0.41f, 0.05f + dz), V(-0.3f, 0.72f, 0.05f + dz), 0.08f, 0.06f, Palette.Hex("#76c9b4"), 8);
            b.Cylinder(V(-0.3f, 0.72f, 0.05f + dz), V(-0.3f, 0.82f, 0.05f + dz), 0.03f, 0.03f, Palette.Hex("#76c9b4"), 6);
            b.Cylinder(V(-0.1f, 0.41f, dz), V(-0.1f, 0.6f, dz), 0.07f, 0.07f, Palette.Hex("#8fb6e8"), 8);
            for (int k = 0; k < 4; k++) b.Sphere(V(0.2f + 0.07f * k, 0.45f, -0.05f + 0.04f * (k % 2) + dz), 0.04f, SeaPearl, 4, 8);
            Shell(b, V(0.2f, 1.01f, 0.1f + dz), Vector3.Up, Vector3.Back, 0.22f, ShellPink);
            Shell(b, V(-0.3f, 1.01f, 0.08f + dz), Vector3.Up, Vector3.Back, 0.18f, ShellLilac);
            BuildingMesher.Starfish(b, V(0.25f, 1.64f, 0.25f + dz), Vector3.Forward, SeaCoral, 0.16f);
            b.Lump(V(-0.25f, 1.68f, 0.05f + dz), V(0.12f, 0.08f, 0.1f), Palette.Hex("#c97fd0"), 12);
        }

        /// <summary>A closed clam on coral feet, a pearl for its clasp.</summary>
        static void ClamChest(MeshBuilder b, int color, int seed)
        {
            const float dz = 0.2f;
            foreach (var (x, z) in new[] { (-0.3f, -0.15f), (0.3f, -0.15f), (0f, 0.22f) }) b.Lump(V(x, 0.07f, z + dz), V(0.09f, 0.08f, 0.09f), SeaCoralPale, (int)(x * 10 + z * 7) + 3);
            var shell = Pick(color, ShellLilac);
            foreach (float sg in new[] { 1f, -1f })
            {
                Vector3 F(float u, float v)
                {
                    float a = u * Mathf.Tau, w = Mathf.Cos(a * 9), r = Mathf.Sin(v * Mathf.Pi * 0.5f);
                    return V(Mathf.Sin(a) * 0.52f * r * (1f + 0.04f * w * v), 0.36f + sg * (0.24f * Mathf.Cos(v * Mathf.Pi * 0.5f)) + 0.025f * w * v * v * v, Mathf.Cos(a) * 0.36f * r * (1f + 0.04f * w * v) + dz);
                }
                var col = sg > 0 ? shell : shell.Darkened(0.12f);
                TwoSided(b, F, 54, 8, (u, v) => col.Lerp(col.Lightened(0.5f), (0.5f + 0.5f * Mathf.Cos(u * Mathf.Tau * 9)) * 0.8f), (u, v) => col.Darkened(0.3f), 0.02f,
                    p => (p - V(0, 0.36f, dz)).Normalized());
            }
            b.Sphere(V(0, 0.38f, -0.36f + dz), 0.06f, SeaPearl, 6, 10);
        }

        /// <summary>A slab of pale stone on a foot of brain coral, a scallop dish of pearls on it.</summary>
        static void RockTable(MeshBuilder b, int color, int seed)
        {
            var coral = Pick(color, Palette.Hex("#8fbf9c"));
            var groove = coral.Darkened(0.2f);
            b.Lump(V(0, 0.32f, 0), V(0.24f, 0.34f, 0.24f), coral, 17, 2, 0.06f, 0.38f, 0.1f, null, 0f,
                d => Mathf.Sin(d.X * 13f + 2.4f * Mathf.Sin(d.Z * 6f)) * Mathf.Sin(d.Y * 11f) > 0.25f ? (Color?)groove : null);
            b.Lump(V(0, 0.7f, 0), V(0.62f, 0.07f, 0.6f), Palette.Hex("#d9c7ae"), 18, 2, 0.06f, 0.38f, 0.1f, null, 0.6f);
            Shell(b, V(0.05f, 0.78f, 0.12f), V(0, 0.17f, -0.98f), V(0, -0.985f, -0.17f), 0.22f, ShellCream, 9, 2.6f, 0.35f, 0.02f, 20, 5);
            for (int k = 0; k < 3; k++) b.Sphere(V(0.05f + 0.05f * Mathf.Cos(k * 2.1f), 0.83f, 0.02f + 0.05f * Mathf.Sin(k * 2.1f)), 0.04f, SeaPearl, 4, 8);
        }

        /// <summary>A barrel sponge, ridged, hollow at the top: a pouf to lean on.</summary>
        static void SpongePouf(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Palette.Hex("#ef9a5b"));
            var prof = new[] { new Vector2(0.2f, 0f), new Vector2(0.27f, 0.06f), new Vector2(0.3f, 0.2f), new Vector2(0.29f, 0.36f), new Vector2(0.26f, 0.44f), new Vector2(0.2f, 0.46f), new Vector2(0.17f, 0.4f), new Vector2(0.15f, 0.3f) };
            var rows = new[] { c.Darkened(0.12f), c, c.Lightened(0.1f), c.Lightened(0.1f), c.Lightened(0.2f), c.Lightened(0.2f), c.Darkened(0.25f), c.Darkened(0.42f) };
            b.Turned(Vector3.Zero, prof, c, 16, 0.4f, 4, i => rows[i], j => j % 2 == 1 ? 1.09f : 0.97f, 0f, V(0, 0.22f, 0));
            b.Cylinder(V(0, 0.29f, 0), V(0, 0.31f, 0), 0.16f, 0.16f, c.Darkened(0.5f), 12);
        }

        /// <summary>Flat on the floor: a big sand dollar, its petals in dots.</summary>
        static void SandDollarRug(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Palette.Hex("#f1d9bd"));
            var dot = c.Darkened(0.28f);
            b.Cylinder(V(0, 0, 0), V(0, 0.03f, 0), 1.25f, 1.22f, c, 36);
            var ring = new Vector3[37];
            for (int k = 0; k <= 36; k++) { float a = Mathf.Tau * k / 36; ring[k] = V(Mathf.Cos(a) * 1.2f, 0.03f, Mathf.Sin(a) * 1.2f); }
            b.Tube(ring, 0.04f, c.Darkened(0.1f), 6, false);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5 - Mathf.Pi * 0.5f;
                var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var sd = V(-d.Z, 0, d.X);
                for (int j = 0; j < 9; j++)
                {
                    float t = j / 8f, w = Mathf.Sin(t * Mathf.Pi) * 0.17f;
                    foreach (float s in new[] { -1f, 1f }) b.Ellipsoid(d * (0.18f + t * 0.62f) + sd * (s * w) + Vector3.Up * 0.034f, V(0.035f, 0.008f, 0.035f), dot, 2, 6);
                }
            }
            b.Ellipsoid(V(0, 0.034f, 0), V(0.08f, 0.01f, 0.08f), dot, 2, 8);
        }

        /// <summary>A mermaid's looking glass: a low stone dresser on coral legs, a big scallop stood on it round an oval
        /// mirror ringed with pearls.</summary>
        static void ShellMirror(MeshBuilder b, int color, int seed)
        {
            const float dz = 0.2f;
            foreach (float x in new[] { -0.5f, 0.5f }) b.Limb(new[] { V(x, 0, 0.1f + dz), V(x * 1.05f, 0.25f, 0.1f + dz), V(x, 0.5f, 0.1f + dz) }, new[] { 0.06f, 0.05f, 0.06f }, SeaCoral, 6, 0.45f, (int)(x * 10) + 7);
            b.Lump(V(0, 0.56f, 0.1f + dz), V(0.66f, 0.08f, 0.28f), PaleStone, 19, 2, 0.05f, 0.38f, 0.1f, null, 0.6f);
            Shell(b, V(0, 0.6f, 0.3f + dz), Vector3.Up, Vector3.Back, 1.0f, Pick(color, Palette.Hex("#f7c6d4")), 11, 2.3f, 0.08f, 0.05f, 40, 10);
            b.Ellipsoid(V(0, 1.12f, 0.26f + dz), V(0.33f, 0.36f, 0.02f), Palette.Hex("#d9f1f6"), 6, 24);
            for (int k = 0; k < 18; k++) { float a = Mathf.Tau * k / 18; b.Sphere(V(Mathf.Cos(a) * 0.36f, 1.12f + Mathf.Sin(a) * 0.39f, 0.22f + dz), 0.035f, SeaPearl, 4, 8); }
            b.Lump(V(0.35f, 0.68f, -0.02f + dz), V(0.08f, 0.06f, 0.06f), Palette.Hex("#c97fd0"), 14);
            b.Sphere(V(-0.38f, 0.66f, -0.02f + dz), 0.05f, SeaPearl, 5, 8);
        }

        /// <summary>A tall stalk of kelp curled over at the top, a round cage of coral hanging from it with three glowing
        /// jellyfish inside.</summary>
        static void JellyLantern(MeshBuilder b, int color, int seed)
        {
            b.Lump(V(0, 0.06f, 0), V(0.22f, 0.08f, 0.22f), SeaRockC, 6);
            var stalk = Palette.Hex("#5d8f4a");
            b.Limb(new[] { V(-0.2f, 0.05f, 0), V(-0.16f, 0.8f, 0), V(-0.22f, 1.5f, 0), V(-0.15f, 1.95f, 0), V(0.05f, 2.12f, 0), V(0.25f, 2.02f, 0) }, new[] { 0.05f, 0.045f, 0.04f, 0.035f, 0.03f, 0.025f }, stalk, 6, 0.45f, 7);
            var c = V(0.25f, 1.6f, 0);
            b.Limb(new[] { V(0.25f, 2.02f, 0), V(0.25f, 1.92f, 0) }, new[] { 0.012f, 0.012f }, stalk.Darkened(0.3f), 4);
            var cage = Pick(color, Palette.Hex("#f7c6a0"));
            foreach (float y in new[] { 0.3f, -0.3f })
            {
                var ring = new Vector3[17];
                for (int k = 0; k <= 16; k++) { float a = Mathf.Tau * k / 16; ring[k] = c + V(Mathf.Cos(a) * 0.12f, y, Mathf.Sin(a) * 0.12f); }
                b.Tube(ring, 0.02f, cage, 5, false);
            }
            for (int k = 0; k < 6; k++)
            {
                float a = Mathf.Tau * k / 6;
                var bar = new List<Vector3>();
                for (int j = 0; j <= 8; j++) { float t = j / 8f, ph = (t - 0.5f) * Mathf.Pi, r = 0.12f + 0.18f * Mathf.Cos(ph); bar.Add(c + V(Mathf.Cos(a) * r, Mathf.Sin(ph) * 0.3f, Mathf.Sin(a) * r)); }
                b.Tube(bar, 0.012f, cage, 4, false);
            }
            b.Use(Mat.NightGlow);
            var cols = new[] { Palette.Hex("#ff9ad5"), Palette.Hex("#9ef0ff"), Palette.Hex("#d8a8ff") };
            var at = new[] { V(-0.08f, 0.06f, 0.02f), V(0.1f, -0.04f, -0.05f), V(0f, -0.1f, 0.1f) };
            for (int k = 0; k < 3; k++)
            {
                var p = c + at[k];
                b.Ellipsoid(p, V(0.07f, 0.055f, 0.07f), cols[k], 5, 10, -0.1f);
                for (int j = 0; j < 4; j++)
                {
                    float a = Mathf.Tau * j / 4 + k;
                    b.Limb(new[] { p + V(Mathf.Cos(a) * 0.04f, -0.01f, Mathf.Sin(a) * 0.04f), p + V(Mathf.Cos(a) * 0.05f, -0.08f, Mathf.Sin(a) * 0.05f), p + V(Mathf.Cos(a) * 0.03f, -0.14f, Mathf.Sin(a) * 0.03f) },
                        new[] { 0.008f, 0.006f, 0.003f }, cols[k], 3, 0.45f, j);
                }
            }
            b.Use(Mat.Toon);
        }
    }
}
