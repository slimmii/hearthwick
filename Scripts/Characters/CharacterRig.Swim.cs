// Swimming for the rig: treading water when still, a breaststroke when swimming, a head-up front crawl when sprinting,
// the scramble out of the water onto a ledge, and diving (deeper than a swimmer floats: the body along the way it
// swims, an underwater breaststroke, or hanging upright sculling). Each style is a looping cycle of joint angles (keyframes eased with
// Catmull-Rom, or a formula); CharacterRig blends them by speed and lays the result over its land pose while it is in
// the water. WaterLine places the body: the head and shoulders ride above the surface, the rest is under it.
//
// The angles are the pivots' local Euler angles (radians), given for the right side and mirrored for the left. Arms and
// legs hang down at zero: +X swings them forward, +Z out to the right, +Y (arms) turns them toward the left. The body
// turns Z (roll), then X (pitch), then Y (twist about its own length), so a swimmer lying flat still rolls about its length.
using System;
using Godot;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>The water surface above the rig's origin in metres (NaN when dry). Swimming, the body floats at it (the
        /// player gives the depth it floats at, so its dips and bobs show); wading, it lifts the arms and the knees.</summary>
        public float WaterLine = float.NaN;
        public bool Swimming;
        /// <summary>The usual swimming speed in m/s: the crawl takes over above it.</summary>
        public float SwimSpeed = 2.4f;
        /// <summary>Climbing out of the water onto a ledge: 0..1 through the move (0 when not climbing).</summary>
        public float Climb;
        /// <summary>How fast the swimmer goes at this moment of the stroke, relative to its average: the breaststroke surges
        /// after each kick and slows while the legs draw up.</summary>
        public float SwimSurge { get; private set; } = 1f;
        /// <summary>The stroke now: 0 treading water, 1 breaststroke, 2 crawl (-1 out of the water).</summary>
        public int SwimStyle { get; private set; } = -1;
        /// <summary>Counts the strokes that break the surface (the hands reaching forward); BeatSide says which hand (-1 left,
        /// 1 right, 0 both). For splashes.</summary>
        public int Beat { get; private set; }
        public int BeatSide { get; private set; }

        float swimW, wadeW, climbW, lastClimb, swimSpeedS, swimLean, swimMove;
        float diveW, divePitch;
        /// <summary>The water line (rig units) past which the rig dives (a swimmer floats at about 0.9).</summary>
        const float DiveLine = 1.15f;
        float treadU, breastU, crawlU;

        /// <summary>A hand's position in the world (the middle of the mitten).</summary>
        public Vector3 HandPosition(int side) => (side < 0 ? elbowL : elbowR).GlobalTransform * new Vector3(0, -ForearmLen - 0.03f, 0);
        /// <summary>The mouth's position in the world (where a diver's bubbles come from).</summary>
        public Vector3 MouthPosition => head.GlobalTransform * new Vector3(0, HH * 0.8f, FaceZ * 0.95f);
        /// <summary>Under water as a diver (deeper than a swimmer floats): 0 .. 1.</summary>
        public float Diving => diveW;
        /// <summary>A foot's position in the world (under the ball of the foot; a mermaid's: the fluke).</summary>
        public Vector3 FootPosition(int side) => Mermaid ? FlukePosition : (side < 0 ? ankleL : ankleR).GlobalTransform * new Vector3(0, SoleY, -0.05f);

        /// <summary>One pose: the joint angles and where the hips sit (rig units: HipY above the origin, HipZ behind it).</summary>
        struct Frame
        {
            public Vector3 LegL, LegR, KneeL, KneeR, AnkleL, AnkleR, ArmL, ArmR, ElbowL, ElbowR, Body, Head;
            public float HipY, HipZ, Cape;

            public static Frame Mix(in Frame a, in Frame b, float t) => new()
            {
                LegL = Ang(a.LegL, b.LegL, t), LegR = Ang(a.LegR, b.LegR, t), KneeL = Ang(a.KneeL, b.KneeL, t), KneeR = Ang(a.KneeR, b.KneeR, t),
                AnkleL = Ang(a.AnkleL, b.AnkleL, t), AnkleR = Ang(a.AnkleR, b.AnkleR, t), ArmL = Ang(a.ArmL, b.ArmL, t), ArmR = Ang(a.ArmR, b.ArmR, t),
                ElbowL = Ang(a.ElbowL, b.ElbowL, t), ElbowR = Ang(a.ElbowR, b.ElbowR, t), Body = Ang(a.Body, b.Body, t), Head = Ang(a.Head, b.Head, t),
                HipY = Mathf.Lerp(a.HipY, b.HipY, t), HipZ = Mathf.Lerp(a.HipZ, b.HipZ, t), Cape = Mathf.Lerp(a.Cape, b.Cape, t),
            };

            /// <summary>Copies the right arm and leg to the left, mirrored.</summary>
            public void MirrorLeft()
            {
                ArmL = Mirror(ArmR); ElbowL = Mirror(ElbowR);
                LegL = Mirror(LegR); KneeL = Mirror(KneeR); AnkleL = Mirror(AnkleR);
            }
        }

        /// <summary>The shortest way between two sets of angles (the crawl's arms go right round).</summary>
        static Vector3 Ang(Vector3 a, Vector3 b, float t) => new(Mathf.LerpAngle(a.X, b.X, t), Mathf.LerpAngle(a.Y, b.Y, t), Mathf.LerpAngle(a.Z, b.Z, t));
        static Vector3 Mirror(Vector3 v) => new(v.X, -v.Y, -v.Z);

        /// <summary>A looping track: (u, value) pairs over the 0..1 cycle, the first at u = 0, eased through with Catmull-Rom.</summary>
        static float Track(float u, float[] keys)
        {
            int n = keys.Length / 2, i = n - 1;
            for (int j = 0; j < n; j++)
                if (u < (j + 1 < n ? keys[2 * j + 2] : 1f)) { i = j; break; }
            float u0 = keys[2 * i], u1 = i + 1 < n ? keys[2 * i + 2] : 1f;
            float t = Mathf.Clamp((u - u0) / Mathf.Max(u1 - u0, 1e-4f), 0f, 1f);
            float pre = keys[2 * ((i - 1 + n) % n) + 1], from = keys[2 * i + 1], to = keys[2 * ((i + 1) % n) + 1], post = keys[2 * ((i + 2) % n) + 1];
            return Mathf.CubicInterpolate(from, to, pre, post, t);
        }

        static bool Crossed(float from, float to, float at) => from <= to ? from < at && to >= at : from < at || to >= at;

        // ---- the breaststroke: glide with arms and legs long (0..0.3), the hands sweep out (..0.55) and in under the chin
        // with the shoulders lifting to breathe (..0.72), shoot forward as the heels draw up (..0.88), and the legs whip round
        // and together (..1): the push that carries the next glide
        static readonly float[] BrArmX = { 0f, 2.55f, 0.3f, 2.5f, 0.55f, 2.05f, 0.72f, 1.0f, 0.88f, 2.3f, 0.95f, 2.55f };
        static readonly float[] BrArmZ = { 0f, 0.12f, 0.3f, 0.15f, 0.55f, 0.95f, 0.72f, 0.3f, 0.88f, 0.1f, 0.95f, 0.1f };
        static readonly float[] BrElbow = { 0f, 0.05f, 0.3f, 0.1f, 0.55f, 0.35f, 0.72f, 1.7f, 0.88f, 0.4f, 0.95f, 0.05f };
        static readonly float[] BrLegX = { 0f, 0f, 0.3f, 0f, 0.55f, 0.05f, 0.72f, 0.35f, 0.88f, 0.8f, 0.95f, 0.2f };
        static readonly float[] BrLegZ = { 0f, 0.05f, 0.3f, 0.05f, 0.55f, 0.05f, 0.72f, 0.25f, 0.88f, 0.45f, 0.95f, 0.6f };
        static readonly float[] BrKnee = { 0f, -0.05f, 0.3f, -0.08f, 0.55f, -0.15f, 0.72f, -1.0f, 0.88f, -2.0f, 0.95f, -0.5f };
        static readonly float[] BrAnkle = { 0f, -0.9f, 0.3f, -0.9f, 0.55f, -0.8f, 0.72f, -0.2f, 0.88f, 0.5f, 0.95f, 0f };
        static readonly float[] BrBody = { 0f, -1.1f, 0.3f, -1.1f, 0.55f, -1.0f, 0.72f, -0.82f, 0.88f, -0.95f, 0.95f, -1.08f };
        static readonly float[] BrHip = { 0f, 0f, 0.3f, 0f, 0.55f, 0.01f, 0.72f, 0.045f, 0.88f, 0.02f, 0.95f, -0.01f };
        static readonly float[] BrSurge = { 0f, 1.3f, 0.3f, 1.05f, 0.55f, 0.85f, 0.72f, 1.0f, 0.88f, 0.7f, 0.95f, 1.15f };

        /// <summary>The swimming pose this frame (advancing the strokes), with the water line at line (rig units).</summary>
        Frame SwimFrame(float dt, float line, float yawRate)
        {
            // the style follows a smoothed speed, so the breaststroke's surges don't flicker into the crawl
            swimSpeedS = Mathf.Lerp(swimSpeedS, Speed, 1f - Mathf.Exp(-dt * 1.5f));
            bool emote = Pose is RigPose.Wave or RigPose.Cheer;   // tread water to wave
            float m = emote ? 0f : Smooth(swimSpeedS / 0.8f);
            float c = Smooth((swimSpeedS - SwimSpeed * 1.15f) / (SwimSpeed * 0.3f));
            swimMove = m;
            float pb = breastU, pc = crawlU;
            treadU = (treadU + dt * 0.75f) % 1f;
            breastU = (breastU + dt * (0.5f + 0.22f * swimSpeedS)) % 1f;
            crawlU = (crawlU + dt * (0.55f + 0.17f * swimSpeedS)) % 1f;
            float wb = m * (1f - c), wc = m * c;
            SwimStyle = wc > 0.5f ? 2 : wb > 0.5f ? 1 : 0;
            if (wb > 0.5f && Crossed(pb, breastU, 0.74f)) { Beat++; BeatSide = 0; }
            if (wc > 0.5f && Crossed(pc, crawlU, 0f)) { Beat++; BeatSide = -1; }
            if (wc > 0.5f && Crossed(pc, crawlU, 0.5f)) { Beat++; BeatSide = 1; }
            SwimSurge = Mathf.Lerp(1f, Track(breastU, BrSurge), wb);
            // bank into turns
            swimLean = Mathf.Lerp(swimLean, Mathf.Clamp(-yawRate * 0.12f, -0.35f, 0.35f), 1f - Mathf.Exp(-dt * 5f));
            var f = Frame.Mix(Tread(line), Frame.Mix(Breast(line), Crawl(line), c), m);
            f.Body.Z += swimLean * m;
            // diving: told by the water line (deeper than a swimmer floats) and pitched by the way up or down it swims
            diveW = Mathf.MoveToward(diveW, Smooth((line - DiveLine) / 0.35f), dt * 2.5f);
            if (diveW > 0f)
            {
                float flat = Mathf.Sqrt(Mathf.Max(Speed * Speed - VerticalSpeed * VerticalSpeed, 0f));
                float want = Mathf.Clamp(Mathf.Atan2(VerticalSpeed, Mathf.Max(flat, 0.35f)), -1.15f, 1.15f) * m;
                divePitch = Mathf.Lerp(divePitch, want, 1f - Mathf.Exp(-dt * 4f));
                var d = DiveFrame(m);
                d.Body.Z += swimLean * m;
                f = Frame.Mix(f, d, Smooth(diveW));
            }
            else divePitch = 0f;
            return f;
        }

        // ---- under water: the breaststroke's long pull (the hands sweep out and back to the hips, then glide forward again
        // under the chest) with the frog kick, the body lying along the way it swims
        static readonly float[] DvArmX = { 0f, 2.6f, 0.3f, 2.3f, 0.5f, 0.2f, 0.65f, 0.1f, 0.85f, 1.6f, 0.95f, 2.5f };
        static readonly float[] DvArmZ = { 0f, 0.1f, 0.3f, 0.9f, 0.5f, 0.3f, 0.65f, 0.15f, 0.85f, 0.05f, 0.95f, 0.08f };
        static readonly float[] DvElbow = { 0f, 0.05f, 0.3f, 0.35f, 0.5f, 0.8f, 0.65f, 0.15f, 0.85f, 1.4f, 0.95f, 0.15f };

        /// <summary>Diving: swimming (m 1), the body along the way it goes, pitched up or down (divePitch), the face looking
        /// ahead; hanging still (m 0), upright and sculling, legs pedalling slowly. The hips stay where they stand.</summary>
        Frame DiveFrame(float m)
        {
            float u = breastU;
            var f = new Frame
            {
                ArmR = new(Track(u, DvArmX), 0, Track(u, DvArmZ)), ElbowR = new(Track(u, DvElbow), 0, 0),
                LegR = new(Track(u, BrLegX), 0, Track(u, BrLegZ)), KneeR = new(Track(u, BrKnee), 0, 0), AnkleR = new(Track(u, BrAnkle), 0, 0),
                Body = new(-1.52f + divePitch, 0, 0), Head = new(0.75f, 0, 0),
                HipY = HipY, HipZ = 0f, Cape = 0f,
            };
            f.MirrorLeft();
            var hang = Tread(HipY + 0.45f);
            hang.Body.X = -0.3f;
            hang.Head = new(0.1f, 0, 0);
            return Frame.Mix(hang, f, m);
        }

        /// <summary>Treading water: upright, sculling (forearms forward under the surface, the hands sweeping apart and
        /// together), legs pedalling round little circles, bobbing with the push.</summary>
        Frame Tread(float line)
        {
            float a = Mathf.Tau * treadU, s = Mathf.Sin(a), c = Mathf.Cos(a);
            float lp = time * Mathf.Tau * 0.9f, sl = Mathf.Sin(lp), cl = Mathf.Cos(lp);
            var f = new Frame
            {
                ArmR = new(0.8f, -(0.2f + 0.3f * s), 0.3f), ElbowR = new(1.0f, 0, 0),
                LegR = new(0.5f + 0.35f * sl, 0, 0.12f), KneeR = new(-(1.0f + 0.45f * cl), 0, 0), AnkleR = new(-0.35f, 0, 0),
                Body = new(-0.12f + 0.03f * s, 0, 0),
                HipY = line - 0.45f + 0.02f * c, HipZ = 0f, Cape = -0.3f,
            };
            f.MirrorLeft();
            // the other leg pedals half a turn behind
            f.LegL = new(0.5f - 0.35f * sl, 0, -0.12f); f.KneeL = new(-(1.0f - 0.45f * cl), 0, 0);
            f.Head = new(-f.Body.X * 0.8f + 0.04f, 0, 0);
            return f;
        }

        /// <summary>Breaststroke, leaning forward with the head up out of the water.</summary>
        Frame Breast(float line)
        {
            float u = breastU, bp = Track(u, BrBody);
            var f = new Frame
            {
                ArmR = new(Track(u, BrArmX), 0, Track(u, BrArmZ)), ElbowR = new(Track(u, BrElbow), 0, 0),
                LegR = new(Track(u, BrLegX), 0, Track(u, BrLegZ)), KneeR = new(Track(u, BrKnee), 0, 0), AnkleR = new(Track(u, BrAnkle), 0, 0),
                Body = new(bp, 0, 0), Head = new(-bp - 0.12f, 0, 0),
                HipY = line - 0.28f + Track(u, BrHip), HipZ = 0.12f, Cape = -0.05f,
            };
            f.MirrorLeft();
            return f;
        }

        /// <summary>A head-up front crawl: lying flat, the arms wheeling over in turn (pulling under the body, recovering
        /// over the water with the elbow bent), rolling toward the pulling arm, three flutter kicks per stroke.</summary>
        Frame Crawl(float line)
        {
            float tl = crawlU, tr = (crawlU + 0.5f) % 1f;
            float roll = -0.45f * Mathf.Sin(Mathf.Tau * crawlU);
            float k = Mathf.Tau * (crawlU * 3f % 1f), ks = Mathf.Sin(k), kc = Mathf.Cos(k);
            var f = new Frame
            {
                ArmR = CrawlArm(tr), ElbowR = new(CrawlElbow(tr), 0, 0),
                ArmL = Mirror(CrawlArm(tl)), ElbowL = new(CrawlElbow(tl), 0, 0),
                LegR = new(0.22f * ks, 0, 0.04f), KneeR = new(-0.12f - 0.25f * (0.5f + 0.5f * kc), 0, 0), AnkleR = new(-1.0f, 0, 0),
                LegL = new(-0.22f * ks, 0, -0.04f), KneeL = new(-0.12f - 0.25f * (0.5f - 0.5f * kc), 0, 0), AnkleL = new(-1.0f, 0, 0),
                Body = new(-1.3f, roll, 0),
                // the face stays forward and level while the body rolls under it
                Head = new(1.15f, -roll * 0.9f, 0),
                HipY = line - 0.15f + 0.01f * Mathf.Cos(Mathf.Tau * 2f * crawlU), HipZ = 0.2f, Cape = 0f,
            };
            return f;
        }

        /// <summary>One crawl arm (right side) through its stroke: in the water ahead at 0, pulling down under the body to the
        /// hip (..0.6), then lifted out and swung forward over the water, a little out to the side.</summary>
        static Vector3 CrawlArm(float t)
        {
            if (t < 0.6f)
            {
                float p = t / 0.6f;
                return new Vector3(Mathf.Pi * (1f - Smooth(p)), 0, 0.12f * Mathf.Sin(Mathf.Pi * p));
            }
            float r = (t - 0.6f) / 0.4f;
            return new Vector3(-Mathf.Pi * Smooth(r), 0, 0.5f * Mathf.Sin(Mathf.Pi * r));
        }

        static float CrawlElbow(float t) => t < 0.6f ? 0.2f + 0.55f * Mathf.Sin(Mathf.Pi * t / 0.6f) : 0.2f + 1.1f * Mathf.Sin(Mathf.Pi * (t - 0.6f) / 0.4f);

        /// <summary>Climbing out onto a ledge (t 0..1, while the player carries the body up and over): the hands go up onto
        /// it and press down past the hips as the body comes up, leaning over; a knee comes up onto the ledge, then the other.</summary>
        static Frame ClimbFrame(float t)
        {
            float pull = Smooth(t / 0.55f), lift = Mathf.Sin(Mathf.Pi * Mathf.Clamp(t / 0.6f, 0f, 1f));
            float knee1 = Mathf.Sin(Mathf.Pi * Mathf.Clamp((t - 0.35f) / 0.5f, 0f, 1f));
            float knee2 = Mathf.Sin(Mathf.Pi * Mathf.Clamp((t - 0.55f) / 0.45f, 0f, 1f));
            var f = new Frame
            {
                ArmR = new(Mathf.Lerp(2.4f, 0.1f, pull), 0, 0.25f), ElbowR = new(0.2f + 1.1f * lift, 0, 0),
                LegR = new(-0.2f + 1.2f * knee2, 0, 0.06f), KneeR = new(-0.4f - 1.2f * knee2, 0, 0),
                Body = new(-0.15f - 0.5f * lift, 0, 0), Head = new(0.25f * lift, 0, 0),
                HipY = HipY, HipZ = 0f, Cape = -0.2f,
            };
            f.AnkleR = new(-(f.LegR.X + f.KneeR.X) * 0.85f, 0, 0);
            f.MirrorLeft();
            f.LegL = new(-0.2f + 1.7f * knee1, 0, -0.06f); f.KneeL = new(-0.4f - 1.6f * knee1, 0, 0);
            f.AnkleL = new(-(f.LegL.X + f.KneeL.X) * 0.85f, 0, 0);
            return f;
        }
    }
}
