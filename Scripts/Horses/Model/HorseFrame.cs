// A horse's bones and how they go (engine-free): a spine of three (loin, croup, chest), a neck of two, the head with its
// ears, a tail of four and four legs of four, jointed as a horse's are (elbow, knee, fetlock; stifle, hock, fetlock), and two
// more that the mane hangs on. Pose works out where each is and how it is turned from the gait (Ambient/Model/Gait.cs) and
// from what else it does: lean into a bend, graze, toss its head, jump, rest a leg. The hooves are put down first and the
// legs reach for them, so a hoof that carries stands still. Metres, y up, the front at -z, x to its right; standing square
// at rest, every bone's turn none. The skin round them is Ambient/AnimalMeshes.HorseSkin.cs. Sketched in
// tools/blender_sketch/horserun.py.
using System;
using System.Numerics;
using Hearthwick.Ambient.Model;

namespace Hearthwick.Horses.Model
{
    public sealed class HorseFrame
    {
        /// <summary>The length of its legs, for the gait: how high its hips are.</summary>
        public const float Leg = 0.94f;

        public const int Loin = 0, Croup = 1, Chest = 2, Neck0 = 3, Neck1 = 4, Head = 5, Tail0 = 6, Leg0 = 10, EarL = 26, EarR = 27, Mane0 = 28, Mane1 = 29, Count = 30;

        // (y, z) of the joints: shoulder or hip, elbow or stifle, knee or hock, fetlock, toe
        public static readonly (float Y, float Z)[] Fore = { (1.02f, -0.47f), (0.80f, -0.41f), (0.475f, -0.445f), (0.15f, -0.45f), (0f, -0.515f) };
        public static readonly (float Y, float Z)[] Hind = { (1.03f, 0.43f), (0.80f, 0.335f), (0.50f, 0.60f), (0.15f, 0.555f), (0f, 0.49f) };
        public const float ForeX = 0.185f, HindX = 0.18f;
        public static readonly (float Y, float Z)[] NeckAt = { (1.24f, -0.56f), (1.52f, -0.75f), (1.85f, -0.965f) };
        public static readonly (float Y, float Z)[] TailAt = { (1.32f, 0.82f), (1.27f, 1.0f), (1.03f, 1.10f), (0.76f, 1.09f), (0.50f, 1.02f) };
        /// <summary>How far the head hangs from the level (radians), as it stands.</summary>
        public const float HeadHang = 0.52f;

        static readonly LegChain foreLeg = Chain(Fore, 0.75f, -1f, -0.16f, 1.55f), hindLeg = Chain(Hind, -1f, 0.12f, -0.25f, 1.35f);
        // (the shoulder blade glides over the ribs, the pelvis tips: this much longer they make a leg)
        const float ForeGlide = 0.075f, HindGlide = 0.045f;

        static LegChain Chain((float Y, float Z)[] j, float c1, float c2, float q0, float q1) =>
            new((j[1].Y - j[0].Y, j[1].Z - j[0].Z), (j[2].Y - j[1].Y, j[2].Z - j[1].Z), (j[3].Y - j[2].Y, j[3].Z - j[2].Z), c1, c2, q0, q1);

        /// <summary>Where every bone's joint is as it stands, and what it hangs on.</summary>
        public static readonly Vector3[] Rest = MakeRest();
        public static readonly int[] Parent = MakeParents();

        static Vector3[] MakeRest()
        {
            var r = new Vector3[Count];
            r[Loin] = new(0, 1.12f, 0); r[Croup] = new(0, 1.12f, 0.2f); r[Chest] = new(0, 1.12f, -0.2f);
            for (int i = 0; i < 3; i++) r[Neck0 + i] = new(0, NeckAt[i].Y, NeckAt[i].Z);
            for (int i = 0; i < 4; i++) r[Tail0 + i] = new(0, TailAt[i].Y, TailAt[i].Z);
            for (int l = 0; l < 4; l++)
            {
                var j = l < 2 ? Fore : Hind; float x = (l % 2 == 0 ? -1f : 1f) * (l < 2 ? ForeX : HindX);
                for (int i = 0; i < 4; i++) r[Leg0 + 4 * l + i] = new(x, j[i].Y, j[i].Z);
            }
            var hang = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -HeadHang);
            r[EarL] = r[Head] + Vector3.Transform(new Vector3(-0.092f, 0.2f, 0.02f), hang);
            r[EarR] = r[Head] + Vector3.Transform(new Vector3(0.092f, 0.2f, 0.02f), hang);
            r[Mane0] = r[Neck0]; r[Mane1] = r[Neck1];
            return r;
        }

