// The bones of the farm animals, the goat, the polar bear and the dog, and how they go (engine-free): a trunk that bends at the
// loin (croup and chest) and four legs of four bones, jointed as an animal's are (shoulder, elbow, knee, fetlock; hip, stifle,
// hock, fetlock). A BeastPlan is where one kind's joints are as it stands and how thick its legs are (AnimalMeshes.Limbs.cs
// shapes them by it). Whoever moves an animal says where its trunk is; the feet go where the gait (Gait.cs) puts them, or
// where they are told to (Aims: lying down, sitting, swimming), and the legs fold to reach them. The horse has a frame of its
// own (Horses/Model/HorseFrame.cs). Sketched in tools/blender_sketch/beastgait.py.
using System;
using System.Numerics;

namespace Hearthwick.Ambient.Model
{
    /// <summary>Metres, y up from the ground, the front at -z; everything as it stands.</summary>
    public sealed class BeastPlan
    {
        /// <summary>The middle of its body (the origin of its body's mesh).</summary>
        public readonly float Body;
        /// <summary>(y, z) of the joints: shoulder or hip, elbow or stifle, knee or hock, fetlock, toe.</summary>
        public readonly (float Y, float Z)[] Fore, Hind;
        /// <summary>How far out the fore and the hind legs stand.</summary>
        public readonly float ForeX, HindX;
        /// <summary>A leg's half widths: inside the trunk, at the shoulder or hip, the upper arm, the elbow, the forearm, the knee,
        /// the cannon, the fetlock and over the foot.</summary>
        public readonly float[] ForeW, HindW;
        /// <summary>How far its back bends when it runs (1: as a horse's); how soon it breaks into a trot (more than 1: sooner than
        /// legs of its length would).</summary>
        public readonly float Flex, Lively;
        public readonly LegChain ForeLeg, HindLeg;
        /// <summary>Where every bone's joint is.</summary>
        public readonly Vector3[] Rest = new Vector3[BeastFrame.Count];

        /// <summary>The length of its legs, for the gait.</summary>
        public float Leg => Hind[0].Y;

        public BeastPlan(float body, (float, float)[] fore, (float, float)[] hind, float foreX, float hindX, float[] foreW, float[] hindW, float flex = 1f, float lively = 1f)
        {
            Body = body; Fore = fore; Hind = hind; ForeX = foreX; HindX = hindX; ForeW = foreW; HindW = hindW; Flex = flex; Lively = lively;
            ForeLeg = Chain(Fore, 0.75f, -1f, -0.12f, 1.75f); HindLeg = Chain(Hind, -1f, 0.12f, -0.2f, 1.5f);
            Rest[BeastFrame.Loin] = new(0, body, 0); Rest[BeastFrame.Croup] = new(0, body, Hind[0].Z * 0.45f); Rest[BeastFrame.Chest] = new(0, body, Fore[0].Z * 0.45f);
            for (int l = 0; l < 4; l++)
                for (int i = 0; i < 4; i++) { var j = Joints(l)[i]; Rest[BeastFrame.Leg0 + 4 * l + i] = new(X(l), j.Y, j.Z); }
        }

        static LegChain Chain((float Y, float Z)[] j, float c1, float c2, float q0, float q1) =>
            new((j[1].Y - j[0].Y, j[1].Z - j[0].Z), (j[2].Y - j[1].Y, j[2].Z - j[1].Z), (j[3].Y - j[2].Y, j[3].Z - j[2].Z), c1, c2, q0, q1);

        public (float Y, float Z)[] Joints(int leg) => leg < 2 ? Fore : Hind;
        public float X(int leg) => (leg % 2 == 0 ? -1f : 1f) * (leg < 2 ? ForeX : HindX);

