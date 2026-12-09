// The towns' public places: every plaza (a well, benches, flower planters, market stalls, lamp posts; Hearthwick's statue),
// lamp posts along the town streets (lit at night), signposts at the junctions and where the roads leave town, and a
// wooden bridge wherever a road crosses a river.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;

namespace Hearthwick.World
{
    [GameFeature("dressing", 20)]
    public sealed partial class WorldDressing : Node3D, IGameFeature
    {
        GameWorld world;
        StaticBody3D body;
        readonly List<OmniLight3D> lamps = new();
        /// <summary>The props by grid cell: one merged mesh per cell, so the camera's frustum and each of the sun's shadow
        /// cascades take only the cells they reach (one mesh for the whole world was in all of them, every frame). 64 m:
        /// 128 m left twice the plaza's props in the near cascades, 32 m cost a third more draw calls for little.</summary>
        const float Cell = 64f;
        readonly Dictionary<(int, int), List<(string Id, Transform3D Xf, int Seed)>> cells = new();

        public void Init(GameWorld w)
        {
            world = w;
            body = new StaticBody3D { Name = "DressingBody", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            AddChild(body);
            Plaza();
            foreach (var t in WorldLayout.Towns) if (!t.Authored) TownPlaza(t);
            RoadLamps();
            Signposts();
            Bridges();
            BuildCells();
        }

        /// <summary>The cells' meshes on worker threads, their nodes here in the cells' order, under one node "Props".</summary>
        void BuildCells()
        {
            Mat.Warm();
            var keys = new (int, int)[cells.Count];
            cells.Keys.CopyTo(keys, 0);
            var made = new MeshData[keys.Length];
            System.Threading.Tasks.Parallel.For(0, keys.Length, i =>
            {
                var b = new MeshBuilder();
                foreach (var (id, xf, seed) in cells[keys[i]])
                {
                    using (b.PushXf(xf)) PropMeshes.Build(b, id, -1, seed);
                    b.Use(Mat.Toon); b.UvScale = 1f;
                }
                made[i] = b.ToData();
            });
            var root = new Node3D { Name = "Props" };
            AddChild(root);
            for (int i = 0; i < keys.Length; i++)
                root.AddChild(new MeshInstance3D { Mesh = made[i].ToMesh(), Name = $"Props_{keys[i].Item1}_{keys[i].Item2}", CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
            cells.Clear();
        }

        void Prop(string id, float x, float z, float yawDeg, float scale = 1f, Vector3? collide = null, float yOffset = 0f)
        {
            float y = world.Terrain.HeightAt(x, z) + yOffset;
            var xf = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yawDeg)).Scaled(Vector3.One * scale), new Vector3(x, y, z));
            var key = ((int)Mathf.Floor(x / Cell), (int)Mathf.Floor(z / Cell));
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = new();
            list.Add((id, xf, (int)(x * 13 + z * 7)));
            // a bench to sit on (World/Seats.cs), bumped into only where it is (room to stand in front of it)
            Seats.AddProp(this, id, -1, xf, ground: v => world.Terrain.HeightAt(v.X, v.Z));
            if (collide != null && Building.Model.Seating.Body(id) is { } seat) collide = new Vector3(seat.W, seat.H, seat.D);
            if (collide is Vector3 size)
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size * scale }, Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yawDeg)), new Vector3(x, y + size.Y * scale * 0.5f, z)) });
            var light = PropMeshes.Light(id);
            if (light != null)
            {
                var l = new OmniLight3D { Position = xf * light.Offset, LightColor = light.Color, LightEnergy = light.Energy * 1.2f, OmniRange = light.Range * 1.4f, Visible = false, ShadowEnabled = false };
                AddChild(l);
                lamps.Add(l);
            }
        }

        void Plaza()
        {
            Prop("well", 0, 0, 20, 1.7f, new Vector3(1.4f, 1.2f, 1.4f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.Tau / 6f + 0.26f;
                float r = WorldLayout.PlazaRadius - 1.6f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                // keep the four road openings free
                float deg = Mathf.RadToDeg(a) % 90f;
                if (deg < 18f || deg > 72f) continue;
                Prop("lamp_post", x, z, 0, 1.1f, new Vector3(0.3f, 2.5f, 0.3f));
            }
            Prop("bench", -6.5f, -6.5f, 45, 1f, new Vector3(2.6f, 0.6f, 1f));
            Prop("bench", 6.5f, 6.5f, 225, 1f, new Vector3(2.6f, 0.6f, 1f));
            Prop("bench", 6.8f, -6.5f, -45, 1f, new Vector3(2.6f, 0.6f, 1f));
            Prop("flowerbed", -4f, -8.5f, 0, 1.2f);
            Prop("flowerbed", -8.5f, -4f, 90, 1.2f);
            Prop("flowerbed", 8.5f, 4f, 90, 1.2f);
            Prop("flowerbed", 4f, 8.5f, 0, 1.2f);
            Prop("market_stall", -7.5f, 6.5f, 135, 1f, new Vector3(2.8f, 2.2f, 1.4f));
            Prop("barrel", -9.5f, 3.6f, 0, 1f, new Vector3(0.8f, 1f, 0.8f));
            Prop("crate", -9f, 2.2f, 15, 1f, new Vector3(0.9f, 0.8f, 0.9f));
            Prop("banner_pole", 9.6f, -2.2f, -90, 1f);
            Prop("statue", 0, -16.5f, 0, 1f, new Vector3(1.2f, 2f, 1.2f));
        }

        /// <summary>A generated town's plaza: a well in the middle, lamps on the diagonals (clear of the streets), benches,
        /// flower beds, a market stall or two and a banner.</summary>
        void TownPlaza(Town t)
        {
            var rnd = new Random(t.Seed);
            var c = t.Center;
            float R = t.PlazaRadius;
            Prop("well", c.X, c.Z, (float)rnd.NextDouble() * 90f, 1.6f, new Vector3(1.4f, 1.2f, 1.4f));
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Pi * 0.25f + k * Mathf.Pi * 0.5f;
                var d = new P2(Mathf.Cos(a), Mathf.Sin(a));
                var lamp = c + d * (R - 1.4f);
                Prop("lamp_post", lamp.X, lamp.Z, 0, 1.05f, new Vector3(0.3f, 2.5f, 0.3f));
                var inner = c + d * (R - 4.6f);
                float face = Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z));
                switch ((k + rnd.Next(3)) % 4)
                {
                    case 0: Prop("bench", inner.X, inner.Z, face, 1f, new Vector3(2.6f, 0.6f, 1f)); break;
                    case 1: Prop("flowerbed", inner.X, inner.Z, face + 90f, 1.2f); break;
                    case 2: Prop("market_stall", inner.X, inner.Z, face, 1f, new Vector3(2.8f, 2.2f, 1.4f)); break;
                    default: Prop("bench", inner.X, inner.Z, face, 1f, new Vector3(2.6f, 0.6f, 1f)); break;
                }
            }
            var banner = c + new P2(R - 2.4f, -1.6f);
            Prop("banner_pole", banner.X, banner.Z, -90, 1f);
            Prop("flowerbed", c.X + 3.4f, c.Z + 3.4f, 45, 1.1f);
            Prop("flowerbed", c.X - 3.4f, c.Z - 3.4f, 45, 1.1f);
        }

        void RoadLamps()
        {
            foreach (var at in LampSpots()) Prop("lamp_post", at.X, at.Z, 0, 1f, new Vector3(0.3f, 2.5f, 0.3f));
        }

        /// <summary>Where the road lamps stand: along Hearthwick's roads near the village (and the whole Lakeside Path and
        /// Ranch Track), along every other town's streets and every station road, alternating sides, every ~26 m. (A pure
        /// function of the layout: the world plan keeps clear of them.)</summary>
        public static List<P2> LampSpots()
        {
            var spots = new List<P2>();
            for (int ri = 0; ri < WorldLayout.Roads.Count; ri++)
            {
                var road = WorldLayout.Roads[ri];
                bool home = ri < 5, station = road.Name.EndsWith("Station Road");
                if (!home && !station && !road.Street) continue;
                float len = WorldLayout.PolyLength(road.Points);
                int side = 1;
                for (float s = station ? 8f : 22f; s < len; s += station ? 18f : 26f)
                {
                    var p = WorldLayout.PolyAt(road.Points, s);
                    var n = WorldLayout.PolyDir(road.Points, s).Right;
                    var at = p + n * (road.Width * 0.5f + 1.1f) * side;
                    side = -side;
                    if (home && at.Length > 120f && road.Name != "Lakeside Path" && road.Name != "Ranch Track") continue;
                    if (!home && !station && WorldLayout.TownAt(at) == null) continue;
                    if (WorldLayout.NearLot(at, 1.5f) || WorldLayout.PlazaEdgeDist(at, out _) < 2f) continue;
                    if (WorldLayout.RiverEdgeDist(at) < 6f) continue;
                    if (WorldLayout.RailDist(at) < Railway.BedHalfWidth + 2.5f) continue;
                    spots.Add(at);
                }
            }
            return spots;
        }

        /// <summary>The signposts: Hearthwick's junctions, where the country roads leave a town (naming where they go), and
        /// every generated town's gates (with its name). (position, yaw in degrees, label or null)</summary>
        public static List<(P2 At, float Yaw, string Label)> SignSpots()
        {
            var o = new List<(P2, float, string)>
            {
                (new P2(4.5f, -WorldLayout.PlazaRadius - 2f), 0, "Mill Lane  ^\nKing's Road  < >"),
                (new P2(-WorldLayout.PlazaRadius - 2f, 3.5f), 90, null),
                (new P2(-188f, 6f), 180, "Clover Ranch"),
                (new P2(154f, 6f), 0, "Lakeside"),
            };
            for (int ri = 5; ri < WorldLayout.Roads.Count; ri++)
            {
                var road = WorldLayout.Roads[ri];
                if (road.Street || road.Points.Count < 3) continue;
                bool station = road.Name.EndsWith("Station Road");
                // at both ends, beside the road, facing along it
                foreach (bool start in new[] { true, false })
                {
                    if (station && start) continue;
                    var pts = road.Points;
                    float len = WorldLayout.PolyLength(pts);
                    float s = start ? 7f : len - 7f;
                    var p = WorldLayout.PolyAt(pts, s);
                    var d = WorldLayout.PolyDir(pts, s);
                    var at = p + d.Right * (road.Width * 0.5f + 1.3f);
                    if (WorldLayout.NearLot(at, 1f) || WorldLayout.RailDist(at) < 4f) continue;
                    string label = station ? Loc.F("{0} Station  >", WorldLayout.TownAt(pts[^1], 40f)?.Name ?? "") : road.Name;
                    float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.X, -d.Z)) + (start ? 0f : 180f);
                    o.Add((at, yaw, label));
                }
            }
            foreach (var t in WorldLayout.Towns)
            {
                if (t.Authored) continue;
                foreach (var g in t.Gates)
                {
                    var d = (g - t.Center).Normalized;
                    var at = g - d * 3f + d.Right * 3.8f;
                    if (WorldLayout.NearLot(at, 1f) || WorldLayout.RailDist(at) < 4f) continue;
                    o.Add((at, Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)), Loc.F("Welcome to\n{0}", t.Name)));
                }
            }
            return o;
        }

        void Signposts()
        {
            foreach (var (at, yaw, label) in SignSpots())
            {
                Prop("signpost", at.X, at.Z, yaw);
                if (label != null) AddLabel(new Vector3(at.X, 0, at.Z), label);
            }
        }

        void AddLabel(Vector3 at, string text)
        {
            at.Y = world.Terrain.HeightAt(at) + 2.3f;
            AddChild(new Label3D
            {
                Text = text, Position = at, PixelSize = 0.006f, FontSize = 40, OutlineSize = 10, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = Palette.Hex("#fff6e0"), OutlineModulate = Palette.Hex("#6b4129"), HorizontalAlignment = HorizontalAlignment.Center,
                VisibilityRangeEnd = 40f,
            });
        }

        // ---- bridges wherever a road crosses a river

        public int BridgeCount { get; private set; }

        void Bridges()
        {
            foreach (var road in WorldLayout.Roads)
                foreach (var river in WorldLayout.Rivers)
                    for (int i = 0; i + 1 < road.Points.Count; i++)
                        for (int j = 0; j + 1 < river.Points.Count; j++)
                            if (Intersect(road.Points[i], road.Points[i + 1], river.Points[j], river.Points[j + 1], out var pt))
                            {
                                var d = road.Points[i + 1] - road.Points[i];
                                Bridge(road, river, pt, d.Normalized);
                            }
        }

        void Bridge(Road road, RiverPath river, P2 c, P2 dir)
        {
            var hf = world.HF;
            WorldLayout.RiverDist(c, out _, out float along);
            float lvl = hf.RiverLevelAt(river, along);
            // each end: out along the road until the ground is well above the water and clear of the bank
            P2 End(float sign)
            {
                for (float t = 2f; t < 48f; t += 0.5f)
                {
                    var p = c + dir * (t * sign);
                    if (WorldLayout.RiverEdgeDist(p) > 2.5f && hf.Height(p.X, p.Z) > lvl + 1.1f) return c + dir * ((t + 1.5f) * sign);
                }
                return c + dir * (48f * sign);
            }
            var a = End(-1f); var b = End(1f);
            float ha = world.Terrain.HeightAt(a.X, a.Z), hb = world.Terrain.HeightAt(b.X, b.Z);
            float width = road.Width;
            float span = (b - a).Length;
            float arch = Mathf.Clamp(span * 0.06f, 0.6f, 1.6f);
            var side = new Vector3(-dir.Z, 0, dir.X);
            int n = Mathf.Clamp((int)(span / 2.2f), 8, 24);
            var mb = new MeshBuilder();
            Vector3 Deck(float t)
            {
                var p = a + (b - a) * t;
                float y = Mathf.Lerp(ha, hb, t) + Mathf.Sin(t * Mathf.Pi) * arch + 0.12f;
                y = Mathf.Max(y, lvl + 0.9f + Mathf.Sin(t * Mathf.Pi) * 0.4f);
                return new Vector3(p.X, y, p.Z);
            }
            for (int i = 0; i < n; i++)
            {
                var p0 = Deck(i / (float)n); var p1 = Deck((i + 1) / (float)n);
                var mid = (p0 + p1) * 0.5f;
                var fwd = (p1 - p0).Normalized();
                var basis = Basis.LookingAt(fwd, Vector3.Up);
                float seg = p0.DistanceTo(p1);
                using (mb.PushXf(new Transform3D(basis, mid)))
                {
                    mb.Use(Mat.Pattern("boards")); mb.UvScale = ProcTex.Metres("boards");
                    mb.Box(new Vector3(0, -0.1f, 0), new Vector3(width + 0.4f, 0.2f, seg + 0.02f), Palette.WoodLight);
                    mb.Use(Mat.Toon); mb.UvScale = 1f;
                    mb.Box(new Vector3(-(width * 0.5f + 0.25f), -0.25f, 0), new Vector3(0.2f, 0.3f, seg + 0.02f), Palette.WoodDark);
                    mb.Box(new Vector3(width * 0.5f + 0.25f, -0.25f, 0), new Vector3(0.2f, 0.3f, seg + 0.02f), Palette.WoodDark);
                }
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(width + 0.4f, 0.3f, seg + 0.05f) }, Transform = new Transform3D(basis, mid + Vector3.Down * 0.15f) });
                // railings
                foreach (int s in new[] { -1, 1 })
                {
                    var r0 = p0 + side * s * (width * 0.5f + 0.15f); var r1 = p1 + side * s * (width * 0.5f + 0.15f);
                    mb.Cylinder(r0, r0 + Vector3.Up * 1.0f, 0.09f, 0.08f, Palette.WoodDark, 8);
                    mb.Beam(r0 + Vector3.Up * 0.95f, r1 + Vector3.Up * 0.95f, 0.12f, 0.1f, Palette.Wood);
                    mb.Beam(r0 + Vector3.Up * 0.5f, r1 + Vector3.Up * 0.5f, 0.08f, 0.08f, Palette.Wood);
                    var rmid = (r0 + r1) * 0.5f + Vector3.Up * 0.6f;
                    body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.2f, 1.2f, seg) }, Transform = new Transform3D(basis, rmid) });
                }
                // trestle legs down to the river bed every few metres
                if (i % 3 == 1 && i < n - 1)
                    foreach (int s in new[] { -1, 1 })
                    {
                        var top = mid + side * s * (width * 0.5f + 0.1f) + Vector3.Down * 0.3f;
                        float ground = world.Terrain.HeightAt(top.X, top.Z) - 0.4f;
                        if (top.Y - ground > 0.6f) mb.Cylinder(new Vector3(top.X, ground, top.Z), top, 0.16f, 0.14f, Palette.WoodDark, 8);
                    }
            }
            var pEnd = Deck(1f);
            foreach (int s in new[] { -1, 1 })
            {
                var r = pEnd + side * s * (width * 0.5f + 0.15f);
                mb.Cylinder(r, r + Vector3.Up * 1.0f, 0.09f, 0.08f, Palette.WoodDark, 8);
            }
            // stone abutments where the bridge meets the banks
            foreach (var t in new[] { 0f, 1f })
            {
                var p = Deck(t);
                using (mb.PushXf(new Transform3D(Basis.LookingAt(new Vector3(dir.X, 0, dir.Z), Vector3.Up), p)))
                {
                    mb.Use(Mat.Pattern("stone")); mb.UvScale = ProcTex.Metres("stone");
                    mb.RoundBox(new Vector3(0, -0.9f, 0), new Vector3(width + 1.2f, 1.6f, 1.6f), 0.15f, Palette.Stone, 2);
                    mb.Use(Mat.Toon); mb.UvScale = 1f;
                }
            }
            var mi = mb.ToInstance("Bridge_" + BridgeCount++);
            mi.VisibilityRangeEnd = 600f;
            AddChild(mi);
        }

        static bool Intersect(P2 a, P2 b, P2 c, P2 d, out P2 p)
        {
            p = default;
            float den = (b.X - a.X) * (d.Z - c.Z) - (b.Z - a.Z) * (d.X - c.X);
            if (Math.Abs(den) < 1e-6f) return false;
            float t = ((c.X - a.X) * (d.Z - c.Z) - (c.Z - a.Z) * (d.X - c.X)) / den;
            float u = ((c.X - a.X) * (b.Z - a.Z) - (c.Z - a.Z) * (b.X - a.X)) / den;
            if (t < 0 || t > 1 || u < 0 || u > 1) return false;
            p = a + (b - a) * t;
            return true;
        }

        public void Tick(double dt)
        {
            bool night = world.Time.Night > 0.35f;
            if (lamps.Count > 0 && lamps[0].Visible != night)
                foreach (var l in lamps) l.Visible = night;
        }
    }
}