        static int[] MakeParents()
        {
            var p = new int[Count];
            p[Loin] = -1; p[Croup] = p[Chest] = Loin; p[Neck0] = Chest; p[Neck1] = Neck0; p[Head] = Neck1; p[Tail0] = Croup;
            for (int i = 1; i < 4; i++) p[Tail0 + i] = Tail0 + i - 1;
            for (int l = 0; l < 4; l++) { p[Leg0 + 4 * l] = l < 2 ? Chest : Croup; for (int i = 1; i < 4; i++) p[Leg0 + 4 * l + i] = Leg0 + 4 * l + i - 1; }
            p[EarL] = p[EarR] = Head; p[Mane0] = Neck0; p[Mane1] = Neck1;
            return p;
        }

        /// <summary>What it is doing, all of it eased by whoever asks. Speed in m/s, Phase the stride's; the rest 0 (not at all) .. 1
        /// or radians, + to its left (turning left, looking left).</summary>
        public struct Motion
        {
            public float Speed, Phase;
            /// <summary>How fast its feet go for a turn on the spot (m/s): the steps without the way.</summary>
            public float Shuffle;
            /// <summary>The lean into a bend and how far the neck bends into it.</summary>
            public float Lean, Bend;
            /// <summary>Its head down at the grass; tossed up in a neigh (its forehand rises with it); nosing about while it does either.</summary>
            public float Graze, Toss, Nose;
            /// <summary>In the air, and the way it goes there: 1 up .. -1 down.</summary>
            public float Air, Rise;
            /// <summary>Resting a hind leg: + the left one, - the right one.</summary>
            public float Ease;
            /// <summary>The tail swung aside, and lifted by the wind of its speed; the ears turned (+ back); breath -1..1.</summary>
            public float TailSwing, TailLag, EarL, EarR, Breath;
            /// <summary>The mane's lift off the neck and how far it streams back (metres).</summary>
            public float ManeUp, ManeBack;
            /// <summary>The ground under each hoof, over the plane it stands on (metres).</summary>
            public float Ground0, Ground1, Ground2, Ground3;
            /// <summary>How far it looks up (radians), while it stands or walks.</summary>
            public float Look;
        }

        /// <summary>Where every joint is and how it is turned from how it stands (model space); how far short each hoof fell.</summary>
        public readonly Vector3[] At = new Vector3[Count];
        public readonly Quaternion[] Turn = new Quaternion[Count];
        public readonly float[] Short = new float[4];
        /// <summary>Where each toe was put.</summary>
        public readonly Vector3[] Toe = new Vector3[4];

        static Quaternion Rx(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, a);
        static Quaternion Ry(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, a);
        static Quaternion Rz(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a);

        void Child(int i, Quaternion turn)
        {
            int p = Parent[i];
            At[i] = At[p] + Vector3.Transform(Rest[i] - Rest[p], Turn[p]);
            Turn[i] = turn;
        }

