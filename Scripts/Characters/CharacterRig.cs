// A character's body built from an Appearance (big rounded head, small tapered body, mitten hands, stubby legs in chunky
// shoes) as a set of pivots, animated procedurally: walk / run cycles from the movement speed, idle breathing and
// glances, blinking, jumping, riding, sitting and a few emotes. Faces -Z (Godot's forward).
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
    public enum RigPose { Normal, Ride, Sit, Wave, Hammer, Cheer }

    public sealed partial class CharacterRig : Node3D
    {
        public Appearance Appearance { get; private set; }

        /// <summary>Horizontal speed in m/s (drives the gait).</summary>
        public float Speed;
        public bool Grounded = true;
        public float VerticalSpeed;
        public RigPose Pose = RigPose.Normal;
        /// <summary>Gait of a ridden horse 0..1 (bounces the rider).</summary>
        public float RideBounce;
        public float RunSpeed = 7.5f;
        public bool Animate = true;
        /// <summary>No random blinks or glances (galleries, screenshots).</summary>
        public bool Still;

        /// <summary>Vertices and build time of the last Build (for the gallery / budget checks).</summary>
        public int LastVertexCount { get; private set; }
        public double LastBuildMs { get; private set; }

        Node3D body, head, eyes, eyesOpen, eyesClosed, eyesHappy, armL, armR, elbowL, elbowR, legL, legR, kneeL, kneeR, ankleL, ankleR, skirt, back;
        float phase, time, blinkIn = 2f, blinkT, glanceIn = 3f, glanceYaw, glanceT;
        float gait;          // 0 standing .. 1 walking / running (eased, so steps never snap on or off)
        float lastYaw, turnLean;
        readonly Random rnd = new();
        float tw, legX;
        const float HeadLift = 0.016f;
        /// <summary>How far the hips rise above SeatHeight when riding, to sit on top of the saddle.</summary>
        const float RideLift = 0.15f;
        static readonly bool Profile = OS.GetEnvironment("HW_RIG_PROFILE") == "1";

        public void Build(Appearance a)
        {
            var sw = Stopwatch.StartNew();
            int verts = 0;
            Appearance = a.Clone();
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            tw = TorsoW * Mathf.Clamp(a.Build, 0.8f, 1.3f);
            float td = TorsoD * Mathf.Lerp(1f, a.Build, 0.5f);
            legX = 0.085f * Mathf.Clamp(a.Build, 0.8f, 1.3f);
            Scale = Vector3.One * Mathf.Clamp(a.Height, 0.85f, 1.15f);
            var outfit = Outfits.GetOrFirst(a.Outfit);
            var extra = Extras.GetOrFirst(a.Extra);

            MeshInstance3D Mesh(MeshBuilder mb, string name, Node3D parent, bool shadows = true)
            {
                verts += mb.VertexCount;
                if (mb.IsEmpty) return null;
                var mi = mb.ToInstance(name, shadows);
                parent.AddChild(mi);
                return mi;
            }

            body = new Node3D { Name = "Body", Position = new Vector3(0, HipY, 0) };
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
            var tb = new MeshBuilder();
            outfit.Build(tb, a, tw, td);
            tb.Cylinder(new Vector3(0, TorsoH - 0.03f, 0), new Vector3(0, TorsoH + 0.06f, 0), 0.056f, 0.054f, a.SkinC, 14, false, false);
            if (extra.Bone == Bone.Torso) extra.Build(tb, a, tw, td);
            Mark("torso-geo");
            Mesh(tb, "Torso", body);
            Mark("torso-mesh");

            skirt = new Node3D { Name = "Skirt", Position = new Vector3(0, 0.06f, 0) };
            body.AddChild(skirt);
            if (outfit.BuildSkirt != null)
            {
                var sb = new MeshBuilder();
                using (sb.PushXf(new Vector3(0, -0.06f, 0))) outfit.BuildSkirt(sb, a, tw, td);
                Mesh(sb, "SkirtMesh", skirt);
            }
            back = new Node3D { Name = "Back", Position = new Vector3(0, TorsoH - 0.02f, td * 0.5f) };
            body.AddChild(back);
            if (extra.Bone == Bone.Back)
            {
                var bb = new MeshBuilder();
                extra.Build(bb, a, tw, td);
                Mesh(bb, "BackMesh", back);
            }

            // head: pivot at the neck, the head's centre above it
            head = new Node3D { Name = "Head", Position = new Vector3(0, TorsoH, 0), Scale = Vector3.One * Mathf.Clamp(a.HeadSize, 0.85f, 1.2f) };
            body.AddChild(head);
            var center = new Vector3(0, HH + HeadLift, 0);
            var hair = Hair.GetOrFirst(a.Hair);
            var hat = HatOf(a);
            var hb = new MeshBuilder();
            using (hb.PushXf(center))
            {
                HeadShape.Build(hb, a.SkinC);
                Mark("head");
                if (!hair.HidesEars && !hat.Encloses) BuildEars(hb, a);
                if (a.Blush) BuildBlush(hb, a);
                Noses.GetOrFirst(a.Nose).Build(hb, a);
                Mouths.GetOrFirst(a.Mouth).Build(hb, a);
                Brows.GetOrFirst(a.Brows).Build(hb, a);
                Mark("face");
                hair.Build(hb, a);
                Mark("hair");
                hat.Build(hb, a);
                Mark("hat");
                if (extra.Bone == Bone.Head) extra.Build(hb, a, tw, td);
            }
            Mesh(hb, "HeadMesh", head);
            Mark("head-mesh");
            eyes = new Node3D { Name = "Eyes", Position = center + new Vector3(0, EyeY, 0) };
            head.AddChild(eyes);
            Node3D EyeSet(string name, Action<MeshBuilder> build, bool visible)
            {
                var n = new Node3D { Name = name, Visible = visible };
                eyes.AddChild(n);
                var eb = new MeshBuilder();
                using (eb.PushXf(new Vector3(0, -EyeY, 0))) build(eb);
                Mesh(eb, name + "Mesh", n, false);
                return n;
            }
            eyesOpen = EyeSet("Open", eb => Eyes.GetOrFirst(a.Eyes).Build(eb, a), true);
            eyesClosed = EyeSet("Closed", eb => BuildClosedEyes(eb, a, false), false);
            eyesHappy = EyeSet("Happy", eb => BuildClosedEyes(eb, a, true), false);
            Mark("eyes");

            // arms
            (armL, elbowL) = MakeArm(a, outfit, -1, Mesh);
            (armR, elbowR) = MakeArm(a, outfit, 1, Mesh);
            Mark("arms");
            // legs
            (legL, kneeL, ankleL) = MakeLeg(a, outfit, -1, Mesh);
            (legR, kneeR, ankleR) = MakeLeg(a, outfit, 1, Mesh);
            Mark("legs");
            if (prof != null) GD.Print("[rig] " + prof);

            LastVertexCount = verts;
            LastBuildMs = sw.Elapsed.TotalMilliseconds;
        }

        (Node3D Shoulder, Node3D Elbow) MakeArm(Appearance a, OutfitPart outfit, int side, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            var n = new Node3D { Name = side < 0 ? "ArmL" : "ArmR", Position = new Vector3(side * (tw * 0.5f + 0.042f), TorsoH - 0.07f, 0) };
            body.AddChild(n);
            var ub = new MeshBuilder();
            BuildUpperArm(ub, a, outfit, side);
            mesh(ub, "UpperArm", n, true);
            var e = new Node3D { Name = "Elbow", Position = new Vector3(0, -UpperArmLen, 0) };
            n.AddChild(e);
            var fb = new MeshBuilder();
            BuildForearm(fb, a, outfit, side);
            mesh(fb, "Forearm", e, true);
            return (n, e);
        }

        /// <summary>A leg in three parts: hip (thigh), knee (shin), ankle (foot), so steps lift the feet.</summary>
        (Node3D Hip, Node3D Knee, Node3D Ankle) MakeLeg(Appearance a, OutfitPart outfit, int side, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            var hip = new Node3D { Name = side < 0 ? "LegL" : "LegR", Position = new Vector3(side * legX, 0.02f, 0) };
            body.AddChild(hip);
            var tb = new MeshBuilder();
            BuildThigh(tb, a, outfit, side);
            mesh(tb, "Thigh", hip, true);
            var knee = new Node3D { Name = "Knee", Position = new Vector3(0, -ThighLen, 0) };
            hip.AddChild(knee);
            var sb = new MeshBuilder();
            BuildShin(sb, a, outfit, side);
            mesh(sb, "Shin", knee, true);
            var ankle = new Node3D { Name = "Ankle", Position = new Vector3(0, -ShinLen, 0) };
            knee.AddChild(ankle);
            var fb = new MeshBuilder();
            BuildFoot(fb, a, outfit, side);
            mesh(fb, "Foot", ankle, true);
            return (hip, knee, ankle);
        }

        /// <summary>The point riders and carried things attach to (the hips), local to the rig.</summary>
        public float SeatHeight => HipY * Scale.Y;

        public override void _Process(double delta)
        {
            if (!Animate || body == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;
            // light smoothing: the gait itself is already smooth, this only eases pose changes (jump, ride, wave)
            float k = 1f - Mathf.Exp(-dt * 22f);

            // ---- the gait: cadence follows the speed (short chibi legs take quick little steps), walk blends into run
            bool canWalk = Grounded && Pose != RigPose.Ride && Pose != RigPose.Sit;
            float want = canWalk ? Mathf.Clamp(Speed / 0.6f, 0f, 1f) : 0f;
            gait = Mathf.MoveToward(gait, want, dt * (want > gait ? 7f : 5f));
            float run = Mathf.Clamp((Speed - 2.6f) / (RunSpeed - 2.6f), 0f, 1.25f);
            float cadence = 1.55f + Mathf.Clamp(Speed, 0f, 9f) * 0.21f;          // steps cycles per second
            if (gait > 0.001f) phase = (phase + dt * Mathf.Tau * cadence) % Mathf.Tau;
            else phase = 0f;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float run1 = Mathf.Min(run, 1f);
            float thighAmp = Mathf.Lerp(0.42f, 0.8f, run1) * gait;
            float kneeAmp = Mathf.Lerp(0.55f, 1.35f, run1) * gait;
            float armAmp = Mathf.Lerp(0.32f, 0.95f, run1) * gait;

            // per leg: forward swing = positive; the knee folds while the leg swings forward (cos > 0)
            float lL = s * thighAmp, lR = -s * thighAmp;
            float kL = -(Mathf.Max(0f, c) * kneeAmp + 0.08f * gait), kR = -(Mathf.Max(0f, -c) * kneeAmp + 0.08f * gait);
            float aL = -s * armAmp, aR = s * armAmp;
            float aLz = -0.1f - 0.12f * run * gait, aRz = 0.1f + 0.12f * run * gait, lLz = 0, lRz = 0;
            float kLz = 0f, kRz = 0f, fLz = 0f, fRz = 0f;   // knees and ankles bend sideways only when straddling a horse
            // elbows: relaxed at rest, bent more when running and on the forward swing
            float eBase = 0.16f + 0.14f * gait + 0.95f * run1 * gait;
            float eL = eBase + 0.35f * Mathf.Max(0f, aL), eR = eBase + 0.35f * Mathf.Max(0f, aR), eLz = 0f, eRz = 0f;
            // two soft bounces per stride (high as a leg passes under the body), no sharp dips
            float bob = (0.5f + 0.5f * Mathf.Cos(2f * phase)) * Mathf.Lerp(0.022f, 0.05f, run1) * gait;
            float idle = (1f - gait) * Mathf.Sin(time * 2.2f) * 0.004f;
            float bodyY = HipY + bob + idle;
            float bodyPitch = -Mathf.Lerp(0.03f, 0.15f, run1) * gait;
            // lean into turns (from how fast the rig's facing changes)
            float yaw = Rotation.Y;
            float yawRate = Mathf.Wrap(yaw - lastYaw, -Mathf.Pi, Mathf.Pi) / Math.Max(dt, 1e-4f);
            lastYaw = yaw;
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(-yawRate * 0.035f * gait * Mathf.Clamp(Speed / 4f, 0f, 1.5f), -0.22f, 0.22f), 1f - Mathf.Exp(-dt * 8f));
            float bodyRoll = s * 0.035f * gait + turnLean;
            float bodyYaw = s * 0.1f * gait;                 // hips and shoulders twist with the stride
            float headPitch = -bodyPitch * 0.6f, headYaw = -bodyYaw * 0.8f;
            // long skirts swish against the stride and trail a little at speed; capes stream back
            float skX = -0.04f * run1 * gait, skZ = -bodyRoll * 0.6f, skSY = 1f, skSXZ = 1f, skSX = 1f;
            float capeX = -0.06f - (0.25f + 0.35f * run1) * gait - 0.04f * gait * Mathf.Cos(2f * phase);
            bool happy = false;

            if (!Grounded && Pose == RigPose.Normal)
            {
                float up = Mathf.Clamp(VerticalSpeed / 5f, -1f, 1f);
                aL = -0.6f; aR = -0.6f; aLz = -0.9f - up * 0.3f; aRz = 0.9f + up * 0.3f;
                lL = 0.55f; lR = -0.2f; kL = -0.9f; kR = -0.3f;
                eL = 0.45f; eR = 0.45f;
                bodyPitch = -0.05f; bodyRoll = 0f; bodyYaw = 0f;
                capeX = -0.35f + up * 0.25f;
            }

            switch (Pose)
            {
                case RigPose.Ride:
                    // astride the saddle: sitting on top of it (the horse's seat height is its back), thighs out over the
                    // horse's round back, shins hanging down its sides, feet in the stirrups
                    lL = 0.5f; lR = 0.5f; lLz = -1.0f; lRz = 1.0f; kL = -0.45f; kR = -0.45f; kLz = 0.75f; kRz = -0.75f; fLz = 0.3f; fRz = -0.3f;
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
                    lL = 1.5f; lR = 1.5f; kL = -1.5f; kR = -1.5f; aL = 0.35f; aR = 0.35f; eL = 0.75f; eR = 0.75f;
                    bodyY = HipY;
                    // the skirt drapes forward over the lap
                    skSY = 0.6f; skSXZ = 1.25f; skSX = 1.25f; skX = 0.45f; skZ = 0f;
                    break;
                case RigPose.Wave:
                    aRz = 2.45f + Mathf.Sin(time * 11f) * 0.12f; aR = 0.15f;
                    eR = 0.1f; eRz = 0.45f + Mathf.Sin(time * 11f) * 0.4f;
                    headPitch = -0.1f;
                    happy = true;
                    break;
                case RigPose.Cheer:
                    aRz = 2.6f; aLz = -2.6f; aR = 0.1f; aL = 0.1f;
                    eR = 0.1f; eL = 0.1f; eRz = 0.3f + Mathf.Abs(Mathf.Sin(time * 8f)) * 0.3f; eLz = -eRz;
                    bodyY = HipY + Mathf.Abs(Mathf.Sin(time * 8f)) * 0.08f;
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

            // idle glances
            if (gait < 0.05f && Pose == RigPose.Normal && !Still)
            {
                glanceIn -= dt;
                if (glanceIn <= 0) { glanceIn = 2.5f + (float)rnd.NextDouble() * 4f; glanceYaw = ((float)rnd.NextDouble() - 0.5f) * 1.0f; glanceT = 1.4f; }
                if (glanceT > 0) { glanceT -= dt; headYaw = glanceYaw * Mathf.Sin(Mathf.Clamp(glanceT / 1.4f, 0, 1) * Mathf.Pi); }
            }

            Lerp(legL, lL, 0, lLz, k); Lerp(legR, lR, 0, lRz, k);
            Lerp(kneeL, kL, 0, kLz, k); Lerp(kneeR, kR, 0, kRz, k);
            // the feet stay roughly level with the ground (a little toe-off behind the body)
            Lerp(ankleL, -(lL + kL) * 0.85f - Mathf.Max(0f, -s) * 0.25f * gait, 0, fLz, k);
            Lerp(ankleR, -(lR + kR) * 0.85f - Mathf.Max(0f, s) * 0.25f * gait, 0, fRz, k);
            Lerp(armL, aL, 0, aLz, k); Lerp(armR, aR, 0, aRz, k);
            Lerp(elbowL, eL, 0, eLz, k); Lerp(elbowR, eR, 0, eRz, k);
            Lerp(head, headPitch, headYaw, 0, k);
            Lerp(skirt, skX, 0, skZ, k);
            skirt.Scale = skirt.Scale.Lerp(new Vector3(skSX, skSY, skSXZ), k);
            Lerp(back, capeX, 0, -bodyRoll * 0.5f, 1f - Mathf.Exp(-dt * 9f));
            body.Position = body.Position.Lerp(new Vector3(0, bodyY, 0), k);
            body.Rotation = body.Rotation.Lerp(new Vector3(bodyPitch, bodyYaw, bodyRoll), k);

            // blink (closed lids), happy eyes while waving or cheering
            if (!Still)
            {
                blinkIn -= dt;
                if (blinkIn <= 0) { blinkT = 0.13f; blinkIn = 2.5f + (float)rnd.NextDouble() * 3.5f; }
            }
            if (blinkT > 0) blinkT -= dt;
            bool closed = blinkT > 0 && !happy;
            eyesOpen.Visible = !closed && !happy;
            eyesClosed.Visible = closed;
            eyesHappy.Visible = happy;
        }

        static void Lerp(Node3D n, float x, float y, float z, float k) => n.Rotation = n.Rotation.Lerp(new Vector3(x, y, z), k);
    }
}
