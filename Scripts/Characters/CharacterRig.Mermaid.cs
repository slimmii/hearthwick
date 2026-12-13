// The rig as a mermaid: a tail in place of the legs (CharacterParts.Mermaid.cs), one mesh bent by a chain of bones. A wave
// runs down it from the hips to the fluke, faster and wider the faster one swims; the whole body goes along with it a
// little. Hanging still the body is upright and the tail sways under it; swimming it lies along the way it goes, the arms
// by the sides, and racing the arms reach ahead; out of the water (a leap) it follows the arc, head first. Near the floor
// (TailRoom) the tail curls back along the ground instead of going through it.
// The bones' +X swings the tail forward (toward the belly), as the legs' does; +Z to the right.
using System;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>A mermaid's tail in place of the legs (SetMermaid).</summary>
        public bool Mermaid { get; private set; }
        /// <summary>The ground's height over the rig's origin (metres, below it negative; NaN: none near), for the tail to lie on.</summary>
        public float TailRoom = float.NaN;

        /// <summary>The tail's joints (heights under the hips); the last bone carries the fluke's tip.</summary>
        static readonly float[] TailJoints = { 0f, -0.14f, -0.30f, -0.46f, -0.62f, -0.76f, -0.86f, -1.04f, -1.24f };
        const float TailTip = -1.4f;
        Skeleton3D tail;
        Node3D finL, finR;
        float merU, merCurl, merFast, merAir;
        readonly Vector2[] tailAng = new Vector2[TailJoints.Length];   // the bones' bend (x forward, y to the side)

        /// <summary>Grows a tail, or legs again: the rig is built anew.</summary>
        public void SetMermaid(bool on)
        {
            if (Mermaid == on) return;
            Mermaid = on;
            if (Appearance != null) Build(Appearance);
            if (!on) { swimW = Swimming ? 1f : 0f; diveW = Swimming ? diveW : 0f; }
        }

        /// <summary>The two bones a point of the tail follows, by its height.</summary>
        static (int, int, float) TailBind(Vector3 p)
        {
            var j = TailJoints;
            if (p.Y >= 0f) return (0, 0, 1f);
            int i = j.Length - 1;
            while (i > 0 && p.Y > j[i]) i--;
            float end = i + 1 < j.Length ? j[i + 1] : TailTip;
            float t = Mathf.Clamp((j[i] - p.Y) / (j[i] - end), 0f, 1f);
            if (t < 0.5f) return i > 0 ? (i, i - 1, 0.5f + t) : (0, 0, 1f);
            return i + 1 < j.Length ? (i, i + 1, 1.5f - t) : (i, i, 1f);
        }

        void BuildMermaid(Appearance a, float td, Func<MeshBuilder, string, Node3D, bool, MeshInstance3D> mesh)
        {
            float sx = tw / TorsoW, sz = td / TorsoD;
            tail = new Skeleton3D { Name = "Tail" };
            for (int i = 0; i < TailJoints.Length; i++)
            {
                tail.AddBone("tail" + i);
                if (i > 0) tail.SetBoneParent(i, i - 1);
                tail.SetBoneRest(i, new Transform3D(Basis.Identity, new Vector3(0, i == 0 ? 0f : TailJoints[i] - TailJoints[i - 1], 0)));
            }
            tail.ResetBonePoses();
            body.AddChild(tail);
            var b = new MeshBuilder { Bind = TailBind };
            BuildTail(b, a, sx, sz);
            var mi = mesh(b, "TailMesh", tail, true);
            mi.Skeleton = new NodePath("..");
            mi.CustomAabb = new Aabb(new Vector3(-1.5f, -1.6f, -1.5f), new Vector3(3f, 3f, 3f));
            var style = Tails.GetOrFirst(a.Tail);
            Node3D Hip(int side)
            {
                var n = new Node3D { Name = side < 0 ? "FinL" : "FinR", Position = new Vector3(side * HipFin.X * sx, HipFin.Y, HipFin.Z) };
                body.AddChild(n);
                if (style.Side == null) return n;
                var fb = new MeshBuilder(Mat.Fishy(false));
                style.Side(fb, a.FinC, a.FinC.Lerp(Colors.White, 0.45f), side);
                mesh(fb, "FinMesh", n, true);
                return n;
            }
            finL = Hip(-1); finR = Hip(1);
            Array.Clear(tailAng);
        }

        /// <summary>The fluke's tip in the world (a mermaid's "feet").</summary>
        Vector3 FlukePosition => tail.GlobalTransform * (tail.GetBoneGlobalPose(TailJoints.Length - 1) * new Vector3(0, -0.02f, 0));

        /// <summary>The mermaid's pose this frame, the water line at line (rig units; 0 and not swimming: out of the water).</summary>
        Frame MerFrame(float dt, float line, float yawRate)
        {
            bool air = !Swimming && !Grounded;
            swimSpeedS = Mathf.Lerp(swimSpeedS, Speed, 1f - Mathf.Exp(-dt * 3f));
            bool emote = Pose is RigPose.Wave or RigPose.Cheer;
            float m = emote ? 0f : Smooth(swimSpeedS / 1.4f);
            merAir = Mathf.MoveToward(merAir, air ? 1f : 0f, dt * 6f);
            merFast = Mathf.MoveToward(merFast, !emote && swimSpeedS > SwimSpeed * 1.25f ? 1f : 0f, dt * 2.5f);
            swimMove = Mathf.Max(m, merAir);
            SwimStyle = !Swimming ? -1 : m > 0.5f ? 1 : 0;
            SwimSurge = 1f;
            diveW = Mathf.MoveToward(diveW, !Swimming || line > DiveLine ? 1f : 0f, dt * 3f);
            swimLean = Mathf.Lerp(swimLean, Mathf.Clamp(-yawRate * 0.12f, -0.4f, 0.4f), 1f - Mathf.Exp(-dt * 5f));

            // the wave: its turn, the same for the body and the tail, so nothing slips against anything
            merU = (merU + dt * Mathf.Lerp(0.42f, 0.62f + 0.17f * swimSpeedS, m)) % 1f;
            float ph = Mathf.Tau * merU, amp = Mathf.Lerp(0.075f, 0.20f + 0.05f * merFast, m) * (1f - 0.6f * merAir);

            // hanging upright, the hands sculling
            float s = Mathf.Sin(ph), c = Mathf.Cos(ph), deep = Smooth(diveW);
            var hang = new Frame
            {
                ArmR = new(0.45f, -(0.15f + 0.3f * c), 0.55f + 0.08f * s), ElbowR = new(0.75f, 0, 0),
                Body = new(-0.08f + 0.04f * s, 0, 0), Head = new(0.06f, 0, 0),
                HipY = Mathf.Lerp(line - 0.45f, HipY + 0.12f, deep) + 0.025f * c, Cape = -0.3f,
            };
            // swimming: along the way it goes, the arms by the sides; racing, reaching ahead
            float flat = Swimming ? Mathf.Sqrt(Mathf.Max(Speed * Speed - VerticalSpeed * VerticalSpeed, 0f)) : Speed;
            float want = Mathf.Clamp(Mathf.Atan2(VerticalSpeed, Mathf.Max(flat, 0.35f)), -1.35f, 1.35f) * Mathf.Max(m, merAir) * Mathf.Max(deep, merAir);
            divePitch = Mathf.Lerp(divePitch, want, 1f - Mathf.Exp(-dt * Mathf.Lerp(5f, 9f, merAir)));
            float lie = Mathf.Lerp(-1.18f, -1.52f, deep) + divePitch, reach = Smooth(merFast);
            var swim = new Frame
            {
                ArmR = Ang(new(-0.18f + 0.06f * s, 0, 0.3f + 0.06f * c), new(2.95f - 0.05f * s, 0, -0.02f), Mathf.Max(reach, merAir * Mathf.Clamp(0.5f + VerticalSpeed * 0.2f, 0f, 1f))),
                ElbowR = new(0.12f, 0, 0),
                Body = new(lie + (0.055f + 0.03f * reach) * Mathf.Sin(ph + 0.9f), 0, swimLean),
                Head = new(Mathf.Lerp(1.0f, 0.8f, deep) - 0.04f * Mathf.Sin(ph + 0.9f), 0, 0),
                HipY = Mathf.Lerp(line - 0.2f, HipY, deep) + 0.02f * c, HipZ = Mathf.Lerp(0.12f, 0f, deep), Cape = -0.05f,
            };
            hang.MirrorLeft(); swim.MirrorLeft();
            var f = Frame.Mix(hang, swim, Mathf.Max(m, merAir));

            // the tail: an easy S when hanging, the wave over it, bent into turns and over a leap's arc
            int n = TailJoints.Length;
            float go = Mathf.Max(m, merAir);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float ease = (i < 4 ? -0.085f : 0.11f) * (1f - go);
                float x = ease + amp * Mathf.Lerp(0.35f, 1.25f, u) * Mathf.Sin(ph - 0.72f * i) + 0.1f * merAir;
                tailAng[i] = new Vector2(x, swimLean * 0.22f * go + 0.02f * (1f - go) * Mathf.Sin(ph * 1f - 0.6f * i + 1f));
            }
            // over the floor it curls back: just enough that its lowest point rests there
            float curl = 0f;
            if (!float.IsNaN(TailRoom) && merAir < 0.5f)
            {
                float room = f.HipY - TailRoom / Mathf.Max(Scale.Y, 0.01f) - 0.05f;
                if (TailDepth(f.Body.X, 0f) > room)
                {
                    float lo = 0f, hi = 0.6f;
                    for (int k = 0; k < 8; k++) { float mid = (lo + hi) * 0.5f; if (TailDepth(f.Body.X, mid) > room) lo = mid; else hi = mid; }
                    curl = hi;
                }
            }
            merCurl = Mathf.Lerp(merCurl, curl, 1f - Mathf.Exp(-dt * 9f));
            for (int i = 0; i < n; i++)
                tail.SetBonePoseRotation(i, Quaternion.FromEuler(new Vector3(tailAng[i].X - CurlAt(i, merCurl), 0, tailAng[i].Y)));
            // the fins at the hips flutter, laid back along the tail at speed
            float fold = 0.45f * go + 0.12f * Mathf.Sin(ph - 1.2f);
            finR.Rotation = new Vector3(0.12f * Mathf.Sin(ph - 0.5f), 0.1f * c, -fold);
            finL.Rotation = new Vector3(0.12f * Mathf.Sin(ph - 0.5f), -0.1f * c, fold);
            return f;
        }

        /// <summary>How much of a curl each bone takes: the fluke less, so it lies flat on the floor.</summary>
        static float CurlAt(int i, float curl) => curl * (i < 5 ? 1f : 0.35f);

        /// <summary>How far under the hips the tail reaches with the body pitched so and the tail curled so much (rig units).</summary>
        float TailDepth(float pitch, float curl)
        {
            float a = pitch, y = 0f, low = 0f;
            for (int i = 0; i < TailJoints.Length; i++)
            {
                a += tailAng[i].X - CurlAt(i, curl);
                y += Mathf.Cos(a) * (TailJoints[i] - (i + 1 < TailJoints.Length ? TailJoints[i + 1] : TailTip));
                low = Mathf.Max(low, y);
            }
            return low;
        }
    }
}
