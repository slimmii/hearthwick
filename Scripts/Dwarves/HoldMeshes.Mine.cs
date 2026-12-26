// The mine under Emberhold (its plan: Model/MinePlan.cs; sketched in tools/blender_sketch/dwarfmine.py): the gems, each with a habit
// of its own, as they stand out of the rock and as they lie in one's hand; the pickaxe; the yard in the city with the lift's head, the
// toolsmith's open forge and the stall of the dealer in goods from above; the cage, its shaft and the station at its foot; the timber
// and the track down there. The rock itself: MineRock.cs. Everything looks along -Z in a frame of its own.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Dwarves.Model;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        // ---------------------------------------------------------------- the gems

        static ShaderMaterial gemMat;
        /// <summary>What the gems are made of: light that sits inside the stone (Shaders/crystal.gdshader reads the vertex alpha: 0 at the
        /// foot, 1 at the tip). Made on the main thread first.</summary>
        internal static ShaderMaterial GemMat
        {
            get
            {
                if (gemMat != null) return gemMat;
                gemMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/crystal.gdshader") };
                gemMat.SetShaderParameter(Names.Of("glow"), 0.75f);
                return gemMat;
            }
        }

        static readonly Dictionary<string, (Color C, Color L, Color D)> gemColours = new()
        {
            [BagItems.RoseQuartz] = Tones("#f0a3b4", "#ffd3da", "#c96f86"), [BagItems.Amethyst] = Tones("#9a5fd0", "#d3a8f2", "#5f3396"), [BagItems.Garnet] = Tones("#a3203a", "#e0586a", "#5e0f24"),
            [BagItems.Topaz] = Tones("#f0a02c", "#ffdc85", "#b5661a"), [BagItems.Emerald] = Tones("#23a566", "#83e6ae", "#0f6844"), [BagItems.Sapphire] = Tones("#2f62d6", "#8fb6ff", "#1b3690"),
            [BagItems.Ruby] = Tones("#e0263c", "#ff8a86", "#8f0f2a"), [BagItems.Diamond] = Tones("#cfeffc", "#ffffff", "#86bcd8"), [BagItems.EmberOpal] = Tones("#ff8a3a", "#ffd76a", "#35c2b0"),
        };
        static (Color, Color, Color) Tones(string c, string l, string d) => (Palette.Hex(c), Palette.Hex(l), Palette.Hex(d));
        /// <summary>A gem's colour (its light, the chips that fly).</summary>
        internal static Color GemColour(string item) => gemColours.TryGetValue(item, out var t) ? t.C : Colors.White;

        static Color WithAlpha(Color c, float a) => new(c.R, c.G, c.B, a);

        /// <summary>A flat face of a gem: how far along the stone each of its corners is (the light gathers toward 1).</summary>
        static void Facet(MeshBuilder b, Vector3 behind, Color c, params (Vector3 P, float T)[] q)
        {
            var n = (q[1].P - q[0].P).Cross(q[^1].P - q[0].P);
            if (n.LengthSquared() < 1e-12f) return;
            n = n.Normalized();
            if (n.Dot(q[0].P - behind) < 0f) n = -n;
            int a = 0, last = 0;
            for (int i = 0; i < q.Length; i++)
            {
                int v = b.Vert(q[i].P, n, WithAlpha(c, q[i].T), default);
                if (i == 0) a = v;
                if (i > 1) b.Tri(a, last, v);
                last = v;
            }
        }

        static Color GemTone((Color C, Color L, Color D) g, int seed, int i, float more = 0f)
        {
            float l = H(seed + 3, i);
            return g.D.Lerp(g.C, 0.35f + 0.65f * H(seed, i)).Lerp(g.L, Mathf.Min(1f, 0.75f * l * l + more));
        }

        /// <summary>A crystal out of o along d: n sides, its head (a share of its length) drawn in to tip (of its radius), every side a tone
        /// of its own.</summary>
        static void Prism(MeshBuilder b, Vector3 o, Vector3 d, float r, float ln, int n, string gem, int seed, float head = 0.3f, float tip = 0f, float foot = 1f, float squash = 1f)
        {
            var g = gemColours[gem];
            d = d.Normalized();
            var u = d.Cross(Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
            var v = d.Cross(u);
            Vector3 P(int i, float t, float q) { float a = Mathf.Tau * i / n; return o + d * ln * t + (u * Mathf.Cos(a) + v * Mathf.Sin(a) * squash) * r * q; }
            var mid = o + d * ln * 0.45f;
            float s = 1f - head;
            for (int i = 0; i < n; i++)
            {
                if (s > 0f) Facet(b, mid, GemTone(g, seed, i), (P(i, 0f, foot), 0f), (P(i + 1, 0f, foot), 0f), (P(i + 1, s, 1f), s * 0.8f), (P(i, s, 1f), s * 0.8f));
                var c = GemTone(g, seed, i + 9, 0.25f);
                if (tip > 0f) Facet(b, mid, c, (P(i, s, 1f), s * 0.8f), (P(i + 1, s, 1f), s * 0.8f), (P(i + 1, 1f, tip), 0.9f), (P(i, 1f, tip), 0.9f));
                else Facet(b, mid, c, (P(i, s, 1f), s * 0.8f), (P(i + 1, s, 1f), s * 0.8f), (o + d * ln, 1f));
            }
            if (tip <= 0f) return;
            var top = new (Vector3, float)[n];
            for (int i = 0; i < n; i++) top[i] = (P(i, 1f, tip), 0.85f);
            Facet(b, mid, g.C.Lerp(g.L, 0.6f), top);
        }

        /// <summary>Two pyramids foot to foot (waist: how much of a girdle between them).</summary>
        static void Double(MeshBuilder b, Vector3 o, Vector3 d, float r, float ln, int n, string gem, int seed, float waist = 0f)
        {
            d = d.Normalized();
            var m = o + d * ln * 0.5f;
            Prism(b, m, d, r, ln * 0.5f, n, gem, seed, 1f - waist); Prism(b, m, -d, r, ln * 0.5f, n, gem, seed + 5, 1f - waist);
        }

        /// <summary>A garnet: a ball of twelve lozenges.</summary>
        static void Ball(MeshBuilder b, Vector3 o, float r, string gem, int seed)
        {
            var g = gemColours[gem];
            Vector3[] A = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
            int k = 0;
            for (int i = 0; i < 6; i++)
                for (int j = i + 1; j < 6; j++)
                {
                    if (A[i].Dot(A[j]) != 0f) continue;
                    var w = A[i].Cross(A[j]);
                    Vector3 p = A[i] * 1.04f, q = A[j] * 1.04f, m0 = (A[i] + A[j] + w) * 0.52f, m1 = (A[i] + A[j] - w) * 0.52f;
                    float l = H(seed + 1, k);
                    var c = g.D.Lerp(g.C, 0.4f + 0.6f * H(seed, k)).Lerp(g.L, 0.6f * l * l);
                    Facet(b, o, c, (o + p * r, 0.55f), (o + m0 * r, 0.35f), (o + q * r, 0.55f), (o + m1 * r, 0.35f));
                    k++;
                }
        }

        static readonly Color OpalRind = Palette.Hex("#5b4148"), OpalFire = Palette.Hex("#ff8a3a"), OpalTeal = Palette.Hex("#35c2b0"), OpalGold = Palette.Hex("#ffd76a");

        static void Gems(MeshBuilder b, Action draw) { if (solid) return; var was = b.Current; b.Use(GemMat); draw(); b.Use(was); }

        /// <summary>What of a gem stands out of a face of the rock: where, the way it looks, its size.</summary>
        internal static void Cluster(MeshBuilder b, string gem, Vector3 at, Vector3 n, float s, int seed)
        {
            var u = n.Cross(Mathf.Abs(n.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
            var v = n.Cross(u);
            int m = gem switch { BagItems.Amethyst => 9, BagItems.Garnet => 6, BagItems.Ruby => 6, BagItems.Diamond => 4, BagItems.EmberOpal => 7, _ => 5 };
            if (!Fittings.Rich) m = (m + 1) / 2;
            Gems(b, () =>
            {
                for (int k = 0; k < m; k++)
                {
                    float a = Mathf.Tau * (k + 0.7f * H(seed, k)) / m * (m > 6 ? 1.618f : 1f), q = k == 0 ? 0f : 0.45f + 0.55f * H(seed + 1, k), z = s * (k == 0 ? 1f : 0.5f + 0.4f * H(seed + 2, k));
                    var side = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Vector3 p = at + side * (0.42f * s * q) - n * 0.06f, lean = (n + side * q * 0.75f).Normalized();
                    int sd = seed * 7 + k;
                    switch (gem)
                    {
                        case BagItems.RoseQuartz: Prism(b, p, lean, 0.17f * z, 0.34f * z, 6, gem, sd, 0.45f, 0.35f, 1.1f); break;
                        case BagItems.Amethyst: Prism(b, p, lean, 0.085f * z, 0.42f * z, 6, gem, sd, 0.35f); break;
                        case BagItems.Garnet: Ball(b, p + n * 0.09f * z, 0.17f * z, gem, sd); break;
                        case BagItems.Topaz: Prism(b, p, lean, 0.095f * z, 0.5f * z, 4, gem, sd, 0.22f, 0.3f, 1f, 0.75f); break;
                        case BagItems.Emerald: Prism(b, p, lean, 0.12f * z, 0.46f * z, 6, gem, sd, 0.06f, 0.86f); break;
                        case BagItems.Sapphire: Double(b, p - lean * 0.1f * z, lean, 0.12f * z, 0.56f * z, 6, gem, sd); break;
                        case BagItems.Ruby: Prism(b, p, lean, 0.17f * z, 0.24f * z, 6, gem, sd, 0.3f, 0.72f); break;
                        case BagItems.Diamond: Double(b, p + n * 0.05f, lean + u * 0.3f * (H(sd, 1) - 0.5f), 0.15f * z, 0.34f * z, 4, gem, sd); break;
                        default:
                            var c = k switch { 0 or 4 => OpalRind, 2 => OpalTeal, 5 => OpalGold, _ => OpalFire };
                            b.Lump(p + n * 0.02f, V(0.13f, 0.1f, 0.13f) * z, WithAlpha(c, c == OpalRind ? 0f : 1f), sd, 1, 0.25f);
                            break;
                    }
                }
            });
        }

        /// <summary>One little crystal of a gem's colour (beside a vein).</summary>
        internal static void Chip(MeshBuilder b, string gem, Vector3 at, Vector3 way, float r, int seed) => Gems(b, () => Prism(b, at, way, r, 0.13f, 4, gem, seed, 0.5f));

        /// <summary>The gem as it lies in one's hand (the bag's picture, what flies to whoever found it), on y = 0.</summary>
        internal static void Loose(MeshBuilder b, string gem, int seed = 1)
        {
            var none = b.PushXf(Vector3.Zero);
            Gems(b, () =>
            {
                switch (gem)
                {
                    case BagItems.RoseQuartz:
                        Prism(b, V(0f, 0f, 0f), V(0.05f, 1f, 0f), 0.115f, 0.3f, 6, gem, seed, 0.42f, 0.35f, 0.92f); Prism(b, V(-0.12f, 0f, 0.02f), V(-0.45f, 1f, 0.1f), 0.085f, 0.22f, 6, gem, seed + 1, 0.42f, 0.35f, 0.92f);
                        Prism(b, V(0.12f, 0f, 0f), V(0.5f, 1f, -0.05f), 0.08f, 0.2f, 6, gem, seed + 2, 0.42f, 0.35f, 0.92f); Prism(b, V(0.03f, 0f, -0.1f), V(0.1f, 1f, -0.6f), 0.07f, 0.16f, 6, gem, seed + 3, 0.42f, 0.35f, 0.92f);
                        break;
                    case BagItems.Amethyst:
                        for (int k = 0; k < 17; k++)
                        {
                            float a = k * 2.4f, r = 0.032f * Mathf.Sqrt(k);
                            Prism(b, V(Mathf.Cos(a) * r, 0.08f + 0.35f * r, Mathf.Sin(a) * r * 0.86f), V(-Mathf.Cos(a) * r * 1.5f, 1f, -Mathf.Sin(a) * r * 1.5f), 0.034f, 0.15f - 0.25f * r + 0.05f * H(k, 1), 6, gem, k, 0.45f);
                        }
                        break;
                    case BagItems.Garnet: Ball(b, V(0f, 0.15f, 0f), 0.155f, gem, 4); Ball(b, V(0.19f, 0.075f, -0.05f), 0.08f, gem, 7); break;
                    case BagItems.Topaz: Prism(b, Vector3.Zero, V(0.06f, 1f, 0f), 0.11f, 0.38f, 8, gem, 3, 0.3f, 0.32f, 0.9f, 0.8f); Prism(b, V(0.11f, 0f, -0.04f), V(0.45f, 1f, -0.2f), 0.06f, 0.2f, 8, gem, 9, 0.3f, 0.3f); break;
                    case BagItems.Emerald:
                        Prism(b, V(0f, 0.04f, 0f), V(0.08f, 1f, 0.02f), 0.095f, 0.32f, 6, gem, 5, 0.06f, 0.85f); Prism(b, V(-0.11f, 0.03f, 0f), V(-0.35f, 1f, 0.1f), 0.06f, 0.2f, 6, gem, 6, 0.08f, 0.85f);
                        Prism(b, V(0.09f, 0.02f, -0.08f), V(0.4f, 1f, -0.4f), 0.05f, 0.15f, 6, gem, 8, 0.08f, 0.85f);
                        break;
                    case BagItems.Sapphire: Double(b, Vector3.Zero, V(0.1f, 1f, 0.05f), 0.13f, 0.4f, 6, gem, 2, 0.08f); break;
                    case BagItems.Ruby: Prism(b, Vector3.Zero, Vector3.Up, 0.15f, 0.2f, 6, gem, 2, 0.42f, 0.62f, 0.72f); break;
                    case BagItems.Diamond: Prism(b, V(0f, 0.17f, 0f), Vector3.Up, 0.17f, 0.11f, 8, gem, 3, 1f, 0.55f); Prism(b, V(0f, 0.17f, 0f), Vector3.Down, 0.17f, 0.17f, 8, gem, 4, 1f); break;
                    default:
                        for (int k = 0; k < 13; k++)
                        {
                            var d = V(Mathf.Cos(k * 2.4f) * 0.9f, 0.15f + 0.75f * H(k, 2), Mathf.Sin(k * 2.4f) * 0.9f).Normalized();
                            b.Lump(V(d.X * 0.135f, 0.13f + d.Y * 0.1f, d.Z * 0.11f), V(0.055f, 0.045f, 0.05f), WithAlpha(k % 3 == 0 ? OpalFire : k % 3 == 1 ? OpalGold : OpalTeal, 1f), k, 1, 0.2f);
                        }
                        break;
                }
            });
            if (gem == BagItems.Amethyst)
                for (int k = 0; k < 16; k++)
                {
                    // (half a geode: a bowl of grey rind with the crystals in it)
                    Vector3 P(int q, float r, float y) { float a = Mathf.Tau * q / 16f; return V(Mathf.Cos(a) * r * (1f + 0.06f * Mathf.Sin(a * 3f)), y + (y > 0f ? 0.02f * Mathf.Sin(a * 5f) : 0f), Mathf.Sin(a) * r * 0.86f); }
                    var rind = Shade(Palette.Hex("#8d8590"), (H(k, 3) - 0.5f) * 0.2f);
                    Quad(b, P(k, 0.07f, 0f), P(k + 1, 0.07f, 0f), P(k + 1, 0.2f, 0.14f), P(k, 0.2f, 0.14f), rind, V(0f, 0.1f, 0f));
                    Quad(b, P(k, 0.2f, 0.14f), P(k + 1, 0.2f, 0.14f), P(k + 1, 0.16f, 0.16f), P(k, 0.16f, 0.16f), Palette.Hex("#e9e1ee"), V(0f, -1f, 0f));
                    Quad(b, P(k, 0.16f, 0.16f), P(k + 1, 0.16f, 0.16f), P(k + 1, 0.05f, 0.08f), P(k, 0.05f, 0.08f), Palette.Hex("#6d3fa4"), V(0f, -1f, 0f));
                }
            else if (gem == BagItems.Emerald)
                for (int k = 0; k < 5; k++) b.Lump(V(Mathf.Cos(k * 1.3f) * 0.11f, 0.035f, Mathf.Sin(k * 1.3f) * 0.1f), V(0.09f, 0.05f, 0.08f), Shade(Palette.Hex("#cfc8c2"), (H(k, 4) - 0.6f) * 0.3f), k, 1, 0.25f, box: 0.3f);
            else if (gem == BagItems.EmberOpal) b.Lump(V(0f, 0.13f, 0f), V(0.17f, 0.13f, 0.14f), OpalRind, 5, 2, 0.16f);
            none.Dispose();
        }

        // ---------------------------------------------------------------- the pickaxe

        static readonly Color Steel = Palette.Hex("#9aa3ad"), SteelL = Palette.Hex("#cfd6dc");

        /// <summary>Along y, its head at the top, the points along x: an ash handle with a grip of leather, a head of steel with a rune and
        /// a collar of bronze.</summary>
        internal static void Pickaxe(MeshBuilder b, float s = 1f)
        {
            int n = Fittings.Rich ? 9 : 6;
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * s), Vector3.Zero));
            using (b.Of(Finish.Wood)) b.Cylinder(Vector3.Zero, V(0f, 0.84f, 0f), 0.026f, 0.021f, WoodL, n);
            b.Lathe(Vector3.Zero, Prof(0f, -0.02f, 0.038f, -0.015f, 0.04f, 0.02f, 0.028f, 0.04f), Bronze, n);
            using (b.Of(Finish.Leather)) for (int k = 0; k < 6; k++) b.Lathe(V(0f, 0.07f + 0.035f * k, 0f), Prof(0.026f, 0f, 0.033f, 0.006f, 0.033f, 0.024f, 0.026f, 0.03f), LeatherC, n);
            float[] px = { -0.4f, -0.3f, -0.16f, -0.05f, 0.05f, 0.16f, 0.3f, 0.4f }, py = { 0.66f, 0.76f, 0.82f, 0.84f, 0.84f, 0.82f, 0.76f, 0.66f }, h = { 0.004f, 0.028f, 0.042f, 0.052f, 0.052f, 0.042f, 0.028f, 0.004f }, w = { 0.004f, 0.022f, 0.032f, 0.042f, 0.042f, 0.032f, 0.022f, 0.004f };
            (float Y, float Z)[] ring = { (1f, 0f), (0.25f, 1f), (-1f, 0.6f), (-1f, -0.6f), (0.25f, -1f) };
            Color[] tone = { SteelL, Steel, Steel.Darkened(0.2f), Steel.Darkened(0.1f), Steel.Lightened(0.12f) };
            using (b.Of(Finish.Metal))
                for (int i = 0; i < 7; i++)
                    for (int j = 0; j < 5; j++)
                    {
                        Vector3 P(int a, int q) => V(px[a], py[a] + ring[q].Y * h[a], ring[q].Z * w[a]);
                        int e = (j + 1) % 5;
                        Quad(b, P(i, j), P(i + 1, j), P(i + 1, e), P(i, e), i is 0 or 6 ? SteelL : tone[j], V((px[i] + px[i + 1]) / 2f, (py[i] + py[i + 1]) / 2f, 0f));
                    }
            b.Box(V(0f, 0.835f, 0f), V(0.1f, 0.13f, 0.1f), Bronze); b.Box(V(0f, 0.915f, 0f), V(0.07f, 0.03f, 0.07f), Gold);
            RuneFlat(b, V(0f, 0.835f, -0.052f), 0.036f, RuneOf(3), true, 0.3f);
        }

        // ---------------------------------------------------------------- the lift

        const float SH = MP.ShaftHalf;

        /// <summary>A winding wheel standing across x: a grooved rim, six spokes, a hub.</summary>
        static void WindingWheel(MeshBuilder b, Vector3 c, float r)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi / 2f), c));
            int seg = Fittings.Rich ? 24 : 12;
            b.Lathe(Vector3.Zero, Prof(r * 0.88f, -0.11f, r, -0.13f, r, -0.06f, r * 0.94f, 0f, r, 0.06f, r, 0.13f, r * 0.88f, 0.11f, r * 0.88f, -0.11f), Bronze, seg);
            for (int k = 0; k < 6; k++) { var d = V(Mathf.Cos(Mathf.Tau * k / 6f), 0f, Mathf.Sin(Mathf.Tau * k / 6f)); b.Beam(d * 0.12f, d * r * 0.9f, 0.1f, 0.1f, BronzeD); }
            b.Lathe(Vector3.Zero, Prof(0f, -0.2f, 0.14f, -0.2f, 0.2f, -0.12f, 0.2f, 0.12f, 0.14f, 0.2f, 0f, 0.2f), Gold, 10);
        }

        /// <summary>Bars crossing in lozenges between a rail at the foot and one at the top.</summary>
        static void Lattice(MeshBuilder b, float x0, float x1, float y0, float y1, float z, float step = 0.42f, Color? tint = null)
        {
            if (solid) { b.Box(V((x0 + x1) / 2f, (y0 + y1) / 2f, z), V(x1 - x0, y1 - y0, 0.1f), Bronze); return; }
            var col = tint ?? Bronze;
            float w = x1 - x0, h = y1 - y0;
            if (!Fittings.Rich) step *= 1.6f;
            int n = Math.Max(1, Mathf.RoundToInt(w / step / 1.2f)), m = Math.Max(1, Mathf.RoundToInt(h / step / 1.2f));
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    float a = x0 + w * i / n, c = x0 + w * (i + 1) / n, d = y0 + h * j / m, e = y0 + h * (j + 1) / m;
                    b.Beam(V(a, d, z), V(c, e, z), 0.035f, 0.03f, col); b.Beam(V(a, e, z + 0.02f), V(c, d, z + 0.02f), 0.035f, 0.03f, col.Darkened(0.12f));
                }
            foreach (float y in new[] { y0, y1 }) b.Beam(V(x0, y, z), V(x1, y, z), 0.09f, 0.07f, BronzeD);
        }

        /// <summary>The gate that is let down before the shaft while the cage is away: its foot at y = 0.</summary>
        internal static void ShaftGate(MeshBuilder b)
        {
            Lattice(b, -SH + 0.06f, SH - 0.06f, 0.1f, 2.1f, 0f, 0.4f, BronzeL);
            foreach (int s in Sides) b.Box(V(s * (SH - 0.06f), 1.1f, 0f), V(0.1f, 2.2f, 0.1f), BronzeD);
            b.Box(V(0f, 1.1f, 0f), V(2f * SH - 0.12f, 0.12f, 0.08f), BronzeD);
            Gem(b, V(0f, 1.1f, -0.05f), 0.2f, 0.2f, 0.05f, Gold);
        }

        /// <summary>Four piers round the shaft, a gate of stone in front with runes over it, a frame of timber and iron with two wheels, the
        /// winch beside it on the side `at`.</summary>
        static void LiftHead(MeshBuilder b, int at)
        {
            const float o = SH + 0.42f;
            foreach (int x in Sides) b.Box(V(x * (SH + 0.2f), 0.02f, 0f), V(0.4f, 0.16f, 2f * SH + 0.8f), AshL);
            b.Box(V(0f, 0.02f, SH + 0.2f), V(2f * SH, 0.16f, 0.4f), AshL); b.Box(V(0f, 0.0f, -SH - 0.25f), V(2f * SH, 0.12f, 0.5f), BronzeD);
            foreach (int x in Sides)
                foreach (int z in Sides)
                {
                    if (solid) { b.Box(V(x * o, 2f, z * o), V(0.86f, 4f, 0.86f), Ash); continue; }
                    Frus(b, (x * o - 0.5f, x * o + 0.5f, z * o - 0.5f, z * o + 0.5f, 0f), (x * o - 0.44f, x * o + 0.44f, z * o - 0.44f, z * o + 0.44f, 0.7f), AshD, 5 + x + z, 1, 0.35f, 0.6f, AshL);
                    Frus(b, (x * o - 0.36f, x * o + 0.36f, z * o - 0.36f, z * o + 0.36f, 0.7f), (x * o - 0.3f, x * o + 0.3f, z * o - 0.3f, z * o + 0.3f, 3.7f), Ash, 9 + x * 3 + z, 1, 0.5f, 0.6f);
                    b.Box(V(x * o, 1.55f, z * o), V(0.78f, 0.16f, 0.78f), Bronze); b.Box(V(x * o, 3.8f, z * o), V(0.86f, 0.24f, 0.86f), AshL);
                    if (z < 0) Gem(b, V(x * o, 2.7f, -o - 0.34f), 0.13f, 0.24f, 0.06f, BronzeL);
                }
            // the sides and the back are barred
            Lattice(b, -SH + 0.1f, SH - 0.1f, 0.25f, 3.8f, o - 0.1f);
            foreach (int x in Sides) using (b.PushXf(V(x * (o - 0.1f), 0f, 0f), 90f)) Lattice(b, -SH + 0.1f, SH - 0.1f, 0.25f, 3.8f, 0f);
            if (solid) { b.Box(V(at * (o + 1.55f), 0.75f, 0.5f), V(1f, 1.5f, 2.6f), Ash); return; }
            foreach (int z in Sides) { b.Box(V(0f, 4.12f, z * o), V(2f * o + 1f, 0.42f, 0.72f), Ash); b.Box(V(0f, 4.38f, z * o), V(2f * o + 1.24f, 0.14f, 0.9f), AshL); }
            foreach (int x in Sides)
            {
                b.Box(V(x * o, 4.12f, 0f), V(0.72f, 0.42f, 2f * o - 0.7f), Ash); b.Box(V(x * o, 4.38f, 0f), V(0.9f, 0.14f, 2f * o - 0.8f), AshL);
                b.Beam(V(x * (o - 0.3f), 3.1f, -o), V(x * (o - 1f), 3.95f, -o), 0.34f, 0.5f, Ash);
                Bracket(b, x * o, 2.05f, -o - 0.32f, 1.35f);
            }
            Frieze(b, -1.35f, 1.35f, 3.94f, -o - 0.37f, 3, 0.36f, true);
            // the frame over it
            const float top = 7.5f;
            foreach (int x in Sides)
            {
                foreach (int z in Sides)
                {
                    b.Beam(V(x * o, 4.4f, z * o), V(x * 0.85f, top, z * 0.62f), 0.3f, 0.3f, WoodM);
                    b.Box(V(x * (o - 0.02f), 4.62f, z * (o - 0.03f)), V(0.46f, 0.4f, 0.46f), Iron); b.Box(V(x * 0.86f, top, z * 0.62f), V(0.42f, 0.3f, 0.42f), Iron);
                }
                b.Beam(V(x * 1.5f, 5.85f, -1.3f), V(x * 1.5f, 5.85f, 1.3f), 0.2f, 0.22f, WoodL); b.Beam(V(x * (o - 0.1f), 4.7f, -o + 0.1f), V(x * 1.42f, 5.8f, 1.25f), 0.13f, 0.13f, WoodD); b.Beam(V(x * 0.85f, top + 0.1f, -0.85f), V(x * 0.85f, top + 0.1f, 0.85f), 0.28f, 0.28f, WoodL);
                b.Box(V(x * 0.86f, top + 0.42f, 0f), V(0.24f, 0.4f, 0.36f), BronzeD);
            }
            foreach (int z in Sides) { b.Beam(V(-1.55f, 5.85f, z * 1.3f), V(1.55f, 5.85f, z * 1.3f), 0.2f, 0.22f, WoodL); b.Beam(V(-1.05f, top + 0.12f, z * 0.62f), V(1.05f, top + 0.12f, z * 0.62f), 0.28f, 0.3f, WoodL); }
            // the winch beside it: a drum, a great toothed wheel, the chain up to the wheels
            using var _ = b.PushXf(V(at * (o + 1.55f), 0f, 0.5f));
            foreach (int z in Sides) Frus(b, (-0.2f, 0.2f, z * 0.95f - 0.24f, z * 0.95f + 0.24f, 0f), (-0.14f, 0.14f, z * 0.95f - 0.16f, z * 0.95f + 0.16f, 1.05f), Ash, 3, 1, 0.35f, 0.5f, AshL);
            b.Cylinder(V(0f, 1.1f, -1.2f), V(0f, 1.1f, 1.2f), 0.07f, 0.07f, Iron, 8); b.Cylinder(V(0f, 1.1f, -0.62f), V(0f, 1.1f, 0.5f), 0.36f, 0.36f, WoodM, 12);
            for (int k = 0; k < 8 && Fittings.Rich; k++) { float z = -0.52f + 0.13f * k; b.Cylinder(V(0f, 1.1f, z - 0.045f), V(0f, 1.1f, z + 0.045f), 0.41f, 0.41f, Iron.Darkened(0.05f * (k % 2)), 12); }
            b.Cylinder(V(0f, 1.1f, 0.58f), V(0f, 1.1f, 0.72f), 0.72f, 0.72f, Bronze, 16);
            for (int k = 0; k < 16 && Fittings.Rich; k++) { float a = Mathf.Tau * k / 16f; b.Box(V(Mathf.Cos(a) * 0.77f, 1.1f + Mathf.Sin(a) * 0.77f, 0.65f), V(0.14f, 0.14f, 0.13f), BronzeD); }
            b.Beam(V(-at * 0.2f, 1.42f, -0.1f), V(-at * 2.05f, 7.6f, -0.1f), 0.05f, 0.05f, Iron);
        }
        /// <summary>Where the wheels over the shaft turn (the lift head's frame), how large they are.</summary>
        internal const float WindY = 8f, WindR = 0.98f;
        internal static void LiftWheels(MeshBuilder b)
        {
            b.Cylinder(V(-1.05f, 0f, 0f), V(1.05f, 0f, 0f), 0.09f, 0.09f, Iron, 8);
            foreach (int s in Sides) WindingWheel(b, V(s * 0.4f, 0f, 0f), WindR);
        }

        /// <summary>Half the cage; its lever.</summary>
        internal const float CageHalf = SH - 0.14f;
        internal static readonly Vector3 CageLever = V(CageHalf - 0.35f, 0.62f, -CageHalf + 0.35f);
        /// <summary>What goes down: a floor of oak in an iron frame, bronze sides breast high, a roof of beams with a lantern under it, the
        /// lever. Open in front.</summary>
        internal static void Cage(MeshBuilder b)
        {
            const float s = CageHalf;
            if (solid)
            {
                b.Box(V(0f, -0.05f, 0f), V(2f * s, 0.14f, 2f * s), WoodM);
                foreach (int x in Sides) b.Box(V(x * s, 0.7f, 0f), V(0.12f, 1.4f, 2f * s), Bronze);
                b.Box(V(0f, 0.7f, s), V(2f * s, 1.4f, 0.12f), Bronze);
                return;
            }
            for (int i = 0; i < 8; i++) b.Box(V(-s + 2f * s * (i + 0.5f) / 8f, -0.03f, 0f), V(2f * s / 8f - 0.02f, 0.1f, 2f * s), Shade(WoodM, (H(i, 8) - 0.5f) * 0.25f));
            foreach (int x in Sides) { b.Box(V(x * s, -0.03f, 0f), V(0.12f, 0.2f, 2f * s + 0.12f), Iron); b.Box(V(0f, -0.03f, x * s), V(2f * s + 0.12f, 0.2f, 0.12f), Iron); }
            foreach (int x in Sides)
            {
                foreach (int z in Sides) { b.Beam(V(x * s, 0f, z * s), V(x * s, 2.65f, z * s), 0.13f, 0.13f, BronzeD); b.Sphere(V(x * s, 0.95f, z * s), 0.1f, Gold, 5, 8); }
                using (b.PushXf(V(x * s, 0f, 0f), 90f)) Lattice(b, -s, s, 0.12f, 0.95f, 0f, 0.4f);
                b.Beam(V(x * s, 2.65f, -s), V(x * s, 2.65f, s), 0.14f, 0.14f, Bronze); b.Beam(V(x * s, 2.65f, 0f), V(0f, 3.25f, 0f), 0.09f, 0.09f, Iron);
            }
            Lattice(b, -s, s, 0.12f, 0.95f, s, 0.4f);
            foreach (int z in Sides) { b.Beam(V(-s, 2.65f, z * s), V(s, 2.65f, z * s), 0.14f, 0.14f, Bronze); b.Beam(V(0f, 2.65f, z * s), V(0f, 3.25f, 0f), 0.09f, 0.09f, Iron); }
            b.Lathe(V(0f, 3.3f, 0f), Prof(0.12f, -0.05f, 0.2f, -0.05f, 0.2f, 0.05f, 0.12f, 0.05f, 0.12f, -0.05f), Gold, 10);
            Lantern(b, V(0f, 2.3f, 0f), 1.5f, 0.5f);
            Vector3 l = CageLever;
            b.Box(V(l.X, 0.3f, l.Z), V(0.3f, 0.6f, 0.3f), BronzeD); b.Box(V(l.X, 0.63f, l.Z), V(0.36f, 0.08f, 0.36f), Gold);
        }
        /// <summary>The handle of the cage's lever, from its pivot up.</summary>
        internal static void LeverArm(MeshBuilder b) { b.Beam(Vector3.Zero, V(0f, 0.54f, 0f), 0.05f, 0.05f, Iron); b.Sphere(V(0f, 0.57f, 0f), 0.075f, RedC, 6, 9); }
        /// <summary>The chains the cage hangs on, a metre of them (drawn out to their length).</summary>
        internal static void Chains(MeshBuilder b) { foreach (int s in Sides) b.Cylinder(V(0f, 0f, s * 0.06f), V(0f, 1f, s * 0.06f), 0.035f, 0.035f, Iron, 6, false, false); }

        /// <summary>The post with the bell that calls the cage.</summary>
        internal static void CallBell(MeshBuilder b)
        {
            b.Turned(Vector3.Zero, Prof(0.24f, 0f, 0.24f, 0.14f, 0.14f, 0.22f, 0.12f, 0.9f, 0.18f, 0.96f, 0.18f, 1.04f, 0f, 1.06f), Ash, 8, 0f, 3);
            if (solid) return;
            b.Beam(V(0f, 1f, 0f), V(0f, 1.62f, 0f), 0.06f, 0.06f, BronzeD); b.Beam(V(0f, 1.6f, 0.05f), V(0f, 1.6f, -0.3f), 0.05f, 0.05f, BronzeD);
            b.Lathe(V(0f, 1.32f, -0.24f), Prof(0f, 0.22f, 0.05f, 0.22f, 0.08f, 0.14f, 0.1f, 0.06f, 0.15f, 0f, 0.13f, 0f, 0f, 0.1f), Gold, 12);
            b.Cylinder(V(0f, 1.36f, -0.24f), V(0f, 1.02f, -0.24f), 0.012f, 0.012f, Cream, 5); b.Sphere(V(0f, 1.0f, -0.24f), 0.04f, RedC, 5, 7);
        }

        // ---------------------------------------------------------------- the toolsmith's

        static readonly Color SlateC = Palette.Hex("#4f5a68");

        /// <summary>A roof with its ridge along x, slates in courses, bronze along the edges.</summary>
        static void SlateRoof(MeshBuilder b, float w, float d, float y0, float y1, int seed)
        {
            foreach (int s in Sides)
            {
                Quad(b, V(-w, y0, s * d), V(w, y0, s * d), V(w, y1, 0f), V(-w, y1, 0f), WoodD, V(0f, y1 + 9f, s * d)); Quad(b, V(-w, y0, s * d), V(w, y0, s * d), V(w, y1, 0f), V(-w, y1, 0f), WoodD, V(0f, -9f, 0f));
                int n = Fittings.Rich ? 6 : 3, m = Mathf.RoundToInt(w * 2f / (Fittings.Rich ? 0.42f : 0.9f));
                for (int r = 0; r < n; r++)
                {
                    float t0 = r / (float)n, t1 = (r + 1.12f) / n, z0 = s * d * (1f - t0), z1 = s * d * (1f - t1), ya = y0 + (y1 - y0) * t0, yb = y0 + (y1 - y0) * t1;
                    for (int k = 0; k < m; k++)
                    {
                        float x0 = -w + 2f * w * (k + (r % 2 == 1 ? 0.5f : 0f)) / m, x1 = Mathf.Min(w, x0 + 2f * w / m - 0.02f), e = 0.05f + 0.02f * H(seed + k, r);
                        if (x1 - x0 < 0.05f) continue;
                        var c = Shade(SlateC, (H(seed + r * 5 + s, k) - 0.5f) * 0.26f);
                        Quad(b, V(x0, ya + e, z0), V(x1, ya + e, z0), V(x1, yb + e * 0.4f, z1), V(x0, yb + e * 0.4f, z1), c, V(0f, -9f, 0f));
                        Quad(b, V(x0, ya + e, z0), V(x1, ya + e, z0), V(x1, ya - 0.02f, z0), V(x0, ya - 0.02f, z0), c.Darkened(0.3f), V(0f, ya, 0f));
                    }
                }
                b.Beam(V(-w - 0.05f, y0 + 0.02f, s * d), V(w + 0.05f, y0 + 0.02f, s * d), 0.12f, 0.14f, Bronze);
                foreach (int x in Sides) b.Beam(V(x * w, y0, s * d), V(x * w, y1 + 0.05f, 0f), 0.14f, 0.2f, Bronze);
            }
            b.Beam(V(-w - 0.1f, y1 + 0.06f, 0f), V(w + 0.1f, y1 + 0.06f, 0f), 0.18f, 0.18f, Bronze);
        }

        static void Grindstone(MeshBuilder b)
        {
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi / 2f), V(0f, 0.72f, 0f)))) { b.Lathe(Vector3.Zero, Prof(0f, -0.08f, 0.42f, -0.08f, 0.44f, -0.05f, 0.44f, 0.05f, 0.42f, 0.08f, 0f, 0.08f), Palette.Hex("#b9aa9a"), 18); b.Cylinder(V(0f, -0.34f, 0f), V(0f, 0.34f, 0f), 0.03f, 0.03f, Iron, 7); }
            foreach (int s in Sides) foreach (int z in Sides) b.Beam(V(s * 0.22f, 0f, z * 0.36f), V(s * 0.22f, 0.76f, 0f), 0.08f, 0.08f, WoodM);
            b.Beam(V(0.34f, 0.72f, 0f), V(0.34f, 0.5f, 0.1f), 0.04f, 0.04f, Iron); b.Box(V(0f, 0.24f, 0f), V(0.36f, 0.2f, 0.7f), WoodD); b.Box(V(0f, 0.35f, 0f), V(0.28f, 0.02f, 0.6f), Palette.Hex("#5f8fae"));
        }

        /// <summary>The floor of the forge and the stall, over the yard's.</summary>
        internal const float YardStep = 0.12f;

        /// <summary>What a dwarf stands on to look over a counter: its foot, how high it is.</summary>
        internal const float StepUp = 0.3f;
        internal static readonly Vector3 SmithStep = V(0.95f, YardStep, -0.86f), DealerStep = V(0.75f, YardStep + 0.04f, -0.42f);
        static void StandOn(MeshBuilder b, Vector3 at)
        {
            b.Box(at + V(0f, StepUp - 0.04f, 0f), V(0.95f, 0.08f, 0.6f), WoodL);
            foreach (int x in Sides) b.Box(at + V(x * 0.36f, (StepUp - 0.08f) / 2f, 0f), V(0.12f, StepUp - 0.08f, 0.5f), WoodM);
        }

        /// <summary>Where the toolsmith's forge stands (the city's frame).</summary>
        internal static Transform3D SmithFire => new Transform3D(new Basis(Vector3.Up, Mathf.Pi), V(MP.SmithX, 0f, MP.SmithZ)) * new Transform3D(Basis.Identity, V(-1.15f, YardStep, 1.9f - 0.75f - (Back - 0.6f)));

        /// <summary>The toolsmith's: the forge at the back, the anvil before it, a wall of picks to choose from, a counter in front.</summary>
        static void Smithy(MeshBuilder b)
        {
            const float w = 2.7f, d = 1.9f, f = YardStep;
            if (solid)
            {
                b.Box(V(0f, f / 2f, 0.1f), V(2f * w + 0.5f, f, 2f * d + 0.5f), AshD);
                foreach (int x in Sides) foreach (int z in Sides) b.Box(V(x * w, 1.4f, z * d), V(0.36f, 2.8f, 0.36f), WoodM);
                b.Box(V(-1.15f, 1.2f, d - 0.3f), V(2.3f, 2.4f, 1.3f), Ash); b.Box(V(1.45f, 1.4f, d - 0.05f), V(2.7f, 2.6f, 0.2f), WoodD);
                b.Box(V(0.8f, 0.4f, -d + 0.27f), V(3.1f, 0.72f, 0.74f), Ash); b.Box(V(0.25f, 0.5f, 0.25f), V(0.62f, 0.9f, 0.5f), Iron);
                b.Box(V(-2.1f, 0.6f, -0.35f), V(0.9f, 1.1f, 0.7f), Ash); b.Box(V(2.3f, 0.6f, 0.55f), V(0.72f, 1f, 0.72f), WoodM);
                // the roof's two slopes, the chimney
                foreach (int z in Sides) Quad(b, V(-w - 0.45f, 2.72f, z * (d + 0.55f)), V(w + 0.45f, 2.72f, z * (d + 0.55f)), V(w + 0.45f, 4.05f, 0f), V(-w - 0.45f, 4.05f, 0f), AshD, V(0f, 0f, 0f));
                b.Box(V(-1.15f, 3.7f, d - 0.43f), V(0.75f, 2.6f, 0.75f), Ash);
                return;
            }
            Frus(b, (-w - 0.25f, w + 0.25f, -d - 0.05f, d + 0.3f, -0.05f), (-w - 0.2f, w + 0.2f, -d, d + 0.25f, f), AshD, 3, 1, 0.2f, 0.9f, AshD);
            Paves(b, -w - 0.15f, w + 0.15f, -d + 0.05f, d + 0.2f, f - 0.03f, 0.8f, Palette.Hex("#7d706a"), 4);
            foreach (int x in Sides)
            {
                foreach (int z in Sides)
                {
                    Frus(b, (x * w - 0.24f, x * w + 0.24f, z * d - 0.24f, z * d + 0.24f, 0.1f), (x * w - 0.18f, x * w + 0.18f, z * d - 0.18f, z * d + 0.18f, 0.75f), Ash, 7 + x + z, 1, 0.33f, 0.4f, AshL);
                    b.Beam(V(x * w, 0.7f, z * d), V(x * w, 2.75f, z * d), 0.24f, 0.24f, WoodM); b.Box(V(x * w, 0.95f, z * d), V(0.3f, 0.1f, 0.3f), Bronze); b.Box(V(x * w, 2.55f, z * d), V(0.32f, 0.12f, 0.32f), Bronze);
                }
                b.Beam(V(x * w, 2.72f, -d - 0.3f), V(x * w, 2.72f, d + 0.3f), 0.22f, 0.2f, WoodL); b.Beam(V(x * w, 2.1f, -d), V(x * (w - 0.6f), 2.66f, -d), 0.13f, 0.13f, WoodL);
                b.Beam(V(-w - 0.3f, 2.68f, x * d), V(w + 0.3f, 2.68f, x * d), 0.2f, 0.22f, WoodL);
                Bracket(b, x * w, 1.65f, -d - 0.12f, 1.1f);
            }
            SlateRoof(b, w + 0.45f, d + 0.55f, 2.72f, 4.05f, 6);
            using (b.PushXf(V(-1.15f, f, d - 0.75f - (Back - 0.6f)))) DwarfForge(b, -1, 3);
            b.Box(V(-1.15f, 3.6f, d - 0.43f), V(0.62f, 1.9f, 0.56f), BronzeD); Frus(b, (-1.55f, -0.75f, d - 0.83f, d - 0.03f, 4.4f), (-1.5f, -0.8f, d - 0.78f, d - 0.08f, 5f), Ash, 5, 1, 0.3f, 0.5f, AshL);
            using (b.PushXf(V(0.25f, f, 0.25f), 20f)) DwarfAnvil(b, -1, 2);
            using (b.PushXf(V(-2.1f, f, -0.35f), 90f)) Grindstone(b);
            // the wall of picks
            for (int i = 0; i < 7; i++) b.Box(V(0.3f + 0.38f * i, 1.45f, d - 0.06f), V(0.36f, 2.2f, 0.08f), Shade(WoodD, (H(i, 3) - 0.5f) * 0.24f));
            foreach (float y in new[] { 0.95f, 1.9f }) b.Box(V(1.45f, y, d - 0.14f), V(2.55f, 0.09f, 0.1f), BronzeD);
            for (int i = 0; i < 3; i++) using (b.PushXf(V(0.62f + 0.82f * i, 0.78f + 0.1f * (i % 2), d - 0.24f))) Pickaxe(b, 1.15f);
            StandOn(b, SmithStep);
            // the counter: stone below, oak on top, a pick of each make on it
            Frus(b, (-0.7f, 2.3f, -d - 0.05f, -d + 0.6f, f), (-0.7f, 2.3f, -d, -d + 0.55f, 0.6f), Ash, 8, 1, 0.33f, 0.6f);
            b.RoundBox(V(0.8f, 0.67f, -d + 0.27f), V(3.2f, 0.12f, 0.78f), 0.04f, WoodL, 2); Frieze(b, -0.6f, 2.2f, 0.23f, -d - 0.05f, 9, 0.3f);
            for (int k = 0; k < 3; k++) b.Box(V(1.6f + 0.06f * (k % 2), 0.765f + 0.075f * k, -d + 0.3f), V(0.34f - 0.05f * k, 0.07f, 0.16f), k == 0 ? Steel : k == 1 ? SteelL : BronzeL);
            b.Lathe(V(2.1f, 0.73f, -d + 0.26f), Prof(0f, 0f, 0.09f, 0f, 0.12f, 0.1f, 0.1f, 0.2f, 0.12f, 0.24f, 0f, 0.22f), Bronze, 10);
            for (int k = 0; k < 4; k++) { var a = V(Mathf.Cos(k * 2.1f), 0f, Mathf.Sin(k * 2.1f)); b.Cylinder(V(2.1f, 0.87f, -d + 0.26f) + a * 0.04f, V(2.1f, 1.18f, -d + 0.26f) + a * 0.12f, 0.013f, 0.013f, WoodL, 5); }
            // a barrel of handles
            PropMeshes.Tub(b, V(2.35f, f, 0.55f), 0.27f, 0.31f, 0.78f, WoodM, WoodD);
            for (int k = 0; k < 6; k++) { var a = V(Mathf.Cos(k * 2.4f), 0f, Mathf.Sin(k * 2.4f)); b.Cylinder(V(2.35f, 0.75f, 0.55f) + a * 0.12f, V(2.35f, 1.5f + 0.1f * H(k, 1), 0.55f) + a * 0.26f, 0.024f, 0.022f, Shade(WoodL, 0.1f * (k % 2)), 7); }
            // the sign: a great pick on a board
            Plate(b, Octo(2.02f, 1.07f, 0.3f, 2.61f), -d - 0.72f, -d - 0.63f, WoodD, true); Frame(b, Octo(2f, 1.05f, 0.3f, 2.62f), Octo(2.2f, 1.25f, 0.36f, 2.52f), -d - 0.78f, -d - 0.62f, Bronze, true, 0, 0f);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(-28f)), V(0f, 3.12f, -d - 0.78f)))) using (b.PushXf(V(0f, -0.95f, 0f))) Pickaxe(b, 1.9f);
        }

        // ---------------------------------------------------------------- the dealer in goods from above

        /// <summary>A counter under a striped awning, shelves behind, and on it all that never grows under a mountain.</summary>
        static void DealerStall(MeshBuilder b)
        {
            const float w = 2.6f, d = 1.55f, f = YardStep;
            if (solid)
            {
                b.Box(V(0f, f / 2f + 0.02f, 0.1f), V(2f * w + 0.4f, f + 0.04f, 2f * d + 0.4f), AshD);
                foreach (int x in Sides) foreach (int z in Sides) b.Box(V(x * w, 1.4f, z * d), V(0.28f, 2.8f, 0.28f), WoodM);
                b.Box(V(0f, 0.42f, -d + 0.28f), V(4.4f, 0.66f, 0.84f), Ash); b.Box(V(0f, 1.1f, d - 0.05f), V(4.6f, 2.1f, 0.5f), WoodD);
                b.Box(V(-1.95f, 0.3f, -d - 0.62f), V(0.85f, 0.6f, 0.65f), WoodL); b.Box(V(2f, 0.45f, -d - 0.6f), V(0.66f, 0.9f, 0.66f), WoodM);
                // the awning
                Quad(b, V(-w - 0.35f, 2.42f, -d - 0.75f), V(w + 0.35f, 2.42f, -d - 0.75f), V(w + 0.35f, 2.67f, -d - 0.1f), V(-w - 0.35f, 2.67f, -d - 0.1f), Cream, Vector3.Zero);
                Quad(b, V(-w - 0.35f, 2.67f, -d - 0.1f), V(w + 0.35f, 2.67f, -d - 0.1f), V(w + 0.35f, 3.36f, d + 0.25f), V(-w - 0.35f, 3.36f, d + 0.25f), Cream, Vector3.Zero);
                return;
            }
            Frus(b, (-w - 0.2f, w + 0.2f, -d - 0.05f, d + 0.25f, -0.05f), (-w - 0.15f, w + 0.15f, -d, d + 0.2f, f), AshD, 3, 1, 0.2f, 0.9f, AshD);
            for (int i = 0; i < 14; i++) b.Box(V(-w - 0.1f + (2f * w + 0.2f) * (i + 0.5f) / 14f, 0.14f, 0.1f), V((2f * w + 0.2f) / 14f - 0.02f, 0.05f, 2f * d + 0.1f), Shade(WoodM, (H(i, 6) - 0.5f) * 0.25f));
            foreach (int x in Sides)
            {
                foreach (var (z, h) in new[] { (-d, 2.55f), (d, 3.25f) })
                {
                    b.Beam(V(x * w, 0.1f, z), V(x * w, h, z), 0.2f, 0.2f, WoodM); b.Box(V(x * w, 0.35f, z), V(0.28f, 0.42f, 0.28f), Bronze); b.Box(V(x * w, h - 0.2f, z), V(0.27f, 0.12f, 0.27f), Bronze);
                    Gem(b, V(x * w, h - 0.75f, z - 0.1f), 0.07f, 0.14f, 0.04f, Gold);
                }
                b.Beam(V(x * w, 2.55f, -d), V(x * w, 3.25f, d), 0.14f, 0.16f, WoodL); b.Beam(V(x * w, 2f, -d), V(x * w, 2.42f, -d - 0.7f), 0.08f, 0.08f, WoodL);
            }
            // the awning, in stripes, with a cut edge
            const int m = 11;
            (float Z, float Y)[] line = { (-d - 0.75f, 2.42f), (-d - 0.1f, 2.67f), (0f, 2.97f), (d + 0.25f, 3.36f) };
            using (b.Of(Finish.Cloth))
                for (int k = 0; k < m; k++)
                {
                    float x0 = -w - 0.35f + (2f * w + 0.7f) * k / m, x1 = -w - 0.35f + (2f * w + 0.7f) * (k + 1) / m, z = -d - 0.76f;
                    var c = k % 2 == 1 ? TealC : Cream;
                    for (int q = 0; q < 3; q++)
                    {
                        var (za, ya) = line[q]; var (zb, yb) = line[q + 1];
                        Quad(b, V(x0, ya, za), V(x1, ya, za), V(x1, yb, zb), V(x0, yb, zb), c, V(0f, -9f, 0f)); Quad(b, V(x0, ya - 0.04f, za), V(x1, ya - 0.04f, za), V(x1, yb - 0.04f, zb), V(x0, yb - 0.04f, zb), c.Darkened(0.3f), V(0f, 19f, 0f));
                    }
                    foreach (int s in Sides) { Quad(b, V(x0, 2.42f, z), V(x1, 2.42f, z), V(x1, 2.17f, z), V(x0, 2.17f, z), c, V(0f, 2f, z + s)); Tri(b, V(x0, 2.17f, z), V(x1, 2.17f, z), V((x0 + x1) / 2f, 2f, z), c, V(0f, 2f, z + s)); }
                    if (Fittings.Rich) b.Sphere(V((x0 + x1) / 2f, 1.98f, z), 0.04f, Gold, 5, 7);
                }
            b.Beam(V(-w - 0.4f, 2.42f, -d - 0.74f), V(w + 0.4f, 2.42f, -d - 0.74f), 0.09f, 0.09f, Bronze);
            StandOn(b, DealerStep);
            // the counter, a cloth over it, the scales
            Frus(b, (-2.1f, 2.1f, -d - 0.05f, -d + 0.62f, f), (-2.1f, 2.1f, -d, -d + 0.58f, 0.62f), Ash, 8, 1, 0.34f, 0.62f);
            b.RoundBox(V(0f, 0.69f, -d + 0.28f), V(4.4f, 0.12f, 0.84f), 0.04f, WoodL, 2); Frieze(b, -2f, 2f, 0.22f, -d - 0.05f, 4, 0.32f);
            using (b.Of(Finish.Cloth)) { b.Box(V(0f, 0.758f, -d + 0.28f), V(1.5f, 0.015f, 0.86f), RedC); b.Box(V(0f, 0.58f, -d - 0.16f), V(1.5f, 0.36f, 0.015f), RedC); }
            foreach (int s in Sides) b.Box(V(s * 0.68f, 0.58f, -d - 0.17f), V(0.06f, 0.36f, 0.015f), Gold);
            b.Lathe(V(0f, 0.76f, -d + 0.35f), Prof(0f, 0f, 0.16f, 0f, 0.15f, 0.04f, 0.04f, 0.08f, 0.03f, 0.5f, 0.06f, 0.54f, 0f, 0.6f), Gold, 10); b.Beam(V(-0.36f, 1.26f, -d + 0.35f), V(0.36f, 1.32f, -d + 0.35f), 0.035f, 0.045f, Gold);
            foreach (var (x, y) in new[] { (-0.35f, 0.96f), (0.35f, 1.02f) })
            {
                foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) b.Beam(V(x, y + 0.27f, -d + 0.35f), V(x + 0.13f * Mathf.Cos(a), y, -d + 0.35f + 0.13f * Mathf.Sin(a)), 0.01f, 0.01f, BronzeD);
                b.Lathe(V(x, y - 0.03f, -d + 0.35f), Prof(0f, 0f, 0.1f, 0.01f, 0.15f, 0.05f, 0.14f, 0.05f, 0f, 0.025f), BronzeL, 12);
            }
            // the wares
            var fruit = Palette.Hex("#cf3a32"); var plum = Palette.Hex("#5a3a78"); var pumpkin = Palette.Hex("#e8822c");
            using (b.PushXf(new Transform3D(Basis.Identity, V(-1.65f, 0.75f, -d + 0.3f)))) PropMeshes.Pumpkin1(b, Vector3.Zero, 0.95f, pumpkin);
            using (b.PushXf(new Transform3D(Basis.Identity, V(-1.15f, 0.75f, -d + 0.4f)))) PropMeshes.Pumpkin1(b, Vector3.Zero, 0.65f, pumpkin.Darkened(0.12f));
            foreach (var (x, r, c, n, fr) in new[] { (1.15f, 0.25f, fruit, 14, 0.075f), (1.72f, 0.23f, plum, 16, 0.06f) })
            {
                PropMeshes.Woven(b, V(x, 0.75f, -d + 0.32f), r * 0.8f, r, 0.15f, WoodL);
                for (int k = 0; k < n; k++) { float a = k * 2.4f, q = r * 0.2f * Mathf.Sqrt(k) * 0.95f; b.Sphere(V(x + Mathf.Cos(a) * q, 0.9f + 0.03f * H(k, 2), -d + 0.32f + Mathf.Sin(a) * q), fr, Shade(c, (H(k, 5) - 0.5f) * 0.2f), 6, 9); }
            }
            using (b.PushXf(V(-1.95f, 0f, -d - 0.62f), 10f)) PropMeshes.OpenCrate(b, 0.8f, 0.6f, 0.5f, WoodL);
            for (int k = 0; k < 5; k++) PropMeshes.CabbageHead(b, V(-1.95f + (k % 3 - 1) * 0.22f, 0.42f, -d - 0.62f + (k / 3 - 0.5f) * 0.24f), 0.14f, k);
            PropMeshes.Tub(b, V(2f, 0f, -d - 0.6f), 0.28f, 0.32f, 0.8f, WoodM, Palette.Hex("#5f8fae"));
            for (int k = 0; k < 5; k++) b.Lump(V(2f + 0.13f * Mathf.Cos(k * 1.7f), 0.84f, -d - 0.6f + 0.13f * Mathf.Sin(k * 1.7f)), V(0.07f, 0.2f, 0.045f), Palette.Hex(k % 2 == 0 ? "#7fa3b5" : "#c2d2d8"), k, 1, 0.1f);
            foreach (float x in new[] { -1.45f, 0f, 1.45f }) using (b.PushXf(V(x, 0.15f, d - 0.05f - Back + 0.1f))) DwarfShelf(b, -1, (int)(x * 10f) + 30, x == 0f ? "ingots" : "crocks");
            foreach (int s in Sides) Lantern(b, V(s * 0.95f, 1.95f, -0.55f), 1.3f, 0.75f);
            foreach (int s in Sides)
                for (int k = 0; k < 8 && Fittings.Rich; k++) { var a = V(Mathf.Cos(k * 1.6f), 0f, Mathf.Sin(k * 1.6f)); b.Beam(V(s * 1.55f, 2.6f, -0.2f) + a * 0.05f, V(s * 1.55f, 2.2f, -0.2f) + a * 0.12f, 0.028f, 0.02f, k % 2 == 1 ? Palette.Hex("#8f7ac0") : GreenC); }
        }

        /// <summary>What was dug out before anybody asked for gems: a heap by the wall, crystals growing in it.</summary>
        static void SpoilHeap(MeshBuilder b)
        {
            Heap(b, Vector3.Zero, 1.9f, 1.2f, 5, Fittings.Rich ? 46 : 18);
            Crystal(b, V(0.3f, 0.7f, -0.4f), 1f, 0.13f, 3);
        }

        // ---------------------------------------------------------------- the yard, in the city's frame

        /// <summary>The yard's parts (the city's frame): the lift's head, the forge, the stall.</summary>
        static IEnumerable<HallsPart> YardParts()
        {
            // (they look into the hall, along +z)
            yield return new("LiftHead", b => { using (b.PushXf(V(MP.LiftX, 0f, MP.LiftZ), 180f)) LiftHead(b, -1); }, true);
            yield return new("Smithy", b => { using (b.PushXf(V(MP.SmithX, 0f, MP.SmithZ), 180f)) Smithy(b); }, true);
            yield return new("DealerStall", b => { using (b.PushXf(V(MP.DealerX, 0f, MP.DealerZ), 180f)) DealerStall(b); }, true);
            yield return new("Spoil", b => { using (b.PushXf(V(-24.6f, 0f, -12.6f))) SpoilHeap(b); using (b.PushXf(V(MP.LiftX, 0f, -2.6f))) { Track(b, 0f, 6f); if (!solid) using (b.PushXf(V(0f, 0.12f, 3.4f))) MineCart(b, 9); else b.Box(V(0f, 0.6f, 3.4f), V(1f, 1.2f, 1.5f), Iron); } }, true);
        }

        /// <summary>Rails and sleepers along z from z0 to z1.</summary>
        static void Track(MeshBuilder b, float z0, float z1)
        {
            if (solid) return;
            foreach (int q in Sides) b.Box(V(q * 0.41f, 0.11f, (z0 + z1) / 2f), V(0.06f, 0.12f, z1 - z0), Iron);
            for (float z = z0 + 0.3f; z < z1; z += 0.7f) b.Box(V(0f, 0.07f, z), V(1.24f, 0.07f, 0.18f), Shade(WoodD, (H((int)(z * 10f), 3) - 0.5f) * 0.2f));
        }

        // ---------------------------------------------------------------- down there, in the city's frame

        /// <summary>The shaft's walls: courses of stone at both ends, bare rock between, two guides of timber with iron shoes.</summary>
        internal static void Shaft(MeshBuilder b)
        {
            const float x = MP.LiftX, z = MP.LiftZ, r = SH + 0.02f, foot = MP.StationY + MP.StationH, top = -0.02f;
            var mid = V(x, 0f, z);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Pi / 2f * i;
                Vector3 n = V(Mathf.Round(Mathf.Cos(a)), 0f, Mathf.Round(Mathf.Sin(a))), t = V(-n.Z, 0f, n.X);
                Vector3 P(float u, float y) => mid + n * r + t * (u * r) + Vector3.Up * y;
                void Face(float y0, float y1, Color c, int seed)
                {
                    var m = P(0f, (y0 + y1) / 2f);
                    Blocks(b, P(-1f, y0), P(1f, y0), P(1f, y1), P(-1f, y1), c, seed, m + n * 9f, 0.7f, 1.1f);
                }
                Face(top - 5f, top, AshD, 31 + i);
                if (solid) Face(foot, top - 5f, Rk, 0);
                else
                    using (b.PushXf(new Transform3D(new Basis(-t, Vector3.Up, n), mid + n * r))) Rough(b, -r, r, foot, top - 5f, 40 + i * 7, 0.22f, 0.8f, 0.24f);
            }
            if (solid) return;
            foreach (int s in Sides) b.Box(V(x + s * (SH - 0.07f), (foot + top) / 2f, z), V(0.12f, top - foot, 0.16f), WoodD);
            for (float y = foot + 1f; y < top; y += 4f) foreach (int s in Sides) b.Box(V(x + s * (SH - 0.07f), y, z), V(0.16f, 0.3f, 0.24f), Iron);
        }

        /// <summary>The rock behind the shaft, as if the mountain were cut through there: who watches the ride from outside sees it on either
        /// side of the shaft. It looks along -z; its middle is the shaft's.</summary>
        internal static void Cut(MeshBuilder b) => Rough(b, -22f, 22f, MP.StationY - 3f, 3f, 77, 0.5f, 1.5f, 0f, null, -0.12f);

        /// <summary>The station at the shaft's foot: a hall of masonry with a rib, the mouth to the rock in its far wall under a gate of
        /// stone, the posts the cage comes down between.</summary>
        internal static void Station(MeshBuilder b)
        {
            const float x0 = MP.StationX0, x1 = MP.StationX1, z0 = MP.StationZ0, z1 = MP.StationZ1, y0 = MP.StationY, h = MP.StationH, y1 = y0 + h, cut = 1.3f, lx = MP.LiftX, lz = MP.LiftZ;
            var mid = V((x0 + x1) / 2f, y0 + h / 2f, (z0 + z1) / 2f);
            const float mh = 2f * MP.B, m0 = lx - 2f * MP.B, m1 = lx + 2f * MP.B;
            void Side(Vector3 a, Vector3 c, float lo, float hi, Color col, int seed) { var m = (a + c) / 2f; Blocks(b, a + Vector3.Up * lo, c + Vector3.Up * lo, c + Vector3.Up * hi, a + Vector3.Up * hi, col, seed, m + V(m.X - mid.X, lo + h / 2f, m.Z - mid.Z) * 4f, 0.7f, 1.3f); }
            Vector3 F(float x, float z) => V(x, y0, z);
            Side(F(x0, z0), F(x1, z0), 0f, h - cut, Ash, 51); Side(F(x0, z0), F(x0, z1), 0f, h - cut, Ash, 52); Side(F(x1, z0), F(x1, z1), 0f, h - cut, Ash, 53);
            Side(F(x0, z1), F(m0, z1), 0f, h - cut, Ash, 54); Side(F(m1, z1), F(x1, z1), 0f, h - cut, Ash, 55); Side(F(m0, z1), F(m1, z1), mh, h - cut, Ash, 56);
            // the ceiling, its edges cut, a hole in it for the shaft
            float yc = y1 - cut;
            Quad(b, V(x0, yc, z0), V(x0, yc, z1), V(x0 + cut, y1, z1), V(x0 + cut, y1, z0), RkD, V(x0, y1 + 4f, mid.Z)); Quad(b, V(x1, yc, z0), V(x1, yc, z1), V(x1 - cut, y1, z1), V(x1 - cut, y1, z0), RkD, V(x1, y1 + 4f, mid.Z));
            foreach (float z in new[] { z0, z1 }) Quad(b, V(x0, yc, z), V(x1, yc, z), V(x1 - cut, y1, z), V(x0 + cut, y1, z), AshD, V(mid.X, yc, z + (z < mid.Z ? -4f : 4f)));
            void Up(float a, float c, float e, float f) => Quad(b, V(a, y1, e), V(c, y1, e), V(c, y1, f), V(a, y1, f), RkD, V(a, y1 + 5f, e));
            Up(x0 + cut, x1 - cut, z0, lz - SH); Up(x0 + cut, x1 - cut, lz + SH, z1); Up(x0 + cut, lx - SH, lz - SH, lz + SH); Up(lx + SH, x1 - cut, lz - SH, lz + SH);
            if (solid) { Quad(b, V(x0, y0 + 0.05f, z0), V(x1, y0 + 0.05f, z0), V(x1, y0 + 0.05f, z1), V(x0, y0 + 0.05f, z1), Joint, V(mid.X, y0 - 5f, mid.Z)); }
            else
            {
                // (the cage stands in a well of its own depth, so its floor is level with the paving)
                b.Quad(V(x0, y0 - 0.02f, z0), V(x1, y0 - 0.02f, z0), V(x1, y0 - 0.02f, z1), V(x0, y0 - 0.02f, z1), Joint, Vector3.Up);
                const float w = 2.1f;
                foreach (var (a, c, e, f) in new[] { (x0, x1, z0, lz - w), (x0, x1, lz + w, z1), (x0, lx - w, lz - w, lz + w), (lx + w, x1, lz - w, lz + w) }) Paves(b, a, c, e, f, y0, 1.3f, PaveC, 61 + (int)(a * 3f + e));
            }
            foreach (int x in Sides) b.Box(V(lx + x * (SH + 0.2f), y0 + 0.02f, lz), V(0.4f, 0.14f, 2f * SH + 0.8f), AshL);
            foreach (int z in Sides) b.Box(V(lx, y0 + 0.01f, lz + z * (SH + 0.2f)), V(2f * SH, 0.12f, 0.4f), z > 0 ? BronzeD : AshL);
            // four posts, the sides and the back of the well barred
            const float o = SH + 0.24f;
            foreach (int x in Sides)
                foreach (int z in Sides) { b.Box(V(lx + x * o, y0 + h / 2f, lz + z * o), V(0.34f, h, 0.34f), WoodM); if (!solid) foreach (float y in new[] { 0.3f, 2.9f, h - 0.3f }) b.Box(V(lx + x * o, y0 + y, lz + z * o), V(0.42f, 0.2f, 0.42f), Iron); }
            using (b.PushXf(V(lx, y0, lz - o))) Lattice(b, -SH, SH, 0.15f, 2.9f, 0f);
            foreach (int x in Sides) using (b.PushXf(V(lx + x * o, y0, lz), 90f)) Lattice(b, -SH, SH, 0.15f, 2.9f, 0f);
            // the mouth: a frame of stone round it, runes over it, the pick and the lamps beside it
            using (b.PushXf(V(lx, y0, z1)))
            {
                foreach (int s in Sides) b.Box(V(s * (2f * MP.B + 0.3f), mh / 2f, -0.12f), V(0.6f, mh + 0.1f, 0.5f), AshL);
                b.Box(V(0f, mh + 0.2f, -0.12f), V(4f * MP.B + 1.5f, 0.42f, 0.56f), AshL);
                b.Box(V(0f, -0.2f, 0.06f), V(4f * MP.B, 0.46f, 0.62f), AshL);   // (the sill: the paving ends here, the rock begins)
                if (!solid)
                {
                    Frieze(b, -2.9f, 2.9f, mh + 0.5f, -0.05f, 6, 0.42f, true);
                    foreach (int s in Sides) { Bracket(b, s * 4.2f, 1.9f, -0.03f, 1.5f); Bracket(b, s * 5.8f, 1.9f, -0.03f, 1.5f); }
                }
            }
            if (!solid)
            {
                using (b.PushXf(V(lx, y0, 0f))) Track(b, lz + SH + 0.6f, z1);
                foreach (int s in Sides) using (b.PushXf(V(s < 0 ? x0 : x1, y0, -6f), s < 0 ? -90f : 90f)) { Bracket(b, 0f, 2.1f, -0.05f, 1.6f); Bracket(b, -4f * s, 2.1f, -0.05f, 1.6f); }
            }
            // a cart waiting, tools and barrels along the walls
            using (b.PushXf(V(x1 - 1.5f, y0 + 0.05f, -9.5f), 10f)) { if (solid) b.Box(V(0f, 0.6f, 0f), V(1.1f, 1.2f, 1.6f), Iron); else MineCart(b, 5); }
            using (b.PushXf(V(x0 + 1.1f, y0 + 0.05f, -10.6f))) { if (solid) b.Box(V(0.4f, 0.5f, 0f), V(1.7f, 1f, 0.9f), WoodM); else { PropMeshes.Tub(b, Vector3.Zero, 0.34f, 0.38f, 0.9f, WoodM, WoodD); PropMeshes.Tub(b, V(0.85f, 0f, 0.1f), 0.34f, 0.38f, 0.9f, WoodM, RkD); for (int k = 0; k < 4; k++) { float a = k * 1.7f; using (b.PushXf(new Transform3D(new Basis(V(Mathf.Cos(a), 0f, Mathf.Sin(a)), 0.22f), V(Mathf.Cos(a) * 0.1f, 0.4f, Mathf.Sin(a) * 0.1f)))) Pickaxe(b, 1f); } } }
        }

        /// <summary>Two props and a cap that hold a gallery up, a lantern under it.</summary>
        internal static void MineTimber(MeshBuilder b, MineFrame f)
        {
            using var _ = b.PushXf(V(f.X, f.Y, f.Z), f.AlongX ? 0f : 90f);
            float w = f.Wide, h = f.High;
            foreach (int s in Sides)
            {
                if (solid) { b.Box(V(s * w / 2f, h / 2f, 0f), V(0.26f, h, 0.26f), WoodM); continue; }
                b.Cylinder(V(s * w / 2f, 0f, 0f), V(s * (w / 2f - 0.06f), h, 0f), 0.13f, 0.12f, WoodM, 9); b.Cylinder(V(s * (w / 2f - 0.05f), h - 0.36f, 0f), V(s * (w / 2f - 0.05f), h - 0.26f, 0f), 0.155f, 0.155f, Iron, 9);
                b.Beam(V(s * (w / 2f - 0.05f), h - 0.62f, 0f), V(s * (w / 2f - 0.6f), h - 0.06f, 0f), 0.1f, 0.1f, WoodD);
            }
            b.Beam(V(-w / 2f - 0.25f, h + 0.02f, 0f), V(w / 2f + 0.25f, h + 0.02f, 0f), 0.24f, 0.26f, WoodL);
            if (f.Lamp) Lantern(b, LampOf(f), 1.35f, 0.2f);
        }
        /// <summary>Where a frame's lantern hangs, in its own frame.</summary>
        internal static Vector3 LampOf(MineFrame f) => V(f.Wide > 4f ? f.Wide * 0.3f : 0f, f.High - 0.72f, 0f);

        /// <summary>The timber and the dwarves' own rails in the galleries, the ramps between them.</summary>
        internal static void Galleries(MeshBuilder b)
        {
            foreach (var f in MP.Frames) MineTimber(b, f);
            foreach (var way in MP.DwarvenRails()) Rails(b, way);
            using (b.PushXf(V(MP.RampX, MP.FloorY(2), MP.RailZ1))) Bumper(b);
            for (int f = 0; f < MP.Floors.Length; f++)
            {
                var (z, x0, x1) = MP.Crossing(f);
                using (b.PushXf(V(x0, MP.FloorY(f), z), 90f)) Bumper(b);
                using (b.PushXf(V(x1, MP.FloorY(f), z), -90f)) Bumper(b);
            }
            foreach (var r in MP.Ramps) Ramp(b, V(MP.RampX, r.Y0, r.Z0), V(MP.RampX, r.Y1, r.Z1));
        }

        /// <summary>A ramp of planks from one gallery down to the next, a rail on either hand.</summary>
        static void Ramp(MeshBuilder b, Vector3 a, Vector3 c)
        {
            const float half = 1.36f;
            Quad(b, a + V(-half, 0.02f, 0f), a + V(half, 0.02f, 0f), c + V(half, 0.02f, 0f), c + V(-half, 0.02f, 0f), WoodD, V(MP.RampX, c.Y - 9f, (a.Z + c.Z) / 2f));
            foreach (int s in Sides) Quad(b, a + V(s * half, 0.02f, 0f), c + V(s * half, 0.02f, 0f), c + V(s * half, -0.3f, 0f), a + V(s * half, -1.6f, 0f), WoodD.Darkened(0.2f), a + V(0f, -1f, 3f));
            if (solid) return;
            float len = (c - a).Length();
            var d = (c - a) / len; var up = d.Cross(Vector3.Left).Normalized(); if (up.Y < 0f) up = -up;
            int n = Fittings.Rich ? 34 : 16;
            for (int i = 0; i < n; i++)
            {
                var p = a + d * (len * (i + 0.5f) / n) + up * 0.045f;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, up, Vector3.Right.Cross(up)), p))) b.Box(Vector3.Zero, V(2f * half, 0.05f, len / n - 0.03f), Shade(WoodM, (H(i, 21) - 0.5f) * 0.28f));
            }
            foreach (int s in Sides)
            {
                b.Beam(a + V(s * half, 0.06f, 0f), c + V(s * half, 0.06f, 0f), 0.12f, 0.16f, WoodL);
                for (int i = 0; i <= 5; i++) { var p = a.Lerp(c, i / 5f) + V(s * half, 0f, 0f); b.Beam(p, p + V(0f, 0.9f, 0f), 0.09f, 0.09f, WoodM); }
                b.Beam(a + V(s * half, 0.92f, 0f), c + V(s * half, 0.92f, 0f), 0.05f, 0.05f, Cream);
            }
        }

        /// <summary>The lights down there (the city's frame).</summary>
        internal static List<HallsLight> MineLights()
        {
            const string warm = "#ffb765";
            var l = new List<HallsLight> { new(V(MP.LiftX, MP.StationY + 2.6f, MP.LiftZ + 4.6f), warm, 11f, 1.9f), new(V(MP.StationX0 + 1f, MP.StationY + 2.4f, -8f), warm, 8f, 1.2f), new(V(MP.StationX1 - 1f, MP.StationY + 2.4f, -8f), warm, 8f, 1.2f, true) };
            foreach (var f in MP.Frames)
            {
                if (!f.Lamp) continue;
                var p = new Basis(Vector3.Up, f.AlongX ? 0f : Mathf.Pi / 2f) * LampOf(f);
                l.Add(new(V(f.X, f.Y, f.Z) + p, warm, 9.5f, 1.7f));
            }
            return l;
        }
    }
}