        public static readonly BeastPlan Cow = new(0.92f,
            new[] { (0.86f, -0.46f), (0.63f, -0.385f), (0.36f, -0.425f), (0.12f, -0.425f), (0f, -0.47f) }, new[] { (0.88f, 0.42f), (0.65f, 0.33f), (0.39f, 0.53f), (0.12f, 0.485f), (0f, 0.44f) }, 0.225f, 0.225f,
            new[] { 0.10f, 0.15f, 0.155f, 0.125f, 0.098f, 0.104f, 0.078f, 0.094f, 0.094f }, new[] { 0.10f, 0.155f, 0.155f, 0.132f, 0.10f, 0.092f, 0.076f, 0.094f, 0.094f }, 1f, 1.15f);
        public static readonly BeastPlan Sheep = new(0.54f,
            new[] { (0.47f, -0.25f), (0.345f, -0.20f), (0.20f, -0.225f), (0.07f, -0.225f), (0f, -0.25f) }, new[] { (0.48f, 0.25f), (0.36f, 0.19f), (0.215f, 0.315f), (0.07f, 0.285f), (0f, 0.26f) }, 0.165f, 0.165f,
            new[] { 0.06f, 0.08f, 0.08f, 0.066f, 0.05f, 0.055f, 0.043f, 0.053f, 0.053f }, new[] { 0.06f, 0.085f, 0.085f, 0.07f, 0.052f, 0.05f, 0.043f, 0.053f, 0.053f }, 1f, 1.5f);
        public static readonly BeastPlan Pig = new(0.42f,
            new[] { (0.34f, -0.25f), (0.24f, -0.21f), (0.145f, -0.23f), (0.055f, -0.23f), (0f, -0.25f) }, new[] { (0.36f, 0.25f), (0.26f, 0.19f), (0.165f, 0.295f), (0.055f, 0.265f), (0f, 0.245f) }, 0.16f, 0.16f,
            new[] { 0.06f, 0.085f, 0.085f, 0.072f, 0.06f, 0.06f, 0.052f, 0.058f, 0.058f }, new[] { 0.06f, 0.095f, 0.095f, 0.08f, 0.06f, 0.058f, 0.052f, 0.058f, 0.058f }, 1f, 1.5f);
        public static readonly BeastPlan Goat = new(0.62f,
            new[] { (0.55f, -0.28f), (0.40f, -0.225f), (0.24f, -0.25f), (0.08f, -0.25f), (0f, -0.28f) }, new[] { (0.57f, 0.27f), (0.425f, 0.20f), (0.26f, 0.34f), (0.08f, 0.30f), (0f, 0.27f) }, 0.15f, 0.15f,
            new[] { 0.07f, 0.10f, 0.10f, 0.08f, 0.058f, 0.06f, 0.046f, 0.058f, 0.058f }, new[] { 0.07f, 0.105f, 0.105f, 0.085f, 0.06f, 0.056f, 0.046f, 0.058f, 0.058f }, 1.2f, 1.3f);
        public static readonly BeastPlan Bear = new(0.80f,
            new[] { (0.70f, -0.42f), (0.46f, -0.34f), (0.215f, -0.385f), (0.075f, -0.385f), (0f, -0.44f) }, new[] { (0.72f, 0.42f), (0.47f, 0.31f), (0.21f, 0.46f), (0.075f, 0.425f), (0f, 0.36f) }, 0.23f, 0.235f,
            new[] { 0.12f, 0.165f, 0.165f, 0.15f, 0.13f, 0.125f, 0.115f, 0.12f, 0.12f }, new[] { 0.12f, 0.175f, 0.175f, 0.155f, 0.13f, 0.12f, 0.11f, 0.12f, 0.12f }, 1.3f, 1.1f);
        public static readonly BeastPlan Dog = new(0.35f,
            new[] { (0.35f, -0.20f), (0.22f, -0.155f), (0.095f, -0.185f), (0.042f, -0.19f), (0f, -0.215f) }, new[] { (0.355f, 0.19f), (0.235f, 0.13f), (0.125f, 0.255f), (0.042f, 0.215f), (0f, 0.185f) }, 0.10f, 0.10f,
            new[] { 0.045f, 0.066f, 0.068f, 0.056f, 0.046f, 0.045f, 0.04f, 0.046f, 0.046f }, new[] { 0.045f, 0.072f, 0.076f, 0.062f, 0.044f, 0.040f, 0.036f, 0.044f, 0.044f }, 1.6f, 1f);
        public static readonly (string Name, BeastPlan Plan)[] All = { ("cow", Cow), ("sheep", Sheep), ("pig", Pig), ("goat", Goat), ("bear", Bear), ("dog", Dog) };
    }

    public sealed class BeastFrame
    {
        public const int Loin = 0, Croup = 1, Chest = 2, Leg0 = 3, Count = 19;

        public readonly BeastPlan Plan;
        public BeastFrame(BeastPlan plan) => Plan = plan;

        /// <summary>Where its stride is (0..1), the gait it goes in and how that moves its trunk (Trunk.Y in metres).</summary>
        public float Phase;
        public Gait Gait { get; private set; } = new(0f);
        public Gait.Trunk Trunk { get; private set; }
        float go = 1f;

        /// <summary>A foot told where to be instead of where the gait puts it: its toe, and how far it is tipped onto it (radians);
        /// Weight 0 (the gait's) .. 1. Held 0..1: how much it turns with the trunk instead of standing flat.</summary>
        public struct Aim
        {
            public Vector3 Toe;
            public float Tip, Weight, Held;
        }
        public readonly Aim[] Aims = new Aim[4];
        /// <summary>The ground under each foot, over the plane it stands on (metres).</summary>
        public readonly float[] Ground = new float[4];

