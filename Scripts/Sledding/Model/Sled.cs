// How a sled goes (engine-free): a point on the snow with runners. Down a slope it gains speed, air and snow hold it back; the runners bite, so it goes
// where it points and slides out only when it is turned hard; lying flat it is faster and steers less, feet in the snow brake it. Where the ground
// falls away under it, at the lip of a ramp, it flies. Beside the run the snow is deep. The player's sled, Ansgar's and Liv's all go by this (Step), on the
// ground as it lies there: the heights and the ramps on them.
using System;
using Hearthwick.World;

namespace Hearthwick.Sledding.Model
{
    /// <summary>What the rider does: steers (-1 left .. 1 right), lies flat (or pushes off, standing still), brakes.</summary>
    public readonly record struct SledInput(float Steer, bool Flat, bool Brake);

    public sealed class Sled
    {
        public const float Gravity = 9.81f;
        /// <summary>Nobody goes faster (m/s).</summary>
        public const float Most = 30f;
        /// <summary>What a pair of flags gives (m/s).</summary>
        public const float Push = 2.2f;
        /// <summary>One pushes off with the hands till it goes this fast.</summary>
        const float Off = 9f;
        /// <summary>Half as long as a sled is, half as wide; nearer than this two of them bump.</summary>
        public const float HalfL = 0.62f, HalfW = 0.3f, Bump = 1.05f;

        public float X, Y, Z, Yaw;
        public float VX, VY, VZ;
        public bool InAir;
        /// <summary>How long it has been in the air, how hard it came down last (m/s), and how much it slides sideways now (m/s, to the right).</summary>
        public float AirTime, Landed, Slide;
        /// <summary>How well it runs (1: as the player's); less: more of the air and the snow holds it.</summary>
        public float Waxed = 1f;
        /// <summary>Where on the run it is.</summary>
        public float S, D;
        /// <summary>The slope under it along the way it points and across (radians: nose up, right side up), for whoever draws it.</summary>
        public float Pitch, Roll;
        public float Speed => MathF.Sqrt(VX * VX + VZ * VZ);

        readonly SledRun run;
        readonly Heightfield hf;
        public Sled(SledRun run, Heightfield hf) { this.run = run; this.hf = hf; }

        /// <summary>The snow (and what stands on it to go over) under a point. The ground is known every two metres only: it is smoothed over a runner's length.</summary>
        public float Ground(float x, float z)
        {
            const float r = 0.9f;
            float g = (hf.Height(x, z) * 2f + hf.Height(x - r, z) + hf.Height(x + r, z) + hf.Height(x, z - r) + hf.Height(x, z + r)) / 6f;
            if (run.Ramps.Count > 0 && run.Find(new P2(x, z), out float s, out float d)) g += run.RampAt(s, d);
            return g;
        }

        /// <summary>The snow alone (the slope of a ramp is its own, or its lip would count as a cliff).</summary>
        float Snow(float x, float z)
        {
            const float r = 0.9f;
            return (hf.Height(x, z) * 2f + hf.Height(x - r, z) + hf.Height(x + r, z) + hf.Height(x, z - r) + hf.Height(x, z + r)) / 6f;
        }

        /// <summary>Puts it down on the run, standing still and looking down it.</summary>
        public void Place(float s, float d)
        {
            var p = run.At(s, d);
            X = p.X; Z = p.Z; Yaw = run.Yaw(s); Y = Ground(X, Z);
            VX = VY = VZ = 0f; InAir = false; AirTime = Landed = Slide = 0f; S = s; D = d;
            Tilt(1f);
        }

        /// <summary>A push the way it goes (a pair of flags).</summary>
        public void Shove(float by)
        {
            float fx = -MathF.Sin(Yaw), fz = -MathF.Cos(Yaw);
            VX += fx * by; VZ += fz * by;
        }

        /// <summary>Another one is in the way: out of each other.</summary>
        public void Bounce(float x, float z)
        {
            float dx = X - x, dz = Z - z, d = MathF.Sqrt(dx * dx + dz * dz);
            if (d >= Bump || d < 1e-4f) return;
            dx /= d; dz /= d;
            float into = -(VX * dx + VZ * dz);
            X += dx * (Bump - d) * 0.5f; Z += dz * (Bump - d) * 0.5f;
            float back = MathF.Max(0f, MathF.Min(into, 3f)) * 0.6f + 0.5f;
            VX += dx * back; VZ += dz * back;
        }

