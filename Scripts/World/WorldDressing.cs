// The village's public places: the plaza (a well, benches, flower planters, market stalls, lamp posts), lamp posts along
// the village roads (lit at night), signposts at the junctions, and a wooden bridge where the King's Road crosses the river.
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
        MeshBuilder props;

        public void Init(GameWorld w)
        {
            world = w;
            body = new StaticBody3D { Name = "DressingBody", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            AddChild(body);
            props = new MeshBuilder();
            Plaza();
            RoadLamps();
            Signposts();
            Bridge();
            AddChild(props.ToInstance("Props"));
        }

        void Prop(string id, float x, float z, float yawDeg, float scale = 1f, Vector3? collide = null, float yOffset = 0f)
        {
            float y = world.Terrain.HeightAt(x, z) + yOffset;
            var xf = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yawDeg)).Scaled(Vector3.One * scale), new Vector3(x, y, z));
            using (props.PushXf(xf))
            {
                PropMeshes.Build(props, id, -1, (int)(x * 13 + z * 7));
                props.Use(Mat.Toon); props.UvScale = 1f;
            }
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

        void RoadLamps()
        {
            foreach (var at in LampSpots()) Prop("lamp_post", at.X, at.Z, 0, 1f, new Vector3(0.3f, 2.5f, 0.3f));
        }

        /// <summary>Where the road lamps stand: along the roads near the village (and the whole Lakeside Path and Ranch
        /// Track), alternating sides, every ~26 m. (A pure function of the layout: the world plan keeps clear of them.)</summary>
        public static List<P2> LampSpots()
        {
            var spots = new List<P2>();
            foreach (var road in WorldLayout.Roads)
            {
                float len = WorldLayout.PolyLength(road.Points);
                int side = 1;
                for (float s = 22f; s < len; s += 26f)
                {
                    var p = WorldLayout.PolyAt(road.Points, s);
                    var q = WorldLayout.PolyAt(road.Points, Math.Min(len, s + 1f));
                    var d = q - p; float l = d.Length; if (l < 1e-3f) continue;
                    var n = new P2(-d.Z / l, d.X / l);
                    var at = p + n * (road.Width * 0.5f + 1.1f) * side;
                    side = -side;
                    if (at.Length > 120f && road.Name != "Lakeside Path" && road.Name != "Ranch Track") continue;
                    bool nearLot = false;
                    foreach (var lot in WorldLayout.Lots) if (WorldLayout.LotDist(at, lot) < 1.5f) nearLot = true;
                    if (nearLot || at.Length < WorldLayout.PlazaRadius + 2f) continue;
                    if (WorldLayout.PolyDist(at, WorldLayout.River, out _) < WorldLayout.RiverHalfWidth + 6f) continue;
                    spots.Add(at);
                }
            }
            return spots;
        }

        /// <summary>The signposts at the junctions.</summary>
        public static readonly P2[] SignSpots = { new(4.5f, -WorldLayout.PlazaRadius - 2f), new(-WorldLayout.PlazaRadius - 2f, 3.5f), new(-188f, 6f), new(154f, 6f) };

        void Signposts()
        {
            Prop("signpost", 4.5f, -WorldLayout.PlazaRadius - 2f, 0);
            Prop("signpost", -WorldLayout.PlazaRadius - 2f, 3.5f, 90);
            Prop("signpost", -188f, 6f, 180);
            Prop("signpost", 154f, 6f, 0);
            AddLabel(new Vector3(4.5f, 0, -WorldLayout.PlazaRadius - 2f), "Mill Lane  ^\nKing's Road  < >");
            AddLabel(new Vector3(-188f, 0, 6f), "Clover Ranch");
            AddLabel(new Vector3(154f, 0, 6f), "Lakeside");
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

        // ---- the bridge over the river on the King's Road

        void Bridge()
        {
            var road = WorldLayout.Roads[0];
            P2? cross = null; P2 dir = default;
            for (int i = 0; i + 1 < road.Points.Count && cross == null; i++)
                for (int j = 0; j + 1 < WorldLayout.River.Count; j++)
                    if (Intersect(road.Points[i], road.Points[i + 1], WorldLayout.River[j], WorldLayout.River[j + 1], out var pt))
                    {
                        cross = pt;
                        var d = road.Points[i + 1] - road.Points[i];
                        dir = d * (1f / d.Length);
                        break;
                    }
            if (cross == null) return;
            var c = cross.Value;
            float half = WorldLayout.RiverHalfWidth + 6f;
            var a = c - dir * half; var b = c + dir * half;
            float ha = world.Terrain.HeightAt(a.X, a.Z), hb = world.Terrain.HeightAt(b.X, b.Z);
            float width = road.Width;
            var side = new Vector3(-dir.Z, 0, dir.X);
            int n = 12;
            var mb = new MeshBuilder();
            Vector3 Deck(float t)
            {
                var p = a + (b - a) * t;
                float y = Mathf.Lerp(ha, hb, t) + Mathf.Sin(t * Mathf.Pi) * 1.1f + 0.12f;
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
            AddChild(mb.ToInstance("Bridge"));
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
