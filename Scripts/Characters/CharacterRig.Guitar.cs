// Playing the guitar (RigPose.Guitar: sitting, Campfire/GuitarFeature.cs). The guitar lies across the lap at GuitarAt, a
// place fixed to the hips (Body), so whoever draws it puts it there (BodyTransform * GuitarAt) and the rig puts the hands
// on it: the left round its neck, sliding along it with the chord (GuitarFret), the right over the strings by the sound
// hole, picking (GuitarPick: a pulse at each note, GuitarString: on which string). The arms reach their spots by a small
// solve (GuitarArm): the shoulder's three turns and the elbow's bend that bring the hand there, the shoulder kept near
// a relaxed pose so the elbows hang out and down; a few steps a frame from last frame's answer.
using Godot;
using static Hearthwick.Characters.CharacterParts;

namespace Hearthwick.Characters
{
    public sealed partial class CharacterRig
    {
        /// <summary>Playing the guitar: where the left hand is along the neck (0 at the head .. 1 toward the body), how
        /// fresh the last pluck is (1 just now .. 0), and which string it was (0 low E .. 5 high e).</summary>
        public float GuitarFret, GuitarPick;
        public int GuitarString = 3;

        /// <summary>The guitar on the lap, in the hips' frame (the guitar's own: x along it with the neck toward -x, y across,
        /// face toward -z; Campfire/GuitarMeshes.cs): turned so the neck rises to the left and comes forward a little.</summary>
        public static Transform3D GuitarAt = GuitarHold(new Vector3(0.07f, 0.16f, -0.2f), -0.25f, -0.4f, 0.1f, 1.2f);
        /// <summary>A guitar at `at`, its neck turned forward by `yaw`, raised by `roll` (negative: to the left, up) and its
        /// face tipped up by `tilt`, `size` times as big as it is built (MCP guitar_play's `hold` tries others). The hands'
        /// spots go with it.</summary>
        public static Transform3D GuitarHold(Vector3 at, float yaw, float roll, float tilt, float size = 1f) =>
            new(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Back, roll) * new Basis(Vector3.Right, tilt) * Basis.FromScale(Vector3.One * size), at);
        /// <summary>Where the hands go, in the guitar's frame: round the neck (along x from GuitarNeck by GuitarFret) and
        /// over the strings by the sound hole.</summary>
        static readonly Vector3 GuitarNeckFrom = new(-0.36f, -0.03f, -0.012f), GuitarNeckTo = new(-0.24f, -0.03f, -0.012f), GuitarStrum = new(0.0f, 0.0f, -0.075f);

        /// <summary>The hips' place in the world (the guitar sits at BodyTransform * GuitarAt).</summary>
        public Transform3D BodyTransform => body?.GlobalTransform ?? GlobalTransform;

        Vector4 ikL = new(0.9f, 0.3f, 0.2f, 1.2f), ikR = new(0.9f, -0.3f, -0.2f, 1.2f);
        const float HandReach = ForearmLen + 0.035f;

        Vector3 HandFk(int side, Vector4 p)
        {
            var sh = (side < 0 ? armL : armR).Position;
            var arm = Basis.FromEuler(new Vector3(p.X, p.Y, p.Z));
            var fore = Basis.FromEuler(new Vector3(p.W, 0, 0));
            return sh + arm * (new Vector3(0, -UpperArmLen, 0) + fore * new Vector3(0, -HandReach, 0));
        }

        /// <summary>The arm's turns (x, y, z) and elbow bend that bring this hand to its spot on the guitar.</summary>
        (float, float, float, float) GuitarArm(int side, float dt)
        {
            Vector3 target;
            if (side < 0) target = GuitarAt * GuitarNeckFrom.Lerp(GuitarNeckTo, Mathf.Clamp(GuitarFret, 0f, 1f));
            else
            {
                // the picking hand: a little flick in toward the plucked string and back
                float pick = Mathf.Clamp(GuitarPick, 0f, 1f);
                var at = GuitarStrum + new Vector3(0.006f * Mathf.Sin(time * 1.7f), (GuitarString - 2.5f) * 0.006f - 0.012f * pick, 0.012f * pick);
                target = GuitarAt * at;
            }
            // relaxed: the upper arm forward and a little out, the elbow out (not into the body)
            var rest = side < 0 ? new Vector4(0.8f, 0.25f, -0.35f, 1.3f) : new Vector4(0.8f, -0.25f, 0.35f, 1.3f);
            return ReachArm(side, target, rest);
        }

        /// <summary>The arm's turns (x, y, z) and elbow bend that bring this hand to a point in the hips' frame (Body's
        /// own), kept near a relaxed pose: the guitar's spots, an oar's handle (RigPose.Row).</summary>
        (float, float, float, float) ReachArm(int side, Vector3 target, Vector4 rest)
        {
            var p = side < 0 ? ikL : ikR;
            const float Reg = 0.02f, H = 1e-3f;
            for (int it = 0; it < 6; it++)
            {
                // damped least squares on (hand - target) and a pull toward the relaxed pose
                var r = HandFk(side, p) - target;
                var J = new Vector3[4];
                for (int k = 0; k < 4; k++)
                {
                    var q = p; q[k] += H;
                    J[k] = (HandFk(side, q) - HandFk(side, p)) / H;
                }
                // normal equations, 4x4: (J^T J + Reg I) dp = -(J^T r + Reg (p - rest))
                var A = new float[4, 5];
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 4; j++) A[i, j] = J[i].Dot(J[j]) + (i == j ? Reg : 0f);
                    A[i, 4] = -(J[i].Dot(r) + Reg * (p[i] - rest[i]));
                }
                if (!Solve4(A, out var dp)) break;
                p += dp;
                p.W = Mathf.Clamp(p.W, 0.05f, 2.5f);
            }
            if (side < 0) ikL = p; else ikR = p;
            return (p.X, p.Y, p.Z, p.W);
        }

        static bool Solve4(float[,] a, out Vector4 x)
        {
            x = Vector4.Zero;
            for (int c = 0; c < 4; c++)
            {
                int piv = c;
                for (int r = c + 1; r < 4; r++) if (Mathf.Abs(a[r, c]) > Mathf.Abs(a[piv, c])) piv = r;
                if (Mathf.Abs(a[piv, c]) < 1e-9f) return false;
                if (piv != c) for (int k = 0; k < 5; k++) (a[c, k], a[piv, k]) = (a[piv, k], a[c, k]);
                for (int r = 0; r < 4; r++)
                {
                    if (r == c) continue;
                    float f = a[r, c] / a[c, c];
                    for (int k = c; k < 5; k++) a[r, k] -= f * a[c, k];
                }
            }
            x = new Vector4(a[0, 4] / a[0, 0], a[1, 4] / a[1, 1], a[2, 4] / a[2, 2], a[3, 4] / a[3, 3]);
            return true;
        }
    }
}
