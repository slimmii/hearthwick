// The body a player moves while in an animal (Hopping/HopFeature.cs): a small physics body the size of the animal (a
// capsule from Critter: its radius and height at the animal's scale) that walks the world the way the animal would. It
// turns toward where it is steered and goes along its facing (a quadruped does not walk sideways), runs by default (Ctrl
// walks, Shift sprints), jumps (a goat high, a cow hardly), flutters down slowly with the jump key held when it is a bird,
// takes slopes up to its kind's steepest (a goat climbs what a person has to climb), floats and paddles in deep water (a
// duck sits on it and swims as fast as it walks) and never sets foot in a room (Ambient/DogsFeature.Ways.cs InRoom: no
// animal goes indoors). The storm of the world's end holds it back as it does a person; where the player would faint,
// the hop ends (HopFeature). The animal itself is drawn where this body is (IHoppable.HopTo).
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Hopping.Model;
using Hearthwick.World;

namespace Hearthwick.Hopping
{
    public sealed partial class HopBody : CharacterBody3D, Player.IHeading
    {
        public Critter C { get; private set; }
        public float Yaw;
        /// <summary>How fast it gets on (up against something it stands, however hard it is steered at it).</summary>
        public float Speed => drive * held;
        float drive, held = 1f;
        public bool Swimming { get; private set; }
        public bool Fluttering { get; private set; }
        public bool Grounded => IsOnFloor() || Swimming;
        /// <summary>How deep the water is under it (0 on land).</summary>
        public float Depth { get; private set; }
        /// <summary>The storm of the world's end here (0..1: WorldLayout.Storm).</summary>
        public float Storm { get; private set; }

        public float Heading => Yaw;
        public float MoveSpeed => Speed;

        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;
        float hopLock;
        Func<Vector3, bool> inRoom;

