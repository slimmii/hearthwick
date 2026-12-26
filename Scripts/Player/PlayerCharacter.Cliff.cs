// The player on rock (World/Cliffs.cs). Ground too steep to walk on is climbed: run or jump at it and keep the stick
// toward it, and the climber takes hold. On the rock W / S go up and down it and A / D along it (whatever the camera
// does), Space leaps a good arm's length on (or, with S, pushes off), Ctrl lets go. Where the rock eases the climber
// gets up on their feet: over the edge onto a ledge, or down on the ground again.
//
// Climbing takes breath (Stamina): by the metre climbed, more for a leap, none for hanging still. It comes back standing
// (riding, swimming, sitting). Out of breath the climber lets go and slides down, and takes no hold again before some
// of it is back (Winded). Every cliff of the mountains is low enough to get up on one breath (Tests/ModelTest checks).
//
// The body is carried over the heights (no physics, like on a ladder): its feet at a point of the ground, held a little
// off the rock, leaning in along the rock above it (CliffLean, which tips the rig over); the rig plays the climb
// (RigPose.Cliff, driven by the way travelled).
using System;
using Godot;
using Hearthwick.Cooking.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>Holding on to a cliff.</summary>
        public bool OnCliff { get; private set; }
        /// <summary>Breath for climbing: 0 .. Cliffs.Stamina.</summary>
        public float Stamina { get; private set; } = Cliffs.Stamina;
        /// <summary>Out of breath: no climbing until some of it is back.</summary>
        public bool Winded { get; private set; }
        /// <summary>How far the climber leans in against the rock (radians from upright: the rig's pitch forward).</summary>
        public float CliffLean { get; private set; }
        /// <summary>Metres of rock climbed since the game started.</summary>
        public float Climbed { get; private set; }
        /// <summary>Where the climber's feet are on the rock.</summary>
        public Vector3 CliffAt => cliffAt;

        const float CliffOnTime = 0.2f, CliffOffTime = 0.36f;
        Vector3 cliffAt;              // the point of the ground the feet are at
        Vector3 cliffFrom;            // where the body was on taking hold
        float cliffOn;                // 0..1 getting onto the rock from there
        float cliffPush;              // how long the stick has pushed into rock
        float cliffCool;              // just let go: no hold again for a moment
        float cliffLeap = -1f;        // 0..1 through a leap
        Vector2 cliffLeapDir;         // its way (along the rock, up it)
        float cliffOff = -1f;         // 0..1 getting up on one's feet
        Vector3 cliffOffFrom, cliffOffTo;
        float cliffOffLean;
        float breathWait;             // how long one has been standing

        /// <summary>Breath comes back while resting (not on the rock, not in the air).</summary>
        void Breathe(float dt, bool resting)
        {
            if (!resting) return;
            breathWait += dt;
            if (breathWait < Cliffs.RegainAfter) return;
            Stamina = Math.Min(Cliffs.Stamina, Stamina + Cliffs.Regain * dt);
            if (Winded && Stamina >= Cliffs.Tired) Winded = false;
        }

        void Spend(float breath)
        {
            Stamina = Math.Max(0f, Stamina - breath * (1f - Fed(Boost.Climb)));
            breathWait = 0f;
        }

        /// <summary>All of one's breath back (a teleport by a tool, a test).</summary>
        public void Rest() { Stamina = Cliffs.Stamina; Winded = false; FillAir(); }

        /// <summary>Walking, in the air or afloat: takes hold of rock when the stick pushes into it. True when it did.</summary>
        bool TryCliff(float dt, Vector3 wish, bool controls, float water = float.NaN)
        {
            cliffCool -= dt;
            var hf = GameWorld.Current?.Terrain?.HF;
            bool air = !IsOnFloor() && !Swimming;
            if (hf == null || !controls || cliffCool > 0f || Winded || wish.LengthSquared() < 0.2f || !(air || Swimming || IsOnWall()))
            {
                cliffPush = 0f;
                return false;
            }
            var dir = wish.Normalized();
            var p = GlobalPosition;
            // (a cave's rock is not climbed: only the heights are)
            if (Caves.Caverns.Around(p.X, p.Y, p.Z) != null || Caves.Caverns.InHalls(p.X, p.Y, p.Z)) { cliffPush = 0f; return false; }
            // rock in reach, facing us
            P2 up = default; bool face = false;
            for (float reach = 0.35f; reach <= 1.0f && !face; reach += 0.3f)
                face = Cliffs.Face(hf, p.X + dir.X * reach, p.Z + dir.Z * reach, out up) && up.X * dir.X + up.Z * dir.Z > 0.45f;
            if (!face) { cliffPush = 0f; return false; }
            cliffPush += dt;
            if (cliffPush < (air ? 0.04f : 0.14f)) return false;
            // where the feet go: the rock level with them (a step up it from the ground, out of the water from afloat)
            float want = Swimming && !float.IsNaN(water) ? water + 0.1f : p.Y + (air ? 0.05f : 0.3f);
            for (float t = 0f; t <= 1.5f; t += 0.05f)
            {
                float x = p.X + up.X * t, z = p.Z + up.Z * t, h = hf.Height(x, z);
                if (h < want) continue;
                if (Cliffs.Angle(hf, x, z) < Cliffs.StandAngle + 3f || !WorldLayout.Inside(x, z, WorldLayout.EdgeMargin) || NoRock(x, z)) break;
                if (Swimming && !float.IsNaN(water)) Events.Emit(Events.Splash, new WaterSplash(new Vector3(p.X, water, p.Z), 0.3f));
                OnCliff = true;
                cliffAt = new Vector3(x, h, z);
                cliffFrom = p; cliffOn = 0f; cliffLeap = -1f; cliffOff = -1f; cliffPush = 0f;
                Velocity = Vector3.Zero;
                Swimming = false; hopped = false; Ledge = null;
                return true;
            }
            return false;
        }

        /// <summary>No rock to hold at (x, z): a cave's mouth, or the dwarves' walls stand over it.</summary>
        static bool NoRock(float x, float z) => Caves.Caverns.Covered(x, z) || Dwarves.Model.HoldPlan.Current?.Built(x, z) == true || Nereids.Model.PalacePlan.Current?.Built(x, z) == true;

        /// <summary>On the rock: climbs with the stick, leaps, lets go, gets up where the ground eases.</summary>
        void CliffStep(float dt, Vector2 input, bool jump, bool letGo)
        {
            var hf = GameWorld.Current.Terrain.HF;
            Velocity = Vector3.Zero;
            moveSpeed = 0f; Immersion = 0f; Swimming = false; Ledge = null;
            rigDrop = 0f; Rig.Position = Vector3.Zero;
            Rig.Swimming = false; Rig.WaterLine = float.NaN; Rig.VerticalSpeed = 0f; Rig.Grounded = true; Rig.Speed = 0f;

            if (cliffOff >= 0f)
            {
                // up on one's feet: over the edge onto the ledge, or down on the ground
                cliffOff += dt / CliffOffTime;
                float t = Mathf.Min(cliffOff, 1f), k = Mathf.SmoothStep(0f, 1f, t);
                GlobalPosition = cliffOffFrom.Lerp(cliffOffTo, k) + Vector3.Up * (Mathf.Sin(t * Mathf.Pi) * 0.1f);
                CliffLean = cliffOffLean * (1f - k);
                Rig.Rotation = new Vector3(-CliffLean, Facing, 0);
                Rig.Pose = t < 0.55f ? RigPose.Cliff : RigPose.Normal;
                if (t >= 1f) EndCliff();
                return;
            }

            var (gx, gz) = Cliffs.Grad(hf, cliffAt.X, cliffAt.Z);
            float g = MathF.Sqrt(gx * gx + gz * gz);
            if (g < 0.05f) { EndCliff(); return; }
            // up the rock and along it (to the climber's right), level; a metre up the rock is cos of one over the ground
            var up = new Vector3(gx / g, 0, gz / g);
            var right = new Vector3(-up.Z, 0, up.X);
            float cos = 1f / MathF.Sqrt(1f + g * g);
            var move = new Vector2(input.X, -input.Y);
            if (move.LengthSquared() > 1f) move = move.Normalized();
            float speed = Cliffs.Speed * (1f + 0.5f * Fed(Boost.Climb));
            cliffOn = Mathf.Min(1f, cliffOn + dt / CliffOnTime);

            if (letGo) { DropOff(up, 0.9f); return; }
            if (cliffLeap >= 0f)
            {
                // a leap: quick off the rock, slowing into the next hold
                move = cliffLeapDir;
                speed = Cliffs.LeapLength / Cliffs.LeapTime * (1.6f - 1.2f * cliffLeap);
                cliffLeap += dt / Cliffs.LeapTime;
                if (cliffLeap >= 1f) cliffLeap = -1f;
            }
            else if (jump && cliffOn >= 1f)
            {
                // (with the stick down: off the rock)
                if (move.Y < -0.5f) { DropOff(up, 2.2f, 3.2f); return; }
                cliffLeapDir = move.LengthSquared() > 0.1f ? move.Normalized() : new Vector2(0f, 1f);
                cliffLeap = 0f;
                Spend(Cliffs.LeapCost);
            }

            if (move != Vector2.Zero && cliffOn >= 0.5f)
            {
                var d = (right * move.X + up * (move.Y * cos)) * (speed * dt);
                var n = new Vector3(cliffAt.X + d.X, 0f, cliffAt.Z + d.Z);
                n.Y = hf.Height(n.X, n.Z);
                // (the world ends a little before the heights do; over a cave's mouth there is no rock to hold)
                if (WorldLayout.Inside(n.X, n.Z, WorldLayout.EdgeMargin) && !NoRock(n.X, n.Z))
                {
                    float len = (n - cliffAt).Length();
                    cliffAt = n;
                    Climbed += len;
                    if (cliffLeap < 0f) Spend(len * Cliffs.PerMetre);
                }
            }
            else cliffAt.Y = hf.Height(cliffAt.X, cliffAt.Z);

            // down into the water: let go and swim
            float water = hf.WaterAt(cliffAt.X, cliffAt.Z);
            if (!float.IsNaN(water) && cliffAt.Y < water - 0.7f) { DropOff(up, 0.4f, 0f); return; }
            // out of breath: the hands let go
            if (Stamina <= 0f && cliffLeap < 0f) { Winded = true; DropOff(up, 0.6f, 0f); return; }

            // the pose: leaning in along the rock from the feet to where the head is
            float size = Rig.Scale.Y, reach = 1.2f * size, run = reach * cos;
            var head = cliffAt;
            for (int i = 0; i < 3; i++)
            {
                head = new Vector3(cliffAt.X + up.X * run, 0f, cliffAt.Z + up.Z * run);
                head.Y = hf.Height(head.X, head.Z);
                float l = (head - cliffAt).Length();
                if (l > 1e-3f) run *= reach / l;
            }
            float ch = new Vector2(head.X - cliffAt.X, head.Z - cliffAt.Z).Length(), cy = Math.Max(head.Y - cliffAt.Y, 0.05f), cl = MathF.Sqrt(ch * ch + cy * cy);
            float lean = Math.Min(Mathf.Atan2(ch, cy), 1.05f);
            float on = Mathf.SmoothStep(0f, 1f, cliffOn);
            CliffLean = Mathf.Lerp(CliffLean, lean * on, 1f - Mathf.Exp(-dt * 12f));
            var away = (-up * cy + Vector3.Up * ch) / cl;

            // gentle ground: get up on it (going up, a step on over the edge)
            if (cliffOn >= 1f && Cliffs.Angle(hf, cliffAt.X, cliffAt.Z) < Cliffs.StandAngle)
            {
                var to = cliffAt;
                if (move.Y > 0.1f)
                {
                    var on2 = cliffAt + up * 0.5f;
                    if (WorldLayout.Inside(on2.X, on2.Z, WorldLayout.EdgeMargin) && Cliffs.Angle(hf, on2.X, on2.Z) < Cliffs.WalkAngle - 4f) to = on2;
                }
                to.Y = hf.Height(to.X, to.Z) + 0.04f;
                cliffOff = 0f; cliffOffFrom = GlobalPosition; cliffOffTo = to; cliffOffLean = CliffLean; cliffLeap = -1f;
                return;
            }

            GlobalPosition = cliffFrom.Lerp(cliffAt + away * (Cliffs.Hold * size), on);
            Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-up.X, -up.Z), 1f - Mathf.Exp(-dt * 14f));
            Rig.Rotation = new Vector3(-CliffLean, Facing, 0);
            Rig.Pose = RigPose.Cliff;
        }

        /// <summary>Lets go of the rock, with a push away from it (and up).</summary>
        void DropOff(Vector3 up, float push, float rise = 0.8f)
        {
            EndCliff();
            cliffCool = 0.45f;
            Velocity = -up * push + Vector3.Up * rise;
        }

        void EndCliff()
        {
            if (!OnCliff) return;
            OnCliff = false; cliffLeap = -1f; cliffOff = -1f; cliffPush = 0f;
            if (Rig.Pose == RigPose.Cliff) Rig.Pose = RigPose.Normal;
        }

        /// <summary>The world's edge: nobody walks, swims or falls off the heights.</summary>
        void StayInWorld()
        {
            var p = GlobalPosition;
            const float m = WorldLayout.EdgeMargin;
            float x = Math.Clamp(p.X, -WorldLayout.HalfSize + m, WorldLayout.HalfSize - m), z = Math.Clamp(p.Z, WorldLayout.MinZ + m, WorldLayout.MaxZ - m);
            if (x == p.X && z == p.Z) return;
            GlobalPosition = new Vector3(x, p.Y, z);
            Velocity = new Vector3(x != p.X ? 0f : Velocity.X, Velocity.Y, z != p.Z ? 0f : Velocity.Z);
        }
    }
}
