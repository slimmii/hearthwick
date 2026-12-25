// The faces of the terraces in the halls: the fronts of the homes carved into them (HomeFront, for any lot in the rock, from its
// model: Building/BuildingMesher.Rock.cs), the bare rock between them with what glitters in it and the posts that say it is
// free (RockFace), and the rock laid open over a home one looks down into (Cut).
//
// A front is as wide as its lot and as high as the terrace, in three storeys that come apart when one looks in: the street's
// floor, the upper one (cut stone with a band of runes, whether there are rooms behind it or not) and the crown (corbels, a
// cornice, the rock over it). It stands in the lot's own frame: x along the street, y over it, looking along -Z.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Dwarves.Model;
using Hearthwick.World;
using HP = Hearthwick.Dwarves.Model.HallsPlan;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        const float FT = WorldLayout.Tile;
        /// <summary>The tops of a front's storeys, over the street.</summary>
        public const float FrontTop0 = BuildingDims.Foundation + BuildingDims.StoryH, FrontTop1 = FrontTop0 + BuildingDims.StoryH, FrontTop = HP.Rise;
        /// <summary>A front's windows over their floor.</summary>
        internal const float FrontSill = 0.82f, FrontWindowH = 1.3f;
        const float FrontWindowW = 0.95f, FrontZ = -BuildingDims.WallT * 0.5f - 0.05f, CrownTop = 7.15f;

        /// <summary>A window's face on a wall that looks along -Z at z.</summary>
        internal static void HomeWindow(MeshBuilder b, float x, float y, float z, bool wide = false, Color? col = null) =>
            LitWindow(b, x, wide ? y - 0.1f : y, z, wide ? 1.12f : FrontWindowW, wide ? 1.5f : FrontWindowH, 0.13f, col);

        const float DoorCut = 0.27f;
        /// <summary>The frame round a door (its foot at y 0, in a wall whose face is z 0): blocks with cut corners, a keystone with a
        /// rune outside.</summary>
        internal static void HomeDoorway(MeshBuilder b, bool outside, int seed = 0)
        {
            const float w = BuildingDims.DoorW, h = BuildingDims.DoorH, f = 0.25f;
            // (a hair into the hole, whose sides are the wall's)
            Frame(b, Cut(w - 0.008f, h - 0.004f, DoorCut), Cut(w + 2f * f, h + f, DoorCut + f * 0.55f), outside ? -0.24f : -0.1f, 0.12f, AshL, seed: seed, joint: 0.5f);
            if (!outside) return;
            Frame(b, Cut(w - 0.07f, h - 0.035f, DoorCut - 0.015f), Cut(w, h, DoorCut), -0.17f, 0.1f, Bronze, joint: 0f);
            Plain(b, (-0.17f, 0.17f, -0.31f, 0f, h - 0.02f), (-0.26f, 0.26f, -0.35f, 0f, h + f + 0.14f), Ash);
            RuneFlat(b, V(0f, h + f * 0.55f + 0.05f, -0.355f), 0.15f, RuneOf(seed), true);
        }

        /// <summary>A door's leaf, from its hinge along +x: planks under straps of bronze, a boss in its middle on either side.</summary>
        internal static MeshBuilder HomeLeaf(Color? paint)
        {
            const float w = BuildingDims.DoorW - 0.02f, h = BuildingDims.DoorH - 0.02f, c = DoorCut;
            var b = City();
            var col = paint ?? WoodD;
            using var _ = b.PushXf(V(w / 2f, 0f, 0f));
            Plate(b, Cut(w, h, c), -0.035f, 0.035f, col, back: true);
            int n = 5;
            foreach (int s in Sides)
            {
                for (int i = 1; i < n && Fittings.Rich; i++) { float x = -w / 2f + w * i / n, top = h - (Mathf.Abs(x) > w / 2f - c ? c : 0.03f); b.Box(V(x, top / 2f, s * 0.036f), V(0.018f, top, 0.012f), col.Darkened(0.45f)); }
                foreach (float y in new[] { 0.42f, 1.52f })
                {
                    b.Box(V(0f, y, s * 0.045f), V(w * 0.94f, 0.12f, 0.03f), BronzeD);
                    if (Fittings.Rich) for (int i = 0; i < 5; i++) b.Lump(V(-w * 0.4f + w * 0.2f * i, y, s * 0.06f), V(0.022f, 0.022f, 0.014f), Gold, i, 0, 0f);
                }
                using (b.PushXf(Vector3.Zero, s < 0 ? 0f : 180f)) Gem(b, V(0f, h * 0.48f, -0.04f), 0.13f, 0.19f, 0.07f, BronzeL);
            }
            return b;
        }

        /// <summary>Has a front a shop's counter before a window here?</summary>
        internal static bool HasCounter(LotModel m, int x) => Kind(m, 0, x) == "dwarf_shop" && Window(m, 0, x);

        static string Kind(LotModel m, int level, int x) => m.Rooms.GetValueOrDefault(m.RoomAt(level, x, 0))?.Type;
        static bool Window(LotModel m, int level, int x) => m.Openings.TryGetValue(new Edge(level, x, 0, false), out var o) && o.Kind == "window";
        static bool Door(LotModel m, int x) => m.Openings.TryGetValue(new Edge(0, x, 0, false), out var o) && o.Kind == "door";
        static (Color, Color)[] heraldry;
        /// <summary>(made when first asked for: the colours are another file's, and which file's statics are made first nobody says)</summary>
        static (Color, Color)[] Heraldry => heraldry ??= new[] { (RedC, Gold), (TealC, Cream), (Plum, Gold), (GreenC, Gold), (Ochre, Palette.Hex("#5a2f28")) };

        /// <summary>One storey of a home's front (0: the street's, 1: the upper one, 2: the crown over them).</summary>
        internal static void HomeFront(MeshBuilder b, LotModel m, int storey)
        {
            float lo = storey == 0 ? 0f : storey == 1 ? FrontTop0 : FrontTop1, hi = storey == 0 ? FrontTop0 : storey == 1 ? FrontTop1 : FrontTop;
            for (int a = 0; a < m.W;)
            {
                bool cut = m.RoomAt(0, a, 0) != 0;
                int c = a + 1;
                while (c < m.W && (m.RoomAt(0, c, 0) != 0) == cut) c++;
                if (cut) Dressed(b, m, storey, a, c, lo, hi);
                // (nothing carved behind it: the rock as it was)
                else Rough(b, a * FT, c * FT, lo - 0.05f, hi, 40, 0.7f, 0.75f, 0.12f);
                a = c;
            }
        }

        /// <summary>The stretch of a front from tile a to tile c, dressed in cut stone.</summary>
        static void Dressed(MeshBuilder b, LotModel m, int storey, int a, int c, float lo, float hi)
        {
            float x0 = a * FT, x1 = c * FT, z = FrontZ, mid = (x0 + x1) / 2f;
            int seed = m.W * 13 + a * 7 + m.D * 3 + (int)(m.Rooms.Keys.DefaultIfEmpty(0).Sum() % 91);
            var behind = V(mid, 3f, 9f);
            var tint = Palette.WallPaint[(m.Rooms.GetValueOrDefault(m.RoomAt(0, a, 0))?.WallColor ?? 17) % Palette.WallPaint.Length].Lerp(Ash, 0.25f);
            string[] kinds = Enumerable.Range(a, c - a).Select(x => Kind(m, 0, x)).ToArray();
            string trade = kinds.Contains("dwarf_tavern") ? "tavern" : kinds.Contains("dwarf_smithy") ? "forge" : kinds.Contains("dwarf_shop") ? "shop" : Enumerable.Range(a, c - a).Any(x => Kind(m, 1, x) == "dwarf_study") ? "hall" : "house";
            // (pilasters at its ends, broad where no window is in their way)
            bool Free(int x) => !Window(m, 0, x) && !Window(m, 1, x) && !Door(m, x);
            float Wide(int x) => Free(x) ? 0.62f : 0.2f;
            foreach (var (x, s) in new[] { (x0, 1), (x1, -1) })
            {
                float w = Wide(s > 0 ? a : c - 1), px = x + s * (w * 0.68f + 0.01f), g = w > 0.4f ? 0.3f : 0.2f;
                if (storey == 0) { b.Box(V(px, 0.2f, z - g * 0.55f), V(w * 1.3f, 0.4f, g * 1.5f), AshD); Post(px, w, g, 0.4f, hi); }
                else if (storey == 1) { Post(px, w, g, lo, hi); if (w > 0.4f) Gem(b, V(px, lo + 0.95f, z - g - 0.01f), w * 0.26f, w * 0.5f, 0.07f, BronzeL); }
                else { Post(px, w, g, lo, 6.25f); Plain(b, (px - w * 0.5f, px + w * 0.5f, z - g, z, 6.25f), (px - w * 0.68f, px + w * 0.68f, z - g - 0.24f, z, 6.55f), AshL); }
                // (the end of the front: a hair in, or the ends of the plinth and the cornice would lie in it)
                float xe = x + s * 0.005f;
                Quad(b, V(xe, lo, z), V(xe, lo, 0.12f), V(xe, hi > 7f ? CrownTop : hi, 0.12f), V(xe, hi > 7f ? CrownTop : hi, z), tint.Darkened(0.2f), V(mid, lo, 0f));
            }
            void Post(float px, float w, float g, float ya, float yb)
            {
                Blocks(b, V(px - w / 2f, ya, z - g), V(px + w / 2f, ya, z - g), V(px + w / 2f, yb, z - g), V(px - w / 2f, yb, z - g), AshL.Lerp(tint, 0.4f), seed + storey, V(px, 0f, 9f), 0.62f, 2f);
                foreach (int s in Sides) Quad(b, V(px + s * w / 2f, ya, z - g), V(px + s * w / 2f, ya, z + 0.05f), V(px + s * w / 2f, yb, z + 0.05f), V(px + s * w / 2f, yb, z - g), tint.Darkened(0.1f), V(px, ya, z));
            }
            float C(int x) => (x + 0.5f) * FT;
            var (c1, c2) = Heraldry[((seed % Heraldry.Length) + Heraldry.Length) % Heraldry.Length];

            if (storey == 0)
            {
                const float half = BuildingDims.DoorW / 2f, foot = BuildingDims.Foundation, head = foot + BuildingDims.DoorH;
                float from = x0;
                for (int x = a; x <= c; x++)
                {
                    if (x < c && !Door(m, x)) continue;
                    float to = x < c ? C(x) - half : x1;
                    if (to - from > 0.02f)
                    {
                        Blocks(b, V(from, 0f, z), V(to, 0f, z), V(to, hi, z), V(from, hi, z), tint, seed * 11 + x, behind, 0.51f, 1.05f);
                        b.Box(V((from + to) / 2f, 0.19f, z - 0.055f), V(to - from, 0.38f, 0.19f), AshD);
                    }
                    if (x == c) break;
                    Blocks(b, V(to, head, z), V(to + 2f * half, head, z), V(to + 2f * half, hi, z), V(to, hi, z), tint, seed * 11 + x + 50, behind, 0.51f, 1.05f);
                    using (b.PushXf(V(C(x), foot, z))) HomeDoorway(b, true, seed + x);
                    foreach (int s in Sides) Bracket(b, C(x) + s * 0.86f, 2.02f, z - 0.02f, 0.95f);
                    from = to + 2f * half;
                }
                bool tub = false;
                for (int x = a; x < c; x++)
                {
                    string kind = Kind(m, 0, x);
                    if (Window(m, 0, x))
                    {
                        HomeWindow(b, C(x), foot + FrontSill, z - 0.01f, kind == "dwarf_tavern");
                        if (HasCounter(m, x)) using (b.PushXf(V(C(x), 0f, z))) Counter(b, seed + x, c1);
                    }
                    else if (!Door(m, x))
                    {
                        bool end = x == a || x == c - 1;
                        if (trade == "tavern" && kind == "dwarf_tavern" || trade == "tavern" && end) using (b.PushXf(V(C(x), 0f, z - 0.55f), 20f * x)) PropMeshes.Build(b, "barrel", -1, seed + x);
                        else if (!tub && !end || x > a && Door(m, x - 1) && !end) { Tub(b, V(C(x), 0.04f, z - 0.55f), 0.85f, seed + x); tub = true; }
                    }
                }
                b.Finish = Finish.Stone;
                return;
            }
            if (storey == 1)
            {
                Blocks(b, V(x0, lo, z), V(x1, lo, z), V(x1, hi, z), V(x0, hi, z), tint, seed * 11 + 5, behind, 0.56f, 1.05f);
                int door = Enumerable.Range(a, c - a).FirstOrDefault(x => Door(m, x), -1);
                bool balcony = trade == "hall" && door > a + 1 && door < c - 2;
                float bx = balcony ? C(door) : 0f;
                void Band(float p, float q) { if (q - p > 0.7f) Frieze(b, p, q, lo + 0.06f, z, seed, 0.4f, trade == "tavern" || trade == "hall"); }
                if (balcony) { Band(x0 + 0.75f, bx - 1.75f); Band(bx + 1.75f, x1 - 0.75f); } else Band(x0 + 0.75f, x1 - 0.75f);
                // what hangs where no window is: the trade's sign by the middle, banners, runes in frames of bronze
                var free = Enumerable.Range(a, c - a).Where(x => !Window(m, 1, x) && !(balcony && Math.Abs(x - door) < 2)).ToList();
                if (Free(a)) free.Remove(a);
                if (Free(c - 1)) free.Remove(c - 1);
                float y = lo + 1.5f;
                string mark = trade switch { "tavern" => "mug", "forge" => "anvil", "shop" => seed % 2 == 0 ? "gem" : "loaf", _ => null };
                if (mark != null && free.Count > 0)
                {
                    int at = free.OrderBy(x => Mathf.Abs(C(x) - (door >= 0 ? C(door) : mid))).First();
                    Medallion(b, C(at), y, z, 1.02f, mark);
                    free.Remove(at);
                    if (mark == "anvil" && free.Count > 0) { int fl = free.OrderBy(x => -Mathf.Abs(C(x) - C(at))).First(); Flue(b, C(fl), lo + 0.7f, hi, z); free.Remove(fl); }
                    if (mark == "anvil" && free.Count > 1) { int h2 = free.OrderBy(x => Mathf.Abs(C(x) - mid)).First(); Medallion(b, C(h2), y, z, 1.02f, "hammer"); free.Remove(h2); }
                }
                int k = 0;
                foreach (int x in free)
                {
                    if (k++ % 2 == seed % 2 || free.Count < 3) Banner(b, C(x), hi - 0.12f, z - 0.05f, 0.82f, 1.95f, c1, c2, k % 4 < 2 ? RuneOf(seed + x) : null, seed + x);
                    else
                    {
                        Frame(b, Moved(Octo(0.86f, 1.02f, 0.25f, -0.51f), C(x), y), Moved(Octo(1.06f, 1.22f, 0.31f, -0.61f), C(x), y), z - 0.1f, z, AshL, true, 0, 0f);
                        Plate(b, Moved(Octo(0.86f, 1.02f, 0.25f, -0.51f), C(x), y), z - 0.045f, z, AshD);
                        RuneFlat(b, V(C(x), y, z - 0.06f), 0.33f, RuneOf(seed + x * 5), true);
                    }
                }
                for (int x = a; x < c; x++) if (Window(m, 1, x)) HomeWindow(b, C(x), lo + FrontSill, z - 0.01f);
                if (!balcony) return;
                // the elders': a balcony on corbels, their arms hung over it
                b.Box(V(bx, lo + 0.17f, z - 0.62f), V(3.5f, 0.2f, 1.3f), Ash);
                foreach (float q in new[] { -1.45f, 1.45f }) Plain(b, (bx + q - 0.13f, bx + q + 0.13f, z - 0.1f, z, lo - 0.5f), (bx + q - 0.17f, bx + q + 0.17f, z - 1.0f, z, lo + 0.08f), AshL, bottom: true);
                Rail(b, bx - 1.72f, bx + 1.72f, lo + 0.27f, z - 1.08f, seed);
                foreach (int s in Sides) Banner(b, bx + s * 0.95f, lo + 0.05f, z - 1.3f, 0.7f, 1.25f, c1, c2, null, seed + s);
                return;
            }
            // the crown: corbels, the cornice, the rock coming down to it
            Blocks(b, V(x0, lo, z), V(x1, lo, z), V(x1, 6.75f, z), V(x0, 6.75f, z), tint, seed * 11 + 9, behind, 0.45f, 1.05f);
            int n = Math.Max(2, Mathf.RoundToInt((x1 - x0 - 1.6f) / 0.75f));
            for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0 + 0.95f, x1 - 0.95f, i / (float)n); Plain(b, (x - 0.12f, x + 0.12f, z - 0.12f, z, 6.2f), (x - 0.14f, x + 0.14f, z - 0.52f, z, 6.56f), AshL, bottom: true); }
            b.Box(V(mid, 6.74f, z - 0.3f), V(x1 - x0, 0.36f, 0.9f), Ash);
            b.Box(V(mid, 7.0f, z - 0.36f), V(x1 - x0, 0.16f, 1.12f), AshL);
            Rough(b, x0, x1, 7.05f, HP.Rise - 0.1f, 40, 0.2f, 0.75f, 0.05f);
            if (trade == "forge")
            {
                var free = Enumerable.Range(a, c - a).Where(x => !Window(m, 1, x)).ToList();
                if (Free(a)) free.Remove(a);
                if (Free(c - 1)) free.Remove(c - 1);
                int door = Enumerable.Range(a, c - a).FirstOrDefault(x => Door(m, x), -1);
                if (free.Count > 1)
                {
                    int at = free.OrderBy(x => Mathf.Abs(C(x) - (door >= 0 ? C(door) : mid))).First();
                    free.Remove(at);
                    Flue(b, C(free.OrderBy(x => -Mathf.Abs(C(x) - C(at))).First()), lo, HP.Rise - 0.1f, z - 0.62f, true);
                }
            }
        }

        /// <summary>A stretch of a bronze flue up a face.</summary>
        static void Flue(MeshBuilder b, float x, float y0, float y1, float z, bool bend = false)
        {
            if (bend) { b.Turned(V(x, y0 - 0.05f, z + 0.62f - 0.3f), Prof(0.3f, 0f, 0.3f, 0.35f, 0.24f, 0.5f), Bronze, 8, 0f); y0 += 0.3f; }
            else { Plain(b, (x - 0.55f, x + 0.55f, z - 0.62f, z, y0 - 0.02f), (x - 0.3f, x + 0.3f, z - 0.55f, z, y0 + 0.65f), Bronze, bottom: true); y0 += 0.6f; }
            float at = bend ? z - 0.12f : z - 0.3f;
            for (float y = y0; y < y1 - 0.05f; y += 0.8f)
            {
                float h = Mathf.Min(0.8f, y1 - y);
                b.Turned(V(x, y, at), Prof(0.3f, 0f, 0.3f, h * 0.86f, 0.37f, h * 0.89f, 0.37f, h, 0.29f, h), y0 + 0.1f < y ? BronzeD.Lerp(Bronze, 0.6f) : Bronze, 8, 0f, (int)(y * 3f));
            }
        }

        /// <summary>A trade's sign cut out of bronze, on an octagon of stone (its middle at x, y).</summary>
        static void Medallion(MeshBuilder b, float x, float y, float z, float s, string what)
        {
            if (solid) return;
            var o = Moved(Octo(1.4f * s, 1.4f * s, 0.41f * s, -0.7f * s), x, y);
            Plate(b, Moved(Octo(1.24f * s, 1.24f * s, 0.365f * s, -0.62f * s), x, y), z - 0.1f, z, AshD);
            Frame(b, Moved(Octo(1.2f * s, 1.2f * s, 0.355f * s, -0.6f * s), x, y), o, z - 0.18f, z, Bronze, true, 0, 0f);
            float f = z - 0.13f;
            void Bar(float cx, float cy, float w, float h, Color? c = null) => b.Box(V(x + cx * s, y + cy * s, f), V(w * s, h * s, 0.1f), c ?? Gold);
            switch (what)
            {
                case "anvil": Bar(0.03f, 0.14f, 0.76f, 0.2f); Bar(0f, -0.06f, 0.3f, 0.22f); Bar(0f, -0.26f, 0.6f, 0.16f); break;
                case "mug":
                    Bar(-0.06f, -0.04f, 0.42f, 0.58f); Bar(0.25f, 0.1f, 0.2f, 0.08f); Bar(0.25f, -0.16f, 0.2f, 0.08f); Bar(0.32f, -0.03f, 0.08f, 0.32f);
                    using (b.Of(Finish.Plain)) Bar(-0.06f, 0.324f, 0.52f, 0.14f, Cream.Lightened(0.4f));
                    break;
                case "gem": On(b, Mat.NightGlow, () => Gem(b, V(x, y, f), 0.33f * s, 0.42f * s, 0.18f * s, Cry)); break;
                case "loaf":
                    b.Ellipsoid(V(x, y, f), V(0.42f * s, 0.25f * s, 0.1f), Palette.Hex("#d99a52"), 6, 12);
                    for (int k = 0; k < 3; k++) { float q = (k - 1) * 0.2f; b.Beam(V(x + (q - 0.05f) * s, y - 0.1f * s, f - 0.1f), V(x + (q + 0.05f) * s, y + 0.1f * s, f - 0.1f), 0.04f * s, 0.03f, Cream); }
                    break;
                default: Bar(0f, -0.07f, 0.13f, 0.72f); Bar(0f, 0.24f, 0.6f, 0.25f); break;
            }
        }

        /// <summary>A shop's counter before its window, wares on it, a striped cloth over it.</summary>
        static void Counter(MeshBuilder b, int seed, Color c1)
        {
            const float w = 1.34f;
            b.Box(V(0f, 0.46f, -0.5f), V(w - 0.1f, 0.86f, 0.62f), WoodM); b.Box(V(0f, 0.93f, -0.52f), V(w, 0.08f, 0.8f), WoodL);
            Gem(b, V(0f, 0.47f, -0.81f), 0.3f, 0.26f, 0.06f, BronzeL);
            Color[] wares = { Palette.Hex("#d99a52"), RedC, Ochre, Cry, Gold };
            using (b.Of(Finish.Plain)) for (int k = 0; k < 7; k++) b.Lump(V(-0.5f + 0.165f * k, 1.05f, -0.45f - 0.2f * (k % 2)), V(0.1f, 0.09f, 0.1f), wares[(k + seed) % 5], k, 1, 0.08f);
            using var _ = b.Of(Finish.Cloth);
            const int n = 7;
            for (int k = 0; k < n; k++)
            {
                float q = -w / 2f - 0.04f + (w + 0.08f) * k / n, d = (w + 0.08f) / n;
                var c = k % 2 == 0 ? c1 : Cream;
                Vector3 p0 = V(q, 2.72f, -0.02f), p1 = V(q + d, 2.72f, -0.02f), p2 = V(q + d, 2.42f, -1.05f), p3 = V(q, 2.42f, -1.05f);
                Quad(b, p0, p1, p2, p3, c, V(0f, 0f, 0.2f)); Quad(b, p0, p1, p2, p3, c.Darkened(0.25f), V(0f, 9f, -2f));
                foreach (float back in new[] { 1f, -9f }) Quad(b, p3, p2, V(q + d * 0.85f, 2.22f, -1.07f), V(q + d * 0.15f, 2.22f, -1.07f), c.Darkened(0.06f), V(0f, 2.3f, back));
            }
            foreach (int s in Sides) b.Beam(V(s * w / 2f, 2.3f, -0.02f), V(s * w / 2f, 2.42f, -1.04f), 0.035f, 0.035f, BronzeD);
        }

        // ---------------------------------------------------------------- the rock between them

        /// <summary>The bare rock of a terrace's face from z a to z c (the city's), on a side: beds and ledges, crystals and gold in it,
        /// and before each free bay the posts, the cord and the tablet that say one may carve there.</summary>
        internal static void RockFace(MeshBuilder b, int side, int terrace, float a, float c, bool posts)
        {
            using var _ = b.PushXf(V(side * HP.Face(terrace), HP.Street(terrace), 0f), side * 90f);
            // (along the face's own x: z = -side x)
            float x0 = Mathf.Min(-side * a, -side * c), x1 = Mathf.Max(-side * a, -side * c);
            Rough(b, x0, x1, -0.05f, HP.Rise + 0.02f, 40 + terrace * 7 + side, 1.05f, 0.75f, 0.42f);
            // where it ends against a front: the rock's own thickness
            foreach (float x in new[] { x0 + 0.008f, x1 - 0.008f }) Quad(b, V(x, 0f, -0.35f), V(x, 0f, 0.6f), V(x, HP.Rise, 0.6f), V(x, HP.Rise, -0.1f), RkD, V((x0 + x1) / 2f, 3f, 0f));
            if (solid) return;
            int n = Math.Max(1, Mathf.RoundToInt((x1 - x0) / 2.6f)), seed = (int)(a * 3f) + terrace * 31 + side * 11;
            for (int k = 0; k < n; k++)
            {
                float x = x0 + (x1 - x0) * (k + 0.5f) / n + H(seed, k) - 0.5f, y = 2.4f + 4.4f * H(seed + 1, k);
                float z = 0.42f - RockOut(x, y, 40 + terrace * 7 + side, 1.05f);
                if (k % 2 == 0) Crystal(b, V(x, y, z + 0.1f), 0.45f + 0.5f * H(seed + 2, k), 0.11f, seed + k, 5, new Basis(Vector3.Right, -Mathf.Pi / 2f + 0.5f * (H(seed, k + 9) - 0.5f)));
                else for (int q = 0; q < (Fittings.Rich ? 7 : 3); q++)
                    {
                        float gx = x + 1.5f * (H(seed + k, q) - 0.5f), gy = y + 0.5f * (H(seed + k, q + 20) - 0.5f);
                        b.Lump(V(gx, gy, 0.4f - RockOut(gx, gy, 40 + terrace * 7 + side, 1.05f)), V(0.13f, 0.075f, 0.1f), Gold, seed + k * 9 + q, 0, 0.3f);
                    }
            }
            if (!posts) return;
            for (int i = 0; i < HP.BaysLong; i++)
            {
                float m = HP.BayZ + (i + 0.5f) * HP.BayW;
                if (m - 5f < a || m + 5f > c) continue;
                using (b.PushXf(V(-side * m, 0.04f, -1.35f))) Survey(b, 5f);
            }
        }

        /// <summary>What is dug out of the rock while a home is carved, before its front (the lot's own frame).</summary>
        internal static void Spoil(MeshBuilder b, float w, int seed)
        {
            int n = Math.Max(5, (int)(w * 1.6f));
            for (int i = 0; i < n * 2; i++)
            {
                float u = H(seed, i), r = 0.16f + 0.3f * H(seed + 1, i), x = w * (0.12f + 0.76f * u), z = -0.9f - 0.8f * H(seed + 2, i), y = (0.3f + 0.5f * Mathf.Sin(u * 9f)) * (1f - Mathf.Abs(z + 1.2f)) * 0.7f;
                b.Lump(V(x, Mathf.Max(0.05f, y), z), V(r * 1.2f, r * 0.8f, r), i % 11 == 0 ? Gold : i % 13 == 0 ? Cry : Shade(Rk, 0.3f * (H(seed + 3, i) - 0.5f)), seed + i, 0, 0.35f);
            }
        }

        /// <summary>The mountain cut level with the ceilings of one floor of a home, so that one looks down into its rooms: the rock round them
        /// to some way off, where it is lost in the dark, its broken face on the street, its sides down round the rooms (seen where the
        /// walls are cut down). The city's frame.</summary>
        internal static void Cut(MeshBuilder b, HallsPlan plan, int side, int terrace, LotSite site, LotModel m, int level)
        {
            // (no lot: the whole street, untouched rock)
            int along = HP.BaysLong * HP.BayTiles / 2, wide = 0, back = 0;
            if (site != null) { if (!plan.Find(site, out int _, out int _, out along)) return; wide = site.Width; back = site.Depth; }
            using var _ = b.PushXf(V(side * HP.Face(terrace), HP.Street(terrace), 0f), side * 90f);
            float za = HP.BayZ + along * FT, zc = za + wide * FT, top = BuildingDims.FloorY(level + 1) - 0.03f, foot = BuildingDims.FloorY(level) - 0.1f;
            float x0 = side > 0 ? -zc : za, x1 = x0 + wide * FT;        // (the lot, along the face)
            const float deep = 15f;
            float far = site == null ? 70f : 21f;
            float a = Mathf.Max(x0 - far, side > 0 ? -(HP.BaysEnd + 4f) : HP.BayZ - 2f), c = Mathf.Min(x1 + far, side > 0 ? -(HP.BayZ - 2f) : HP.BaysEnd + 4f);
            int seed = 40 + terrace * 7 + side;
            bool Hollow(int tx, int tz) => m != null && tx >= 0 && tz >= 0 && tx < m.W && tz < m.D && m.RoomAt(level, tx, tz) != 0;
            // (half a tile's grid, laid from the lot's own corner; its points on the edge of a room lie level, the others up and down)
            const float cell = FT / 2f;
            int i0 = Mathf.FloorToInt((a - x0) / cell), i1 = Mathf.CeilToInt((c - x0) / cell), n = Mathf.CeilToInt(deep / cell);
            Color Tone(float x, float z)
            {
                float off = Mathf.Max(Mathf.Max(x0 - x, x - x1) / far, (z - (site == null ? HP.Deep : back) * FT) / (deep - (site == null ? HP.Deep : back) * FT));
                return (site == null ? RockTone(x, z * 1.3f, seed + 3).Lightened(0.22f) : RockTone(x, z * 1.3f, seed + 3).Darkened(0.28f)).Lerp(Palette.Hex("#0b0a0d"), Mathf.Clamp(off * 1.25f - 0.1f, 0f, 1f));
            }
            Vector3 P(int i, int j)
            {
                bool by = false;
                for (int di = -1; di <= 0; di++) for (int dj = -1; dj <= 0; dj++) by |= Hollow(Mathf.FloorToInt((i + di) / 2f), Mathf.FloorToInt((j + dj) / 2f));
                float x = Mathf.Clamp(x0 + i * cell, a, c), z = j * cell - (j == 0 ? 0.8f : 0f), y = top - (j == 0 ? 0.12f : 0f);
                if (!by)
                {
                    if (j > 0) { x = Mathf.Clamp(x + (H(seed + i, j) - 0.5f) * cell * 0.5f, a, c); z += (H(seed + i, j + 70) - 0.5f) * cell * 0.5f; }
                    y += 0.34f * (Noise3(x / 1.3f, z / 1.3f, seed, 7) - 0.62f) + 0.2f * (H(seed + i * 3, j) - 0.7f);
                }
                return V(x, y, z);
            }
            for (int j = 0; j < n; j++)
                for (int i = i0; i < i1; i++)
                {
                    int tx = Mathf.FloorToInt(i / 2f), tz = j / 2;
                    if (Hollow(tx, tz)) continue;
                    Vector3 p0 = P(i, j), p1 = P(i + 1, j), p2 = P(i + 1, j + 1), p3 = P(i, j + 1), mid = (p0 + p2) / 2f, under = mid - V(0f, 5f, 0f);
                    var col = Tone(mid.X, mid.Z);
                    if (p1.X - p0.X < 0.01f && p2.X - p3.X < 0.01f) continue;
                    if ((i + j) % 2 == 0) { Tri(b, p0, p1, p2, Shade(col, 0.05f * (H(i, j) - 0.5f)), under); Tri(b, p0, p2, p3, Shade(col, 0.12f * (H(i, j + 9) - 0.5f)), under); }
                    else { Tri(b, p0, p1, p3, Shade(col, 0.05f * (H(i, j) - 0.5f)), under); Tri(b, p1, p2, p3, Shade(col, 0.12f * (H(i, j + 9) - 0.5f)), under); }
                }
            // the rock's sides round the rooms, a hand behind their walls
            const float gap = BuildingDims.WallT * 0.5f + 0.02f;
            for (int tz = 0; tz < back; tz++)
                for (int tx = 0; tx < wide; tx++)
                {
                    if (!Hollow(tx, tz)) continue;
                    float l = x0 + tx * FT, r = l + FT, f = tz * FT, k = f + FT;
                    var into = V(l + FT / 2f, 1f, f + FT / 2f);
                    void Side(Vector3 p, Vector3 q, Vector3 o) { var away = into + o * 9f; p += o * gap; q += o * gap; Quad(b, p + V(0f, foot, 0f), q + V(0f, foot, 0f), q + V(0f, top, 0f), p + V(0f, top, 0f), RockTone(p.X, p.Z, seed).Darkened(0.35f), away); }
                    if (!Hollow(tx - 1, tz)) Side(V(l, 0f, f), V(l, 0f, k), Vector3.Left);
                    if (!Hollow(tx + 1, tz)) Side(V(r, 0f, f), V(r, 0f, k), Vector3.Right);
                    if (!Hollow(tx, tz + 1)) Side(V(l, 0f, k), V(r, 0f, k), Vector3.Back);
                    if (tz > 0 && !Hollow(tx, tz - 1)) Side(V(l, 0f, f), V(r, 0f, f), Vector3.Forward);
                }
            // what is left of the face on the street
            if (x0 - a > 0.1f) Rough(b, a, x0, -0.05f, top, seed, 1.05f, 0.75f, 0.42f);
            if (c - x1 > 0.1f) Rough(b, x1, c, -0.05f, top, seed, 1.05f, 0.75f, 0.42f);
        }

        /// <summary>Bronze-capped posts, a cord with little flags, a tablet with a pick on it: this rock is free to carve.</summary>
        static void Survey(MeshBuilder b, float half)
        {
            foreach (int s in Sides)
            {
                b.Turned(V(s * half, 0f, 0f), Prof(0.2f, 0f, 0.17f, 0.14f, 0.09f, 0.2f, 0.075f, 1.25f), WoodD, 6, 0f, 1);
                b.Turned(V(s * half, 1.25f, 0f), Prof(0.075f, 0f, 0.13f, 0.05f, 0.13f, 0.17f, 0f, 0.37f), Gold, 6, 0f, 1);
            }
            const int n = 16;
            var cord = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) cord[i] = V(-half + 2f * half * i / n, 1.2f - 0.22f * Mathf.Sin(Mathf.Pi * i / n), 0f);
            b.Tube(cord, 0.018f, Cream, 4);
            using (b.Of(Finish.Cloth))
                for (int i = 1; i < n; i++)
                    foreach (float back in new[] { 1f, -1f }) Tri(b, cord[i] + V(-0.11f, 0f, 0f), cord[i] + V(0.11f, 0f, 0f), cord[i] + V(0f, -0.27f, 0f), i % 2 == 1 ? RedC : Ochre, cord[i] + V(0f, 0f, back));
            using (b.PushXf(V(0f, 0f, -0.45f))) PickStone(b, 1f);
        }

        /// <summary>A stone with a pick cut in it.</summary>
        internal static void PickStone(MeshBuilder b, float s)
        {
            Plain(b, (-0.42f * s, 0.42f * s, -0.14f, 0.14f, 0f), (-0.36f * s, 0.36f * s, -0.1f, 0.1f, 0.98f * s), AshL); Plain(b, (-0.36f * s, 0.36f * s, -0.1f, 0.1f, 0.98f * s), (-0.16f * s, 0.16f * s, -0.08f, 0.08f, 1.2f * s), AshL);
            b.Beam(V(-0.2f, 0.32f, -0.15f) * s, V(0.16f, 0.86f, -0.15f) * s, 0.05f, 0.05f, Gold);
            b.Tube(new[] { V(-0.06f, 0.92f, -0.15f) * s, V(0.13f, 0.86f, -0.15f) * s, V(0.26f, 0.68f, -0.15f) * s }, 0.032f, Gold, 5);
        }

        /// <summary>The tablet by a home's door, with room for its name.</summary>
        internal static void HomeTablet(MeshBuilder b)
        {
            Plain(b, (-0.56f, 0.56f, -0.2f, 0.2f, 0f), (-0.52f, 0.52f, -0.16f, 0.16f, 0.2f), AshD);
            var o = Moved(Octo(1f, 1.05f, 0.2f, -0.525f), 0f, 0.86f);
            Plate(b, o, -0.1f, 0.1f, AshL, back: true);
            Frame(b, Moved(Octo(0.88f, 0.92f, 0.17f, -0.46f), 0f, 0.86f), o, -0.14f, 0.02f, Bronze, true, 0, 0f);
            Plate(b, Moved(Octo(0.88f, 0.92f, 0.17f, -0.46f), 0f, 0.86f), -0.112f, 0f, AshD.Darkened(0.35f));
            Gem(b, V(0f, 1.42f, 0f), 0.16f, 0.22f, 0.1f, BronzeL);
        }

        /// <summary>The wall behind a flight of stairs: cut stone the bay's width, a lamp and runes on it.</summary>
        internal static void StairWall(MeshBuilder b, int side, int terrace, float a, float c)
        {
            using var _ = b.PushXf(V(side * HP.Face(terrace), HP.Street(terrace), 0f), side * 90f);
            float x0 = Mathf.Min(-side * a, -side * c), x1 = Mathf.Max(-side * a, -side * c);
            Blocks(b, V(x0, 0f, 0f), V(x1, 0f, 0f), V(x1, HP.Rise, 0f), V(x0, HP.Rise, 0f), Ash, 250 + terrace * 3 + side, V(x0, 3f, 9f), 0.8f, 1.5f);
            foreach (float x in new[] { x0, x1 }) Quad(b, V(x, 0f, 0f), V(x, 0f, 0.6f), V(x, HP.Rise, 0.6f), V(x, HP.Rise, 0f), AshD, V((x0 + x1) / 2f, 3f, 0f));
            if (solid) return;
            foreach (float x in new[] { x0 + 0.4f, x1 - 0.4f }) Pilaster(b, x, 0f, 0f, 0.62f, HP.Rise - 0.5f, 255 + terrace, AshL, true);
        }
    }
}
