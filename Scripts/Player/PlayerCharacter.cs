// The player: a CharacterBody3D with the customisable rig. Moves relative to the camera (WASD / arrows), runs by default
// (Ctrl walks, Shift sprints), jumps, wades through shallow water and swims in deep water. While riding (Riding set by
// the horses feature) the body is carried by the horse and only the rig animates.
//
// Swimming starts where the water is deeper than SwimIn over the ground and stops where it gets shallower than SwimOut
// (the gap keeps it from flickering at the shore). Afloat, a damped spring holds the body FloatDepth under the surface,
// so jumping in plunges and bobs back up. The swimmer turns toward the stick and swims along its facing (gliding round in
// arcs, slow to start, long glides), Shift for the crawl, Ctrl to paddle slowly. Space climbs out onto a ledge in reach
// (a dock, a quay, a steep bank: Ledge), or hops up out of the water. Landing in water emits Events.Splash. In water
// deep enough, Ctrl dives (PlayerCharacter.Dive.cs).
// Space again in the air is a second jump with a front flip (one a jump; the rig turns: CharacterRig.Flip).
// With the Crystal of the Sea they are a mermaid in the sea (PlayerCharacter.Mermaid.cs).
// Ladders are climbed in PlayerCharacter.Ladder.cs, rock in PlayerCharacter.Cliff.cs, seats sat on in PlayerCharacter.Sit.cs,
// the paraglider flown in PlayerCharacter.Glide.cs (Space in the air, with the ground well below, opens it in place of the flip).
using System;
using Godot;
using Hearthwick.Cooking.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Player
{
    /// <summary>Something hit the water (Events.Splash): where (on the surface) and how hard (0.2 a hop .. 1 a long fall).</summary>
    public readonly record struct WaterSplash(Vector3 At, float Strength);

    public sealed partial class PlayerCharacter : CharacterBody3D, IHeading, IAvatar
    {
        public CharacterRig Rig { get; private set; }
        public Appearance Appearance { get; private set; } = new();
        public bool ControlsEnabled = true;
        /// <summary>The horse being ridden (set by the horses feature), or null.</summary>
        public Node3D Riding;
        /// <summary>Hopped into an animal (Hopping/HopFeature.cs): the body the player moves now, while this one stands in
        /// a trance where it is. Null: here in person.</summary>
        public Node3D Spirit;
        /// <summary>How much the farm animals shy from the player now (1 in person; in an animal, set with Spirit).</summary>
        public float Fright = 1f;
        /// <summary>Where the player's eyes are: the animal they hopped into, the horse they ride, or themselves. What is
        /// shown and simulated round the player goes by this.</summary>
        public Vector3 Here => Spirit != null && IsInstanceValid(Spirit) ? Spirit.GlobalPosition : Riding?.GlobalPosition ?? GlobalPosition;
        public float Facing;          // yaw of the character (0 = facing -z)
        public bool Swimming { get; private set; }
        /// <summary>How deep the feet are under the water surface in metres (0 out of the water).</summary>
        public float Immersion { get; private set; }
        /// <summary>Where the player would stand after climbing out of the water (Space), when a ledge is in reach.</summary>
        public Vector3? Ledge { get; private set; }
        public bool Climbing => climbT >= 0f;

        public float WalkSpeed = 2.6f, RunSpeed = 5.6f, SprintSpeed = 8.2f;
        /// <summary>Something heavy in the hands (a snowball carried or pushed, Snowmen/): 0 nothing .. 1 the heaviest. It
        /// caps the speed on foot, from a slow run down to an amble.</summary>
        public float Burden;
        /// <summary>Something in both hands (a snowball): the interact key only reaches what takes it
        /// (IInteractable.WhileHandsFull).</summary>
        public bool HandsFull;
        /// <summary>Stood in something that carries them (the mine's lift, Dwarves/MineFeature.Lift.cs): puts where they would walk to
        /// where that is, on its floor and between its sides. Null: on their own feet.</summary>
        public Func<Vector3, Vector3> Carried;
        /// <summary>How they look and go while carried, said after every step of it (a sled: Sledding/SledRace.cs).</summary>
        public Action CarriedAs;
        /// <summary>Goes on by themselves without a key held (Player/AutoRunFeature.cs); null: there is no such feature.</summary>
        public AutoRunFeature Auto;
        public float SwimSpeed = 2.4f, SwimSprintSpeed = 3.8f, SwimSlowSpeed = 1.2f;
        public float JumpSpeed = 6.2f, Gravity = 18f;
        /// <summary>The second jump, in the air (with a front flip), and how long the flip takes.</summary>
        public float AirJumpSpeed = 6.0f;
        public const float FlipTime = 0.62f;
        /// <summary>How far under the surface the body's origin floats (the head and shoulders stay above it).</summary>
        public const float FloatDepth = 0.9f;
        // water depth over the ground (scaled by the character's height) where swimming starts / stops
        const float SwimIn = 1.0f, SwimOut = 0.82f;
        const float HopSpeed = 4.6f, ClimbTime = 0.8f, LedgeMax = 1.5f;
        float moveSpeed, rigDrop;
        float hopLock, ledgeIn, climbT = -1f;
        bool hopped;                  // in the air after hopping out of the water
        bool airJumped;               // the second jump is spent (until standing on something again)
        float flipT = -1f;            // 0..1 through the flip
        Vector3 climbFrom, climbTo;
        const uint FloorMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;
        readonly CapsuleShape3D capsule = new() { Radius = 0.3f, Height = 1.35f };

        public float Heading => Facing;
        public float MoveSpeed => moveSpeed;
        /// <summary>The way the keys push them now (level, 1 at most), whether or not they get on.</summary>
        public Vector3 Wish { get; private set; }

        public override void _Ready()
        {
            CollisionLayer = Terrain.LayerPlayer;
            CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            var shape = new CollisionShape3D { Shape = capsule, Position = new Vector3(0, 0.675f, 0) };
            AddChild(shape);
            FloorMaxAngle = Mathf.DegToRad(48f);
            FloorSnapLength = 0.4f;
            SafeMargin = 0.02f;
            Rig = new CharacterRig { Name = "Rig", Always = true };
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
            // (an agent's tools may not carry it about: docs/agents.md)
            Agents.AgentMode.Guard(GlobalPosition, p);
            GlobalPosition = p;
            Velocity = Vector3.Zero;
            climbT = -1f; Rig.Climb = 0f; hopped = false;
            airJumped = false; flipT = -1f; Rig.Flip = 0f;
            Swimming = false; Immersion = 0f; Ledge = null; EndDive();
            LeaveLadder(); ladderLeft = null; ladderWait = 0f; ladderDropped = false;
            LeaveSeat(false);
            EndCliff(); CliffLean = 0f; cliffPush = 0f; Unwedge();
            StowGlider(); glideCool = 0f;
            if (facing.HasValue) { Facing = facing.Value; Rig.Rotation = new Vector3(0, Facing, 0); }
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            Wish = Vector3.Zero;
            // the flip turns on through whatever comes (landing early hurries it up); getting on or into something ends it
            bool held = Riding != null || climbT >= 0f || OnLadder != null || Swimming || Seated != null || OnCliff || Gliding;
            if (held) { airJumped = false; Unwedge(); }
            Breathe(dt, !OnCliff && !Gliding && (held || Footing));
            if (flipT >= 0f)
            {
                flipT += dt / FlipTime * (IsOnFloor() ? 2.5f : 1f);
                if (flipT >= 1f || held) flipT = -1f;
            }
            Rig.Flip = flipT >= 0f ? Math.Max(flipT, 1e-3f) : 0f;
            if (Riding != null)
            {
                Swimming = false; Immersion = 0f; Ledge = null; EndDive();
                Rig.Swimming = false; Rig.WaterLine = float.NaN;
                LeaveLadder(); LeaveSeat(false); EndCliff(); CliffLean = 0f; StowGlider(); GliderReady = false; Unwedge();
                return;
            }
            var w = GameWorld.Current;
            if (FaintStep(dt)) return;
            // (the breath held under water, by last step's depth and speed)
            AirStep(dt, moveSpeed > DiveSpeed * 1.15f * (1f + Fed(Boost.Swim)));
            if (climbT >= 0f) { ClimbStep(dt); return; }
            if (scrambleT >= 0f) { ScrambleStep(dt); return; }
            if (Carried != null) { CarriedStep(dt); return; }
            var cam = w?.Cam;
            bool controls = ControlsEnabled && !GameInput.Typing;
            Vector2 input = controls ? Input.GetVector(Names.Of(GameInput.Left), Names.Of(GameInput.Right), Names.Of(GameInput.Forward), Names.Of(GameInput.Back)) : Vector2.Zero;
            Vector3 wish = Vector3.Zero;
            if (cam != null && input != Vector2.Zero)
                wish = (cam.Forward * -input.Y + cam.Right * input.X);
            if (wish.LengthSquared() > 1f) wish = wish.Normalized();
            // running on by themselves (also while they type): the forward key's place is taken, along a road where they are on one
            bool auto = ControlsEnabled && cam != null && Auto is { On: true };
            if (auto) { wish = Auto.Walk(this, input, dt); input.Y = Auto.On ? -1f : 0f; }
            Wish = wish;
            bool jump = controls && GameInput.JustPressed(GameInput.Jump);
            bool sprint = auto ? Auto.Fast : controls && Input.IsActionPressed(Names.Of(GameInput.Sprint));
            bool slow = controls && Input.IsActionPressed(Names.Of(GameInput.Walk));
            bool rise = controls && Input.IsActionPressed(Names.Of(GameInput.Jump));
            // (by themselves they start up no ladder and no rock)
            bool climbs = controls && !auto;
            if (OnLadder != null) { LadderStep(dt, wish, jump, sprint); return; }
            if (Seated != null) { SitStep(dt, wish, jump); return; }
            if (OnCliff) { CliffStep(dt, input, jump, slow); return; }
            // the paraglider: flying it, or Space in the air opening it (in place of the flip)
            if (Gliding) { GlideStep(dt, wish, jump, sprint, slow); return; }
            if (Mermaid) GliderReady = false; else ReadyGlider(dt);
            if (jump && GliderReady && OpenGlider()) { GlideStep(dt, wish, false, sprint, slow); return; }

            // ---- water: how deep it is here, how deep we are in it
            float water = w != null ? w.Terrain.WaterAt(GlobalPosition.X, GlobalPosition.Z) : float.NaN;
            bool wet = !float.IsNaN(water);
            float size = Rig.Scale.Y;
            Immersion = wet ? Math.Max(0f, water - GlobalPosition.Y) : 0f;
            float bottom = wet ? water - w.Terrain.HeightAt(GlobalPosition) : 0f;
            DeepHere = Swimming && CanDive(bottom);
            hopLock -= dt;
            bool was = Swimming;
            Swimming = Swimming
                ? wet && bottom > SwimOut * size && Immersion > 0.35f * size
                : wet && hopLock <= 0f && bottom > SwimIn * size && Immersion > 0.75f * size;
            if (Swimming && !was)
            {
                // landing in the water: a splash, and the water takes most of the fall
                if (Velocity.Y < -2f) Events.Emit(Events.Splash, new WaterSplash(new Vector3(GlobalPosition.X, water, GlobalPosition.Z), Mathf.Clamp(-Velocity.Y / 9f, 0.2f, 1.2f)));
                Velocity = new Vector3(Velocity.X, Math.Max(Velocity.Y, -3.5f), Velocity.Z);
                hopped = false;
            }
            if (!Swimming) EndDive();

            // (afloat near the bottom, don't get pulled down onto it)
            FloorSnapLength = Swimming ? 0f : 0.4f;
            if (Swimming)
            {
                // (deep enough: Ctrl dives; under water Space rises and Ctrl sinks)
                if (!Diving && slow && hopLock <= 0f && CanDive(bottom)) StartDive(water);
                if (Diving) Dive(dt, input, water, rise, slow, sprint);
                else
                {
                    // (afloat under a cliff: up the rock out of the water)
                    if (!Mermaid && TryCliff(dt, wish, climbs, water)) return;
                    Swim(dt, wish, water, jump, sprint, slow);
                }
            }
            else if (!Mermaid && TryLadder(ref wish, climbs)) return;
            else if (!Mermaid && TryCliff(dt, wish, climbs)) return;
            else Walk(dt, wish, jump, sprint, slow, wet ? Immersion / size : 0f);
            StayInWorld();
            WedgeStep(dt, wish.LengthSquared() > 0.2f || jump);

            // never fall through the world
            if (w != null)
            {
                float g = w.Terrain.HeightAt(GlobalPosition);
                var gp = GlobalPosition;
                // (in a cave it is the cave's floor that is under one)
                if (Caves.Caverns.Around(gp.X, gp.Y, gp.Z) is Caves.Cave cave)
                {
                    if (Caves.Caverns.At(gp.X, gp.Y + 0.9f, gp.Z, 0.3f) == null)
                    {
                        float f = cave.FloorAt(gp.X, gp.Z, gp.Y + 3f);
                        if (!float.IsNaN(f) && gp.Y < f - 0.6f) Teleport(new Vector3(gp.X, f + 0.3f, gp.Z));
                    }
                }
                else if (gp.Y < g - 2f) Teleport(new Vector3(gp.X, g + 0.5f, gp.Z));
            }

            // (under water the way up and down counts too: the rig swims by it)
            moveSpeed = Diving ? Velocity.Length() : new Vector2(Velocity.X, Velocity.Z).Length();
            // (just off the rock: upright again, not at once)
            CliffLean = Mathf.MoveToward(CliffLean, 0f, dt * 5f);
            Rig.Rotation = new Vector3(-CliffLean, Facing, 0);
            Rig.Speed = moveSpeed;
            Rig.Grounded = Footing || Swimming;
            Rig.VerticalSpeed = Velocity.Y;
            Rig.SwimSpeed = Mermaid ? MerSpeed : SwimSpeed;
            if (Mermaid) FeelFloor();
            Rig.Swimming = Swimming;
            // afloat, the rig is told the depth the body rests at (not the depth now), so plunges and bobs show; diving,
            // the depth now (deeper than it floats: the rig dives)
            Rig.WaterLine = Swimming ? (Diving ? Math.Max(FloatDepth, water - GlobalPosition.Y) : FloatDepth) : wet ? water - GlobalPosition.Y : float.NaN;
            // the body rides SafeMargin above the floor while it moves, and higher on slopes (the capsule's round bottom
            // touches uphill of its centre): set the rig down on the floor right under the character
            float drop = 0f;
            if (IsOnFloor() && !Swimming)
            {
                var p = GlobalPosition;
                if (Rays.Hit(GetWorld3D().DirectSpaceState, p + Vector3.Up * 0.3f, p + Vector3.Down * 0.2f, FloorMask, out var floor))
                    drop = Mathf.Clamp(floor.Y - p.Y, -0.15f, 0.03f);
            }
            rigDrop = Mathf.Lerp(rigDrop, drop, 1f - Mathf.Exp(-dt * 25f));
            Rig.Position = new Vector3(0, rigDrop, 0);
        }

        /// <summary>In a lift under way: they walk about on its floor, which nothing takes them off.</summary>
        void CarriedStep(float dt)
        {
            bool controls = ControlsEnabled && !GameInput.Typing;
            var input = controls ? Input.GetVector(Names.Of(GameInput.Left), Names.Of(GameInput.Right), Names.Of(GameInput.Forward), Names.Of(GameInput.Back)) : Vector2.Zero;
            var wish = GameWorld.Current?.Cam is { } cam ? cam.Forward * -input.Y + cam.Right * input.X : Vector3.Zero;
            var hv = new Vector3(Velocity.X, 0f, Velocity.Z).Lerp(wish.LimitLength(1f) * WalkSpeed, 1f - Mathf.Exp(-12f * dt));
            var was = GlobalPosition;
            GlobalPosition = Carried(was + hv * dt);
            hv = new Vector3(GlobalPosition.X - was.X, 0f, GlobalPosition.Z - was.Z) / Mathf.Max(dt, 1e-4f);
            Velocity = hv;
            if (wish.LengthSquared() > 0.01f) Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-wish.X, -wish.Z), 1f - Mathf.Exp(-dt * 14f));
            moveSpeed = hv.Length();
            Swimming = false; Immersion = 0f; GliderReady = false; airJumped = false;
            Rig.Rotation = new Vector3(0, Facing, 0);
            Rig.Position = Vector3.Zero; rigDrop = 0f;
            Rig.Speed = moveSpeed; Rig.Grounded = true; Rig.VerticalSpeed = 0f; Rig.Swimming = false; Rig.WaterLine = float.NaN;
            CarriedAs?.Invoke();
        }

        /// <summary>On land (and wading): runs toward the stick, jumps; deeper water slows it down.</summary>
        void Walk(float dt, Vector3 wish, bool jump, bool sprint, bool slow, float wade)
        {
            Ledge = null;
            float speed = RunSpeed;
            if (sprint) speed = SprintSpeed;
            if (slow) speed = WalkSpeed;
            speed *= 1f + Fed(Boost.Walk);
            // knee deep and more: wading slows down to half
            speed *= Mathf.Lerp(1f, 0.5f, Mathf.SmoothStep(0.25f, 0.85f, wade));
            // (against the storm's wind)
            speed *= 1f - 0.55f * Hindered;
            if (Burden > 0f) speed = Math.Min(speed, Mathf.Lerp(RunSpeed * 0.75f, WalkSpeed * 0.8f, Mathf.Clamp(Burden, 0f, 1f)));
            // hopping out of the water is no quicker than swimming
            if (hopped) speed = Math.Min(speed, Mermaid ? MerSprintSpeed : SwimSprintSpeed);

            var v = Velocity;
            var target = wish * speed;
            float accel = Footing ? 14f : 4f;
            var hv = new Vector3(v.X, 0, v.Z).Lerp(target, 1f - Mathf.Exp(-accel * dt));
            v.X = hv.X; v.Z = hv.Z;
            Slip(ref v, dt);
            if (Footing)
            {
                hopped = false; airJumped = false;
                if (jump) v.Y = JumpSpeed;
                else v.Y = Math.Min(v.Y, 0);
            }
            else if (jump && !airJumped && !Mermaid)
            {
                // the second jump: up again from wherever the first one got to, turning a front flip
                airJumped = true;
                v.Y = AirJumpSpeed;
                flipT = 0f;
            }
            v.Y -= Gravity * dt;
            Velocity = v;
            MoveAndSlide();
            if (wish.LengthSquared() > 0.01f)
                Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-wish.X, -wish.Z), 1f - Mathf.Exp(-dt * 14f));
        }

        /// <summary>On the sled run (Sledding/): the snow is so smooth there that nobody gets up it, in jumps neither; they slide down it slowly.</summary>
        bool Slip(ref Vector3 v, float dt)
        {
            var at = GlobalPosition;
            if (!Sledding.Model.SledRun.Slips(at.X, at.Z) || GameWorld.Current is not { } w || at.Y > w.Terrain.HeightAt(at) + 3.5f) return false;
            var hf = w.HF;
            var up = new Vector3(hf.Height(at.X + 1.5f, at.Z) - hf.Height(at.X - 1.5f, at.Z), 0f, hf.Height(at.X, at.Z + 1.5f) - hf.Height(at.X, at.Z - 1.5f)) / 3f;
            float steep = up.Length();
            if (steep < 0.02f) return false;
            up /= steep;
            float by = v.Dot(up), least = -Mathf.Min(2.4f, steep * 9f);
            if (by > least) v += up * (Mathf.MoveToward(by, least, 60f * dt) - by);
            if (by > 1f && IsOnFloor()) Slipped = true;
            return true;
        }
        /// <summary>They tried to get up the sled run on foot (whoever tells them why not takes it back).</summary>
        public bool Slipped;

        /// <summary>Afloat: turns toward the stick and swims along its facing, the strokes' surge in the speed; Space climbs
        /// out onto a ledge or hops.</summary>
        void Swim(float dt, Vector3 wish, float water, bool jump, bool sprint, bool slow)
        {
            ledgeIn -= dt;
            if (ledgeIn <= 0f) { ledgeIn = 0.1f; Ledge = Mermaid ? null : FindLedge(water); }
            if (jump && Ledge is Vector3 to) { StartClimb(to, water); return; }

            float speed = (Mermaid ? (sprint ? MerTopSprint : MerTopSpeed) : sprint ? SwimSprintSpeed : slow ? SwimSlowSpeed : SwimSpeed) * (1f - 0.5f * Hindered) * (1f + Fed(Boost.Swim));
            float amount = wish.Length();
            float along = 0f;
            if (amount > 0.01f)
            {
                Facing = Mathf.LerpAngle(Facing, Mathf.Atan2(-wish.X, -wish.Z), 1f - Mathf.Exp(-dt * 4.5f));
                // swim on once facing roughly the way the stick points (a sharp turn slows to turn round first)
                along = Mathf.Clamp(FacingDir.Dot(wish / amount), 0f, 1f);
            }
            var target = FacingDir * speed * amount * along * Rig.SwimSurge;
            var v = Velocity;
            var hv = new Vector3(v.X, 0, v.Z);
            // slow to get going, long glides
            float accel = target.LengthSquared() > hv.LengthSquared() ? 3f : 1.2f;
            hv = hv.Lerp(target, 1f - Mathf.Exp(-accel * dt));
            v.X = hv.X; v.Z = hv.Z;
            // float: a damped spring toward the resting depth
            // (riding the swell: World/Waves.cs, the waves the water shader draws)
            float swell = Waves.Height(GlobalPosition.X, GlobalPosition.Z, Terrain.WaveClock);
            v.Y += ((water + swell - FloatDepth - GlobalPosition.Y) * 28f - v.Y * 7f) * dt;
            if (jump)
            {
                // a hop up out of the water (and back in with a splash)
                v.Y = Mermaid ? LeapSpeed : HopSpeed;
                Swimming = false; hopped = true; hopLock = 0.3f; Ledge = null;
                Events.Emit(Events.Splash, new WaterSplash(new Vector3(GlobalPosition.X, water, GlobalPosition.Z), Mermaid ? 0.5f : 0.25f));
            }
            Velocity = v;
            MoveAndSlide();
        }

        /// <summary>A ledge in front to climb out onto: a walkable top up to LedgeMax above the water within arm's reach,
        /// nothing overhead or in the way over the edge, and room to stand on it. Where the player would stand, or null.</summary>
        Vector3? FindLedge(float water)
        {
            var space = GetWorld3D().DirectSpaceState;
            var p = GlobalPosition;
            var fwd = FacingDir;
            Godot.Collections.Dictionary Ray(Vector3 a, Vector3 b) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(a, b, FloorMask));
            // under a pier: nothing to climb onto from here
            if (Ray(new Vector3(p.X, water + 0.2f, p.Z), new Vector3(p.X, water + LedgeMax + 0.4f, p.Z)).Count > 0) return null;
            for (float reach = 0.55f; reach <= 0.96f; reach += 0.2f)
            {
                var at = p + fwd * reach;
                var hit = Ray(new Vector3(at.X, water + LedgeMax + 0.3f, at.Z), new Vector3(at.X, water - 0.3f, at.Z));
                if (hit.Count == 0) continue;
                var top = hit["position"].AsVector3();
                if (hit["normal"].AsVector3().Y < 0.7f || top.Y - water < 0.1f || top.Y - water > LedgeMax) continue;
                // the way up and over the edge is clear
                if (Ray(new Vector3(p.X, top.Y + 0.6f, p.Z), new Vector3(at.X, top.Y + 0.6f, at.Z)).Count > 0) continue;
                var stand = new Vector3(at.X, top.Y + 0.05f, at.Z);
                var q = new PhysicsShapeQueryParameters3D
                {
                    Shape = capsule, Transform = new Transform3D(Basis.Identity, stand + Vector3.Up * 0.675f), CollisionMask = CollisionMask, Margin = 0.02f,
                };
                if (space.IntersectShape(q, 1).Count > 0) continue;
                return stand;
            }
            return null;
        }

        void StartClimb(Vector3 to, float water)
        {
            climbFrom = GlobalPosition; climbTo = to; climbT = 0f;
            Swimming = false; Ledge = null; Velocity = Vector3.Zero;
            var d = to - climbFrom;
            Facing = Mathf.Atan2(-d.X, -d.Z);
            Events.Emit(Events.Splash, new WaterSplash(new Vector3(climbFrom.X, water, climbFrom.Z), 0.3f));
        }

        /// <summary>Carries the body up out of the water and over the edge onto the ledge (the rig plays the scramble).</summary>
        void ClimbStep(float dt)
        {
            climbT += dt / ClimbTime;
            float t = Math.Min(climbT, 1f);
            float rise = Mathf.SmoothStep(0f, 0.6f, t), over = Mathf.SmoothStep(0.3f, 1f, t);
            GlobalPosition = new Vector3(Mathf.Lerp(climbFrom.X, climbTo.X, over), Mathf.Lerp(climbFrom.Y, climbTo.Y, rise), Mathf.Lerp(climbFrom.Z, climbTo.Z, over));
            Velocity = Vector3.Zero;
            moveSpeed = 0f;
            Immersion = 0f;
            Rig.Climb = Math.Max(t, 1e-3f);
            Rig.Swimming = false; Rig.WaterLine = float.NaN;
            Rig.Speed = 0f; Rig.Grounded = true; Rig.VerticalSpeed = 0f;
            Rig.Rotation = new Vector3(0, Facing, 0);
            rigDrop = 0f; Rig.Position = Vector3.Zero;
            if (t >= 1f) { climbT = -1f; Rig.Climb = 0f; }
        }

        public Vector3 FacingDir => new(-Mathf.Sin(Facing), 0, -Mathf.Cos(Facing));

        // (as the living world sees the local player: Core/SharedWorld.cs)
        int IAvatar.NetId => SharedWorld.MyId;
        string IAvatar.DisplayName => Appearance.Name;
        Vector3 IAvatar.Ground => Here;
        float IAvatar.Fright => Spirit != null ? Fright : 1f;
        bool IAvatar.Mounted => Riding != null;
        bool IAvatar.Present => true;
    }
}
