// The polar bear: it lives in the caves of the mountains (Caves/Model/CaveLayout.cs says which cave holds how many bears
// and cubs; AmbientFeature puts them in their den). It sleeps in the den a good part of the time, curled up, and between
// naps ambles about the cave: round the room it is in, or along the tunnels to another (Cave.Route), swinging its head.
// It does not run from anyone. Come too close and it turns to face you and rears up on its hind legs, huffing, then
// drops down and goes about its business (it does that again only after a while; one woken in the den gets up first).
// A cub keeps close to its mother, along the tunnels too, and only sits up to look at you.
// Its feet are on the cave's floor (Cave.FloorAt), not the heights. Sketched in tools/blender_sketch/animals.py (scene
// "PolarBear"), meshes in AnimalMeshes.PolarBear.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Caves;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public sealed partial class PolarBear : Animal
    {
        /// <summary>Its cave (set before Setup: it starts in the den).</summary>
        public Cave Cave { get => cave; set { cave = value; room = value.Den; } }
        Cave cave;
        /// <summary>A cub: small, follows its mother (Leader).</summary>
        public bool Cub;
        public override string Kind => Cub ? "polar bear cub" : "polar bear";
        public override float ShowRange => 90f;
        public const float CubSize = 0.46f;
        /// <summary>How near a player may come before it rears up, and how soon it does so again.</summary>
        public const float NoticeRange = 6.5f, RearCooldown = 18f;
        static (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail) grown, young;
        static bool builtGrown, builtYoung;
        protected override float WalkSpeed => Cub ? 0.85f : 0.8f;
        protected override float RunSpeed => Cub ? 2.4f : 2.2f;
        protected override float FleeRadius => 0f;
        protected override float StrideRate => Cub ? 10f : 4.6f;
        protected override float LegSwing => 0.42f;
        protected override float TurnRate => 2.2f;
        protected override float RoamLimit => 1000f;
        protected override float ArriveRadius => Cub ? 0.35f : 0.6f;
        protected override Vector3 NeckLocal => new(0, 0.1f, -0.2f);

        /// <summary>The waypoints of a walk along the tunnels, still to go (the walk's target is the one before them).</summary>
        readonly Queue<Vector3> route = new();
        int room;
        bool placed, resume;
        Vector3 resumeTo;
        /// <summary>A walk gives up after this long (the base gives up after 6 s: a bear's walks are long and slow).</summary>
        const float WalkPatience = 30f;
        float rear, rest, sway, cooldown, huff;
        Vector3 facing;

        protected override void Build()
        {
            if (Cub) { if (!builtYoung) { young = AnimalMeshes.PolarBear(true); builtYoung = true; } }
            else if (!builtGrown) { grown = AnimalMeshes.PolarBear(false); builtGrown = true; }
            var m = Cub ? young : grown;
            Scale = Vector3.One * (Cub ? CubSize : 0.94f + (float)rnd.NextDouble() * 0.12f);
            body = new Node3D { Name = "Body", Position = new Vector3(0, AnimalMeshes.BearBodyY, 0) };
            AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.04f, -0.56f) };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.1f, 0.62f) };
            body.AddChild(tail);
            tail.AddChild(Part(m.Tail, "TailMesh"));
            foreach (var h in AnimalMeshes.BearHips)
            {
                var leg = new Node3D { Name = "Leg", Position = h };
                body.AddChild(leg);
                leg.AddChild(Part(m.Leg, "LegMesh"));
                legs.Add(leg);
            }
        }

        /// <summary>Puts it in its cave's den (after Setup has built it): the grown ones each in a place of their own round
        /// the hollow (slot), a cub against its mother's side.</summary>
        public void Settle(int slot)
        {
            var den = Cave.Rooms[Cave.Den];
            P2 at;
            if (Cub && Leader is PolarBear mother)
            {
                var side = new P2(Mathf.Cos(mother.Yaw), -Mathf.Sin(mother.Yaw)) * (slot % 2 == 0 ? 1f : -1f);
                at = new P2(mother.Position.X, mother.Position.Z) + side * 0.95f + new P2(-Mathf.Sin(mother.Yaw), -Mathf.Cos(mother.Yaw)) * (0.3f - 0.3f * (slot / 2));
                Yaw = mother.Yaw + (float)(rnd.NextDouble() - 0.5);
            }
            else
            {
                float a = slot * 2.3f + (float)rnd.NextDouble() * 0.5f;
                at = den.At + new P2(Mathf.Cos(a), Mathf.Sin(a)) * (slot == 0 ? 0.4f : 1.5f);
                // (lying along the hollow's round)
                Yaw = -a + (float)rnd.NextDouble() * 0.4f;
            }
            placed = true;
            Position = new Vector3(at.X, Cave.FloorAt(at.X, at.Z, den.Floor) is float f && !float.IsNaN(f) ? f : den.Floor, at.Z);
            target = Position;
            // (asleep, to start with)
            if (!Cub && rnd.NextDouble() < 0.6) LieDown(10f, 40f);
        }

        float Near => placed ? Position.Y : Cave.Rooms[Cave.Den].Floor;

        protected override float GroundY(float x, float z)
        {
            if (Cave == null) return base.GroundY(x, z);
            float f = Cave.FloorAt(x, z, Near);
            return float.IsNaN(f) ? Near : f;
        }

        /// <summary>Somewhere on the floor of the room it is in (kept off its walls).</summary>
        protected override bool OkAt(P2 p) => Cave != null && Cave.Rooms[room].OnFloor(p.X, p.Z, Cub ? 0.8f : 1.4f);

        /// <summary>Walks along the tunnels to another room.</summary>
        void GoTo(int to)
        {
            route.Clear();
            foreach (var w in Cave.Route(room, to)) route.Enqueue(new Vector3(w.X, w.Y, w.Z));
            room = to;
            if (route.Count == 0) { NextState(); return; }
            // the last point is the middle of the room: somewhere off it instead
            target = route.Dequeue();
            State = AnimalState.Walk; stateT = WalkPatience;
        }

        protected override void Arrived()
        {
            if (route.Count > 0) { target = route.Dequeue(); State = AnimalState.Walk; stateT = WalkPatience; return; }
            NextState();
        }

        protected override void Sense(Vector3 player, float distance, float dt)
        {
            cooldown -= dt;
            huff = Mathf.Max(0f, huff - dt);
            bool near = distance < NoticeRange && Mathf.Abs(player.Y - Position.Y) < 2.5f;
            if (State == AnimalState.Rear)
            {
                // facing whoever it reared up at
                facing = player;
                TurnToward(new Vector2(player.X - Position.X, player.Z - Position.Z), dt * 1.5f);
                return;
            }
            if (!near || cooldown > 0f || State == AnimalState.Led) return;
            // asleep, it lets you come closer
            if (State == AnimalState.Rest && distance > NoticeRange * 0.5f) return;
            // (on its way somewhere: it goes on afterwards, the way it was going; in a tunnel it has to)
            resume = State == AnimalState.Walk;
            resumeTo = target;
            if (!resume) room = NearestRoom();
            State = AnimalState.Rear;
            stateT = Cub ? 2f : 3.2f;
            cooldown = RearCooldown;
            huff = 1.2f;
            facing = player;
        }

        /// <summary>The room it is in, or the nearest one along the way (in a tunnel).</summary>
        int NearestRoom()
        {
            int r = Cave.RoomAt(Position.X, Position.Y, Position.Z, 0.5f);
            if (r >= 0) return r;
            float best = float.MaxValue;
            foreach (var rm in Cave.Rooms)
            {
                float d = new Vector2(rm.At.X - Position.X, rm.At.Z - Position.Z).Length() + Mathf.Abs(rm.Floor - Position.Y) * 2f;
                if (d < best) { best = d; r = rm.Index; }
            }
            return r;
        }

        protected override void NextState()
        {
            pace = 1f;
            if (resume) { resume = false; target = resumeTo; State = AnimalState.Walk; stateT = WalkPatience; return; }
            var here = new P2(Position.X, Position.Z);
            if (Cub && Leader is PolarBear mother)
            {
                // with its mother: into her room, then near her (a cub's scamper)
                if (mother.room != room) { GoTo(mother.room); pace = 1.5f; return; }
                var mp = new P2(mother.Position.X, mother.Position.Z);
                if (mother.State == AnimalState.Rest && (mp - here).Length < 2.5f) { LieDown(6f, 20f); return; }
                if ((mp - here).Length > 2.2f)
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.Tau, r = 1.3f + (float)rnd.NextDouble();
                        var q = mp + new P2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                        if (!Ok(q)) continue;
                        target = new Vector3(q.X, 0, q.Z); State = AnimalState.Walk; stateT = WalkPatience; pace = 1.5f;
                        return;
                    }
                State = AnimalState.Idle; stateT = 1f + (float)rnd.NextDouble() * 2f;
                return;
            }
            double roll = rnd.NextDouble();
            bool inDen = room == Cave.Den;
            // a nap: long in the den, short anywhere else
            if (roll < (inDen ? 0.3 : 0.08)) { LieDown(inDen ? 15f : 8f, inDen ? 45f : 20f); return; }
            // off to another room (home to the den more often than not), or a turn round this one
            if (roll < 0.55 && Cave.Rooms.Count > 1)
            {
                int to = !inDen && rnd.NextDouble() < 0.5 ? Cave.Den : rnd.Next(Cave.Rooms.Count);
                // (never over a chasm: a bear does not jump)
                if (to != room && !Cave.PastChasm(to)) { GoTo(to); return; }
            }
            if (roll < 0.85 && PickTarget(Cave.Rooms[room].At, Cave.Rooms[room].Radius) is P2 p)
            {
                target = new Vector3(p.X, 0, p.Z); State = AnimalState.Walk; stateT = WalkPatience;
                return;
            }
            // standing, sniffing the air
            State = AnimalState.Idle;
            stateT = 2f + (float)rnd.NextDouble() * 4f;
        }

        protected override void Animate(float dt)
        {
            base.Animate(dt);
            rear = Mathf.MoveToward(rear, State == AnimalState.Rear ? 1f : 0f, dt * (State == AnimalState.Rear ? 2.2f : 1.6f));
            rest = Mathf.MoveToward(rest, State == AnimalState.Rest ? 1f : 0f, dt * 0.9f);
            float walk = Mathf.Min(speed / WalkSpeed, 1.4f);
            Sheep.FoldLegs(legs, rest);
            // up on its hind legs (a cub only sits up): the body turns about the hind hips, the hind legs stay under it,
            // the forelegs hang down and paw the air
            float e = rear * rear * (3f - 2f * rear);
            float pitch = e * (Cub ? 0.75f : 1.2f);
            var hip = AnimalMeshes.BearHips[2] with { X = 0f };
            var turn = new Basis(Vector3.Right, pitch);
            float lie = Mathf.Lerp(AnimalMeshes.BearBodyY, 0.42f, rest);
            // (the heavy roll of a walk)
            sway += dt * StrideRate * walk * 0.5f;
            float roll = Mathf.Sin(phase) * 0.04f * walk;
            body.Basis = turn * new Basis(Vector3.Back, roll);
            body.Position = new Vector3(0, lie + Mathf.Abs(Mathf.Sin(phase)) * 0.025f * walk, 0) + hip - turn * hip;
            if (e > 0f)
            {
                float paw = Mathf.Sin(time * 3.1f) * 0.25f * e;
                legs[0].Rotation = legs[0].Rotation.Lerp(new Vector3(-pitch * 0.5f + paw, 0, -0.15f), e);
                legs[1].Rotation = legs[1].Rotation.Lerp(new Vector3(-pitch * 0.5f - paw, 0, 0.15f), e);
                legs[2].Rotation = legs[2].Rotation.Lerp(new Vector3(-pitch, 0, 0), e);
                legs[3].Rotation = legs[3].Rotation.Lerp(new Vector3(-pitch, 0, 0), e);
            }
            // the head: a polar bear's swing as it walks, low and sniffing when it stands, raised to look down at you up
            // there (and a huff that jerks it)
            float swing = Mathf.Sin(sway) * 0.22f * walk + (State == AnimalState.Idle ? Mathf.Sin(time * 0.6f) * 0.35f : 0f);
            float sniff = State == AnimalState.Idle ? Mathf.Sin(time * 2.3f) * 0.05f - 0.1f : 0f;
            float jerk = huff > 0f ? Mathf.Sin(huff * 18f) * 0.08f * huff : 0f;
            head.Rotation = new Vector3((sniff - walk * 0.12f) * (1f - e) - pitch * 0.75f + jerk - rest * 0.25f, swing * (1f - e) * (1f - rest) + rest * 0.5f, 0);
            tail.Rotation = new Vector3(0.2f, 0, Mathf.Sin(time * 1.5f) * 0.1f);
        }
    }
}
