// The player: a CharacterBody3D with the customisable rig. Moves relative to the camera (WASD / arrows), runs by default
// (Ctrl walks, Shift sprints), jumps, wades through shallow water and swims in deep water. While riding (Riding set by
// the horses feature) the body is carried by the horse and only the rig animates.
using System;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter : CharacterBody3D, IHeading
    {
        public CharacterRig Rig { get; private set; }
        public Appearance Appearance { get; private set; } = new();
        public bool ControlsEnabled = true;
        /// <summary>The horse being ridden (set by the horses feature), or null.</summary>
        public Node3D Riding;
        public float Facing;          // yaw of the character (0 = facing -z)
        public bool Swimming { get; private set; }

        public float WalkSpeed = 2.6f, RunSpeed = 5.6f, SprintSpeed = 8.2f, SwimSpeed = 2.4f;
        public float JumpSpeed = 6.2f, Gravity = 18f;
        float moveSpeed, rigDrop;
        const uint FloorMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        public float Heading => Facing;
        public float MoveSpeed => moveSpeed;

        public override void _Ready()
        {
            CollisionLayer = Terrain.LayerPlayer;
            CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            var shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.35f }, Position = new Vector3(0, 0.675f, 0) };
            AddChild(shape);
            FloorMaxAngle = Mathf.DegToRad(48f);
            FloorSnapLength = 0.4f;
            SafeMargin = 0.02f;
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            Rig.Build(Appearance);
        }

        public void SetAppearance(Appearance a)
        {
            Appearance = a.Clone();
            Rig.Build(Appearance);
            Events.Emit(Events.AppearanceChanged, Appearance);
        }

        public void Teleport(Vector3 p, float? facing = null)
        {
            GlobalPosition = p;
            Velocity = Vector3.Zero;
            if (facing.HasValue) { Facing = facing.Value; Rig.Rotation = new Vector3(0, Facing, 0); }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (Riding != null) return;
            float dt = (float)delta;
            var w = GameWorld.Current;
            var cam = w?.Cam;
            Vector2 input = ControlsEnabled ? Input.GetVector(GameInput.Left, GameInput.Right, GameInput.Forward, GameInput.Back) : Vector2.Zero;
            Vector3 wish = Vector3.Zero;
            if (cam != null && input != Vector2.Zero)
                wish = (cam.Forward * -input.Y + cam.Right * input.X);
            if (wish.LengthSquared() > 1f) wish = wish.Normalized();

            // water
            float water = w != null ? w.Terrain.WaterAt(GlobalPosition.X, GlobalPosition.Z) : float.NaN;
            float depth = float.IsNaN(water) ? 0f : water - GlobalPosition.Y;
            Swimming = depth > 1.05f;

            float speed = RunSpeed;
            if (ControlsEnabled && Input.IsActionPressed(GameInput.Sprint)) speed = SprintSpeed;
            if (ControlsEnabled && Input.IsActionPressed(GameInput.Walk)) speed = WalkSpeed;
            if (depth > 0.45f && !Swimming) speed *= 0.6f;
            if (Swimming) speed = SwimSpeed;

            var v = Velocity;
            var target = wish * speed;
            float accel = IsOnFloor() || Swimming ? 14f : 4f;
            var hv = new Vector3(v.X, 0, v.Z).Lerp(target, 1f - Mathf.Exp(-accel * dt));
            v.X = hv.X; v.Z = hv.Z;

            if (Swimming)
            {
                // float with the head above the surface
                float want = water - 0.95f;
                v.Y = Mathf.Lerp(v.Y, (want - GlobalPosition.Y) * 4f, 1f - Mathf.Exp(-6f * dt));
            }
            else
            {
                if (IsOnFloor())
                {
                    if (ControlsEnabled && Input.IsActionJustPressed(GameInput.Jump)) v.Y = JumpSpeed;
                    else v.Y = Math.Min(v.Y, 0);
                }
                v.Y -= Gravity * dt;
            }
            Velocity = v;
            MoveAndSlide();

            // never fall through the world
            if (w != null)
            {
                float g = w.Terrain.HeightAt(GlobalPosition);
                if (GlobalPosition.Y < g - 2f) Teleport(new Vector3(GlobalPosition.X, g + 0.5f, GlobalPosition.Z));
            }

            moveSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
            if (wish.LengthSquared() > 0.01f)
            {
                float want = Mathf.Atan2(-wish.X, -wish.Z);
                Facing = Mathf.LerpAngle(Facing, want, 1f - Mathf.Exp(-dt * 14f));
            }
            Rig.Rotation = new Vector3(0, Facing, 0);
            Rig.Speed = moveSpeed;
            Rig.Grounded = IsOnFloor() || Swimming;
            Rig.VerticalSpeed = Velocity.Y;
            Rig.RunSpeed = RunSpeed;
            // the body rides SafeMargin above the floor while it moves, and higher on slopes (the capsule's round bottom
            // touches uphill of its centre): set the rig down on the floor right under the character
            float drop = 0f;
            if (IsOnFloor() && !Swimming)
            {
                var from = GlobalPosition + Vector3.Up * 0.3f;
                var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, GlobalPosition + Vector3.Down * 0.2f, FloorMask));
                if (hit.Count > 0) drop = Mathf.Clamp(hit["position"].AsVector3().Y - GlobalPosition.Y, -0.15f, 0.03f);
            }
            rigDrop = Mathf.Lerp(rigDrop, drop, 1f - Mathf.Exp(-dt * 25f));
            Rig.Position = new Vector3(0, rigDrop, 0);
        }

        public Vector3 FacingDir => new(-Mathf.Sin(Facing), 0, -Mathf.Cos(Facing));
    }
}
