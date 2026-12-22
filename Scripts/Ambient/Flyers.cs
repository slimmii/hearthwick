// Small flying life, each kind one MultiMesh updated on the CPU (a few dozen instances): butterflies
// fluttering over the meadows around the player by day, fireflies blinking at night, bees buzzing around the beehives,
// flocks of birds circling over the village, the fields and the lake, and little birds hopping on the plaza and by the
// fields that fly up when the player comes close and settle again elsewhere. Wings flap in Shaders/critter.gdshader.
// What nobody looks at (World/Sight.cs) waits where it is, or takes longer steps. All of it is this game's own: nothing
// is sent, and nothing in play goes by it.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.World;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.Ambient
{
    /// <summary>A MultiMesh of critters whose transforms, colours and custom data are rewritten whenever they move.</summary>
    public sealed class Swarm
    {
        public readonly MultiMeshInstance3D Node;
        readonly MultiMesh mm;
        readonly float[] buf;
        readonly bool[] shown;
        readonly int count;
        bool changed;            // (something was set or hidden since the last Commit)
        const int Stride = 20;   // transform 12 + colour 4 + custom 4

        public Swarm(string name, Mesh mesh, Material mat, int count, bool shadows = false)
        {
            this.count = count;
            mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 };
            buf = new float[count * Stride];
            shown = new bool[count];
            for (int i = 0; i < count; i++) PutAway(i);
            Node = new MultiMeshInstance3D { Name = name, Multimesh = mm, MaterialOverride = mat, CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            // instances move all over the place: never cull the node by its (stale) bounds. The box is the whole world,
            // the mountains in the north and their peaks too (the footprints in the snow, a campfire up there): a smaller
            // one hid them whenever the camera turned away from it
            const float m = 64f;
            Node.CustomAabb = new Aabb(new Vector3(-WorldLayout.HalfSize - m, -200f, WorldLayout.MinZ - m),
                new Vector3(2f * (WorldLayout.HalfSize + m), 2400f, WorldLayout.MaxZ - WorldLayout.MinZ + 2f * m));
        }

        public void Set(int i, Transform3D t, Color c, Color custom)
        {
            shown[i] = changed = true;
            var b = t.Basis; int o = i * Stride;
            buf[o + 0] = b.Row0.X; buf[o + 1] = b.Row0.Y; buf[o + 2] = b.Row0.Z; buf[o + 3] = t.Origin.X;
            buf[o + 4] = b.Row1.X; buf[o + 5] = b.Row1.Y; buf[o + 6] = b.Row1.Z; buf[o + 7] = t.Origin.Y;
            buf[o + 8] = b.Row2.X; buf[o + 9] = b.Row2.Y; buf[o + 10] = b.Row2.Z; buf[o + 11] = t.Origin.Z;
            buf[o + 12] = c.R; buf[o + 13] = c.G; buf[o + 14] = c.B; buf[o + 15] = c.A;
            buf[o + 16] = custom.R; buf[o + 17] = custom.G; buf[o + 18] = custom.B; buf[o + 19] = custom.A;
        }

        /// <summary>Hides instance i (scaled to nothing).</summary>
        public void Hide(int i) { if (shown[i]) PutAway(i); }

        void PutAway(int i)
        {
            Set(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.0001f), new Vector3(0, -500, 0)), default, default);
            shown[i] = false;
        }

        /// <summary>Hands the instances to the graphics card, if any of them changed. Those after the last one shown are not
        /// drawn at all: a hidden one costs as much as any other, and most of these are pools that are empty most of the time.</summary>
        public void Commit()
        {
            if (!changed) return;
            changed = false;
            int n = count;
            while (n > 0 && !shown[n - 1]) n--;
            mm.VisibleInstanceCount = n;
            if (n > 0) mm.Buffer = buf;
        }
    }

    public sealed class Flyers
    {
        readonly GameWorld world;
        readonly WorldPlan plan;
        readonly Random rnd = new(424242);
        float time, rain;

        // ---- butterflies
        // (Search: how long till one without a home looks for one again; there may be none about, in the snow or out at sea)
        sealed class Fly { public Vector3 Anchor, Pos, Vel; public Color Col; public float Phase, Rest, Wander, Search; public bool Alive; }
        const float SearchAgain = 0.5f;
        readonly Swarm butterflySwarm;
        readonly Fly[] butterflies = new Fly[36];
        static readonly Color[] Wings = { Palette.Hex("#f6f2e6"), Palette.Hex("#f2c14e"), Palette.Hex("#e98a3a"), Palette.Hex("#7aa6e8"), Palette.Hex("#f3a6b8"), Palette.Hex("#b98ae0") };

        // ---- fireflies
        readonly Swarm fireflySwarm;
        readonly Fly[] fireflies = new Fly[90];

        // ---- bees
        readonly Swarm beeSwarm;
        readonly List<Vector3> hives = new();
        const int BeesPerHive = 4, MaxBees = 32;

        // ---- birds
        sealed class Bird
        {
            public int Flock = -1;            // >= 0: circling in a flock
            public float Angle, Radius, Height, Speed, FlapT;
            public int Spot;                  // ground birds: their spot
            public Vector3 Pos, Vel, Target;
            public float Yaw, HopT, PeckT, AwayT, Waited;
            public bool Flying;
            public Color Col;
        }
        readonly Swarm birdSwarm;
        readonly List<Bird> birds = new();
        readonly List<(Vector3 C, float R)> flocks = new();
        readonly List<(P2 C, float R)> spots = new();

        public Flyers(Node3D parent, GameWorld w, WorldPlan p)
        {
            world = w; plan = p;
            butterflySwarm = new Swarm("Butterflies", ButterflyMesh(), CritterMat(0.014f, 34f, 1.0f, 0.25f), butterflies.Length);
            fireflySwarm = new Swarm("Fireflies", new QuadMesh { Size = new Vector2(0.32f, 0.32f) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/firefly.gdshader") }, fireflies.Length);
            beeSwarm = new Swarm("Bees", BeeMesh(), CritterMat(0.02f, 70f, 0.5f, 0.3f), MaxBees);
            birdSwarm = new Swarm("Birds", BirdMesh(), CritterMat(0.075f, 20f, 0.85f, 0.1f), 60, shadows: true);
            parent.AddChild(butterflySwarm.Node);
            parent.AddChild(fireflySwarm.Node);
            parent.AddChild(beeSwarm.Node);
            parent.AddChild(birdSwarm.Node);
            for (int i = 0; i < butterflies.Length; i++) butterflies[i] = new Fly { Col = Wings[rnd.Next(Wings.Length)], Phase = (float)rnd.NextDouble() };
            for (int i = 0; i < fireflies.Length; i++) fireflies[i] = new Fly { Phase = (float)rnd.NextDouble() };
            // (no bees in the snowy north, nor butterflies or fireflies: Warm)
            foreach (var pp in plan.Props) if (pp.Id == "beehive" && Warm(pp.X, pp.Z)) hives.Add(new Vector3(pp.X, world.HF.Height(pp.X, pp.Z) + 0.6f, pp.Z));
            MakeBirds();
        }

        static ShaderMaterial CritterMat(float bodyHalf, float flapSpeed, float flapAngle, float rest)
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/critter.gdshader") };
            m.SetShaderParameter(Names.Of("body_half"), bodyHalf);
            m.SetShaderParameter(Names.Of("flap_speed"), flapSpeed);
            m.SetShaderParameter(Names.Of("flap_angle"), flapAngle);
            m.SetShaderParameter(Names.Of("rest_angle"), rest);
            return m;
        }

        // ------------------------------------------------------------------ meshes (wings: |x| beyond the body)

        static readonly float[] Sides = { -1f, 1f };

        /// <summary>A flat wing of outline (x outward, z), its rim dark and the inside c, drawn on both of its faces.</summary>
        static void Wing(MeshBuilder b, float sx, Vector2[] outline, Color rim, Color c, float inside, float y = 0f)
        {
            var mid = Vector2.Zero;
            foreach (var p in outline) mid += p / outline.Length;
            var pts = new Vector3[outline.Length];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(sx * outline[i].X, y, outline[i].Y);
            b.Fan(rim, Vector3.Up, pts);
            foreach (float s in Sides)
            {
                for (int i = 0; i < pts.Length; i++) { var q = mid.Lerp(outline[i], inside); pts[i] = new Vector3(sx * q.X, y + s * 0.0015f, q.Y); }
                b.Fan(c, Vector3.Up * s, pts);
            }
        }

        static Mesh ButterflyMesh()
        {
            var b = new MeshBuilder();
            Color white = Palette.White, dark = Palette.Hex("#3a3236");
            b.Sweep(new[] { new Vector3(0, 0.004f, -0.055f), new Vector3(0, 0.005f, -0.03f), new Vector3(0, 0, 0f), new Vector3(0, -0.003f, 0.06f) }, new[] { 0.008f, 0.011f, 0.009f, 0.003f }, new[] { 0.008f, 0.011f, 0.009f, 0.003f }, dark, 6);
            foreach (float sx in Sides)
            {
                Wing(b, sx, new Vector2[] { new(0.021f, -0.012f), new(0.048f, -0.056f), new(0.086f, -0.078f), new(0.112f, -0.066f), new(0.106f, -0.036f), new(0.078f, -0.004f), new(0.021f, 0.006f) }, dark, white, 0.74f);
                Wing(b, sx, new Vector2[] { new(0.021f, 0f), new(0.066f, 0.004f), new(0.086f, 0.026f), new(0.078f, 0.052f), new(0.056f, 0.066f), new(0.036f, 0.058f), new(0.021f, 0.03f) }, dark, white.Darkened(0.1f), 0.76f, -0.002f);
                for (int k = 0; k < 3; k++) b.Sphere(new Vector3(sx * (0.103f - 0.006f * k), 0.002f, -0.063f + 0.017f * k), 0.0035f, white, 2, 4);
                b.Sphere(new Vector3(sx * 0.064f, 0.002f, 0.034f), 0.008f, dark, 2, 5);
                b.Cylinder(new Vector3(sx * 0.004f, 0.007f, -0.058f), new Vector3(sx * 0.016f, 0.024f, -0.09f), 0.0016f, 0.0016f, dark, 3, false, false);
                b.Sphere(new Vector3(sx * 0.016f, 0.024f, -0.09f), 0.0032f, dark, 2, 4);
            }
            return b.ToMesh();
        }

        static Mesh BeeMesh()
        {
            var b = new MeshBuilder();
            Color gold = Palette.Gold, ink = Palette.Ink;
            // a fuzzy round thing in stripes
            b.Sweep(new[] { new Vector3(0, 0, -0.016f), new Vector3(0, 0.002f, -0.006f), new Vector3(0, 0.001f, 0.004f), new Vector3(0, 0, 0.014f), new Vector3(0, -0.002f, 0.024f), new Vector3(0, -0.004f, 0.033f) }, new[] { 0.015f, 0.0185f, 0.0195f, 0.0175f, 0.012f, 0f },
                new[] { 0.015f, 0.0185f, 0.0195f, 0.0175f, 0.012f, 0f }, gold, 8, colorAt: (i, j) => i % 2 == 0 ? gold : ink);
            b.Sphere(new Vector3(0, 0.001f, -0.025f), 0.0125f, ink, 4, 6);
            foreach (float sx in Sides)
            {
                b.Ellipsoid(new Vector3(sx * 0.036f, 0.013f, -0.004f), new Vector3(0.017f, 0.0025f, 0.011f), Palette.White, 2, 7);
                b.Cylinder(new Vector3(sx * 0.004f, 0.008f, -0.034f), new Vector3(sx * 0.01f, 0.014f, -0.045f), 0.001f, 0.001f, ink, 3, false, false);
            }
            return b.ToMesh();
        }

        static Mesh BirdMesh()
        {
            var b = new MeshBuilder();
            var c = Palette.White;   // tinted by the instance colour
            // a plump body running out into the tail, a round head, a paler breast
            b.Sweep(new[] { new Vector3(0, 0.052f, -0.118f), new Vector3(0, 0.05f, -0.085f), new Vector3(0, 0.015f, -0.045f), new Vector3(0, 0f, 0.015f), new Vector3(0, 0.008f, 0.075f), new Vector3(0, 0.016f, 0.125f) }, new[] { 0.036f, 0.048f, 0.062f, 0.066f, 0.042f, 0.018f },
                new[] { 0.036f, 0.046f, 0.062f, 0.062f, 0.038f, 0.012f }, c.Darkened(0.06f), 10, colorAt: (i, j) => j is >= 6 and <= 9 && i >= 2 ? c : c.Darkened(0.1f));
            b.Cylinder(new Vector3(0, 0.05f, -0.148f), new Vector3(0, 0.043f, -0.19f), 0.014f, 0.0f, Palette.Hex("#f2a23a"), 6);
            foreach (float sx in Sides)
            {
                b.Sphere(new Vector3(sx * 0.034f, 0.063f, -0.128f), 0.0095f, Palette.Ink, 3, 5);
                // the wing: an arm and four fingers of long feathers, two rows deep
                Wing(b, sx, new Vector2[] { new(0.076f, -0.045f), new(0.15f, -0.066f), new(0.215f, -0.056f), new(0.272f, -0.02f), new(0.236f, -0.012f), new(0.25f, 0.012f), new(0.208f, 0.014f), new(0.214f, 0.038f), new(0.168f, 0.034f), new(0.166f, 0.056f), new(0.122f, 0.046f), new(0.076f, 0.056f) }, c.Darkened(0.34f), c.Darkened(0.14f), 0.72f, 0.01f);
            }
            for (int k = 0; k < 5; k++)          // the tail, a fan
                using (b.PushXf(new Transform3D(new Basis(Vector3.Up, (k - 2) * -0.17f) * new Basis(Vector3.Right, 0.12f), new Vector3(0, 0.014f - 0.001f * Mathf.Abs(k - 2), 0.1f))))
                    b.Box(new Vector3(0, 0, 0.055f), new Vector3(0.022f, 0.005f, 0.11f - 0.008f * Mathf.Abs(k - 2)), c.Darkened(k is 0 or 4 ? 0.32f : 0.2f));
            return b.ToMesh();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Somewhere a critter may hang about: dry, not on a road, a lot or the plaza.</summary>
        bool Open(float x, float z)
        {
            var p = new P2(x, z);
            if (!float.IsNaN(world.HF.WaterAt(x, z))) return false;
            if (WorldLayout.PlazaEdgeDist(p, out _) < 2f) return false;
            if (WorldLayout.NearLot(p, 1f)) return false;
            // (no meadow on the naga castle's rock, far out at sea)
            if (WorldLayout.Naga?.Near(x, z, 40f) == true) return false;
            return true;
        }

        /// <summary>Somewhere the insects of summer live: not in the snow of the north.</summary>
        static bool Warm(float x, float z) => WorldLayout.Snow(x, z) < 0.5f;

        Vector3 Around(Vector3 c, float rMin, float rMax)
        {
            float a = (float)rnd.NextDouble() * Mathf.Tau, d = rMin + (float)rnd.NextDouble() * (rMax - rMin);
            return new Vector3(c.X + Mathf.Cos(a) * d, 0, c.Z + Mathf.Sin(a) * d);
        }

        static float Meadow(float x, float z) => Noise.Smooth(0.45f, 0.72f, Noise.Fbm(x / 60f, z / 60f, 31, 3) * 0.5f + 0.5f);

        static Transform3D Facing(Vector3 pos, Vector3 dir, float scale, float roll = 0f, float pitch = 0f)
        {
            float yaw = Mathf.Atan2(-dir.X, -dir.Z);
            var basis = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, pitch) * new Basis(Vector3.Back, roll);
            return new Transform3D(basis.Scaled(Vector3.One * scale), pos);
        }

        // ------------------------------------------------------------------ birds

        void MakeBirds()
        {
            float H(float x, float z) => world.HF.Height(x, z);
            flocks.Add((new Vector3(0, H(0, 0) + 26f, 0), 34f));
            flocks.Add((new Vector3(60, H(60, 80) + 20f, 80), 26f));
            flocks.Add((new Vector3(205, 18f, 250), 40f));
            flocks.Add((new Vector3(-150, H(-150, 160) + 30f, 160), 30f));
            var flockCols = new[] { Palette.Hex("#3a3236"), Palette.Hex("#5a5f6e"), Palette.Hex("#fbf7ee"), Palette.Hex("#3a3236") };
            for (int f = 0; f < flocks.Count; f++)
                for (int i = 0; i < 7; i++)
                    birds.Add(new Bird
                    {
                        Flock = f, Angle = i * 0.35f + (float)rnd.NextDouble() * 0.2f, Radius = flocks[f].R + (float)rnd.NextDouble() * 6f - 3f,
                        Height = (float)rnd.NextDouble() * 4f, Speed = 0.22f + (float)rnd.NextDouble() * 0.03f, FlapT = (float)rnd.NextDouble() * 4f,
                        Col = flockCols[f].Lightened((float)rnd.NextDouble() * 0.15f), Flying = true,
                    });
            // little birds on the ground: the plaza, the back gardens, the fields' gates, the ranch yard, the windmill
            spots.Add((new P2(0, 0), 11f));
            spots.Add((new P2(-23, -42), 5f));
            spots.Add((new P2(56, 44), 6f));
            spots.Add((new P2(-140, 28), 6f));
            spots.Add((new P2(26, -128), 5f));
            spots.Add((new P2(-30, 44), 5f));
            var groundCols = new[] { Palette.Hex("#a77a52"), Palette.Hex("#8a8d96"), Palette.Hex("#c98b4a"), Palette.Hex("#6b7a8f") };
            for (int s = 0; s < spots.Count; s++)
                for (int i = 0; i < 5; i++)
                {
                    var b = new Bird { Spot = s, Col = groundCols[rnd.Next(groundCols.Length)], Yaw = (float)rnd.NextDouble() * Mathf.Tau };
                    b.Pos = GroundSpot(s);
                    b.Target = b.Pos;
                    birds.Add(b);
                }
        }

        Vector3 GroundSpot(int s)
        {
            var (c, r) = spots[s];
            for (int k = 0; k < 10; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, d = s == 0 ? 7.6f + (float)rnd.NextDouble() * 3f : Mathf.Sqrt((float)rnd.NextDouble()) * r;
                float x = c.X + Mathf.Cos(a) * d, z = c.Z + Mathf.Sin(a) * d;
                if (!float.IsNaN(world.HF.WaterAt(x, z))) continue;
                if (plan.Blocks(x, z, 0.2f, fields: false) && s != 0) continue;
                return new Vector3(x, world.HF.Height(x, z), z);
            }
            return new Vector3(c.X, world.HF.Height(c.X, c.Z), c.Z);
        }

        void UpdateBirds(float frame, Vector3 player, bool day)
        {
            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i];
                float dt = frame;
                if (!day) { birdSwarm.Hide(i); continue; }
                if (b.Flock >= 0)
                {
                    var (c, r) = flocks[b.Flock];
                    b.Angle += b.Speed * dt * (14f / Mathf.Max(r, 1f)) * 2.2f;
                    b.FlapT += dt;
                    float wob = Mathf.Sin(time * 0.3f + b.Flock) * 4f;
                    var pos = new Vector3(c.X + Mathf.Cos(b.Angle) * (b.Radius + wob), c.Y + b.Height + Mathf.Sin(time * 0.7f + i) * 1.2f, c.Z + Mathf.Sin(b.Angle) * (b.Radius + wob));
                    // (behind the player, and too far off for its shadow to cross the picture)
                    if (!Sight.Sees(pos, 0.5f) && !Sight.Shades(pos)) continue;
                    var dir = new Vector3(-Mathf.Sin(b.Angle), 0, Mathf.Cos(b.Angle));
                    bool flapping = (b.FlapT % 5f) < 2.2f;
                    birdSwarm.Set(i, Facing(pos, dir, 1.6f, -0.25f), b.Col, new Color(flapping ? 1f : 0.08f, (i * 0.37f) % 1f, 0.5f, 1f));
                    continue;
                }
                // ground birds: hop and peck; when the player comes close, fly up and away, then land somewhere else
                float pd = new Vector2(player.X - b.Pos.X, player.Z - b.Pos.Z).Length();
                if (pd > 140f) { birdSwarm.Hide(i); continue; }
                b.Waited += dt;
                if (!b.Flying && b.Waited + dt < Sight.Patience(b.Pos, 0.3f, 0.3f, 0.6f)) continue;
                dt = b.Waited;
                b.Waited = 0f;
                if (!b.Flying && pd < 4.5f)
                {
                    b.Flying = true;
                    var away = new Vector3(b.Pos.X - player.X, 0, b.Pos.Z - player.Z).Normalized();
                    b.Vel = away * 5.5f + Vector3.Up * 4.5f + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 2f;
                    b.AwayT = 2.5f + (float)rnd.NextDouble() * 2f;
                    b.Target = GroundSpot(b.Spot);
                }
                if (b.Flying)
                {
                    b.AwayT -= dt;
                    if (b.AwayT > 0) b.Vel += Vector3.Up * dt * 0.5f;
                    else
                    {
                        // come back down to the new spot (unless the player stands on it)
                        if (new Vector2(player.X - b.Target.X, player.Z - b.Target.Z).Length() < 6f) b.Target = GroundSpot(b.Spot);
                        var to = b.Target + Vector3.Up * 0.02f - b.Pos;
                        float dl = to.Length();
                        var want = to / Mathf.Max(dl, 0.01f) * Mathf.Min(6f, dl * 1.5f + 1f);
                        b.Vel = b.Vel.Lerp(want, dt * 2.2f);
                        if (dl < 0.25f) { b.Flying = false; b.Pos = b.Target; b.Vel = Vector3.Zero; }
                    }
                    b.Pos += b.Vel * dt;
                    var hv = new Vector3(b.Vel.X, 0, b.Vel.Z);
                    if (hv.LengthSquared() > 0.01f) b.Yaw = Mathf.Atan2(-hv.X, -hv.Z);
                    var basis = new Basis(Vector3.Up, b.Yaw).Scaled(Vector3.One * 1.1f);
                    birdSwarm.Set(i, new Transform3D(basis, b.Pos), b.Col, new Color(1f, (i * 0.37f) % 1f, 1.2f, 1f));
                    continue;
                }
                // on the ground
                b.HopT -= dt;
                b.PeckT -= dt;
                if (b.HopT <= 0)
                {
                    b.HopT = 0.8f + (float)rnd.NextDouble() * 2.2f;
                    var t = b.Pos + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 1.2f;
                    var (sc, sr) = spots[b.Spot];
                    var rel = new P2(t.X, t.Z) - sc;
                    bool ok = b.Spot == 0 ? rel.Length > 7.3f && rel.Length < 11f : rel.Length < sr;
                    if (ok && float.IsNaN(world.HF.WaterAt(t.X, t.Z)))
                    {
                        t.Y = world.HF.Height(t.X, t.Z);
                        b.Yaw = Mathf.Atan2(-(t.X - b.Pos.X), -(t.Z - b.Pos.Z));
                        b.Target = t;
                    }
                    if (rnd.NextDouble() < 0.4) b.PeckT = 0.6f;
                }
                var step = b.Target - b.Pos;
                float hop = 0;
                if (step.Length() > 0.02f)
                {
                    b.Pos += step.Normalized() * Mathf.Min(step.Length(), dt * 1.6f);
                    hop = Mathf.Abs(Mathf.Sin(time * 18f + i)) * 0.06f;
                }
                float pitch = b.PeckT > 0 ? -Mathf.Max(0, Mathf.Sin(b.PeckT * 16f)) * 0.7f : 0;
                var gb = new Basis(Vector3.Up, b.Yaw) * new Basis(Vector3.Right, pitch);
                birdSwarm.Set(i, new Transform3D(gb.Scaled(Vector3.One * 0.9f), b.Pos + new Vector3(0, 0.07f + hop, 0)), b.Col, new Color(0f, 0f, 0f, 0f));
            }
        }

        // ------------------------------------------------------------------ per frame

        public void Tick(float dt, Vector3 player)
        {
            time += dt;
            rain = world.Time.Weather.Rain;
            float night = world.Time.Night;
            float hour = world.Time.Hour;
            bool day = night < 0.4f && hour > 6.5f && hour < 20f;
            UpdateButterflies(dt, player, day && hour > 7.5f && hour < 19.2f);
            UpdateFireflies(dt, player, night);
            UpdateBees(dt, player, day && rain < 0.1f);
            UpdateBirds(dt, player, day);
            butterflySwarm.Commit();
            fireflySwarm.Commit();
            beeSwarm.Commit();
            birdSwarm.Commit();
        }

        void UpdateButterflies(float dt, Vector3 player, bool on)
        {
            for (int i = 0; i < butterflies.Length; i++)
            {
                var f = butterflies[i];
                // (in the rain they are gone, one after the other)
                if (!on || rain > 0.03f + 0.3f * i / butterflies.Length) { f.Alive = false; butterflySwarm.Hide(i); continue; }
                if (!f.Alive || new Vector2(f.Anchor.X - player.X, f.Anchor.Z - player.Z).Length() > 42f)
                {
                    if ((f.Search -= dt) > 0f) continue;
                    // a new home near the player, preferring meadows
                    Vector3 best = default; float bestScore = -1;
                    for (int k = 0; k < 6; k++)
                    {
                        var c = Around(player, 5f, 32f);
                        if (!Open(c.X, c.Z) || !Warm(c.X, c.Z)) continue;
                        float score = Meadow(c.X, c.Z) + (float)rnd.NextDouble() * 0.5f;
                        if (score > bestScore) { bestScore = score; best = c; }
                    }
                    if (bestScore < 0) { f.Alive = false; f.Search = SearchAgain * (0.5f + (float)rnd.NextDouble()); butterflySwarm.Hide(i); continue; }
                    best.Y = world.HF.Height(best.X, best.Z);
                    f.Anchor = best;
                    f.Pos = best + new Vector3(0, 0.8f, 0);
                    f.Vel = Vector3.Zero;
                    f.Alive = true;
                }
                else if (!Sight.Sees(f.Pos, 0.3f)) continue;   // (it waits where it was last seen)
                // flutter: a wandering steer around the anchor, bobbing, now and then a rest on a flower
                if (f.Rest > 0)
                {
                    f.Rest -= dt;
                    butterflySwarm.Set(i, Facing(f.Pos, f.Vel.LengthSquared() > 0.0001f ? f.Vel : Vector3.Forward, 1.5f), f.Col, new Color(0.25f, f.Phase, 0.3f, 1f));
                    continue;
                }
                f.Wander += ((float)rnd.NextDouble() - 0.5f) * dt * 8f;
                var steer = new Vector3(Mathf.Cos(f.Wander), 0, Mathf.Sin(f.Wander)) * 1.2f;
                var home = f.Anchor - f.Pos; home.Y = 0;
                if (home.Length() > 2.5f) steer += home.Normalized() * 1.5f;
                float ground = world.HF.Height(f.Pos.X, f.Pos.Z);
                float h = f.Pos.Y - ground;
                steer.Y = (0.9f + Mathf.Sin(time * 1.3f + i) * 0.5f - h) * 2f + Mathf.Sin(time * 9f + i * 3f) * 1.5f;
                f.Vel = f.Vel.Lerp(steer, dt * 2.5f);
                f.Pos += f.Vel * dt;
                if (f.Pos.Y < ground + 0.25f) f.Pos.Y = ground + 0.25f;
                if (h < 0.45f && rnd.NextDouble() < dt * 0.15) f.Rest = 1.5f + (float)rnd.NextDouble() * 2.5f;
                butterflySwarm.Set(i, Facing(f.Pos, f.Vel, 1.5f, Mathf.Sin(time * 3f + i) * 0.2f), f.Col, new Color(1f, f.Phase, 0.5f + f.Phase, 1f));
            }
        }

        void UpdateFireflies(float dt, Vector3 player, float night)
        {
            float fade = Noise.Smooth(0.5f, 0.9f, night) * (1f - Noise.Smooth(0.03f, 0.3f, rain));
            for (int i = 0; i < fireflies.Length; i++)
            {
                var f = fireflies[i];
                if (fade <= 0.01f) { f.Alive = false; fireflySwarm.Hide(i); continue; }
                if (!f.Alive || new Vector2(f.Anchor.X - player.X, f.Anchor.Z - player.Z).Length() > 34f)
                {
                    if ((f.Search -= dt) > 0f) continue;
                    var c = Around(player, 3f, 28f);
                    if (!Open(c.X, c.Z) || !Warm(c.X, c.Z)) { f.Alive = false; f.Search = SearchAgain * (0.5f + (float)rnd.NextDouble()); fireflySwarm.Hide(i); continue; }
                    c.Y = world.HF.Height(c.X, c.Z) + 0.4f + (float)rnd.NextDouble() * 1.8f;
                    f.Anchor = c; f.Pos = c; f.Alive = true;
                    f.Wander = (float)rnd.NextDouble() * Mathf.Tau;
                }
                else if (!Sight.Sees(f.Pos, 0.3f)) continue;
                f.Wander += ((float)rnd.NextDouble() - 0.5f) * dt * 3f;
                var drift = new Vector3(Mathf.Cos(f.Wander), Mathf.Sin(time * 0.7f + i) * 0.4f, Mathf.Sin(f.Wander)) * 0.35f;
                var back = f.Anchor - f.Pos;
                if (back.Length() > 2f) drift += back.Normalized() * 0.3f;
                f.Pos += drift * dt;
                fireflySwarm.Set(i, new Transform3D(Basis.Identity, f.Pos), Colors.White, new Color(f.Phase, fade, 0, 1));
            }
        }

        void UpdateBees(float dt, Vector3 player, bool day)
        {
            int n = 0;
            if (day)
                foreach (var h in hives)
                {
                    if (new Vector2(h.X - player.X, h.Z - player.Z).Length() > 35f || !Sight.Sees(h, 2f)) continue;
                    for (int k = 0; k < BeesPerHive && n < MaxBees; k++, n++)
                    {
                        float a = time * (1.6f + k * 0.35f) + k * 1.7f + h.X;
                        float r = 0.5f + 0.5f * Mathf.Sin(time * 0.9f + k * 2.1f) + 0.4f;
                        var pos = h + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(time * 2.3f + k) * 0.35f + 0.2f, Mathf.Sin(a * 1.3f) * r);
                        var dir = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                        beeSwarm.Set(n, Facing(pos, dir, 1.6f), Colors.White, new Color(1f, k * 0.25f, 0.5f, 1f));
                    }
                }
            for (; n < MaxBees; n++) beeSwarm.Hide(n);
        }
    }
}
