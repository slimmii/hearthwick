// How a four-legged animal stands and goes in the game: its body and legs in one mesh bent by the bones of its BeastFrame
// (Model/BeastFrame.cs), its head and tail on nodes that ride its chest and its croup. The animal says how fast it goes and
// where (GoOn), puts its body where it is (Body's place and turn: with the stride, lying down, up on its hind legs) and may tell its feet
// where to be (Lie, Aim); Reach then has the legs reach for the ground. A foot that carries stands still on it.
using System;
using Godot;
using Hearthwick.Ambient.Model;
using Hearthwick.Art;
using NQ = System.Numerics.Quaternion;
using NV = System.Numerics.Vector3;

namespace Hearthwick.Ambient
{
    internal sealed class BeastRig
    {
        public readonly BeastPlan Plan;
        public readonly BeastFrame Frame;
        /// <summary>The trunk's place (its middle), and what rides its chest and its croup (their children's places are given as
        /// in the body mesh).</summary>
        public readonly Node3D Body, Fore, Aft;
        public readonly BoneMesh Mesh;

        /// <summary>How its stride moves its trunk now (Model/Gait.cs).</summary>
        public Gait.Trunk Trunk => Frame.Trunk;
        /// <summary>How much it goes at all (0 stands .. 1), and how much of that is a canter or a gallop.</summary>
        public float Going => Frame.Gait.Go;
        public float Run => Frame.Gait.Run;

        public BeastRig(Node3D root, BeastPlan plan, Mesh skin)
        {
            Plan = plan;
            Frame = new BeastFrame(plan);
            Body = new Node3D { Name = "Body", Position = new Vector3(0, plan.Body, 0) };
            root.AddChild(Body);
            Body.AddChild(Fore = new Node3D { Name = "Fore" });
            Body.AddChild(Aft = new Node3D { Name = "Aft" });
            Span<Vector3> rest = stackalloc Vector3[BeastFrame.Count];
            for (int i = 0; i < rest.Length; i++) rest[i] = G(plan.Rest[i]) - new Vector3(0, plan.Body, 0);
            float b = plan.Body;
            Mesh = new BoneMesh { Name = "BodyMesh", CastShadow = GeometryInstance3D.ShadowCastingSetting.On }.Setup(skin, rest, new Aabb(new Vector3(-b, -0.6f * b, -1.8f * b), new Vector3(2f * b, 3.4f * b, 3.6f * b)));
            root.AddChild(Mesh);
            Go(0f, 0f, 0f, 1f);
            Reach();
        }

        static Vector3 G(NV v) => new(v.X, v.Y, v.Z);
        static NV N(Vector3 v) => new(v.X, v.Y, v.Z);

        float yawWas = float.NaN, turning, slope, slopeTo, sampledYaw;
        Vector3 sampled = new(float.NaN, 0, 0);

        /// <summary>Its stride goes on, at speed (m/s), drawn scale times its size, and it stands along the ground (ground: how high it
        /// is at (x, z); null: level) with a foot on what is under it. Gives how far it stands nose up (radians, steepest at most;
        /// flat 0..1: half as much, lying down).</summary>
        public float GoOn(float dt, float speed, float yaw, Vector3 at, float scale, Func<float, float, float> ground, float steepest = 0.5f, float flat = 0f)
        {
            if (dt > 0f)
            {
                float turn = float.IsNaN(yawWas) ? 0f : Mathf.AngleDifference(yawWas, yaw) / dt;
                turning = Mathf.Lerp(turning, Mathf.Clamp(turn, -4f, 4f), 1f - Mathf.Exp(-dt * 8f));
                yawWas = yaw;
            }
            Go(dt, speed, turning, scale);
            // (the ground is asked only where it has moved on)
            if (float.IsNaN(sampled.X) || sampled.DistanceSquaredTo(at) > 0.0009f || Mathf.Abs(sampledYaw - yaw) > 0.03f)
            {
                sampled = at; sampledYaw = yaw;
                float mid = ground?.Invoke(at.X, at.Z) ?? float.NaN;
                Vector3 f = new(-Mathf.Sin(yaw), 0, -Mathf.Cos(yaw)), r = new(-f.Z, 0, f.X);
                bool level = !(Mathf.Abs(at.Y - mid) < 0.35f);      // (on something that is not the ground)
                Span<float> h = stackalloc float[4];
                float zf = -Plan.Fore[4].Z * scale, zh = Plan.Hind[4].Z * scale;
                for (int l = 0; l < 4; l++)
                {
                    var p = at + f * (l < 2 ? zf : -zh) + r * (Plan.X(l) * scale);
                    h[l] = level ? 0f : ground(p.X, p.Z) - mid;
                    if (float.IsNaN(h[l])) h[l] = 0f;
                }
                slopeTo = Mathf.Clamp(Mathf.Atan2((h[0] + h[1] - h[2] - h[3]) * 0.5f, zf + zh), -steepest, steepest);
                float t = Mathf.Tan(slopeTo);
                for (int l = 0; l < 4; l++) Frame.Ground[l] = Mathf.Clamp((h[l] - t * (l < 2 ? zf : -zh)) / scale, -0.12f * Plan.Leg, 0.3f * Plan.Leg);
            }
            slope = Mathf.Lerp(slope, slopeTo * (1f - 0.5f * flat), dt > 0f ? 1f - Mathf.Exp(-dt * 8f) : 0f);
            return slope;
        }