        public void Step(SledInput i, float dt)
        {
            Landed = 0f;
            float fx = -MathF.Sin(Yaw), fz = -MathF.Cos(Yaw), rx = -fz, rz = fx;
            float v = VX * fx + VZ * fz, side = VX * rx + VZ * rz;
            float steer = Math.Clamp(i.Steer, -1f, 1f);
            if (InAir)
            {
                AirTime += dt;
                Yaw -= steer * 0.55f * dt;
                VY -= Gravity * dt;
                Move(dt);
                float g = Ground(X, Z);
                if (Y > g) { Tilt(1f - MathF.Exp(-2f * dt)); return; }
                // down again: what it falls faster than the slope does is the thump
                var (ax, az) = Slope();
                Landed = MathF.Max(0.01f, VX * ax + VZ * az - VY);
                float keep = 1f - Math.Clamp((Landed - 5f) * 0.035f, 0f, 0.35f);
                VX *= keep; VZ *= keep;
                Y = g; InAir = false; AirTime = 0f;
                VY = VX * ax + VZ * az;
                return;
            }
            var (gx, gz) = Slope();
            float steep = 1f + gx * gx + gz * gz;
            // down the slope, held by the snow and the air
            VX -= Gravity * gx / steep * dt; VZ -= Gravity * gz / steep * dt;
            bool deep = MathF.Abs(D) > SledRun.Edge + 1f || S > run.Length + SledRun.Outrun + 4f;
            float speed = MathF.Sqrt(VX * VX + VZ * VZ);
            float flat = i.Flat && v > 4f ? 1f : 0f;
            float held = (deep ? 1.9f : 0.34f) + speed * speed * ((deep ? 0.02f : 0.0039f) - 0.0009f * flat) / Waxed + (i.Brake ? 5.2f : 0f) + MathF.Min(2.2f, MathF.Abs(side) * 0.55f);
            // (past the finish the snow is loose: it comes to a stop there by itself)
            if (S > run.Length) held += 2.6f + 0.06f * speed;
            float left = MathF.Max(0f, speed - held * dt);
            if (speed > 1e-4f) { VX *= left / speed; VZ *= left / speed; }
            // (pushing off with the hands, at the start or where one got stuck)
            if (i.Flat && v < Off) { float off = 7.5f * (1f - v / (Off + 1f)); VX += fx * off * dt; VZ += fz * off * dt; }
            v = VX * fx + VZ * fz; side = VX * rx + VZ * rz;
            // the runners turn it, and bite
            float turn = steer * (1.5f - 0.42f * Math.Clamp(speed / 22f, 0f, 1f)) * (1f - 0.35f * flat) * Math.Clamp(speed / 2.5f, 0.25f, 1f);
            Yaw -= turn * dt;
            float bite = MathF.Exp(-4.2f * dt), lost = side * (1f - bite);
            VX -= rx * lost; VZ -= rz * lost;
            // (what it slid is mostly speed the new way: a curve costs little)
            if (v > 0f) { float back = MathF.Abs(lost) * MathF.Min(1f, MathF.Abs(side) / MathF.Max(1f, v)) * 0.5f; VX += fx * back; VZ += fz * back; }
            Slide = side * bite;
            speed = MathF.Sqrt(VX * VX + VZ * VZ);
            if (speed > Most) { VX *= Most / speed; VZ *= Most / speed; }
            float was = VY;
            VY = was - Gravity * dt;
            Move(dt);
            float ground = Ground(X, Z);
            var (bx, bz) = Slope();
            float follow = VX * bx + VZ * bz;
            // the ground falls away under it faster than it falls itself: it flies
            if (Y - ground > 0.25f || Y - ground > 0.03f && was - follow > 2.4f) { InAir = true; AirTime = 0f; VY = was; return; }
            Y = ground; VY = follow;
            // (up against rock: back off it)
            if (bx * bx + bz * bz > 1.2f)
            {
                float l = MathF.Sqrt(bx * bx + bz * bz), into = (VX * bx + VZ * bz) / l;
                if (into > 0f) { VX -= bx / l * into * 1.3f; VZ -= bz / l * into * 1.3f; VY = 0f; }
            }
            Tilt(1f - MathF.Exp(-14f * dt));
        }

        void Move(float dt)
        {
            X += VX * dt; Z += VZ * dt; Y += VY * dt;
            if (run.Find(new P2(X, Z), out float s, out float d)) { S = s; D = d; } else D = 99f;
        }

        (float X, float Z) Slope()
        {
            const float r = 0.6f;
            float gx = (Snow(X + r, Z) - Snow(X - r, Z)) / (2f * r), gz = (Snow(X, Z + r) - Snow(X, Z - r)) / (2f * r);
            float up = run.RampSlope(S, D);
            if (up > 0f) { var d = run.Dir(S); gx += d.X * up; gz += d.Z * up; }
            return (gx, gz);
        }

        void Tilt(float by)
        {
            float fx = -MathF.Sin(Yaw), fz = -MathF.Cos(Yaw);
            float pitch, roll;
            if (InAir) { pitch = MathF.Atan2(VY, MathF.Max(4f, Speed)) * 0.6f; roll = 0f; }
            else { var (gx, gz) = Slope(); pitch = MathF.Atan(gx * fx + gz * fz); roll = MathF.Atan(gx * -fz + gz * fx); }
            Pitch += (pitch - Pitch) * by; Roll += (roll - Roll) * by;
        }
    }
}
