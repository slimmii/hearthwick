// A character's body built from an Appearance (big rounded head, small tapered body, mitten hands, stubby legs in chunky
// shoes) as a set of pivots, animated procedurally: walk / run cycles from the movement speed, idle breathing and
// glances, blinking, jumping, riding, sitting, swimming and a few emotes. Faces -Z (Godot's forward). Walking, each foot
// follows a step path (flat on the floor while it carries the body, lifted on the way forward) reached by two-bone IK, and
// the lower sole is kept on the floor, so the feet never hover. The swim strokes are in CharacterRig.Swim.cs.
//
// Pivots: Body (hips) > Torso mesh, Skirt (long skirts, lifted when riding / sitting), Back (capes, flow with speed),
// Head (at the neck) > Eyes (Open / Closed / Happy), ArmL/R (shoulders) > Elbow, LegL/R (hips) > Knee > Ankle.
using System;
using System.Diagnostics;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public enum RigPose { Normal, Ride, Sit, Wave, Hammer, Cheer, Sleep, Ladder, Cliff, Guitar, Offer, Glide }
    /// <summary>What the hands hold: a rod out over the water, swung back to cast, hauled on; a catch held up to show.</summary>
    public enum RigHold { None, Rod, RodBack, RodPull, Show }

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
        /// <summary>Something held in the hands (the arms only, over whatever the rest of the pose is: standing or
        /// sitting): a fishing rod, a fish one caught (Fishing/FishingFeature.cs).</summary>
        public RigHold Hold = RigHold.None;
        /// <summary>Flying the paraglider (RigPose.Glide): how far the pilot and the wing bank into a turn (radians, the
        /// roll; from how fast the facing turns and the airspeed in Speed, so a remote copy banks the same).</summary>
        public float GlideBank { get; private set; }
        /// <summary>Gait of a ridden horse 0..1 (bounces the rider).</summary>
        public float RideBounce;
        /// <summary>Sitting: how far the seat runs on in front of the hips (metres, Building/Model/Seating.cs). Short, the
        /// shins hang down past its front edge; deep, the legs lie out along it.</summary>
        public float SitReach = 0.11f;
        public float RunSpeed = 7.5f;
        public bool Animate = true;
        /// <summary>No random blinks or glances (galleries, screenshots).</summary>
        public bool Still;

        /// <summary>Vertices and build time of the last Build (for the gallery / budget checks).</summary>
        public int LastVertexCount { get; private set; }
        public double LastBuildMs { get; private set; }
        /// <summary>Every Build so far: how many, and their time on the main thread (ms).</summary>
        public static int Builds;
        public static double BuildsMs;

        Node3D body, head, eyes, eyesOpen, eyesClosed, eyesHappy, armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR, ankleL, ankleR, skirt, back;
        float cycle, time, blinkIn = 2f, blinkT, glanceIn = 3f, glanceYaw, glanceT;
        float gait;          // 0 standing .. 1 walking / running (eased, so steps never snap on or off)
        float plant = 1f;    // 1 while a foot is kept on the floor (standing, walking), 0 in the air / riding / sitting
        float freeY = HipY;  // the hip height the poses ask for, before planting the feet
        float freeZ;         // and how far behind the origin (a swimmer lying flat is centred over it)
        float lastYaw, turnLean;
        Vector3 cliffWas; float cliffPh;   // where the rig was last frame, and the climbing cycle that turns
        float flipAng;   // the flip's turn (forward: a negative pitch)
        float stretchWas = 1f;   // what of Stretch is in the body's scale
        /// <summary>The height above the hips the figure turns about in a flip (its middle, legs tucked).</summary>
        const float FlipPivot = 0.4f;
        readonly Vector3[] gaitWas = new Vector3[11];
        readonly Random rnd = new();
        float tw, legX;
        const float HeadLift = 0.016f;
        /// <summary>How far the hips rise above SeatHeight when riding, to sit on top of the saddle.</summary>
        const float RideLift = 0.15f;
        static readonly bool Profile = OS.GetEnvironment("HW_RIG_PROFILE") == "1";

        /// <summary>Builds the rig for a look. shape: its geometry made beforehand (Shape, e.g. on worker threads), or
        /// null to make it here.</summary>
        public void Build(Appearance a, RigShape shape = null)
        {
            var sw = Stopwatch.StartNew();
            int verts = 0;
            shape ??= Shape(a);
            a = shape.Look;
            Appearance = a.Clone();
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            lodsDue.Clear();
            Array.Clear(gaitWas);
            freeY = HipY; freeZ = 0f;
            stretchWas = 1f;
            eyesShown = 0; unposed = true;
            tw = shape.TorsoW;
            float td = shape.TorsoD;
            legX = shape.LegX;
            Scale = Vector3.One * Mathf.Clamp(a.Height, 0.85f, 1.15f);

            MeshInstance3D Mesh(MeshBuilder mb, string name, Node3D parent, bool shadows = true)
            {
                if (mb == null) return null;
                verts += mb.VertexCount;
                if (mb.IsEmpty) return null;
                var mi = new MeshInstance3D
                {
                    Name = name, Mesh = RigMeshes.For(mb, out var lods), LodBias = PartLodBias,
                    CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                };
                if (lods != null) lodsDue.Add((mi, lods));
                parent.AddChild(mi);
                return mi;
            }

            // roll, then pitch, then twist about its own length: lying flat to swim, it still rolls about its length
            body = new Node3D { Name = "Body", Position = new Vector3(0, HipY, 0), RotationOrder = EulerOrder.Zxy };
            AddChild(body);
            Mesh(shape.Torso, "Torso", body);
            skirt = new Node3D { Name = "Skirt", Position = new Vector3(0, 0.06f, 0) };
            body.AddChild(skirt);
            Mesh(shape.Skirt, "SkirtMesh", skirt);
            back = new Node3D { Name = "Back", Position = new Vector3(0, TorsoH - 0.02f, td * 0.5f) };
            body.AddChild(back);
            Mesh(shape.Back, "BackMesh", back);

            // head: pivot at the neck, the head's centre above it
            head = new Node3D { Name = "Head", Position = new Vector3(0, TorsoH, 0), Scale = Vector3.One * Mathf.Clamp(a.HeadSize, 0.85f, 1.2f) };
            body.AddChild(head);
            var center = new Vector3(0, HH + HeadLift, 0);
            Mesh(shape.Head, "HeadMesh", head);
            eyes = new Node3D { Name = "Eyes", Position = center + new Vector3(0, EyeY, 0) };
            head.AddChild(eyes);
            Node3D EyeSet(string name, MeshBuilder eb, bool visible)
            {
                var n = new Node3D { Name = name, Visible = visible };
                eyes.AddChild(n);
                var emi = Mesh(eb, name + "Mesh", n, false);
                if (emi != null) { emi.VisibilityRangeEnd = EyesRange; emi.VisibilityRangeEndMargin = EyesMargin; }
                return n;
            }
            eyesOpen = EyeSet("Open", shape.EyesOpen, true);
            eyesClosed = EyeSet("Closed", shape.EyesClosed, false);
            eyesHappy = EyeSet("Happy", shape.EyesHappy, false);

            // arms
            (armL, elbowL) = MakeArm(shape, 0, Mesh);
            (armR, elbowR) = MakeArm(shape, 1, Mesh);
            // legs
            (legL, kneeL, ankleL) = MakeLeg(shape, 0, Mesh);
            (legR, kneeR, ankleR) = MakeLeg(shape, 1, Mesh);
            if (shape.Profile != null) GD.Print($"[rig] {shape.Profile}nodes {sw.Elapsed.TotalMilliseconds:F1}");
            joints[0] = legL; joints[1] = legR; joints[2] = kneeL; joints[3] = kneeR; joints[4] = ankleL; joints[5] = ankleR;
            joints[6] = armL; joints[7] = armR; joints[8] = elbowL; joints[9] = elbowR; joints[10] = body;
            joints[JHead] = head; joints[JSkirt] = skirt; joints[JBack] = back;
            for (int i = 0; i < 6; i++) legAt[i] = joints[i].Position;
            Array.Clear(rot); Array.Clear(shown);
            skirtScale = skirtShown = bodyScale = bodyScaleShown = Vector3.One;
            bodyShown = body.Position;

            LastVertexCount = verts;
            LastBuildMs = sw.Elapsed.TotalMilliseconds + shape.Ms;
            BuildsMs += LastBuildMs; Builds++;
        }

        /// <summary>A rig's geometry: every part's builder, made by Shape without touching the scene.</summary>
        public sealed class RigShape
        {
            public Appearance Look;
            public float TorsoW, TorsoD, LegX;
            public MeshBuilder Torso, Skirt, Back, Head, EyesOpen, EyesClosed, EyesHappy;
            /// <summary>Left [0] and right [1].</summary>
            public readonly MeshBuilder[] UpperArm = new MeshBuilder[2], Forearm = new MeshBuilder[2], Thigh = new MeshBuilder[2], Shin = new MeshBuilder[2], Foot = new MeshBuilder[2];
            /// <summary>Its time (ms), and where it went (HW_RIG_PROFILE=1).</summary>
            public double Ms;
            public string Profile;
        }

        /// <summary>The materials the parts use, made on the main thread, so Shape may run on others.</summary>
        public static void WarmShapes()
        {
            _ = Mat.Toon;
            foreach (var p in new[] { "chainmail", "quilt", "weave" }) _ = Mat.Pattern(p);
            _ = Outfits.Count + Hair.Count;   // the registries filled
        }

        /// <summary>Every part's geometry for a look. Thread-safe once WarmShapes ran (pure geometry: no nodes, no new
        /// materials), so many looks can be shaped at once.</summary>
        public static RigShape Shape(Appearance a)
        {
            var sw = Stopwatch.StartNew();
            a = a.Clone();
            var r = new RigShape { Look = a };
            float tw = r.TorsoW = TorsoW * Mathf.Clamp(a.Build, 0.8f, 1.3f);
            float td = r.TorsoD = TorsoD * Mathf.Lerp(1f, a.Build, 0.5f);
            r.LegX = 0.085f * Mathf.Clamp(a.Build, 0.8f, 1.3f);
            var outfit = Outfits.GetOrFirst(a.Outfit);
            var extra = Extras.GetOrFirst(a.Extra);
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
            var tb = r.Torso = MeshBuilder.Sculpt();
            tb.Coarse = 1;   // (clothing layers are offset from the torso's surface: coarser, they cut through each other)
            outfit.Build(tb, a, tw, td);
            tb.Cylinder(new Vector3(0, TorsoH - 0.03f, 0), new Vector3(0, TorsoH + 0.06f, 0), 0.056f, 0.054f, a.SkinC, 14, false, false);
            if (extra.Bone == Bone.Torso) extra.Build(tb, a, tw, td);
            Mark("torso");
            if (outfit.BuildSkirt != null)
            {
                var sb = r.Skirt = MeshBuilder.Sculpt();
                using (sb.PushXf(new Vector3(0, -0.06f, 0))) outfit.BuildSkirt(sb, a, tw, td);
            }
            if (extra.Bone == Bone.Back)
            {
                r.Back = MeshBuilder.Sculpt();
                extra.Build(r.Back, a, tw, td);
            }

            // the head around its centre (the pivot at the neck is below it)
            var center = new Vector3(0, HH + HeadLift, 0);
            var hair = Hair.GetOrFirst(a.Hair);
            var hat = HatOf(a);
            var hb = r.Head = MeshBuilder.Sculpt();
            using (hb.PushXf(center))
            {
                HeadShape.Build(hb, a.SkinC);
                Mark("head");
                // (the face stays fine: its features are small and lie on the head's true curve)
                int coarse = hb.Coarse;
                hb.Coarse = 1;
                if (!hair.HidesEars && !hat.Encloses) BuildEars(hb, a);
                if (a.Blush) BuildBlush(hb, a);
                Noses.GetOrFirst(a.Nose).Build(hb, a);
                Mouths.GetOrFirst(a.Mouth).Build(hb, a);
                Brows.GetOrFirst(a.Brows).Build(hb, a);
                hb.Coarse = coarse;
                Mark("face");
                hair.Build(hb, a);
                Mark("hair");
                hat.Build(hb, a);
                Mark("hat");
                if (extra.Bone == Bone.Head) extra.Build(hb, a, tw, td);
            }
            MeshBuilder EyeSet(Action<MeshBuilder> build)
            {
                var eb = new MeshBuilder();
                using (eb.PushXf(new Vector3(0, -EyeY, 0))) build(eb);
                return eb;
            }
            r.EyesOpen = EyeSet(eb => Eyes.GetOrFirst(a.Eyes).Build(eb, a));
            r.EyesClosed = EyeSet(eb => BuildClosedEyes(eb, a, false));
            r.EyesHappy = EyeSet(eb => BuildClosedEyes(eb, a, true));
            Mark("eyes");

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                BuildUpperArm(r.UpperArm[i] = MeshBuilder.Sculpt(), a, outfit, side);
                BuildForearm(r.Forearm[i] = MeshBuilder.Sculpt(), a, outfit, side);
            }
            Mark("arms");
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                BuildThigh(r.Thigh[i] = MeshBuilder.Sculpt(), a, outfit, side);
                BuildShin(r.Shin[i] = MeshBuilder.Sculpt(), a, outfit, side);
                BuildFoot(r.Foot[i] = MeshBuilder.Sculpt(), a, outfit, side);
            }
            Mark("legs");
            r.Ms = sw.Elapsed.TotalMilliseconds;
            r.Profile = prof?.ToString();
            return r;
        }

        (Node3D Shoulder, Node3D Elbow) MakeArm(RigShape s, int i, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            int side = i == 0 ? -1 : 1;
            var n = new Node3D { Name = side < 0 ? "ArmL" : "ArmR", Position = new Vector3(side * (tw * 0.5f + 0.042f), TorsoH - 0.07f, 0) };
            body.AddChild(n);
            mesh(s.UpperArm[i], "UpperArm", n, true);
            var e = new Node3D { Name = "Elbow", Position = new Vector3(0, -UpperArmLen, 0) };
            n.AddChild(e);
            mesh(s.Forearm[i], "Forearm", e, true);
            return (n, e);
        }

        /// <summary>A leg in three parts: hip (thigh), knee (shin), ankle (foot), so steps lift the feet.</summary>
        (Node3D Hip, Node3D Knee, Node3D Ankle) MakeLeg(RigShape s, int i, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            int side = i == 0 ? -1 : 1;
            var hip = new Node3D { Name = side < 0 ? "LegL" : "LegR", Position = new Vector3(side * legX, 0.02f, 0) };
            body.AddChild(hip);
            mesh(s.Thigh[i], "Thigh", hip, true);
            var knee = new Node3D { Name = "Knee", Position = new Vector3(0, -ThighLen, 0) };
            hip.AddChild(knee);
            mesh(s.Shin[i], "Shin", knee, true);
            var ankle = new Node3D { Name = "Ankle", Position = new Vector3(0, -ShinLen, 0) };
            knee.AddChild(ankle);
            mesh(s.Foot[i], "Foot", ankle, true);
            return (hip, knee, ankle);
        }

        /// <summary>The point riders and carried things attach to (the hips), local to the rig.</summary>
        public float SeatHeight => HipY * Scale.Y;

        /// <summary>Some rig's heel struck the floor while walking or running: the rig and the foot (-1 left, 1 right;
        /// FootPosition says where it is).</summary>
        public static event Action<CharacterRig, int> Stepped;

        /// <summary>Sitting, how far the rig's origin is below the seat it sits on: the undersides of the thighs rest on it
        /// (sunk in a centimetre, as into a cushion).</summary>
        public float SitDrop => (HipY + 0.02f - ThighR + 0.01f) * Scale.Y;

        public override void _Process(double delta)
        {
            if (lodsDue.Count > 0) SwapLods();
            if (!Animate || body == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;

            // ---- in the water: the swim strokes blend in over the land pose; wading deep (knee to chest) lifts the arms
            // out of the water and the knees higher
            float line = float.IsNaN(WaterLine) ? 0f : WaterLine / Mathf.Max(Scale.Y, 0.01f);
            swimW = Mathf.MoveToward(swimW, Swimming ? 1f : 0f, dt * 2.4f);
            wadeW = Mathf.MoveToward(wadeW, Swimming || float.IsNaN(WaterLine) ? 0f : Smooth((line - 0.3f) / 0.4f), dt * 3f);
            climbW = Mathf.MoveToward(climbW, Climb > 0f ? 1f : 0f, dt * 8f);
            if (Climb > 0f) lastClimb = Climb;
            if (swimW <= 0f) { SwimStyle = -1; SwimSurge = 1f; swimMove = 0f; }

            // ---- the gait: each foot steps along a path (flat on the floor while it carries the body, lifted on the way
            // forward) and the legs reach it by IK; the stride grows with the speed as far as the short legs allow, the
            // cadence (cycles per second) does the rest
            bool canWalk = Grounded && Pose != RigPose.Ride && Pose != RigPose.Sit && Pose != RigPose.Guitar && Pose != RigPose.Sleep && Pose != RigPose.Ladder && Pose != RigPose.Cliff && Pose != RigPose.Glide && !Swimming && Climb <= 0f;
            // on rock, the way travelled turns the climb's cycle
            var here = GlobalPosition;
            bool seen = Seen(here);
            float went = here.DistanceTo(cliffWas);
            cliffWas = here;
            if (Pose == RigPose.Cliff && went < 0.8f) cliffPh += went / (0.95f * Mathf.Max(Scale.Y, 0.01f)) * Mathf.Tau;
            float want = canWalk ? Mathf.Clamp(Speed / 0.6f, 0f, 1f) : 0f;
            gait = Mathf.MoveToward(gait, want, dt * (want > gait ? 7f : 5f));
            float run = Mathf.Clamp((Speed - 2.6f) / (RunSpeed - 2.6f), 0f, 1.25f);
            float run1 = Mathf.Min(run, 1f);
            float cadence = 1.8f + Mathf.Clamp(Speed, 0f, 9f) * 0.3f;
            float cycleWas = cycle;
            if (gait > 0.001f) cycle = (cycle + dt * cadence) % 1f;
            else cycle = 0f;
            // a heel strikes the floor: the left at the turn of the cycle, the right half way (Footprints; fired once the
            // feet are posed, below)
            int step = 0;
            if (Stepped != null && canWalk && gait > 0.5f)
            {
                if (cycle < cycleWas) step = -1;
                else if (cycleWas < 0.5f && cycle >= 0.5f) step = 1;
            }
            // lean into turns (from how fast the rig's facing changes)
            float yaw = Rotation.Y;
            float yawRate = Mathf.Wrap(yaw - lastYaw, -Mathf.Pi, Mathf.Pi) / Math.Max(dt, 1e-4f);
            lastYaw = yaw;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(-yawRate * 0.035f * gait * Mathf.Clamp(Speed / 4f, 0f, 1.5f), -0.22f, 0.22f), 1f - Mathf.Exp(-dt * 8f));
            // (the wing banks into a turn, and back level after it: Paragliding/Model/Glider.cs)
            GlideBank = Mathf.Lerp(GlideBank, Pose == RigPose.Glide ? Hearthwick.Paragliding.Model.Glider.Bank(yawRate, Speed) : 0f, 1f - Mathf.Exp(-dt * 3f));
            // idle glances
            bool glancing = false;
            if (gait < 0.05f && Pose == RigPose.Normal && !Still && swimMove < 0.3f && climbW <= 0f)
            {
                glanceIn -= dt;
                if (glanceIn <= 0) { glanceIn = 2.5f + (float)rnd.NextDouble() * 4f; glanceYaw = ((float)rnd.NextDouble() - 0.5f) * 1.0f; glanceT = 1.4f; }
                if (glanceT > 0) { glanceT -= dt; glancing = true; }
            }
            // on the ground the lower sole stays on the floor, whatever the legs are doing (landing from a jump, turning,
            // a wave mid-stride); in the air, riding or sitting the pose places the hips
            // (swimming and climbing out place the hips themselves, so the feet are let go until those blends are done)
            bool planted = Grounded && (Pose is RigPose.Normal or RigPose.Wave or RigPose.Hammer or RigPose.Offer) && swimW <= 0.02f && climbW <= 0.02f;
            plant = Mathf.MoveToward(plant, planted ? 1f : 0f, dt * 8f);
            // a front flip: the whole figure turns once about its middle, slow into the turn and out of it. Cut short (into
            // the water, onto a ladder), it comes upright the short way
            if (Flip > 0f) flipAng = -(Mathf.Tau * Flip - 0.6f * Mathf.Sin(Mathf.Tau * Flip));
            else if (flipAng != 0f) flipAng = Mathf.MoveToward(Mathf.Wrap(flipAng, -Mathf.Pi, Mathf.Pi), 0f, dt * 16f);
            // blink
            if (!Still)
            {
                blinkIn -= dt;
                if (blinkIn <= 0) { blinkT = 0.13f; blinkIn = 2.5f + (float)rnd.NextDouble() * 3.5f; }
            }
            if (blinkT > 0) blinkT -= dt;

            // ---- everything above is state (the gait, the heel strikes, timers); what follows only poses the joints, so
            // a rig nobody sees skips it. The strokes in the water and the guitar's reach are worked out from last
            // frame's answer, so those always pose; a heel strike poses the feet first (Footprints reads them)
            if (!seen && swimW <= 0f && climbW <= 0f && !Swimming && Climb <= 0f && Pose != RigPose.Guitar && (step == 0 || Headless))
            {
                unposed = true;
                if (step != 0) Stepped?.Invoke(this, step);
                return;
            }
            // smoothing for pose changes (jump, ride, wave); the gait itself is followed exactly (see Drive). Coming into
            // view, the joints go straight to the pose (nobody saw them get there)
            float k = unposed ? 1f : 1f - Mathf.Exp(-dt * 22f);
            bool snap = unposed;
            unposed = false;
            var st = Stride.For(Speed / Mathf.Max(Scale.Y, 0.01f), run1, cadence, gait);
            st.Lift += 0.06f * wadeW * gait;                 // high steps through the water
            var footL = st.Foot(cycle);
            var footR = st.Foot((cycle + 0.5f) % 1f);
            float sw = st.S > 1e-4f ? (footR.Z - footL.Z) / (2f * st.S) : 0f;     // +1 with the left foot ahead
            float armAmp = Mathf.Lerp(0.32f, 0.95f, run1) * gait * (1f - 0.5f * wadeW);

            float bodyPitch = -Mathf.Lerp(0.03f, 0.15f, run1) * gait;
            float bodyRoll = sw * 0.035f * gait + turnLean;
            float bodyYaw = sw * 0.1f * gait;                // hips and shoulders twist with the stride
            // the hips ride as high as the legs reach the feet (lowest as a foot lands, highest over the carrying foot)
            float hip = st.HipHeight(cycle, footL, footR);
            var (lL, kL, fL) = LegIk(-1, footL, hip, bodyPitch, bodyYaw, bodyRoll);
            var (lR, kR, fR) = LegIk(1, footR, hip, bodyPitch, bodyYaw, bodyRoll);
            // breathing while standing only ever dips, so the soles stay on the floor
            float idle = (1f - gait) * (Mathf.Sin(time * 2.2f) - 1f) * 0.002f;
            float bodyY = hip - 0.02f + idle;
            // the arms swing against the legs
            float aL = armAmp * (st.S > 1e-4f ? footL.Z / st.S : 0f), aR = armAmp * (st.S > 1e-4f ? footR.Z / st.S : 0f);
            float aLz = -0.1f - 0.12f * run * gait, aRz = 0.1f + 0.12f * run * gait, lLz = 0, lRz = 0;
            float kLz = 0f, kRz = 0f, fLz = 0f, fRz = 0f;   // knees and ankles bend sideways only when straddling a horse
            // wading deep: the arms come up out of the water, forward and out
            aL += 0.35f * wadeW; aR += 0.35f * wadeW; aLz -= 0.5f * wadeW; aRz += 0.5f * wadeW;
            // elbows: relaxed at rest, bent more when running and on the forward swing
            float eBase = 0.16f + 0.14f * gait + 0.95f * run1 * gait + 0.6f * wadeW;
            float eL = eBase + 0.35f * Mathf.Max(0f, aL), eR = eBase + 0.35f * Mathf.Max(0f, aR), eLz = 0f, eRz = 0f;
            float aLy = 0f, aRy = 0f, bodyZ = 0f;           // arms turned in or out (sculling), hips behind the origin
            // the gait alone, before the poses below override it (Drive follows it without smoothing)
            var gLegL = new Vector3(lL, 0, 0); var gLegR = new Vector3(lR, 0, 0);
            var gKneeL = new Vector3(kL, 0, 0); var gKneeR = new Vector3(kR, 0, 0);
            var gAnkleL = new Vector3(fL, 0, 0); var gAnkleR = new Vector3(fR, 0, 0);
            var gArmL = new Vector3(aL, 0, aLz); var gArmR = new Vector3(aR, 0, aRz);
            var gElbowL = new Vector3(eL, 0, 0); var gElbowR = new Vector3(eR, 0, 0);
            var gBody = new Vector3(bodyPitch, bodyYaw, bodyRoll);
            float headPitch = -bodyPitch * 0.6f, headYaw = -bodyYaw * 0.8f;
            // long skirts swish against the stride and trail a little at speed; capes stream back
            float skX = -0.04f * run1 * gait, skZ = -bodyRoll * 0.6f, skSY = 1f, skSXZ = 1f, skSX = 1f;
            float capeX = -0.06f - (0.25f + 0.35f * run1) * gait - 0.04f * gait * Mathf.Cos(Mathf.Tau * 2f * cycle);
            bool happy = false, asleep = false;

            if (!Grounded && Pose == RigPose.Normal)
            {
                float up = Mathf.Clamp(VerticalSpeed / 5f, -1f, 1f);
                aL = -0.6f; aR = -0.6f; aLz = -0.9f - up * 0.3f; aRz = 0.9f + up * 0.3f;
                lL = 0.55f; lR = -0.2f; kL = -0.9f; kR = -0.3f;
                fL = -(lL + kL) * 0.85f; fR = -(lR + kR) * 0.85f;
                eL = 0.45f; eR = 0.45f;
                bodyPitch = -0.05f; bodyRoll = 0f; bodyYaw = 0f;
                bodyY = HipY;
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
                if (swimW > 0f) f = Frame.Mix(f, SwimFrame(dt, line, yawRate), Smooth(swimW));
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
                case RigPose.Ride:
                    // astride the saddle: sitting on top of it (the horse's seat height is its back), thighs out over the
                    // horse's round back, shins hanging down its sides, feet in the stirrups
                    lL = 0.5f; lR = 0.5f; lLz = -1.0f; lRz = 1.0f; kL = -0.45f; kR = -0.45f; kLz = 0.75f; kRz = -0.75f; fLz = 0.3f; fRz = -0.3f;
                    fL = -(lL + kL) * 0.85f; fR = -(lR + kR) * 0.85f;
                    bodyRoll = 0f; bodyYaw = 0f; headYaw = 0f;
                    // holding the reins: upper arms forward, forearms bent so the hands meet over the horse's neck
                    aL = 0.55f + Mathf.Sin(time * 9f) * 0.05f * RideBounce; aR = aL; aLz = 0.08f; aRz = -0.08f;
                    eL = 0.85f; eR = 0.85f; eLz = 0.25f; eRz = -0.25f;
                    bodyY = HipY + RideLift + Mathf.Abs(Mathf.Sin(time * (6f + RideBounce * 6f))) * 0.05f * RideBounce;
                    bodyPitch = -0.05f - 0.12f * RideBounce;
                    skSY = 0.42f; skSX = 1.6f; skSXZ = 1.2f; skX = 0f; skZ = 0f;
                    capeX = -0.15f - 0.45f * RideBounce;
                    break;
                case RigPose.Sit:
                case RigPose.Guitar:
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
            }

            // idle glances
            if (glancing) headYaw = glanceYaw * Mathf.Sin(Mathf.Clamp(glanceT / 1.4f, 0, 1) * Mathf.Pi);

            // (the joints' angles are kept here, and a node is told only when its angle changes: every write moves the
            // meshes under it)
            Drive(0, gLegL, new Vector3(lL, 0, lLz), k); Drive(1, gLegR, new Vector3(lR, 0, lRz), k);
            Drive(2, gKneeL, new Vector3(kL, 0, kLz), k); Drive(3, gKneeR, new Vector3(kR, 0, kRz), k);
            Drive(4, gAnkleL, new Vector3(fL, 0, fLz), k); Drive(5, gAnkleR, new Vector3(fR, 0, fRz), k);
            Drive(6, gArmL, new Vector3(aL, aLy, aLz), k); Drive(7, gArmR, new Vector3(aR, aRy, aRz), k);
            Drive(8, gElbowL, new Vector3(eL, 0, eLz), k); Drive(9, gElbowR, new Vector3(eR, 0, eRz), k);
            Drive(10, gBody, new Vector3(bodyPitch, bodyYaw, bodyRoll), k);
            Lerp(JHead, headPitch, headYaw, 0, k);
            Lerp(JSkirt, skX, 0, skZ, k);
            skirtScale = skirtScale.Lerp(new Vector3(skSX, skSY, skSXZ), k);
            if (skirtScale != skirtShown) skirt.Scale = skirtShown = skirtScale;
            Lerp(JBack, capeX, 0, -bodyRoll * 0.5f, snap ? 1f : 1f - Mathf.Exp(-dt * 9f));
            freeY = Mathf.Lerp(freeY, bodyY, k);
            freeZ = Mathf.Lerp(freeZ, bodyZ, k);
            float y = plant > 0f ? Mathf.Lerp(freeY, -LowestSole() + idle, plant) : freeY;
            var bodyAt = new Vector3(0, y, freeZ);
            // the flip's turn (worked out above) and becoming someone (the whole figure whirls round) go over the body's
            // own angles
            var bodyRot = rot[10];
            if (flipAng != 0f)
            {
                bodyRot += new Vector3(flipAng, 0, 0);
                bodyAt += new Vector3(0, FlipPivot * (1f - Mathf.Cos(flipAng)), -FlipPivot * Mathf.Sin(flipAng));
            }
            if (Whirl != 0f) bodyRot += new Vector3(0, Whirl, 0);
            // becoming someone: it stretches up (or squashes) about its feet
            if (Stretch != 1f || stretchWas != 1f)
            {
                float sy = Mathf.Clamp(Stretch, 0.5f, 2f), sxz = 1f / Mathf.Sqrt(sy);
                bodyScale = new Vector3(sxz, sy, sxz);
                bodyAt.Y *= sy;
                stretchWas = sy;
            }
            // (turn, place and scale in one write: each write moves every mesh of the figure)
            if (bodyRot != shown[10] || bodyAt != bodyShown || bodyScale != bodyScaleShown)
            {
                shown[10] = bodyRot; bodyShown = bodyAt; bodyScaleShown = bodyScale;
                body.Transform = new Transform3D(M3.Euler(bodyRot, true).Scaled(bodyScale).ToBasis(), bodyAt);
            }

            // blink (closed lids), happy eyes while waving or cheering
            bool closed = (blinkT > 0 || asleep) && !happy;
            int eyeSet = happy ? 2 : closed ? 1 : 0;
            if (eyeSet != eyesShown)
            {
                eyesShown = eyeSet;
                eyesOpen.Visible = eyeSet == 0;
                eyesClosed.Visible = eyeSet == 1;
                eyesHappy.Visible = eyeSet == 2;
            }
            if (step != 0) Stepped?.Invoke(this, step);
        }

        /// <summary>Eases a joint toward its target without lagging the gait: the gait's own change this frame is applied
        /// first, so a plain walk is followed exactly and only pose changes (jumping, riding, waving) blend in.</summary>
        void Drive(int i, Vector3 gaitRot, Vector3 target, float k)
        {
            // (the shortest way round, kept within a turn: the crawl's arms go right round)
            var r = Ang(rot[i] + gaitRot - gaitWas[i], target, k);
            rot[i] = new Vector3(Mathf.Wrap(r.X, -Mathf.Pi, Mathf.Pi), Mathf.Wrap(r.Y, -Mathf.Pi, Mathf.Pi), Mathf.Wrap(r.Z, -Mathf.Pi, Mathf.Pi));
            gaitWas[i] = gaitRot;
            if (i != 10) Show(i, rot[i]);   // (the body's turn gets the flip's and the whirl's laid over it first)
        }

        void Lerp(int i, float x, float y, float z, float k)
        {
            rot[i] = rot[i].Lerp(new Vector3(x, y, z), k);
            Show(i, rot[i]);
        }

        /// <summary>Turns a joint's node to r, if it is not turned so already.</summary>
        void Show(int i, Vector3 r)
        {
            if (r == shown[i]) return;
            shown[i] = r;
            joints[i].Rotation = r;
        }

        // the joints by index: the legs, knees, ankles, arms, elbows (left, right), the body, then the head, skirt and back
        const int JHead = 11, JSkirt = 12, JBack = 13;
        readonly Node3D[] joints = new Node3D[14];
        /// <summary>The joints' angles as posed, and as last given to their nodes (the body's with the flip and whirl).</summary>
        readonly Vector3[] rot = new Vector3[14], shown = new Vector3[14];
        /// <summary>The legs' joints' places on their parents (as built).</summary>
        readonly Vector3[] legAt = new Vector3[6];
        Vector3 skirtScale = Vector3.One, skirtShown = Vector3.One, bodyScale = Vector3.One, bodyScaleShown = Vector3.One, bodyShown;

        // ---- feet and legs

        const float LegReach = ThighLen + ShinLen, HipPivot = HipY + 0.02f;
        /// <summary>Points along the bottom of the sole (y, z under the ankle pivot): heel, heel pad, ball, toe.</summary>
        static readonly Vector3[] SolePts = { new(0, SoleY + 0.003f, 0.07f), new(0, SoleY, 0.05f), new(0, SoleY, -0.12f), new(0, SoleY + 0.0024f, -0.145f) };

        /// <summary>How high the ankle is when the foot, pitched by f (toe up positive), rests its lowest point on the floor.</summary>
        static float SoleContact(float f)
        {
            float c = Mathf.Cos(f), s = Mathf.Sin(f), h = 0f;
            foreach (var p in SolePts) h = Math.Max(h, -(p.Y * c - p.Z * s));
            return h;
        }

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>Where a foot is (relative to the hips, rig units, -z ahead) at a point of its step cycle.</summary>
        struct FootPose { public float Z, Y, Pitch, Stance; }

        /// <summary>One gait: the stride and how the feet move along it. Phase 0 is the heel strike in front; the foot then
        /// carries the body (flat, sliding back under the hips) for Beta of the cycle, rolls onto its toe and swings forward.</summary>
        struct Stride
        {
            public float S, Beta, Lift, Heel, Toe, KickZ, KickY, Reach, Crouch, G;

            public static Stride For(float speed, float run1, float cadence, float g)
            {
                float beta = Mathf.Lerp(0.6f, 0.55f, run1);
                // the foot travels 2S while it is down: S matches the ground speed until the legs run out of reach
                float s = Math.Min(speed * beta / (2f * cadence), Mathf.Lerp(0.12f, 0.15f, run1));
                return new Stride
                {
                    S = s * g, Beta = beta, G = g,
                    Lift = Mathf.Lerp(0.04f, 0.07f, run1) * g,
                    Heel = 0.12f * g, Toe = Mathf.Lerp(0.3f, 0.45f, run1) * g,
                    KickZ = 0.12f * run1 * g, KickY = 0.05f * run1 * g,
                    // a slightly bent knee under the body (more when running)
                    Reach = Mathf.Lerp(LegReach, Mathf.Lerp(0.306f, 0.297f, run1), g),
                    Crouch = 0.012f * run1 * g,
                };
            }

            public FootPose Foot(float u)
            {
                if (u < Beta)
                {
                    float t = u / Beta;
                    float pitch = Heel * (1f - Smooth(t / 0.25f)) - Toe * Smooth((t - 0.55f) / 0.45f);
                    return new FootPose { Z = -S + 2f * S * t, Pitch = pitch, Y = SoleContact(pitch), Stance = 1f };
                }
                else
                {
                    float t = (u - Beta) / (1f - Beta), e = Smooth(t), arc = Mathf.Sin(Mathf.Pi * t);
                    float pitch = -Toe + (Heel + Toe) * e - 0.15f * G * arc;
                    return new FootPose
                    {
                        // a running heel kicks up behind before the foot swings through
                        Z = S - 2f * S * e + KickZ * arc * (1f - t),
                        Y = SoleContact(pitch) + Lift * Mathf.Pow(arc, 0.8f) + KickY * Mathf.Sin(Mathf.Pi * Math.Min(t * 1.6f, 1f)),
                        Pitch = pitch,
                        Stance = Math.Max(1f - Smooth(t / 0.3f), Smooth((t - 0.7f) / 0.3f)),
                    };
                }
            }

            /// <summary>The hip pivot's height: a smooth bounce, low as a foot lands and high over the carrying foot,
            /// never above what the legs reach.</summary>
            public float HipHeight(float u, FootPose l, FootPose r)
            {
                float top = Math.Min(HipPivot - Crouch, SoleContact(0f) + Reach);
                float low = Math.Min(top, SoleContact(Heel) + Mathf.Sqrt(Math.Max(Reach * Reach - S * S, 1e-6f)));
                float h = low + (top - low) * (1f - Mathf.Cos(Mathf.Tau * 2f * u)) * 0.5f;
                return Math.Min(h, Math.Min(Reaches(l), Reaches(r)));
            }

            float Reaches(FootPose f)
            {
                float len = Mathf.Lerp(LegReach, Reach, f.Stance);
                return f.Y + Mathf.Sqrt(Math.Max(len * len - f.Z * f.Z, 1e-6f));
            }
        }

        /// <summary>Two-bone IK in the leg's plane: the hip, knee and ankle angles (local) that put the ankle at the foot
        /// and pitch the foot as asked, with the body pitched / twisted / rolled as given.</summary>
        (float Hip, float Knee, float Ankle) LegIk(int side, FootPose f, float hip, float pitch, float yaw, float roll)
        {
            float dz = f.Z + side * legX * Mathf.Sin(yaw);
            float dy = f.Y - (hip + side * legX * Mathf.Sin(roll));
            float d = Mathf.Clamp(Mathf.Sqrt(dz * dz + dy * dy), 0.08f, LegReach - 1e-4f);
            float knee = Mathf.Pi - Mathf.Acos(Mathf.Clamp((ThighLen * ThighLen + ShinLen * ShinLen - d * d) / (2f * ThighLen * ShinLen), -1f, 1f));
            float open = Mathf.Acos(Mathf.Clamp((ThighLen * ThighLen + d * d - ShinLen * ShinLen) / (2f * ThighLen * d), -1f, 1f));
            float thigh = Mathf.Atan2(-dz, -dy) + open;     // world pitch of the thigh (the knee bends backward, so it sits ahead of the line)
            return (thigh - pitch, -knee, f.Pitch - (thigh - knee));
        }

        /// <summary>The lowest point of either sole, relative to the hips, with the legs as they are posed now.</summary>
        float LowestSole()
        {
            // from the angles kept here, as the nodes have them (the body's scale is last frame's, as it is on its node).
            // Worked out by hand: Godot's Basis.FromEuler and Transform3D products cost a microsecond apiece
            var b = M3.Euler(rot[10], true).Scaled(bodyScale);
            return Math.Min(Lowest(b, 0, 2, 4), Lowest(b, 1, 3, 5));
        }

        float Lowest(in M3 b, int hip, int knee, int ankle)
        {
            var mh = b * M3.Euler(rot[hip], false);
            var mk = mh * M3.Euler(rot[knee], false);
            var ma = mk * M3.Euler(rot[ankle], false);
            // the ankle's place below the hips (the body's origin left out: only heights relative to it matter)
            float ay = b.Row1(legAt[hip]) + mh.Row1(legAt[knee]) + mk.Row1(legAt[ankle]);
            float low = float.MaxValue;
            foreach (var p in SolePts) low = Math.Min(low, ay + ma.Row1(p));
            return low;
        }

        /// <summary>A 3x3 rotation (and scale), row by row.</summary>
        readonly struct M3
        {
            readonly float a, b, c, d, e, f, g, h, i;
            M3(float a, float b, float c, float d, float e, float f, float g, float h, float i) { this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; this.g = g; this.h = h; this.i = i; }

            /// <summary>Godot's Euler angles: Y * X * Z (a node's default order), or Z * X * Y (zxy).</summary>
            public static M3 Euler(Vector3 r, bool zxy)
            {
                var (sx, cx) = Mathf.SinCos(r.X);
                var (sy, cy) = Mathf.SinCos(r.Y);
                var (sz, cz) = Mathf.SinCos(r.Z);
                var x = new M3(1, 0, 0, 0, cx, -sx, 0, sx, cx);
                var y = new M3(cy, 0, sy, 0, 1, 0, -sy, 0, cy);
                var z = new M3(cz, -sz, 0, sz, cz, 0, 0, 0, 1);
                return zxy ? z * x * y : y * x * z;
            }

            public Basis ToBasis() => new(new Vector3(a, d, g), new Vector3(b, e, h), new Vector3(c, f, i));
            public M3 Scaled(Vector3 s) => new(a * s.X, b * s.Y, c * s.Z, d * s.X, e * s.Y, f * s.Z, g * s.X, h * s.Y, i * s.Z);
            /// <summary>The height (y) of this times v.</summary>
            public float Row1(Vector3 v) => d * v.X + e * v.Y + f * v.Z;

            public static M3 operator *(in M3 l, in M3 r) => new(
                l.a * r.a + l.b * r.d + l.c * r.g, l.a * r.b + l.b * r.e + l.c * r.h, l.a * r.c + l.b * r.f + l.c * r.i,
                l.d * r.a + l.e * r.d + l.f * r.g, l.d * r.b + l.e * r.e + l.f * r.h, l.d * r.c + l.e * r.f + l.f * r.i,
                l.g * r.a + l.h * r.d + l.i * r.g, l.g * r.b + l.h * r.e + l.i * r.h, l.g * r.c + l.h * r.f + l.i * r.i);
        }
    }
}
