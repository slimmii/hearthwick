// The meshes of every prop in Model/PropInfos.cs (same ids), built from MeshBuilder shapes: chunky, rounded, toy-like
// furniture and decorations. Local metres: the footprint is centred on the origin (W*Tile along x, D*Tile along z),
// the floor is y = 0, the front faces -Z; wall props keep their back at z = D*Tile/2 - 0.14 (against the wall).
// Add a prop: a builder in the table below (and its PropInfo); a light in `lights` if it glows at night.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        public sealed record PropLight(Vector3 Offset, Color Color, float Energy, float Range);

        const float T = BuildingDims.Tile;
        /// <summary>The back (wall side) of a one-tile-deep wall prop.</summary>
        const float Back1 = T * 0.5f - 0.14f;

        // ------------------------------------------------------------------ colours

        internal static readonly Color Terracotta = Palette.Hex("#c96f45");
        internal static readonly Color Soil = Palette.Hex("#6e4c33");
        internal static readonly Color Water = Palette.Hex("#5cc0cf");
        internal static readonly Color WaterDeep = Palette.Hex("#3b97b3");
        internal static readonly Color Steel = Palette.Metal[0];
        internal static readonly Color DarkIron = Palette.Hex("#3e4049");
        internal static readonly Color Apple = Palette.Hex("#e0453a");
        internal static readonly Color FlameO = Palette.Hex("#ff8a2a");
        internal static readonly Color FlameY = Palette.Hex("#ffd75e");
        internal static readonly Color Ember = Palette.Hex("#ff5a1f");
        internal static readonly Color Bread = Palette.Hex("#dc9a4e");
        internal static readonly Color BreadDark = Palette.Hex("#b36f34");
        internal static readonly Color Leather = Palette.Hex("#7a4a2e");
        internal static readonly Color Bark = Palette.Hex("#8a5a3a");
        internal static readonly Color Rope = Palette.Hex("#b08a5a");
        internal static readonly Color Burlap = Palette.Hex("#d8c39a");
        internal static readonly Color Pumpkin = Palette.Hex("#f08a2a");
        internal static readonly Color Cabbage = Palette.Hex("#9ccc65");
        internal static readonly Color Clay = Palette.Hex("#d98a5a");
        internal static readonly Color Soot = Palette.Hex("#2a1d18");
        internal static readonly Color Ash = Palette.Hex("#4a4440");
        internal static readonly Color StatueStone = Palette.Hex("#c9c6bd");
        internal static readonly Color Warm = new(1f, 0.75f, 0.45f);

        internal static readonly Color[] BookCols =
        {
            Palette.Fabric[0], Palette.Fabric[1], Palette.Fabric[2], Palette.Fabric[3], Palette.Fabric[4], Palette.Fabric[5],
            Palette.Fabric[6], Palette.Fabric[7], Palette.Fabric[8], Palette.Fabric[13], Palette.Fabric[15], Palette.Hex("#8a3b3b"),
        };

        internal static readonly Color[] FlowerCols =
        {
            Palette.Fabric[0], Palette.Fabric[2], Palette.Fabric[7], Palette.Fabric[8], Palette.Fabric[9], Palette.White, Palette.Fabric[1],
        };

        // ------------------------------------------------------------------ registry

        internal static readonly Dictionary<string, Action<MeshBuilder, int, int>> builders = new()
        {
            ["bed"] = (b, c, s) => BedImpl(b, c, 1.1f, 1),
            ["bed_double"] = (b, c, s) => BedImpl(b, c, 2.2f, 2),
            ["chest"] = Chest,
            ["wardrobe"] = Wardrobe,
            ["bookshelf"] = Bookshelf,
            ["desk"] = Desk,
            ["fireplace"] = Fireplace,
            ["spinning_wheel"] = SpinningWheel,
            ["potted_plant"] = PottedPlant,
            ["lantern_stand"] = LanternStand,
            ["rug"] = (b, c, s) => RugImpl(b, c, 2.6f, 2.2f, 0.5f, 6),
            ["rug_small"] = (b, c, s) => RugImpl(b, c, 1.25f, 0.9f, 0.32f, 3),
            ["washtub"] = Washtub,
            ["stairs"] = Stairs,
            ["ladder"] = Ladder,
            ["table"] = Table,
            ["table_round"] = TableRound,
            ["chair"] = Chair,
            ["stool"] = Stool,
            ["bench"] = Bench,
            ["stove"] = Stove,
            ["bread_oven"] = BreadOven,
            ["cupboard"] = Cupboard,
            ["counter"] = Counter,
            ["shelf_goods"] = ShelfGoods,
            ["cauldron"] = Cauldron,
            ["barrel"] = (b, c, s) => { Barrel(b, c, s); SnowOn(b, V(0, 0.97f, 0), 0.31f, 0.31f, 0.08f, s); },
            ["crate"] = (b, c, s) => { Crate(b, c, s); SnowOn(b, V(0.02f, 0.8f, -0.01f), 0.36f, 0.35f, 0.08f, s); },
            ["sacks"] = Sacks,
            ["anvil"] = Anvil,
            ["forge"] = Forge,
            ["workbench"] = Workbench,
            ["weapon_rack"] = WeaponRack,
            ["hay_bale"] = HayBale,
            ["trough"] = Trough,
            ["fence"] = Fence,
            ["hedge"] = Hedge,
            ["flowerbed"] = Flowerbed,
            ["bush"] = Bush,
            ["tree_fruit"] = TreeFruit,
            ["tree_small"] = TreeSmall,
            ["veggie_patch"] = VeggiePatch,
            ["garden_path"] = GardenPath,
            ["pond"] = Pond,
            ["rose_arch"] = RoseArch,
            ["beehive"] = Beehive,
            ["scarecrow"] = Scarecrow,
            ["rock"] = Rock,
            ["lamp_post"] = LampPost,
            ["well"] = Well,
            ["cart"] = Cart,
            ["market_stall"] = MarketStall,
            ["picnic_table"] = PicnicTable,
            ["signpost"] = Signpost,
            ["woodpile"] = Woodpile,
            ["campfire"] = Campfire,
            ["banner_pole"] = BannerPole,
            ["statue"] = Statue,
            ["haystack"] = Haystack,
            ["flower_pot"] = FlowerPot,
            ["planter_box"] = PlanterBox,
            ["crate_stack"] = CrateStack,
            ["barrel_group"] = BarrelGroup,
            ["basket"] = Basket,
            ["pumpkin_pile"] = PumpkinPile,
            ["laundry_line"] = LaundryLine,
            ["wheelbarrow"] = Wheelbarrow,
            ["chopping_block"] = ChoppingBlock,
            ["stone_wall"] = StoneWall,
            ["log_bench"] = LogBench,
            ["chicken_coop"] = ChickenCoop,
            ["wheat_stook"] = WheatStook,
            ["tent"] = Tent,
            ["camp_tent"] = CampTent,
            ["notice_board"] = NoticeBoard,
            ["shrine"] = Shrine,
            ["milestone"] = Milestone,
            ["rowboat"] = Rowboat,
            ["fishing_gear"] = FishingGear,
            ["pig_sty"] = PigSty,
            ["feed_trough"] = FeedTrough,
            ["mud_wallow"] = MudWallow,
            // the classroom (PropMeshes.School.cs) and the doctor's practice (PropMeshes.Practice.cs)
            ["chalkboard"] = Chalkboard,
            ["school_desk"] = SchoolDesk,
            ["teacher_desk"] = TeacherDesk,
            ["globe"] = Globe,
            ["lectern"] = Lectern,
            ["sickbed"] = Sickbed,
            ["medicine_cabinet"] = MedicineCabinet,
            ["apothecary_bench"] = ApothecaryBench,
            ["folding_screen"] = FoldingScreen,
        };

        internal static readonly Dictionary<string, PropLight> lights = new()
        {
            ["fireplace"] = new PropLight(new Vector3(0, 0.5f, -0.2f), Warm, 2.2f, 7f),
            ["stove"] = new PropLight(new Vector3(-0.18f, 0.45f, -0.2f), new Color(1f, 0.7f, 0.4f), 1.3f, 4.5f),
            ["bread_oven"] = new PropLight(new Vector3(0, 0.95f, -0.75f), new Color(1f, 0.7f, 0.4f), 1.6f, 5f),
            ["forge"] = new PropLight(new Vector3(-0.35f, 1.0f, -0.3f), new Color(1f, 0.6f, 0.3f), 2.2f, 6f),
            ["lantern_stand"] = new PropLight(new Vector3(0, 1.5f, 0), Warm, 1.5f, 5f),
            ["lamp_post"] = new PropLight(new Vector3(0, 2.45f, 0), Warm, 2.4f, 8f),
            ["campfire"] = new PropLight(new Vector3(0, 0.55f, 0), new Color(1f, 0.65f, 0.35f), 2.2f, 7f),
        };

        static PropMeshes() { RegisterSea(); RegisterDwarf(); RegisterShow(); }

        public static bool Has(string id) => id != null && builders.ContainsKey(id);

        public static void Build(MeshBuilder b, string id, int color, int seed)
        {
            if (id != null && builders.TryGetValue(id, out var f)) f(b, color, seed);
            else Placeholder(b);
            b.Use(Mat.Toon);
            b.UvScale = 1f;
        }

        public static PropLight Light(string id) => id == null || !lights.TryGetValue(id, out var l) ? null
            : UnderSea && id is "fireplace" or "stove" or "bread_oven" or "forge" or "campfire" ? new PropLight(l.Offset, SeaWarm, l.Energy, l.Range) : l;

        // ------------------------------------------------------------------ helpers

        internal static Vector3 V(float x, float y, float z) => new(x, y, z);
        internal static Color Pick(int color, Color def) => color >= 0 && color < Palette.Fabric.Length ? Palette.Fabric[color] : def;
        internal static Random Rng(int seed, int salt = 0) => new(seed * 7919 + salt * 104729 + 17);
        internal static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        internal static Transform3D Rot(Vector3 axis, float deg, Vector3 offset) => new(new Basis(axis.Normalized(), Mathf.DegToRad(deg)), offset);

        internal static void Pat(MeshBuilder b, string name, float scale = 1f, float mix = 1f)
        {
            b.Use(Mat.Pattern(name, mix));
            b.UvScale = ProcTex.Metres(name) * scale;
        }

        internal static void Plain(MeshBuilder b)
        {
            b.Use(Mat.Toon);
            b.UvScale = 1f;
        }

        internal static void Placeholder(MeshBuilder b)
        {
            var m = Palette.Hex("#e04fd0");
            b.RoundBox(V(0, 0.4f, 0), V(0.8f, 0.8f, 0.8f), 0.08f, m);
            b.Box(V(0, 0.4f, 0), V(0.84f, 0.12f, 0.84f), m.Darkened(0.3f));
        }

        /// <summary>A quad oriented away from `inside`.</summary>
        internal static void OQuad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 inside)
        {
            var n = (p1 - p0).Cross(p3 - p0).Normalized();
            var mid = (p0 + p1 + p2 + p3) * 0.25f;
            if (n.Dot(mid - inside) < 0) n = -n;
            b.Quad(p0, p1, p2, p3, c, n);
        }

        /// <summary>A truncated four-sided pyramid (hoods, plinths, lantern roofs) from a bottom rectangle to a top one.</summary>
        internal static void Frustum4(MeshBuilder b, Vector3 c0, float hx0, float hz0, Vector3 c1, float hx1, float hz1, Color c)
        {
            var inside = (c0 + c1) * 0.5f;
            Vector3 B(float sx, float sz) => c0 + V(sx * hx0, 0, sz * hz0);
            Vector3 Tp(float sx, float sz) => c1 + V(sx * Mathf.Max(hx1, 0.001f), 0, sz * Mathf.Max(hz1, 0.001f));
            OQuad(b, B(-1, -1), B(1, -1), Tp(1, -1), Tp(-1, -1), c, inside);
            OQuad(b, B(1, -1), B(1, 1), Tp(1, 1), Tp(1, -1), c, inside);
            OQuad(b, B(1, 1), B(-1, 1), Tp(-1, 1), Tp(1, 1), c, inside);
            OQuad(b, B(-1, 1), B(-1, -1), Tp(-1, -1), Tp(-1, 1), c, inside);
            b.Quad(B(-1, -1), B(1, -1), B(1, 1), B(-1, 1), c, Vector3.Down);
            if (hx1 > 0.001f) b.Quad(Tp(-1, -1), Tp(1, -1), Tp(1, 1), Tp(-1, 1), c, Vector3.Up);
        }

        /// <summary>A convex polygon in the local XY plane, extruded along Z (depth centred on z = 0).</summary>
        internal static void Extrude(MeshBuilder b, Vector2[] poly, float depth, Color c)
        {
            var cen = Vector2.Zero;
            foreach (var p in poly) cen += p;
            cen /= poly.Length;
            int n = poly.Length;
            foreach (float z in new[] { -depth * 0.5f, depth * 0.5f })
            {
                var nn = z < 0 ? Vector3.Forward : Vector3.Back;
                int ci = b.Vert(V(cen.X, cen.Y, z), nn, c, Vector2.Zero);
                int f = b.Vert(V(poly[0].X, poly[0].Y, z), nn, c, Vector2.Zero);
                for (int i = 1; i < n; i++) b.Vert(V(poly[i].X, poly[i].Y, z), nn, c, Vector2.Zero);
                for (int i = 0; i < n; i++) b.Tri(ci, f + i, f + (i + 1) % n);
            }
            for (int i = 0; i < n; i++)
            {
                var p0 = poly[i]; var p1 = poly[(i + 1) % n];
                var e = p1 - p0;
                var nrm = new Vector2(e.Y, -e.X).Normalized();
                if (nrm.Dot((p0 + p1) * 0.5f - cen) < 0) nrm = -nrm;
                b.Quad(V(p0.X, p0.Y, -depth * 0.5f), V(p1.X, p1.Y, -depth * 0.5f), V(p1.X, p1.Y, depth * 0.5f), V(p0.X, p0.Y, depth * 0.5f), c, V(nrm.X, nrm.Y, 0));
            }
        }

        /// <summary>A flat rounded rectangle slab lying in XZ: top at c.Y, thickness t (rugs, mats).</summary>
        internal static void FlatRound(MeshBuilder b, Vector3 c, float w, float d, float r, float t, Color col, int cseg = 5)
        {
            r = Mathf.Clamp(r, 0.002f, Mathf.Min(w, d) * 0.5f - 0.001f);
            float hx = w * 0.5f - r, hz = d * 0.5f - r;
            var pts = new List<Vector2>();
            var corners = new (float x, float z, float a0)[] { (hx, hz, 0f), (-hx, hz, 90f), (-hx, -hz, 180f), (hx, -hz, 270f) };
            foreach (var (cx, cz, a0) in corners)
                for (int i = 0; i <= cseg; i++)
                {
                    float a = Mathf.DegToRad(a0 + 90f * i / cseg);
                    pts.Add(new Vector2(cx + Mathf.Cos(a) * r, cz + Mathf.Sin(a) * r));
                }
            float y1 = c.Y, y0 = c.Y - t;
            int ci = b.Vert(V(c.X, y1, c.Z), Vector3.Up, col, Vector2.Zero);
            int first = b.Vert(V(c.X + pts[0].X, y1, c.Z + pts[0].Y), Vector3.Up, col, Vector2.Zero);
            for (int i = 1; i < pts.Count; i++) b.Vert(V(c.X + pts[i].X, y1, c.Z + pts[i].Y), Vector3.Up, col, Vector2.Zero);
            for (int i = 0; i < pts.Count; i++) b.Tri(ci, first + i, first + (i + 1) % pts.Count);
            for (int i = 0; i < pts.Count; i++)
            {
                var p0 = pts[i]; var p1 = pts[(i + 1) % pts.Count];
                if ((p1 - p0).LengthSquared() < 1e-8f) continue;
                var e = p1 - p0;
                var n2 = new Vector2(e.Y, -e.X).Normalized();
                if (n2.Dot(p0 + p1) < 0) n2 = -n2;
                b.Quad(V(c.X + p0.X, y0, c.Z + p0.Y), V(c.X + p1.X, y0, c.Z + p1.Y), V(c.X + p1.X, y1, c.Z + p1.Y), V(c.X + p0.X, y1, c.Z + p0.Y), col, V(n2.X, 0, n2.Y));
            }
        }

        /// <summary>A horizontal ring (torus) around c.</summary>
        internal static void Ring(MeshBuilder b, Vector3 c, float r, float tr, Color col, int seg = 16, int tseg = 6)
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Tau * i / seg;
                path.Add(c + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            }
            b.Tube(path, tr, col, tseg, false);
        }

        /// <summary>The inside wall of a vertical tube (normals pointing to the axis): tubs, wells.</summary>
        internal static void InnerWall(MeshBuilder b, Vector3 bottom, float h, float r0, float r1, Color c, int seg = 14)
        {
            int baseIdx = -1;
            for (int j = 0; j <= seg; j++)
            {
                float p = Mathf.Tau * j / seg;
                var dir = V(Mathf.Cos(p), 0, Mathf.Sin(p));
                int v = b.Vert(bottom + dir * r0, -dir, c, Vector2.Zero);
                b.Vert(bottom + V(0, h, 0) + dir * r1, -dir, c, Vector2.Zero);
                if (baseIdx < 0) baseIdx = v;
            }
            for (int j = 0; j < seg; j++)
            {
                int v0 = baseIdx + j * 2, v1 = v0 + 1, v2 = v0 + 2, v3 = v0 + 3;
                b.Tri(v0, v2, v3);
                b.Tri(v0, v3, v1);
            }
        }

        /// <summary>A wheel in the local XZ plane (axis = local Y): a fat rim, tapered spokes and a hub with caps; tyre adds
        /// an iron band round the rim (carts).</summary>
        internal static void Wheel(MeshBuilder b, float r, float tr, int spokes, Color rim, Color spoke, float hubLen, bool tyre = false)
        {
            Ring(b, Vector3.Zero, r, tr, rim, 20, 6);
            if (tyre)
                b.Lathe(Vector3.Zero, new[] { new Vector2(r + tr * 0.55f, -tr * 0.6f), new Vector2(r + tr * 1.05f, -tr * 0.4f),
                    new Vector2(r + tr * 1.05f, tr * 0.4f), new Vector2(r + tr * 0.55f, tr * 0.6f) }, Palette.Iron, 20);
            for (int i = 0; i < spokes; i++)
            {
                float a = Mathf.Tau * i / spokes;
                b.Cylinder(V(Mathf.Cos(a) * tr, 0, Mathf.Sin(a) * tr), V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), tr * 0.75f, tr * 0.5f, spoke, 6, false, false);
            }
            b.Lathe(Vector3.Zero, new[] { new Vector2(0, -hubLen * 0.5f), new Vector2(tr * 1.5f, -hubLen * 0.5f), new Vector2(tr * 2.1f, -hubLen * 0.25f),
                new Vector2(tr * 2.1f, hubLen * 0.25f), new Vector2(tr * 1.5f, hubLen * 0.5f), new Vector2(0, hubLen * 0.5f) }, spoke, 10);
            foreach (float sy in new[] { -1f, 1f })
                b.Sphere(V(0, sy * hubLen * 0.5f, 0), tr * 0.9f, Palette.Iron, 4, 8);
        }

        /// <summary>A barrel-ish hoop band at height y on a frustum (open ring of thin metal).</summary>
        internal static void Hoop(MeshBuilder b, Vector3 c, float r, float h, Color col, int seg = 14)
            => b.Cylinder(c - V(0, h * 0.5f, 0), c + V(0, h * 0.5f, 0), r, r, col, seg, false, false);
        // ------------------------------------------------------------------ garden

        internal static readonly Vector2[] Picket = { new Vector2(-0.08f, 0.04f), new Vector2(0.08f, 0.04f), new Vector2(0.08f, 0.74f), new Vector2(0.045f, 0.82f), new Vector2(0, 0.85f), new Vector2(-0.045f, 0.82f), new Vector2(-0.08f, 0.74f) };

        // The picket fence. It is the garden fence prop of the world's decor and, piece by piece, the fences and gates the
        // player builds on a lot (BuildingMesher.Fences): one look for both.

        /// <summary>One tile of picket fence without its posts: two rails and four pickets, 1.5 m along x round the origin,
        /// the pickets on the -z side.</summary>
        public static void FenceRun(MeshBuilder b, int color)
        {
            var wood = Pick(color, Palette.WoodLight);
            foreach (float y in new[] { 0.32f, 0.68f })
                b.RoundBox(V(0, y, 0.045f), V(1.5f, 0.12f, 0.08f), 0.03f, wood.Darkened(0.08f), 2);
            foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f })
                using (b.PushXf(V(x, 0, -0.01f)))
                    Extrude(b, Picket, 0.06f, wood);
        }

        /// <summary>A fence post with its ball cap.</summary>
        public static void FencePost(MeshBuilder b, int color, Vector3 at, float thin = 0f)
        {
            var wood = Pick(color, Palette.WoodLight).Darkened(0.15f);
            b.RoundBox(at + V(0, 0.48f - thin * 0.5f, 0), V(0.15f - thin, 0.96f - thin, 0.15f - thin), 0.05f, wood, 2);
            b.Sphere(at + V(0, 1.0f, 0), 0.075f - thin * 0.5f, wood, 5, 8);
        }

        /// <summary>A gate leaf in the same pickets: it hangs from x = 0 and runs len along +x; two rails with a brace
        /// between them behind the pickets, strap hinges and a latch.</summary>
        public static void FenceGate(MeshBuilder b, int color, float len)
        {
            var wood = Pick(color, Palette.WoodLight);
            var rail = wood.Darkened(0.08f);
            var iron = Palette.Hex("#4a4038");
            float x0 = 0.04f, x1 = len - 0.03f, mid = (x0 + x1) * 0.5f;
            foreach (float y in new[] { 0.32f, 0.68f })
                b.RoundBox(V(mid, y, 0.045f), V(x1 - x0, 0.12f, 0.08f), 0.03f, rail, 2);
            b.Beam(V(x0 + 0.05f, 0.34f, 0.05f), V(x1 - 0.05f, 0.66f, 0.05f), 0.05f, 0.1f, rail.Darkened(0.04f));
            int n = 4;
            for (int i = 0; i < n; i++)
                using (b.PushXf(V(x0 + 0.1f + (x1 - x0 - 0.2f) * i / (n - 1), 0, -0.01f)))
                    Extrude(b, Picket, 0.06f, wood);
            foreach (float y in new[] { 0.32f, 0.68f })
                b.RoundBox(V(x0 + 0.1f, y, -0.045f), V(0.3f, 0.05f, 0.02f), 0.008f, iron, 1);
            b.RoundBox(V(x1 - 0.02f, 0.56f, -0.045f), V(0.16f, 0.05f, 0.03f), 0.01f, iron, 1);
            b.Sphere(V(x1 - 0.1f, 0.56f, -0.07f), 0.03f, iron, 4, 6);
        }

        internal static void Fence(MeshBuilder b, int color, int seed)
        {
            FenceRun(b, color);
            // (in a row the last post of one stands in the first of the next: it is a hair thinner, or the two flicker)
            foreach (float sx in new[] { -1f, 1f }) FencePost(b, color, V(sx * 0.75f, 0, 0), sx > 0f ? 0.008f : 0f);
        }

        // The hedge: leafy mounds that run into each other, with tufts breaking the outline. It is the hedge round the
        // fields (NatureMeshes.HedgeRun, coarse) and the one the player plants on a lot with the Fence tool.

        internal static Color Tone(Color c, float v) => v >= 0 ? c.Lightened(v) : c.Darkened(-v);

    }
}
