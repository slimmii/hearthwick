// The farm and pond animals that make the world feel lived in: chickens pecking around their coops, ducks paddling on
// the lake and the ponds (ducklings in a row behind their mother), sheep on the pasture and cows in their field. Chunky
// toy shapes like the horses (Scripts/Horses/Horse.cs), animated procedurally: legs swing with the speed, heads bob,
// peck and graze. Each one wanders around its yard (WorldPlan yards) with a tiny state machine and shies away from the
// player. Meshes are built once per look and shared.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public enum AnimalState { Idle, Walk, Graze, Flee, Follow }

    public abstract partial class Animal : Node3D
    {
        public P2 Home;
        public float Radius = 5f;
        public float Yaw;
        public AnimalState State = AnimalState.Idle;
        /// <summary>A duckling follows this one.</summary>
        public Animal Leader;
        /// <summary>Swimmers on a pond that is not part of the terrain's water (the village duck pond): its surface height.</summary>
        public float? PondLevel;
        protected GameWorld world;
        protected WorldPlan plan;
        protected Random rnd;
        protected Node3D body, head, tail;
        protected readonly List<Node3D> legs = new();
        protected float speed, stateT, phase, time;
        protected Vector3 target;

        protected virtual float WalkSpeed => 0.7f;
        protected virtual float RunSpeed => 2.4f;
        protected virtual float FleeRadius => 3f;
        protected virtual float TurnRate => 4f;
        protected virtual float LegSwing => 0.6f;
        protected virtual float StrideRate => 9f;
        protected virtual bool Swims => false;
        /// <summary>Hidden (and not animated) farther than this from the player.</summary>
        public virtual float ShowRange => 110f;

        public void Setup(GameWorld w, WorldPlan p, P2 home, float radius, int seed)
        {
            world = w; plan = p; Home = home; Radius = radius;
            rnd = new Random(seed);
            Build();
            var start = PickTarget(home, radius * 0.8f) ?? home;
            Yaw = (float)rnd.NextDouble() * Mathf.Tau;
            Position = new Vector3(start.X, GroundY(start.X, start.Z), start.Z);
            target = Position;
            stateT = (float)rnd.NextDouble() * 3f;
            time = (float)rnd.NextDouble() * 10f;
        }

        protected abstract void Build();

        protected static MeshInstance3D Part(Mesh m, string name) => new() { Mesh = m, Name = name, CastShadow = GeometryInstance3D.ShadowCastingSetting.On };

        protected float GroundY(float x, float z)
        {
            if (Swims)
            {
                if (PondLevel is float lv) return lv;
                float w = world.HF.WaterAt(x, z);
                if (!float.IsNaN(w)) return w;
            }
            return world.HF.Height(x, z);
        }

        /// <summary>A free spot to walk to within r of c (land animals stay dry and off planned props; swimmers stay in deep enough water).</summary>
        protected P2? PickTarget(P2 c, float r)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, d = Mathf.Sqrt((float)rnd.NextDouble()) * r;
                var p = c + new P2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
                if (OkAt(p)) return p;
            }
            return null;
        }

        protected virtual bool OkAt(P2 p)
        {
            if (Swims && PondLevel != null) return (p - Home).Length < Radius;
            float w = world.HF.WaterAt(p.X, p.Z);
            if (Swims) return !float.IsNaN(w) && w - world.HF.Height(p.X, p.Z) > 0.3f;
            if (!float.IsNaN(w)) return false;
            foreach (var lot in WorldLayout.Lots) if (WorldLayout.LotDist(p, lot) < 0.5f) return false;
            if (plan.Blocks(p.X, p.Z, 0.25f, fields: false) && WorldLayout.SiteAt(p, 0f) == null) return false;
            return world.HF.Slope(p.X, p.Z) < 0.3f;
        }

        /// <summary>One step: behaviour (when near enough to matter) and animation.</summary>
        public void Step(float dt, Vector3 player)
        {
            time += dt;
            stateT -= dt;
            var pos = Position;
            var toPlayer = new Vector2(player.X - pos.X, player.Z - pos.Z);
            float pd = toPlayer.Length();
            if (State != AnimalState.Follow && pd < FleeRadius && State != AnimalState.Flee)
            {
                State = AnimalState.Flee;
                stateT = 1.2f + (float)rnd.NextDouble();
                var away = new P2(pos.X, pos.Z) - new P2(player.X, player.Z);
                float al = Mathf.Max(away.Length, 0.01f);
                var dest = new P2(pos.X, pos.Z) + away * (4f / al);
                var hc = dest - Home;
                if (hc.Length > Radius * 1.2f) dest = Home + hc * (Radius * 1.2f / hc.Length);
                if (OkAt(dest)) target = new Vector3(dest.X, 0, dest.Z);
                else State = AnimalState.Idle;
            }
            float want = 0;
            switch (State)
            {
                case AnimalState.Idle:
                case AnimalState.Graze:
                    if (stateT <= 0) NextState();
                    break;
                case AnimalState.Walk:
                case AnimalState.Flee:
                    {
                        var d = new Vector2(target.X - pos.X, target.Z - pos.Z);
                        if (d.Length() < 0.25f || stateT <= -6f) { NextState(); break; }
                        if (State == AnimalState.Flee && stateT <= 0) { NextState(); break; }
                        TurnToward(d, dt);
                        want = State == AnimalState.Flee ? RunSpeed : WalkSpeed;
                        break;
                    }
                case AnimalState.Follow:
                    if (Leader != null)
                    {
                        var lp = Leader.Position - Leader.Forward() * 0.55f;
                        var d = new Vector2(lp.X - pos.X, lp.Z - pos.Z);
                        if (d.Length() > 0.15f) { TurnToward(d, dt); want = Mathf.Min(Leader.speed * 1.2f + d.Length() * 1.5f, 1.4f); }
                    }
                    break;
            }
            speed = Mathf.MoveToward(speed, want, dt * 4f);
            var fwd = Forward();
            pos += fwd * speed * dt;
            pos.Y = GroundY(pos.X, pos.Z);
            Position = pos;
            Rotation = new Vector3(0, Yaw, 0);
            phase += speed * dt * StrideRate;
            Animate(dt);
        }

        protected void TurnToward(Vector2 d, float dt)
        {
            float want = Mathf.Atan2(-d.X, -d.Y);
            Yaw = Mathf.LerpAngle(Yaw, want, Mathf.Min(1f, dt * TurnRate));
        }

        public Vector3 Forward() => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));

        protected virtual void NextState()
        {
            double r = rnd.NextDouble();
            if (r < 0.45)
            {
                var t = PickTarget(Home, Radius);
                if (t is P2 p) { target = new Vector3(p.X, 0, p.Z); State = AnimalState.Walk; stateT = 0; return; }
            }
            State = r < 0.8 ? AnimalState.Graze : AnimalState.Idle;
            stateT = 1.5f + (float)rnd.NextDouble() * 4f;
        }

        protected virtual void Animate(float dt)
        {
            for (int i = 0; i < legs.Count; i++)
            {
                float s = Mathf.Sin(phase + (i % 2 == 0 ? 0 : Mathf.Pi) + (i >= 2 ? Mathf.Pi * 0.5f : 0)) * LegSwing * Mathf.Min(speed / WalkSpeed, 1.5f);
                legs[i].Rotation = new Vector3(s, 0, 0);
            }
        }
    }

    // ---------------------------------------------------------------------- chickens

    public sealed partial class Chicken : Animal
    {
        public override float ShowRange => 65f;
        static readonly Dictionary<int, (Mesh Body, Mesh Head, Mesh Leg)> looks = new();
        static readonly Color[] Feathers = { Palette.Hex("#fbf7ee"), Palette.Hex("#c98b4a"), Palette.Hex("#8a5a3a"), Palette.Hex("#f4e3b0"), Palette.Hex("#3a3236") };
        protected override float WalkSpeed => 0.6f;
        protected override float RunSpeed => 2.6f;
        protected override float FleeRadius => 2.4f;
        protected override float StrideRate => 16f;
        protected override float LegSwing => 0.7f;
        float peck;

        protected override void Build()
        {
            int look = rnd.Next(Feathers.Length);
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = Meshes(Feathers[look]);
            body = new Node3D { Name = "Body", Position = new Vector3(0, 0.22f, 0) };
            AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.12f, -0.14f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
            foreach (float sx in new[] { -1f, 1f })
            {
                var leg = new Node3D { Name = "Leg", Position = new Vector3(sx * 0.055f, -0.08f, 0.01f) };
                body.AddChild(leg);
                var lm = Part(m.Leg, "LegMesh");
                lm.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                leg.AddChild(lm);
                legs.Add(leg);
            }
        }

        static (Mesh, Mesh, Mesh) Meshes(Color f)
        {
            var bb = new MeshBuilder();
            bb.Ellipsoid(Vector3.Zero, new Vector3(0.15f, 0.14f, 0.19f), f, 7, 10);
            bb.Ellipsoid(new Vector3(0, 0.02f, -0.1f), new Vector3(0.11f, 0.12f, 0.1f), f, 6, 8);
            foreach (float sx in new[] { -1f, 1f })
                bb.Ellipsoid(new Vector3(sx * 0.13f, 0.01f, 0.02f), new Vector3(0.04f, 0.09f, 0.13f), f.Darkened(0.08f), 4, 8);
            for (int i = 0; i < 3; i++)
                using (bb.PushXf(new Transform3D(new Basis(Vector3.Right, -0.9f + i * 0.25f), new Vector3((i - 1) * 0.035f, 0.08f, 0.15f))))
                    bb.Ellipsoid(new Vector3(0, 0, 0.06f), new Vector3(0.035f, 0.02f, 0.09f), i == 1 ? f.Darkened(0.12f) : f, 3, 6);
            var hb = new MeshBuilder();
            hb.Sphere(new Vector3(0, 0.07f, -0.02f), 0.085f, f, 7, 10);
            hb.Cylinder(new Vector3(0, 0.06f, -0.09f), new Vector3(0, 0.05f, -0.17f), 0.035f, 0.0f, Palette.Hex("#f2a23a"), 6);
            for (int i = 0; i < 3; i++) hb.Sphere(new Vector3(0, 0.15f + (i == 1 ? 0.015f : 0f), -0.05f + i * 0.035f), 0.028f, Palette.Hex("#e0453a"), 4, 6);
            hb.Ellipsoid(new Vector3(0, 0.0f, -0.08f), new Vector3(0.018f, 0.03f, 0.015f), Palette.Hex("#e0453a"), 3, 5);
            foreach (float sx in new[] { -1f, 1f })
                hb.Sphere(new Vector3(sx * 0.06f, 0.09f, -0.07f), 0.016f, Palette.Ink, 3, 5);
            var lb = new MeshBuilder();
            var orange = Palette.Hex("#f2a23a");
            lb.Cylinder(Vector3.Zero, new Vector3(0, -0.13f, 0), 0.014f, 0.012f, orange, 5);
            for (int k = -1; k <= 1; k++) lb.Beam(new Vector3(0, -0.135f, 0), new Vector3(k * 0.035f, -0.14f, -0.06f), 0.012f, 0.008f, orange);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }

        protected override void Animate(float dt)
        {
            base.Animate(dt);
            // head: bobs with the steps, pecks the ground when grazing
            if (State == AnimalState.Graze) peck += dt * 7f; else peck = 0;
            float down = State == AnimalState.Graze ? Mathf.Max(0, Mathf.Sin(peck)) : 0;
            float bob = Mathf.Sin(phase * 2f) * 0.025f * Mathf.Min(speed, 1f);
            head.Position = new Vector3(0, 0.12f - down * 0.12f, -0.14f - down * 0.05f + bob);
            head.Rotation = new Vector3(-down * 1.2f, State == AnimalState.Idle ? Mathf.Sin(time * 1.7f) * 0.6f : 0, 0);
            body.Rotation = new Vector3(-down * 0.35f, 0, Mathf.Sin(phase) * 0.06f * Mathf.Min(speed, 1f));
            body.Position = new Vector3(0, 0.22f + Mathf.Abs(Mathf.Sin(phase)) * 0.02f * Mathf.Min(speed, 1f), 0);
        }
    }

    // ---------------------------------------------------------------------- ducks

    public sealed partial class Duck : Animal
    {
        public override float ShowRange => 85f;
        static readonly Dictionary<int, (Mesh Body, Mesh Head)> looks = new();
        public bool Duckling;
        protected override bool Swims => true;
        protected override float WalkSpeed => Duckling ? 0.5f : 0.45f;
        protected override float RunSpeed => 1.4f;
        protected override float FleeRadius => 2.5f;
        protected override float TurnRate => 2.5f;
        float dabble;

        protected override void Build()
        {
            int look = Duckling ? 3 : rnd.Next(3);
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = Meshes(look);
            float s = Duckling ? 0.5f : 1f;
            body = new Node3D { Name = "Body", Scale = Vector3.One * s };
            AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.16f, -0.16f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
        }

        static (Mesh, Mesh) Meshes(int look)
        {
            // 0 mallard drake, 1 brown hen, 2 white duck, 3 duckling
            var bodyC = look switch { 0 => Palette.Hex("#b9b3a6"), 1 => Palette.Hex("#a77a52"), 2 => Palette.White, _ => Palette.Hex("#f6d743") };
            var headC = look switch { 0 => Palette.Hex("#2f7d4a"), 1 => Palette.Hex("#8a6040"), 2 => Palette.White, _ => Palette.Hex("#f6d743") };
            var bb = new MeshBuilder();
            bb.Ellipsoid(new Vector3(0, 0.05f, 0), new Vector3(0.15f, 0.11f, 0.23f), bodyC, 7, 10);
            using (bb.PushXf(new Transform3D(new Basis(Vector3.Right, -0.6f), new Vector3(0, 0.1f, 0.2f))))
                bb.Ellipsoid(Vector3.Zero, new Vector3(0.07f, 0.04f, 0.09f), bodyC.Darkened(0.1f), 4, 7);
            foreach (float sx in new[] { -1f, 1f })
                bb.Ellipsoid(new Vector3(sx * 0.12f, 0.08f, 0.03f), new Vector3(0.04f, 0.06f, 0.15f), look == 0 ? Palette.Hex("#7a6a5a") : bodyC.Darkened(0.1f), 4, 7);
            if (look == 0) bb.Ellipsoid(new Vector3(0, 0.1f, -0.15f), new Vector3(0.09f, 0.08f, 0.06f), Palette.Hex("#8a4a3a"), 4, 7);
            var hb = new MeshBuilder();
            hb.Cylinder(new Vector3(0, -0.06f, 0.02f), new Vector3(0, 0.02f, 0), 0.055f, 0.05f, look == 0 ? Palette.White : headC, 6);
            hb.Sphere(new Vector3(0, 0.06f, 0), 0.075f, headC, 7, 10);
            using (hb.PushXf(new Vector3(0, 0.04f, -0.09f)))
                hb.Ellipsoid(Vector3.Zero, new Vector3(0.04f, 0.018f, 0.055f), Palette.Hex("#f2a23a"), 4, 6);
            foreach (float sx in new[] { -1f, 1f })
                hb.Sphere(new Vector3(sx * 0.055f, 0.08f, -0.035f), 0.014f, Palette.Ink, 3, 5);
            return (bb.ToMesh(), hb.ToMesh());
        }

        protected override void NextState()
        {
            double r = rnd.NextDouble();
            if (r < 0.6)
            {
                var t = PickTarget(Home, Radius);
                if (t is P2 p) { target = new Vector3(p.X, 0, p.Z); State = AnimalState.Walk; stateT = 0; return; }
            }
            State = r < 0.85 ? AnimalState.Idle : AnimalState.Graze;
            stateT = 1.5f + (float)rnd.NextDouble() * 3f;
        }

        protected override void Animate(float dt)
        {
            // bob on the water; dabble (tail up, head under) now and then
            if (State == AnimalState.Graze) dabble = Mathf.MoveToward(dabble, 1f, dt * 3f); else dabble = Mathf.MoveToward(dabble, 0f, dt * 3f);
            float bob = Mathf.Sin(time * 2.1f + Home.X) * 0.015f;
            body.Position = new Vector3(0, bob - 0.035f * (Duckling ? 0.5f : 1f), 0);
            body.Rotation = new Vector3(-dabble * 1.1f, 0, Mathf.Sin(time * 1.6f) * 0.05f);
            head.Rotation = new Vector3(dabble * 0.4f, State == AnimalState.Idle ? Mathf.Sin(time * 0.9f) * 0.5f : 0, 0);
        }
    }

    // ---------------------------------------------------------------------- sheep

    public sealed partial class Sheep : Animal
    {
        static (Mesh Body, Mesh Head, Mesh Leg) mesh;
        static bool built;
        protected override float WalkSpeed => 0.55f;
        protected override float RunSpeed => 1.8f;
        protected override float FleeRadius => 2.6f;
        protected override float StrideRate => 7f;
        protected override float LegSwing => 0.45f;
        float graze;

        protected override void Build()
        {
            if (!built) { mesh = Meshes(); built = true; }
            float s = rnd.NextDouble() < 0.25 ? 0.7f : 1f;   // some lambs
            Scale = Vector3.One * s;
            body = new Node3D { Name = "Body", Position = new Vector3(0, 0.62f, 0) };
            AddChild(body);
            body.AddChild(Part(mesh.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.12f, -0.46f) };
            body.AddChild(head);
            head.AddChild(Part(mesh.Head, "HeadMesh"));
            var hips = new[] { new Vector3(-0.17f, -0.22f, -0.28f), new Vector3(0.17f, -0.22f, -0.28f), new Vector3(-0.17f, -0.22f, 0.28f), new Vector3(0.17f, -0.22f, 0.28f) };
            foreach (var h in hips)
            {
                var leg = new Node3D { Name = "Leg", Position = h };
                body.AddChild(leg);
                leg.AddChild(Part(mesh.Leg, "LegMesh"));
                legs.Add(leg);
            }
        }

        static (Mesh, Mesh, Mesh) Meshes()
        {
            var wool = Palette.Hex("#f6f2e6");
            var face = Palette.Hex("#3a3236");
            var bb = new MeshBuilder();
            bb.Ellipsoid(Vector3.Zero, new Vector3(0.32f, 0.3f, 0.46f), wool, 7, 10);
            var rnd = new Random(5);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, el = (float)rnd.NextDouble() * 1.4f - 0.3f;
                var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(el) * 0.3f, Mathf.Sin(el) * 0.28f, Mathf.Sin(a) * Mathf.Cos(el) * 0.42f);
                bb.Sphere(d, 0.14f + (float)rnd.NextDouble() * 0.04f, wool.Darkened((float)rnd.NextDouble() * 0.05f), 4, 6);
            }
            bb.Sphere(new Vector3(0, 0.05f, 0.45f), 0.09f, wool, 4, 6);
            var hb = new MeshBuilder();
            hb.Ellipsoid(new Vector3(0, -0.02f, -0.08f), new Vector3(0.12f, 0.14f, 0.18f), face, 6, 9);
            hb.Sphere(new Vector3(0, 0.1f, 0.0f), 0.12f, wool, 5, 8);
            foreach (float sx in new[] { -1f, 1f })
            {
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Forward, sx * 0.4f), new Vector3(sx * 0.15f, 0.04f, -0.02f))))
                    hb.Ellipsoid(Vector3.Zero, new Vector3(0.08f, 0.025f, 0.045f), face, 3, 6);
                hb.Sphere(new Vector3(sx * 0.07f, 0.03f, -0.19f), 0.025f, Palette.White, 3, 5);
                hb.Sphere(new Vector3(sx * 0.072f, 0.03f, -0.208f), 0.012f, Palette.Ink, 3, 4);
            }
            var lb = new MeshBuilder();
            lb.Cylinder(Vector3.Zero, new Vector3(0, -0.4f, 0), 0.045f, 0.04f, face, 6);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh());
        }

        protected override void Animate(float dt)
        {
            base.Animate(dt);
            graze = Mathf.MoveToward(graze, State == AnimalState.Graze ? 1f : 0f, dt * 2f);
            head.Position = new Vector3(0, 0.12f - graze * 0.32f, -0.46f - graze * 0.05f);
            head.Rotation = new Vector3(-graze * 0.6f + (State == AnimalState.Graze ? Mathf.Sin(time * 5f) * 0.05f : 0), State == AnimalState.Idle ? Mathf.Sin(time * 0.8f) * 0.4f : 0, 0);
            body.Position = new Vector3(0, 0.62f + Mathf.Abs(Mathf.Sin(phase)) * 0.03f * Mathf.Min(speed, 1f), 0);
        }
    }

    // ---------------------------------------------------------------------- cows

    public sealed partial class Cow : Animal
    {
        public override float ShowRange => 130f;
        static readonly Dictionary<int, (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail)> looks = new();
        protected override float WalkSpeed => 0.5f;
        protected override float RunSpeed => 1.4f;
        protected override float FleeRadius => 2.2f;
        protected override float StrideRate => 5.5f;
        protected override float LegSwing => 0.4f;
        float graze;

        protected override void Build()
        {
            int look = rnd.Next(3);
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = Meshes(look);
            body = new Node3D { Name = "Body", Position = new Vector3(0, 0.98f, 0) };
            AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.12f, -0.72f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.22f, 0.68f) };
            body.AddChild(tail);
            tail.AddChild(Part(m.Tail, "TailMesh"));
            var hips = new[] { new Vector3(-0.22f, -0.3f, -0.42f), new Vector3(0.22f, -0.3f, -0.42f), new Vector3(-0.22f, -0.3f, 0.42f), new Vector3(0.22f, -0.3f, 0.42f) };
            foreach (var h in hips)
            {
                var leg = new Node3D { Name = "Leg", Position = h };
                body.AddChild(leg);
                leg.AddChild(Part(m.Leg, "LegMesh"));
                legs.Add(leg);
            }
        }

        static (Mesh, Mesh, Mesh, Mesh) Meshes(int look)
        {
            var coat = look == 2 ? Palette.Hex("#b9733f") : Palette.White;
            var spot = look == 0 ? Palette.Hex("#3a3236") : look == 1 ? Palette.Hex("#8a5a3b") : Palette.White;
            var pink = Palette.Hex("#f3b2b2");
            var bb = new MeshBuilder();
            bb.RoundBox(Vector3.Zero, new Vector3(0.66f, 0.6f, 1.32f), 0.26f, coat, 3);
            var rnd = new Random(look * 7 + 1);
            for (int i = 0; i < 6; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1;
                var p = new Vector3(sx * 0.33f, (float)rnd.NextDouble() * 0.3f - 0.1f, (float)rnd.NextDouble() * 1.0f - 0.5f);
                bb.Ellipsoid(p, new Vector3(0.025f, 0.13f + (float)rnd.NextDouble() * 0.06f, 0.17f + (float)rnd.NextDouble() * 0.08f), spot, 4, 8);
            }
            bb.Ellipsoid(new Vector3(0, 0.3f, -0.1f), new Vector3(0.2f, 0.02f, 0.22f), spot, 3, 8);
            bb.Ellipsoid(new Vector3(0, -0.3f, 0.3f), new Vector3(0.13f, 0.08f, 0.13f), pink, 4, 8);
            var hb = new MeshBuilder();
            hb.RoundBox(new Vector3(0, 0, -0.12f), new Vector3(0.38f, 0.36f, 0.44f), 0.14f, coat, 3);
            hb.RoundBox(new Vector3(0, -0.06f, -0.36f), new Vector3(0.34f, 0.22f, 0.18f), 0.08f, pink, 2);
            hb.Ellipsoid(new Vector3(0, 0.17f, -0.1f), new Vector3(0.12f, 0.04f, 0.12f), spot, 3, 6);
            foreach (float sx in new[] { -1f, 1f })
            {
                hb.Ellipsoid(new Vector3(sx * 0.07f, -0.07f, -0.455f), new Vector3(0.025f, 0.018f, 0.01f), Palette.Ink, 3, 6);
                hb.Sphere(new Vector3(sx * 0.15f, 0.07f, -0.3f), 0.03f, Palette.Ink, 3, 6);
                hb.Sphere(new Vector3(sx * 0.155f, 0.08f, -0.32f), 0.01f, Palette.White, 2, 4);
                hb.Cylinder(new Vector3(sx * 0.13f, 0.17f, -0.05f), new Vector3(sx * 0.24f, 0.26f, -0.07f), 0.035f, 0.012f, Palette.Hex("#f4e3b0"), 6);
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Forward, sx * 0.3f), new Vector3(sx * 0.24f, 0.08f, -0.02f))))
                    hb.Ellipsoid(Vector3.Zero, new Vector3(0.1f, 0.03f, 0.06f), coat, 3, 6);
            }
            var lb = new MeshBuilder();
            lb.Cylinder(Vector3.Zero, new Vector3(0, -0.56f, 0), 0.09f, 0.08f, coat, 7);
            lb.Cylinder(new Vector3(0, -0.56f, 0), new Vector3(0, -0.68f, 0), 0.085f, 0.09f, Palette.Hex("#3a3236"), 7);
            var tb = new MeshBuilder();
            tb.Cylinder(Vector3.Zero, new Vector3(0, -0.55f, 0.06f), 0.025f, 0.02f, coat, 5);
            tb.Ellipsoid(new Vector3(0, -0.6f, 0.06f), new Vector3(0.05f, 0.08f, 0.05f), spot == Palette.White ? Palette.Hex("#8a5a3b") : spot, 4, 6);
            return (bb.ToMesh(), hb.ToMesh(), lb.ToMesh(), tb.ToMesh());
        }

        protected override void Animate(float dt)
        {
            base.Animate(dt);
            graze = Mathf.MoveToward(graze, State == AnimalState.Graze ? 1f : 0f, dt * 1.5f);
            head.Position = new Vector3(0, 0.12f - graze * 0.5f, -0.72f - graze * 0.08f);
            head.Rotation = new Vector3(-graze * 0.5f + (State == AnimalState.Graze ? Mathf.Sin(time * 4f) * 0.04f : 0), State == AnimalState.Idle ? Mathf.Sin(time * 0.6f) * 0.35f : 0, 0);
            tail.Rotation = new Vector3(0.1f, 0, Mathf.Sin(time * 2.3f) * 0.35f);
        }
    }
}
