// A character's body built from an Appearance (big rounded head, small tapered body, mitten hands, stubby legs in chunky
// shoes) as a set of pivots, animated procedurally: walk / run cycles from the movement speed, idle breathing and
// glances, blinking, jumping, riding, sitting, swimming and a few emotes. Faces -Z (Godot's forward). How the feet step and the
// hips ride at every speed is Model/Stride.cs (a foot that carries stands still on the ground); the legs reach them by
// two-bone IK. Standing, the lower sole is kept on the floor, so the feet never hover. The swim strokes are in CharacterRig.Swim.cs.
// Out of sight only its time and its stride go on (Watched): how it stands is worked out once somebody can see it.
//
// Pivots: Body (hips) > Torso mesh, Skirt (long skirts, lifted when riding / sitting), Back (capes, flow with speed),
// Head (at the neck) > Eyes (Open / Closed / Happy), ArmL/R (shoulders) > Elbow, LegL/R (hips) > Knee > Ankle.
using System;
using System.Diagnostics;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters.Model;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public enum RigPose { Normal, Ride, Sit, Wave, Hammer, Cheer, Sleep, Ladder, Cliff, Guitar, Offer, Glide, Row, Trance, Touch, Dance, Mine, Cook, Eat, Read, Work, Drink, Water, Reach, Bow, BowDraw, Sled, SledFlat }
    /// <summary>What the hands hold: a rod out over the water, swung back to cast, hauled on; a catch held up to show; a
    /// snowball carried in both arms, or pushed along the ground in front (Snowmen/: its size in HoldSize); a pickaxe
    /// over the shoulder (Dwarves/MineFeature.cs).</summary>
    public enum RigHold { None, Rod, RodBack, RodPull, Show, Carry, Push, Pick }

    public sealed partial class CharacterRig : Node3D
    {
        public Appearance Appearance { get; private set; }

        /// <summary>Horizontal speed in m/s (drives the gait).</summary>
        public float Speed;
        public bool Grounded = true;
        public float VerticalSpeed;
        /// <summary>A front flip in the air (the second jump): 0..1 through the turn, 0 when not flipping.</summary>
        public float Flip;
        /// <summary>Becoming someone (Player/BecomeFx.cs): a whirl about the upright (extra yaw, radians) and a stretch
        /// (1 none, more: taller and thinner, less: squashed), about the feet.</summary>
        public float Whirl, Stretch = 1f;
        public RigPose Pose = RigPose.Normal;
        /// <summary>How a dancer holds itself (RigPose.Dance), given anew every frame.</summary>
        public Hearthwick.Moonlight.Model.DancePose Dance;
        /// <summary>Something held in the hands (the arms only, over whatever the rest of the pose is: standing or
        /// sitting): a fishing rod, a fish one caught (Fishing/FishingFeature.cs).</summary>
        public RigHold Hold = RigHold.None;
        /// <summary>How big what is carried or pushed is (0 small .. 1 as big as it gets): the arms go wider round it, and
        /// one bends lower over a small snowball.</summary>
        public float HoldSize;
        /// <summary>Flying the paraglider (RigPose.Glide): how far the pilot and the wing bank into a turn (radians, the
        /// roll; from how fast the facing turns and the airspeed in Speed, so a remote copy banks the same).</summary>
        public float GlideBank { get; private set; }
        /// <summary>On a sled (RigPose.Sled, SledFlat; Sledding/): how steeply it goes up before them and to the right (radians), given anew every
        /// frame by whoever draws the sled.</summary>
        public Vector2 SledTilt;
        float sledLean;
        /// <summary>Rowing (RigPose.Row): where the hands hold the oars, in the rig's own frame (unscaled; null: in the lap),
        /// and how far the body leans (radians, negative forward), both set by the boat (Boats/Boat.cs).</summary>
        public Vector3? RowGripL, RowGripR;
        public float RowLean;
        /// <summary>A hand laid on a rune stone (RigPose.Touch, Runestones/): where the right palm rests, in the rig's own
        /// frame (unscaled; null: held out in front), and whether the rune has woken (a glad face).</summary>
        public Vector3? TouchAt;
        public bool TouchGlad;
        /// <summary>Swinging a pickaxe (RigPose.Mine): how far through the swing it is (0 .. 1; it falls at SwingHit), set by whoever
        /// swings it; negative: by the rig's own time (a remote copy). And how far up (+1) or down (-1) the blow goes.</summary>
        public float Swing = -1f, SwingTilt;
        public const float SwingTime = 0.62f, SwingHit = 0.62f;
        public float SwingNow => Swing >= 0f ? Swing : time / SwingTime % 1f;
        /// <summary>How far up the pick is in the swing: 0 down on the rock .. 1 back over the shoulder.</summary>
        static float SwingUp(float u) => u < 0.46f ? Mathf.SmoothStep(0f, 1f, u / 0.46f) : u < SwingHit ? 1f - (u - 0.46f) * (u - 0.46f) / ((SwingHit - 0.46f) * (SwingHit - 0.46f)) : 0.07f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, (u - SwingHit) / 0.2f));
        /// <summary>Where the pickaxe is that the hands hold (its handle's end the origin, y along it, its point along x), swung or over
        /// the shoulder.</summary>
        public Transform3D PickNow()
        {
            var fwd = -GlobalBasis.Z.Normalized(); var right = GlobalBasis.X.Normalized();
            Vector3 along, way, at = HandPosition(1);
            if (Pose == RigPose.Mine)
            {
                float a = Mathf.Lerp(1.75f - 0.45f * SwingTilt, -0.75f, SwingUp(SwingNow));
                along = Vector3.Up * Mathf.Cos(a) + fwd * Mathf.Sin(a); way = fwd * Mathf.Cos(a) - Vector3.Up * Mathf.Sin(a);
                at = at.Lerp(HandPosition(-1), 0.5f);
            }
            else { along = (Vector3.Up * 0.62f - fwd * 0.74f + right * 0.12f).Normalized(); way = (fwd * 0.62f + Vector3.Up * 0.74f).Normalized(); way = (way - along * way.Dot(along)).Normalized(); }
            float size = Mathf.Min(1f, GlobalBasis.Scale.Y * 1.15f);
            return new Transform3D(new Basis(way * size, along * size, way.Cross(along) * size), at - along * 0.26f * size);
        }
        /// <summary>Where the pan is that one cooks in (RigPose.Cook; Cooking/CookingMeshes.cs: its grip the origin, the pan out along
        /// -Z), held level whatever the arm does; and the dish one eats from (RigPose.Eat), standing on the left hand.</summary>
        public Transform3D PanNow() => InHand(HandPosition(1), Vector3.Zero);
        public Transform3D DishNow() => InHand(HandPosition(-1), new Vector3(0.05f, 0.03f, -0.07f));
        Transform3D InHand(Vector3 hand, Vector3 off)
        {
            var b = new Basis(Vector3.Up, GlobalRotation.Y).Scaled(Vector3.One * Mathf.Min(1f, GlobalBasis.Scale.Y * 1.1f));
            return new Transform3D(b, hand + b * off);
        }
        /// <summary>What the hands hold in the poses for the furniture of a house (Household/HouseholdMeshes.cs says how each lies): a book
        /// (RigPose.Read), a mug (Drink), a watering can (Water) and a hammer (Hammer).</summary>
        public Transform3D BookNow()
        {
            var b = InHand((HandPosition(1) + HandPosition(-1)) * 0.5f, new Vector3(0f, 0.035f, -0.03f));
            return new Transform3D(b.Basis * new Basis(Vector3.Right, 0.55f), b.Origin);
        }
        public Transform3D MugNow()
        {
            // (it tips as it comes to the mouth)
            float near = 1f - Mathf.Clamp((HandPosition(1).DistanceTo(MouthPosition) / Mathf.Max(GlobalBasis.Scale.Y, 0.01f) - 0.12f) / 0.22f, 0f, 1f);
            var b = InHand(HandPosition(1), new Vector3(-0.012f, 0.02f, -0.03f));
            return new Transform3D(b.Basis * new Basis(Vector3.Right, 0.75f * near), b.Origin);
        }
        public Transform3D CanNow()
        {
            var b = InHand(HandPosition(1), Vector3.Zero);
            return new Transform3D(b.Basis * new Basis(Vector3.Right, -0.42f - 0.06f * Mathf.Sin(time * 2.2f)), b.Origin);
        }
        public Transform3D HammerNow()
        {
            var fore = (HandPosition(1) - elbowR.GlobalPosition).Normalized();
            var right = GlobalBasis.X.Normalized();
            var over = right.Cross(fore).Normalized();
            // (cocked back over the arm on the way up, let go along it on the way down)
            float a = Mathf.Lerp(0.5f, 1.35f, 0.5f + 0.5f * Mathf.Sin(time * 9f));
            var along = fore * Mathf.Cos(a) + over * Mathf.Sin(a);
            var strike = fore * Mathf.Sin(a) - over * Mathf.Cos(a);
            float size = Mathf.Min(1f, GlobalBasis.Scale.Y * 1.15f);
            return new Transform3D(new Basis(along.Cross(-strike) * size, along * size, -strike * size), HandPosition(1));
        }
        /// <summary>Gait of a ridden horse 0..1.</summary>
        public float RideBounce;
        /// <summary>The saddle one rides in (RigPose.Ride): how far it has moved from where it is on a horse standing level (metres,
        /// the rig's own frame), how it is tipped and leans, the phase of the horse's stride, how much of each gait it is in, and
        /// a jump (in the air, and + up .. - down). Set every frame by the horse (Horses/Horse.Motion.cs); null: a saddle that stays put.</summary>
        public struct SaddleSeat { public Vector3 Move; public float Pitch, Roll, Phase, Walk, Trot, Run, Gallop, Air, Rise; }
        public SaddleSeat? Saddle;
        /// <summary>Sitting: how far the seat runs on in front of the hips (metres, Building/Model/Seating.cs). Short, the
        /// shins hang down past its front edge; deep, the legs lie out along it.</summary>
        public float SitReach = 0.11f;
        /// <summary>Off (far away), it holds still and costs nothing.</summary>
        public bool Animate
        {
            get => animate;
            set { if (animate == value) return; animate = value; if (value) SetProcess(true); }
        }
        bool animate = true;
        /// <summary>Posed whether anybody sees it or not (the player's own: things go by its hands and feet).</summary>
        public bool Always;
        /// <summary>No random blinks or glances (galleries, screenshots).</summary>
        public bool Still;

        /// <summary>Vertices and build time of the last Build (for the gallery / budget checks).</summary>
        public int LastVertexCount { get; private set; }
        public double LastBuildMs { get; private set; }

        Node3D body, head, eyes, eyesOpen, eyesClosed, eyesHappy, armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR, ankleL, ankleR, skirt, back;
        float cycle, time, blinkIn = 2f, blinkT, glanceIn = 3f, glanceYaw, glanceT;
        float gait;          // 0 standing .. 1 walking / running (eased, so steps never snap on or off)
        float plant = 1f;    // 1 while a foot is kept on the floor (standing, walking), 0 in the air / riding / sitting
        float freeY = HipY;  // the hip height the poses ask for, before planting the feet
        float swayX;         // the hips over the foot that carries
        float freeZ;         // and how far behind the origin (a swimmer lying flat is centred over it)
        float lastYaw, turnLean, turnRate, lastSpeed, push;   // (how fast it turns; how hard it speeds up or brakes, eased)
        Vector3 cliffWas; float cliffPh;   // where the rig was last frame, and the climbing cycle that turns
        float flipAng, flipWas;   // the flip's turn (forward: a negative pitch), and what of it is in the body's rotation
        float whirlWas, stretchWas = 1f;   // what of Whirl / Stretch is in the body's rotation / scale
        /// <summary>The height above the hips the figure turns about in a flip (its middle, legs tucked).</summary>
        const float FlipPivot = 0.4f;
        readonly Vector3[] gaitWas = new Vector3[11];
        readonly Random rnd = new();
        float tw, legX;
        Vector2 shoulder;                                                   // (where the arms hang)
        float upperLen = UpperArmLen, foreLen = ForearmLen, sitR = ThighR;  // the arm's two halves, how thick a thigh one sits on
        float armOut;                                                       // arms held off a broad body
        SkirtDrape drape;       // a long skirt, bent by the legs (null: none)
        BoneMesh skirtMesh;
        MeshInstance3D thighL, thighR, shinL, shinR;
        float airT, fellAt, landT = 9f, landing;   // how long in the air and how fast it came down last; since it landed, and how hard
        bool leadLeft, gaitHeld;                    // the leg that goes first over what it jumps; the gait's own change is not followed this frame
        bool unposed = true, stage;                 // out of sight till now, its joints where they were; it stands in a viewport of its own
        internal const float HeadLift = 0.016f;
        /// <summary>How far the hips rise above SeatHeight when riding, to sit on top of the saddle.</summary>
        const float RideLift = 0.15f;
        static readonly bool Profile = OS.GetEnvironment("HW_RIG_PROFILE") == "1";

        public void Build(Appearance a)
        {
            var sw = Stopwatch.StartNew();
            int verts = 0;
            looks++;
            Appearance = a.Clone();
            if (Mermaid) { a = a.Clone(); a.AsMermaid = true; }
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            Array.Clear(gaitWas);
            unposed = true;
            freeY = HipY; freeZ = 0f;
            flipWas = 0f; whirlWas = 0f; stretchWas = 1f;
            (tw, float td) = Torso(a);
            legX = 0.085f * Mathf.Clamp(a.Build, 0.8f, 1.3f);
            shoulder = new Vector2(tw * 0.5f + 0.042f, TorsoH - 0.07f);
            (upperLen, foreLen, sitR, armOut) = (UpperArmLen, ForearmLen, ThighR, 0f);
            // (a dwarf: the same rig, smaller, its joints further apart, the head as large as everybody's)
            bool dwarf = DwarfBody(a);
            float small = dwarf ? DwarfScale : 1f;
            if (dwarf)
            {
                legX = DwarfHipX / small;
                shoulder = new Vector2(DwarfShoulderX(a), DwarfShoulderY) / small;
                (upperLen, foreLen, sitR, armOut) = (DwarfUpper / small, DwarfFore / small, DwarfThighR / small, 0.16f);
            }
            Scale = Vector3.One * Mathf.Clamp(a.Height, 0.85f, 1.15f) * small;
            var outfit = OutfitOf(a);
            var extra = ExtraOf(a);
            var made = baked;
            baked = null;
            // (built already, off the main thread, or here and now)
            MeshBuilder Geo(string part, Action<string> mark = null) => made != null && made.TryGetValue(part, out var g) ? g : BuildPart(part, a, mark);

            MeshInstance3D Mesh(MeshBuilder mb, string name, Node3D parent, bool shadows = true)
            {
                verts += mb.VertexCount;
                if (mb.IsEmpty) return null;
                var mi = mb.ToInstance(name, shadows);
                parent.AddChild(mi);
                return mi;
            }

            // roll, then pitch, then twist about its own length: lying flat to swim, it still rolls about its length
            body = new Node3D { Name = "Body", Position = new Vector3(0, HipY, 0), RotationOrder = EulerOrder.Zxy };
            AddChild(body);
            // HW_RIG_PROFILE=1 prints where the build time goes
            var prof = Profile ? new System.Text.StringBuilder() : null;
            double lastT = 0;
            void Mark(string what)
            {
                if (prof == null) return;
                double t = sw.Elapsed.TotalMilliseconds;
                prof.Append($"{what} {t - lastT:F1} ");
                lastT = t;
            }

            // torso (+ neck, + extras on the torso)
            var tb = Geo("Torso");
            Mark("torso-geo");
            Mesh(tb, "Torso", body);
            Mark("torso-mesh");

            drape = null; skirtMesh = null;
            skirt = new Node3D { Name = "Skirt", Position = new Vector3(0, 0.06f, 0) };
            body.AddChild(skirt);
            if (outfit.BuildSkirt != null && !Mermaid)
            {
                var sb = Sculpt(a, Finish.Cloth);
                using (sb.PushXf(new Vector3(0, -0.06f, 0))) outfit.BuildSkirt(sb, a, tw, td);
                // (it goes with the legs: Model/SkirtDrape.cs)
                float zw = sb.FrontAt(-0.01f), zk = sb.FrontAt(SkirtDrape.Knee), zh = sb.FrontAt(-0.42f);
                drape = new SkirtDrape(zw, zk, zh, -0.425f);
                sb.Skin(p =>
                {
                    Span<float> w = stackalloc float[SkirtDrape.Bones];
                    float t = -p.Y; SkirtDrape.Weigh(p.X, p.Y, p.Z, t < -SkirtDrape.Knee ? Mathf.Lerp(zw, zk, Mathf.Clamp(t / -SkirtDrape.Knee, 0f, 1f)) : Mathf.Lerp(zk, zh, (t + SkirtDrape.Knee) / 0.215f), w);
                    return MeshBuilder.Bones.Of(w);
                });
                verts += sb.VertexCount;
                var rest = new Vector3[SkirtDrape.Bones];
                for (int q = 0; q < SkirtDrape.Panels; q++) { float o = q < 2 ? -1f : 1f; rest[1 + 2 * q] = new(0, 0, o * zw); rest[2 + 2 * q] = new(0, SkirtDrape.Knee, o * zk); }
                skirtMesh = new BoneMesh { Name = "SkirtMesh" }.Setup(sb.ToMesh(), rest, new Aabb(new Vector3(-0.7f, -0.65f, -0.75f), new Vector3(1.4f, 1.1f, 1.5f)));
                skirt.AddChild(skirtMesh);
            }
            back = new Node3D { Name = "Back", Position = new Vector3(0, TorsoH - 0.02f, td * 0.5f) };
            body.AddChild(back);
            if (extra.Bone == Bone.Back)
            {
                Mesh(Geo("Back"), "BackMesh", back);
            }

            // head: pivot at the neck, the head's centre above it
            head = new Node3D { Name = "Head", Position = new Vector3(0, TorsoH, 0), Scale = Vector3.One * Mathf.Clamp(a.HeadSize, 0.85f, 1.2f) / small };
            body.AddChild(head);
            var center = new Vector3(0, HH + HeadLift, 0);
            Mesh(Geo("Head", Mark), "HeadMesh", head);
            Mark("head-mesh");
            eyes = new Node3D { Name = "Eyes", Position = center + new Vector3(0, EyeY, 0) };
            head.AddChild(eyes);
            Node3D EyeSet(string name, bool visible)
            {
                var n = new Node3D { Name = name, Visible = visible };
                eyes.AddChild(n);
                Mesh(Geo("Eyes" + name), name + "Mesh", n, false);
                return n;
            }
            eyesOpen = EyeSet("Open", true);
            eyesClosed = EyeSet("Closed", false);
            eyesHappy = EyeSet("Happy", false);
            Mark("eyes");

            // arms
            (armL, elbowL) = MakeArm(-1, p => Geo(p), Mesh);
            (armR, elbowR) = MakeArm(1, p => Geo(p), Mesh);
            Mark("arms");
            // legs (a mermaid's are joints alone: the tail is in their place)
            (legL, kneeL, ankleL) = MakeLeg(-1, p => Geo(p), Mesh);
            (legR, kneeR, ankleR) = MakeLeg(1, p => Geo(p), Mesh);
            if (Mermaid) BuildMermaid(a, td, Mesh);
            else tail = null;
            Mark("legs");
            if (prof != null) GD.Print("[rig] " + prof);

            LastVertexCount = verts;
            LastBuildMs = sw.Elapsed.TotalMilliseconds;
        }

        (Node3D Shoulder, Node3D Elbow) MakeArm(int side, Func<string, MeshBuilder> geo, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            var n = new Node3D { Name = side < 0 ? "ArmL" : "ArmR", Position = new Vector3(side * shoulder.X, shoulder.Y, 0) };
            body.AddChild(n);
            mesh(geo(Sided("UpperArm", side)), "UpperArm", n, true);
            var e = new Node3D { Name = "Elbow", Position = new Vector3(0, -upperLen, 0) };
            n.AddChild(e);
            mesh(geo(Sided("Forearm", side)), "Forearm", e, true);
            return (n, e);
        }

        /// <summary>A leg in three parts: hip (thigh), knee (shin), ankle (foot), so steps lift the feet.</summary>
        (Node3D Hip, Node3D Knee, Node3D Ankle) MakeLeg(int side, Func<string, MeshBuilder> geo, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            var hip = new Node3D { Name = side < 0 ? "LegL" : "LegR", Position = new Vector3(side * legX, 0.02f, 0) };
            body.AddChild(hip);
            var knee = new Node3D { Name = "Knee", Position = new Vector3(0, -ThighLen, 0) };
            hip.AddChild(knee);
            var ankle = new Node3D { Name = "Ankle", Position = new Vector3(0, -ShinLen, 0) };
            knee.AddChild(ankle);
            if (Mermaid) return (hip, knee, ankle);
            var th = mesh(geo(Sided("Thigh", side)), "Thigh", hip, true);
            if (side < 0) thighL = th; else thighR = th;
            var sh = mesh(geo(Sided("Shin", side)), "Shin", knee, true);
            if (side < 0) shinL = sh; else shinR = sh;
            mesh(geo(Sided("Foot", side)), "Foot", ankle, true);
            return (hip, knee, ankle);
        }

        /// <summary>The point riders and carried things attach to (the hips), local to the rig.</summary>
        public float SeatHeight => HipY * Scale.Y;

        /// <summary>Some rig's heel struck the floor while walking or running: the rig and the foot (-1 left, 1 right;
        /// FootPosition says where it is).</summary>
        public static event Action<CharacterRig, int> Stepped;

        /// <summary>Sitting, how far the rig's origin is below the seat it sits on: the undersides of the thighs rest on it
        /// (sunk in a centimetre, as into a cushion).</summary>
        public float SitDrop => (HipY + 0.02f - sitR + 0.01f) * Scale.Y;

        public override void _Process(double delta)
        {
            if (!animate) { SetProcess(false); return; }
            if (body == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;

            // ---- in the water: the swim strokes blend in over the land pose; wading deep (knee to chest) lifts the arms
            // out of the water and the knees higher
            float line = float.IsNaN(WaterLine) ? 0f : WaterLine / Mathf.Max(Scale.Y, 0.01f);
            swimW = Mermaid ? 1f : Mathf.MoveToward(swimW, Swimming ? 1f : 0f, dt * 2.4f);
            wadeW = Mathf.MoveToward(wadeW, Mermaid || Swimming || float.IsNaN(WaterLine) ? 0f : Smooth((line - 0.3f) / 0.4f), dt * 3f);
            climbW = Mathf.MoveToward(climbW, Climb > 0f ? 1f : 0f, dt * 8f);
            if (Climb > 0f) lastClimb = Climb;
            if (swimW <= 0f) { SwimStyle = -1; SwimSurge = 1f; swimMove = 0f; }

            // ---- the gait: the feet's steps from the speed (Model/Stride.cs), the legs bent to reach them
            bool canWalk = Grounded && !Mermaid && Pose != RigPose.Ride && Pose != RigPose.Sit && Pose != RigPose.Guitar && Pose != RigPose.Sleep && Pose != RigPose.Ladder && Pose != RigPose.Cliff && Pose != RigPose.Glide && Pose != RigPose.Row && Pose != RigPose.Trance && Pose != RigPose.Dance && Pose != RigPose.Sled && Pose != RigPose.SledFlat && !Swimming && Climb <= 0f;
            // on rock, the way travelled turns the climb's cycle
            var here = GlobalPosition;
            float went = here.DistanceTo(cliffWas);
            cliffWas = here;
            if (Pose == RigPose.Cliff && went < 0.8f) cliffPh += went / (0.95f * Mathf.Max(Scale.Y, 0.01f)) * Mathf.Tau;
            // (from how fast the rig's facing changes: it leans into turns, and turning on the spot it steps)
            float yaw = Rotation.Y;
            float yawRate = Mathf.Wrap(yaw - lastYaw, -Mathf.Pi, Mathf.Pi) / Math.Max(dt, 1e-4f);
            lastYaw = yaw;
            turnRate = Mathf.Lerp(turnRate, Mathf.Clamp(yawRate, -9f, 9f), 1f - Mathf.Exp(-dt * 10f));
            float size = Mathf.Max(Scale.Y, 0.01f), pace = canWalk ? Mathf.Max(Speed, 0f) / size : 0f;
            float want = canWalk ? Mathf.Max(Mathf.Clamp(Speed / 0.5f, 0f, 1f), 0.75f * Smooth((Mathf.Abs(turnRate) - 1f) / 2f)) : 0f;
            gait = Mathf.MoveToward(gait, want, dt * (want > gait ? 7f : 5f));
            push = Mathf.Lerp(push, Mathf.Clamp((pace - lastSpeed) / Math.Max(dt, 1e-3f), -12f, 12f), 1f - Mathf.Exp(-dt * 9f));
            lastSpeed = pace;
            var st = new Stride(pace, gait, wadeW * gait, drape != null ? 1f : 0f);
            // off the ground: the leg that swings goes first; back on it, it is that one that lands and the stride goes on from there,
            // the knees taking the weight of it
            gaitHeld = false;
            if (!Grounded && Pose == RigPose.Normal && !Swimming && !Mermaid)
            {
                if (airT <= 0f) leadLeft = cycle >= 0.5f;
                airT += dt; fellAt = VerticalSpeed; gaitHeld = true;
            }
            else if (airT > 0f)
            {
                if (airT > 0.14f && canWalk)
                {
                    landT = 0f; landing = Mathf.Clamp(-fellAt / 9f, 0.25f, 1.1f) * (Speed > 1f ? 0.65f : 1f);
                    if (Speed > 1f) { cycle = leadLeft ? 0f : 0.5f; gait = want; st = new Stride(pace, gait, wadeW * gait, drape != null ? 1f : 0f); gaitHeld = true; }
                }
                airT = 0f;
            }
            landT += dt;
            float land = landing * Smooth(landT / 0.06f) * (1f - Smooth((landT - 0.06f) / 0.26f));
            float cycleWas = cycle;
            if (gait > 0.001f) cycle = (cycle + dt * st.Cadence) % 1f;
            else cycle = 0.13f;   // (setting off with the right foot)
            // a heel strikes the floor: the left at the turn of the cycle, the right half way (told below, once the feet are there)
            int heel = !canWalk || gait <= 0.5f ? 0 : cycle < cycleWas ? -1 : cycleWas < 0.5f && cycle >= 0.5f ? 1 : 0;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(turnRate * 0.035f * gait * Mathf.Clamp(Speed / 4f, 0f, 1.5f), -0.24f, 0.24f), 1f - Mathf.Exp(-dt * 8f));
            // (the wing banks into a turn, and back level after it: Paragliding/Model/Glider.cs)
            GlideBank = Mathf.Lerp(GlideBank, Pose == RigPose.Glide ? Hearthwick.Paragliding.Model.Glider.Bank(yawRate, Speed) : 0f, 1f - Mathf.Exp(-dt * 3f));

            // (on a sled they lean into the bend)
            sledLean = Mathf.Lerp(sledLean, Pose is RigPose.Sled or RigPose.SledFlat ? Mathf.Clamp(yawRate * 0.26f, -0.42f, 0.42f) : 0f, 1f - Mathf.Exp(-dt * 7f));

            // ---- how it stands, if anybody can see it (or its foot is about to leave a print)
            if (!Watched(here, size) && (heel == 0 || Stepped == null || Hearthwick.World.Sight.Blind)) { unposed = true; return; }
            // smoothing for pose changes (jump, ride, wave), but come into sight it stands at once as it should by now;
            // the gait itself is followed exactly (see Drive)
            float ease = unposed ? 1f : dt, k = 1f - Mathf.Exp(-ease * 22f);
            unposed = false;
            var footL = st.At(cycle);
            var footR = st.At(cycle + 0.5f);
            float run1 = st.Run * gait, run = run1 + 0.25f * st.Sprint * gait, walk = (1f - st.Run) * gait * Mathf.Clamp(pace, 0f, 1f);
            float tau = Mathf.Tau * cycle, over = Mathf.Cos(tau - Mathf.Pi * st.Duty), beat = Mathf.Cos(2f * tau - Mathf.Tau * st.Duty);   // +1 over the left foot, -1 over the right; +1 over either

            // leaning into the run and into a turn, forward as it speeds up, back as it brakes
            float bodyPitch = (-0.03f - 0.08f * st.Run - 0.1f * st.Sprint) * gait - Mathf.Clamp(push * 0.016f, -0.13f, 0.13f) * gait + 0.02f * run1 * beat - 0.24f * land;
            // the weight goes over the foot that carries, hips and shoulders twist against it
            float rock = (0.055f * walk + 0.022f * run1) * over, bodyX = -(0.016f * walk + 0.008f * run1) * over;
            float bodyRoll = rock + turnLean;
            float bodyYaw = (0.13f * walk + (0.16f + 0.05f * st.Sprint) * run1) * Mathf.Cos(tau);
            float hip = st.Hips(cycle, footL, footR) - 0.1f * land;
            var (lL, kL, fL) = LegIk(-1, footL, hip, bodyPitch, bodyYaw, bodyRoll);
            var (lR, kR, fR) = LegIk(1, footR, hip, bodyPitch, bodyYaw, bodyRoll);
            // breathing while standing only ever dips, so the soles stay on the floor
            float idle = (1f - gait) * (Mathf.Sin(time * 2.2f) - 1f) * 0.002f;
            float bodyY = hip - 0.02f + idle, rideY = bodyY;
            // the arms swing against the legs, bent and pumping at a run
            float armAmp = (Mathf.Lerp(0.44f, 0.78f, st.Run) + 0.15f * st.Sprint) * gait * Mathf.Clamp(pace / 0.9f, 0.15f, 1f) * (1f - 0.5f * wadeW);
            float armSwing = Mathf.Cos(tau + 0.3f + 0.35f * st.Run), aL = -armAmp * armSwing - 0.08f * run1, aR = armAmp * armSwing - 0.08f * run1;
            float aLz = -armOut - 0.1f - 0.1f * run1 + 0.16f * run1 * Mathf.Max(0f, aL) - 0.5f * land, aRz = armOut + 0.1f + 0.1f * run1 - 0.16f * run1 * Mathf.Max(0f, aR) + 0.5f * land;
            float lLz = -bodyX / 0.3f - rock, lRz = lLz;     // (the legs stay upright under the swaying hips)
            float kLz = 0f, kRz = 0f, fLz = 0f, fRz = 0f;   // knees and ankles bend sideways only when straddling a horse
            if (drape != null) { lLz += 0.09f * gait; lRz -= 0.09f * gait; }     // (under a long skirt they go closer together)
            // wading deep: the arms come up out of the water, forward and out
            aL += 0.35f * wadeW; aR += 0.35f * wadeW; aLz -= 0.5f * wadeW; aRz += 0.5f * wadeW;
            // elbows: relaxed at rest, bent more when running and on the forward armSwing
            // (the forearm comes after the upper arm)
            float eBase = 0.16f + 0.1f * gait + 1.05f * run1 + 0.6f * wadeW, late = Mathf.Cos(tau - 0.25f + 0.35f * st.Run), bendE = (0.3f - 0.05f * st.Run) * gait;
            float eL = eBase + bendE * Mathf.Max(0f, -late), eR = eBase + bendE * Mathf.Max(0f, late), eLz = 0f, eRz = 0f;
            float aLy = 0f, aRy = 0f, bodyZ = 0f;           // arms turned in or out (sculling), hips behind the origin
            // the gait alone, before the poses below override it (Drive follows it without smoothing)
            var gLegL = new Vector3(lL, 0, lLz); var gLegR = new Vector3(lR, 0, lRz);
            var gKneeL = new Vector3(kL, 0, 0); var gKneeR = new Vector3(kR, 0, 0);
            var gAnkleL = new Vector3(fL, 0, 0); var gAnkleR = new Vector3(fR, 0, 0);
            var gArmL = new Vector3(aL, 0, aLz); var gArmR = new Vector3(aR, 0, aRz);
            var gElbowL = new Vector3(eL, 0, 0); var gElbowR = new Vector3(eR, 0, 0);
            var gBody = new Vector3(bodyPitch, bodyYaw, bodyRoll);
            float headPitch = -bodyPitch * 0.7f + 0.025f * run1 * Mathf.Cos(2f * tau - Mathf.Tau * st.Duty - 0.9f), headYaw = -bodyYaw * 0.85f, headRoll = -rock * 0.7f;
            // long skirts swish against the stride and trail a little at speed; capes stream back
            float skX = -0.04f * run1 + 0.05f * run1 * beat, skZ = -bodyRoll * 0.6f + 0.05f * walk * Mathf.Sin(tau), skSY = 1f, skSXZ = 1f, skSX = 1f;
            float capeX = -0.06f - 0.25f * gait - 0.35f * run1 - (0.03f * gait + 0.05f * run1) * beat;
            bool happy = false, asleep = false;

            if (!Grounded && Pose == RigPose.Normal)
            {
                // off the push of one leg, the other knee driving up and the arms against them (from a stand both knees and both
                // arms go up); tucked at the top; coming down the legs reach for the ground and the arms spread
                float up = Mathf.Clamp(VerticalSpeed / 5.5f, -1f, 1f), rise = up > 0f ? up * up : 0f, fall = up < 0f ? up * up : 0f, top = 1f - up * up;
                float fast = Mathf.Clamp((Speed / size - 0.6f) / 2.4f, 0f, 1f), into = Smooth(airT / 0.09f);
                (float Thigh, float Knee, float Level) Leg(bool lead)
                {
                    float t = Mathf.Lerp(0.3f * rise + 1.45f * top + 0.45f * fall, lead ? 1.55f * rise + 1.5f * top + 0.75f * fall : -0.75f * rise + 0.1f * top + 0.05f * fall, fast);
                    float n = Mathf.Lerp(0.5f * rise + 2.1f * top + 0.65f * fall, lead ? 1.55f * rise + 1.6f * top + 0.55f * fall : 0.35f * rise + 1.75f * top + 0.7f * fall, fast);
                    return (t, -n, Mathf.Lerp(lead ? 0.6f : 0.15f, 0.9f, 1f - rise));
                }
                (float Arm, float Out, float Elbow) Arm(bool lead)
                {
                    float a = Mathf.Lerp(2.3f * rise + 1.0f * top + 0.3f * fall, lead ? 1.7f * rise + 0.8f * top + 0.3f * fall : -1.0f * rise - 0.4f * top + 0.05f * fall, fast);
                    return (a, 0.35f * rise + 0.9f * top + 1.45f * fall, Mathf.Lerp(0.3f, 0.95f, rise * fast) + 0.15f * top);
                }
                var (tL, nL, vL) = Leg(leadLeft); var (tR, nR, vR) = Leg(!leadLeft); var (sL, oL, bL) = Arm(!leadLeft); var (sR, oR, bR) = Arm(leadLeft);
                // (a long way down: arms and legs go looking for something to hold on to)
                float flail = Smooth((airT - 0.9f) / 0.6f) * fall, fl = Mathf.Sin(time * 11f) * flail;
                lL = Mathf.Lerp(lL, tL + 0.35f * fl, into); lR = Mathf.Lerp(lR, tR - 0.35f * fl, into); kL = Mathf.Lerp(kL, nL - 0.3f * flail, into); kR = Mathf.Lerp(kR, nR - 0.3f * flail, into);
                fL = Mathf.Lerp(fL, -(tL + nL) * vL, into); fR = Mathf.Lerp(fR, -(tR + nR) * vR, into);
                aL = Mathf.Lerp(aL, sL + 0.6f * fl, into); aR = Mathf.Lerp(aR, sR - 0.6f * fl, into); aLz = Mathf.Lerp(aLz, -oL, into); aRz = Mathf.Lerp(aRz, oR, into); eL = Mathf.Lerp(eL, bL, into); eR = Mathf.Lerp(eR, bR, into);
                bodyPitch = -0.14f * rise - 0.16f * top - 0.04f * fall - 0.06f * fast; bodyRoll = 0f; bodyYaw = (leadLeft ? -0.2f : 0.2f) * fast * rise;
                headPitch = -bodyPitch * 0.6f + 0.1f * rise - 0.14f * fall; headYaw = -bodyYaw;
                bodyY = HipY;
                skSY = 1f - 0.14f * fall; skSX = skSXZ = 1f + 0.16f * fall; skX = 0.12f * top;
                capeX = -0.35f + up * 0.25f;
                if (Flip > 0f)
                {
                    // tucked for the flip: knees to the chest, hands on the shins, chin down; opening out again to land
                    float tuck = Smooth(Mathf.Min(Flip / 0.18f, (1f - Flip) / 0.28f));
                    aL = Mathf.Lerp(aL, 0.75f, tuck); aR = Mathf.Lerp(aR, 0.75f, tuck);
                    aLz = Mathf.Lerp(aLz, -0.15f, tuck); aRz = Mathf.Lerp(aRz, 0.15f, tuck);
                    eL = Mathf.Lerp(eL, 0.5f, tuck); eR = eL;
                    lL = Mathf.Lerp(lL, 1.75f, tuck); lR = Mathf.Lerp(lR, 1.75f, tuck);
                    kL = Mathf.Lerp(kL, -2.0f, tuck); kR = Mathf.Lerp(kR, -2.0f, tuck);
                    fL = -(lL + kL) * 0.85f; fR = -(lR + kR) * 0.85f;
                    bodyPitch = Mathf.Lerp(bodyPitch, -0.3f, tuck);
                    headPitch = Mathf.Lerp(headPitch, -0.3f, tuck);
                    capeX = Mathf.Lerp(capeX, -0.5f, tuck);
                }
                if (drape != null)
                {
                    // (a long skirt holds the legs together: knees come only half as high in it, heels hardly out behind)
                    lL *= 0.55f; lR *= 0.55f; kL *= 0.5f; kR *= 0.5f; fL *= 0.5f; fR *= 0.5f;
                }
            }

            // swimming and climbing out of the water lay their own pose over all of that
            if (swimW > 0f || climbW > 0f)
            {
                var f = new Frame
                {
                    LegL = new(lL, 0, lLz), LegR = new(lR, 0, lRz), KneeL = new(kL, 0, kLz), KneeR = new(kR, 0, kRz),
                    AnkleL = new(fL, 0, fLz), AnkleR = new(fR, 0, fRz), ArmL = new(aL, aLy, aLz), ArmR = new(aR, aRy, aRz),
                    ElbowL = new(eL, 0, eLz), ElbowR = new(eR, 0, eRz), Body = new(bodyPitch, bodyYaw, bodyRoll), Head = new(headPitch, headYaw, 0),
                    HipY = bodyY, HipZ = bodyZ, Cape = capeX,
                };
                if (swimW > 0f) f = Frame.Mix(f, Mermaid ? MerFrame(dt, line, yawRate) : SwimFrame(dt, line, yawRate), Smooth(swimW));
                if (climbW > 0f) f = Frame.Mix(f, ClimbFrame(lastClimb), Smooth(climbW));
                (lL, lLz, lR, lRz) = (f.LegL.X, f.LegL.Z, f.LegR.X, f.LegR.Z);
                (kL, kLz, kR, kRz) = (f.KneeL.X, f.KneeL.Z, f.KneeR.X, f.KneeR.Z);
                (fL, fLz, fR, fRz) = (f.AnkleL.X, f.AnkleL.Z, f.AnkleR.X, f.AnkleR.Z);
                (aL, aLy, aLz, aR, aRy, aRz) = (f.ArmL.X, f.ArmL.Y, f.ArmL.Z, f.ArmR.X, f.ArmR.Y, f.ArmR.Z);
                (eL, eLz, eR, eRz) = (f.ElbowL.X, f.ElbowL.Z, f.ElbowR.X, f.ElbowR.Z);
                (bodyPitch, bodyYaw, bodyRoll) = (f.Body.X, f.Body.Y, f.Body.Z);
                (headPitch, headYaw) = (f.Head.X, f.Head.Y);
                (bodyY, bodyZ, capeX) = (f.HipY, f.HipZ, f.Cape);
                // a long skirt floats out round the legs in the water
                float sk = Smooth(swimW);
                skX *= 1f - sk; skZ *= 1f - sk;
                skSY = Mathf.Lerp(skSY, 0.85f, sk); skSX = Mathf.Lerp(skSX, 1.15f, sk); skSXZ = Mathf.Lerp(skSXZ, 1.15f, sk);
            }

            switch (Pose)
            {
                case RigPose.Dance:
                {
                    // (all of it is the dance's: Moonlight/Model/LilyNight.cs)
                    static Vector3 V(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
                    ref readonly var d = ref Dance;
                    (aL, aLy, aLz) = V(d.ArmL); (aR, aRy, aRz) = V(d.ArmR); eL = d.ElbowL; eR = d.ElbowR; eLz = eRz = 0f;
                    lL = d.LegL.X; lLz = d.LegL.Z; lR = d.LegR.X; lRz = d.LegR.Z; kL = d.KneeL; kR = d.KneeR; kLz = kRz = 0f; fL = d.AnkleL; fR = d.AnkleR; fLz = fRz = 0f;
                    (bodyPitch, bodyYaw, bodyRoll) = V(d.Body); (headPitch, headYaw, headRoll) = V(d.Head);
                    bodyY = HipY + d.Lift;
                    happy = d.Happy;
                    break;
                }
                case RigPose.Ride:
                {
                    // astride the saddle: sitting on top of it (the horse's seat height is its back), thighs out over the
                    // horse's round back, shins hanging down its sides, feet in the stirrups; the hips go where the saddle goes.
                    // At a walk the hips swing along, at a trot one rises and sits to it, at a canter one sits deep and rocks, at a
                    // gallop one stands in the stirrups, bent low over the neck, the hands going with its nod
                    var sd = Saddle ?? default;
                    float ph = Mathf.Tau * sd.Phase, post = sd.Trot * Mathf.Max(0f, Mathf.Sin(ph - 0.6f)), up = 0.07f * post + 0.03f * sd.Run + 0.055f * sd.Gallop + 0.05f * sd.Air, rise = Mathf.Min(1f, up / 0.1f);
                    lL = 0.5f - 0.24f * rise; lR = lL; lLz = -1.08f + 0.14f * rise; lRz = -lLz; kL = -0.45f + 0.12f * rise; kR = kL; kLz = 0.68f; kRz = -0.68f; fLz = 0.4f; fRz = -0.4f;
                    fL = -(lL + kL) * 0.85f; fR = -(lR + kR) * 0.85f;
                    bodyRoll = 0.035f * sd.Walk * Mathf.Sin(ph) + 0.8f * sd.Roll; bodyYaw = 0.05f * sd.Walk * Mathf.Cos(ph); headYaw = -bodyYaw;
                    bodyPitch = -0.05f - 0.07f * sd.Trot - 0.09f * post - 0.12f * sd.Run - 0.34f * sd.Gallop + 0.4f * sd.Pitch - 0.34f * sd.Air * Mathf.Max(0f, 0.4f + sd.Rise);
                    // holding the reins: upper arms forward, forearms bent so the hands meet over the horse's neck
                    float give = sd.Run * 0.2f * Mathf.Cos(ph - 0.6f * Mathf.Tau) + sd.Walk * 0.05f * Mathf.Cos(2f * ph - 0.96f * Mathf.Tau) + 0.35f * sd.Air + 0.12f * sd.Gallop;
                    aL = 0.55f - bodyPitch * 0.5f + give; aR = aL; aLz = 0.08f; aRz = -0.08f;
                    eL = 0.85f - 0.8f * give; eR = eL; eLz = 0.25f; eRz = -0.25f;
                    headPitch = -bodyPitch * 0.75f;
                    bodyY = HipY + RideLift + up;
                    skSY = 0.42f; skSX = 1.6f; skSXZ = 1.2f; skX = 0f; skZ = 0f;
                    capeX = -0.15f - 0.45f * RideBounce - 0.09f * sd.Run * Mathf.Cos(ph) - 0.05f * post;
                    break;
                }
                case RigPose.Sit:
                case RigPose.Guitar:
                case RigPose.Row:
                {
                    // thighs level on the seat; past its front edge the shins hang down a little forward of the knee, the
                    // feet flat. The nearer the edge comes to the knee the further forward the shins swing to clear it, and
                    // a seat that runs on past the knees (a deep chair) has the legs out along it, toes up
                    float reach = SitReach / Mathf.Max(Scale.Y, 0.01f);
                    float lo = Smooth((reach - (ThighLen - KneeR * 0.85f)) / 0.06f);
                    lL = 1.52f; lR = 1.52f;
                    kL = Mathf.Lerp(-1.3f, -0.1f, lo); kR = kL;
                    fL = Mathf.Lerp(-(lL + kL) * 0.9f, 0.15f, lo); fR = fL;
                    // hands in the lap (on the thighs)
                    aL = 0.12f; aR = 0.12f; aLz = 0.08f; aRz = -0.08f; eL = 0.55f; eR = 0.55f; eLz = 0f; eRz = 0f;
                    bodyPitch = 0.04f; bodyRoll = 0f; bodyYaw = 0f; headPitch = -0.04f;
                    bodyY = HipY; bodyZ = 0f;
                    // the skirt drapes forward over the lap
                    skSY = 0.6f; skSXZ = 1.25f; skSX = 1.25f; skX = 0.45f; skZ = 0f;
                    capeX = 0f;
                    if (Pose == RigPose.Guitar)
                    {
                        // a guitar on the lap (CharacterRig.Guitar.cs): the hands on its neck and its strings, swaying a
                        // little with the tune, looking down at it, now and then eyes shut
                        (aL, aLy, aLz, eL) = GuitarArm(-1, dt);
                        (aR, aRy, aRz, eR) = GuitarArm(1, dt);
                        eLz = 0f; eRz = 0f;
                        bodyRoll = 0.035f * Mathf.Sin(time * 1.25f); bodyPitch = 0.07f + 0.015f * Mathf.Sin(time * 2.5f);
                        headPitch = -0.3f + 0.04f * Mathf.Sin(time * 2.5f); headYaw = 0.16f + 0.1f * Mathf.Sin(time * 0.37f);
                        happy = Mathf.Sin(time * 0.31f) > 0.55f;
                    }
                    if (Pose == RigPose.Row)
                    {
                        // rowing (Boats/Boat.cs): the feet on the boards, leaning in to the catch and back at the finish
                        // (RowLean), the hands on the oars' handles wherever the stroke has them (RowGrip)
                        kL = -1.55f; kR = kL; fL = -(lL + kL) * 0.9f; fR = fL;
                        bodyPitch = RowLean; headPitch = -RowLean * 0.7f - 0.05f;
                        skSY = 0.6f; skX = 0.3f;
                        if (RowGripL is Vector3 gl && RowGripR is Vector3 gr)
                        {
                            var toBody = body.Transform.AffineInverse();
                            (aL, aLy, aLz, eL) = ReachArm(-1, toBody * gl, new Vector4(1.1f, 0.25f, -0.25f, 0.7f));
                            (aR, aRy, aRz, eR) = ReachArm(1, toBody * gr, new Vector4(1.1f, -0.25f, 0.25f, 0.7f));
                            eLz = 0f; eRz = 0f;
                        }
                    }
                    break;
                }
                case RigPose.Wave:
                    aRz = 2.45f + Mathf.Sin(time * 11f) * 0.12f; aR = 0.15f;
                    eR = 0.1f; eRz = 0.45f + Mathf.Sin(time * 11f) * 0.4f;
                    headPitch = -0.1f;
                    happy = true;
                    break;
                case RigPose.Cheer:
                    aRz = 2.6f; aLz = -2.6f; aR = 0.1f; aL = 0.1f;
                    eR = 0.1f; eL = 0.1f; eRz = 0.3f + Mathf.Abs(Mathf.Sin(time * 8f)) * 0.3f; eLz = -eRz;
                    bodyY = (swimW > 0f ? bodyY : HipY) + Mathf.Abs(Mathf.Sin(time * 8f)) * 0.08f;
                    happy = true;
                    break;
                case RigPose.Sleep:
                    // lying on the back (whoever sleeps tips the whole rig over, Villagers/Resident.cs): legs out straight,
                    // arms by the sides, the chest rising and falling slowly, eyes shut
                    lL = 0.04f; lR = 0.04f; kL = -0.08f; kR = -0.08f; fL = 0f; fR = 0f; lLz = -0.04f; lRz = 0.04f;
                    aL = 0.08f; aR = 0.08f; aLz = -0.16f; aRz = 0.16f; eL = 0.3f; eR = 0.3f; aLy = 0f; aRy = 0f;
                    bodyPitch = -0.02f * (1f + Mathf.Sin(time * 1.6f)); bodyYaw = 0f; bodyRoll = 0f;
                    headPitch = -0.12f; headYaw = 0.25f * Mathf.Sin(time * 0.05f);
                    bodyY = HipY; bodyZ = 0f;
                    skX = 0f; skZ = 0f; capeX = 0f;
                    asleep = true;
                    break;
                case RigPose.Trance:
                {
                    // in a trance (Hopping/: the player is away in an animal): standing still, the arms floating a little
                    // out and forward with the palms up, the head tipped back, eyes shut, swaying slowly as if dreaming
                    float sway = Mathf.Sin(time * 0.8f), breath = Mathf.Sin(time * 1.3f);
                    lL = 0.02f; lR = 0.02f; lLz = -0.06f; lRz = 0.06f; kL = -0.06f; kR = -0.06f; fL = 0.04f; fR = 0.04f;
                    aL = 0.42f + 0.05f * breath; aR = 0.42f + 0.05f * breath; aLy = 0f; aRy = 0f;
                    aLz = -0.5f - 0.04f * sway; aRz = 0.5f - 0.04f * sway;
                    eL = 0.45f; eR = 0.45f; eLz = 0f; eRz = 0f;
                    bodyPitch = 0.05f + 0.015f * breath; bodyYaw = 0f; bodyRoll = 0.045f * sway;
                    headPitch = 0.26f + 0.04f * breath; headYaw = 0.12f * Mathf.Sin(time * 0.45f);
                    bodyY = HipY + 0.008f * breath; bodyZ = 0f;
                    skX = 0f; skZ = 0f; capeX = -0.04f * sway;
                    asleep = true;
                    break;
                }
                case RigPose.Touch:
                {
                    // a hand laid on a rune stone (Runestones/RuneStonesFeature.cs): close up to it, leaning in a little, the
                    // right palm flat on the stone (TouchAt), the left hand loose by the side, looking up at the rune as it wakes
                    float breath = Mathf.Sin(time * 1.4f);
                    lL = 0.05f; lR = -0.03f; lLz = -0.05f; lRz = 0.05f; kL = -0.09f; kR = -0.04f; fL = 0.04f; fR = 0.07f;
                    aL = 0.12f + 0.02f * breath; aLy = 0f; aLz = -0.2f; eL = 0.4f; eLz = 0f;
                    bodyPitch = -0.07f; bodyYaw = 0.1f; bodyRoll = 0.02f;
                    headPitch = 0.3f + 0.03f * breath; headYaw = -0.1f;
                    bodyY = HipY; bodyZ = 0f;
                    if (TouchAt is Vector3 at) (aR, aRy, aRz, eR) = ReachArm(1, body.Transform.AffineInverse() * at, new Vector4(1.35f, -0.2f, 0.2f, 0.35f));
                    else { aR = 1.45f; aRy = 0f; aRz = 0.1f; eR = 0.25f; }
                    eRz = 0f;
                    skX = 0f; skZ = 0f; capeX = -0.05f;
                    happy = TouchGlad;
                    break;
                }
                case RigPose.Ladder:
                {
                    // on a ladder (World/Ladders.cs): hand over hand, a hand and the other foot reaching up together; the
                    // height drives it, so it stops when the climber does and looks the same on every screen
                    float ph = GlobalPosition.Y / (0.6f * Mathf.Max(Scale.Y, 0.01f)) * Mathf.Tau, cs = Mathf.Sin(ph);
                    aL = 1.85f + 0.32f * cs; aR = 1.85f - 0.32f * cs; aLz = -0.1f; aRz = 0.1f; aLy = 0f; aRy = 0f;
                    eL = 0.28f - 0.2f * cs; eR = 0.28f + 0.2f * cs; eLz = 0f; eRz = 0f;
                    lL = 0.6f - 0.42f * cs; lR = 0.6f + 0.42f * cs; lLz = 0f; lRz = 0f;
                    kL = -(0.8f - 0.55f * cs); kR = -(0.8f + 0.55f * cs);
                    fL = -(lL + kL) * 0.85f; fR = -(lR + kR) * 0.85f;
                    bodyPitch = -0.1f; bodyYaw = 0f; bodyRoll = 0.03f * cs;
                    headPitch = -0.22f; headYaw = 0f;
                    bodyY = HipY; bodyZ = 0f;
                    skX = 0f; skZ = 0f; capeX = -0.08f;
                    break;
                }
                case RigPose.Cliff:
                {
                    // on rock (Player/PlayerCharacter.Cliff.cs; whoever climbs tips the whole rig in against it): spread
                    // against the rock, knees out, a hand and the other foot reaching on together. The way travelled
                    // drives it, so it stops when the climber does and looks the same on every screen
                    float cs = Mathf.Sin(cliffPh), cc = Mathf.Cos(cliffPh), hang = Mathf.Sin(time * 1.9f);
                    aL = 2.3f + 0.42f * cs; aR = 2.3f - 0.42f * cs; aLz = -0.5f + 0.1f * cs; aRz = 0.5f + 0.1f * cs; aLy = 0f; aRy = 0f;
                    eL = 0.75f - 0.4f * cs; eR = 0.75f + 0.4f * cs; eLz = 0f; eRz = 0f;
                    lL = 1.0f - 0.38f * cs; lR = 1.0f + 0.38f * cs; lLz = -0.62f; lRz = 0.62f;
                    kL = -(1.4f - 0.5f * cs); kR = -(1.4f + 0.5f * cs);
                    fL = -(lL + kL) * 0.6f; fR = -(lR + kR) * 0.6f;
                    bodyPitch = 0.02f * hang; bodyYaw = 0.07f * cs; bodyRoll = 0.05f * cc;
                    headPitch = 0.32f; headYaw = -0.1f * cs;
                    bodyY = HipY - 0.05f; bodyZ = 0f;
                    skX = 0f; skZ = 0f; capeX = -0.04f;
                    break;
                }
                case RigPose.Glide:
                {
                    // hanging in the glider's straps (Paragliding/), both hands on its bar in front, the legs hanging and
                    // swinging a little. On the brakes (slow) the pilot sits back with the legs forward; fast, they lean
                    // in over the bar and the legs trail; in a turn they swing over to the inside
                    float g = Hearthwick.Paragliding.Model.Glider.Trim, brake = Smooth((g - Speed) / (g - Hearthwick.Paragliding.Model.Glider.Slow));
                    float bar = Smooth((Speed - g) / (Hearthwick.Paragliding.Model.Glider.Fast - g));
                    float swing = Mathf.Sin(time * 1.7f), kick = Mathf.Sin(time * 2.3f + 1f);
                    lL = 0.18f + 0.4f * brake - 0.4f * bar + 0.07f * swing; lR = 0.18f + 0.4f * brake - 0.4f * bar - 0.07f * swing; lLz = -0.06f; lRz = 0.06f;
                    kL = -0.3f - 0.25f * brake + 0.06f * kick; kR = -0.3f - 0.25f * brake - 0.06f * kick; kLz = 0f; kRz = 0f;
                    fL = 0.35f; fR = 0.35f; fLz = 0f; fRz = 0f;
                    // the hands on the bar (Paragliding/GliderMeshes.cs: BarX, BarY, BarZ from the chest)
                    aL = 1.3f + 0.15f * bar; aR = aL; aLy = 0f; aRy = 0f; aLz = -0.45f; aRz = 0.45f;
                    eL = 0.2f + 0.25f * bar; eR = eL; eLz = 0.15f; eRz = -0.15f;
                    bodyPitch = 0.08f * brake - 0.22f * bar; bodyYaw = 0f; bodyRoll = GlideBank * 0.5f;
                    headPitch = 0.05f - bodyPitch * 0.6f; headYaw = GlideBank * 0.7f;
                    bodyY = HipY; bodyZ = 0f;
                    skX = -0.1f - 0.2f * bar; skZ = 0f;
                    capeX = -0.45f - 0.3f * bar;
                    happy = true;
                    break;
                }
                case RigPose.Sled:
                case RigPose.SledFlat:
                {
                    // on a sled (Sledding/SledMeshes.cs), which tips with the snow under it: sat up, the feet against the bar between its curled
                    // runners and both hands at its rope, or lying back along it, the head up to see where it goes; leaning into every bend, the
                    // inner heel out over the snow
                    float flat = Pose == RigPose.SledFlat ? 1f : 0f, lean = sledLean, jolt = 0.012f * Mathf.Sin(time * 31f) * Mathf.Clamp(Speed / 18f, 0f, 1f);
                    float inL = Mathf.Max(0f, lean - 0.1f), inR = Mathf.Max(0f, -lean - 0.1f);
                    bodyPitch = SledTilt.X + Mathf.Lerp(0.16f, 1.02f, flat) + jolt; bodyRoll = SledTilt.Y + lean * (1f - 0.35f * flat); bodyYaw = lean * 0.25f;
                    // (the legs hang on the body: turned forward again by what it lies back)
                    lL = Mathf.Lerp(1.62f, 0.72f, flat) - 0.25f * inL; lR = Mathf.Lerp(1.62f, 0.72f, flat) - 0.25f * inR; lLz = -0.1f - 1.1f * inL; lRz = 0.1f + 1.1f * inR;
                    kL = Mathf.Lerp(-0.72f, -0.34f, flat) + 0.9f * inL; kR = Mathf.Lerp(-0.72f, -0.34f, flat) + 0.9f * inR; kLz = 0f; kRz = 0f;
                    fL = 0.5f; fR = 0.5f; fLz = 0f; fRz = 0f;
                    aL = Mathf.Lerp(0.92f, 0.5f, flat); aR = aL; aLy = 0f; aRy = 0f; aLz = Mathf.Lerp(0.2f, -0.06f, flat); aRz = -aLz; eL = Mathf.Lerp(0.42f, 0.62f, flat); eR = eL; eLz = Mathf.Lerp(0.2f, 0.34f, flat); eRz = -eLz;
                    headPitch = Mathf.Lerp(-0.12f, -0.72f, flat) - SledTilt.X * 0.5f; headYaw = lean * 0.6f;
                    // the hips on the cushion, whichever way the sled is tipped
                    float top = (Hearthwick.Sledding.SledMeshes.SeatTop) / Mathf.Max(Scale.Y, 0.01f) + sitR - 0.03f, back = Hearthwick.Sledding.SledMeshes.SeatAt / Mathf.Max(Scale.Y, 0.01f);
                    bodyY = top * Mathf.Cos(SledTilt.X) - back * Mathf.Sin(SledTilt.X) + 0.5f * Mathf.Abs(jolt); bodyZ = back * Mathf.Cos(SledTilt.X) + top * Mathf.Sin(SledTilt.X);
                    skSY = 0.6f; skSXZ = 1.2f; skSX = 1.2f; skX = 0.4f; skZ = 0f;
                    capeX = -0.35f - 0.5f * Mathf.Clamp(Speed / 20f, 0f, 1f) * (1f - flat);
                    happy = true;
                    break;
                }
                case RigPose.Offer:
                    // crouched down to a dog, a treat held out low in the right hand (DogsFeature.Treats.cs, at
                    // HandPosition(1)), the left hand on the knee, looking at it; the soles stay on the ground (planted)
                    lL = 1.4f; lR = 1.3f; lLz = -0.16f; lRz = 0.16f; kL = -2.0f; kR = -1.9f;
                    fL = -(lL + kL) * 0.9f; fR = -(lR + kR) * 0.9f;
                    bodyPitch = -0.32f; bodyYaw = -0.1f; bodyRoll = 0f;
                    headPitch = 0.02f; headYaw = 0f;
                    aR = 1.05f; aRy = 0f; aRz = 0.04f; eR = 0.08f; eRz = 0f;
                    aL = 0.45f; aLy = 0f; aLz = 0.2f; eL = 0.55f; eLz = 0f;
                    skX = 0.3f; capeX = -0.2f;
                    happy = true;
                    break;
                case RigPose.Mine:
                {
                    // both hands on a pickaxe: up over the shoulder, down on the rock (the legs walk on under it)
                    float up = SwingUp(SwingNow);
                    aR = Mathf.Lerp(1.12f + 0.4f * SwingTilt, 2.75f, up); aL = aR - 0.1f; aRy = aLy = 0f; aRz = -0.2f; aLz = 0.3f;
                    eR = Mathf.Lerp(0.28f, 1.05f, up); eL = eR + 0.1f; eRz = eLz = 0f;
                    bodyPitch = Mathf.Lerp(-0.26f + 0.12f * SwingTilt, 0.12f, up); bodyYaw = Mathf.Lerp(0.05f, -0.12f, up);
                    headPitch = Mathf.Lerp(0.12f + 0.2f * SwingTilt, -0.02f, up); headYaw = 0f;
                    break;
                }
                case RigPose.Bow:
                case RigPose.BowDraw:
                {
                    // side on to what one shoots at (CharacterRig.Bow.cs: where the hands go): the bow low before one with an arrow on it,
                    // or up, its string drawn to the cheek
                    BowArms(dt);
                    float b = bowUp, breath = Mathf.Sin(time * 1.5f);
                    lL = 0.03f; lR = -0.03f; lLz = -0.2f; lRz = 0.2f; kL = -0.05f; kR = -0.05f; fL = 0.02f; fR = 0.08f; fLz = 0.16f; fRz = -0.16f; kLz = kRz = 0f;
                    bodyYaw = Mathf.Lerp(-0.75f, BowTurn, b); bodyPitch = 0.02f; bodyRoll = 0.04f * b; headYaw = Mathf.Lerp(0.55f, -BowTurn - 0.06f, b); headPitch = Mathf.Lerp(-0.12f, 0f, b) + 0.01f * breath;
                    var inv = body.Transform.AffineInverse();
                    (aL, aLy, aLz, eL) = ReachArm(-1, inv * BowHand, new Vector4(1.3f, 0.2f, -0.5f, 0.15f));
                    (aR, aRy, aRz, eR) = ReachArm(1, inv * StringHand, new Vector4(1.1f, -0.2f, 0.4f, 1.3f));
                    eLz = eRz = 0f;
                    skX = 0f; skZ = 0f; capeX = -0.04f;
                    break;
                }
                case RigPose.Cook:
                {
                    // at a fire (Cooking/CookingFeature.cs): a pan held out over it in the right hand (PanNow), given a shake now and
                    // then, the left stirring round in it with a spoon, bent over to look at how it comes along
                    float shake = Mathf.Max(0f, Mathf.Sin(time * 1.9f)) * Mathf.Sin(time * 17f), round = time * 5.2f;
                    aR = 0.78f + 0.035f * shake; aRy = 0f; aRz = 0.05f; eR = 0.55f; eRz = 0f;
                    aL = 1.18f + 0.07f * Mathf.Cos(round); aLy = 0f; aLz = 0.34f + 0.08f * Mathf.Sin(round); eL = 0.22f; eLz = 0f;
                    bodyPitch = -0.14f + 0.015f * Mathf.Sin(time * 1.4f); bodyYaw = 0.1f; bodyRoll = 0f;
                    headPitch = -0.12f; headYaw = 0.03f; headRoll = 0f;
                    happy = Mathf.Sin(time * 0.9f) > 0.55f;
                    break;
                }
                case RigPose.Eat:
                {
                    // a dish held up in the left hand (DishNow), the right going from it to the mouth and back
                    float bite = 0.5f - 0.5f * Mathf.Cos(time * 5.5f);
                    aL = 0.95f; aLy = 0f; aLz = 0.3f; eL = 0.95f; eLz = 0f;
                    aR = Mathf.Lerp(1.0f, 1.35f, bite); aRy = 0f; aRz = -0.34f; eR = Mathf.Lerp(0.85f, 1.65f, bite); eRz = 0f;
                    bodyPitch = -0.05f; bodyYaw = 0f; headPitch = Mathf.Lerp(-0.2f, -0.04f, bite); headYaw = 0f; headRoll = 0f;
                    happy = true;
                    break;
                }
                // the furniture of a house in use (Household/HouseholdFeature.cs), what they hold at BookNow, MugNow, CanNow, HammerNow
                case RigPose.Read:
                {
                    // a book open in both hands, now and then a page turned, the eyes going over the lines
                    float turn = Mathf.Max(0f, Mathf.Sin(time * 2.1f) - 0.72f) * 3.4f;
                    aL = 0.78f; aR = 0.78f + 0.12f * turn; aLy = 0f; aRy = 0f; aLz = 0.26f; aRz = -0.26f - 0.16f * turn;
                    eL = 0.95f; eR = 0.95f + 0.2f * turn; eLz = 0f; eRz = 0f;
                    bodyPitch = -0.03f; bodyYaw = 0f; bodyRoll = 0f; headPitch = -0.3f; headYaw = 0.1f * Mathf.Sin(time * 2.6f); headRoll = 0f;
                    break;
                }
                case RigPose.Work:
                {
                    // both hands busy with something low in front: rummaging, spinning, writing, scrubbing
                    float w1 = Mathf.Sin(time * 7f), w2 = Mathf.Cos(time * 7f);
                    aR = 0.92f + 0.16f * w1; aL = 0.92f - 0.16f * w1; aRy = 0f; aLy = 0f; aRz = -0.1f + 0.1f * w2; aLz = 0.1f + 0.1f * w2;
                    eR = 0.5f - 0.12f * w2; eL = 0.5f + 0.12f * w2; eRz = 0f; eLz = 0f;
                    bodyPitch = -0.24f + 0.02f * w1; bodyYaw = 0.05f * w2; bodyRoll = 0f; headPitch = -0.12f; headYaw = 0.06f * w1; headRoll = 0f;
                    break;
                }
                case RigPose.Drink:
                {
                    // a mug to the mouth, the head going back with it, and down again
                    float sip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(0.5f - 0.75f * Mathf.Cos(time * 2.6f), 0f, 1f));
                    aR = Mathf.Lerp(0.78f, 1.32f, sip); aRy = 0f; aRz = Mathf.Lerp(-0.1f, -0.36f, sip); eR = Mathf.Lerp(0.95f, 1.62f, sip); eRz = 0f;
                    bodyPitch = 0.04f * sip; bodyYaw = 0f; headPitch = Mathf.Lerp(-0.08f, 0.2f, sip); headYaw = 0f; headRoll = 0f;
                    happy = sip < 0.4f;
                    break;
                }
                case RigPose.Water:
                {
                    // a watering can held out in the right hand, swung slowly over what is watered, the left on the knee
                    float sway = Mathf.Sin(time * 2.2f);
                    aR = 1.02f + 0.03f * sway; aRy = 0f; aRz = 0.05f + 0.1f * sway; eR = 0.42f; eRz = 0f;
                    aL = 0.34f; aLy = 0f; aLz = 0.05f; eL = 0.5f; eLz = 0f;
                    bodyPitch = -0.16f; bodyYaw = 0.08f * sway; bodyRoll = 0f; headPitch = -0.16f; headYaw = 0.05f * sway; headRoll = 0f;
                    happy = true;
                    break;
                }
                case RigPose.Reach:
                {
                    // the right hand up to something in front: a shelf, a globe, a board
                    float r = Mathf.Sin(time * 5f);
                    aR = 1.62f + 0.16f * r; aRy = 0f; aRz = 0.08f * Mathf.Cos(time * 5f); eR = 0.35f - 0.15f * r; eRz = 0f;
                    bodyPitch = -0.06f; bodyYaw = 0.12f; bodyRoll = 0f; headPitch = 0.1f; headYaw = -0.05f; headRoll = 0f;
                    break;
                }
                case RigPose.Hammer:
                    float hs = Mathf.Sin(time * 9f);
                    aR = 1.5f + hs * 0.75f; aRz = 0.2f;
                    eR = 0.55f + 0.45f * Mathf.Max(0f, hs);
                    aL = 0.6f; eL = 0.7f;
                    headPitch = 0.25f;
                    break;
            }

            // something held: the arms only, over whatever the rest of the pose is
            switch (Hold)
            {
                case RigHold.Rod:        // the rod out over the water, in the right hand
                    aR = 0.95f + Mathf.Sin(time * 1.3f) * 0.03f; aRz = 0.06f; aRy = 0f; eR = 0.5f; eRz = 0f;
                    break;
                case RigHold.RodBack:    // swung back over the shoulder, about to cast
                    aR = 3.2f; aRz = 0.15f; aRy = 0f; eR = 0.6f; eRz = 0f;
                    bodyPitch += 0.08f;
                    break;
                case RigHold.RodPull:    // hauling on it with both hands
                    aR = 1.5f + Mathf.Sin(time * 14f) * 0.06f; aRz = -0.1f; aRy = 0f; eR = 1.2f; eRz = 0f;
                    aL = 1.3f + Mathf.Sin(time * 14f) * 0.06f; aLz = 0.35f; aLy = 0f; eL = 1.1f; eLz = 0f;
                    bodyPitch += 0.14f; headPitch -= 0.05f;
                    break;
                case RigHold.Show:       // holding up what one caught, in both hands
                    aR = 1.35f; aL = 1.35f; aRz = -0.28f; aLz = 0.28f; aRy = 0f; aLy = 0f; eR = 0.35f; eL = 0.35f; eRz = 0f; eLz = 0f;
                    headPitch = -0.12f;
                    happy = true;
                    break;
                case RigHold.Carry:      // a snowball in both arms, held in front of the chest, leaning back under it
                {
                    float sz = Mathf.Clamp(HoldSize, 0f, 1f);
                    aR = 1.1f + 0.15f * sz; aL = aR; aRy = 0f; aLy = 0f; aRz = -0.05f + 0.55f * sz; aLz = -aRz;
                    eR = 0.55f - 0.3f * sz; eL = eR; eRz = -0.25f * sz; eLz = -eRz;
                    bodyPitch += 0.04f + 0.08f * sz; headPitch -= 0.05f;
                    happy = true;
                    break;
                }
                case RigHold.Pick:       // a pickaxe over the shoulder, the hand at the end of its handle
                    aR = 0.42f; aRy = 0f; aRz = 0.1f; eR = 1.75f; eRz = 0f;
                    break;
                case RigHold.Push:       // bent over a snowball, pushing it along with both hands
                {
                    float sz = Mathf.Clamp(HoldSize, 0f, 1f);
                    aR = 0.95f + 0.4f * sz; aL = aR; aRy = 0f; aLy = 0f; aRz = 0.08f + 0.3f * sz; aLz = -aRz;
                    eR = 0.2f; eL = 0.2f; eRz = 0f; eLz = 0f;
                    bodyPitch -= 0.42f - 0.25f * sz; headPitch += 0.2f - 0.1f * sz;
                    happy = true;
                    break;
                }
            }

            // idle glances
            if (gait < 0.05f && Pose == RigPose.Normal && !Still && swimMove < 0.3f && climbW <= 0f)
            {
                glanceIn -= dt;
                if (glanceIn <= 0) { glanceIn = 2.5f + (float)rnd.NextDouble() * 4f; glanceYaw = ((float)rnd.NextDouble() - 0.5f) * 1.0f; glanceT = 1.4f; }
                if (glanceT > 0) { glanceT -= dt; headYaw = glanceYaw * Mathf.Sin(Mathf.Clamp(glanceT / 1.4f, 0, 1) * Mathf.Pi); }
            }

            // (the flip's turn is laid over the body after the joints are driven: taken out again here)
            if (flipWas != 0f) body.Rotation -= new Vector3(flipWas, 0, 0);
            if (whirlWas != 0f) body.Rotation -= new Vector3(0, whirlWas, 0);
            Drive(0, legL, gLegL, new Vector3(lL, 0, lLz), k); Drive(1, legR, gLegR, new Vector3(lR, 0, lRz), k);
            Drive(2, kneeL, gKneeL, new Vector3(kL, 0, kLz), k); Drive(3, kneeR, gKneeR, new Vector3(kR, 0, kRz), k);
            Drive(4, ankleL, gAnkleL, new Vector3(fL, 0, fLz), k); Drive(5, ankleR, gAnkleR, new Vector3(fR, 0, fRz), k);
            Drive(6, armL, gArmL, new Vector3(aL, aLy, aLz), k); Drive(7, armR, gArmR, new Vector3(aR, aRy, aRz), k);
            Drive(8, elbowL, gElbowL, new Vector3(eL, 0, eLz), k); Drive(9, elbowR, gElbowR, new Vector3(eR, 0, eRz), k);
            Drive(10, body, gBody, new Vector3(bodyPitch, bodyYaw, bodyRoll), k);
            Lerp(head, headPitch, headYaw, Pose is RigPose.Normal or RigPose.Dance ? headRoll : 0f, k);
            if (drape != null)
            {
                // (seated and riding it is lifted by its pivot, as those poses have it; swimming it floats)
                float on = Pose is RigPose.Ride or RigPose.Sit or RigPose.Guitar or RigPose.Row or RigPose.Sled or RigPose.SledFlat || Swimming ? 0f : 1f - Smooth(swimW);
                if (on > 0f) { skX *= 1f - on; skSX = Mathf.Lerp(skSX, 1f + 0.32f * drape.Spread, on); skSXZ = Mathf.Lerp(skSXZ, 1f, on); skSY = Mathf.Lerp(skSY, 1f, on); }
                float drop = !Grounded && Pose == RigPose.Normal ? Mathf.Clamp(-VerticalSpeed / 7f, -0.2f, 1f) : 0f;
                static SkirtDrape.Leg Joints(Node3D l, Node3D n, Node3D f) => new(l.Rotation.X, n.Rotation.X, f.Rotation.X);
                drape.Step(ease, Joints(legL, kneeL, ankleL), Joints(legR, kneeR, ankleR), 0.04f * walk + run1 * (0.13f - 0.06f * beat), 0.5f * Mathf.Max(0f, drop) + 0.06f * Mathf.Clamp(Mathf.Abs(turnRate) / 5f, 0f, 1f) + 0.12f * land, on);
                // (nobody sees the thighs under it, so nothing of them shows through a fold either; hung in the glider one does)
                bool hidden = on >= 0.5f && Pose != RigPose.Glide;
                thighL.Visible = thighR.Visible = !hidden && Pose != RigPose.Ride;
                // (the shins drawn in toward the ankle: a knee is the first thing to come through)
                float knees = hidden ? 0.62f : 1f;
                shinL.Scale = shinR.Scale = new Vector3(1f, knees, 1f); shinL.Position = shinR.Position = new Vector3(0, -ShinLen * (1f - knees), 0);
                for (int q = 0; q < SkirtDrape.Panels; q++)
                {
                    var (upper, lower, hy, hz) = drape.Panel(q);
                    skirtMesh.Place(1 + 2 * q, new Transform3D(new Basis(Vector3.Right, upper), new Vector3(0, 0, q < 2 ? -drape.Waist : drape.Waist)));
                    skirtMesh.Place(2 + 2 * q, new Transform3D(new Basis(Vector3.Right, lower), new Vector3(0, hy, hz)));
                }
            }
            Lerp(skirt, skX, 0, skZ, k);
            skirt.Scale = skirt.Scale.Lerp(new Vector3(skSX, skSY, skSXZ), k);
            Lerp(back, capeX, 0, -bodyRoll * 0.5f, 1f - Mathf.Exp(-ease * 9f));
            // on the ground the lower sole stays on the floor, whatever the legs are doing (landing from a jump, turning,
            // a wave mid-stride); in the air, riding or sitting the pose places the hips
            // (swimming and climbing out place the hips themselves, so the feet are let go until those blends are done)
            bool planted = Grounded && (Pose is RigPose.Normal or RigPose.Wave or RigPose.Hammer or RigPose.Mine or RigPose.Cook or RigPose.Eat or RigPose.Read or RigPose.Work or RigPose.Drink or RigPose.Water or RigPose.Reach or RigPose.Offer or RigPose.Trance or RigPose.Touch or RigPose.Bow or RigPose.BowDraw || Pose == RigPose.Dance && Dance.Planted) && swimW <= 0.02f && climbW <= 0.02f;
            plant = Mathf.MoveToward(plant, planted ? 1f : 0f, ease * 8f);
            freeY = Mathf.Lerp(freeY, bodyY, k);
            freeZ = Mathf.Lerp(freeZ, bodyZ, k);
            // (running, the hips are where the stride has them, off the ground between two steps, the soles never under it)
            float y = freeY;
            if (plant > 0f)
            {
                float low = -LowestSole() + idle, fly = Pose == RigPose.Offer ? 0f : Mathf.Min(1f, 3f * run1);
                y = Mathf.Lerp(freeY, Mathf.Lerp(low, Mathf.Max(low, rideY), fly), plant);
            }
            swayX = Mathf.Lerp(swayX, Pose == RigPose.Normal && canWalk ? bodyX : 0f, k);
            body.Position = new Vector3(swayX, y, freeZ);
            if (Pose == RigPose.Ride) { if (Saddle is { } ride) body.Position += ride.Move / Mathf.Max(Scale.Y, 0.01f); }
            else Saddle = null;
            // a front flip: the whole figure turns once about its middle, slow into the turn and out of it. Cut short (into
            // the water, onto a ladder), it comes upright the short way
            if (Flip > 0f) flipAng = -(Mathf.Tau * Flip - 0.6f * Mathf.Sin(Mathf.Tau * Flip));
            else if (flipAng != 0f) flipAng = Mathf.MoveToward(Mathf.Wrap(flipAng, -Mathf.Pi, Mathf.Pi), 0f, ease * 16f);
            if (flipAng != 0f)
            {
                body.Rotation += new Vector3(flipAng, 0, 0);
                body.Position += new Vector3(0, FlipPivot * (1f - Mathf.Cos(flipAng)), -FlipPivot * Mathf.Sin(flipAng));
            }
            flipWas = flipAng;
            // becoming someone: the whole figure whirls round and stretches up (or squashes) about its feet
            if (Whirl != 0f) body.Rotation += new Vector3(0, Whirl, 0);
            whirlWas = Whirl;
            if (Stretch != 1f || stretchWas != 1f)
            {
                float sy = Mathf.Clamp(Stretch, 0.5f, 2f), sxz = 1f / Mathf.Sqrt(sy);
                body.Scale = new Vector3(sxz, sy, sxz);
                body.Position = new Vector3(body.Position.X, body.Position.Y * sy, body.Position.Z);
                stretchWas = sy;
            }

            // blink (closed lids), happy eyes while waving or cheering
            if (!Still)
            {
                blinkIn -= dt;
                if (blinkIn <= 0) { blinkT = 0.13f; blinkIn = 2.5f + (float)rnd.NextDouble() * 3.5f; }
            }
            if (blinkT > 0) blinkT -= dt;
            bool closed = (blinkT > 0 || asleep) && !happy;
            eyesOpen.Visible = !closed && !happy;
            eyesClosed.Visible = closed;
            eyesHappy.Visible = happy;
            if (heel != 0) Stepped?.Invoke(this, heel);
        }

        /// <summary>All of them in the tree.</summary>
        public static readonly StringName Group = "rigs";
        public override void _EnterTree() { stage = GetViewport() != Core.Copies.Root(GetTree()); AddToGroup(Group); }

        /// <summary>Is how it stands worth working out this frame: does anybody see it, or its shadow? What its hands or its feet are
        /// for (a rod, reins, oars, a splash) goes by where they are, so in the poses for that it is always posed.</summary>
        bool Watched(Vector3 at, float size)
        {
            if (Always || Still || stage || swimW > 0f || climbW > 0f || Hold != RigHold.None || Flip > 0f || Whirl != 0f || Stretch != 1f) return true;
            if (Pose is not (RigPose.Normal or RigPose.Sit or RigPose.Sleep or RigPose.Wave or RigPose.Cheer or RigPose.Hammer or RigPose.Ladder or RigPose.Dance)) return true;
            return !Hearthwick.World.Sight.Blind && IsVisibleInTree() && Hearthwick.World.Sight.Sees(at, 1.7f * size, 1.5f * size);
        }

        /// <summary>Eases a joint toward its target without lagging the gait: the gait's own change this frame is applied
        /// first, so a plain walk is followed exactly and only pose changes (jumping, riding, waving) blend in.</summary>
        void Drive(int i, Node3D n, Vector3 gaitRot, Vector3 target, float k)
        {
            // (the shortest way round, kept within a turn: the crawl's arms go right round)
            var r = Ang(gaitHeld ? n.Rotation : n.Rotation + gaitRot - gaitWas[i], target, k);
            n.Rotation = new Vector3(Mathf.Wrap(r.X, -Mathf.Pi, Mathf.Pi), Mathf.Wrap(r.Y, -Mathf.Pi, Mathf.Pi), Mathf.Wrap(r.Z, -Mathf.Pi, Mathf.Pi));
            gaitWas[i] = gaitRot;
        }

        static void Lerp(Node3D n, float x, float y, float z, float k) => n.Rotation = n.Rotation.Lerp(new Vector3(x, y, z), k);

        // ---- feet and legs

        /// <summary>Points along the bottom of the sole (y, z under the ankle pivot): heel, heel pad, ball, toe.</summary>
        static readonly Vector3[] SolePts = { new(0, SoleY + 0.003f, 0.07f), new(0, SoleY, 0.05f), new(0, SoleY, -0.12f), new(0, SoleY + 0.0024f, -0.145f) };

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>Two-bone IK in the leg's plane: the hip, knee and ankle angles (local) that put the ankle at the foot
        /// and pitch the foot as asked, with the body pitched / twisted / rolled as given.</summary>
        (float Hip, float Knee, float Ankle) LegIk(int side, in Stride.Foot f, float hip, float pitch, float yaw, float roll)
        {
            var (thigh, knee) = Stride.Leg(f.Z + side * legX * Mathf.Sin(yaw), f.Y - (hip + side * legX * Mathf.Sin(roll)));
            return (thigh - pitch, -knee, f.Pitch - (thigh - knee));
        }

        /// <summary>The lowest point of either sole, relative to the hips, with the legs as they are posed now.</summary>
        float LowestSole()
        {
            var b = new Transform3D(body.Basis, Vector3.Zero);
            return Math.Min(Lowest(b * legL.Transform * kneeL.Transform * ankleL.Transform), Lowest(b * legR.Transform * kneeR.Transform * ankleR.Transform));
            static float Lowest(Transform3D t)
            {
                float low = float.MaxValue;
                foreach (var p in SolePts) low = Math.Min(low, (t * p).Y);
                return low;
            }
        }
    }
}
