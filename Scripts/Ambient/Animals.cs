// The farm and pond animals that make the world feel lived in: chickens pecking around their coops, ducks paddling on
// the lake and the ponds (ducklings in a row behind their mother), sheep and cows on their pastures (they lie down now
// and then, and at night), pigs in their pens (rooting about, trotting, piglets tagging after the sow, a nap in the mud).
// Their shapes are in AnimalMeshes.cs (smooth and rounded like the characters), animated procedurally: the four-legged ones walk,
// trot and run on jointed legs (BeastRig.cs), a hen steps along with her head held still, heads bob, peck, graze and root. Each one wanders around its yard (WorldPlan yards) with a tiny state machine and shies away
// from the player. Meshes are built once per look and shared.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    /// <summary>(Rear: a polar bear up on its hind legs, at a player who came too close, or a dolphin that was petted; it
    /// stays put like Idle. Leap: a dolphin out of the water and in again; it goes on ahead at a run.)</summary>
    public enum AnimalState { Idle, Walk, Graze, Flee, Follow, Rest, Led, Rear, Leap }

    public abstract partial class Animal : Node3D
    {
        // Where it stands and whether it is shown, kept here as well: the feature asks all of the hundreds there are every
        // frame, and an answer from the engine takes longer than all that is done with it.
        Vector3 place;
        bool shown = true;
        public new Vector3 Position { get => place; set { place = value; base.Position = value; } }
        public new bool Visible { get => shown; set { shown = value; base.Visible = value; } }

        public P2 Home;
        public float Radius = 5f;
        public float Yaw;
        public AnimalState State = AnimalState.Idle;
        /// <summary>A duckling follows this one.</summary>
        public Animal Leader;
        /// <summary>Swimmers on a pond that is not part of the terrain's water (the village duck pond): its surface height.</summary>
        public float? PondLevel;
        /// <summary>A favourite spot in the yard (the pigs' mud wallow).</summary>
        public P2? Spot;
        /// <summary>Away for now: its whole yard is under a player's plot.</summary>
        public bool Away;
        /// <summary>The player took this one somewhere (HerdingFeature): where it may stand now, instead of the rules of its
        /// old yard, and which steps a fence or a wall stops. It is used to people and no longer runs from them.</summary>
        public Func<P2, bool> Walkable;
        public Func<P2, P2, bool> Blocked;
        /// <summary>On a rope (State Led): the spot behind the player it walks to.</summary>
        public Vector3 LeadTo;
        /// <summary>Who leads it on a rope (in every game: the one that simulates it sets it, the copies hear it).</summary>
        public IAvatar LedBy;
        /// <summary>Can the player put a rope on it and lead it away?</summary>
        public virtual bool Leadable => false;
        /// <summary>What the prompts call it.</summary>
        public virtual string Kind => Called;
        /// <summary>The name of its class in small letters ("chicken").</summary>
        string Called => called ??= GetType().Name.ToLowerInvariant();
        string called;
        /// <summary>Where a rope goes round its neck.</summary>
        public Vector3 NeckPoint => head.GlobalTransform * NeckLocal;
        protected virtual Vector3 NeckLocal => new(0, 0.02f, 0.06f);
        /// <summary>How fast it trots along on a rope.</summary>
        protected virtual float LeadSpeed => 6.2f;
        protected GameWorld world;
        protected WorldPlan plan;
        protected Random rnd;
        protected Node3D body, head, tail;
        /// <summary>The legs, the bending back and the stride of one on four legs.</summary>
        private protected BeastRig beast;
        protected float speed, stateT, time;
        /// <summary>How fast a walk goes (times WalkSpeed): a trot, a piglet's dash.</summary>
        protected float pace = 1f;
        protected Vector3 target;

        protected virtual float WalkSpeed => 0.7f;
        protected virtual float RunSpeed => 2.4f;
        protected virtual float FleeRadius => 3f;
        protected virtual float TurnRate => 4f;
        protected virtual bool Swims => false;
        /// <summary>A walk is there this near its target.</summary>
        protected virtual float ArriveRadius => 0.25f;
        /// <summary>How far from home a fright may chase it (pigs stay inside their fence).</summary>
        protected virtual float RoamLimit => Radius * 1.2f;
        protected bool Night => world.Time.Night > 0.6f;
        /// <summary>Hidden (and not animated) farther than this from the player.</summary>
        public virtual float ShowRange => 110f;
        /// <summary>How long it has not been stepped (seconds).</summary>
        public float Waited;
        /// <summary>The room it takes at most, whatever it does (metres round, and high): for whether anybody sees it.</summary>
        protected virtual float Room => 1.5f;
        /// <summary>How long it may go without a step before anybody could tell (World/Sight.cs). On a rope it takes one every frame.</summary>
        public float Patience(Vector3 at) => State == AnimalState.Led ? 0f : Sight.Patience(at, Room, Room, speed);

        /// <summary>What it was made from: a look may go by it without a throw of its dice (rnd), which what it does next goes by.</summary>
        protected int Seed;

        public void Setup(GameWorld w, WorldPlan p, P2 home, float radius, int seed)
        {
            world = w; plan = p; Home = home; Radius = radius;
            rnd = new Random(seed);
            Seed = seed;
            Build();
            Casters(this);
            var start = PickTarget(home, radius * 0.8f) ?? home;
            Yaw = (float)rnd.NextDouble() * Mathf.Tau;
            Position = new Vector3(start.X, GroundY(start.X, start.Z), start.Z);
            target = Position;
            stateT = (float)rnd.NextDouble() * 3f;
            time = (float)rnd.NextDouble() * 10f;
        }

        protected abstract void Build();

        /// <summary>A player's plot came or went: one that stands on a plot now moves to a free spot of its yard (or stays
        /// away while there is none).</summary>
        public void Regrounded()
        {
            if (Walkable != null) { Position = new Vector3(Position.X, GroundY(Position.X, Position.Z), Position.Z); return; }
            if (!Away && !WorldLayout.NearLot(new P2(Position.X, Position.Z), 0.3f)) return;
            P2? t = null;
            for (int i = 0; i < 6 && t == null; i++) t = PickTarget(Home, i < 4 ? Radius : Radius * 1.5f);
            Away = t == null;
            if (t is not P2 q) return;
            Position = new Vector3(q.X, GroundY(q.X, q.Z), q.Z);
            target = Position;
            State = AnimalState.Idle;
            stateT = 1f;
        }

        protected static MeshInstance3D Part(Mesh m, string name) => new() { Mesh = m, Name = name, CastShadow = GeometryInstance3D.ShadowCastingSetting.On };

        readonly List<MeshInstance3D> casters = new();
        bool shadows = true;

        void Casters(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                if (c is MeshInstance3D mi && mi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) casters.Add(mi);
                Casters(c);
            }
        }

        /// <summary>Casts shadows only near the player: farther off it is a few pixels, and every part is drawn again in each
        /// shadow split it touches.</summary>
        public void SetShadows(bool on)
        {
            if (on == shadows) return;
            shadows = on;
            foreach (var m in casters) m.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }

        protected virtual float GroundY(float x, float z)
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
                if (Ok(p)) return p;
            }
            return null;
        }

        /// <summary>May it stand here? (An animal the player moved follows Walkable, the others their yard's rules.)</summary>
        protected bool Ok(P2 p) => Walkable != null ? Walkable(p) : OkAt(p);

        /// <summary>On the rope, or off it again (it stands where it is for a moment).</summary>
        public void SetLed(bool led)
        {
            State = led ? AnimalState.Led : AnimalState.Idle;
            stateT = led ? 0f : 1.5f;
            LeadTo = Position;
            target = Position;
        }

        protected virtual bool OkAt(P2 p)
        {
            if (Swims && PondLevel != null) return (p - Home).Length < Radius;
            float w = world.HF.WaterAt(p.X, p.Z);
            if (Swims) return !float.IsNaN(w) && w - world.HF.Height(p.X, p.Z) > 0.3f;
            if (!float.IsNaN(w)) return false;
            if (WorldLayout.NearLot(p, 0.5f)) return false;
            if (plan.OnProp(p.X, p.Z, 0.25f)) return false;   // a trough, a sty, a fence piece (also in their own yard)
            if (plan.Blocks(p.X, p.Z, 0.25f, fields: false) && WorldLayout.SiteAt(p, 0f) == null) return false;
            return world.HF.Slope(p.X, p.Z) < 0.3f;
        }

        public float Speed => speed;

        // ---- a copy of an animal in someone else's world (SharedWorld.Follower): it goes where their game says

        NetFollow net;
        AnimalState netState;

        public void NetTo(Vector3 pos, float yaw, float spd, AnimalState st)
        {
            net.Set(pos, yaw, spd);
            netState = st;
            // (a jump, or one that was out of sight: there now, so it is shown where it is)
            if (Position.DistanceTo(pos) > 6f) { Position = pos; Yaw = yaw; }
        }

        /// <summary>The copy's step: toward the last update, animated as the real one.</summary>
        public void FollowNet(float dt)
        {
            time += dt;
            var (pos, yaw) = net.Step(Position, Yaw, dt, 6f);
            speed = net.Speed;
            State = netState;
            Yaw = yaw;
            Position = pos;
            Rotation = new Vector3(0, Yaw, 0);
            Animate(dt);
        }

        /// <summary>One step: behaviour (when near enough to matter) and animation. player: the nearest player.</summary>
        public void Step(float dt, Vector3 player, float fright = 1f)
        {
            time += dt;
            stateT -= dt;
            var pos = Position;
            var toPlayer = new Vector2(player.X - pos.X, player.Z - pos.Z);
            float pd = toPlayer.Length();
            Sense(player, pd, dt);
            // a resting animal lets you come closer before it gets up
            float flee = FleeRadius * fright;
            if (Walkable == null && State != AnimalState.Led && State != AnimalState.Follow && pd < (State == AnimalState.Rest ? flee * 0.55f : flee) && State != AnimalState.Flee)
            {
                State = AnimalState.Flee;
                stateT = 1.2f + (float)rnd.NextDouble();
                var away = new P2(pos.X, pos.Z) - new P2(player.X, player.Z);
                float al = Mathf.Max(away.Length, 0.01f);
                var dest = new P2(pos.X, pos.Z) + away * (4f * Mathf.Max(1f, fright * 0.8f) / al);
                var hc = dest - Home;
                if (hc.Length > RoamLimit) dest = Home + hc * (RoamLimit / hc.Length);
                if (Ok(dest)) target = new Vector3(dest.X, 0, dest.Z);
                else State = AnimalState.Idle;
            }
            float want = 0;
            switch (State)
            {
                case AnimalState.Idle:
                case AnimalState.Graze:
                case AnimalState.Rest:
                case AnimalState.Rear:
                    if (stateT <= 0) NextState();
                    break;
                case AnimalState.Walk:
                case AnimalState.Flee:
                    {
                        var d = new Vector2(target.X - pos.X, target.Z - pos.Z);
                        if (State == AnimalState.Walk && d.Length() < ArriveRadius) { Arrived(); break; }
                        if (d.Length() < 0.25f || stateT <= -6f) { NextState(); break; }
                        if (State == AnimalState.Flee && stateT <= 0) { NextState(); break; }
                        TurnToward(d, dt);
                        want = State == AnimalState.Flee ? RunSpeed : WalkSpeed * pace;
                        break;
                    }
                case AnimalState.Leap:
                    if (stateT <= 0) NextState();
                    else want = RunSpeed;
                    break;
                case AnimalState.Led:
                    {
                        // keeps up with the rope: an amble when it is slack, a trot when the player runs
                        var d = new Vector2(LeadTo.X - pos.X, LeadTo.Z - pos.Z);
                        float dl = d.Length();
                        if (dl > 0.3f) { TurnToward(d, dt * 2.5f); want = Mathf.Clamp(dl * 2.4f, WalkSpeed, LeadSpeed); }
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
            speed = Mathf.MoveToward(speed, want, dt * (State == AnimalState.Led ? 12f : 4f));
            var fwd = Forward();
            var next = pos + fwd * speed * dt;
            if (Blocked != null && speed > 0f && Blocked(new P2(pos.X, pos.Z), new P2(next.X, next.Z)))
            {
                // a fence in the way: stop, and think of somewhere else to go
                next = pos;
                speed = 0f;
                if (State is AnimalState.Walk or AnimalState.Flee) NextState();
            }
            pos = next;
            pos.Y = GroundY(pos.X, pos.Z);
            Position = pos;
            Rotation = new Vector3(0, Yaw, 0);
            Animate(dt);
        }

        protected void TurnToward(Vector2 d, float dt)
        {
            float want = Mathf.Atan2(-d.X, -d.Y);
            Yaw = Mathf.LerpAngle(Yaw, want, Mathf.Min(1f, dt * TurnRate));
        }

        public Vector3 Forward() => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));

        /// <summary>Each step, before it moves: the nearest player and how far off (on the ground) they are.</summary>
        protected virtual void Sense(Vector3 player, float distance, float dt) { }

        /// <summary>A walk reached its target.</summary>
        protected virtual void Arrived() => NextState();

        /// <summary>Lies down for a while where it is.</summary>
        protected void LieDown(float minS, float maxS)
        {
            State = AnimalState.Rest;
            stateT = minS + (float)rnd.NextDouble() * (maxS - minS);
        }

        protected virtual void NextState()
        {
            pace = 1f;
            double r = rnd.NextDouble();
            if (r < 0.45)
            {
                var t = PickTarget(Home, Radius);
                if (t is P2 p) { target = new Vector3(p.X, 0, p.Z); State = AnimalState.Walk; stateT = 0; return; }
            }
            State = r < 0.8 ? AnimalState.Graze : AnimalState.Idle;
            stateT = 1.5f + (float)rnd.NextDouble() * 4f;
        }

        /// <summary>For the galleries: settle into a state's pose (grazing, lying down, mid stride) and hold it.</summary>
        internal void Pose(AnimalState state)
        {
            State = state;
            if (state == AnimalState.Walk) speed = WalkSpeed;
            for (int i = 0; i < 200; i++) Animate(0.05f);
        }

        protected abstract void Animate(float dt);

        // ---- on four legs

        /// <summary>Its body, with a head and a tail that ride it (null: none), each at its place in the body mesh.</summary>
        private protected void Stand(Model.BeastPlan plan, Mesh skin, Mesh headMesh, Vector3 headAt, Mesh tailMesh, Vector3 tailAt)
        {
            beast = new BeastRig(this, plan, skin);
            body = beast.Body;
            head = new Node3D { Name = "Head", Position = headAt };
            beast.Fore.AddChild(head);
            head.AddChild(Part(headMesh, "HeadMesh"));
            if (tailMesh == null) return;
            tail = new Node3D { Name = "Tail", Position = tailAt };
            beast.Aft.AddChild(tail);
            tail.AddChild(Part(tailMesh, "TailMesh"));
        }

        Func<float, float, float> groundAt;
        /// <summary>How steep it goes at most (radians).</summary>
        private protected virtual float Steepest => 0.5f;

        /// <summary>Its stride goes on as fast as it goes and turns, and it stands along the slope, each foot on the ground under it
        /// (flat 0..1: how much it lies down instead).</summary>
        private protected void GoOn(float dt, float flat = 0f)
        {
            if (world != null) groundAt ??= GroundY;
            Rotation = new Vector3(beast.GoOn(dt, speed, Yaw, Position, Scale.X, groundAt, Steepest, flat), Yaw, 0);
        }
    }

    // ---------------------------------------------------------------------- chickens

    public sealed partial class Chicken : Animal
    {
        public override float ShowRange => 65f;
        static readonly Dictionary<int, (Mesh Body, Mesh Head)> looks = new();
        static readonly Color[] Feathers = { Palette.Hex("#fbf7ee"), Palette.Hex("#c98b4a"), Palette.Hex("#8a5a3a"), Palette.Hex("#f4e3b0"), Palette.Hex("#3a3236") };
        protected override float WalkSpeed => 0.6f;
        protected override float RunSpeed => 2.6f;
        protected override float FleeRadius => 2.4f;
        float peck, stride;
        BoneMesh skin;
        /// <summary>Her hips (the body mesh's frame), how long her legs are, how high her body rides.</summary>
        static readonly Vector3 Hip = new(0.055f, -0.08f, 0.01f);
        const float LegLen = 0.134f, BodyY = 0.215f;

        protected override void Build()
        {
            int look = rnd.Next(Feathers.Length);
            if (look is 1 or 2 && Seed % 3 == 0) look += Feathers.Length;     // a cock
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = AnimalMeshes.Chicken(Feathers[look % Feathers.Length], look >= Feathers.Length);
            body = new Node3D { Name = "Body", Position = new Vector3(0, BodyY, 0) };
            AddChild(body);
            // (the body and the legs are one mesh: a bone for the body, two for each leg)
            Vector3 l = Hip with { X = -Hip.X }, r = Hip, foot = new(0, -LegLen, 0);
            skin = new BoneMesh { Name = "BodyMesh", CastShadow = GeometryInstance3D.ShadowCastingSetting.On }.Setup(m.Body, new[] { Vector3.Zero, l, l + foot, r, r + foot }, new Aabb(new Vector3(-0.35f, -0.1f, -0.45f), new Vector3(0.7f, 0.8f, 0.95f)));
            AddChild(skin);
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.12f, -0.14f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
        }

        protected override void Animate(float dt)
        {
            // two legs that step in turn, each foot still on the ground while it carries, its toes closed as it comes through
            var g = new Model.Gait(Mathf.Min(Model.Gait.Of(speed, LegLen) * 0.8f, 2.25f));
            float reach = 1.25f * LegLen * g.Reach;
            stride += dt * (speed < 0.03f ? 1.5f : speed * g.Duty / reach);
            stride -= Mathf.Floor(stride);
            float go = g.Go, twice = stride * 2f % 1f;
            if (State == AnimalState.Graze) peck += dt * 7f; else peck = 0;
            float down = State == AnimalState.Graze ? Mathf.Max(0, Mathf.Sin(peck)) : 0;
            // she sways over the foot that carries; a run is a waddle with her head out
            float run = Mathf.Clamp((speed - 1f) / 1.2f, 0f, 1f), sway = Mathf.Sin(Mathf.Tau * (stride - 0.05f));
            body.Position = new Vector3(sway * 0.008f * go, BodyY + go * (0.008f * Mathf.Cos(Mathf.Tau * (twice - 0.35f)) - 0.006f - 0.012f * run), 0);
            body.Rotation = new Vector3(-down * 0.35f - run * 0.16f, sway * 0.05f * go, -sway * (0.07f + 0.08f * run) * go);
            // the head stays where it is in the world while the body goes on under it, then darts ahead: twice a stride
            float hold = twice < 0.6f ? twice / 0.6f : 1f - Model.Gait.Step((twice - 0.6f) / 0.4f), dart = Mathf.Min(0.055f, reach * 0.8f) * (1f - 0.7f * run) * go;
            head.Position = new Vector3(0, 0.12f - down * 0.12f, -0.14f - down * 0.05f + (hold - 0.5f) * dart - 0.02f * run);
            head.Rotation = new Vector3(-down * 1.2f + run * 0.12f, State == AnimalState.Idle ? Mathf.Sin(time * 1.7f) * 0.6f : 0, 0) - body.Rotation * go * 0.8f * (1f - down);
            var at = body.Transform;
            skin.Place(0, at);
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var h = g.Foot(2 + i, stride);
                var foot = new Vector3(sx * Hip.X * (1f - 0.25f * go), BodyY + Hip.Y - LegLen + h.Y * LegLen * 1.5f, Hip.Z + h.Z * reach / g.Reach);
                var hip = at * new Vector3(sx * Hip.X, Hip.Y, Hip.Z);
                var up = (hip - foot).Normalized();
                // (the shank points from the foot to the hip; how much of it the feathers hide goes by how high the foot is)
                var lean = new Basis(new Quaternion(Vector3.Up, up));
                skin.Place(1 + 2 * i, new Transform3D(lean, foot + up * LegLen));
                skin.Place(2 + 2 * i, new Transform3D(new Basis(Vector3.Right, -h.Tip * 0.8f), foot));
            }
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

        static (Mesh, Mesh) Meshes(int look) => AnimalMeshes.Duck(look);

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
        public override bool Leadable => true;
        static readonly Dictionary<int, (Mesh Body, Mesh Head)> looks = new();
        /// <summary>Which of AnimalMeshes.Sheep's looks (-1: by its seed).</summary>
        public int Look = -1;
        protected override float WalkSpeed => 0.55f;
        protected override float RunSpeed => 1.8f;
        protected override float FleeRadius => 2.6f;
        float graze, rest;

        protected override void Build()
        {
            float s = rnd.NextDouble() < 0.25 ? 0.7f : 1f;   // some lambs
            int look = Look >= 0 ? Look : ((int)((uint)Seed * 2654435761u >> 16 & 0xffff) % 8) switch { 0 => 3, 1 or 2 => 1, 3 when s == 1f => 2, _ => 0 };   // one in eight is a ram, one brown
            if (!looks.TryGetValue(look, out var mesh)) looks[look] = mesh = Meshes(look);
            Scale = Vector3.One * s;
            Stand(Model.BeastPlan.Sheep, mesh.Body, mesh.Head, new Vector3(0, 0.13f, -0.42f), null, default);
        }

        static (Mesh, Mesh) Meshes(int look) => AnimalMeshes.Sheep(look);

        protected override void NextState()
        {
            // now and then, and mostly at night, a sheep lies down for a while
            if (rnd.NextDouble() < (Night ? 0.6 : 0.07)) { LieDown(10f, Night ? 40f : 25f); return; }
            base.NextState();
        }

        protected override void Animate(float dt)
        {
            graze = Mathf.MoveToward(graze, State == AnimalState.Graze ? 1f : 0f, dt * 2f);
            rest = Mathf.MoveToward(rest, State == AnimalState.Rest ? 1f : 0f, dt * 1.2f);
            GoOn(dt, rest);
            beast.Carry(rest, 0.33f, time);
            float low = graze * (1f - rest), nod = beast.Trunk.Nod + beast.Trunk.Pitch * 0.6f, run = beast.Run;
            head.Position = new Vector3(0, 0.13f - low * 0.3f - rest * 0.08f, -0.42f - low * 0.06f);
            head.Rotation = new Vector3(-low * 0.6f - nod - 0.1f * run + (State == AnimalState.Graze ? Mathf.Sin(time * 5f) * 0.05f : 0), State is AnimalState.Idle or AnimalState.Rest ? Mathf.Sin(time * 0.8f) * 0.4f : 0, 0);
            beast.Lie(rest);
            beast.Reach();
        }
    }

    // ---------------------------------------------------------------------- cows

    public sealed partial class Cow : Animal
    {
        public override bool Leadable => true;
        public override float ShowRange => 130f;
        static readonly Dictionary<int, (Mesh Body, Mesh Head, Mesh Tail)> looks = new();
        protected override float WalkSpeed => 0.5f;
        protected override float RunSpeed => 1.4f;
        protected override float FleeRadius => 2.2f;
        protected override Vector3 NeckLocal => new(0, 0.1f, -0.2f);   // (its head node is the base of the neck)
        float graze, rest;

        protected override void Build()
        {
            int look = rnd.Next(3);
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = Meshes(look);
            // the head node is the base of the neck, inside the chest: the neck swings from there, so it never comes apart
            Stand(Model.BeastPlan.Cow, m.Body, m.Head, new Vector3(0, 0.08f, -0.5f), m.Tail, new Vector3(0, 0.2f, 0.76f));
        }

        static (Mesh, Mesh, Mesh) Meshes(int look) => AnimalMeshes.Cow(look);

        protected override void NextState()
        {
            // a cow lies down to chew the cud now and then, and for the night
            if (rnd.NextDouble() < (Night ? 0.6 : 0.08)) { LieDown(12f, Night ? 45f : 30f); return; }
            base.NextState();
        }

        protected override void Animate(float dt)
        {
            graze = Mathf.MoveToward(graze, State == AnimalState.Graze ? 1f : 0f, dt * 1.5f);
            rest = Mathf.MoveToward(rest, State == AnimalState.Rest ? 1f : 0f, dt * 0.7f);
            GoOn(dt, rest);
            beast.Carry(rest, 0.47f, time);
            float low = graze * (1f - rest), nod = beast.Trunk.Nod * 1.2f + beast.Trunk.Pitch * 0.6f, run = beast.Run;
            head.Position = new Vector3(0, 0.08f - low * 0.3f, -0.5f - low * 0.04f);
            // chewing the cud while lying down: the head sways a little
            head.Rotation = new Vector3(-low * 0.85f - nod - 0.12f * run + (State == AnimalState.Graze ? Mathf.Sin(time * 4f) * 0.04f : 0) + rest * Mathf.Sin(time * 3f) * 0.03f,
                State is AnimalState.Idle or AnimalState.Rest ? Mathf.Sin(time * 0.6f) * 0.35f : 0, 0);
            // (the tail swings with the hips as it walks, and streams out behind at a run)
            tail.Rotation = new Vector3(0.1f - rest * 1.1f + 0.9f * run + 0.15f * beast.Going, 0, Mathf.Sin(time * 2.3f) * 0.35f * (1f - rest * 0.6f) * (1f - 0.6f * run) - beast.Trunk.Roll * 2f);
            beast.Lie(rest);
            beast.Reach();
        }
    }

    // ---------------------------------------------------------------------- pigs

    public sealed partial class Pig : Animal
    {
        public override bool Leadable => true;
        public override string Kind => Piglet ? "piglet" : "pig";
        public override float ShowRange => 90f;
        /// <summary>Breeds: 0 pink, 1 pink with dark spots, 2 ginger, 3 black with a pink saddle.</summary>
        public const int Looks = 4;
        public int Look = -1;
        /// <summary>A little one: smaller, quicker, and it tags along after its mother (Leader).</summary>
        public bool Piglet;
        static readonly Dictionary<int, (Mesh Body, Mesh Head, Mesh Tail)> looks = new();
        protected override float WalkSpeed => Piglet ? 0.75f : 0.6f;
        protected override float RunSpeed => Piglet ? 2.3f : 1.9f;
        protected override float FleeRadius => 2.3f;
        protected override float TurnRate => 5f;
        protected override float RoamLimit => Radius;
        float root, rest, flop, flopSide = 1f;
        bool napOnArrival, flopping;

        protected override void Build()
        {
            if (Look < 0) Look = rnd.Next(Looks);
            if (!looks.TryGetValue(Look, out var m)) looks[Look] = m = Meshes(Look);
            if (Piglet) Scale = Vector3.One * (0.5f + (float)rnd.NextDouble() * 0.1f);
            Stand(Model.BeastPlan.Pig, m.Body, m.Head, new Vector3(0, 0.05f, -0.4f), m.Tail, new Vector3(0, 0.1f, 0.5f));
        }

        static (Mesh, Mesh, Mesh) Meshes(int look) => AnimalMeshes.Pig(look);

        // the mud wallow is theirs to walk on
        protected override bool OkAt(P2 p) => (Spot is P2 s && (p - s).Length < 1.1f) || base.OkAt(p);

        /// <summary>A walk to somewhere within jitter of p (inside the pen).</summary>
        bool WalkTo(P2 p, float jitter)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.Tau, d = (float)rnd.NextDouble() * jitter;
                var q = p + new P2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
                if ((q - Home).Length > RoamLimit || !Ok(q)) continue;
                target = new Vector3(q.X, 0, q.Z);
                State = AnimalState.Walk;
                stateT = 0;
                return true;
            }
            return false;
        }

        void Nap()
        {
            LieDown(Night ? 25f : 8f, Night ? 60f : 20f);
            flopping = rnd.NextDouble() < 0.55;   // flat out on its side, or tucked up on its belly
            flopSide = rnd.NextDouble() < 0.5 ? -1f : 1f;
        }

        protected override void Arrived()
        {
            if (napOnArrival) { napOnArrival = false; Nap(); return; }
            NextState();
        }

        protected override void NextState()
        {
            pace = 1f;
            napOnArrival = false;
            // a nap: at night, and now and then by day in the mud
            if (rnd.NextDouble() < (Night ? 0.7 : 0.1))
            {
                if (!Night && Spot is P2 mud && WalkTo(mud, 0.7f)) { napOnArrival = true; return; }
                Nap();
                return;
            }
            // a piglet trots after its mother, and naps beside her
            if (Leader is Pig sow && rnd.NextDouble() < 0.45 && WalkTo(new P2(sow.Position.X, sow.Position.Z), 1.0f))
            {
                pace = 1.4f;
                napOnArrival = sow.State == AnimalState.Rest;
                return;
            }
            double r = rnd.NextDouble();
            if (r < 0.4 && PickTarget(Home, Radius) is P2 p)
            {
                target = new Vector3(p.X, 0, p.Z);
                State = AnimalState.Walk;
                stateT = 0;
                // mostly an amble; a trot, or a piglet's dash
                pace = Piglet && rnd.NextDouble() < 0.35 ? 2.6f : rnd.NextDouble() < 0.3 ? 1.6f : 1f;
                return;
            }
            // rooting about with the snout, or just standing
            State = r < 0.85 ? AnimalState.Graze : AnimalState.Idle;
            stateT = 2f + (float)rnd.NextDouble() * 4f;
        }

        protected override void Animate(float dt)
        {
            root = Mathf.MoveToward(root, State == AnimalState.Graze ? 1f : 0f, dt * 2.5f);
            rest = Mathf.MoveToward(rest, State == AnimalState.Rest ? 1f : 0f, dt * 1.4f);
            flop = Mathf.MoveToward(flop, State == AnimalState.Rest && flopping && rest > 0.9f ? 1f : 0f, dt * 1.1f);
            GoOn(dt, rest);
            beast.Carry(rest, Mathf.Lerp(0.27f, 0.3f, flop) + Mathf.Sin(time * 1.7f) * 0.005f, time);
            body.Rotation += new Vector3(-root * 0.12f, 0, flop * 1.3f * flopSide);
            // lying down it tucks its legs in; flat out on its side they stick out and paddle a little, dreaming
            beast.Lie(rest);
            for (int l = 0; l < 4; l++)
                beast.Aim(l, beast.Stand(l, Mathf.Sin(time * 2.2f + l * 1.3f) * 0.035f, 0.02f), 0.25f, Model.Gait.Step(flop * 2f), held: true);
            float nod = beast.Trunk.Nod + beast.Trunk.Pitch * 0.6f;
            // the head roots about with the snout, looks around when idle, rests on the ground
            float nuzzle = root * Mathf.Sin(time * 6.5f) * 0.08f;
            head.Position = new Vector3(0, 0.05f - root * 0.15f - rest * 0.05f + nuzzle * 0.3f, -0.4f - root * 0.04f);
            head.Rotation = new Vector3(-root * 0.5f - nod + nuzzle + rest * 0.15f, root * Mathf.Sin(time * 2.7f) * 0.3f + (State == AnimalState.Idle ? Mathf.Sin(time * 0.9f) * 0.4f : 0f), 0);
            // the curly tail wiggles, quickly when it is happy (trotting, rooting)
            float wiggle = speed > 0.1f || root > 0.5f ? 13f : 3f;
            tail.Rotation = new Vector3(0.2f, 0, Mathf.Sin(time * wiggle) * 0.5f * (1f - rest * 0.8f));
            beast.Reach();
        }
    }
}