        /// <summary>Its stride goes on: at speed (m/s), turning so fast (radians a second), drawn scale times its size.</summary>
        void Go(float dt, float speed, float turn, float scale)
        {
            Frame.Step(speed, Mathf.Min(Mathf.Abs(turn) * Plan.Hind[0].Z * scale, 0.6f) * 1.4f, dt, scale);
            for (int l = 0; l < 4; l++) Frame.Aims[l].Weight = 0f;
        }

        /// <summary>A foot goes there instead of where it was going, by k: over the ground, or held along with the body (then toe is as
        /// it stands, and the body has to be where it goes already).</summary>
        public void Aim(int leg, Vector3 toe, float tip, float k, bool held = false)
        {
            if (k <= 0f) return;
            if (held) toe = Body.Transform * (toe - new Vector3(0, Plan.Body, 0));
            ref var a = ref Frame.Aims[leg];
            float was = a.Weight * (1f - k), w = was + k;
            a = new() { Toe = (a.Toe * was + N(toe) * k) / w, Tip = (a.Tip * was + tip * k) / w, Held = (a.Held * was + (held ? k : 0f)) / w, Weight = w };
        }

        /// <summary>Where a foot stands: `on` metres before (-z) its place, up over the ground.</summary>
        public Vector3 Stand(int leg, float on = 0f, float up = 0f) => new(Plan.X(leg), up, Plan.Joints(leg)[4].Z - on);

        /// <summary>Lying down, k of the way: the forelegs folded back under it, the hind legs forward. The body goes down first and the
        /// feet come in after it.</summary>
        public void Lie(float k)
        {
            if (k <= 0f) return;
            float w = Gait.Step((k - 0.25f) / 0.75f), L = Plan.Leg;
            for (int l = 0; l < 4; l++) Aim(l, l < 2 ? Stand(l, -0.55f * L, 0.02f * L) : Stand(l, 0.6f * L), l < 2 ? 1.5f : 0f, w);
        }

        /// <summary>The body where the stride has it, or lying (rest 0..1) with its middle so high; the forehand goes down first and
        /// comes up last.</summary>
        public void Carry(float rest, float lie, float time)
        {
            var t = Trunk;
            float up = 1f - rest, still = up * (1f - Going);
            Body.Position = new Vector3(0, Mathf.Lerp(Plan.Body + t.Y, lie, rest) + Mathf.Sin(time * 1.7f) * 0.004f * Plan.Leg, 0);
            Body.Rotation = new Vector3(t.Pitch * up - 0.16f * Mathf.Sin(Mathf.Pi * rest), t.Yaw * up, t.Roll * up + still * 0.014f * Mathf.Sin(time * 0.47f));
        }

        /// <summary>The legs reach for where the feet are to be, from where the body is now; back: bent so far (null: as the stride
        /// has it).</summary>
        public void Reach(float? back = null)
        {
            float bend = back ?? Trunk.Bend;
            var q = Body.Quaternion;
            Frame.Pose(N(Body.Position), new NQ(q.X, q.Y, q.Z, q.W), bend);
            for (int i = 0; i < BeastFrame.Count; i++)
            {
                var r = Frame.Turn[i];
                Mesh.Place(i, new Transform3D(new Basis(new Quaternion(r.X, r.Y, r.Z, r.W)), G(Frame.At[i])));
            }
            // (what rides the chest and the croup turns about their joints)
            Fore.Transform = About(Plan.Fore[0].Z * 0.45f, -0.55f * bend);
            Aft.Transform = About(Plan.Hind[0].Z * 0.45f, bend);
            static Transform3D About(float z, float a) { var b = new Basis(Vector3.Right, a); var at = new Vector3(0, 0, z); return new Transform3D(b, at - b * at); }
        }
    }
}