        public void Pose(in Motion m)
        {
            float speed = MathF.Abs(m.Speed), steps = MathF.Max(speed, m.Shuffle), go = steps < 0.001f ? 0f : speed / steps;
            var g = new Gait(Gait.Of(steps, Leg));
            float ph = m.Phase, ground = 1f - m.Air, still = 1f - g.Go, air = m.Air;
            var b = g.Body(ph);
            float r = g.Run * ground, run = g.Run;
            float ease = MathF.Abs(m.Ease) * still;

            // the trunk
            float y = b.Y * Leg * ground + 0.004f * m.Breath * still - 0.012f * ease - 0.03f * m.Toss;
            float pitch = b.Pitch * ground + 0.3f * m.Toss + 0.24f * air * m.Rise - 0.02f * m.Graze;
            float bend = b.Bend * ground - 0.12f * air * m.Rise * m.Rise;
            var body = Ry(b.Yaw * go) * Rz(m.Lean + b.Roll + 0.035f * m.Ease * still);
            At[Loin] = Rest[Loin] + new Vector3(0, y, 0);
            Turn[Loin] = body * Rx(pitch);
            Child(Croup, body * Rx(pitch + bend));
            float chest = pitch - bend * 0.55f - 0.05f * m.Graze;
            Child(Chest, body * Rx(chest));

            // the neck stretches out as it runs, goes down to the grass, bends into the turn
            float side = m.Bend, nose = m.Nose;
            float n0 = -(0.26f * run + 0.10f * g.Gallop) - b.Nod * ground - 1.02f * m.Graze + 0.34f * m.Toss + 0.6f * m.Look + 0.16f * air * -m.Rise + 0.006f * m.Breath * still;
            float n1 = -0.10f * run + b.Nod * 0.3f * ground - 0.62f * m.Graze + 0.12f * m.Toss + 0.4f * m.Look;
            float hd = 0.20f * run + b.Nod * 0.5f * ground + 0.02f + 0.86f * m.Graze - 0.42f * m.Toss * (1f + 0.35f * nose) - 0.35f * m.Look + 0.05f * nose * m.Graze;
            var q = Turn[Chest] * Ry(side * 0.45f + 0.10f * nose * m.Graze) * Rx(n0);
            Child(Neck0, q);
            q = q * Ry(side * 0.35f + 0.08f * nose * m.Graze) * Rx(n1);
            Child(Neck1, q);
            q = q * Ry(side * 0.25f) * Rz(0.10f * nose * m.Toss) * Rx(hd);
            Child(Head, q);
            Child(EarL, q * Rx(m.EarL)); Child(EarR, q * Rx(m.EarR));
            // (the mane goes along with the neck and lifts off it)
            var off = new Vector3(0, m.ManeUp + 0.6f * m.ManeBack, m.ManeBack);
            Child(Mane0, Turn[Neck0]); At[Mane0] += Vector3.Transform(off * 0.6f, Turn[Neck0]);
            Child(Mane1, Turn[Neck1]); At[Mane1] += Vector3.Transform(off, Turn[Neck1]);

            // the tail: carried out behind at speed, a wave running down it with the stride, swung against a turn
            float gal = g.Gallop, tr = g.Trot;
            float t0 = 0.02f + 0.10f * tr + 0.42f * run + 0.12f * gal + 0.25f * m.Toss + m.TailLag, t1 = 0.03f + 0.10f * tr + 0.30f * run + 0.12f * gal + 0.7f * m.TailLag, t2 = 0.22f * run + 0.5f * m.TailLag, t3 = 0.12f * run;
            q = Turn[Croup];
            for (int j = 0; j < 4; j++)
            {
                float t = (j == 0 ? t0 : 0.75f * (j == 1 ? t1 : j == 2 ? t2 : t3)) - 0.09f * r * MathF.Sin(MathF.Tau * (ph - 0.12f * j)) - 0.03f * tr * MathF.Sin(MathF.Tau * (2f * ph - 0.15f * j));
                q = q * Rz(m.TailSwing * (j == 0 ? 0.35f : 0.5f)) * Rx(-t);
                Child(Tail0 + j, q);
            }

            // the legs: the hooves first
            for (int l = 0; l < 4; l++)
            {
                bool fore = l < 2; int b0 = Leg0 + 4 * l; float s = l % 2 == 0 ? -1f : 1f;
                var J = fore ? Fore : Hind; var chain = fore ? foreLeg : hindLeg;
                var h = g.Foot(l, ph);
                float z = h.Z * go * Leg, up = h.Y * Leg, tip = h.Tip, x = 0f;
                // (one leg forward and one back at the grass; a hind leg at rest on its toe)
                if (fore) z += s * 0.13f * m.Graze * still;
                if (!fore && ease > 0f && s * m.Ease < 0f) { tip += 0.55f * ease; z -= 0.05f * ease; up += 0.012f * ease; }
                if (fore && m.Toss > 0f) { float k = m.Toss; up += (0.30f + 0.06f * s) * k; z -= 0.10f * k; tip += 1.1f * k; }
                if (air > 0f)
                {
                    float a = fore ? up_(m.Rise, 0.40f, 0.38f, 0.10f) : up_(m.Rise, 0.10f, 0.30f, 0.26f), az = fore ? up_(m.Rise, -0.02f, -0.16f, -0.36f) : up_(m.Rise, 0.46f, 0.30f, -0.10f), at = fore ? up_(m.Rise, 1.7f, 1.3f, 0.1f) : up_(m.Rise, 1.0f, 1.3f, 0.6f);
                    a += 0.03f * s; z = Gait.Lerp(z, az, air); up = Gait.Lerp(up, a, air); tip = Gait.Lerp(tip, at, air);
                }
                up += l switch { 0 => m.Ground0, 1 => m.Ground1, 2 => m.Ground2, _ => m.Ground3 } * ground;
                Child(b0, Quaternion.Identity);
                var toe = new Vector3(Rest[b0].X + x, up, J[4].Z + z);
                Toe[l] = toe;
                var past = Rx(-tip);
                var f = toe + Vector3.Transform(new Vector3(0, J[3].Y - J[4].Y, J[3].Z - J[4].Z), past);
                var d = f - At[b0];
                // (the leg's plane leans to where the hoof is)
                float down = MathF.Sqrt(d.X * d.X + d.Y * d.Y);
                var plane = Rz(MathF.Atan2(d.X, -d.Y));
                var (ta, tb, tc, shrt) = chain.Solve(-down, d.Z);
                if (shrt > 0f)
                {
                    float glide = fore ? ForeGlide : HindGlide, len = d.Length();
                    At[b0] += d * (MathF.Min(shrt, glide) / len);
                    shrt = MathF.Max(0f, shrt - glide);
                }
                Turn[b0] = plane * Rx(ta);
                Child(b0 + 1, plane * Rx(tb));
                Child(b0 + 2, plane * Rx(tc));
                Child(b0 + 3, past);
                Short[l] = h.Down && air <= 0f ? shrt : 0f;
            }

            // (its value going up, at the top, coming down)
            static float up_(float rise, float a, float top, float b) => rise > 0f ? Gait.Lerp(top, a, rise) : Gait.Lerp(top, b, -rise);
        }