        /// <summary>Where every joint is and how it is turned from how it stands; how far short of its place each carrying foot
        /// fell.</summary>
        public readonly Vector3[] At = new Vector3[Count];
        public readonly Quaternion[] Turn = new Quaternion[Count];
        public readonly float[] Short = new float[4];
        public readonly Vector3[] Toe = new Vector3[4];

        /// <summary>Goes on for dt seconds at speed (m/s), an animal drawn scale times its size; shuffle: how fast its feet go for a
        /// turn on the spot (m/s).</summary>
        public void Step(float speed, float shuffle, float dt, float scale = 1f)
        {
            speed = MathF.Abs(speed);
            float steps = MathF.Max(speed, shuffle), leg = Plan.Leg * scale;
            go = steps < 0.001f ? 0f : speed / steps;
            Gait = new Gait(Gait.Of(steps, leg) * Plan.Lively);
            float rate = steps < 0.02f ? Gait.Duty / 2.2f * MathF.Sqrt(Gait.G / leg) : steps * Gait.Duty / (Gait.Reach * leg);
            Phase += rate * dt;
            Phase -= MathF.Floor(Phase);
            var t = Gait.Body(Phase);
            Trunk = t with { Y = t.Y * Plan.Leg, Bend = t.Bend * Plan.Flex, Yaw = t.Yaw * go };
        }

        static Quaternion Rx(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, a);
        static Quaternion Rz(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a);

        /// <summary>Poses it with its trunk's middle at `at`, turned so, its back bent (+ rounded, the legs gathered under it).</summary>
        public void Pose(Vector3 at, Quaternion turn, float bend)
        {
            var R = Plan.Rest;
            At[Loin] = at; Turn[Loin] = turn;
            At[Croup] = at + Vector3.Transform(R[Croup] - R[Loin], turn); Turn[Croup] = turn * Rx(bend);
            At[Chest] = at + Vector3.Transform(R[Chest] - R[Loin], turn); Turn[Chest] = turn * Rx(-0.55f * bend);
            float glide = 0.08f * Plan.Leg;
            for (int l = 0; l < 4; l++)
            {
                bool fore = l < 2; int b = Leg0 + 4 * l, p = fore ? Chest : Croup;
                var J = Plan.Joints(l);
                var h = Gait.Foot(l, Phase);
                var toe = new Vector3(R[b].X, h.Y * Plan.Leg + Ground[l], J[4].Z + h.Z * go * Plan.Leg);
                float tip = h.Tip;
                ref var aim = ref Aims[l];
                var stand = Quaternion.Identity;
                if (aim.Weight > 0f)
                {
                    if (aim.Held > 0f) stand = Quaternion.Slerp(stand, turn, aim.Weight * aim.Held);
                    toe = Vector3.Lerp(toe, aim.Toe, aim.Weight);
                    tip = Gait.Lerp(tip, aim.Tip, aim.Weight);
                }
                Toe[l] = toe;
                var past = stand * Rx(-tip);
                var fetlock = toe + Vector3.Transform(new Vector3(0, J[3].Y - J[4].Y, J[3].Z - J[4].Z), past);
                At[b] = At[p] + Vector3.Transform(R[b] - R[p], Turn[p]);
                // the leg folds in a plane of its own, which leans out to where the foot is (in the trunk's frame)
                var inv = Quaternion.Conjugate(turn);
                var d = Vector3.Transform(fetlock - At[b], inv);
                float down = MathF.Sqrt(d.X * d.X + d.Y * d.Y), lean = d.Y < 0f ? MathF.Atan2(d.X, -d.Y) : 0f;
                if (d.Y > 0f) down = -d.Y;
                var (ta, tb, tc, shrt) = (fore ? Plan.ForeLeg : Plan.HindLeg).Solve(-down, d.Z);
                if (shrt > 0f)
                {
                    float len = d.Length();
                    At[b] += (fetlock - At[b]) * (MathF.Min(shrt, glide) / len);
                    shrt = MathF.Max(0f, shrt - glide);
                }
                var plane = turn * Rz(lean);
                Turn[b] = plane * Rx(ta);
                Turn[b + 1] = plane * Rx(tb);
                Turn[b + 2] = plane * Rx(tc);
                for (int i = 1; i < 4; i++) At[b + i] = At[b + i - 1] + Vector3.Transform(R[b + i] - R[b + i - 1], Turn[b + i - 1]);
                Turn[b + 3] = past;
                Short[l] = h.Down && aim.Weight <= 0f ? shrt : 0f;
            }
        }
    }
}
