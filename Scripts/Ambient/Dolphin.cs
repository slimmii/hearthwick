// The dolphin: pods of them live in the sea off the coast (World/Sea.cs says where, AmbientFeature puts them there). A
// pod cruises round its home with the first of them leading and the others at its flanks, a calf tucked in beside it;
// as they go they roll up to breathe and dip under again, and now and then the leader leaps clear of the water and the
// others leap after it. They are curious: someone in the water near them (swimming, wading, or on a low quay over deep
// water) gets a visit from one or two, which come up, bob at the surface and look at them for a while, following them
// about, then go back to the pod. Someone rowing gets the same, alongside the boat (they keep off its hull). Petted (DolphinsFeature, E), one rises up out of the water nodding and chattering, and
// then leaps for joy. Its body rides at the waterline: the back and the fin show, the rest is under the waves.
// Sketched in tools/blender_sketch/animals.py (scene "Dolphin"), meshes in AnimalMeshes.Dolphin.
using System.Collections.Generic;
using Godot;
using Hearthwick.Boats;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    /// <summary>The dolphins of one pod: who leads, and how many are off visiting someone.</summary>
    public sealed class DolphinPod
    {
        public readonly List<Dolphin> Members = new();
        public int Visitors;
        public Dolphin Leader => Members.Count > 0 ? Members[0] : null;
    }

    public sealed partial class Dolphin : Animal
    {
        public DolphinPod Pod;
        /// <summary>A calf: smaller, keeps close beside the leader.</summary>
        public bool Calf;
        /// <summary>Its place at the leader's flank (1, 2, ...: right, left, further back by turns).</summary>
        public int Slot;
        public override string Kind => Calf ? "dolphin calf" : "dolphin";
        public override float ShowRange => 160f;
        protected override float Room => 3f;     // (it leaps)
        /// <summary>How near someone in the water comes before one swims over to look, and how many of a pod do.</summary>
        public const float CuriousRange = 32f, VisitGap = 1.4f;
        const int MaxVisitors = 2;
        /// <summary>How long a leap is in the air (seconds) and how high it goes (metres; a calf's lower).</summary>
        public const float LeapTime = 1.3f;
        float LeapHeight => Calf ? 0.9f : 1.4f;

        protected override bool Swims => true;
        protected override float WalkSpeed => 1.6f;
        protected override float RunSpeed => 4.2f;
        protected override float FleeRadius => 0f;
        protected override float TurnRate => Calf ? 2.2f : 1.7f;
        float phase;
        float StrideRate => Calf ? 3.6f : 2.6f;
        protected override float ArriveRadius => visiting ? 0.3f : 1.2f;
        protected override float RoamLimit => 1000f;
        protected override Vector3 NeckLocal => new(0, 0.05f, -0.1f);

        static (Mesh Body, Mesh Head, Mesh Tail) mesh;
        static bool built;
        bool visiting, leapAfter, leaptWithLeader, splashedOut, splashedIn;
        float visitT, coolT, leapT, happy, dive, pitch, lastY, breath;

        public bool Visiting => visiting;

        protected override void Build()
        {
            if (!built) { mesh = AnimalMeshes.Dolphin(); built = true; }
            Scale = Vector3.One * (Calf ? AnimalMeshes.DolphinCalf : 0.92f + (float)rnd.NextDouble() * 0.14f);
            body = new Node3D { Name = "Body" };
            AddChild(body);
            body.AddChild(Part(mesh.Body, "BodyMesh"));
            head = new Node3D { Name = "Head", Position = AnimalMeshes.DolphinHead };
            body.AddChild(head);
            head.AddChild(Part(mesh.Head, "HeadMesh"));
            tail = new Node3D { Name = "Tail", Position = AnimalMeshes.DolphinTail };
            body.AddChild(tail);
            tail.AddChild(Part(mesh.Tail, "TailMesh"));
            breath = (float)rnd.NextDouble() * 10f;
        }

        /// <summary>Deep enough, out from the shore, clear of the mist, and not far from its home (a visit takes it further).</summary>
        protected override bool OkAt(P2 p) => Sea.Swims(world.HF, p.X, p.Z) && (p - Home).Length < (visiting ? Radius * 3f : Radius * 1.4f)
            && !(Boats?.ByHull(p.X, p.Z, HullGap) ?? false);

        /// <summary>How far it keeps from a boat's hull (its middle: so its nose stays off the planks when it faces the rower).</summary>
        const float HullGap = 1.3f;
        BoatsFeature boats;
        bool lookedForBoats;
        BoatsFeature Boats
        {
            get
            {
                if (!lookedForBoats) { boats = world.Feature<BoatsFeature>(); lookedForBoats = true; }
                return boats;
            }
        }

        /// <summary>Is someone at p in the water or just over it (a swimmer, a wader, someone on a low quay)?</summary>
        bool ByTheWater(Vector3 p)
        {
            float w = world.HF.WaterAt(p.X, p.Z);
            return !float.IsNaN(w) && p.Y < w + 2.5f && WorldLayout.CoastDist(p.X, p.Z) < 6f;
        }

        // ---- what it does

        protected override void Sense(Vector3 player, float distance, float dt)
        {
            coolT -= dt;
            if (State == AnimalState.Leap) return;
            if (State == AnimalState.Rear)
            {
                // facing whoever petted it
                TurnToward(new Vector2(player.X - Position.X, player.Z - Position.Z), dt * 1.5f);
                return;
            }
            bool wet = ByTheWater(player);
            if (visiting)
            {
                visitT -= dt;
                if (!wet || distance > CuriousRange * 1.6f || visitT <= 0f) { EndVisit(); return; }
                Visit(player, distance, dt);
                return;
            }
            if (wet && distance < CuriousRange && coolT <= 0f && Pod != null && Pod.Visitors < MaxVisitors
                && (new P2(player.X, player.Z) - Home).Length < Radius * 2.6f && rnd.NextDouble() < dt * 0.6)
            {
                visiting = true;
                Pod.Visitors++;
                visitT = 16f + (float)rnd.NextDouble() * 14f;
                Visit(player, distance, dt);
                return;
            }
            Keep(dt);
        }

        /// <summary>Near a visitor: up to them (as near as the water lets it, and not on top of another of its pod that
        /// came to look too), then bobbing there looking at them.</summary>
        void Visit(Vector3 player, float distance, float dt)
        {
            var me = new P2(Position.X, Position.Z);
            var them = new P2(player.X, player.Z);
            var away = me - them;
            if (away.Length < 0.01f) away = new P2(-Mathf.Sin(Yaw), -Mathf.Cos(Yaw));
            away = away.Normalized;
            if (distance > VisitGap + 0.6f || Crowded(me) || !Ok(me))
            {
                // the nearest water it may swim in on a line from them out its way, or turned a little to either side
                // (round a boat's hull, or another of its pod that came to look too); straight out when that is as near
                P2? best = null;
                float bestR = 18f;
                foreach (float turn in Turns)
                {
                    float c = Mathf.Cos(turn), sn = Mathf.Sin(turn);
                    var dir = new P2(away.X * c - away.Z * sn, away.X * sn + away.Z * c);
                    for (float r = VisitGap; r < bestR; r += 0.75f)
                    {
                        var q = them + dir * r;
                        if (!Ok(q)) continue;
                        if (!Crowded(q)) { best = q; bestR = r; }
                        break;
                    }
                }
                if (best is P2 b && (b - me).Length >= 0.6f)
                {
                    target = new Vector3(b.X, 0, b.Z);
                    State = AnimalState.Walk;
                    stateT = 0f;
                    pace = distance > 10f ? 2f : 0.8f;
                    return;
                }
            }
            if (State != AnimalState.Idle) { State = AnimalState.Idle; stateT = 2f; }
            stateT = Mathf.Max(stateT, 0.5f);
            TurnToward(new Vector2(player.X - Position.X, player.Z - Position.Z), dt);
        }

        static readonly float[] Turns = { 0f, 0.75f, -0.75f, 1.5f, -1.5f };

        /// <summary>Is another of its pod visiting there already? (It gives way to those before it in the pod.)</summary>
        bool Crowded(P2 q)
        {
            if (Pod == null) return false;
            foreach (var o in Pod.Members)
            {
                if (o == this) return false;
                if (o.visiting && (new P2(o.Position.X, o.Position.Z) - q).Length < 1.5f) return true;
            }
            return false;
        }

        void EndVisit()
        {
            if (!visiting) return;
            visiting = false;
            if (Pod != null) Pod.Visitors = Mathf.Max(0, Pod.Visitors - 1);
            coolT = 30f + (float)rnd.NextDouble() * 30f;
            // a leap on the way back to the pod, now and then
            if (rnd.NextDouble() < 0.4) Leap(); else NextState();
        }

        /// <summary>A member of the pod keeps its place at the leader's flank, and leaps when the leader does.</summary>
        void Keep(float dt)
        {
            var lead = Pod?.Leader;
            if (lead == null || lead == this || lead.visiting) return;
            if (lead.State == AnimalState.Leap)
            {
                if (!leaptWithLeader && rnd.NextDouble() < dt * (Calf ? 3.0 : 4.5)) { leaptWithLeader = true; Leap(); }
                return;
            }
            leaptWithLeader = false;
            int rank = (Slot + 1) / 2;
            float side = Calf ? 0.9f : (Slot % 2 == 1 ? 1.6f : -1.6f) * rank;
            float back = Calf ? 0.3f : 1.1f * rank;
            var f = lead.Forward();
            var right = new Vector3(-f.Z, 0, f.X);
            var spot = lead.Position + right * side - f * back;
            var d = new Vector2(spot.X - Position.X, spot.Z - Position.Z);
            if (d.Length() < 1f && lead.Speed < 0.3f)
            {
                if (State == AnimalState.Walk) { State = AnimalState.Idle; stateT = 1f; }
                return;
            }
            // aim a little ahead of the spot while the leader swims, so it keeps up
            var aim = spot + f * Mathf.Min(lead.Speed, 2f) * 1.2f;
            if (!Ok(new P2(aim.X, aim.Z))) return;
            target = new Vector3(aim.X, 0, aim.Z);
            State = AnimalState.Walk;
            stateT = 0f;
            pace = Mathf.Clamp(lead.Speed / WalkSpeed + (d.Length() - 1f) * 0.25f, 0.4f, 2.4f);
        }

        /// <summary>Out of the water in an arc, and in again ahead (only where it comes down in water it may swim in).</summary>
        void Leap()
        {
            var f = Forward();
            float reach = RunSpeed * LeapTime + 1f;
            var land = Position + f * reach;
            if (!Ok(new P2(land.X, land.Z)) || !Ok(new P2(Position.X + f.X * reach * 0.5f, Position.Z + f.Z * reach * 0.5f))) { NextState(); return; }
            State = AnimalState.Leap;
            stateT = LeapTime;
            speed = RunSpeed;
        }

        /// <summary>Petted (the game that runs the animals does this): it rises up nodding and chattering, then leaps.</summary>
        public void Petted()
        {
            if (State == AnimalState.Leap) return;
            State = AnimalState.Rear;
            stateT = 2.4f;
            speed = 0f;
            leapAfter = true;
            // (a visit goes on a while longer)
            if (visiting) visitT = Mathf.Max(visitT, 12f);
        }

        protected override void Arrived()
        {
            if (visiting) { State = AnimalState.Idle; stateT = 1f; return; }
            NextState();
        }

        protected override void NextState()
        {
            pace = 1f;
            if (leapAfter) { leapAfter = false; Leap(); if (State == AnimalState.Leap) return; }
            if (visiting) { State = AnimalState.Idle; stateT = 1f; return; }
            if (Pod?.Leader != this && Pod?.Leader != null && !Pod.Leader.visiting)
            {
                // (Keep puts it back at the leader's flank)
                State = AnimalState.Idle; stateT = 0.6f;
                return;
            }
            double r = rnd.NextDouble();
            if (r < 0.12) { Leap(); if (State == AnimalState.Leap) return; }
            if (r < 0.75 && PickTarget(Home, Radius) is P2 p)
            {
                target = new Vector3(p.X, 0, p.Z);
                State = AnimalState.Walk;
                stateT = 0f;
                pace = rnd.NextDouble() < 0.25 ? 1.7f : 1f;
                return;
            }
            // milling about at the surface
            State = AnimalState.Idle;
            stateT = 3f + (float)rnd.NextDouble() * 5f;
        }

        // ---- how it looks (the same in every game: from the state and the speed)

        protected override void Animate(float dt)
        {
            if (dt <= 0f) return;
            float swim = Mathf.Clamp(speed / WalkSpeed, 0f, 2.2f);
            happy = Mathf.MoveToward(happy, State == AnimalState.Rear ? 1f : 0f, dt * 2.5f);
            if (State == AnimalState.Leap) leapT += dt; else { leapT = 0f; splashedOut = splashedIn = false; }
            float y, wantPitch;
            if (State == AnimalState.Leap)
            {
                // the arc: from under the surface up and over and in again, the nose along the way it goes
                float u = Mathf.Clamp(leapT / LeapTime, 0f, 1f), lift = LeapHeight + 0.35f;
                y = -0.35f + 4f * lift * u * (1f - u);
                float vy = 4f * lift * (1f - 2f * u) / LeapTime;
                wantPitch = Mathf.Atan2(vy, Mathf.Max(speed, 1f));
                if (!splashedOut && u > 0.12f) { splashedOut = true; Splash(0.45f); }
                if (!splashedIn && u > 0.9f) { splashedIn = true; Splash(0.6f); }
                dive = 0f;
            }
            else
            {
                // swimming it rolls up to breathe and dips under; at rest it bobs at the surface
                breath += dt * (0.5f + 0.15f * swim);
                float s = Mathf.Sin(breath);
                dive = Mathf.MoveToward(dive, Mathf.SmoothStep(0.15f, 1f, s) * Mathf.Min(swim, 1f) * (1f - happy), dt * 0.8f);
                float bob = Mathf.Sin(time * 1.4f + Home.X) * 0.03f * (1f - Mathf.Min(swim, 1f));
                y = -0.12f - dive * 0.6f + bob + happy * 0.3f;
                float vy = (y - lastY) / dt;
                wantPitch = Mathf.Atan2(vy, Mathf.Max(speed, 0.8f)) * 0.8f + happy * 0.8f;
            }
            lastY = y;
            pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-dt * (State == AnimalState.Leap ? 14f : 5f)));
            body.Position = new Vector3(0, y, 0);
            body.Rotation = new Vector3(pitch, 0, Mathf.Sin(time * 3.1f) * 0.12f * happy);
            phase += Mathf.Min(speed, RunSpeed * 1.25f) * dt * StrideRate;
            // the tail beats up and down with the swimming (fast and small under the water when it stands up happy)
            float beat = Mathf.Sin(phase) * 0.32f * Mathf.Min(swim, 1.4f) + Mathf.Sin(time * 2f) * 0.08f * (1f - Mathf.Min(swim, 1f)) + Mathf.Sin(time * 12f) * 0.25f * happy;
            tail.Rotation = new Vector3(beat, 0, 0);
            // the head: a little up when it bobs and looks, nodding and chattering when happy
            float idle = State == AnimalState.Idle ? 1f : 0f;
            head.Rotation = new Vector3(idle * (0.12f + Mathf.Sin(time * 0.9f) * 0.05f) + happy * (0.15f + Mathf.Sin(time * 11f) * 0.13f) - Mathf.Sin(phase) * 0.04f * Mathf.Min(swim, 1f),
                idle * Mathf.Sin(time * 0.6f) * 0.2f * (1f - happy), 0);
        }

        /// <summary>For the gallery: held part of the way through a leap (u 0..1).</summary>
        internal void PoseLeap(float u)
        {
            State = AnimalState.Leap;
            speed = RunSpeed;
            splashedOut = splashedIn = true;
            for (int i = 0; i < 60; i++) { leapT = u * LeapTime - 0.02f; Animate(0.02f); }
        }

        void Splash(float strength)
        {
            if (!Visible) return;
            float w = world.HF.WaterAt(Position.X, Position.Z);
            if (!float.IsNaN(w)) Events.Emit(Events.Splash, new WaterSplash(new Vector3(Position.X, w, Position.Z), strength));
        }
    }
}