        // ---- the reins: a strap on either side in the horse's own mesh, bent by bones of their own past the horse's (they only move,
        // they do not turn), from the ring of the bit along the neck to the rider's hand, and the slack between the hands

        /// <summary>The first of the reins' bones (the left one's, from the bit on; then the right one's), how many a side, and all the bones there are.</summary>
        public const int Rein0 = Count, ReinJoints = 8, Bones = Count + 2 * ReinJoints;
        /// <summary>Where the ring of the bit is as it stands (x to either side).</summary>
        public static readonly Vector3 Bit = new(0.146f, 1.616f, -1.278f);
        public readonly Vector3[] Rein = new Vector3[2 * ReinJoints];

        /// <summary>Lays the reins, after Pose: to the hands of who holds them (model space, the left one's x below 0), or over the
        /// neck in front of the saddle when nobody does.</summary>
        public void LayReins(Vector3? left, Vector3? right)
        {
            bool held = left != null && right != null;
            Vector3 Hand(float s) => held ? (s < 0f ? left.Value : right.Value) : Now(Chest, new(s * 0.185f, 1.40f, -0.50f));
            Vector3 l = Hand(-1f), r = Hand(1f), slack = held ? (l + r) * 0.5f - new Vector3(0, 0.13f, 0.03f) : Now(Chest, new(0, 1.535f, -0.43f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f; var hand = i == 0 ? l : r; int at = i * ReinJoints;
                Vector3 bit = Now(Head, new(s * Bit.X, Bit.Y, Bit.Z)), by = Now(Neck1, new(s * 0.195f, 1.55f, -0.84f)), c = 2f * by - (bit + hand) * 0.5f;
                for (int k = 0; k < 6; k++) { float t = k / 5f, u = 1f - t; Rein[at + k] = bit * (u * u) + c * (2f * u * t) + hand * (t * t); }
                Rein[at + 6] = held ? Vector3.Lerp(hand, slack, 0.55f) - new Vector3(0, 0.035f, 0) : Now(Chest, new(s * 0.115f, 1.50f, -0.455f));
                Rein[at + 7] = slack;
            }
        }

        /// <summary>Where the reins' bones are as it stands, lying on its neck.</summary>
        public static readonly Vector3[] ReinRest = MakeReins();
        static Vector3[] MakeReins() { var f = new HorseFrame(); f.Pose(default); f.LayReins(null, null); return f.Rein; }

        /// <summary>Where a point of a bone (given as it stands) is now.</summary>
        public Vector3 Now(int bone, Vector3 p) => At[bone] + Vector3.Transform(p - Rest[bone], Turn[bone]);
    }
}
