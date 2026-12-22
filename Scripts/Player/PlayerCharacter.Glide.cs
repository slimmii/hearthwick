// The paraglider (Paragliding/: the numbers and the flight in Model/Glider.cs, the wing drawn by ParagliderFeature). In the
// air with ground well below (Glider.MinClear; over a burning campfire's heat a double jump is enough), Space opens the wing in
// place of the flip. Flying, the wing turns toward the stick (as a swimmer does), Shift flies faster and sinks more, Ctrl
// brakes, Space folds it away again. It comes down by itself: on the ground (the pilot runs on), in the water (they swim),
// or against a wall (it folds and they drop, and may take hold of the rock). The storm's wind holds a wing back too.
//
// The body is moved with the physics (MoveAndSlide) along the flight; the rig sits in the harness (RigPose.Glide: the
// others get the wing with the pose and the airspeed, nothing else is sent).
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Paragliding;
using Hearthwick.Paragliding.Model;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>Flying the paraglider.</summary>
        public bool Gliding { get; private set; }
        /// <summary>In the air with room below to open the wing (Space would open it now).</summary>
        public bool GliderReady { get; private set; }
        /// <summary>This flight: 0..1 how far the canopy has filled, airspeed (m/s), the warm air rising here (m/s),
        /// metres flown, seconds in the air, how high the flight started and its lowest point.</summary>
        public float GlideOpen { get; private set; }
        public float Airspeed => flight.Speed;
        public float GlideClimb => Gliding ? flight.Vy : 0f;
        public float GlideLift { get; private set; }
        public float Flown { get; private set; }
        public float GlideTime { get; private set; }
        public float GlideLowest { get; private set; }
        /// <summary>Flights flown since the game started.</summary>
        public int Flights { get; private set; }

        Glider.Flight flight;
        float glideCool;              // just folded: not again for a moment

        /// <summary>Why the wing cannot be opened here and now (null: it can).</summary>
        public string GlideProblem()
        {
            if (Gliding) return "already flying";
            if (Riding != null || OnLadder != null || Seated != null || OnCliff || Climbing || Fainted) return "busy";
            if (Swimming) return "in the water";
            if (IsOnFloor()) return "on the ground: jump off something high first";
            if (glideCool > 0f) return "just folded";
            var p = GlobalPosition;
            if (Caves.Caverns.Around(p.X, p.Y, p.Z) != null) return "not in a cave";
            var w = GameWorld.Current;
            if (w == null) return "no world";
            // room below: over a fire's heat a double jump will do, elsewhere the ground (or the water) well down
            float clear = ParagliderFeature.LiftAt(p.X, p.Y, p.Z) >= Glider.ThermalOpen ? Glider.ThermalClear : Glider.MinClear;
            float ground = w.Terrain.HeightAt(p), water = w.Terrain.WaterAt(p.X, p.Z);
            if (!float.IsNaN(water)) ground = Math.Max(ground, water);
            if (p.Y - ground < clear) return "too low";
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.1f, p + Vector3.Down * clear, FloorMask));
            if (hit.Count > 0) return "too low";
            return null;
        }

        /// <summary>Opens the wing (when it can be: GlideProblem). True when it did.</summary>
        public bool OpenGlider()
        {
            if (GlideProblem() != null) return false;
            Gliding = true; GliderReady = false;
            GlideOpen = 0f; GlideLift = 0f; Flown = 0f; GlideTime = 0f;
            var p = GlobalPosition;
            GlideLowest = p.Y;
            Flights++;
            // the canopy catches what speed there was
            flight = new Glider.Flight { X = p.X, Y = p.Y, Z = p.Z, Yaw = Facing, Speed = new Vector2(Velocity.X, Velocity.Z).Length(), Vy = Velocity.Y };
            flipT = -1f; Rig.Flip = 0f; airJumped = true;
            return true;
        }

        /// <summary>Folds the wing away (in the air they fall on).</summary>
        public void StowGlider()
        {
            if (!Gliding) return;
            Gliding = false; GlideOpen = 0f;
            glideCool = 0.4f; airJumped = true;
            if (Rig.Pose == RigPose.Glide) Rig.Pose = RigPose.Normal;
        }

        /// <summary>Whether the wing can open now (computed in the air only: it casts a ray).</summary>
        void ReadyGlider(float dt)
        {
            glideCool -= dt;
            GliderReady = !Gliding && !IsOnFloor() && GlideProblem() == null;
        }

        /// <summary>A step of the flight: turns toward the stick, the bar from Shift / Ctrl, the fires' lift; lands, splashes
        /// down or folds against a wall.</summary>
        void GlideStep(float dt, Vector3 wish, bool jump, bool sprint, bool slow)
        {
            GliderReady = false;
            if (jump && GlideOpen >= 0.5f) { StowGlider(); return; }
            var w = GameWorld.Current;
            var p = GlobalPosition;
            GlideLift = ParagliderFeature.LiftAt(p.X, p.Y, p.Z);
            float turn = 0f;
            if (wish.LengthSquared() > 0.04f)
            {
                float diff = Mathf.Wrap(Mathf.Atan2(-wish.X, -wish.Z) - Facing, -Mathf.Pi, Mathf.Pi);
                turn = Mathf.Clamp(diff * 1.8f, -1f, 1f) * Mathf.Min(1f, wish.Length());
            }
            float bar = sprint ? 1f : slow ? -1f : 0f;
            GlideOpen = Mathf.Min(1f, GlideOpen + dt / Glider.OpenTime);
            flight.X = p.X; flight.Y = p.Y; flight.Z = p.Z; flight.Yaw = Facing;
            flight.Step(dt, turn, bar, GlideLift, GlideOpen, Hindered);
            Facing = Mathf.Wrap(flight.Yaw, -Mathf.Pi, Mathf.Pi);
            var dir = FacingDir;
            Velocity = dir * flight.Speed + Vector3.Up * flight.Vy;
            FloorSnapLength = 0f;
            MoveAndSlide();
            StayInWorld();
            var moved = GlobalPosition - p;
            Flown += new Vector2(moved.X, moved.Z).Length();
            GlideTime += dt;
            GlideLowest = Mathf.Min(GlideLowest, GlobalPosition.Y);
            moveSpeed = flight.Speed;
            Swimming = false; Immersion = 0f; Ledge = null; CliffLean = 0f;
            Rig.Pose = RigPose.Glide;
            Rig.Speed = flight.Speed; Rig.Grounded = false; Rig.VerticalSpeed = flight.Vy;
            Rig.Swimming = false; Rig.WaterLine = float.NaN;
            Rig.Rotation = new Vector3(0, Facing, 0);
            rigDrop = 0f; Rig.Position = Vector3.Zero;

            // down on the ground: the wing folds and the pilot runs on
            if (IsOnFloor())
            {
                StowGlider();
                Velocity = dir * Mathf.Min(flight.Speed, RunSpeed);
                return;
            }
            // into the water: swim
            var g = GlobalPosition;
            float water = w != null ? w.Terrain.WaterAt(g.X, g.Z) : float.NaN;
            if (!float.IsNaN(water) && g.Y < water + 0.15f) { StowGlider(); return; }
            // head on into a wall (or a steep slope): it folds, they drop (and may take hold of the rock)
            if (IsOnWall() && GetWallNormal().Dot(dir) < -0.55f)
            {
                StowGlider();
                glideCool = 0.8f;
                Velocity = GetWallNormal() * 1.2f + Vector3.Down * 0.5f;
            }
        }
    }
}
