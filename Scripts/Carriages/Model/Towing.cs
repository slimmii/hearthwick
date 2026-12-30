// How a carriage goes after its horse (engine-free). The shafts lie along the horse's flanks, so the front axle is held
// straight behind it but for a little play; the body's rear axle follows the front one as a trailer does (each point heads for
// the one that pulls it), and does not fold up against it. All of it follows from where the horse is, so every game works it
// out from its own copy of the horse and nothing is sent. The wheels turn by the way they have gone.
using System;
using Hearthwick.World;

namespace Hearthwick.Carriages.Model
{
    public sealed class Towing
    {
        /// <summary>The play the shafts have at the horse's flanks, and how far the front axle turns under the body (radians).</summary>
        public const float Play = 0.17f, Lock = 1.25f;
        /// <summary>A horse that is somewhere else at once (metres in a step) has its carriage straight behind it.</summary>
        const float Snap = 4f;

        public readonly CarriageKind Kind;
        /// <summary>The front axle's middle and the rear one's; the way either looks (yaw).</summary>
        public P2 Front, Rear;
        public float ForeYaw, Yaw;
        /// <summary>How far the wheels have rolled (metres), in front and behind, left and right.</summary>
        public float FrontL, FrontR, RearL, RearR;
        P2 was;
        bool any;

        public Towing(CarriageKind k) { Kind = k; }

        public static P2 Dir(float yaw) => new(-MathF.Sin(yaw), -MathF.Cos(yaw));
        public static float YawOf(P2 d) => MathF.Atan2(-d.X, -d.Z);
        static float Wrap(float a) { a %= MathF.Tau; return a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a; }

        /// <summary>Stands there, its rear axle at a point, looking along yaw.</summary>
        public void Put(P2 rear, float yaw)
        {
            Rear = rear; Yaw = ForeYaw = yaw;
            Front = rear + Dir(yaw) * Kind.Base;
            any = false;
        }

        /// <summary>Straight behind a horse.</summary>
        public void Behind(P2 horse, float yaw)
        {
            Put(horse - Dir(yaw) * Kind.ToHorse, yaw);
            was = horse; any = true;
        }

        /// <summary>Where a horse stands to be put before it, as it stands now.</summary>
        public P2 Stand => Front + Dir(Yaw) * CarriageKind.Reach;

        /// <summary>The horse has come to a point, looking along yaw.</summary>
        public void Step(P2 horse, float yaw)
        {
            if (!any) { was = horse; any = true; }
            if ((horse - was).Length > Snap) { Behind(horse, yaw); return; }
            bool back = (horse - was).Dot(Dir(yaw)) < -1e-5f;
            float moved = (horse - was).Length;
            was = horse;

            var oldF = Front; float oldFy = ForeYaw;
            float off = Math.Clamp(Wrap(YawOf(horse - Front) - yaw), -Play, Play);
            // (pushed backward an axle folds away from the line; whoever drives keeps it straight)
            if (back) off *= MathF.Exp(-moved * 2f);
            ForeYaw = Wrap(yaw + off);
            Front = horse - Dir(ForeYaw) * CarriageKind.Reach;
            Roll(Front - oldF, ForeYaw, Wrap(ForeYaw - oldFy), Kind.TrackF, ref FrontL, ref FrontR);

            if (Kind.TwoWheels) { Rear = Front; Yaw = ForeYaw; RearL = FrontL; RearR = FrontR; return; }
            var oldR = Rear; float oldY = Yaw;
            float bend = Math.Clamp(Wrap(YawOf(Front - Rear) - ForeYaw), -Lock, Lock);
            if (back) bend *= MathF.Exp(-moved * 1.2f);
            Yaw = Wrap(ForeYaw + bend);
            Rear = Front - Dir(Yaw) * Kind.Base;
            Roll(Rear - oldR, Yaw, Wrap(Yaw - oldY), Kind.TrackR, ref RearL, ref RearR);
        }

        static void Roll(P2 d, float yaw, float turned, float track, ref float left, ref float right)
        {
            // (turning left the right wheel goes the longer way)
            float on = d.Dot(Dir(yaw));
            left += on - turned * track; right += on + turned * track;
        }

        /// <summary>How fast a horse turns with it at a speed (radians a second): hardly on the spot, or the shafts sweep it aside.</summary>
        public static float Turn(float speed) => MathF.Min(1.3f, 0.4f + MathF.Abs(speed) / 6.5f);

        /// <summary>As it is, to go back to (a step it had no room for).</summary>
        public (P2, P2, float, float, P2, bool, float, float, float, float) Now => (Front, Rear, ForeYaw, Yaw, was, any, FrontL, FrontR, RearL, RearR);
        public void Back((P2, P2, float, float, P2, bool, float, float, float, float) s) => (Front, Rear, ForeYaw, Yaw, was, any, FrontL, FrontR, RearL, RearR) = s;
    }
}
