// This player's own ride down in a race: on their place behind the start gate, counted down, and then on the sled, which goes by Model/Sled.cs. They steer with
// left and right, forward pushes off and lies flat, back brakes. The player is carried (PlayerCharacter.Carried) where the sled is; how they sit on it is the
// rig's (RigPose.Sled, SledFlat), which is all the others get of it. Stepped by the feature, every frame: nothing of it goes by the physics.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Sledding.Model;
using Hearthwick.World;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.Sledding
{
    public sealed class SledRace
    {
        /// <summary>So much later than it begins the start is: a breath, then 3, 2, 1 (s).</summary>
        public const float CountIn = 3.8f;
        /// <summary>So long past the finish one sits on at most.</summary>
        const float CoastFor = 9f;
        /// <summary>So much nearer the camera is than when one walks (m).</summary>
        const float Near = -2.1f;
        static readonly HashSet<string> keys = new() { GameInput.Left, GameInput.Right, GameInput.Forward, GameInput.Back, GameInput.Interact };

        readonly SleddingFeature feature;
        readonly GameWorld world;
        readonly SledRun run;
        readonly bool had;
        readonly float fov;
        readonly Vector3 stood;
        public readonly SledView Race;
        public readonly Sled Sled;
        public int Next, Flags;
        /// <summary>Their time once they are down (hundredths; 0: not yet).</summary>
        public int Time { get; private set; }
        /// <summary>The player lies flat, or brakes, now; the longest flight (s).</summary>
        public bool Flat { get; private set; }
        public bool Brakes { get; private set; }
        public float Flew { get; private set; }
        /// <summary>Ridden by the tools: how well (0: by the keys).</summary>
        public float Auto;
        public bool Over { get; private set; }
        float past, offT, yaw, pitch, pull = Near, bumpT;

        PlayerCharacter P => world.Player;
        public SledKind Kind => Race.Kind;
        public bool Down => Time > 0;

        public SledRace(SleddingFeature f, GameWorld w, SledRun r, SledView race, int lane)
        {
            (feature, world, run, Race) = (f, w, r, race);
            Sled = new Sled(r, w.HF);
            var (ls, ld) = SledRival.Lane(lane);
            Sled.Place(SledKinds.StartOf(race.Kind, r) + ls, ld);
            var p = P;
            stood = p.GlobalPosition;
            p.Teleport(At, Sled.Yaw);
            had = p.ControlsEnabled || f.Lifting;
            p.ControlsEnabled = false;
            p.Carried = Carry; p.CarriedAs = Look;
            GameInput.Only = keys;
            fov = w.Cam?.Camera?.Fov ?? 60f;
            yaw = Sled.Yaw; pitch = CamPitch;
            if (w.Cam != null) { w.Cam.Yaw = yaw; w.Cam.Pitch = pitch; w.Cam.Snap(); }
            Look();
        }

        Vector3 At => new(Sled.X, Sled.Y, Sled.Z);
        Vector3 Carry(Vector3 _) => At;
        float CamPitch => 0.2f - Mathf.Clamp(Sled.Pitch, -0.7f, 0.2f) * 0.85f;

        void Look()
        {
            var p = P;
            p.Facing = Sled.Yaw;
            p.Velocity = new Vector3(Sled.VX, Sled.VY, Sled.VZ);
            p.Rig.Rotation = new Vector3(0f, Sled.Yaw, 0f);
            p.Rig.Pose = Flat && !Down ? RigPose.SledFlat : RigPose.Sled;
            p.Rig.Speed = Sled.Speed; p.Rig.VerticalSpeed = Sled.VY; p.Rig.Grounded = !Sled.InAir;
            p.Rig.SledTilt = new Vector2(Sled.Pitch, Sled.Roll);
        }

        /// <summary>No more of it: everything as it was, and the player on their feet (where they stood before, if they never started).</summary>
        public void End(bool back = false)
        {
            if (Over) return;
            Over = true;
            var p = P;
            if (GameInput.Only == keys) GameInput.Only = null;
            if (p.Carried == (Func<Vector3, Vector3>)Carry)
            {
                p.Carried = null; p.CarriedAs = null;
                p.Velocity = Vector3.Zero;
                p.ControlsEnabled = had;
                // (off it to the side)
                var side = new Vector3(Mathf.Cos(Sled.Yaw), 0f, -Mathf.Sin(Sled.Yaw)) * 0.75f;
                var at = back ? stood : At + side;
                if (!back) at.Y = Mathf.Max(at.Y, world.Terrain.HeightAt(at)) + 0.08f;
                p.GlobalPosition = at;
            }
            if (p.Rig.Pose is RigPose.Sled or RigPose.SledFlat) p.Rig.Pose = RigPose.Normal;
            p.Rig.SledTilt = Vector2.Zero;
            if (world.Cam is { } cam) { cam.Pull = 0f; if (cam.Camera != null) cam.Camera.Fov = fov; cam.Pitch = Mathf.Clamp(cam.Pitch, 0.1f, 0.5f); }
        }

        /// <summary>A frame: dt seconds, the race's clock at T (0 is the start).</summary>
        public void Step(float dt)
        {
            if (Over) return;
            var p = P;
            if (p.Fainted || p.Riding != null || p.Spirit != null || p.Carried != (Func<Vector3, Vector3>)Carry) { feature.Lost(this, null); return; }
            if (Race.T > 0f) Ride(Mathf.Min(dt, Race.T));
            if (Over) return;
            p.GlobalPosition = At;
            Look();
            Film(dt);
        }

        void Ride(float dt)
        {
            bool heard = !GameInput.Typing;
            SledInput i;
            if (Auto > 0f) i = SledRival.Drive(Sled, run, Race.Flags, Next, Auto, (1f - Auto) * 7f * Noise.Fbm(Race.T / 2.6f, feature.MyNet * 0.37f, 5, 2));
            else i = heard ? new SledInput(Input.GetAxis(Names.Of(GameInput.Left), Names.Of(GameInput.Right)), Input.IsActionPressed(Names.Of(GameInput.Forward)), Input.IsActionPressed(Names.Of(GameInput.Back))) : default;
            if (Down) i = new SledInput(i.Steer, false, i.Brake || past > 2.5f);
            (Flat, Brakes) = (i.Flat, i.Brake);
            // (as fine as Ansgar's and Liv's own steps)
            int n = Math.Clamp(Mathf.CeilToInt(dt * 60f - 0.01f), 1, 12);
            float h = dt / n, t = Race.T - dt, hit = 0f;
            for (int k = 0; k < n; k++)
            {
                float was = Sled.S;
                Sled.Step(i, h);
                t += h;
                hit = Mathf.Max(hit, Sled.Landed); Flew = Mathf.Max(Flew, Sled.AirTime);
                int next = Next;
                if (!Down && SledRival.Took(Race.Flags, ref Next, was, Sled)) { Flags++; Sled.Shove(Sled.Push); feature.TookFlags(Next - 1); }
                else if (Next != next) feature.MissedFlags(Next - 1);
                if (!Down && Sled.S >= run.Length)
                {
                    Time = Math.Max(1, (int)MathF.Round(100f * (t - h * Math.Clamp((Sled.S - run.Length) / MathF.Max(1e-3f, Sled.S - was), 0f, 1f))));
                    feature.Finish(this);
                }
            }
            if (hit > 1.5f) feature.Landed(Mathf.Clamp(hit / 9f, 0.15f, 1f));
            Bump(dt);
            if (Down) { past += dt; if (past > CoastFor || past > 1f && Sled.Speed < 0.5f) feature.Ended(this); return; }
            // (over the bank: back onto the run, or the race is lost in the deep snow)
            offT = Mathf.Abs(Sled.D) > SledRun.Edge + 2.5f && !Sled.InAir ? offT + dt : 0f;
            if (offT > 1.6f) { offT = 0f; Sled.Place(Mathf.Clamp(Sled.S, 0f, run.Length - 2f), 0f); Sled.Shove(3f); feature.PulledBack(); }
        }

        /// <summary>The others on the run: nobody rides through anybody.</summary>
        void Bump(float dt)
        {
            bumpT -= dt;
            float x = Sled.X, z = Sled.Z;
            foreach (var o in SharedWorld.Others) if (o.Rig?.Pose is RigPose.Sled or RigPose.SledFlat) { var g = o.Ground; if (Mathf.Abs(g.Y - Sled.Y) < 1.2f) Sled.Bounce(g.X, g.Z); }
            if (Race.Rides is { IsCompletedSuccessfully: true } r)
                foreach (var ride in r.Result) { var m = ride.At(Race.T); if (Mathf.Abs(m.Y - Sled.Y) < 1.2f) Sled.Bounce(m.X, m.Z); }
            if ((x != Sled.X || z != Sled.Z) && bumpT <= 0f) { bumpT = 0.5f; feature.Bumped(); }
        }

        /// <summary>The view: behind and over the sled, farther and wider the faster it goes, looking down the slope with it.</summary>
        void Film(float dt)
        {
            if (world.Cam is not { } cam) return;
            float v = Mathf.Clamp((Sled.Speed - 6f) / 20f, 0f, 1f);
            // (where it goes, more than where it points)
            float way = Sled.Speed > 3f ? Mathf.LerpAngle(Sled.Yaw, Mathf.Atan2(-Sled.VX, -Sled.VZ), 0.4f) : Sled.Yaw;
            yaw = Mathf.LerpAngle(yaw, way, 1f - Mathf.Exp(-dt * 5.5f));
            pitch = Mathf.Lerp(pitch, Sled.InAir ? Mathf.Min(pitch, 0.5f) : CamPitch, 1f - Mathf.Exp(-dt * 3.5f));
            pull = Mathf.Lerp(pull, Near + 1.1f * v, 1f - Mathf.Exp(-dt * 2.5f));
            cam.Yaw = yaw; cam.Pitch = pitch; cam.Pull = pull;
            if (cam.Camera != null) cam.Camera.Fov = Mathf.Lerp(cam.Camera.Fov, fov + 13f * v, 1f - Mathf.Exp(-dt * 2.5f));
        }
    }
}
