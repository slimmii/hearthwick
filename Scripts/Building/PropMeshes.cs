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

        static readonly Color Terracotta = Palette.Hex("#c96f45");
        static readonly Color Soil = Palette.Hex("#6e4c33");
        static readonly Color Water = Palette.Hex("#5cc0cf");
        static readonly Color WaterDeep = Palette.Hex("#3b97b3");
        static readonly Color Steel = Palette.Metal[0];
        static readonly Color DarkIron = Palette.Hex("#3e4049");
        static readonly Color Apple = Palette.Hex("#e0453a");
        static readonly Color FlameO = Palette.Hex("#ff8a2a");
        static readonly Color FlameY = Palette.Hex("#ffd75e");
        static readonly Color Ember = Palette.Hex("#ff5a1f");
        static readonly Color Bread = Palette.Hex("#dc9a4e");
        static readonly Color BreadDark = Palette.Hex("#b36f34");
        static readonly Color Leather = Palette.Hex("#7a4a2e");
        static readonly Color Bark = Palette.Hex("#8a5a3a");
        static readonly Color Rope = Palette.Hex("#b08a5a");
        static readonly Color Burlap = Palette.Hex("#d8c39a");
        static readonly Color Pumpkin = Palette.Hex("#f08a2a");
        static readonly Color Cabbage = Palette.Hex("#9ccc65");
        static readonly Color Clay = Palette.Hex("#d98a5a");
        static readonly Color Soot = Palette.Hex("#2a1d18");
        static readonly Color Ash = Palette.Hex("#4a4440");
        static readonly Color StatueStone = Palette.Hex("#c9c6bd");
        static readonly Color Warm = new(1f, 0.75f, 0.45f);

        static readonly Color[] BookCols =
        {
            Palette.Fabric[0], Palette.Fabric[1], Palette.Fabric[2], Palette.Fabric[3], Palette.Fabric[4], Palette.Fabric[5],
            Palette.Fabric[6], Palette.Fabric[7], Palette.Fabric[8], Palette.Fabric[13], Palette.Fabric[15], Palette.Hex("#8a3b3b"),
        };

        static readonly Color[] FlowerCols =
        {
            Palette.Fabric[0], Palette.Fabric[2], Palette.Fabric[7], Palette.Fabric[8], Palette.Fabric[9], Palette.White, Palette.Fabric[1],
        };

        // ------------------------------------------------------------------ registry

        static readonly Dictionary<string, Action<MeshBuilder, int, int>> builders = new()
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
            ["barrel"] = Barrel,
            ["crate"] = Crate,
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

        static readonly Dictionary<string, PropLight> lights = new()
        {
            ["fireplace"] = new PropLight(new Vector3(0, 0.5f, -0.2f), Warm, 2.2f, 7f),
            ["stove"] = new PropLight(new Vector3(-0.18f, 0.45f, -0.2f), new Color(1f, 0.7f, 0.4f), 1.3f, 4.5f),
            ["bread_oven"] = new PropLight(new Vector3(0, 0.95f, -0.75f), new Color(1f, 0.7f, 0.4f), 1.6f, 5f),
            ["forge"] = new PropLight(new Vector3(-0.35f, 1.0f, -0.3f), new Color(1f, 0.6f, 0.3f), 2.2f, 6f),
            ["lantern_stand"] = new PropLight(new Vector3(0, 1.5f, 0), Warm, 1.5f, 5f),
            ["lamp_post"] = new PropLight(new Vector3(0, 2.45f, 0), Warm, 2.4f, 8f),
            ["campfire"] = new PropLight(new Vector3(0, 0.55f, 0), new Color(1f, 0.65f, 0.35f), 2.2f, 7f),
        };

        static PropMeshes() => RegisterSea();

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

        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Pick(int color, Color def) => color >= 0 && color < Palette.Fabric.Length ? Palette.Fabric[color] : def;
        static Random Rng(int seed, int salt = 0) => new(seed * 7919 + salt * 104729 + 17);
        static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static Transform3D Rot(Vector3 axis, float deg, Vector3 offset) => new(new Basis(axis.Normalized(), Mathf.DegToRad(deg)), offset);

        static void Pat(MeshBuilder b, string name, float scale = 1f, float mix = 1f)
        {
            b.Use(Mat.Pattern(name, mix));
            b.UvScale = ProcTex.Metres(name) * scale;
        }

        static void Plain(MeshBuilder b)
        {
            b.Use(Mat.Toon);
            b.UvScale = 1f;
        }

        static void Placeholder(MeshBuilder b)
        {
            var m = Palette.Hex("#e04fd0");
            b.RoundBox(V(0, 0.4f, 0), V(0.8f, 0.8f, 0.8f), 0.08f, m);
            b.Box(V(0, 0.4f, 0), V(0.84f, 0.12f, 0.84f), m.Darkened(0.3f));
        }

        /// <summary>A quad oriented away from `inside`.</summary>
        static void OQuad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c, Vector3 inside)
        {
            var n = (p1 - p0).Cross(p3 - p0).Normalized();
            var mid = (p0 + p1 + p2 + p3) * 0.25f;
            if (n.Dot(mid - inside) < 0) n = -n;
            b.Quad(p0, p1, p2, p3, c, n);
        }

        /// <summary>A truncated four-sided pyramid (hoods, plinths, lantern roofs) from a bottom rectangle to a top one.</summary>
        static void Frustum4(MeshBuilder b, Vector3 c0, float hx0, float hz0, Vector3 c1, float hx1, float hz1, Color c)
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
        static void Extrude(MeshBuilder b, Vector2[] poly, float depth, Color c)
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
        static void FlatRound(MeshBuilder b, Vector3 c, float w, float d, float r, float t, Color col, int cseg = 5)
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
        static void Ring(MeshBuilder b, Vector3 c, float r, float tr, Color col, int seg = 16, int tseg = 6)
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
        static void InnerWall(MeshBuilder b, Vector3 bottom, float h, float r0, float r1, Color c, int seg = 14)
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
        static void Wheel(MeshBuilder b, float r, float tr, int spokes, Color rim, Color spoke, float hubLen, bool tyre = false)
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
        static void Hoop(MeshBuilder b, Vector3 c, float r, float h, Color col, int seg = 14)
            => b.Cylinder(c - V(0, h * 0.5f, 0), c + V(0, h * 0.5f, 0), r, r, col, seg, false, false);

        /// <summary>A little flame: an orange tongue with a yellow core in front (always glowing).</summary>
        static void Flame(MeshBuilder b, Vector3 p, float s)
        {
            var prev = b.Current;
            b.Use(Mat.Emissive);
            b.Sphere(p + V(0, 0.1f * s, 0), 0.1f * s, FlameOuter, 6, 8);
            b.Cylinder(p + V(0, 0.1f * s, 0), p + V(0, 0.42f * s, 0), 0.1f * s, 0f, FlameOuter, 8, false, false);
            b.Sphere(p + V(0, 0.09f * s, -0.045f * s), 0.068f * s, FlameInner, 6, 8);
            b.Cylinder(p + V(0, 0.09f * s, -0.045f * s), p + V(0, 0.3f * s, -0.06f * s), 0.068f * s, 0f, FlameInner, 8, false, false);
            b.Use(prev);
        }

        /// <summary>A street lantern standing on p (bottom centre): a plate, glowing glass that widens upward between four
        /// bars, an overhanging roof and a ball finial.</summary>
        static void Lantern(MeshBuilder b, Vector3 p, float s, Color? frame = null)
        {
            var iron = frame ?? DarkIron;
            b.RoundBox(p + V(0, 0.03f * s, 0), V(0.21f, 0.06f, 0.21f) * s, 0.02f * s, iron, 2);
            b.Use(Mat.NightGlow);
            Frustum4(b, p + V(0, 0.06f * s, 0), 0.075f * s, 0.075f * s, p + V(0, 0.33f * s, 0), 0.125f * s, 0.125f * s, Palette.Glass);
            Plain(b);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.Beam(p + V(sx * 0.08f, 0.05f, sz * 0.08f) * s, p + V(sx * 0.13f, 0.34f, sz * 0.13f) * s, 0.035f * s, 0.035f * s, iron);
            b.RoundBox(p + V(0, 0.35f * s, 0), V(0.33f, 0.045f, 0.33f) * s, 0.02f * s, iron, 1);
            Frustum4(b, p + V(0, 0.37f * s, 0), 0.2f * s, 0.2f * s, p + V(0, 0.5f * s, 0), 0.05f * s, 0.05f * s, iron.Lightened(0.06f));
            b.Cylinder(p + V(0, 0.5f * s, 0), p + V(0, 0.54f * s, 0), 0.035f * s, 0.03f * s, iron, 8);
            b.Sphere(p + V(0, 0.575f * s, 0), 0.045f * s, iron, 6, 8);
        }

        static void Candle(MeshBuilder b, Vector3 p, float h = 0.14f)
        {
            b.Cylinder(p, p + V(0, 0.025f, 0), 0.07f, 0.06f, Palette.Gold, 10);
            b.Cylinder(p + V(0, 0.02f, 0), p + V(0, 0.02f + h, 0), 0.03f, 0.03f, Palette.White, 8);
            var prev = b.Current;
            b.Use(Mat.Emissive);
            b.Ellipsoid(p + V(0, 0.05f + h, 0), V(0.022f, 0.04f, 0.022f), FlameY, 4, 6);
            b.Use(prev);
        }

        static void Loaf(MeshBuilder b, Vector3 p, float yaw = 0f, float s = 1f)
        {
            using (b.PushXf(p, yaw))
            {
                float rx = 0.16f * s, ry = 0.09f * s, rz = 0.1f * s;
                float cy = 0.4f * ry;
                b.Ellipsoid(V(0, cy, 0), V(rx, ry, rz), Bread, 6, 10, -0.4f);
                foreach (float x in new[] { -0.07f, 0f, 0.07f })
                {
                    float xs = x * s;
                    float top = cy + ry * Mathf.Sqrt(Mathf.Max(0f, 1f - xs * xs / (rx * rx)));
                    b.Box(V(xs, top - 0.006f, 0), V(0.022f * s, 0.02f, rz * 1.2f), BreadDark);
                }
            }
        }

        static void Plate(MeshBuilder b, Vector3 p, float r = 0.13f)
        {
            b.Cylinder(p, p + V(0, 0.02f, 0), r * 0.75f, r, Palette.White, 12);
        }

        static void Mug(MeshBuilder b, Vector3 p, Color c)
        {
            b.Cylinder(p, p + V(0, 0.12f, 0), 0.05f, 0.055f, c, 10);
            b.Cylinder(p + V(0, 0.115f, 0), p + V(0, 0.125f, 0), 0.045f, 0.045f, Palette.Hex("#f6e7c1"), 10, false, true);
            b.Tube(new[] { p + V(0.05f, 0.1f, 0), p + V(0.09f, 0.09f, 0), p + V(0.09f, 0.04f, 0), p + V(0.05f, 0.03f, 0) }, 0.012f, c, 5, false);
        }

        static void Jar(MeshBuilder b, Vector3 p, Color fill, float h = 0.18f, float r = 0.065f)
        {
            b.Cylinder(p, p + V(0, h, 0), r, r, fill, 10);
            b.Cylinder(p + V(0, h, 0), p + V(0, h + 0.03f, 0), r * 0.85f, r * 0.85f, Palette.WoodDark, 10);
            b.Cylinder(p + V(0, h * 0.35f, 0), p + V(0, h * 0.65f, 0), r + 0.004f, r + 0.004f, Palette.Cloth, 10, false, false);
        }

        static void Bottle(MeshBuilder b, Vector3 p, Color c)
        {
            b.Cylinder(p, p + V(0, 0.16f, 0), 0.055f, 0.055f, c, 10);
            b.Cylinder(p + V(0, 0.16f, 0), p + V(0, 0.22f, 0), 0.055f, 0.022f, c, 10, false, false);
            b.Cylinder(p + V(0, 0.22f, 0), p + V(0, 0.27f, 0), 0.022f, 0.022f, c, 8, false, false);
            b.Cylinder(p + V(0, 0.26f, 0), p + V(0, 0.29f, 0), 0.025f, 0.025f, Palette.WoodLight, 8);
        }

        static void Cheese(MeshBuilder b, Vector3 p, float r = 0.12f)
        {
            b.Cylinder(p, p + V(0, 0.09f, 0), r, r, Palette.Hex("#f6cf5a"), 12);
            b.Cylinder(p + V(0, 0.03f, 0), p + V(0, 0.06f, 0), r + 0.004f, r + 0.004f, Palette.Hex("#e8a33a"), 12, false, false);
        }

        /// <summary>A bowl (open half sphere, filled) standing on p.</summary>
        static void Bowl(MeshBuilder b, Vector3 p, float r, Color c)
        {
            using (b.PushXf(Rot(Vector3.Right, 180f, p + V(0, r * 0.6f, 0))))
                b.Ellipsoid(Vector3.Zero, V(r, r * 0.6f, r), c, 5, 12, 0f);
        }

        /// <summary>A pile of round fruit (or cabbages) in a disc of radius r on p.</summary>
        static void FruitPile(MeshBuilder b, Vector3 p, float r, float fr, Color c, Random rnd, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n * Mathf.Tau + Rf(rnd, -0.3f, 0.3f);
                float d = i == 0 ? 0f : Rf(rnd, 0.4f, 0.9f) * r;
                float y = i == 0 ? fr * 1.5f : fr * 0.9f;
                var col = c.Lightened(Rf(rnd, -0.08f, 0.1f));
                b.Sphere(p + V(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d), fr, col, 5, 8);
            }
        }

        /// <summary>A small open crate (box with a lip) of produce on p, sized w x d.</summary>
        static void ProduceCrate(MeshBuilder b, Vector3 p, float w, float d, Color fruit, float fr, Random rnd)
        {
            b.RoundBox(p + V(0, 0.07f, 0), V(w, 0.14f, d), 0.02f, Palette.WoodLight, 2);
            b.Box(p + V(0, 0.08f, -d * 0.5f - 0.002f), V(w * 0.9f, 0.03f, 0.01f), Palette.WoodDark);
            int nx = Mathf.Max(1, (int)(w / (fr * 2.1f))), nz = Mathf.Max(1, (int)(d / (fr * 2.1f)));
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = (i - (nx - 1) * 0.5f) * fr * 2.05f, z = (k - (nz - 1) * 0.5f) * fr * 2.05f;
                    b.Sphere(p + V(x + Rf(rnd, -0.01f, 0.01f), 0.13f + fr * 0.5f, z), fr, fruit.Lightened(Rf(rnd, -0.08f, 0.1f)), 5, 8);
                }
        }

        /// <summary>A flowerpot standing on p: a tapered body with a foot, a thick rolled rim and soil inside (its top at
        /// 0.92 h).</summary>
        static void Pot(MeshBuilder b, Vector3 p, float r, float h, Color c)
        {
            b.Lathe(p, new[] { new Vector2(0f, 0f), new Vector2(r * 0.7f, 0f), new Vector2(r * 0.76f, h * 0.05f), new Vector2(r * 0.98f, h * 0.74f) }, c, 14);
            b.Lathe(p, new[] { new Vector2(r * 0.98f, h * 0.72f), new Vector2(r * 1.15f, h * 0.76f), new Vector2(r * 1.18f, h * 0.9f), new Vector2(r * 1.12f, h),
                new Vector2(r * 0.98f, h), new Vector2(r * 0.94f, h * 0.9f) }, c.Lightened(0.1f), 14);
            b.Cylinder(p + V(0, h * 0.9f, 0), p + V(0, h * 0.92f, 0), r * 0.95f, r * 0.95f, Soil, 14, false, true);
        }

        static void ShelfFrame(MeshBuilder b, Color wood, float w, float d, float[] levels)
        {
            float zc = Back1 - d * 0.5f;
            float h = levels[^1] + 0.04f;
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * (w * 0.5f - 0.045f), h * 0.5f, zc), V(0.09f, h, d), 0.03f, wood, 2);
            b.Box(V(0, h * 0.5f, Back1 - 0.025f), V(w - 0.06f, h - 0.04f, 0.04f), wood.Darkened(0.28f));
            for (int i = 0; i < levels.Length; i++)
            {
                bool top = i == levels.Length - 1;
                b.RoundBox(V(0, levels[i], zc - (top ? 0.02f : 0f)), V(top ? w + 0.08f : w - 0.04f, 0.07f, top ? d + 0.06f : d), 0.03f, top ? wood.Darkened(0.1f) : wood, 2);
            }
            // little feet
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * (w * 0.5f - 0.06f), 0.03f, zc - d * 0.5f + 0.06f), V(0.12f, 0.06f, 0.12f), 0.03f, wood.Darkened(0.2f), 1);
        }

        // ------------------------------------------------------------------ bedroom / living

        static void BedImpl(MeshBuilder b, int color, float w, int pillows)
        {
            float back = T - 0.14f, front = -T + 0.18f;
            float len = back - front, zc = (back + front) * 0.5f;
            var quilt = Pick(color, Palette.Fabric[6]);
            var wood = Palette.Wood;
            // frame and mattress
            b.RoundBox(V(0, 0.27f, zc), V(w - 0.04f, 0.2f, len - 0.12f), 0.06f, wood);
            b.RoundBox(V(0, 0.44f, zc + 0.02f), V(w - 0.12f, 0.18f, len - 0.24f), 0.08f, Palette.White);
            // quilt with a folded-over sheet and a stripe
            float q0 = front + 0.08f, q1 = back - 0.78f;
            b.RoundBox(V(0, 0.46f, (q0 + q1) * 0.5f), V(w - 0.04f, 0.22f, q1 - q0), 0.09f, quilt);
            b.RoundBox(V(0, 0.565f, q1 - 0.1f), V(w - 0.02f, 0.06f, 0.24f), 0.03f, Palette.White.Darkened(0.02f));
            b.RoundBox(V(0, 0.565f, q0 + 0.42f), V(w - 0.02f, 0.03f, 0.16f), 0.015f, quilt.Lightened(0.35f), 2);
            b.RoundBox(V(0, 0.565f, q0 + 0.66f), V(w - 0.02f, 0.03f, 0.08f), 0.015f, quilt.Lightened(0.35f), 2);
            // pillows
            for (int i = 0; i < pillows; i++)
            {
                float x = pillows == 1 ? 0f : (i == 0 ? -1f : 1f) * w * 0.24f;
                float pw = pillows == 1 ? w - 0.36f : w * 0.5f - 0.2f;
                b.RoundBox(V(x, 0.6f, back - 0.42f), V(pw, 0.17f, 0.42f), 0.08f, Palette.White);
            }
            // headboard with a rounded crest, footboard
            b.RoundBox(V(0, 0.62f, back - 0.07f), V(w + 0.02f, 0.84f, 0.1f), 0.05f, wood);
            b.Ellipsoid(V(0, 1.03f, back - 0.07f), V(w * 0.42f, 0.17f, 0.05f), wood, 6, 16, 0f);
            b.RoundBox(V(0, 0.43f, front + 0.06f), V(w + 0.02f, 0.46f, 0.1f), 0.05f, wood);
            b.Ellipsoid(V(0, 0.66f, front + 0.06f), V(w * 0.35f, 0.08f, 0.05f), wood, 4, 14, 0f);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (w * 0.5f + 0.03f);
                b.Cylinder(V(x, 0, back - 0.07f), V(x, 1.08f, back - 0.07f), 0.07f, 0.07f, Palette.WoodDark, 10);
                b.Sphere(V(x, 1.12f, back - 0.07f), 0.09f, Palette.WoodDark, 6, 10);
                b.Cylinder(V(x, 0, front + 0.06f), V(x, 0.72f, front + 0.06f), 0.07f, 0.07f, Palette.WoodDark, 10);
                b.Sphere(V(x, 0.76f, front + 0.06f), 0.09f, Palette.WoodDark, 6, 10);
            }
        }

        static void Chest(MeshBuilder b, int color, int seed)
        {
            float zc = Back1 - 0.32f;
            var body = Pick(color, Palette.Wood);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * 0.42f, 0.03f, zc + sz * 0.22f), V(0.12f, 0.06f, 0.12f), 0.03f, Palette.WoodDark, 1);
            b.RoundBox(V(0, 0.28f, zc), V(1.0f, 0.46f, 0.6f), 0.05f, body);
            b.RoundBox(V(0, 0.58f, zc), V(1.04f, 0.2f, 0.64f), 0.09f, body.Lightened(0.15f));
            foreach (float x in new[] { -0.3f, 0.3f })
                b.RoundBox(V(x, 0.345f, zc), V(0.07f, 0.67f, 0.66f), 0.03f, Palette.Iron, 2);
            b.RoundBox(V(0, 0.47f, zc - 0.32f), V(0.15f, 0.18f, 0.04f), 0.02f, Palette.Gold, 2);
            b.Box(V(0, 0.45f, zc - 0.342f), V(0.03f, 0.06f, 0.01f), Palette.Ink);
        }

        static void Wardrobe(MeshBuilder b, int color, int seed)
        {
            float d = 0.56f, zc = Back1 - d * 0.5f;
            var body = Palette.Wood;
            var door = Pick(color, Palette.WoodLight);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.Cylinder(V(sx * 0.52f, 0, zc + sz * 0.2f), V(sx * 0.52f, 0.1f, zc + sz * 0.2f), 0.05f, 0.06f, Palette.WoodDark, 8);
            b.RoundBox(V(0, 0.13f, zc), V(1.26f, 0.1f, d + 0.04f), 0.04f, Palette.WoodDark, 2);
            b.RoundBox(V(0, 1.02f, zc), V(1.2f, 1.76f, d), 0.06f, body);
            b.RoundBox(V(0, 1.94f, zc - 0.01f), V(1.34f, 0.14f, d + 0.08f), 0.05f, Palette.WoodDark);
            b.Ellipsoid(V(0, 2.0f, Back1 - 0.08f), V(0.4f, 0.14f, 0.05f), Palette.WoodDark, 4, 14, 0f);
            float fz = zc - d * 0.5f;
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 0.29f, 1.03f, fz), V(0.54f, 1.6f, 0.06f), 0.04f, door);
                b.RoundBox(V(sx * 0.29f, 1.36f, fz - 0.03f), V(0.36f, 0.62f, 0.03f), 0.015f, door.Darkened(0.12f), 2);
                b.RoundBox(V(sx * 0.29f, 0.62f, fz - 0.03f), V(0.36f, 0.52f, 0.03f), 0.015f, door.Darkened(0.12f), 2);
                b.Sphere(V(sx * 0.07f, 1.02f, fz - 0.06f), 0.045f, Palette.Gold, 6, 8);
            }
        }

        static void Bookshelf(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 1);
            var wood = Pick(color, Palette.Wood);
            float w = 1.2f, d = 0.42f;
            var levels = new[] { 0.1f, 0.56f, 1.02f, 1.48f, 1.94f };
            ShelfFrame(b, wood, w, d, levels);
            for (int l = 0; l < 4; l++)
            {
                float y0 = levels[l] + 0.035f;
                float x = -w * 0.5f + 0.1f, xmax = w * 0.5f - 0.1f;
                bool ornament = rnd.NextDouble() < 0.35;
                float ornamentX = Rf(rnd, -0.3f, 0.3f);
                while (x < xmax)
                {
                    if (ornament && x > ornamentX && x < ornamentX + 0.25f)
                    {
                        // a jar or little pot instead of books
                        if (rnd.Next(2) == 0) Jar(b, V(x + 0.09f, y0, Back1 - 0.2f), BookCols[rnd.Next(BookCols.Length)], 0.16f, 0.07f);
                        else { b.Cylinder(V(x + 0.09f, y0, Back1 - 0.2f), V(x + 0.09f, y0 + 0.12f, Back1 - 0.2f), 0.06f, 0.08f, Terracotta, 10); b.Sphere(V(x + 0.09f, y0 + 0.17f, Back1 - 0.2f), 0.08f, Palette.Leaf, 6, 8); }
                        x += 0.2f;
                        ornament = false;
                        continue;
                    }
                    float bw = Rf(rnd, 0.06f, 0.11f), bh = Rf(rnd, 0.26f, 0.37f), bd = Rf(rnd, 0.24f, 0.31f);
                    if (rnd.NextDouble() < 0.06) { x += Rf(rnd, 0.05f, 0.12f); continue; }
                    if (x + bw > xmax) break;
                    var col = BookCols[rnd.Next(BookCols.Length)].Darkened(0.05f);
                    float zf = Back1 - 0.05f - bd;
                    if (x + bw > xmax - 0.12f && rnd.NextDouble() < 0.5)
                    {
                        // the last book leans on its neighbour
                        using (b.PushXf(Rot(Vector3.Back, -18f, V(x + 0.01f, y0, zf + bd * 0.5f))))
                            b.Box(V(bw * 0.5f, bh * 0.5f, 0), V(bw, bh, bd), col);
                        break;
                    }
                    b.Box(V(x + bw * 0.5f, y0 + bh * 0.5f, zf + bd * 0.5f), V(bw, bh, bd), col);
                    if (rnd.NextDouble() < 0.5)
                        b.Box(V(x + bw * 0.5f, y0 + bh * 0.78f, zf - 0.002f), V(bw * 0.9f, 0.025f, 0.006f), Palette.Gold);
                    x += bw + 0.006f;
                }
            }
        }

        static void Desk(MeshBuilder b, int color, int seed)
        {
            float d = 0.6f, zc = Back1 - d * 0.5f;
            var wood = Pick(color, Palette.Wood);
            b.RoundBox(V(0, 0.74f, zc), V(1.26f, 0.08f, d + 0.04f), 0.03f, wood.Lightened(0.15f));
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * 0.54f, 0.35f, zc + sz * 0.22f), V(0.13f, 0.7f, 0.13f), 0.045f, wood, 2);
            b.RoundBox(V(0.33f, 0.58f, zc), V(0.52f, 0.25f, d - 0.04f), 0.03f, wood, 2);
            b.RoundBox(V(0.33f, 0.58f, zc - d * 0.5f + 0.01f), V(0.42f, 0.17f, 0.03f), 0.015f, wood.Lightened(0.2f), 2);
            b.Sphere(V(0.33f, 0.58f, zc - d * 0.5f - 0.015f), 0.03f, Palette.Gold, 5, 8);
            // the back gallery with a little shelf
            b.RoundBox(V(0, 0.92f, Back1 - 0.08f), V(1.22f, 0.28f, 0.12f), 0.03f, wood, 2);
            b.RoundBox(V(0, 1.07f, Back1 - 0.09f), V(1.26f, 0.04f, 0.16f), 0.015f, wood.Lightened(0.15f), 2);
            // paper, ink pot and quill, candle, books
            using (b.PushXf(V(-0.12f, 0.782f, zc - 0.06f), 12f))
                b.Box(Vector3.Zero, V(0.3f, 0.008f, 0.22f), Palette.White);
            var ink = V(0.24f, 0.78f, zc + 0.02f);
            b.Cylinder(ink, ink + V(0, 0.07f, 0), 0.045f, 0.035f, Palette.Ink, 8);
            using (b.PushXf(Rot(Vector3.Back, -22f, ink + V(0, 0.06f, 0))))
            {
                b.Cylinder(Vector3.Zero, V(0, 0.22f, 0), 0.006f, 0.006f, Palette.White, 4, false, false);
                b.Ellipsoid(V(0, 0.16f, 0), V(0.035f, 0.1f, 0.01f), Palette.White, 4, 8);
            }
            Candle(b, V(-0.46f, 0.78f, zc + 0.1f));
            b.Box(V(0.38f, 1.12f, Back1 - 0.1f), V(0.28f, 0.06f, 0.18f), BookCols[seed % BookCols.Length]);
            b.Box(V(0.36f, 1.17f, Back1 - 0.1f), V(0.24f, 0.05f, 0.16f), BookCols[(seed + 4) % BookCols.Length]);
        }

        static void Fireplace(MeshBuilder b, int color, int seed)
        {
            float d = 0.66f, zc = Back1 - d * 0.5f;
            var st = Pick(color, Palette.Stone);
            Pat(b, "stone", 0.45f, 0.5f);
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.8f, 0.56f, zc), V(0.6f, 1.12f, d), 0.07f, st);
            b.RoundBox(V(0, 1.3f, zc), V(2.2f, 0.42f, d), 0.07f, st);
            b.RoundBox(V(0, 2.0f, zc + 0.1f), V(1.5f, 1.1f, d - 0.2f), 0.07f, st.Darkened(0.04f));
            b.RoundBox(V(0, 0.06f, zc - 0.18f), V(2.4f, 0.12f, 1.02f), 0.05f, Palette.StoneDark);
            Plain(b);
            b.Box(V(0, 0.58f, Back1 - 0.05f), V(1.04f, 1.0f, 0.08f), Soot);
            b.Box(V(0, 1.075f, zc + 0.05f), V(1.0f, 0.02f, d - 0.1f), Soot);
            // mantel with candles and a pot
            b.RoundBox(V(0, 1.55f, zc - 0.28f), V(2.4f, 0.1f, 0.34f), 0.04f, Palette.WoodDark);
            Candle(b, V(-0.9f, 1.6f, zc - 0.3f), 0.18f);
            Candle(b, V(0.9f, 1.6f, zc - 0.3f), 0.14f);
            b.Cylinder(V(0.45f, 1.6f, zc - 0.28f), V(0.45f, 1.76f, zc - 0.28f), 0.07f, 0.09f, Palette.Fabric[5], 10);
            b.Sphere(V(-0.4f, 1.68f, zc - 0.28f), 0.08f, Palette.Gold, 6, 10);
            // logs and fire
            float fz = zc + 0.02f;
            b.Cylinder(V(-0.35f, 0.2f, fz + 0.08f), V(0.35f, 0.2f, fz - 0.06f), 0.08f, 0.08f, Bark, 8);
            b.Cylinder(V(-0.32f, 0.2f, fz - 0.1f), V(0.33f, 0.21f, fz + 0.1f), 0.075f, 0.075f, Bark.Darkened(0.1f), 8);
            Flame(b, V(0, 0.2f, fz), 1.4f);
            Flame(b, V(-0.2f, 0.18f, fz - 0.04f), 0.85f);
            Flame(b, V(0.21f, 0.18f, fz + 0.02f), 0.95f);
            b.Use(Mat.Emissive);
            var rnd = Rng(seed, 2);
            for (int i = 0; i < 6; i++)
                b.Sphere(V(Rf(rnd, -0.35f, 0.35f), 0.14f, fz + Rf(rnd, -0.15f, 0.15f)), Rf(rnd, 0.035f, 0.055f), Ember, 4, 6);
            Plain(b);
        }

        static void SpinningWheel(MeshBuilder b, int color, int seed)
        {
            var wd = Palette.Wood; var wl = Palette.WoodLight;
            using (b.PushXf(Rot(Vector3.Right, -8f, V(0, 0.38f, 0.08f))))
                b.RoundBox(Vector3.Zero, V(0.26f, 0.08f, 0.92f), 0.03f, wd, 2);
            b.Cylinder(V(-0.14f, 0, -0.32f), V(-0.08f, 0.38f, -0.25f), 0.042f, 0.052f, Palette.WoodDark, 8);
            b.Cylinder(V(0.14f, 0, -0.32f), V(0.08f, 0.38f, -0.25f), 0.042f, 0.052f, Palette.WoodDark, 8);
            b.Cylinder(V(0, 0, 0.52f), V(0, 0.44f, 0.45f), 0.042f, 0.052f, Palette.WoodDark, 8);
            var hub = V(0, 0.74f, -0.18f);
            foreach (float sx in new[] { -0.07f, 0.07f })
                b.Beam(V(sx, 0.38f, -0.14f), V(sx, 0.76f, -0.18f), 0.04f, 0.05f, wd);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -Mathf.Pi * 0.5f), hub)))
                Wheel(b, 0.34f, 0.04f, 8, wl, wd, 0.12f);
            // treadle
            b.RoundBox(V(0, 0.04f, -0.25f), V(0.22f, 0.03f, 0.3f), 0.01f, wd, 1);
            b.Cylinder(V(0.04f, 0.05f, -0.2f), V(0.08f, 0.72f, -0.15f), 0.01f, 0.01f, Palette.WoodDark, 4);
            // spindle with yarn, distaff with wool
            b.Cylinder(V(0, 0.46f, 0.5f), V(0, 0.98f, 0.5f), 0.02f, 0.02f, wd, 6);
            b.Ellipsoid(V(0, 0.92f, 0.5f), V(0.1f, 0.14f, 0.1f), Palette.White, 6, 10);
            b.Beam(V(0, 0.46f, 0.3f), V(0, 0.6f, 0.3f), 0.05f, 0.05f, wd);
            b.Cylinder(V(-0.1f, 0.6f, 0.3f), V(0.1f, 0.6f, 0.3f), 0.05f, 0.05f, Pick(color, Palette.Fabric[8]), 10);
            b.Tube(new[] { hub + V(0.06f, 0.34f, 0), V(0.06f, 0.65f, 0.3f) }, 0.006f, Palette.White, 4, false);
        }

        static void PottedPlant(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 3);
            var pot = Pick(color, Terracotta);
            Pot(b, Vector3.Zero, 0.23f, 0.46f, pot);
            b.Lump(V(0, 0.52f, 0), 0.18f, Palette.LeafDark, seed + 1, 0, 0.15f);
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                float yaw = Mathf.Tau * i / n + Rf(rnd, -0.2f, 0.2f);
                float tilt = Rf(rnd, 28f, 48f);
                var col = (i % 2 == 0 ? Palette.Leaf : Palette.LeafDark).Lightened(Rf(rnd, 0f, 0.1f));
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Mathf.DegToRad(tilt)), V(0, 0.48f, 0))))
                    b.Ellipsoid(V(0, 0.24f, 0), V(0.09f, 0.25f, 0.035f), col, 5, 8);
            }
            for (int i = 0; i < 3; i++)
            {
                float yaw = Mathf.Tau * i / 3 + 0.5f;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Mathf.DegToRad(12f)), V(0, 0.5f, 0))))
                    b.Ellipsoid(V(0, 0.27f, 0), V(0.08f, 0.26f, 0.035f), Palette.Leaf.Lightened(0.12f), 5, 8);
            }
        }

        static void LanternStand(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodDark);
            // a turned stand: a wide foot, a swelling stem with a collar, a cup for the lantern
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0f), new Vector2(0.28f, 0f), new Vector2(0.3f, 0.03f), new Vector2(0.27f, 0.08f), new Vector2(0.15f, 0.12f),
                new Vector2(0.09f, 0.2f), new Vector2(0.11f, 0.3f), new Vector2(0.075f, 0.4f), new Vector2(0.065f, 0.9f), new Vector2(0.1f, 0.95f), new Vector2(0.1f, 1.0f),
                new Vector2(0.065f, 1.05f), new Vector2(0.07f, 1.14f) }, wood, 12);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.07f, 1.13f), new Vector2(0.15f, 1.17f), new Vector2(0.17f, 1.22f), new Vector2(0f, 1.22f) }, DarkIron, 12);
            Lantern(b, V(0, 1.22f, 0), 1.45f);
        }

        static void RugImpl(MeshBuilder b, int color, float w, float d, float r, int tassels)
        {
            var c = Pick(color, Palette.Fabric[0]);
            bool light = c.Luminance > 0.7f;
            var stripe = light ? Palette.Fabric[0] : Palette.Hex("#f6e7c1");
            FlatRound(b, V(0, 0.012f, 0), w, d, r, 0.012f, c.Darkened(0.15f));
            FlatRound(b, V(0, 0.018f, 0), w - 0.14f, d - 0.14f, r - 0.07f, 0.006f, stripe);
            FlatRound(b, V(0, 0.024f, 0), w - 0.28f, d - 0.28f, r - 0.14f, 0.006f, c);
            FlatRound(b, V(0, 0.028f, 0), w * 0.42f, d * 0.4f, Mathf.Min(w, d) * 0.2f, 0.004f, stripe.Lerp(c, 0.35f));
            FlatRound(b, V(0, 0.03f, 0), w * 0.18f, d * 0.16f, Mathf.Min(w, d) * 0.08f, 0.002f, c.Darkened(0.1f));
            foreach (float sx in new[] { -1f, 1f })
                for (int i = 0; i < tassels; i++)
                {
                    float z = (i - (tassels - 1) * 0.5f) * (d - 2 * r + 0.2f) / Mathf.Max(1, tassels - 1);
                    if (tassels == 1) z = 0;
                    b.Box(V(sx * (w * 0.5f + 0.035f), 0.005f, z), V(0.08f, 0.01f, 0.035f), stripe);
                }
        }

        static void Washtub(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight);
            Pat(b, "planks");
            b.Cylinder(V(0, 0.02f, 0), V(0, 0.5f, 0), 0.36f, 0.44f, wood, 14, true, false);
            Plain(b);
            InnerWall(b, V(0, 0.3f, 0), 0.2f, 0.37f, 0.41f, wood.Darkened(0.2f));
            Ring(b, V(0, 0.5f, 0), 0.425f, 0.025f, wood.Darkened(0.1f), 18, 5);
            b.Cylinder(V(0, 0.38f, 0), V(0, 0.385f, 0), 0.4f, 0.4f, Water, 14, false, true);
            var rnd = Rng(seed, 4);
            for (int i = 0; i < 5; i++)
                b.Sphere(V(Rf(rnd, -0.22f, 0.22f), 0.4f, Rf(rnd, -0.22f, 0.22f)), Rf(rnd, 0.05f, 0.09f), Palette.White, 5, 8);
            foreach (float y in new[] { 0.12f, 0.4f })
                Hoop(b, V(0, y, 0), 0.36f + 0.08f * (y - 0.02f) / 0.48f + 0.012f, 0.05f, Palette.Iron);
            // a washboard leaning in the tub
            using (b.PushXf(Rot(Vector3.Right, -18f, V(0.05f, 0.35f, 0.2f))))
            {
                b.RoundBox(V(0, 0.2f, 0), V(0.3f, 0.5f, 0.03f), 0.015f, Palette.Wood, 2);
                for (int i = 0; i < 5; i++) b.Box(V(0, 0.08f + i * 0.06f, -0.02f), V(0.22f, 0.02f, 0.015f), Steel);
            }
        }

        /// <summary>How far a ladder's rails stand on above the floor upstairs (handholds), and where its rails' feet and
        /// tops are behind the middle of its tile (the back of the tile is 0.75, a wall's face 0.63).</summary>
        public const float LadderAbove = 0.95f, LadderFootZ = 0.36f, LadderTopZ = 0.6f;

        /// <summary>A ladder (sketched in tools/blender_sketch/ladder.py): it leans on the back of its tile and reaches up
        /// through the hatch in the floor above; the climber stands in front of it.</summary>
        static void Ladder(MeshBuilder b, int color, int seed)
        {
            const float railX = 0.25f, rungGap = 0.3f;
            float top = BuildingDims.StoryH + LadderAbove;
            var wood = Pick(color, UnderSea ? SeaStair : Palette.Wood);
            var rung = wood.Lightened(0.2f); var dk = wood.Darkened(0.12f);
            float ZAt(float y) => LadderFootZ + (LadderTopZ - LadderFootZ) * y / top;
            foreach (float s in new[] { -1f, 1f })
            {
                b.Beam(V(s * railX, 0, LadderFootZ), V(s * railX, top, LadderTopZ), 0.07f, 0.05f, wood);
                b.Sphere(V(s * railX, top + 0.01f, LadderTopZ), 0.05f, dk, 4, 6);
                b.Box(V(s * railX, 0.03f, LadderFootZ), V(0.1f, 0.06f, 0.09f), dk);
                // a hook holding it to the edge of the hatch
                b.Box(V(s * railX, BuildingDims.StoryH - 0.06f, ZAt(BuildingDims.StoryH) + 0.08f), V(0.05f, 0.05f, 0.16f), Palette.Iron);
            }
            for (float y = rungGap; y < top - 0.1f; y += rungGap)
                b.Beam(V(-railX, y, ZAt(y)), V(railX, y, ZAt(y)), 0.045f, 0.045f, rung);
        }

        static void Stairs(MeshBuilder b, int color, int seed)
        {
            const int steps = 14;
            float run = 3f * T / steps, rise = BuildingDims.StoryH / steps;
            float z0 = -1.5f * T, z1 = 1.5f * T;
            var wood = Pick(color, UnderSea ? SeaStair : Palette.Wood);   // (under water: pale coral stone)
            var tread = wood.Lightened(0.18f);
            for (int i = 0; i < steps; i++)
            {
                float za = z0 + i * run, top = (i + 1) * rise;
                bool last = i == steps - 1;
                b.RoundBox(V(0, top - 0.04f, za + run * 0.5f - (last ? 0f : 0.015f)), V(1.32f, 0.08f, last ? run : run + 0.03f), 0.03f, tread, 2);
                b.Box(V(0, top - rise * 0.5f - 0.04f, za + 0.03f), V(1.28f, rise, 0.04f), wood.Darkened(0.08f));
            }
            // side panels (closed strings down to the floor)
            float slope = rise / run;
            var poly = new[]
            {
                new Vector2(z0, 0), new Vector2(z1, 0), new Vector2(z1, BuildingDims.StoryH),
                new Vector2(z1 - run, BuildingDims.StoryH), new Vector2(z0, rise + 0.07f),
            };
            // keep the top line just above the tread nosings
            poly[3] = new Vector2(z0 + (BuildingDims.StoryH - rise - 0.07f) / slope, BuildingDims.StoryH);
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -Mathf.Pi * 0.5f), V(sx * 0.7f, 0, 0))))
                    Extrude(b, poly, 0.1f, wood.Darkened(0.15f));
            // railing on +x
            int[] posts = { 0, 4, 8, 12 };
            float rx = 0.7f, railH = 0.85f;
            foreach (int i in posts)
            {
                float z = z0 + i * run + run * 0.5f, y = (i + 1) * rise;
                if (i == 0)
                {
                    b.RoundBox(V(rx, (y + railH + 0.1f) * 0.5f, z), V(0.13f, y + railH + 0.1f, 0.13f), 0.04f, wood.Darkened(0.2f), 2);
                    b.Sphere(V(rx, y + railH + 0.16f, z), 0.09f, wood.Darkened(0.2f), 6, 10);
                }
                else b.Cylinder(V(rx, y - 0.02f, z), V(rx, y + railH, z), 0.035f, 0.035f, wood.Darkened(0.2f), 8);
            }
            {
                float za = z0 + run * 0.5f, zb = z0 + 12 * run + run * 0.5f;
                b.Beam(V(rx, rise + railH, za), V(rx, 13 * rise + railH, zb), 0.08f, 0.07f, wood.Lightened(0.05f));
            }
        }

        // ------------------------------------------------------------------ tables and seats

        static void TableItems(MeshBuilder b, Random rnd, float y, float[] xs, float zr)
        {
            foreach (float x in xs)
            {
                var p = V(x, y, Rf(rnd, -zr, zr));
                switch (rnd.Next(6))
                {
                    case 0: Plate(b, p); Loaf(b, p + V(0, 0.02f, 0), Rf(rnd, -40f, 40f), 0.8f); break;
                    case 1: Mug(b, p, Palette.WoodLight); Mug(b, p + V(0.16f, 0, 0.05f), Palette.Fabric[5]); break;
                    case 2: Candle(b, p, 0.16f); break;
                    case 3: Bowl(b, p, 0.14f, Palette.Wood); FruitPile(b, p + V(0, 0.07f, 0), 0.08f, 0.05f, Apple, rnd, 4); break;
                    case 4: Bottle(b, p, Palette.Hex("#4f9a4f")); Mug(b, p + V(0.14f, 0, -0.04f), Palette.Fabric[12]); break;
                    default: Plate(b, p); Cheese(b, p + V(0, 0.02f, 0), 0.08f); break;
                }
            }
        }

        static void Table(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 5);
            var leg = Palette.Wood;
            b.RoundBox(V(0, 0.72f, 0), V(2.5f, 0.1f, 1.1f), 0.05f, Palette.WoodLight);
            b.RoundBox(V(0, 0.61f, 0), V(2.2f, 0.12f, 0.9f), 0.03f, leg, 2);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * 1.08f, 0.34f, sz * 0.42f), V(0.15f, 0.68f, 0.15f), 0.05f, leg);
            b.RoundBox(V(0, 0.775f, 0), V(2.3f, 0.02f, 0.46f), 0.01f, Pick(color, Palette.Hex("#f6e7c1")), 2);
            TableItems(b, rnd, 0.785f, new[] { -0.7f, 0.05f, 0.75f }, 0.08f);
        }

        static void TableRound(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 6);
            // a turned pedestal (wide foot, a collar, a swelling stem) under a thick top with a rounded rim
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0f), new Vector2(0.38f, 0f), new Vector2(0.4f, 0.03f), new Vector2(0.36f, 0.08f), new Vector2(0.2f, 0.12f),
                new Vector2(0.12f, 0.2f), new Vector2(0.14f, 0.26f), new Vector2(0.1f, 0.32f), new Vector2(0.13f, 0.5f), new Vector2(0.11f, 0.6f), new Vector2(0.24f, 0.67f) },
                Palette.Wood, 14);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.66f), new Vector2(0.58f, 0.66f), new Vector2(0.62f, 0.69f), new Vector2(0.62f, 0.74f), new Vector2(0.59f, 0.77f),
                new Vector2(0f, 0.77f) }, Palette.WoodLight, 20);
            b.Cylinder(V(0, 0.77f, 0), V(0, 0.775f, 0), 0.34f, 0.34f, Pick(color, Palette.Hex("#f6e7c1")), 16, false, true);
            TableItems(b, rnd, 0.775f, new[] { -0.12f, 0.2f }, 0.12f);
        }

        static void Chair(MeshBuilder b, int color, int seed)
        {
            var wood = Palette.Wood;
            // stout splayed legs, a thick seat, a one-piece rounded back between two posts, a plump cushion
            b.RoundBox(V(0, 0.42f, 0), V(0.6f, 0.1f, 0.56f), 0.045f, Palette.WoodLight);
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                    b.Cylinder(V(sx * 0.25f, 0, sz * 0.24f), V(sx * 0.22f, 0.4f, sz * 0.2f), 0.048f, 0.06f, wood, 8);
                b.Cylinder(V(sx * 0.23f, 0.4f, 0.22f), V(sx * 0.25f, 1.0f, 0.27f), 0.052f, 0.046f, wood, 8);
                b.Sphere(V(sx * 0.25f, 1.02f, 0.27f), 0.066f, wood, 5, 8);
            }
            b.RoundBox(V(0, 0.82f, 0.255f), V(0.5f, 0.34f, 0.07f), 0.035f, Palette.WoodLight, 2);
            b.RoundBox(V(0, 0.82f, 0.215f), V(0.3f, 0.16f, 0.02f), 0.01f, Palette.WoodLight.Darkened(0.12f), 1);
            b.RoundBox(V(0, 0.515f, -0.02f), V(0.5f, 0.11f, 0.46f), 0.055f, Pick(color, Palette.Fabric[0]));
        }

        static void Stool(MeshBuilder b, int color, int seed)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + 0.3f;
                b.Cylinder(V(Mathf.Cos(a) * 0.26f, 0, Mathf.Sin(a) * 0.26f), V(Mathf.Cos(a) * 0.14f, 0.42f, Mathf.Sin(a) * 0.14f), 0.045f, 0.058f, Palette.Wood, 8);
            }
            Ring(b, V(0, 0.2f, 0), 0.2f, 0.028f, Palette.Wood.Darkened(0.1f), 12, 5);
            var top = Pick(color, Palette.WoodLight);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.39f), new Vector2(0.23f, 0.39f), new Vector2(0.265f, 0.42f), new Vector2(0.265f, 0.46f), new Vector2(0.23f, 0.495f),
                new Vector2(0.12f, 0.505f), new Vector2(0f, 0.508f) }, top, 16);
        }

        static void Bench(MeshBuilder b, int color, int seed)
        {
            // two thick seat planks on trestle ends with feet, a stretcher pegged through them
            foreach (float sz in new[] { -1f, 1f })
                b.RoundBox(V(0, 0.44f, sz * 0.125f), V(2.36f, 0.11f, 0.235f), 0.045f, Palette.WoodLight.Lightened(sz < 0 ? 0.04f : 0f), 2);
            foreach (float sx in new[] { -1f, 1f })
            {
                using (b.PushXf(V(sx * 0.86f, 0, 0), 90f))
                    Extrude(b, new[] { new Vector2(-0.24f, 0f), new Vector2(0.24f, 0f), new Vector2(0.17f, 0.39f), new Vector2(-0.17f, 0.39f) }, 0.13f, Palette.Wood);
                b.RoundBox(V(sx * 0.86f, 0.035f, 0), V(0.19f, 0.07f, 0.56f), 0.03f, Palette.WoodDark, 2);
                b.RoundBox(V(sx * 0.97f, 0.21f, 0), V(0.07f, 0.1f, 0.1f), 0.02f, Palette.WoodDark, 1);
            }
            b.RoundBox(V(0, 0.21f, 0), V(1.9f, 0.1f, 0.1f), 0.035f, Palette.Wood, 2);
            if (color >= 0)
                foreach (float x in new[] { -0.57f, 0.57f })
                    b.RoundBox(V(x, 0.535f, 0), V(0.98f, 0.1f, 0.44f), 0.05f, Pick(color, Palette.Fabric[0]));
        }

        // ------------------------------------------------------------------ kitchen / shop

        static void Stove(MeshBuilder b, int color, int seed)
        {
            float d = 0.62f, zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            var body = Pick(color, DarkIron);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.Cylinder(V(sx * 0.42f, 0, zc + sz * 0.22f), V(sx * 0.42f, 0.13f, zc + sz * 0.22f), 0.05f, 0.04f, DarkIron, 8);
            b.RoundBox(V(0, 0.5f, zc), V(1.0f, 0.78f, d), 0.07f, body);
            b.RoundBox(V(0, 0.92f, zc), V(1.08f, 0.08f, d + 0.06f), 0.03f, DarkIron.Darkened(0.25f));
            b.RoundBox(V(0, 0.83f, fz), V(0.96f, 0.04f, 0.03f), 0.015f, Palette.Gold.Darkened(0.1f), 1);
            // firebox door with a glowing window, oven door
            b.RoundBox(V(-0.2f, 0.44f, fz - 0.01f), V(0.42f, 0.36f, 0.04f), 0.03f, body.Lightened(0.15f), 2);
            b.Use(Mat.Emissive);
            b.Box(V(-0.2f, 0.44f, fz - 0.032f), V(0.28f, 0.18f, 0.01f), FlameO);
            Plain(b);
            foreach (float x in new[] { -0.28f, -0.2f, -0.12f })
                b.Box(V(x, 0.44f, fz - 0.04f), V(0.025f, 0.2f, 0.015f), DarkIron);
            b.RoundBox(V(0.26f, 0.47f, fz - 0.01f), V(0.36f, 0.5f, 0.04f), 0.03f, body.Lightened(0.1f), 2);
            b.Beam(V(0.16f, 0.62f, fz - 0.06f), V(0.36f, 0.62f, fz - 0.06f), 0.03f, 0.03f, Palette.Gold);
            // a copper pot with a lid and a kettle
            var pot = Palette.Metal[3];
            b.Cylinder(V(-0.2f, 0.96f, zc - 0.04f), V(-0.2f, 1.17f, zc - 0.04f), 0.17f, 0.17f, pot, 12);
            b.Ellipsoid(V(-0.2f, 1.17f, zc - 0.04f), V(0.175f, 0.06f, 0.175f), pot.Darkened(0.1f), 4, 12, 0f);
            b.Sphere(V(-0.2f, 1.24f, zc - 0.04f), 0.03f, DarkIron, 4, 6);
            b.Ellipsoid(V(0.25f, 1.06f, zc + 0.02f), V(0.14f, 0.11f, 0.14f), Palette.Fabric[5], 6, 10);
            b.Cylinder(V(0.14f, 1.04f, zc + 0.02f), V(0.03f, 1.12f, zc + 0.02f), 0.035f, 0.015f, Palette.Fabric[5], 6);
            b.Tube(new[] { V(0.17f, 1.13f, zc + 0.02f), V(0.2f, 1.22f, zc + 0.02f), V(0.3f, 1.22f, zc + 0.02f), V(0.33f, 1.13f, zc + 0.02f) }, 0.015f, DarkIron, 5, false);
            // stovepipe
            var pipe = V(0.3f, 0.96f, Back1 - 0.13f);
            b.Cylinder(pipe, V(pipe.X, 2.6f, pipe.Z), 0.085f, 0.085f, DarkIron, 10);
            foreach (float y in new[] { 1.4f, 2.0f })
                b.Cylinder(V(pipe.X, y, pipe.Z), V(pipe.X, y + 0.05f, pipe.Z), 0.1f, 0.1f, DarkIron.Lightened(0.1f), 10);
        }

        static void BreadOven(MeshBuilder b, int color, int seed)
        {
            var clay = Pick(color, Clay);
            Pat(b, "stone", 0.45f, 0.5f);
            b.RoundBox(V(0, 0.42f, 0), V(2.3f, 0.84f, 1.2f), 0.07f, Palette.Stone);
            Plain(b);
            // log niche
            b.Box(V(0, 0.33f, -0.595f), V(1.04f, 0.44f, 0.02f), Soot);
            foreach (var (x, y) in new[] { (-0.3f, 0.2f), (-0.1f, 0.2f), (0.1f, 0.2f), (0.3f, 0.2f), (-0.2f, 0.37f), (0f, 0.37f), (0.2f, 0.37f) })
            {
                b.Cylinder(V(x, y, -0.45f), V(x, y, -0.62f), 0.085f, 0.085f, Bark, 8, false, false);
                b.Cylinder(V(x, y, -0.62f), V(x, y, -0.625f), 0.085f, 0.085f, Palette.WoodLight, 8, false, true);
            }
            // dome with an arched mouth
            b.Ellipsoid(V(0, 0.84f, 0.05f), V(0.88f, 0.78f, 0.55f), clay, 10, 18, 0f);
            b.Ellipsoid(V(0, 0.84f, -0.4f), V(0.44f, 0.48f, 0.12f), clay.Darkened(0.22f), 8, 14, 0f);
            b.Ellipsoid(V(0, 0.84f, -0.47f), V(0.33f, 0.37f, 0.08f), Soot, 8, 14, 0f);
            b.Use(Mat.Emissive);
            var rnd = Rng(seed, 7);
            for (int i = 0; i < 6; i++)
                b.Sphere(V(Rf(rnd, -0.22f, 0.22f), 0.86f, -0.52f + Rf(rnd, -0.02f, 0.03f)), Rf(rnd, 0.03f, 0.05f), i % 2 == 0 ? Ember : FlameO, 4, 6);
            Plain(b);
            Flame(b, V(0.02f, 0.85f, -0.5f), 0.55f);
            // chimney
            b.Cylinder(V(0.32f, 1.3f, 0.22f), V(0.32f, 1.95f, 0.22f), 0.13f, 0.11f, Palette.StoneDark, 10);
            b.Cylinder(V(0.32f, 1.92f, 0.22f), V(0.32f, 2.0f, 0.22f), 0.15f, 0.15f, Palette.StoneDark.Darkened(0.1f), 10);
            // loaves on the ledge and a peel
            Loaf(b, V(-0.85f, 0.84f, -0.32f), 20f);
            Loaf(b, V(-0.85f, 0.84f, 0.02f), -10f);
            Loaf(b, V(0.88f, 0.84f, -0.3f), 80f, 0.9f);
            b.Beam(V(1.02f, 0.86f, 0.1f), V(1.0f, 1.75f, 0.4f), 0.05f, 0.05f, Palette.WoodLight);
            using (b.PushXf(Rot(Vector3.Right, -18f, V(1.02f, 1.0f, 0.15f))))
                b.RoundBox(Vector3.Zero, V(0.3f, 0.32f, 0.03f), 0.08f, Palette.WoodLight, 2);
        }

        static void Cupboard(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 8);
            float d = 0.56f, zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            var wood = Palette.Wood;
            var door = Pick(color, Palette.WoodLight);
            b.RoundBox(V(0, 0.06f, zc), V(1.24f, 0.12f, d + 0.04f), 0.03f, Palette.WoodDark, 2);
            b.RoundBox(V(0, 0.5f, zc), V(1.2f, 0.8f, d), 0.05f, wood);
            b.RoundBox(V(0, 0.93f, zc - 0.02f), V(1.3f, 0.07f, d + 0.06f), 0.03f, Palette.WoodLight);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 0.29f, 0.5f, fz), V(0.53f, 0.64f, 0.05f), 0.03f, door);
                b.RoundBox(V(sx * 0.29f, 0.5f, fz - 0.025f), V(0.35f, 0.44f, 0.02f), 0.01f, door.Darkened(0.12f), 1);
                b.Sphere(V(sx * 0.07f, 0.55f, fz - 0.04f), 0.035f, Palette.Gold, 5, 8);
            }
            // hutch
            float hd = 0.3f, hz = Back1 - hd * 0.5f;
            b.Box(V(0, 1.43f, Back1 - 0.025f), V(1.14f, 1.0f, 0.04f), wood.Darkened(0.25f));
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.57f, 1.43f, hz), V(0.07f, 1.0f, hd), 0.02f, wood, 2);
            b.RoundBox(V(0, 1.38f, hz), V(1.14f, 0.05f, hd), 0.015f, wood, 2);
            b.RoundBox(V(0, 1.95f, hz - 0.02f), V(1.32f, 0.09f, hd + 0.08f), 0.03f, Palette.WoodDark, 2);
            b.Box(V(0, 1.045f, hz - hd * 0.5f + 0.02f), V(1.1f, 0.03f, 0.02f), wood);
            b.Box(V(0, 1.475f, hz - hd * 0.5f + 0.02f), V(1.1f, 0.03f, 0.02f), wood);
            // plates standing against the back, cups and jars on the shelf
            var rimCol = new[] { Palette.Fabric[6], Palette.Fabric[0], Palette.Fabric[4] }[rnd.Next(3)];
            foreach (float x in new[] { -0.36f, -0.12f, 0.12f, 0.36f })
            {
                var c = V(x, 0.965f + 0.12f, Back1 - 0.08f);
                using (b.PushXf(Rot(Vector3.Right, -10f, c)))
                {
                    b.Cylinder(V(0, 0, 0.012f), V(0, 0, -0.012f), 0.12f, 0.12f, Palette.White, 14);
                    b.Cylinder(V(0, 0, -0.012f), V(0, 0, -0.016f), 0.07f, 0.07f, rimCol, 12, false, true);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float x = -0.33f + i * 0.33f;
                if (rnd.Next(3) == 0) Jar(b, V(x, 1.405f, hz), BookCols[rnd.Next(BookCols.Length)], 0.16f, 0.07f);
                else { Mug(b, V(x - 0.06f, 1.405f, hz), Palette.White); Mug(b, V(x + 0.08f, 1.405f, hz + 0.02f), rimCol); }
            }
        }

        static void Counter(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 9);
            var panel = Pick(color, Palette.Wood.Lightened(0.12f));
            b.RoundBox(V(0, 0.46f, 0.05f), V(2.6f, 0.9f, 0.8f), 0.05f, Palette.Wood);
            b.RoundBox(V(0, 0.06f, 0.05f), V(2.68f, 0.12f, 0.88f), 0.04f, Palette.WoodDark, 2);
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 1.27f, 0.5f, -0.33f), V(0.14f, 0.8f, 0.14f), 0.045f, Palette.WoodDark, 2);
            foreach (float x in new[] { -0.85f, 0f, 0.85f })
                b.RoundBox(V(x, 0.45f, -0.355f), V(0.7f, 0.6f, 0.03f), 0.02f, panel, 2);
            b.RoundBox(V(0, 0.95f, 0.03f), V(2.75f, 0.09f, 0.92f), 0.03f, Palette.WoodLight);
            float y = 0.995f;
            // scales
            var s = V(-0.85f, y, 0.05f);
            b.Cylinder(s, s + V(0, 0.03f, 0), 0.1f, 0.09f, Palette.Gold, 10);
            b.Cylinder(s, s + V(0, 0.32f, 0), 0.02f, 0.02f, Palette.Gold, 6);
            b.Beam(s + V(-0.2f, 0.3f, 0), s + V(0.2f, 0.3f, 0), 0.025f, 0.025f, Palette.Gold);
            foreach (float sx in new[] { -0.19f, 0.19f })
            {
                b.Cylinder(s + V(sx, 0.3f, 0), s + V(sx, 0.16f, 0), 0.005f, 0.005f, Palette.Gold, 4, false, false);
                b.Cylinder(s + V(sx, 0.13f, 0), s + V(sx, 0.16f, 0), 0.05f, 0.09f, Palette.Gold, 10);
            }
            // jars of sweets, a cash box
            for (int i = 0; i < 3; i++) Jar(b, V(0.05f + i * 0.17f, y, 0.15f), BookCols[rnd.Next(BookCols.Length)], 0.18f, 0.065f);
            b.RoundBox(V(0.95f, y + 0.08f, 0.0f), V(0.3f, 0.16f, 0.22f), 0.03f, Palette.WoodDark, 2);
            b.RoundBox(V(0.95f, y + 0.08f, -0.11f), V(0.06f, 0.06f, 0.02f), 0.01f, Palette.Gold, 1);
            if (rnd.Next(2) == 0) Loaf(b, V(-0.35f, y, -0.1f), 15f);
            else Cheese(b, V(-0.35f, y, -0.05f));
        }

        static void ShelfGoods(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 10);
            var wood = Pick(color, Palette.Wood);
            float w = 1.3f, d = 0.45f;
            var levels = new[] { 0.1f, 0.58f, 1.06f, 1.54f, 1.92f };
            ShelfFrame(b, wood, w, d, levels);
            var kinds = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int l = 0; l < 4; l++)
            {
                float y = levels[l] + 0.035f;
                float z = Back1 - d * 0.5f - 0.02f;
                int k = kinds[rnd.Next(kinds.Count)];
                kinds.Remove(k);
                switch (k)
                {
                    case 0: // bread
                        for (int i = 0; i < 3; i++) Loaf(b, V(-0.38f + i * 0.38f, y, z), Rf(rnd, -15f, 15f));
                        break;
                    case 1: // jars
                        for (int i = 0; i < 5; i++) Jar(b, V(-0.44f + i * 0.22f, y, z), BookCols[rnd.Next(BookCols.Length)], Rf(rnd, 0.14f, 0.22f), 0.07f);
                        break;
                    case 2: // baskets of apples
                        foreach (float x in new[] { -0.3f, 0.3f })
                        {
                            b.RoundBox(V(x, y + 0.08f, z), V(0.46f, 0.16f, 0.32f), 0.05f, Palette.WoodLight.Darkened(0.05f), 2);
                            FruitPile(b, V(x, y + 0.13f, z), 0.15f, 0.06f, rnd.Next(3) == 0 ? Palette.Hex("#9ccc3a") : Apple, rnd, 6);
                        }
                        break;
                    case 3: // cheese wheels
                        Cheese(b, V(-0.33f, y, z)); Cheese(b, V(-0.33f, y + 0.09f, z), 0.11f); Cheese(b, V(0.0f, y, z)); Cheese(b, V(0.33f, y, z), 0.11f);
                        break;
                    case 4: // bottles
                        for (int i = 0; i < 6; i++) Bottle(b, V(-0.48f + i * 0.19f, y, z), i % 3 == 0 ? Palette.Hex("#4f9a4f") : i % 3 == 1 ? Palette.Hex("#8a5a3a") : Palette.Hex("#5a7fbf"));
                        break;
                    default: // pots
                        for (int i = 0; i < 3; i++)
                        {
                            float x = -0.36f + i * 0.36f;
                            b.Cylinder(V(x, y, z), V(x, y + 0.2f, z), 0.1f, 0.13f, Terracotta.Lightened(i * 0.05f), 10);
                            b.Cylinder(V(x, y + 0.2f, z), V(x, y + 0.24f, z), 0.14f, 0.14f, Terracotta.Lightened(0.1f), 10);
                        }
                        break;
                }
            }
        }

        static void Cauldron(MeshBuilder b, int color, int seed)
        {
            var iron = Palette.Hex("#3a3c44");
            var soup = Pick(color, Palette.Hex("#7bd35a"));
            // crossed logs underneath
            b.Cylinder(V(-0.4f, 0.06f, -0.15f), V(0.4f, 0.06f, 0.15f), 0.06f, 0.06f, Bark, 8);
            b.Cylinder(V(-0.4f, 0.07f, 0.15f), V(0.4f, 0.07f, -0.15f), 0.06f, 0.06f, Bark.Darkened(0.1f), 8);
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Tau * i / 3 + 0.5f;
                b.Cylinder(V(Mathf.Cos(a) * 0.26f, 0, Mathf.Sin(a) * 0.26f), V(Mathf.Cos(a) * 0.22f, 0.2f, Mathf.Sin(a) * 0.22f), 0.04f, 0.05f, iron, 6);
            }
            using (b.PushXf(Rot(Vector3.Right, 180f, V(0, 0.42f, 0))))
                b.Ellipsoid(Vector3.Zero, V(0.42f, 0.38f, 0.42f), iron, 8, 14, -0.6f);
            float top = 0.42f + 0.38f * 0.6f;
            b.Cylinder(V(0, top, 0), V(0, top + 0.008f, 0), 0.31f, 0.31f, soup, 14, false, true);
            Ring(b, V(0, top + 0.005f, 0), 0.33f, 0.04f, iron.Lightened(0.12f), 18, 6);
            var rnd = Rng(seed, 11);
            for (int i = 0; i < 4; i++)
                b.Sphere(V(Rf(rnd, -0.18f, 0.18f), top + 0.02f, Rf(rnd, -0.18f, 0.18f)), Rf(rnd, 0.03f, 0.06f), soup.Lightened(0.35f), 5, 8);
            foreach (float sx in new[] { -1f, 1f })
                b.Tube(new[] { V(sx * 0.36f, top - 0.02f, -0.08f), V(sx * 0.46f, top + 0.02f, -0.05f), V(sx * 0.46f, top + 0.02f, 0.05f), V(sx * 0.36f, top - 0.02f, 0.08f) }, 0.022f, iron, 5, false);
            // a wooden spoon
            b.Beam(V(0.05f, top - 0.05f, 0.05f), V(0.22f, top + 0.32f, 0.18f), 0.035f, 0.025f, Palette.WoodLight);
        }

        /// <summary>The radius of a barrel's bulging side at height y.</summary>
        static float BarrelR(float y) => 0.325f + 0.095f * Mathf.Sin(Mathf.Pi * Mathf.Clamp((y - 0.02f) / 0.94f, 0f, 1f));

        static void Barrel(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood);
            // a bulging body, a rounded lip round a sunken lid, two riveted bands and a bung
            var body = new List<Vector2> { new(0, 0.02f) };
            for (int i = 0; i <= 10; i++) { float y = 0.02f + 0.94f * i / 10f; body.Add(new Vector2(BarrelR(y), y)); }
            Pat(b, "planks");
            b.Lathe(Vector3.Zero, body, wood, 16);
            Plain(b);
            b.Lathe(Vector3.Zero, new[] { new Vector2(BarrelR(0.96f), 0.955f), new Vector2(0.325f, 0.99f), new Vector2(0.29f, 1.0f), new Vector2(0.265f, 0.985f),
                new Vector2(0.262f, 0.94f) }, wood.Darkened(0.12f), 16);
            b.Cylinder(V(0, 0.93f, 0), V(0, 0.945f, 0), 0.265f, 0.265f, wood.Lightened(0.12f), 16, false, true);
            b.Box(V(0, 0.947f, 0), V(0.5f, 0.004f, 0.02f), wood.Darkened(0.2f));
            foreach (float z in new[] { -0.13f, 0.13f })
                b.Box(V(0, 0.947f, z), V(0.42f, 0.004f, 0.02f), wood.Darkened(0.2f));
            var band = Palette.Iron.Lightened(0.12f);
            foreach (float y in new[] { 0.2f, 0.76f })
            {
                b.Lathe(Vector3.Zero, new[] { new Vector2(BarrelR(y - 0.05f) - 0.004f, y - 0.05f), new Vector2(BarrelR(y - 0.035f) + 0.022f, y - 0.035f),
                    new Vector2(BarrelR(y) + 0.026f, y), new Vector2(BarrelR(y + 0.035f) + 0.022f, y + 0.035f), new Vector2(BarrelR(y + 0.05f) - 0.004f, y + 0.05f) }, band, 16);
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.Tau * (i + 0.5f) / 4f, r = BarrelR(y) + 0.026f;
                    b.Sphere(V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r), 0.022f, Palette.Iron.Lightened(0.35f), 4, 6);
                }
            }
            b.Cylinder(V(0, 0.48f, -0.40f), V(0, 0.48f, -0.47f), 0.05f, 0.04f, Palette.WoodDark, 8);
        }

        static void Crate(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight);
            var edge = wood.Darkened(0.3f);
            float s = 0.8f, h = s * 0.5f, e = 0.12f, o = h - e * 0.5f;
            // boarded panels inside a thick rounded frame, a diagonal brace on each side, nail heads, slats on the lid
            Pat(b, "boards", 0.5f);
            b.RoundBox(V(0, h, 0), V(s - 0.07f, s - 0.07f, s - 0.07f), 0.02f, wood, 1);
            Plain(b);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * o, h, sz * o), V(e, s, e), 0.035f, edge, 2);
            foreach (float y in new[] { e * 0.5f, s - e * 0.5f })
                foreach (float sg in new[] { -1f, 1f })
                {
                    b.RoundBox(V(0, y, sg * o), V(s - e, e, e - 0.02f), 0.03f, edge, 2);
                    b.RoundBox(V(sg * o, y, 0), V(e - 0.02f, e, s - e), 0.03f, edge, 2);
                }
            for (int i = 0; i < 4; i++)
                using (b.PushXf(Vector3.Zero, 90f * i))
                {
                    using (b.PushXf(Rot(Vector3.Back, i % 2 == 0 ? 45f : -45f, V(0, h, -h + 0.045f))))
                        b.RoundBox(Vector3.Zero, V(0.86f, 0.1f, 0.05f), 0.02f, edge.Lightened(0.08f), 1);
                    foreach (float sx in new[] { -1f, 1f })
                        foreach (float sy in new[] { -1f, 1f })
                            b.Sphere(V(sx * o, h + sy * o, -h), 0.024f, Palette.Iron, 4, 6);
                }
            foreach (float x in new[] { -0.19f, 0f, 0.19f })
                b.RoundBox(V(x, s - 0.035f, 0), V(0.17f, 0.05f, s - e - 0.02f), 0.02f, wood.Lightened(0.06f), 1);
        }

        static void Sack(MeshBuilder b, Vector3 p, float s, Color c)
        {
            b.Ellipsoid(p + V(0, 0.27f * s, 0), V(0.26f, 0.29f, 0.24f) * s, c, 7, 10);
            b.Cylinder(p + V(0, 0.5f * s, 0), p + V(0, 0.6f * s, 0), 0.1f * s, 0.06f * s, c, 8);
            b.Cylinder(p + V(0, 0.56f * s, 0), p + V(0, 0.59f * s, 0), 0.07f * s, 0.07f * s, Rope, 8);
            b.Ellipsoid(p + V(0, 0.63f * s, 0), V(0.1f, 0.05f, 0.1f) * s, c.Lightened(0.05f), 4, 8);
        }

        static void Sacks(MeshBuilder b, int color, int seed)
        {
            var c = Pick(color, Burlap);
            Sack(b, V(-0.2f, 0, 0.15f), 1.05f, c);
            Sack(b, V(0.24f, 0, 0.05f), 0.95f, c.Darkened(0.06f));
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, 0.3f) * new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(0.12f, 0.2f, -0.3f))))
                Sack(b, V(0, -0.27f, 0), 0.8f, c.Lightened(0.04f));
            var rnd = Rng(seed, 12);
            for (int i = 0; i < 8; i++)
                b.Sphere(V(-0.32f + Rf(rnd, -0.1f, 0.1f), 0.02f, -0.36f + Rf(rnd, -0.1f, 0.1f)), 0.025f, Palette.Straw, 3, 5);
        }

        // ------------------------------------------------------------------ work

        static void Anvil(MeshBuilder b, int color, int seed)
        {
            b.Cylinder(V(0, 0, 0), V(0, 0.42f, 0), 0.3f, 0.27f, Bark, 12);
            b.Cylinder(V(0, 0.42f, 0), V(0, 0.425f, 0), 0.25f, 0.25f, Palette.WoodLight, 12, false, true);
            var iron = Palette.Hex("#4a4d57");
            b.RoundBox(V(0, 0.47f, 0), V(0.44f, 0.1f, 0.3f), 0.03f, iron, 2);
            b.RoundBox(V(0, 0.57f, 0), V(0.22f, 0.14f, 0.18f), 0.03f, iron, 2);
            b.RoundBox(V(-0.04f, 0.69f, 0), V(0.52f, 0.12f, 0.26f), 0.03f, iron, 2);
            b.Cylinder(V(0.21f, 0.69f, 0), V(0.5f, 0.72f, 0), 0.1f, 0.01f, iron, 10);
            // a glowing horseshoe fresh from the forge
            var hs = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Pi * i / 8;
                hs.Add(V(-0.06f + Mathf.Sin(a) * 0.09f, 0.77f, Mathf.Cos(a) * 0.09f));
            }
            hs.Insert(0, V(-0.17f, 0.77f, 0.09f));
            hs.Add(V(-0.17f, 0.77f, -0.09f));
            b.Use(Mat.Emissive);
            b.Tube(hs, 0.022f, Palette.Hex("#ff7a2a"), 5);
            Plain(b);
            // hammer leaning on the stump
            b.Beam(V(0.22f, 0.02f, -0.3f), V(0.26f, 0.5f, -0.2f), 0.04f, 0.04f, Palette.WoodLight);
            b.RoundBox(V(0.26f, 0.52f, -0.2f), V(0.18f, 0.08f, 0.08f), 0.02f, iron, 1);
        }

        static void Forge(MeshBuilder b, int color, int seed)
        {
            float d = 0.9f, zc = Back1 - d * 0.5f, hx = -0.35f;
            var st = Pick(color, Palette.Stone);
            Pat(b, "stone", 0.45f, 0.5f);
            b.RoundBox(V(hx, 0.42f, zc), V(1.6f, 0.84f, d), 0.07f, st);
            Frustum4(b, V(hx, 1.35f, zc + 0.05f), 0.75f, 0.42f, V(hx, 1.95f, 0.4f), 0.3f, 0.2f, st.Darkened(0.06f));
            b.RoundBox(V(hx, 2.3f, 0.42f), V(0.6f, 0.75f, 0.38f), 0.05f, st.Darkened(0.06f));
            Plain(b);
            b.Box(V(hx, 0.845f, zc - 0.05f), V(1.0f, 0.02f, 0.56f), Soot);
            b.Use(Mat.Emissive);
            var rnd = Rng(seed, 13);
            for (int i = 0; i < 16; i++)
            {
                var c = i % 3 == 0 ? FlameY : i % 3 == 1 ? FlameO : Ember;
                b.Sphere(V(hx + Rf(rnd, -0.42f, 0.42f), 0.86f, zc - 0.05f + Rf(rnd, -0.2f, 0.2f)), Rf(rnd, 0.04f, 0.08f), c, 4, 6);
            }
            Plain(b);
            Flame(b, V(hx - 0.1f, 0.86f, zc - 0.05f), 0.9f);
            Flame(b, V(hx + 0.2f, 0.86f, zc), 0.6f);
            // bellows on a stand, pointing into the hearth
            b.RoundBox(V(0.72f, 0.31f, 0.25f), V(0.5f, 0.62f, 0.55f), 0.04f, Palette.Wood);
            b.RoundBox(V(0.72f, 0.66f, 0.2f), V(0.58f, 0.04f, 0.38f), 0.015f, Palette.WoodLight, 2);
            b.Ellipsoid(V(0.74f, 0.74f, 0.2f), V(0.28f, 0.08f, 0.18f), Leather, 6, 12);
            b.RoundBox(V(0.74f, 0.83f, 0.2f), V(0.56f, 0.04f, 0.36f), 0.015f, Palette.WoodLight, 2);
            b.Cylinder(V(0.48f, 0.74f, 0.2f), V(0.42f, 0.74f, 0.2f), 0.045f, 0.03f, Palette.Iron, 8);
            b.Beam(V(1.0f, 0.83f, 0.2f), V(1.18f, 0.9f, 0.2f), 0.04f, 0.04f, Palette.WoodLight);
            // quench tub with tongs
            var tub = V(1.08f, 0, -0.32f);
            Pat(b, "planks");
            b.Cylinder(tub, tub + V(0, 0.45f, 0), 0.24f, 0.27f, Palette.Wood, 12, true, false);
            Plain(b);
            b.Cylinder(tub + V(0, 0.4f, 0), tub + V(0, 0.405f, 0), 0.25f, 0.25f, WaterDeep, 12, false, true);
            Ring(b, tub + V(0, 0.45f, 0), 0.26f, 0.02f, Palette.Wood.Darkened(0.1f), 14, 4);
            Hoop(b, tub + V(0, 0.12f, 0), 0.255f, 0.04f, Palette.Iron, 12);
            Hoop(b, tub + V(0, 0.36f, 0), 0.272f, 0.04f, Palette.Iron, 12);
            b.Beam(tub + V(-0.05f, 0.3f, 0), tub + V(-0.15f, 0.85f, 0.08f), 0.025f, 0.025f, DarkIron);
            b.Beam(tub + V(0.03f, 0.3f, 0), tub + V(-0.07f, 0.85f, 0.1f), 0.025f, 0.025f, DarkIron);
        }

        static void Workbench(MeshBuilder b, int color, int seed)
        {
            float d = 0.8f, zc = Back1 - d * 0.5f;
            var wood = Pick(color, Palette.Wood);
            b.RoundBox(V(0, 0.84f, zc), V(2.5f, 0.12f, d), 0.04f, Palette.WoodLight);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * 1.08f, 0.39f, zc + sz * 0.3f), V(0.14f, 0.78f, 0.14f), 0.04f, wood);
            b.RoundBox(V(0, 0.18f, zc), V(2.2f, 0.06f, 0.66f), 0.02f, wood, 2);
            b.Box(V(-0.3f, 0.25f, zc), V(1.2f, 0.08f, 0.2f), Palette.WoodLight);
            b.Box(V(-0.2f, 0.33f, zc + 0.05f), V(1.1f, 0.08f, 0.2f), Palette.WoodLight.Darkened(0.06f));
            // tool board with a saw, hammer and pegs
            float bz = Back1 - 0.04f;
            b.RoundBox(V(0, 1.35f, bz), V(2.3f, 0.9f, 0.06f), 0.03f, wood.Darkened(0.15f));
            float tz = bz - 0.05f;
            using (b.PushXf(V(-0.6f, 1.35f, tz)))
            {
                Extrude(b, new[] { new Vector2(-0.05f, 0.18f), new Vector2(0.09f, 0.18f), new Vector2(0.06f, -0.32f), new Vector2(-0.05f, -0.32f) }, 0.012f, Steel);
                b.RoundBox(V(0.01f, 0.25f, 0), V(0.16f, 0.14f, 0.04f), 0.03f, Palette.WoodLight, 2);
            }
            b.Beam(V(-0.15f, 1.05f, tz), V(-0.15f, 1.45f, tz), 0.04f, 0.035f, Palette.WoodLight);
            b.RoundBox(V(-0.15f, 1.48f, tz), V(0.2f, 0.08f, 0.08f), 0.02f, Palette.Iron, 1);
            b.Beam(V(0.2f, 1.1f, tz), V(0.2f, 1.5f, tz), 0.03f, 0.03f, Palette.Iron);
            b.Cylinder(V(0.2f, 1.5f, tz), V(0.2f, 1.58f, tz), 0.06f, 0.06f, Palette.Iron, 6);
            Ring(b, V(0.6f, 1.3f, tz), 0.14f, 0.035f, Rope, 12, 5);
            foreach (float x in new[] { -0.6f, -0.15f, 0.2f, 0.6f })
                b.Cylinder(V(x, 1.62f, bz), V(x, 1.62f, bz - 0.08f), 0.02f, 0.02f, Palette.WoodDark, 6);
            // vise and a mallet on the top
            b.RoundBox(V(-1.0f, 0.95f, zc - 0.32f), V(0.22f, 0.12f, 0.16f), 0.02f, DarkIron, 1);
            b.Cylinder(V(-1.0f, 0.95f, zc - 0.4f), V(-1.0f, 0.95f, zc - 0.5f), 0.02f, 0.02f, DarkIron, 6);
            b.Beam(V(-1.1f, 0.95f, zc - 0.5f), V(-0.9f, 0.95f, zc - 0.5f), 0.025f, 0.025f, DarkIron);
            b.Box(V(0.3f, 0.93f, zc - 0.05f), V(0.9f, 0.06f, 0.18f), Palette.WoodLight.Lightened(0.1f));
            b.Beam(V(0.7f, 0.92f, zc + 0.15f), V(0.95f, 0.92f, zc + 0.05f), 0.04f, 0.04f, Palette.WoodLight);
            b.RoundBox(V(0.66f, 0.95f, zc + 0.17f), V(0.12f, 0.1f, 0.16f), 0.03f, Palette.Wood, 2);
        }

        static void Sword(MeshBuilder b)
        {
            // standing on its tip at p, hilt up
            Extrude(b, new[] { new Vector2(0, 0), new Vector2(0.045f, 0.1f), new Vector2(0.045f, 0.82f), new Vector2(-0.045f, 0.82f), new Vector2(-0.045f, 0.1f) }, 0.02f, Steel);
            b.RoundBox(V(0, 0.84f, 0), V(0.26f, 0.05f, 0.06f), 0.02f, Palette.Gold, 1);
            b.Cylinder(V(0, 0.86f, 0), V(0, 1.04f, 0), 0.025f, 0.025f, Leather, 6);
            b.Sphere(V(0, 1.07f, 0), 0.04f, Palette.Gold, 5, 8);
        }

        static void WeaponRack(MeshBuilder b, int color, int seed)
        {
            var wood = Palette.Wood;
            float z = Back1 - 0.12f;
            b.RoundBox(V(0, 0.07f, Back1 - 0.2f), V(1.25f, 0.14f, 0.4f), 0.04f, Palette.WoodDark);
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.55f, 0.88f, z), V(0.14f, 1.62f, 0.14f), 0.045f, wood, 2);
            b.RoundBox(V(0, 1.6f, z), V(1.25f, 0.1f, 0.12f), 0.03f, wood, 2);
            b.RoundBox(V(0, 1.08f, z - 0.03f), V(1.15f, 0.08f, 0.1f), 0.03f, wood, 2);
            foreach (float x in new[] { -0.36f, -0.14f, 0.08f })
                using (b.PushXf(Rot(Vector3.Right, -6f, V(x, 0.14f, z - 0.1f))))
                    Sword(b);
            b.Cylinder(V(0.34f, 0.14f, z - 0.08f), V(0.34f, 1.7f, z - 0.02f), 0.035f, 0.035f, Palette.WoodLight, 8);
            b.Cylinder(V(0.34f, 1.7f, z - 0.02f), V(0.34f, 1.92f, z - 0.01f), 0.05f, 0f, Steel, 6);
            // a round shield leaning on the base
            var sh = Pick(color, Palette.Fabric[0]);
            using (b.PushXf(Rot(Vector3.Right, -14f, V(0.26f, 0.42f, z - 0.3f))))
            {
                b.Cylinder(V(0, 0, 0.03f), V(0, 0, -0.03f), 0.3f, 0.3f, sh, 16);
                b.Box(V(0, 0, -0.032f), V(0.08f, 0.58f, 0.01f), Palette.Gold);
                b.Box(V(0, 0, -0.032f), V(0.58f, 0.08f, 0.01f), Palette.Gold);
                using (b.PushXf(Rot(Vector3.Right, 90f, V(0, 0, 0))))
                    Ring(b, V(0, 0, 0), 0.3f, 0.03f, Palette.Iron, 18, 5);
                using (b.PushXf(Rot(Vector3.Right, -90f, V(0, 0, -0.03f))))
                    b.Ellipsoid(Vector3.Zero, V(0.08f, 0.06f, 0.08f), Palette.Gold, 4, 10, 0f);
            }
        }

        static void HayBale(MeshBuilder b, int color, int seed)
        {
            var straw = Pick(color, Palette.Straw);
            Pat(b, "thatch", 0.4f);
            b.RoundBox(V(0, 0.36f, 0), V(1.0f, 0.72f, 0.66f), 0.12f, straw);
            Plain(b);
            foreach (float x in new[] { -0.25f, 0.25f })
                b.RoundBox(V(x, 0.36f, 0), V(0.06f, 0.74f, 0.68f), 0.12f, Palette.Hex("#a8743e"));
            var rnd = Rng(seed, 14);
            for (int i = 0; i < 5; i++)
            {
                var p = V(Rf(rnd, -0.4f, 0.4f), 0.72f, Rf(rnd, -0.25f, 0.25f));
                b.Cylinder(p, p + V(Rf(rnd, -0.12f, 0.12f), 0.08f, Rf(rnd, -0.12f, 0.12f)), 0.012f, 0.004f, straw.Lightened(0.1f), 4, false, false);
            }
        }

        static void Trough(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood);
            var dk = wood.Darkened(0.22f);
            var iron = Palette.Iron.Lightened(0.1f);
            // splayed plank sides between trapezoid ends, on two wide feet, strapped with iron
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(V(sx * 0.78f, 0, 0), 90f))
                    Extrude(b, new[] { new Vector2(-0.4f, 0f), new Vector2(0.4f, 0f), new Vector2(0.3f, 0.2f), new Vector2(-0.3f, 0.2f) }, 0.16f, dk);
            b.RoundBox(V(0, 0.24f, 0), V(2.2f, 0.1f, 0.5f), 0.03f, wood, 2);
            foreach (float sz in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Right, sz * 14f, V(0, 0.44f, sz * 0.31f))))
                {
                    b.RoundBox(Vector3.Zero, V(2.34f, 0.46f, 0.1f), 0.04f, wood, 2);
                    b.RoundBox(Vector3.Zero, V(2.36f, 0.03f, 0.105f), 0.01f, dk, 1);
                    foreach (float x in new[] { -0.62f, 0.62f })
                        b.RoundBox(V(x, 0, sz * 0.045f), V(0.09f, 0.5f, 0.04f), 0.015f, iron, 1);
                }
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(V(sx * 1.13f, 0, 0), 90f))
                    Extrude(b, new[] { new Vector2(-0.27f, 0.22f), new Vector2(0.27f, 0.22f), new Vector2(0.4f, 0.68f), new Vector2(-0.4f, 0.68f) }, 0.11f, wood.Lightened(0.06f));
            b.Box(V(0, 0.57f, 0), V(2.18f, 0.02f, 0.62f), Water);
            b.Box(V(0.3f, 0.582f, 0.05f), V(0.5f, 0.004f, 0.05f), Water.Lightened(0.45f));
            b.Box(V(-0.45f, 0.582f, -0.1f), V(0.3f, 0.004f, 0.04f), Water.Lightened(0.45f));
            foreach (float x in new[] { -0.62f, 0.62f })
                b.RoundBox(V(x, 0.2f, 0), V(0.09f, 0.04f, 0.6f), 0.015f, iron, 1);
        }

        // ------------------------------------------------------------------ garden

        static readonly Vector2[] Picket = { new Vector2(-0.08f, 0.04f), new Vector2(0.08f, 0.04f), new Vector2(0.08f, 0.74f), new Vector2(0.045f, 0.82f), new Vector2(0, 0.85f), new Vector2(-0.045f, 0.82f), new Vector2(-0.08f, 0.74f) };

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
        public static void FencePost(MeshBuilder b, int color, Vector3 at)
        {
            var wood = Pick(color, Palette.WoodLight).Darkened(0.15f);
            b.RoundBox(at + V(0, 0.48f, 0), V(0.15f, 0.96f, 0.15f), 0.05f, wood, 2);
            b.Sphere(at + V(0, 1.0f, 0), 0.075f, wood, 5, 8);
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

        static void Fence(MeshBuilder b, int color, int seed)
        {
            FenceRun(b, color);
            foreach (float sx in new[] { -1f, 1f }) FencePost(b, color, V(sx * 0.75f, 0, 0));
        }

        // The hedge: leafy mounds that run into each other, with tufts breaking the outline. It is the hedge round the
        // fields (NatureMeshes.HedgeRun, coarse) and the one the player plants on a lot with the Fence tool.

        /// <summary>One tile of hedge, 1.5 m along x round the origin; its ends reach into the next piece. fine: more
        /// segments and a few blossoms, for the ones seen close by. plain: a quarter of the faces (Art/PlainMeshes.cs).</summary>
        public static void HedgeRun(MeshBuilder b, int color, int seed, bool fine = true, bool plain = false)
        {
            var g = Pick(color, Palette.Leaf);
            var rnd = Rng(seed, 15);
            int li = 0;
            foreach (float x in new[] { -0.5f, 0f, 0.5f })
            {
                float h = Rf(rnd, 0.55f, 0.65f);
                b.Lump(V(x + Rf(rnd, -0.04f, 0.04f), h - 0.07f, Rf(rnd, -0.03f, 0.03f)), V(Rf(rnd, 0.44f, 0.5f), h, Rf(rnd, 0.37f, 0.43f)),
                    Tone(g, Rf(rnd, -0.04f, 0.04f)), seed * 16 + li++, plain ? 0 : 1, 0.14f);
            }
            int td = plain ? -1 : fine ? 1 : 0;
            for (int i = 0; i < (fine ? 4 : 3); i++)   // on top, in the light
                b.Lump(V(Rf(rnd, -0.62f, 0.62f), Rf(rnd, 0.95f, 1.1f), Rf(rnd, -0.14f, 0.14f)), Rf(rnd, 0.18f, 0.25f), g.Lightened(Rf(rnd, 0.05f, 0.13f)), seed * 16 + li++, td, 0.2f);
            if (plain) return;
            foreach (float sz in new[] { -1f, 1f })    // low on the sides, in the shade
                for (int i = 0; i < 2; i++)
                    b.Lump(V(Rf(rnd, -0.6f, 0.6f), Rf(rnd, 0.3f, 0.72f), sz * Rf(rnd, 0.25f, 0.32f)), Rf(rnd, 0.17f, 0.23f), g.Darkened(Rf(rnd, 0.02f, 0.09f)), seed * 16 + li++, td, 0.2f);
            if (fine && rnd.Next(2) == 0)
                for (int i = 0; i < 6; i++)
                {
                    float sz = rnd.Next(2) == 0 ? -1f : 1f;
                    b.Lump(V(Rf(rnd, -0.6f, 0.6f), Rf(rnd, 0.45f, 0.8f), sz * 0.42f), 0.045f, i % 2 == 0 ? Palette.White : Palette.Fabric[9], seed * 16 + li++, 0, 0.1f);
                }
        }

        static Color Tone(Color c, float v) => v >= 0 ? c.Lightened(v) : c.Darkened(-v);

        /// <summary>The mound where two runs of hedge meet at a corner.</summary>
        public static void HedgeCorner(MeshBuilder b, int color, int seed)
        {
            var g = Pick(color, Palette.Leaf);
            var rnd = Rng(seed, 16);
            b.Lump(V(0, 0.52f, 0), V(0.46f, 0.6f, 0.46f), Tone(g, Rf(rnd, -0.03f, 0.04f)), seed * 3 + 1, 1, 0.14f);
            b.Lump(V(Rf(rnd, -0.1f, 0.1f), 1.02f, Rf(rnd, -0.1f, 0.1f)), 0.21f, g.Lightened(0.1f), seed * 3 + 2, 1, 0.2f);
        }

        static void Hedge(MeshBuilder b, int color, int seed) => HedgeRun(b, color, seed);

        static void Flower(MeshBuilder b, Vector3 p, float h, Color c)
        {
            b.Limb(p, p + V(0, h, 0), 0.018f, 0.013f, Palette.LeafDark, 4);
            b.Blade(p + V(0, h * 0.15f, 0), p + V(0.1f, h * 0.55f, 0.03f), 0.03f, Palette.Leaf, 0.15f, 1, null, 0f);
            b.Petals(p + V(0, h, 0), 0.085f, 5, c, Palette.Gold, 0.4f, p.X * 7f + p.Z * 3f, 0.95f);
        }

        static void Flowerbed(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 16);
            var edge = Palette.WoodLight;
            foreach (float sz in new[] { -1f, 1f })
                b.RoundBox(V(0, 0.09f, sz * 0.55f), V(1.24f, 0.18f, 0.14f), 0.05f, edge, 2);
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.55f, 0.09f, 0), V(0.14f, 0.18f, 0.98f), 0.05f, edge, 2);
            b.Box(V(0, 0.12f, 0), V(1.0f, 0.06f, 1.0f), Soil);
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    var p = V((i - 1) * 0.3f + Rf(rnd, -0.05f, 0.05f), 0.15f, (k - 1) * 0.3f + Rf(rnd, -0.05f, 0.05f));
                    var c = color >= 0 ? Pick(color, Palette.Fabric[0]) : FlowerCols[rnd.Next(FlowerCols.Length)];
                    b.Lump(p + V(0, 0.03f, 0), 0.11f, (i + k) % 2 == 0 ? Palette.Leaf : Palette.LeafDark, seed * 9 + i * 3 + k, 0, 0.2f);
                    Flower(b, p, Rf(rnd, 0.18f, 0.3f), c);
                }
        }

        static void Bush(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 17);
            var g = Palette.Leaf;
            var balls = new[]
            {
                (V(0, 0.45f, 0), 0.46f, g), (V(-0.32f, 0.33f, 0.1f), 0.33f, Palette.LeafDark), (V(0.32f, 0.34f, -0.05f), 0.35f, g.Darkened(0.05f)),
                (V(0.05f, 0.72f, -0.05f), 0.31f, g.Lightened(0.1f)), (V(-0.02f, 0.32f, -0.32f), 0.3f, g.Darkened(0.02f)),
            };
            Foliage(b, balls, seed * 5 + 1);
            var dot = color >= 0 ? Pick(color, Apple) : (seed % 2 == 0 ? Palette.Hex("#d9334a") : Palette.Fabric[9]);
            for (int i = 0; i < 9; i++) b.Lump(OnBalls(balls, rnd, 0.2f), 0.05f, dot, seed * 5 + 20 + i, 0, 0.08f);
        }

        /// <summary>A crown of leafy lumps (Faceted.Lump), one per ball.</summary>
        static void Foliage(MeshBuilder b, (Vector3 c, float r, Color col)[] balls, int seed = 1)
        {
            for (int i = 0; i < balls.Length; i++) b.Lump(balls[i].c, V(balls[i].r, balls[i].r * 0.86f, balls[i].r), balls[i].col, seed * 31 + i, 1, 0.17f);
        }

        /// <summary>A random point on the outside of a set of balls (for fruit and blossoms).</summary>
        static Vector3 OnBalls((Vector3 c, float r, Color col)[] balls, Random rnd, float minY)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                var (c, r, _) = balls[rnd.Next(balls.Length)];
                float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, -0.5f, 1.0f);
                var p = c + V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el) * 0.86f, Mathf.Sin(a) * Mathf.Cos(el)) * (r * 0.97f);
                if (p.Y < minY) continue;
                bool inside = false;
                foreach (var (c2, r2, _) in balls)
                    if (c2 != c && p.DistanceTo(c2) < r2 - 0.02f) { inside = true; break; }
                if (!inside) return p;
            }
            return balls[0].c + Vector3.Up * balls[0].r * 0.86f;
        }

        /// <summary>A kinked trunk with roots spreading at its foot.</summary>
        static void Trunk(MeshBuilder b, float h, float r0, float r1)
        {
            b.Limb(new[] { V(0, 0, 0), V(0.03f, h * 0.45f, 0.01f), V(-0.02f, h, 0) }, new[] { r0 * 1.15f, (r0 + r1) * 0.5f, r1 }, Bark, 7, seed: 3);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Tau * i / 4 + 0.4f;
                var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.Limb(new[] { d * r0 * 0.4f + V(0, 0.34f, 0), d * (r0 + 0.14f) + V(0, 0.1f, 0), d * (r0 + 0.36f) + V(0, -0.04f, 0) }, new[] { r0 * 0.45f, r0 * 0.32f, 0.02f }, Bark.Darkened(0.05f), 5, seed: 4 + i);
            }
        }

        static void TreeFruit(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 18);
            Trunk(b, 1.6f, 0.19f, 0.13f);
            b.Limb(V(0, 1.15f, 0), V(0.4f, 1.65f, 0.06f), 0.07f, 0.045f, Bark, 5);
            var g = Palette.Leaf;
            var balls = new[]
            {
                (V(0, 2.2f, 0), 0.85f, g),
                (V(0.58f, 1.95f, 0.12f), 0.58f, g.Darkened(0.06f)),
                (V(-0.52f, 2.0f, -0.12f), 0.6f, g.Lightened(0.05f)),
                (V(0.08f, 2.72f, -0.08f), 0.55f, g.Lightened(0.12f)),
            };
            Foliage(b, balls, 2);
            var fruit = Pick(color, Apple);
            for (int i = 0; i < 15; i++)
            {
                var p = OnBalls(balls, rnd, 1.45f);
                b.Lump(p, 0.095f, fruit, 60 + i, 0, 0.06f);
                b.Cylinder(p + V(0, 0.07f, 0), p + V(0.01f, 0.12f, 0), 0.01f, 0.01f, Palette.WoodDark, 4, false, false);
            }
        }

        static void TreeSmall(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 19);
            Trunk(b, 1.4f, 0.14f, 0.1f);
            var g = Pick(color, Palette.Hex("#7cc35a"));
            var balls = new[]
            {
                (V(0, 1.85f, 0), 0.68f, g),
                (V(0.38f, 1.62f, -0.12f), 0.42f, g.Darkened(0.07f)),
                (V(-0.34f, 1.7f, 0.14f), 0.42f, g.Darkened(0.03f)),
                (V(-0.05f, 2.38f, 0.02f), 0.38f, g.Lightened(0.1f)),
            };
            Foliage(b, balls, 3);
            for (int i = 0; i < 6; i++)
                b.Lump(OnBalls(balls, rnd, 1.4f), 0.06f, g.Lightened(0.3f), 80 + i, 0, 0.1f);
        }

        static void VeggiePatch(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 20);
            var edge = Palette.Wood;
            foreach (float s in new[] { -1f, 1f })
            {
                b.RoundBox(V(0, 0.1f, s * 1.3f), V(2.72f, 0.2f, 0.12f), 0.04f, edge, 2);
                b.RoundBox(V(s * 1.3f, 0.1f, 0), V(0.12f, 0.2f, 2.5f), 0.04f, edge, 2);
            }
            b.Box(V(0, 0.07f, 0), V(2.5f, 0.1f, 2.5f), Soil);
            float[] rows = { -0.9f, -0.3f, 0.3f, 0.9f };
            var kinds = new List<int> { 0, 1, 2, 3 };
            for (int i = 0; i < 4; i++) { int j = rnd.Next(4); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }
            for (int r = 0; r < 4; r++)
            {
                float z = rows[r];
                b.RoundBox(V(0, 0.13f, z), V(2.3f, 0.08f, 0.34f), 0.04f, Soil.Lightened(0.08f), 2);
                switch (kinds[r])
                {
                    case 0: // cabbages
                        for (int i = 0; i < 5; i++)
                        {
                            var p = V(-0.9f + i * 0.45f, 0.17f, z);
                            b.Ellipsoid(p + V(0, 0.02f, 0), V(0.21f, 0.06f, 0.21f), Palette.LeafDark.Lightened(0.1f), 4, 10);
                            b.Ellipsoid(p + V(0, 0.1f, 0), V(0.15f, 0.12f, 0.15f), Cabbage, 6, 10);
                        }
                        break;
                    case 1: // carrots
                        for (int i = 0; i < 8; i++)
                        {
                            var p = V(-0.98f + i * 0.28f, 0.17f, z + Rf(rnd, -0.04f, 0.04f));
                            b.Ellipsoid(p, V(0.05f, 0.04f, 0.05f), Pumpkin, 4, 8);
                            for (int k = 0; k < 3; k++)
                            {
                                float a = Mathf.Tau * k / 3 + i;
                                b.Cylinder(p, p + V(Mathf.Cos(a) * 0.06f, 0.2f, Mathf.Sin(a) * 0.06f), 0.025f, 0.004f, Palette.Leaf, 5, false, false);
                            }
                        }
                        break;
                    case 2: // pumpkins with big leaves
                        for (int i = 0; i < 3; i++)
                        {
                            var p = V(-0.75f + i * 0.75f + Rf(rnd, -0.06f, 0.06f), 0.17f, z);
                            b.Ellipsoid(p + V(0.22f, 0.02f, 0.05f), V(0.17f, 0.03f, 0.13f), Palette.LeafDark, 4, 8);
                            float s = Rf(rnd, 0.85f, 1.1f);
                            b.Ellipsoid(p + V(0, 0.13f * s, 0), V(0.22f, 0.15f, 0.22f) * s, Pumpkin, 6, 12);
                            b.Ellipsoid(p + V(0, 0.13f * s, 0), V(0.12f, 0.155f, 0.235f) * s, Pumpkin.Darkened(0.08f), 6, 10);
                            b.Cylinder(p + V(0, 0.26f * s, 0), p + V(0.02f, 0.34f * s, 0), 0.03f, 0.02f, Palette.Hex("#6b8a3a"), 6);
                        }
                        break;
                    default: // lettuces
                        for (int i = 0; i < 6; i++)
                        {
                            var p = V(-0.95f + i * 0.38f, 0.17f, z);
                            b.Ellipsoid(p + V(0, 0.06f, 0), V(0.13f, 0.08f, 0.13f), Palette.Hex("#b5e06a"), 5, 10);
                            b.Ellipsoid(p + V(0, 0.08f, 0), V(0.08f, 0.08f, 0.08f), Palette.Hex("#d4ef8a"), 4, 8);
                        }
                        break;
                }
            }
        }

        static void GardenPath(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 21);
            var st = Pick(color, Palette.Stone);
            var spots = new[] { V(-0.18f, 0, -0.45f), V(0.16f, 0, 0.0f), V(-0.12f, 0, 0.47f) };
            foreach (var s in spots)
            {
                var p = s + V(Rf(rnd, -0.05f, 0.05f), 0, Rf(rnd, -0.04f, 0.04f));
                using (b.PushXf(p, Rf(rnd, 0, 180f)))
                    b.Ellipsoid(Vector3.Zero, V(Rf(rnd, 0.3f, 0.36f), 0.055f, Rf(rnd, 0.22f, 0.28f)), st.Lightened(Rf(rnd, -0.08f, 0.1f)), 4, 12, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                var p = V(Rf(rnd, -0.6f, 0.6f), 0, Rf(rnd, -0.6f, 0.6f));
                for (int k = 0; k < 3; k++)
                {
                    float a = Mathf.Tau * k / 3;
                    b.Cylinder(p, p + V(Mathf.Cos(a) * 0.04f, 0.12f, Mathf.Sin(a) * 0.04f), 0.025f, 0.003f, Palette.Leaf, 4, false, false);
                }
            }
        }

        static void Pond(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 22);
            var water = Pick(color, Water);
            using (b.PushXf(new Transform3D(Basis.FromScale(V(1f, 1f, 0.88f)), Vector3.Zero)))
            {
                b.Cylinder(V(0, 0, 0), V(0, 0.07f, 0), 1.18f, 1.18f, water, 22, false, true);
                b.Cylinder(V(0, 0.07f, 0), V(0, 0.075f, 0), 0.85f, 0.85f, water.Darkened(0.12f), 20, false, true);
            }
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + Rf(rnd, -0.08f, 0.08f);
                var p = V(Mathf.Cos(a) * 1.2f, 0.06f, Mathf.Sin(a) * 1.05f);
                var col = (i % 3 == 0 ? Palette.StoneDark.Lightened(0.15f) : Palette.Stone).Lightened(Rf(rnd, -0.05f, 0.08f));
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), p)))
                    b.Ellipsoid(Vector3.Zero, V(Rf(rnd, 0.17f, 0.22f), Rf(rnd, 0.11f, 0.15f), Rf(rnd, 0.25f, 0.3f)), col, 5, 10);
            }
            // lily pads and a flower
            foreach (var (x, z, r) in new[] { (-0.35f, -0.2f, 0.2f), (0.3f, 0.25f, 0.16f), (0.45f, -0.35f, 0.13f) })
            {
                var p = V(x + Rf(rnd, -0.06f, 0.06f), 0.078f, z + Rf(rnd, -0.06f, 0.06f));
                b.Cylinder(p, p + V(0, 0.012f, 0), r, r, Palette.Leaf, 12, false, true);
            }
            var fl = V(-0.3f, 0.09f, -0.2f);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5;
                b.Ellipsoid(fl + V(Mathf.Cos(a) * 0.04f, 0.03f, Mathf.Sin(a) * 0.04f), V(0.05f, 0.035f, 0.05f), Palette.Fabric[9], 3, 6);
            }
            b.Sphere(fl + V(0, 0.05f, 0), 0.025f, Palette.Gold, 3, 6);
            // reeds with cattails
            for (int i = 0; i < 4; i++)
            {
                var p = V(0.85f + Rf(rnd, -0.1f, 0.1f), 0.05f, -0.55f + Rf(rnd, -0.15f, 0.15f));
                float h = Rf(rnd, 0.45f, 0.7f);
                b.Cylinder(p, p + V(0, h, 0), 0.015f, 0.01f, Palette.LeafDark, 5, false, false);
                if (i % 2 == 0) b.Capsule(p + V(0, h - 0.06f, 0), p + V(0, h + 0.04f, 0), 0.03f, Palette.WoodDark, 6);
            }
        }

        static void RoseArch(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 23);
            var wood = Palette.White.Darkened(0.04f);
            var rose = Pick(color, Palette.Hex("#e0455a"));
            float px = 0.62f, top = 1.7f;
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -0.13f, 0.13f })
                    b.RoundBox(V(sx * px, top * 0.5f, sz), V(0.07f, top, 0.07f), 0.025f, wood, 1);
                for (int i = 0; i < 4; i++)
                    b.Box(V(sx * px, 0.35f + i * 0.4f, 0), V(0.05f, 0.04f, 0.26f), wood);
            }
            foreach (float sz in new[] { -0.13f, 0.13f })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                {
                    float a = Mathf.Pi * i / 12;
                    path.Add(V(Mathf.Cos(a) * px, top + Mathf.Sin(a) * px, sz));
                }
                b.Tube(path, 0.035f, wood, 6, false);
            }
            for (int i = 1; i < 6; i++)
            {
                float a = Mathf.Pi * i / 6;
                b.Box(V(Mathf.Cos(a) * px, top + Mathf.Sin(a) * px, 0), V(0.05f, 0.04f, 0.26f), wood);
            }
            // leaves and roses climbing up and over
            var spots = new List<Vector3>();
            foreach (float sx in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++)
                    spots.Add(V(sx * px + Rf(rnd, -0.06f, 0.06f), 0.25f + i * 0.27f + Rf(rnd, -0.06f, 0.06f), Rf(rnd, -0.1f, 0.1f)));
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Pi * (i + 0.5f) / 9;
                spots.Add(V(Mathf.Cos(a) * px, top + Mathf.Sin(a) * px + 0.02f, Rf(rnd, -0.06f, 0.06f)));
            }
            foreach (var s in spots)
            {
                float r = Rf(rnd, 0.15f, 0.21f);
                b.Sphere(s, r, (rnd.Next(2) == 0 ? Palette.Leaf : Palette.LeafDark).Lightened(Rf(rnd, 0f, 0.08f)), 6, 8);
                int nr = rnd.Next(1, 3);
                for (int k = 0; k < nr; k++)
                {
                    float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, -0.3f, 0.8f);
                    var d = V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el));
                    b.Sphere(s + d * r, 0.06f, rnd.Next(3) == 0 ? Palette.Fabric[9] : rose, 4, 6);
                }
            }
        }

        static void Beehive(MeshBuilder b, int color, int seed)
        {
            b.Cylinder(V(0, 0, 0), V(0, 0.28f, 0), 0.3f, 0.28f, Bark, 12);
            b.Cylinder(V(0, 0.28f, 0), V(0, 0.285f, 0), 0.25f, 0.25f, Palette.WoodLight, 12, false, true);
            var straw = Pick(color, Palette.Straw);
            float[] ys = { 0.36f, 0.5f, 0.63f, 0.74f, 0.83f, 0.9f };
            float[] rs = { 0.36f, 0.35f, 0.31f, 0.25f, 0.17f, 0.08f };
            for (int i = 0; i < ys.Length; i++)
                b.Ellipsoid(V(0, ys[i], 0), V(rs[i], 0.085f, rs[i]), i % 2 == 0 ? straw : straw.Darkened(0.08f), 6, 14);
            b.Ellipsoid(V(0, 0.29f, -0.31f), V(0.09f, 0.08f, 0.06f), Soot, 5, 10, 0f);
            // bees
            var rnd = Rng(seed, 24);
            for (int i = 0; i < 3; i++)
            {
                var p = V(Rf(rnd, -0.4f, 0.4f), Rf(rnd, 0.55f, 1.0f), Rf(rnd, -0.5f, -0.3f));
                using (b.PushXf(p, Rf(rnd, 0, 360f)))
                {
                    b.Ellipsoid(Vector3.Zero, V(0.05f, 0.04f, 0.04f), Palette.Gold, 5, 8);
                    b.Cylinder(V(-0.01f, 0, 0), V(0.01f, 0, 0), 0.042f, 0.042f, Palette.Ink, 8);
                    b.Ellipsoid(V(0, 0.04f, -0.02f), V(0.03f, 0.008f, 0.02f), Palette.White, 3, 6);
                    b.Ellipsoid(V(0, 0.04f, 0.02f), V(0.03f, 0.008f, 0.02f), Palette.White, 3, 6);
                }
            }
        }

        static void Scarecrow(MeshBuilder b, int color, int seed)
        {
            var shirt = Pick(color, Palette.Fabric[6]);
            b.Cylinder(V(0, 0, 0), V(0, 1.4f, 0), 0.075f, 0.06f, Palette.WoodDark, 8);
            b.Cylinder(V(-0.64f, 1.12f, 0), V(0.64f, 1.12f, 0), 0.05f, 0.05f, Palette.WoodDark, 8);
            b.RoundBox(V(0, 1.0f, 0), V(0.5f, 0.5f, 0.3f), 0.1f, shirt);
            using (b.PushXf(Rot(Vector3.Back, 12f, V(0.1f, 0.95f, -0.15f))))
                b.Box(Vector3.Zero, V(0.13f, 0.13f, 0.02f), Palette.Fabric[2]);
            b.RoundBox(V(0, 0.8f, 0), V(0.52f, 0.05f, 0.32f), 0.02f, Rope, 1);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Cylinder(V(sx * 0.18f, 1.13f, 0), V(sx * 0.52f, 1.12f, 0), 0.1f, 0.085f, shirt, 8);
                for (int k = -1; k <= 1; k++)
                    b.Cylinder(V(sx * 0.5f, 1.12f, 0), V(sx * 0.66f, 1.12f + k * 0.05f, k * 0.03f), 0.04f, 0.008f, Palette.Straw, 5, false, false);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -0.16f + i * 0.08f;
                b.Cylinder(V(x, 0.78f, -0.05f + (i % 2) * 0.1f), V(x * 1.3f, 0.6f, -0.06f + (i % 2) * 0.12f), 0.035f, 0.006f, Palette.Straw, 5, false, false);
            }
            // head
            var sack = Palette.Hex("#e8d7ab");
            b.Cylinder(V(0, 1.23f, 0), V(0, 1.29f, 0), 0.08f, 0.08f, Rope, 8);
            b.Sphere(V(0, 1.47f, 0), 0.23f, sack, 9, 14);
            foreach (float sx in new[] { -1f, 1f })
                b.Sphere(V(sx * 0.085f, 1.5f, -0.205f), 0.035f, Palette.Ink, 4, 8);
            b.Cylinder(V(0, 1.45f, -0.21f), V(0, 1.43f, -0.33f), 0.035f, 0f, Pumpkin, 8);
            b.Tube(new[] { V(-0.09f, 1.38f, -0.2f), V(-0.04f, 1.355f, -0.218f), V(0.04f, 1.355f, -0.218f), V(0.09f, 1.38f, -0.2f) }, 0.009f, Palette.Ink, 4, false);
            // straw hat, tilted
            using (b.PushXf(Rot(Vector3.Back, 8f, V(0, 1.62f, 0))))
            {
                b.Cylinder(V(0, 0, 0), V(0, 0.03f, 0), 0.38f, 0.36f, Palette.Straw, 14);
                b.Cylinder(V(0, 0.02f, 0), V(0, 0.22f, 0), 0.19f, 0.16f, Palette.Straw, 12);
                b.Cylinder(V(0, 0.03f, 0), V(0, 0.08f, 0), 0.197f, 0.19f, Palette.Fabric[0], 12, false, false);
            }
            // a little crow on the arm
            var cp = V(0.42f, 1.24f, 0);
            b.Ellipsoid(cp, V(0.07f, 0.06f, 0.1f), Palette.Ink, 5, 8);
            b.Sphere(cp + V(0, 0.07f, -0.07f), 0.05f, Palette.Ink, 5, 8);
            b.Cylinder(cp + V(0, 0.07f, -0.11f), cp + V(0, 0.06f, -0.17f), 0.02f, 0f, Palette.Gold, 5);
            b.Sphere(cp + V(0.03f, 0.09f, -0.1f), 0.012f, Palette.White, 3, 5);
        }

        static void Rock(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 25);
            var st = Pick(color, Palette.Stone);
            using (b.PushXf(Vector3.Zero, Rf(rnd, 0, 360f)))
            {
                b.Ellipsoid(V(0, 0.3f, 0), V(0.5f, 0.42f, 0.42f), st, 6, 9);
                b.Ellipsoid(V(0.32f, 0.17f, -0.16f), V(0.3f, 0.24f, 0.28f), st.Darkened(0.1f), 5, 8);
                b.Ellipsoid(V(-0.36f, 0.1f, -0.2f), V(0.19f, 0.14f, 0.18f), st.Lightened(0.06f), 5, 8);
                b.Ellipsoid(V(-0.08f, 0.55f, 0.06f), V(0.34f, 0.18f, 0.28f), Palette.Leaf.Darkened(0.08f), 5, 10, 0f);
            }
        }

        // ------------------------------------------------------------------ village

        static void LampPost(MeshBuilder b, int color, int seed)
        {
            var iron = Pick(color, DarkIron);
            var hl = iron.Lightened(0.12f);
            // a stepped stone plinth, a turned post (flared foot, two collars), a ladder bar and the lantern
            b.RoundBox(V(0, 0.09f, 0), V(0.56f, 0.18f, 0.56f), 0.06f, Palette.Stone.Darkened(0.08f), 2);
            b.RoundBox(V(0, 0.24f, 0), V(0.42f, 0.16f, 0.42f), 0.06f, Palette.Stone, 2);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.165f, 0.3f), new Vector2(0.16f, 0.36f), new Vector2(0.115f, 0.46f), new Vector2(0.085f, 0.6f), new Vector2(0.085f, 0.66f),
                new Vector2(0.125f, 0.7f), new Vector2(0.125f, 0.76f), new Vector2(0.08f, 0.8f), new Vector2(0.07f, 0.95f), new Vector2(0.06f, 1.86f), new Vector2(0.06f, 1.9f),
                new Vector2(0.1f, 1.94f), new Vector2(0.1f, 2.0f), new Vector2(0.06f, 2.04f), new Vector2(0.055f, 2.14f), new Vector2(0f, 2.14f) }, iron, 12);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.105f, 0.68f), new Vector2(0.135f, 0.7f), new Vector2(0.135f, 0.76f), new Vector2(0.105f, 0.78f) }, hl, 12);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.085f, 1.925f), new Vector2(0.112f, 1.945f), new Vector2(0.112f, 1.995f), new Vector2(0.085f, 2.015f) }, hl, 12);
            b.Cylinder(V(-0.3f, 1.8f, 0), V(0.3f, 1.8f, 0), 0.028f, 0.028f, iron, 8);
            foreach (float sx in new[] { -1f, 1f })
                b.Sphere(V(sx * 0.3f, 1.8f, 0), 0.05f, hl, 6, 8);
            Lantern(b, V(0, 2.12f, 0), 1.5f, iron);
        }

        static void Well(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 26);
            // a paved foot, two courses of chunky stones under a smooth coping, the dark shaft and its water
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.06f), new Vector2(0.72f, 0.06f), new Vector2(0.76f, 0.03f), new Vector2(0.76f, 0f) }, Palette.Stone.Darkened(0.12f), 20);
            for (int c = 0; c < 2; c++)
                for (int i = 0; i < 9; i++)
                {
                    float a = (i + c * 0.5f) / 9f * Mathf.Tau;
                    var col = Palette.Stone.Lightened(Rf(rnd, -0.1f, 0.08f));
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), V(Mathf.Cos(a) * 0.5f, 0.21f + c * 0.29f, Mathf.Sin(a) * 0.5f))))
                        b.RoundBox(Vector3.Zero, V(0.26f, 0.28f, 0.38f), 0.07f, col, 2);
                }
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.4f, 0.62f), new Vector2(0.41f, 0.69f), new Vector2(0.46f, 0.74f), new Vector2(0.58f, 0.74f), new Vector2(0.66f, 0.7f),
                new Vector2(0.66f, 0.64f), new Vector2(0.62f, 0.62f) }, Palette.Stone.Lightened(0.14f), 20);
            InnerWall(b, V(0, 0.34f, 0), 0.36f, 0.4f, 0.4f, Palette.StoneDark.Darkened(0.3f));
            b.Cylinder(V(0, 0.34f, 0), V(0, 0.38f, 0), 0.41f, 0.41f, WaterDeep, 16, false, true);
            // sturdy posts on dark shoes, braced under a tiled roof with a round ridge
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 0.56f, 1.25f, 0), V(0.17f, 1.3f, 0.17f), 0.045f, Palette.Wood, 2);
                b.RoundBox(V(sx * 0.56f, 0.72f, 0), V(0.24f, 0.16f, 0.24f), 0.04f, Palette.WoodDark, 2);
                foreach (float sz in new[] { -1f, 1f })
                    b.Beam(V(sx * 0.56f, 1.5f, sz * 0.06f), V(sx * 0.56f, 1.78f, sz * 0.4f), 0.09f, 0.09f, Palette.WoodDark);
            }
            var roof = Pick(color, Palette.RoofPaint[0]);
            Pat(b, "rooftiles", 0.4f);
            foreach (float sz in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Right, sz * 38f, V(0, 1.92f, sz * 0.34f))))
                    b.RoundBox(Vector3.Zero, V(1.66f, 0.12f, 0.94f), 0.05f, roof, 2);
            Plain(b);
            b.Capsule(V(-0.88f, 2.2f, 0), V(0.88f, 2.2f, 0), 0.085f, roof.Darkened(0.22f), 8);
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(V(sx * 0.56f, 0, 0), 90f))
                    Extrude(b, new[] { new Vector2(-0.5f, 1.72f), new Vector2(0.5f, 1.72f), new Vector2(0, 2.11f) }, 0.1f, Palette.WoodLight);
            // the axle with its rope, a crank and the bucket
            b.Cylinder(V(-0.66f, 1.42f, 0), V(0.66f, 1.42f, 0), 0.055f, 0.055f, Palette.WoodDark, 8);
            b.Cylinder(V(-0.24f, 1.42f, 0), V(0.24f, 1.42f, 0), 0.1f, 0.1f, Rope, 10);
            b.Beam(V(0.7f, 1.42f, 0), V(0.7f, 1.22f, -0.14f), 0.06f, 0.06f, Palette.Iron);
            b.Capsule(V(0.7f, 1.22f, -0.14f), V(0.74f + 0.1f, 1.22f, -0.14f), 0.04f, Palette.WoodLight, 8);
            b.Cylinder(V(0.05f, 1.33f, -0.07f), V(0.05f, 1.12f, -0.07f), 0.016f, 0.016f, Rope, 5, false, false);
            var bk = V(0.05f, 0.86f, -0.07f);
            b.Lathe(bk, new[] { new Vector2(0f, 0f), new Vector2(0.105f, 0f), new Vector2(0.12f, 0.02f), new Vector2(0.15f, 0.22f), new Vector2(0.135f, 0.24f),
                new Vector2(0.125f, 0.2f), new Vector2(0f, 0.2f) }, Palette.Wood, 12);
            b.Lathe(bk, new[] { new Vector2(0.132f, 0.11f), new Vector2(0.147f, 0.125f), new Vector2(0.15f, 0.155f), new Vector2(0.14f, 0.17f) }, Palette.Iron.Lightened(0.1f), 12);
            b.Tube(new[] { bk + V(-0.14f, 0.22f, 0), bk + V(-0.09f, 0.3f, 0), bk + V(0.09f, 0.3f, 0), bk + V(0.14f, 0.22f, 0) }, 0.014f, Palette.Iron, 5, false);
        }

        static void Cart(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 27);
            var wood = Pick(color, Palette.Wood);
            var rail = wood.Darkened(0.22f);
            float cx = 0.18f;
            // a deep box with capped side rails and cleats, round shafts to a grip bar, two big iron-tyred wheels
            b.RoundBox(V(cx, 0.66f, 0), V(1.56f, 0.12f, 1.0f), 0.04f, Palette.WoodLight, 2);
            foreach (float sz in new[] { -1f, 1f })
            {
                b.RoundBox(V(cx, 0.9f, sz * 0.47f), V(1.56f, 0.38f, 0.1f), 0.04f, wood, 2);
                b.RoundBox(V(cx, 1.09f, sz * 0.47f), V(1.64f, 0.08f, 0.14f), 0.035f, rail, 2);
                foreach (float x in new[] { -0.5f, 0.5f })
                    b.RoundBox(V(cx + x, 0.88f, sz * 0.525f), V(0.1f, 0.36f, 0.04f), 0.015f, rail, 1);
            }
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(cx + sx * 0.74f, 0.88f, 0), V(0.1f, 0.34f, 0.86f), 0.04f, wood.Lightened(0.05f), 2);
            foreach (float sz in new[] { -1f, 1f })
            {
                b.Capsule(V(cx - 0.55f, 0.66f, sz * 0.36f), V(-1.36f, 0.56f, sz * 0.36f), 0.055f, Palette.WoodLight, 8);
                b.RoundBox(V(cx - 0.6f, 0.31f, sz * 0.36f), V(0.12f, 0.62f, 0.12f), 0.04f, Palette.WoodDark, 2);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.Pi * 0.5f), V(cx + 0.12f, 0.46f, sz * 0.63f))))
                    Wheel(b, 0.39f, 0.065f, 8, Palette.WoodDark, wood, 0.16f, tyre: true);
            }
            b.Capsule(V(-1.36f, 0.56f, -0.44f), V(-1.36f, 0.56f, 0.44f), 0.05f, Palette.WoodLight.Darkened(0.15f), 8);
            b.Cylinder(V(cx + 0.12f, 0.46f, -0.6f), V(cx + 0.12f, 0.46f, 0.6f), 0.045f, 0.045f, Palette.Iron, 8);
            // cargo
            float y = 0.72f;
            switch (rnd.Next(3))
            {
                case 0:
                    b.Ellipsoid(V(cx - 0.3f, y + 0.14f, 0.1f), V(0.22f, 0.15f, 0.22f), Pumpkin, 6, 12);
                    b.Ellipsoid(V(cx + 0.25f, y + 0.12f, -0.12f), V(0.19f, 0.13f, 0.19f), Pumpkin.Lightened(0.05f), 6, 12);
                    b.Ellipsoid(V(cx + 0.3f, y + 0.1f, 0.22f), V(0.13f, 0.1f, 0.13f), Cabbage, 6, 10);
                    break;
                case 1:
                    Sack(b, V(cx - 0.3f, y, 0), 0.9f, Burlap);
                    Sack(b, V(cx + 0.25f, y, 0.05f), 0.85f, Burlap.Darkened(0.06f));
                    break;
                default:
                    FruitPile(b, V(cx, y, 0), 0.4f, 0.08f, Apple, rnd, 14);
                    FruitPile(b, V(cx, y + 0.05f, 0), 0.25f, 0.08f, Apple, rnd, 7);
                    break;
            }
        }

        static void MarketStall(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 28);
            var c1 = Pick(color, Palette.Fabric[0]);
            var c2 = Palette.White;
            b.RoundBox(V(0, 0.45f, -0.2f), V(2.6f, 0.9f, 0.7f), 0.05f, Palette.Wood);
            b.RoundBox(V(0, 0.92f, -0.2f), V(2.72f, 0.07f, 0.8f), 0.03f, Palette.WoodLight);
            for (int i = 0; i < 8; i++)
                b.RoundBox(V(-1.3f + 0.1625f + i * 0.325f, 0.72f, -0.565f), V(0.325f, 0.3f, 0.03f), 0.01f, i % 2 == 0 ? c1 : c2, 1);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 1.32f, 1.03f, -0.62f), V(0.15f, 2.06f, 0.15f), 0.045f, Palette.WoodDark, 2);
                b.RoundBox(V(sx * 1.32f, 1.22f, 0.6f), V(0.15f, 2.44f, 0.15f), 0.045f, Palette.WoodDark, 2);
                b.Beam(V(sx * 1.32f, 2.0f, -0.62f), V(sx * 1.32f, 2.38f, 0.6f), 0.09f, 0.09f, Palette.Wood);
            }
            // striped awning, scalloped edge
            float ang = Mathf.RadToDeg(Mathf.Atan2(0.42f, 1.42f));
            using (b.PushXf(Rot(Vector3.Right, -ang, V(0, 2.25f, -0.02f))))
            {
                int n = 8; float sw = 2.9f / n;
                for (int i = 0; i < n; i++)
                    b.RoundBox(V(-1.45f + sw * 0.5f + i * sw, 0, 0), V(sw + 0.002f, 0.05f, 1.5f), 0.02f, i % 2 == 0 ? c1 : c2, 1);
                for (int i = 0; i < n; i++)
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi), V(-1.45f + sw * 0.5f + i * sw, 0, -0.74f))))
                        b.Ellipsoid(Vector3.Zero, V(sw * 0.5f, 0.15f, 0.025f), i % 2 == 0 ? c1 : c2, 4, 12, 0f);
            }
            // produce
            float y = 0.955f;
            var goods = new (Color c, float r)[] { (Apple, 0.06f), (Palette.Fabric[1], 0.065f), (Cabbage, 0.09f), (Palette.Hex("#9ccc3a"), 0.06f), (Palette.Hex("#7d5bc9"), 0.05f) };
            foreach (float x in new[] { -0.85f, 0f, 0.85f })
            {
                if (rnd.Next(5) == 0) { Loaf(b, V(x - 0.1f, y, -0.25f), 10f); Loaf(b, V(x + 0.12f, y, -0.15f), -20f); continue; }
                var (c, r) = goods[rnd.Next(goods.Length)];
                ProduceCrate(b, V(x, y, -0.2f), 0.6f, 0.45f, c, r, rnd);
            }
        }

        static void PicnicTable(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 29);
            var wl = Palette.WoodLight; var wd = Palette.Wood;
            foreach (float z in new[] { -0.25f, 0f, 0.25f })
                b.RoundBox(V(0, 0.725f, z), V(2.3f, 0.09f, 0.235f), 0.04f, wl.Lightened(Rf(rnd, -0.04f, 0.04f)), 2);
            foreach (float sz in new[] { -1f, 1f })
                b.RoundBox(V(0, 0.42f, sz * 0.57f), V(2.2f, 0.09f, 0.28f), 0.04f, wl, 2);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * 0.85f;
                b.Beam(V(x, 0, -0.62f), V(x, 0.69f, 0.08f), 0.11f, 0.11f, wd);
                b.Beam(V(x, 0, 0.62f), V(x, 0.69f, -0.08f), 0.11f, 0.11f, wd);
                b.RoundBox(V(x, 0.36f, 0), V(0.08f, 0.07f, 1.4f), 0.02f, wd, 1);
                b.RoundBox(V(x, 0.66f, 0), V(0.08f, 0.06f, 0.68f), 0.02f, wd, 1);
            }
            // a gingham cloth and a basket
            var cloth = Pick(color, Palette.Fabric[0]);
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 4; k++)
                    b.Box(V(-0.2f + (i - 1.5f) * 0.15f, 0.758f, (k - 1.5f) * 0.15f), V(0.15f, 0.006f, 0.15f), (i + k) % 2 == 0 ? cloth : Palette.White);
            var bp = V(-0.2f, 0.76f, 0);
            b.RoundBox(bp + V(0, 0.09f, 0), V(0.32f, 0.18f, 0.22f), 0.04f, Palette.Hex("#c8915e"), 2);
            b.Tube(new[] { bp + V(-0.14f, 0.17f, 0), bp + V(-0.1f, 0.3f, 0), bp + V(0.1f, 0.3f, 0), bp + V(0.14f, 0.17f, 0) }, 0.015f, Palette.Hex("#a8743e"), 5, false);
            TableItems(b, rnd, 0.755f, new[] { 0.55f }, 0.05f);
        }

        static void Signpost(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 30);
            // a turned post with a finial in a tuft of turf and stones; three thick arrow boards with a paler painted face
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.115f, 0f), new Vector2(0.105f, 0.3f), new Vector2(0.09f, 1.82f), new Vector2(0.115f, 1.85f), new Vector2(0.115f, 1.9f),
                new Vector2(0.075f, 1.94f), new Vector2(0.085f, 2.0f), new Vector2(0.06f, 2.07f), new Vector2(0f, 2.09f) }, Palette.Wood, 10);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.1f), new Vector2(0.2f, 0.09f), new Vector2(0.3f, 0.04f), new Vector2(0.31f, 0f) }, Palette.Leaf.Lightened(0.1f), 10);
            for (int i = 0; i < 3; i++)
                b.Ellipsoid(V(Mathf.Cos(i * 2.1f) * 0.22f, 0.04f, Mathf.Sin(i * 2.1f) * 0.22f), V(0.14f, 0.1f, 0.12f), Palette.Stone.Lightened(i * 0.05f), 5, 8);
            var arrow = new[] { new Vector2(-0.12f, -0.13f), new Vector2(0.52f, -0.13f), new Vector2(0.7f, 0f), new Vector2(0.52f, 0.13f), new Vector2(-0.12f, 0.13f) };
            var face = new[] { new Vector2(-0.08f, -0.09f), new Vector2(0.5f, -0.09f), new Vector2(0.63f, 0f), new Vector2(0.5f, 0.09f), new Vector2(-0.08f, 0.09f) };
            var cols = new[] { Palette.WoodLight, Pick(color, Palette.Fabric[5]), Palette.WoodLight.Lightened(0.12f) };
            float[] ys = { 1.62f, 1.3f, 0.98f };
            float[] yaws = { 20f + Rf(rnd, -10, 10), 160f + Rf(rnd, -10, 10), -70f + Rf(rnd, -10, 10) };
            for (int i = 0; i < 3; i++)
                using (b.PushXf(V(0, ys[i], 0), yaws[i]))
                using (b.PushXf(V(0, 0, -0.13f)))
                {
                    Extrude(b, arrow, 0.07f, cols[i]);
                    Extrude(b, face, 0.085f, cols[i].Lightened(0.22f));
                    b.Box(V(0.22f, 0.03f, 0), V(0.36f, 0.026f, 0.092f), Palette.Ink.Lightened(0.2f));
                    b.Box(V(0.18f, -0.035f, 0), V(0.28f, 0.026f, 0.092f), Palette.Ink.Lightened(0.2f));
                    b.Sphere(V(0, 0, -0.045f), 0.03f, Palette.Iron, 4, 6);
                }
        }

        static void Woodpile(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 31);
            foreach (float x in new[] { -0.35f, 0.35f })
                b.Box(V(x, 0.03f, 0), V(0.1f, 0.06f, 1.1f), Palette.WoodDark);
            float r = 0.12f;
            for (int row = 0; row < 4; row++)
            {
                int count = 4 - row;
                for (int k = 0; k < count; k++)
                {
                    float z = (k - (count - 1) * 0.5f) * (r * 2.05f);
                    float y = 0.06f + r + row * r * 1.78f;
                    float dx = Rf(rnd, -0.06f, 0.06f), len = Rf(rnd, 0.46f, 0.52f);
                    var bark = Bark.Lightened(Rf(rnd, -0.1f, 0.08f));
                    b.Cylinder(V(dx - len, y, z), V(dx + len, y, z), r, r, bark, 8, false, false);
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float ex = dx + sx * len;
                        b.Cylinder(V(ex, y, z), V(ex + sx * 0.008f, y, z), r, r * 0.95f, Palette.WoodLight, 8, false, true);
                        b.Cylinder(V(ex + sx * 0.008f, y, z), V(ex + sx * 0.01f, y, z), r * 0.45f, r * 0.45f, Palette.WoodLight.Darkened(0.12f), 8, false, true);
                    }
                }
            }
            // a hatchet stuck in the top log
            float ty = 0.06f + r + 3 * r * 1.78f;
            using (b.PushXf(Rot(Vector3.Right, -25f, V(0.15f, ty + r * 0.6f, 0))))
            {
                b.RoundBox(V(0, 0.04f, 0), V(0.05f, 0.1f, 0.16f), 0.01f, Steel, 1);
                b.Beam(V(0, 0.06f, 0.04f), V(0, 0.08f, 0.42f), 0.04f, 0.035f, Palette.WoodLight);
            }
        }

        static void Campfire(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 32);
            b.Cylinder(V(0, 0, 0), V(0, 0.03f, 0), 0.34f, 0.32f, Ash, 12);
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), V(Mathf.Cos(a) * 0.44f, 0.04f, Mathf.Sin(a) * 0.44f))))
                    b.Ellipsoid(Vector3.Zero, V(0.12f, 0.1f, 0.13f), Palette.Stone.Lightened(Rf(rnd, -0.12f, 0.08f)), 4, 8);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Tau * i / 5 + 0.3f;
                b.Cylinder(V(Mathf.Cos(a) * 0.32f, 0.03f, Mathf.Sin(a) * 0.32f), V(Mathf.Cos(a) * 0.05f, 0.42f, Mathf.Sin(a) * 0.05f), 0.05f, 0.04f, i % 2 == 0 ? Bark : Bark.Darkened(0.15f), 6);
            }
            Flame(b, V(0, 0.04f, 0), 1.5f);
            Flame(b, V(0.12f, 0.04f, -0.08f), 0.9f);
            Flame(b, V(-0.12f, 0.04f, 0.05f), 1.0f);
            b.Use(Mat.Emissive);
            for (int i = 0; i < 6; i++)
                b.Sphere(V(Rf(rnd, -0.22f, 0.22f), 0.04f, Rf(rnd, -0.22f, 0.22f)), Rf(rnd, 0.03f, 0.05f), Ember, 3, 6);
            Plain(b);
        }

        static void BannerPole(MeshBuilder b, int color, int seed)
        {
            var cloth = Pick(color, Palette.Fabric[6]);
            Pat(b, "stone", 0.4f, 0.5f);
            b.RoundBox(V(0, 0.12f, 0), V(0.5f, 0.24f, 0.5f), 0.06f, Palette.Stone);
            Plain(b);
            b.Lathe(Vector3.Zero, new[] { new Vector2(0.15f, 0.24f), new Vector2(0.14f, 0.3f), new Vector2(0.085f, 0.4f), new Vector2(0.075f, 0.5f), new Vector2(0.06f, 2.94f), new Vector2(0.085f, 2.97f), new Vector2(0.085f, 3.0f), new Vector2(0f, 3.0f) }, Palette.WoodDark, 10);
            b.Sphere(V(0, 3.07f, 0), 0.1f, Palette.Gold, 6, 10);
            b.Cylinder(V(-0.42f, 2.78f, -0.07f), V(0.42f, 2.78f, -0.07f), 0.038f, 0.038f, Palette.WoodDark, 8);
            foreach (float sx in new[] { -1f, 1f })
                b.Sphere(V(sx * 0.44f, 2.78f, -0.07f), 0.045f, Palette.Gold, 5, 8);
            using (b.PushXf(V(0, 2.76f, -0.07f)))
            {
                Extrude(b, new[] { new Vector2(-0.36f, 0), new Vector2(0.36f, 0), new Vector2(0.36f, -1.0f), new Vector2(0, -1.22f), new Vector2(-0.36f, -1.0f) }, 0.03f, cloth);
                b.Box(V(0, -0.07f, 0), V(0.72f, 0.05f, 0.034f), Palette.Gold);
                using (b.PushXf(Rot(Vector3.Right, 90f, V(0, -0.52f, 0))))
                    b.Cylinder(V(0, -0.022f, 0), V(0, 0.022f, 0), 0.17f, 0.17f, Palette.Gold, 14);
                using (b.PushXf(Rot(Vector3.Right, 90f, V(0, -0.52f, 0))))
                    b.Cylinder(V(0, -0.026f, 0), V(0, 0.026f, 0), 0.1f, 0.1f, cloth.Lightened(0.25f), 12);
            }
        }

        static void Statue(MeshBuilder b, int color, int seed)
        {
            var st = Pick(color, StatueStone);
            Pat(b, "stone", 0.35f, 0.5f);
            b.RoundBox(V(0, 0.14f, 0), V(1.2f, 0.28f, 1.2f), 0.06f, Palette.Stone);
            b.RoundBox(V(0, 0.58f, 0), V(0.86f, 0.62f, 0.86f), 0.05f, Palette.Stone.Lightened(0.05f));
            b.RoundBox(V(0, 0.94f, 0), V(1.0f, 0.12f, 1.0f), 0.05f, Palette.Stone);
            Plain(b);
            b.RoundBox(V(0, 0.6f, -0.435f), V(0.42f, 0.2f, 0.02f), 0.02f, Palette.Gold, 1);
            // the figure: chunky legs, body, huge head, one arm waving
            float y = 1.0f;
            foreach (float sx in new[] { -1f, 1f })
            {
                b.RoundBox(V(sx * 0.1f, y + 0.08f, -0.03f), V(0.15f, 0.12f, 0.24f), 0.05f, st, 2);
                b.Cylinder(V(sx * 0.1f, y + 0.1f, 0), V(sx * 0.1f, y + 0.32f, 0), 0.07f, 0.07f, st, 8);
            }
            b.RoundBox(V(0, y + 0.52f, 0), V(0.44f, 0.46f, 0.3f), 0.12f, st);
            b.Ellipsoid(V(0, y + 0.3f, 0), V(0.26f, 0.12f, 0.19f), st, 5, 10);
            b.Capsule(V(-0.24f, y + 0.66f, 0), V(-0.3f, y + 0.42f, -0.02f), 0.065f, st, 8);
            b.Capsule(V(0.24f, y + 0.66f, 0), V(0.38f, y + 0.86f, -0.04f), 0.065f, st, 8);
            b.Sphere(V(0.4f, y + 0.92f, -0.05f), 0.08f, st, 5, 8);
            b.RoundBox(V(0, y + 0.98f, 0), V(0.56f, 0.52f, 0.5f), 0.2f, st);
            b.RoundBox(V(0, y + 1.12f, 0.05f), V(0.6f, 0.3f, 0.52f), 0.15f, st.Darkened(0.12f));
            b.RoundBox(V(0, y + 1.14f, -0.2f), V(0.5f, 0.12f, 0.12f), 0.05f, st.Darkened(0.12f));
            b.Sphere(V(0.04f, y + 1.3f, 0.02f), 0.075f, st.Darkened(0.12f), 5, 8);
            foreach (float sx in new[] { -1f, 1f })
                b.Ellipsoid(V(sx * 0.11f, y + 0.98f, -0.25f), V(0.04f, 0.06f, 0.02f), st.Darkened(0.2f), 4, 6);
            b.Tube(new[] { V(-0.07f, y + 0.86f, -0.248f), V(0, y + 0.83f, -0.255f), V(0.07f, y + 0.86f, -0.248f) }, 0.012f, st.Darkened(0.2f), 4, false);
        }

        static void Haystack(MeshBuilder b, int color, int seed)
        {
            var straw = Pick(color, Palette.Straw);
            Pat(b, "thatch", 0.6f);
            b.Ellipsoid(V(0, 0, 0), V(0.68f, 1.45f, 0.68f), straw, 9, 16, 0f);
            b.Ellipsoid(V(0, 0.15f, 0), V(0.72f, 0.4f, 0.72f), straw.Darkened(0.06f), 6, 16, 0f);
            Plain(b);
            b.Cylinder(V(0, 1.38f, 0), V(0.03f, 1.62f, 0.02f), 0.06f, 0.0f, straw.Darkened(0.12f), 6);
            // a pitchfork leaning on it
            var foot = V(0.72f, 0.0f, -0.62f);
            var top = V(0.4f, 1.15f, -0.34f);
            b.Beam(foot, top, 0.04f, 0.04f, Palette.WoodLight);
            using (b.PushXf(new Transform3D(Basis.LookingAt((top - foot).Normalized(), Vector3.Back), top)))
            {
                b.Box(V(0, 0, 0), V(0.22f, 0.03f, 0.03f), Palette.Iron);
                foreach (float x in new[] { -0.1f, 0f, 0.1f })
                    b.Cylinder(V(x, 0, 0), V(x, 0, -0.22f), 0.012f, 0.004f, Palette.Iron, 4);
            }
        }
        // ------------------------------------------------------------------ village life and countryside

        static void FlowerPot(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 40);
            var pot = rnd.Next(3) == 0 ? Clay : Terracotta;
            Pot(b, Vector3.Zero, 0.25f, 0.43f, pot);
            int kind = rnd.Next(3);
            if (kind == 2)
            {
                // a little clipped box tree
                b.Cylinder(V(0, 0.38f, 0), V(0, 0.62f, 0), 0.05f, 0.04f, Palette.WoodDark, 6);
                b.Lump(V(0, 0.8f, 0), 0.25f, Palette.LeafDark.Lightened(0.08f), seed + 1, 1, 0.12f);
                return;
            }
            b.Lump(V(0, 0.48f, 0), 0.21f, Palette.Leaf, seed + 1, 1, 0.16f);
            b.Lump(V(0.12f, 0.45f, 0.08f), 0.15f, Palette.LeafDark, seed + 2, 0, 0.16f);
            b.Lump(V(-0.11f, 0.46f, -0.06f), 0.14f, Palette.Leaf.Lightened(0.06f), seed + 3, 0, 0.16f);
            var fc = color >= 0 ? Pick(color, Palette.Fabric[0]) : FlowerCols[rnd.Next(FlowerCols.Length)];
            for (int i = 0; i < 8; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, 0.2f, 1.2f);
                var dir = V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el));
                var p = V(0, 0.48f, 0) + dir * 0.2f;
                b.Sphere(p, 0.055f, kind == 1 && i % 2 == 0 ? Palette.White : fc, 3, 6);
                b.Sphere(p + dir * 0.03f, 0.022f, Palette.Gold, 3, 5);
            }
        }

        static void PlanterBox(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 41);
            Pat(b, "planks", 0.5f);
            b.RoundBox(V(0, 0.22f, 0), V(1.3f, 0.4f, 0.46f), 0.03f, Palette.Wood);
            Plain(b);
            b.RoundBox(V(0, 0.42f, 0), V(1.36f, 0.05f, 0.52f), 0.02f, Palette.WoodDark, 1);
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.62f, 0.2f, 0), V(0.08f, 0.42f, 0.5f), 0.02f, Palette.WoodDark, 1);
            b.Box(V(0, 0.42f, 0), V(1.2f, 0.03f, 0.36f), Soil);
            var fc = color >= 0 ? Pick(color, Palette.Fabric[0]) : FlowerCols[rnd.Next(FlowerCols.Length)];
            var fc2 = FlowerCols[rnd.Next(FlowerCols.Length)];
            for (int i = 0; i < 6; i++)
            {
                var p = V(-0.5f + i * 0.2f + Rf(rnd, -0.03f, 0.03f), 0.43f, Rf(rnd, -0.06f, 0.06f));
                b.Lump(p + V(0, 0.05f, 0), 0.12f, i % 2 == 0 ? Palette.Leaf : Palette.LeafDark, seed * 7 + i, 0, 0.2f);
                Flower(b, p, Rf(rnd, 0.16f, 0.26f), i % 2 == 0 ? fc : fc2);
            }
        }

        static void CrateStack(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 42);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(Rf(rnd, -6, 6))).Scaled(Vector3.One * 0.86f), V(-0.35f, 0, 0.05f)))) Crate(b, color, seed);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(Rf(rnd, -12, 12))).Scaled(Vector3.One * 0.82f), V(0.37f, 0, -0.06f)))) Crate(b, color, seed + 1);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(Rf(rnd, 10, 30))).Scaled(Vector3.One * 0.8f), V(0.02f, 0.66f, 0.02f)))) Crate(b, color, seed + 2);
            if (rnd.Next(2) == 0) ProduceCrate(b, V(0.05f, 1.28f, 0), 0.4f, 0.3f, rnd.Next(2) == 0 ? Apple : Cabbage, 0.06f, rnd);
        }

        static void BarrelGroup(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 43);
            using (b.PushXf(V(-0.46f, 0, 0.05f), Rf(rnd, 0, 90f))) Barrel(b, color, seed);
            using (b.PushXf(V(0.46f, 0, -0.02f), Rf(rnd, 0, 90f))) Barrel(b, color, seed + 1);
            // one lying across the two
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(Rf(rnd, -8, 8))) * new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(0.49f, 1.36f, 0.02f)))) Barrel(b, color, seed + 2);
            // a little keg in front
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Rf(rnd, 0, 3f)).Scaled(Vector3.One * 0.55f), V(1.05f, 0, -0.35f)))) Barrel(b, color, seed + 3);
        }

        static void Basket(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 44);
            var wicker = Palette.Hex("#c8915e");
            Pat(b, "thatch", 0.25f);
            b.Cylinder(V(0, 0, 0), V(0, 0.26f, 0), 0.2f, 0.27f, wicker, 12);
            Plain(b);
            Ring(b, V(0, 0.26f, 0), 0.27f, 0.025f, wicker.Darkened(0.15f), 14, 5);
            b.Tube(new[] { V(-0.25f, 0.26f, 0), V(-0.2f, 0.48f, 0), V(0, 0.56f, 0), V(0.2f, 0.48f, 0), V(0.25f, 0.26f, 0) }, 0.018f, wicker.Darkened(0.2f), 5, false);
            int kind = color >= 0 ? color % 3 : rnd.Next(3);
            if (kind == 0) FruitPile(b, V(0, 0.18f, 0), 0.2f, 0.075f, Apple, rnd, 9);
            else if (kind == 1) { Loaf(b, V(-0.06f, 0.22f, 0), 20f, 0.9f); Loaf(b, V(0.08f, 0.24f, 0.05f), -30f, 0.85f); }
            else FruitPile(b, V(0, 0.18f, 0), 0.2f, 0.08f, Palette.Hex("#7d5bc9"), rnd, 9);
        }

        static void Pumpkin1(MeshBuilder b, Vector3 p, float s, Color c)
        {
            b.Ellipsoid(p + V(0, 0.15f * s, 0), V(0.24f, 0.16f, 0.24f) * s, c, 6, 12);
            b.Ellipsoid(p + V(0, 0.15f * s, 0), V(0.12f, 0.165f, 0.255f) * s, c.Darkened(0.08f), 5, 10);
            b.Ellipsoid(p + V(0, 0.15f * s, 0), V(0.255f, 0.165f, 0.12f) * s, c.Darkened(0.05f), 5, 10);
            b.Cylinder(p + V(0, 0.28f * s, 0), p + V(0.03f * s, 0.38f * s, 0.02f * s), 0.035f * s, 0.025f * s, Palette.Hex("#6b8a3a"), 6);
        }

        static void PumpkinPile(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 45);
            var c = Pick(color, Pumpkin);
            Pumpkin1(b, V(-0.22f, 0, 0.1f), 1.3f, c);
            Pumpkin1(b, V(0.26f, 0, -0.05f), 1.05f, c.Lightened(0.06f));
            Pumpkin1(b, V(0.05f, 0, -0.38f), 0.85f, rnd.Next(3) == 0 ? Palette.Hex("#f4e3b0") : c.Darkened(0.05f));
            Pumpkin1(b, V(0.02f, 0.32f, 0.02f), 0.8f, c.Lightened(0.1f));
            b.Ellipsoid(V(0.38f, 0.02f, 0.3f), V(0.2f, 0.03f, 0.16f), Palette.LeafDark, 3, 7);
        }

        static void LaundryLine(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 46);
            float half = 2.05f, top = 1.78f;
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Cylinder(V(sx * half, 0, 0), V(sx * half, top + 0.1f, 0), 0.075f, 0.06f, Palette.Wood, 8);
                b.Sphere(V(sx * half, top + 0.13f, 0), 0.075f, Palette.WoodDark, 5, 8);
                b.Beam(V(sx * half, top, -0.24f), V(sx * half, top, 0.24f), 0.08f, 0.08f, Palette.Wood);
            }
            var path = new List<Vector3>();
            float Sag(float x) => top - 0.22f * (1f - (x / half) * (x / half));
            for (int i = 0; i <= 12; i++)
            {
                float x = -half + i * (2 * half / 12);
                path.Add(V(x, Sag(x), 0));
            }
            b.Tube(path, 0.012f, Palette.White, 4, false);
            float cx = -half + 0.35f;
            while (cx < half - 0.4f)
            {
                int kind = rnd.Next(4);
                var c = Palette.Fabric[rnd.Next(Palette.Fabric.Length)];
                float w = kind switch { 0 => 0.8f, 1 => 0.5f, 2 => 0.22f, _ => 0.6f };
                float x = cx + w * 0.5f;
                float y = Sag(x);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Rf(rnd, -0.04f, 0.04f)), V(x, y, 0))))
                {
                    switch (kind)
                    {
                        case 0: // a sheet
                            b.Box(V(0, -0.38f, 0), V(w, 0.76f, 0.02f), rnd.Next(2) == 0 ? Palette.White : c.Lightened(0.35f));
                            break;
                        case 1: // a shirt
                            b.RoundBox(V(0, -0.27f, 0), V(0.34f, 0.5f, 0.04f), 0.03f, c, 1);
                            foreach (float sx in new[] { -1f, 1f })
                                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, sx * 0.5f), V(sx * 0.2f, -0.08f, 0))))
                                    b.RoundBox(V(sx * 0.06f, -0.1f, 0), V(0.12f, 0.28f, 0.035f), 0.02f, c, 1);
                            break;
                        case 2: // socks
                            foreach (float sx in new[] { -0.05f, 0.06f })
                            {
                                b.RoundBox(V(sx, -0.12f, 0), V(0.07f, 0.24f, 0.04f), 0.02f, c, 1);
                                b.RoundBox(V(sx + 0.03f, -0.23f, 0), V(0.12f, 0.06f, 0.045f), 0.02f, c, 1);
                            }
                            break;
                        default: // trousers / a dress
                            Frustum4(b, V(0, -0.65f, 0), w * 0.5f, 0.025f, V(0, -0.02f, 0), w * 0.36f, 0.02f, c);
                            break;
                    }
                    // pegs
                    foreach (float sx in new[] { -w * 0.4f, w * 0.4f })
                        b.Box(V(sx, 0.01f, 0), V(0.025f, 0.07f, 0.035f), Palette.WoodLight);
                }
                cx += w + Rf(rnd, 0.1f, 0.25f);
            }
            // a basket of washing below
            using (b.PushXf(V(half - 0.55f, 0, 0.35f), Rf(rnd, 0, 60f)))
            {
                b.Cylinder(V(0, 0, 0), V(0, 0.22f, 0), 0.24f, 0.3f, Palette.Hex("#c8915e"), 12);
                b.Ellipsoid(V(0, 0.22f, 0), V(0.27f, 0.08f, 0.27f), Palette.White, 4, 10, 0f);
            }
        }

        static void Wheelbarrow(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 47);
            var wood = Pick(color, Palette.Wood);
            // the tray: wider at the top, with a capped rim; round shafts to the grips, sturdy legs, a tyred wheel
            Frustum4(b, V(0, 0.32f, 0.05f), 0.26f, 0.32f, V(0, 0.62f, 0.02f), 0.38f, 0.48f, wood);
            b.Box(V(0, 0.63f, 0.02f), V(0.7f, 0.02f, 0.9f), wood.Darkened(0.35f));
            foreach (float sx in new[] { -1f, 1f })
                b.RoundBox(V(sx * 0.38f, 0.63f, 0.02f), V(0.07f, 0.06f, 1.02f), 0.025f, wood.Darkened(0.2f), 1);
            foreach (float sz in new[] { -1f, 1f })
                b.RoundBox(V(0, 0.63f, 0.02f + sz * 0.48f), V(0.83f, 0.06f, 0.07f), 0.025f, wood.Darkened(0.2f), 1);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), V(0, 0.22f, -0.55f))))
                Wheel(b, 0.2f, 0.045f, 6, Palette.WoodDark, Palette.Wood, 0.12f, tyre: true);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Capsule(V(sx * 0.12f, 0.24f, -0.55f), V(sx * 0.3f, 0.52f, 0.82f), 0.04f, Palette.WoodLight, 8);
                b.Capsule(V(sx * 0.3f, 0.52f, 0.82f), V(sx * 0.31f, 0.54f, 0.98f), 0.048f, Palette.WoodDark, 8);
                b.Beam(V(sx * 0.23f, 0.36f, 0.35f), V(sx * 0.26f, 0f, 0.44f), 0.075f, 0.075f, Palette.WoodDark);
            }
            switch (rnd.Next(3))
            {
                case 0: b.Ellipsoid(V(0, 0.6f, 0.02f), V(0.33f, 0.12f, 0.42f), Soil.Lightened(0.05f), 4, 10, 0f); break;
                case 1:
                    Pat(b, "thatch", 0.4f);
                    b.Ellipsoid(V(0, 0.6f, 0.02f), V(0.36f, 0.22f, 0.45f), Palette.Straw, 5, 10, 0f);
                    Plain(b);
                    break;
                default:
                    b.Ellipsoid(V(0, 0.6f, 0.02f), V(0.33f, 0.05f, 0.42f), Soil, 3, 10, 0f);
                    Pumpkin1(b, V(-0.08f, 0.58f, 0.1f), 0.8f, Pumpkin);
                    Pumpkin1(b, V(0.12f, 0.58f, -0.15f), 0.65f, Pumpkin.Lightened(0.05f));
                    break;
            }
        }

        static void ChoppingBlock(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 48);
            b.Cylinder(V(0, 0, 0), V(0, 0.44f, 0), 0.32f, 0.29f, Bark, 12);
            b.Cylinder(V(0, 0.44f, 0), V(0, 0.45f, 0), 0.27f, 0.27f, Palette.WoodLight, 12, false, true);
            Ring(b, V(0, 0.452f, 0), 0.14f, 0.008f, Palette.Wood, 12, 3);
            // the axe, stuck in the top
            using (b.PushXf(Rot(Vector3.Back, -20f, V(0.05f, 0.47f, 0))))
            {
                b.RoundBox(V(0, 0.04f, 0), V(0.05f, 0.12f, 0.18f), 0.01f, Steel, 1);
                b.Beam(V(0, 0.07f, 0.06f), V(0, 0.1f, 0.62f), 0.045f, 0.04f, Palette.WoodLight);
            }
            // split logs and chips around it
            for (int i = 0; i < 4; i++)
            {
                float a = Rf(rnd, 0, Mathf.Tau), d = Rf(rnd, 0.45f, 0.6f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, a) * new Basis(Vector3.Forward, Rf(rnd, -0.2f, 0.2f)), V(Mathf.Cos(a) * d, 0.07f, Mathf.Sin(a) * d))))
                {
                    Extrude(b, new[] { new Vector2(-0.09f, -0.07f), new Vector2(0.09f, -0.07f), new Vector2(0, 0.09f) }, 0.42f, Palette.WoodLight.Lightened(0.05f));
                    b.Box(V(0, -0.068f, 0), V(0.17f, 0.012f, 0.42f), Bark);
                }
            }
            for (int i = 0; i < 9; i++)
                b.Box(V(Rf(rnd, -0.6f, 0.6f), 0.01f, Rf(rnd, -0.6f, 0.6f)), V(Rf(rnd, 0.04f, 0.08f), 0.015f, Rf(rnd, 0.02f, 0.05f)), Palette.WoodLight);
        }

        static void StoneWall(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 49);
            var st = Pick(color, Palette.Stone);
            float y = 0;
            float[] hs = { 0.32f, 0.28f, 0.24f };
            for (int row = 0; row < 3; row++)
            {
                float h = hs[row], depth = 0.56f - row * 0.06f;
                float x = -0.76f + (row % 2) * 0.18f;
                while (x < 0.74f)
                {
                    float w = Mathf.Min(Rf(rnd, 0.3f, 0.5f), 0.76f - x);
                    if (w > 0.08f)
                        b.RoundBox(V(x + w * 0.5f, y + h * 0.5f, Rf(rnd, -0.02f, 0.02f)), V(w - 0.02f, h - 0.02f, depth), 0.06f, st.Lightened(Rf(rnd, -0.12f, 0.1f)), 1);
                    x += w;
                }
                y += h;
            }
            // a mossy cap and a weed
            if (rnd.Next(2) == 0) b.Ellipsoid(V(Rf(rnd, -0.4f, 0.4f), y, 0), V(0.25f, 0.06f, 0.2f), Palette.Hex("#7fb05a"), 3, 7, 0f);
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Tau * k / 3;
                var p = V(Rf(rnd, -0.6f, 0.6f), 0, -0.3f);
                b.Cylinder(p, p + V(Mathf.Cos(a) * 0.05f, 0.18f, -0.05f), 0.03f, 0.004f, Palette.Leaf, 4, false, false);
            }
        }

        static void LogBench(MeshBuilder b, int color, int seed)
        {
            foreach (float sx in new[] { -0.75f, 0.75f })
            {
                b.Cylinder(V(sx, 0, 0), V(sx, 0.3f, 0), 0.2f, 0.18f, Bark, 10);
                b.Cylinder(V(sx, 0.3f, 0), V(sx, 0.305f, 0), 0.16f, 0.16f, Palette.WoodLight, 10, false, true);
            }
            b.Cylinder(V(-1.05f, 0.44f, 0), V(1.05f, 0.44f, 0), 0.2f, 0.2f, Bark, 10, false, false);
            foreach (float sx in new[] { -1f, 1f })
                b.Cylinder(V(sx * 1.05f, 0.44f, 0), V(sx * 1.06f, 0.44f, 0), 0.2f, 0.2f, Palette.WoodLight, 10, false, true);
            b.Box(V(0, 0.6f, 0), V(2.1f, 0.04f, 0.26f), Palette.WoodLight);
        }

        static void ChickenCoop(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight);
            var roof = Palette.RoofPaint[(seed & 0x7fffffff) % 3 == 0 ? 0 : 5];
            float cx = -0.35f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(cx + sx * 0.58f, 0.22f, sz * 0.4f), V(0.13f, 0.44f, 0.13f), 0.04f, Palette.WoodDark, 2);
            Pat(b, "planks", 0.5f);
            b.Box(V(cx, 0.82f, 0), V(1.3f, 0.76f, 0.9f), wood);
            Plain(b);
            b.Box(V(cx, 0.45f, 0), V(1.36f, 0.06f, 0.96f), Palette.WoodDark);
            // gable roof
            Pat(b, "shingles", 0.4f);
            foreach (float sz in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Right, sz * 32f, V(cx, 1.38f, sz * 0.3f))))
                    b.RoundBox(Vector3.Zero, V(1.5f, 0.06f, 0.72f), 0.02f, roof, 1);
            Plain(b);
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), V(cx + sx * 0.64f, 0, 0))))
                    Extrude(b, new[] { new Vector2(-0.45f, 1.2f), new Vector2(0.45f, 1.2f), new Vector2(0, 1.5f) }, 0.04f, wood);
            // the door hole, a nest box, the ramp
            b.Ellipsoid(V(cx + 0.35f, 0.72f, -0.455f), V(0.13f, 0.17f, 0.01f), Palette.Ink, 4, 10);
            b.RoundBox(V(cx - 0.8f, 0.8f, 0), V(0.32f, 0.36f, 0.6f), 0.03f, wood.Darkened(0.08f), 1);
            using (b.PushXf(Rot(Vector3.Right, -55f, V(cx + 0.35f, 0.28f, -0.72f))))
            {
                b.Box(Vector3.Zero, V(0.32f, 0.03f, 0.65f), Palette.Wood);
                for (int i = 0; i < 4; i++) b.Box(V(0, 0.025f, -0.24f + i * 0.16f), V(0.32f, 0.025f, 0.03f), Palette.WoodDark);
            }
            // straw and a feed bowl
            Pat(b, "thatch", 0.4f);
            b.Ellipsoid(V(cx, 0, 0.1f), V(0.7f, 0.06f, 0.5f), Palette.Straw, 3, 10, 0f);
            Plain(b);
            b.Cylinder(V(0.75f, 0, 0.1f), V(0.75f, 0.1f, 0.1f), 0.16f, 0.19f, Palette.Iron.Lightened(0.2f), 10);
            b.Cylinder(V(0.75f, 0.09f, 0.1f), V(0.75f, 0.1f, 0.1f), 0.16f, 0.16f, Palette.Straw.Darkened(0.1f), 10, false, true);
        }

        static void WheatStook(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 50);
            var straw = Pick(color, Palette.Straw);
            int n = 6;
            Pat(b, "thatch", 0.3f);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n + Rf(rnd, -0.15f, 0.15f);
                var foot = V(Mathf.Cos(a) * 0.32f, 0, Mathf.Sin(a) * 0.32f);
                var top = V(Mathf.Cos(a) * 0.08f, 0.95f, Mathf.Sin(a) * 0.08f);
                b.Cylinder(foot, top, 0.11f, 0.07f, straw.Darkened(Rf(rnd, 0f, 0.1f)), 7);
                b.Ellipsoid(top + V(Mathf.Cos(a) * 0.04f, 0.08f, Mathf.Sin(a) * 0.04f), V(0.11f, 0.17f, 0.11f), straw.Lightened(0.06f), 4, 7);
            }
            Plain(b);
            b.Cylinder(V(0, 0.55f, 0), V(0, 0.62f, 0), 0.24f, 0.22f, Rope, 10, false, false);
        }

        static void Tent(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 51);
            var c1 = Pick(color, Palette.Fabric[(seed & 0x7fffffff) % 4 == 0 ? 6 : (seed & 0x7fffffff) % 4 == 1 ? 3 : (seed & 0x7fffffff) % 4 == 2 ? 1 : 0]);
            var c2 = Palette.White;
            float h = 1.35f, eave = 2.05f, apex = 2.85f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.Cylinder(V(sx * h, 0, sz * h), V(sx * h, eave + 0.05f, sz * h), 0.07f, 0.06f, Palette.WoodDark, 8);
            b.Cylinder(V(0, eave, 0), V(0, apex + 0.25f, 0), 0.06f, 0.05f, Palette.WoodDark, 8);
            b.Sphere(V(0, apex + 0.28f, 0), 0.08f, Palette.Gold, 5, 8);
            b.Sphere(V(0, apex + 0.28f, 0), 0.07f, Palette.Gold, 5, 8);
            // the striped pyramid roof, both sides
            var corners = new[] { V(-h - 0.1f, eave, -h - 0.1f), V(h + 0.1f, eave, -h - 0.1f), V(h + 0.1f, eave, h + 0.1f), V(-h - 0.1f, eave, h + 0.1f) };
            var top = V(0, apex, 0);
            int stripes = 6;
            for (int s2 = 0; s2 < 4; s2++)
            {
                var A = corners[s2]; var B = corners[(s2 + 1) % 4];
                var outward = ((A + B) * 0.5f - V(0, eave, 0)).Normalized();
                for (int i = 0; i < stripes; i++)
                {
                    var p0 = A.Lerp(B, (float)i / stripes); var p1 = A.Lerp(B, (float)(i + 1) / stripes);
                    var n = (p1 - p0).Cross(top - p0).Normalized();
                    if (n.Dot(outward + Vector3.Up) < 0) n = -n;
                    var col = i % 2 == 0 ? c1 : c2;
                    b.Triangle(p0, p1, top, col, n);
                    b.Triangle(p0, p1, top, col.Darkened(0.25f), -n);
                }
                // scalloped valance
                for (int i = 0; i < stripes; i++)
                {
                    var m = A.Lerp(B, (i + 0.5f) / stripes);
                    var along = (B - A).Normalized();
                    var basis = new Basis(along, Vector3.Up, along.Cross(Vector3.Up));
                    using (b.PushXf(new Transform3D(basis, m + V(0, -0.02f, 0))))
                        b.Ellipsoid(Vector3.Zero, V((B - A).Length() / stripes * 0.5f, 0.16f, 0.02f), i % 2 == 0 ? c1 : c2, 4, 10);
                }
            }
            // a trestle table of goods
            b.RoundBox(V(0, 0.8f, -0.55f), V(2.1f, 0.07f, 0.7f), 0.02f, Palette.WoodLight);
            foreach (float sx in new[] { -0.85f, 0.85f })
                b.Box(V(sx, 0.4f, -0.55f), V(0.08f, 0.8f, 0.6f), Palette.Wood);
            for (int i = 0; i < 4; i++)
                b.Box(V(-0.785f + i * 0.523f, 0.66f, -0.905f), V(0.523f, 0.24f, 0.02f), i % 2 == 0 ? c1 : c2);
            var goods = new (Color c, float r)[] { (Apple, 0.06f), (Palette.Fabric[1], 0.065f), (Cabbage, 0.09f), (Palette.Hex("#7d5bc9"), 0.05f), (Palette.Hex("#f6cf5a"), 0.07f) };
            foreach (float x in new[] { -0.6f, 0.05f, 0.65f })
            {
                if (rnd.Next(4) == 0) { Cheese(b, V(x - 0.1f, 0.835f, -0.55f)); Cheese(b, V(x + 0.12f, 0.835f, -0.5f), 0.1f); continue; }
                var (c, r) = goods[rnd.Next(goods.Length)];
                ProduceCrate(b, V(x, 0.835f, -0.55f), 0.5f, 0.42f, c, r, rnd);
            }
            using (b.PushXf(V(0.9f, 0, 0.6f), Rf(rnd, 0, 90f))) Barrel(b, -1, seed);
            Sack(b, V(-0.85f, 0, 0.55f), 0.9f, Burlap);
        }

        static void NoticeBoard(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 52);
            foreach (float sx in new[] { -1f, 1f })
                {
                b.RoundBox(V(sx * 0.9f, 1.0f, 0), V(0.17f, 2.0f, 0.17f), 0.05f, Palette.WoodDark, 2);
                b.RoundBox(V(sx * 0.9f, 0.06f, 0), V(0.26f, 0.12f, 0.26f), 0.04f, Palette.Stone, 2);
            }
            Pat(b, "boards", 0.6f);
            b.Box(V(0, 1.25f, 0), V(1.7f, 1.0f, 0.06f), Palette.WoodLight);
            Plain(b);
            b.Box(V(0, 1.77f, 0), V(1.8f, 0.06f, 0.1f), Palette.WoodDark);
            b.Box(V(0, 0.73f, 0), V(1.8f, 0.06f, 0.1f), Palette.WoodDark);
            Pat(b, "shingles", 0.4f);
            foreach (float sz in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Right, sz * 30f, V(0, 2.0f, sz * 0.17f))))
                    b.RoundBox(Vector3.Zero, V(2.1f, 0.05f, 0.4f), 0.02f, Pick(color, Palette.RoofPaint[0]), 1);
            Plain(b);
            for (int i = 0; i < 6; i++)
            {
                var p = V(Rf(rnd, -0.65f, 0.65f), Rf(rnd, 0.95f, 1.55f), -0.04f - i * 0.002f);
                var col = rnd.Next(3) == 0 ? Palette.Hex("#f6e7c1") : Palette.White;
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Rf(rnd, -0.15f, 0.15f)), p)))
                {
                    var sz = V(Rf(rnd, 0.22f, 0.34f), Rf(rnd, 0.26f, 0.38f), 0.008f);
                    b.Box(Vector3.Zero, sz, col);
                    for (int l = 0; l < 3; l++) b.Box(V(0, sz.Y * 0.25f - l * 0.06f, -0.005f), V(sz.X * 0.7f, 0.012f, 0.004f), Palette.Ink.Lightened(0.3f));
                    b.Sphere(V(0, sz.Y * 0.42f, -0.01f), 0.018f, Palette.Fabric[rnd.Next(3)], 3, 5);
                }
            }
        }

        static void Shrine(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 53);
            Pat(b, "stone", 0.4f, 0.5f);
            b.RoundBox(V(0, 0.16f, 0), V(0.62f, 0.32f, 0.62f), 0.06f, Palette.Stone);
            Plain(b);
            b.RoundBox(V(0, 0.75f, 0), V(0.21f, 0.9f, 0.21f), 0.06f, Palette.Wood, 2);
            // the little house
            b.RoundBox(V(0, 1.4f, 0.02f), V(0.5f, 0.06f, 0.4f), 0.02f, Palette.WoodDark, 1);
            foreach (float sx in new[] { -1f, 1f })
                b.Box(V(sx * 0.22f, 1.62f, 0.02f), V(0.05f, 0.4f, 0.36f), Palette.Wood);
            b.Box(V(0, 1.62f, 0.19f), V(0.44f, 0.4f, 0.04f), Palette.Wood.Darkened(0.2f));
            var roof = Pick(color, Palette.RoofPaint[1]);
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Back, -sx * 38f, V(sx * 0.15f, 1.92f, 0.02f))))
                    b.RoundBox(Vector3.Zero, V(0.4f, 0.05f, 0.5f), 0.02f, roof, 1);
            b.Sphere(V(0, 2.06f, 0.02f), 0.04f, Palette.Gold, 4, 6);
            // a small figure and two candles that glow at night
            b.Ellipsoid(V(0, 1.55f, 0.06f), V(0.07f, 0.12f, 0.06f), Palette.Hex("#c9dcef"), 5, 8);
            b.Sphere(V(0, 1.71f, 0.06f), 0.05f, Palette.Hex("#f4e6c8"), 5, 8);
            foreach (float sx in new[] { -0.13f, 0.13f })
            {
                b.Cylinder(V(sx, 1.43f, -0.08f), V(sx, 1.52f, -0.08f), 0.022f, 0.022f, Palette.White, 6);
                b.Use(Mat.NightGlow);
                b.Ellipsoid(V(sx, 1.55f, -0.08f), V(0.018f, 0.03f, 0.018f), Palette.Glass, 3, 5);
                Plain(b);
            }
            // flowers at its foot
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Tau * i / 4 + 0.4f;
                Flower(b, V(Mathf.Cos(a) * 0.42f, 0, Mathf.Sin(a) * 0.42f), Rf(rnd, 0.18f, 0.28f), FlowerCols[rnd.Next(FlowerCols.Length)]);
            }
            b.Sphere(V(0.3f, 0.36f, -0.2f), 0.06f, Palette.Fabric[0], 3, 6);
        }

        static void Milestone(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 54);
            var st = Pick(color, Palette.Stone.Lightened(0.05f));
            b.RoundBox(V(0, 0.28f, 0), V(0.42f, 0.56f, 0.26f), 0.08f, st, 2);
            b.Ellipsoid(V(0, 0.56f, 0), V(0.21f, 0.14f, 0.13f), st, 5, 10, 0f);
            b.Box(V(0, 0.42f, -0.132f), V(0.2f, 0.035f, 0.01f), Palette.StoneDark);
            b.Box(V(0, 0.32f, -0.132f), V(0.12f, 0.035f, 0.01f), Palette.StoneDark);
            b.Ellipsoid(V(0.08f, 0.62f, 0.02f), V(0.12f, 0.05f, 0.09f), Palette.Hex("#7fb05a"), 3, 6, 0f);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4 + Rf(rnd, 0, 1f);
                var p = V(Mathf.Cos(a) * 0.25f, 0, Mathf.Sin(a) * 0.2f);
                b.Cylinder(p, p + V(Mathf.Cos(a) * 0.06f, 0.2f, Mathf.Sin(a) * 0.06f), 0.03f, 0.004f, Palette.Leaf, 4, false, false);
            }
        }

        /// <summary>The inside of an open elliptic bowl: a band from (rx0, rz0) at y0 up to (rx1, rz1) at y1, normals inward.</summary>
        static void InnerEllipse(MeshBuilder b, float y0, float rx0, float rz0, float y1, float rx1, float rz1, Color c, int seg = 18)
        {
            int baseIdx = -1;
            for (int j = 0; j <= seg; j++)
            {
                float p = Mathf.Tau * j / seg;
                var d0 = V(Mathf.Cos(p) * rx0, y0, Mathf.Sin(p) * rz0);
                var d1 = V(Mathf.Cos(p) * rx1, y1, Mathf.Sin(p) * rz1);
                var n = -V(Mathf.Cos(p) / rx1, 0, Mathf.Sin(p) / rz1).Normalized();
                int v = b.Vert(d0, n, c, Vector2.Zero);
                b.Vert(d1, n, c, Vector2.Zero);
                if (baseIdx < 0) baseIdx = v;
            }
            for (int j = 0; j < seg; j++)
            {
                int v0 = baseIdx + j * 2, v1 = v0 + 1, v2 = v0 + 2, v3 = v0 + 3;
                b.Tri(v0, v2, v3);
                b.Tri(v0, v3, v1);
            }
        }

        static void Rowboat(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 55);
            var hull = Pick(color, Palette.Hex((seed & 0x7fffffff) % 3 == 0 ? "#4f6bd8" : (seed & 0x7fffffff) % 3 == 1 ? "#d9553f" : "#3f9a6a"));
            float rx = 0.62f, ry = 0.46f, rz = 1.42f, top = 0.5f;
            // the outer hull: an upside-down dome (a bowl)
            using (b.PushXf(Rot(Vector3.Right, 180f, V(0, top, 0))))
            {
                Pat(b, "planks", 0.5f);
                b.Ellipsoid(Vector3.Zero, V(rx, ry, rz), hull, 7, 18, 0f);
                Plain(b);
            }
            // a white stripe under the rim, the inside, the floor, the rim
            using (b.PushXf(new Transform3D(Basis.Identity.Scaled(V(rx + 0.012f, 1f, rz + 0.012f)), Vector3.Zero)))
                b.Cylinder(V(0, top - 0.11f, 0), V(0, top - 0.04f, 0), 1f, 1f, Palette.White, 20, false, false);
            InnerEllipse(b, top - 0.3f, rx * 0.72f, rz * 0.78f, top, rx - 0.02f, rz - 0.02f, Palette.WoodLight.Darkened(0.05f));
            FlatRound(b, V(0, top - 0.29f, 0), rx * 1.4f, rz * 1.5f, 0.35f, 0.02f, Palette.WoodLight.Darkened(0.12f));
            var rim = new List<Vector3>();
            for (int j = 0; j <= 24; j++) { float p = Mathf.Tau * j / 24; rim.Add(V(Mathf.Cos(p) * rx, top, Mathf.Sin(p) * rz)); }
            b.Tube(rim, 0.035f, Palette.WoodDark, 5, false);
            // seats and oars
            foreach (float z in new[] { -0.45f, 0.4f })
                b.Box(V(0, top - 0.08f, z), V(rx * 1.75f, 0.05f, 0.24f), Palette.WoodLight);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Beam(V(sx * 0.3f, top - 0.04f, -0.9f), V(sx * 0.2f, top + 0.02f, 0.8f), 0.04f, 0.04f, Palette.WoodLight);
                using (b.PushXf(V(sx * 0.31f, top - 0.04f, -0.95f), Rf(rnd, -5, 5)))
                    b.RoundBox(Vector3.Zero, V(0.14f, 0.03f, 0.36f), 0.012f, Palette.WoodLight.Lightened(0.05f), 1);
            }
            // a mooring rope coil at the bow
            Ring(b, V(0, top - 0.22f, -1.0f), 0.09f, 0.025f, Rope, 10, 4);
        }

        static void FishingGear(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 56);
            // a bucket with a fish tail sticking out
            b.Cylinder(V(-0.25f, 0, 0.1f), V(-0.25f, 0.3f, 0.1f), 0.15f, 0.18f, Palette.Wood, 12);
            Hoop(b, V(-0.25f, 0.08f, 0.1f), 0.16f, 0.03f, Palette.Iron, 12);
            Hoop(b, V(-0.25f, 0.24f, 0.1f), 0.175f, 0.03f, Palette.Iron, 12);
            b.Cylinder(V(-0.25f, 0.27f, 0.1f), V(-0.25f, 0.28f, 0.1f), 0.16f, 0.16f, WaterDeep, 12, false, true);
            var fish = Palette.Hex("#9fb4c9");
            using (b.PushXf(Rot(Vector3.Forward, 70f, V(-0.22f, 0.33f, 0.12f))))
            {
                b.Ellipsoid(Vector3.Zero, V(0.05f, 0.12f, 0.03f), fish, 4, 8);
                b.Ellipsoid(V(0, 0.14f, 0), V(0.06f, 0.04f, 0.012f), fish.Darkened(0.1f), 3, 6);
            }
            // the rod on a forked stick, its line drifting off
            b.Beam(V(0.25f, 0, -0.1f), V(0.25f, 0.45f, -0.1f), 0.04f, 0.04f, Palette.WoodDark);
            var butt = V(0.15f, 0.02f, 0.45f);
            var tip = V(0.38f, 1.2f, -1.6f);
            b.Cylinder(butt, tip, 0.025f, 0.008f, Palette.WoodLight, 6);
            b.Cylinder(butt.Lerp(tip, 0.08f), butt.Lerp(tip, 0.14f), 0.04f, 0.04f, Palette.Iron, 8);
            b.Tube(new[] { tip, tip + V(0, -0.4f, -0.3f), tip + V(0, -1.0f, -0.5f) }, 0.004f, Palette.White, 3, false);
            // a little fish basket
            b.RoundBox(V(0.1f, 0.12f, 0.45f), V(0.32f, 0.24f, 0.22f), 0.04f, Palette.Hex("#c8915e"), 2);
            for (int i = 0; i < 2; i++)
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Rf(rnd, -0.4f, 0.4f)) * new Basis(Vector3.Forward, Mathf.Pi * 0.5f), V(0.05f + i * 0.1f, 0.25f, 0.45f))))
                    b.Ellipsoid(Vector3.Zero, V(0.04f, 0.12f, 0.03f), fish.Lightened(i * 0.08f), 4, 8);
        }
        static void CampTent(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 57);
            var canvas = Pick(color, Palette.Hex((seed & 0x7fffffff) % 2 == 0 ? "#e8dcc0" : "#d9a35a"));
            float hw = 1.05f, h = 1.45f, half = 1.25f;
            // an A-frame: two sloped canvas sheets along z, a ridge pole, open at the front (-z) with flaps tied back
            foreach (float sx in new[] { -1f, 1f })
            {
                var a = V(sx * hw, 0.02f, -half); var bb = V(sx * hw, 0.02f, half);
                var c = V(0, h, half); var d = V(0, h, -half);
                var n = V(sx * h, hw, 0).Normalized();
                b.Quad(a, bb, c, d, canvas, n);
                b.Quad(a, bb, c, d, canvas.Darkened(0.3f), -n);
                b.Beam(V(sx * hw * 0.5f, h * 0.5f + 0.01f, -half), V(sx * hw * 0.5f, h * 0.5f + 0.01f, half), 0.02f, 0.04f, canvas.Darkened(0.12f));
            }
            // the back wall
            b.Triangle(V(-hw, 0.02f, half), V(hw, 0.02f, half), V(0, h, half), canvas.Darkened(0.05f), V(0, 0, 1));
            b.Triangle(V(-hw, 0.02f, half), V(hw, 0.02f, half), V(0, h, half), canvas.Darkened(0.35f), V(0, 0, -1));
            b.Cylinder(V(0, h + 0.03f, -half - 0.15f), V(0, h + 0.03f, half + 0.15f), 0.045f, 0.045f, Palette.WoodDark, 8);
            foreach (float z in new[] { -half - 0.12f, half + 0.12f })
                b.Cylinder(V(0, 0, z), V(0, h + 0.1f, z), 0.055f, 0.045f, Palette.WoodDark, 8);
            // guy ropes and pegs
            foreach (float z in new[] { -half - 0.12f, half + 0.12f })
            {
                var top = V(0, h + 0.05f, z);
                var peg = V(0, 0, z + Mathf.Sign(z) * 0.9f);
                b.Cylinder(top, peg, 0.008f, 0.008f, Rope, 3, false, false);
                b.Box(peg + V(0, 0.05f, 0), V(0.04f, 0.1f, 0.04f), Palette.WoodLight);
            }
            // a bedroll peeking out
            b.Cylinder(V(-0.3f, 0.12f, -half + 0.2f), V(0.3f, 0.12f, -half + 0.2f), 0.11f, 0.11f, Palette.Fabric[rnd.Next(Palette.Fabric.Length)], 10);
        }

        // ------------------------------------------------------------------ the pig pen

        /// <summary>A lean-to for the pigs: plank walls on three sides, a thatched roof sloping down to the back, straw
        /// inside, open at the front (-z).</summary>
        static void PigSty(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.Wood);
            float hw = 1.25f, hd = 1.0f, hFront = 1.45f, hBack = 1.05f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    float h = sz < 0 ? hFront : hBack;
                    b.RoundBox(V(sx * hw, h * 0.5f, sz * hd), V(0.19f, h, 0.19f), 0.055f, Palette.WoodDark, 2);
                }
            Pat(b, "planks", 0.5f);
            b.Box(V(0, hBack * 0.5f, hd), V(hw * 2f, hBack, 0.08f), wood);
            Plain(b);
            // the sides, their tops along the roof (a polygon in the side's plane: x here is -z there)
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), V(sx * hw, 0, 0))))
                {
                    Extrude(b, new[] { new Vector2(-hd, 0.02f), new Vector2(hd, 0.02f), new Vector2(hd, hFront - 0.06f), new Vector2(-hd, hBack - 0.06f) }, 0.08f, wood.Darkened(0.06f));
                    foreach (float y in new[] { 0.35f, 0.8f })
                        b.Box(V(0, y, sx * 0.05f), V(hd * 2f, 0.07f, 0.03f), Palette.WoodDark);
                }
            // a low board across half of the opening, a little name board over it
            b.RoundBox(V(-hw * 0.5f, 0.17f, -hd), V(hw, 0.3f, 0.06f), 0.02f, wood.Darkened(0.12f), 1);
            b.RoundBox(V(0.15f, hFront - 0.2f, -hd - 0.07f), V(0.55f, 0.18f, 0.04f), 0.02f, Palette.WoodLight, 1);
            // the thatched roof, sloping from the front down to the back with an overhang
            float ang = Mathf.Atan2(hFront - hBack, hd * 2f);
            Pat(b, "thatch", 0.45f);
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, ang), V(0, (hFront + hBack) * 0.5f + 0.08f, 0))))
                b.RoundBox(Vector3.Zero, V(hw * 2f + 0.45f, 0.18f, (hd * 2f + 0.55f) / Mathf.Cos(ang)), 0.07f, Palette.Straw.Darkened(0.08f), 2);
            // straw bedding
            b.Ellipsoid(V(0.1f, 0, 0.2f), V(hw * 0.85f, 0.11f, hd * 0.7f), Palette.Straw, 3, 10, 0f);
            Plain(b);
        }

        /// <summary>A low wooden trough in a V, full of mash with apples, carrots and a turnip on top.</summary>
        static void FeedTrough(MeshBuilder b, int color, int seed)
        {
            var wood = Pick(color, Palette.WoodLight.Darkened(0.12f));
            var rnd = Rng(seed, 61);
            const float hl = 0.62f;
            foreach (float sx in new[] { -1f, 1f })
                using (b.PushXf(Rot(Vector3.Forward, sx * 28f, V(sx * 0.14f, 0.21f, 0))))
                    b.RoundBox(Vector3.Zero, V(0.05f, 0.3f, hl * 2f), 0.015f, wood, 1);
            foreach (float sz in new[] { -1f, 1f })
                using (b.PushXf(V(0, 0, sz * hl)))
                    Extrude(b, new[] { new Vector2(-0.1f, 0.05f), new Vector2(0.1f, 0.05f), new Vector2(0.24f, 0.36f), new Vector2(-0.24f, 0.36f) }, 0.05f, wood.Darkened(0.1f));
            foreach (float z in new[] { -0.42f, 0.42f })
                b.Box(V(0, 0.04f, z), V(0.52f, 0.08f, 0.08f), Palette.WoodDark);
            b.Ellipsoid(V(0, 0.27f, 0), V(0.18f, 0.06f, hl - 0.04f), Palette.Hex("#c9a465"), 3, 10);
            for (int i = 0; i < 6; i++)
            {
                var p = V(Rf(rnd, -0.09f, 0.09f), 0.33f, -0.48f + i * 0.19f + Rf(rnd, -0.04f, 0.04f));
                switch (i % 3)
                {
                    case 0: b.Sphere(p, 0.05f, Apple, 4, 7); break;
                    case 1:
                        using (b.PushXf(new Transform3D(new Basis(Vector3.Up, Rf(rnd, 0f, Mathf.Pi)), p)))
                            b.Cylinder(V(-0.09f, 0, 0), V(0.08f, 0, 0), 0.03f, 0.005f, Pumpkin, 6);
                        break;
                    default:
                        b.Sphere(p, 0.045f, Palette.Hex("#efe3ee"), 4, 7);
                        b.Sphere(p + V(0, 0.02f, 0), 0.036f, Palette.Hex("#a05aa0"), 3, 6);
                        b.Cylinder(p + V(0, 0.04f, 0), p + V(0, 0.1f, 0), 0.008f, 0.004f, Palette.Leaf, 4, false, false);
                        break;
                }
            }
        }

        /// <summary>A patch of churned mud for the pigs to roll in, with wet puddles shining on it (flat, lies on the ground).</summary>
        static void MudWallow(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 62);
            var mud = Pick(color, Palette.Hex("#7d5a3c"));
            var wet = Palette.Hex("#57402c");
            // an irregular outline (star-shaped round its middle) extruded down into the ground
            Vector2[] Blob(float r, int n, float wobble)
            {
                var pts = new Vector2[n];
                float ph = Rf(rnd, 0f, Mathf.Tau);
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Tau * i / n;
                    float rr = r * (1f + wobble * (0.6f * Mathf.Sin(a * 3f + ph) + 0.4f * Mathf.Sin(a * 5f + ph * 1.7f)) + Rf(rnd, -0.04f, 0.04f));
                    pts[i] = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * 0.85f);
                }
                return pts;
            }
            using (b.PushXf(Rot(Vector3.Right, -90f, V(0, 0.03f - 0.1f, 0))))
                Extrude(b, Blob(1.2f, 22, 0.12f), 0.2f, mud);
            for (int k = 0; k < 3; k++)
            {
                var at = V(Rf(rnd, -0.45f, 0.45f), 0.045f - 0.01f, Rf(rnd, -0.35f, 0.35f));
                using (b.PushXf(Rot(Vector3.Right, -90f, at)))
                    Extrude(b, Blob(Rf(rnd, 0.28f, 0.45f), 12, 0.18f), 0.02f, wet);
                b.Ellipsoid(at + V(Rf(rnd, -0.08f, 0.08f), 0.012f, Rf(rnd, -0.08f, 0.08f)), V(0.1f, 0.004f, 0.045f), Palette.Hex("#86735f"), 3, 10);
            }
            // lumps of churned mud round the rim
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Tau * i / 12 + Rf(rnd, -0.2f, 0.2f), d = Rf(rnd, 1.0f, 1.2f);
                var p = V(Mathf.Cos(a) * d, 0.02f, Mathf.Sin(a) * d * 0.85f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, -a), p)))
                    b.Ellipsoid(Vector3.Zero, V(Rf(rnd, 0.1f, 0.16f), Rf(rnd, 0.07f, 0.1f), Rf(rnd, 0.12f, 0.19f)), mud.Darkened(Rf(rnd, 0.03f, 0.12f)), 4, 9);
            }
        }
    }
}