        public void Setup(Critter c, Vector3 at, float yaw, Func<Vector3, bool> inRoom)
        {
            C = c;
            Name = "HopBody";
            this.inRoom = inRoom;
            CollisionLayer = 0;
            // (it bumps into the player's own body standing in its trance, and into the horses)
            CollisionMask = Solid | Terrain.LayerPlayer | Terrain.LayerCreature;
            float r = Math.Max(c.Radius, 0.08f), h = Math.Max(c.Height, 2f * r + 0.02f);
            AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = r, Height = h }, Position = new Vector3(0, h * 0.5f, 0) });
            FloorMaxAngle = Mathf.DegToRad(c.Slope);
            FloorSnapLength = 0.35f;
            SafeMargin = 0.02f;
            Yaw = yaw;
            TopLevel = true;
            GlobalPosition = at;
        }

        /// <summary>One physics step. wish: where it is steered (world, flat, length 0..1); jump this step; the jump key
        /// held (fluttering); sprint / slow; still: it stays put (lying down, grazing).</summary>
        public void Step(float dt, Vector3 wish, bool jump, bool jumpHeld, bool sprint, bool slow, bool still)
        {
            var w = GameWorld.Current;
            if (w == null) return;
            var p = GlobalPosition;
            hopLock -= dt;

            // ---- the water: the heightfield's, and the duck pond's (FishSchool)
            float surf = FishSchool.Surface(w.HF, p.X, p.Z);
            bool wet = !float.IsNaN(surf);
            Depth = wet ? FishSchool.Depth(w.HF, p.X, p.Z) : 0f;
            float rest = surf - C.FloatDepth;
            bool was = Swimming;
            Swimming = Swimming
                ? wet && Depth > C.SwimDepth * 0.8f && p.Y < rest + 0.35f
                : wet && hopLock <= 0f && Depth > C.SwimDepth && p.Y < rest + 0.12f;
            if (Swimming && !was && Velocity.Y < -2f)
                Events.Emit(Events.Splash, new Player.WaterSplash(new Vector3(p.X, surf, p.Z), Mathf.Clamp(-Velocity.Y / 9f * C.Height, 0.15f, 1f)));

            // ---- steering: turn toward the stick, go along the facing once it points roughly that way
            float amount = Math.Min(wish.Length(), 1f);
            float along = 0f;
            if (amount > 0.01f && !still)
            {
                float want = Mathf.Atan2(-wish.X, -wish.Z);
                float diff = Mathf.AngleDifference(Yaw, want);
                Yaw += Mathf.Clamp(diff, -C.Turn * dt, C.Turn * dt);
                along = Mathf.Clamp(Mathf.Cos(Mathf.AngleDifference(Yaw, want)) * 1.4f - 0.4f, 0f, 1f);
            }
            float top = Swimming ? (sprint ? C.SwimSprint : C.SwimSpeed) : slow ? C.Walk : sprint ? C.Sprint : C.Run;
            Storm = WorldLayout.Storm(p.X, p.Z);
            top *= 1f - 0.55f * Storm;
            float target = still ? 0f : top * amount * along;
            bool floor = IsOnFloor();
            float accel = Swimming ? 2.5f : floor ? (target > drive ? Math.Max(4f, 14f - C.Height * 5f) : 14f) : 2f;
            drive = Mathf.MoveToward(drive, target, accel * Math.Max(1f, top * 0.5f) * dt);
            var fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
            // no animal goes indoors (out of a room built round it, it may)
            if (drive > 0.01f && inRoom != null && inRoom(p + fwd * (C.Radius + 0.25f + drive * dt)) && !inRoom(p)) drive = 0f;

            var v = Velocity;
            v.X = fwd.X * drive; v.Z = fwd.Z * drive;
            Fluttering = false;
            if (Swimming)
            {
                // afloat: a damped spring toward the depth it rests at (a duck on the surface)
                v.Y += ((rest - p.Y) * 28f - v.Y * 7f) * dt;
                if (jump && !still)
                {
                    // a hop up out of the water (onto a bank, or back in with a splash)
                    v.Y = C.Jump * 0.85f;
                    Swimming = false; hopLock = 0.3f;
                    Events.Emit(Events.Splash, new Player.WaterSplash(new Vector3(p.X, surf, p.Z), 0.2f));
                }
            }
            else
            {
                if (floor)
                {
                    if (jump && !still) v.Y = C.Jump;
                    else v.Y = Math.Min(v.Y, 0f);
                }
                v.Y -= Critter.Gravity * dt;
                // a bird with the key held flaps its way down
                if (!floor && C.Flutter > 0f && jumpHeld && v.Y < -C.Flutter)
                {
                    v.Y = Mathf.MoveToward(v.Y, -C.Flutter, 40f * dt);
                    Fluttering = true;
                }
                else if (!floor && C.Flutter > 0f && jumpHeld && v.Y < 1.5f) Fluttering = true;
            }
            FloorSnapLength = Swimming || v.Y > 0.5f ? 0f : 0.35f;
            Velocity = v;
            MoveAndSlide();
            // (up against something it does not run on the spot)
            float on = IsOnWall() && IsOnFloor() && drive > 0.1f ? Mathf.Clamp(Velocity.Dot(fwd) / drive, 0f, 1f) : 1f;
            held = Mathf.MoveToward(held, on, 8f * dt);

            // ---- never out of the world, never through it
            var q = GlobalPosition;
            const float m = WorldLayout.EdgeMargin;
            float ex = Math.Clamp(q.X, -WorldLayout.HalfSize + m, WorldLayout.HalfSize - m), ez = Math.Clamp(q.Z, WorldLayout.MinZ + m, WorldLayout.MaxZ - m);
            if (ex != q.X || ez != q.Z) { q = new Vector3(ex, q.Y, ez); GlobalPosition = q; drive = 0f; }
            if (Caves.Caverns.Around(q.X, q.Y, q.Z) is Caves.Cave cave)
            {
                if (Caves.Caverns.At(q.X, q.Y + 0.5f, q.Z, 0.2f) == null)
                {
                    float f = cave.FloorAt(q.X, q.Z, q.Y + 3f);
                    if (!float.IsNaN(f) && q.Y < f - 0.6f) { GlobalPosition = new Vector3(q.X, f + 0.2f, q.Z); Velocity = Vector3.Zero; }
                }
            }
            else
            {
                float g = w.Terrain.HeightAt(q);
                if (q.Y < g - 1.5f) { GlobalPosition = new Vector3(q.X, g + 0.3f, q.Z); Velocity = Vector3.Zero; }
            }
        }

        /// <summary>Where the animal stands: the body's feet (afloat, its resting depth under the surface).</summary>
        public Vector3 Feet => GlobalPosition;
    }
}
