// How a horse moves: the bones of its frame (Model/HorseFrame.cs) placed every frame from how fast it goes, turns, climbs and
// falls, grazes and stands about. All of it follows from where it is and its state, so a remote copy, a ridden one and one
// with a player in it move alike and nothing of it is sent. The hooves stand on the ground they are on, whatever its slope.
// Far from the camera, and out of its sight, it is worked out in fewer frames. Whoever sits on it goes with its back (CharacterRig.Seat).
using System;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Ambient.Model;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses.Model;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed partial class Horse
    {
        readonly HorseFrame frame = new();
        BoneMesh skin;
        HorseFrame.Motion m;
        float gaitSpeed, turning, lastYaw, lastY, climbing, slope, onLand = 1f, waited, airFor, groundedFor;
        bool flying;
        float swish, swishTo, swishIn, earIn, earFlick;
        int earSide;
        /// <summary>The rider of a remote player's horse (Net/RemotePlayer.cs), who sits on it here.</summary>
        public CharacterRig PuppetRider;

        /// <summary>The phase of its stride (0..1), and the gait it is in, for who makes sounds or dust of it.</summary>
        public float StridePhase => m.Phase;
        public Gait GaitNow => new(Gait.Of(gaitSpeed, HorseFrame.Leg));

        /// <summary>The one mesh of it, bent by its bones (Ambient/AnimalMeshes.Horse.cs has the shapes).</summary>
        void BuildRig()
        {
            rig?.QueueFree();
            rig = new Node3D { Name = "Rig" };
            AddChild(rig);
            var rest = new Vector3[Look.Tack ? HorseFrame.Bones : HorseFrame.Count];
            for (int i = 0; i < rest.Length; i++) rest[i] = V(i < HorseFrame.Count ? HorseFrame.Rest[i] : HorseFrame.ReinRest[i - HorseFrame.Rein0]);
            skin = new BoneMesh { Name = "Horse" }.Setup(AnimalMeshes.Horse(Look), rest, new Aabb(new Vector3(-1f, -0.6f, -2.7f), new Vector3(2f, 3.6f, 5f)));
            rig.AddChild(skin);
            lastYaw = Yaw; lastY = GlobalPosition.Y;
            m.Phase = 0.1f * (time % 7f);
            Bend();
            Face();
        }

        static Vector3 V(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
        static System.Numerics.Vector3 N(Vector3 v) => new(v.X, v.Y, v.Z);
        static Quaternion Q(System.Numerics.Quaternion q) => new(q.X, q.Y, q.Z, q.W);

        /// <summary>Works out where every bone is and puts it there.</summary>
        void Bend()
        {
            frame.Pose(m);
            for (int i = 0; i < HorseFrame.Count; i++) skin.Place(i, new Transform3D(new Basis(Q(frame.Turn[i])), V(frame.At[i])));
            if (!Look.Tack) return;
            // the reins, to the hands of who rides it
            var rider = Rider?.Rig ?? PuppetRider;
            if (rider != null && rider.Pose == RigPose.Ride && rider.IsInsideTree())
            {
                var to = rig.GlobalTransform.AffineInverse();
                frame.LayReins(N(to * rider.HandPosition(-1)), N(to * rider.HandPosition(1)));
            }
            else frame.LayReins(null, null);
            for (int i = 0; i < frame.Rein.Length; i++) skin.Place(HorseFrame.Rein0 + i, new Transform3D(Basis.Identity, V(frame.Rein[i])));
        }

        public override void _Process(double delta)
        {
            if (rig == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;
            // (what nobody sees well is worked out less often)
            var cam = GetViewport()?.GetCamera3D();
            float far = cam == null ? 0f : cam.GlobalPosition.DistanceTo(GlobalPosition);
            waited += dt;
            var rider = Rider?.Rig ?? PuppetRider;
            if (rider == null && waited < 0.25f && (waited < (far > 260f ? 0.25f : far > 130f ? 0.08f : far > 70f ? 0.03f : 0f) || !Sight.Sees(GlobalPosition, 2f, 2.4f))) return;
            dt = waited; waited = 0f;
            Move(dt, far);
            Bend();
            if (rider != null && Harness == null) Seat(rider);
            Splash(dt, MoveSpeed);
        }

        static float Toward(float v, float to, float rate, float dt) => Mathf.Lerp(v, to, 1f - Mathf.Exp(-rate * dt));

        void Move(float dt, float far)
        {
            var w = GameWorld.Current;
            var p = GlobalPosition;
            gaitSpeed = Toward(gaitSpeed, Speed, 14f, dt);
            if (Mathf.Abs(gaitSpeed) < 0.02f) gaitSpeed = 0f;
            float s = Mathf.Abs(gaitSpeed), run = Mathf.Clamp((s - 6f) / 4f, 0f, 1f), still = 1f - Mathf.Clamp(s / 0.8f, 0f, 1f);
            float rate = Mathf.Clamp(Mathf.Wrap(Yaw - lastYaw, -Mathf.Pi, Mathf.Pi) / dt, -4f, 4f);
            lastYaw = Yaw;
            turning = Toward(turning, rate, 9f, dt);

            // the stride, backwards when it backs; turning on the spot it steps
            m.Speed = gaitSpeed;
            m.Shuffle = Mathf.Min(1.4f, Mathf.Abs(turning) * 0.8f) * still;
            float steps = Mathf.Max(s, m.Shuffle);
            m.Phase = Mathf.PosMod(m.Phase + dt * Gait.Strides(Gait.Of(steps, HorseFrame.Leg), HorseFrame.Leg) * (gaitSpeed < 0f ? -1f : 1f) * Mathf.Clamp(steps / 0.3f, 0f, 1f), 1f);

            // into a bend: the whole horse leans, the neck bends more
            m.Lean = Toward(m.Lean, Mathf.Clamp(turning * s * 0.021f, -0.2f, 0.2f), 7f, dt);
            float look = still * (1f - m.Graze) * 0.32f * Mathf.Sin(time * 0.37f + rnd01) * Mathf.Max(0f, Mathf.Sin(time * 0.23f + rnd01 * 3f));
            m.Bend = Toward(m.Bend, Mathf.Clamp(turning * 0.26f, -0.5f, 0.5f) + look, 6f, dt);

            Ground(w, p, dt, far, s);

            // at the grass: down slowly, tearing at it, a step now and then is the state's (Wander)
            bool grazing = State == HorseState.Graze && s < 0.2f && hopToss <= 0f;
            m.Graze = Mathf.MoveToward(m.Graze, grazing ? 1f : 0f, dt * (grazing ? 0.75f : 1.5f));
            m.Toss = Toward(m.Toss, hopToss, 12f, dt);
            float bite = Mathf.PosMod(time * 0.7f + rnd01, 1f);
            m.Nose = m.Toss > 0.05f ? Mathf.Sin(time * 15f) : grazing ? Mathf.Sin(time * 0.8f + rnd01) + (bite < 0.3f ? 0.5f * Mathf.Sin(bite / 0.3f * Mathf.Tau) : 0f) : 0f;
            m.Look = Toward(m.Look, still * (0.05f + 0.07f * Mathf.Sin(time * 0.31f + rnd01 * 2f)) * (1f - m.Graze), 2f, dt);
            m.Breath = Mathf.Sin(time * 1.5f + rnd01);
            // standing about it rests one hind leg, then the other
            float turn = Mathf.PosMod(time / 17f + rnd01, 2f), on = Mathf.PosMod(turn, 1f);
            float ease = still * Gait.Step(on * 6f) * Gait.Step((0.82f - on) * 6f) * (turn < 1f ? 1f : -1f) * (rider_() ? 0f : 1f);
            m.Ease = Toward(m.Ease, ease, 5f, dt);

            // the tail: swished now and then, swung out in a turn; the ears: a flick, back at speed; the mane
            swishIn -= dt;
            if (swishIn <= 0f) { swishTo = swishTo > 0f ? -0.55f : 0.55f; swishIn = rnd.NextDouble() < 0.6 ? 0.45f : 2.5f + (float)rnd.NextDouble() * 5f; }
            swish = Toward(swish, swishIn > 1.2f ? 0f : swishTo * (1f - 0.8f * run), 5f, dt);
            m.TailSwing = Toward(m.TailSwing, swish + 0.05f * Mathf.Sin(time * 1.3f) + Mathf.Clamp(turning * 0.22f, -0.4f, 0.4f) + 0.05f * run * Mathf.Sin(Mathf.Tau * m.Phase), 8f, dt);
            m.TailLag = Toward(m.TailLag, 0.05f * run + Mathf.Clamp(-climbing * 0.03f, -0.1f, 0.3f), 6f, dt);
            earIn -= dt;
            if (earIn <= 0f) { earIn = 1.2f + (float)rnd.NextDouble() * 5f; earFlick = 1f; earSide = rnd.Next(2); }
            earFlick = Mathf.Max(0f, earFlick - dt * 4f);
            float back = 0.75f * Mathf.Clamp((s - 9f) / 5f, 0f, 1f) + 0.8f * m.Toss + 0.15f * m.Graze, flick = 0.55f * Mathf.Sin(Mathf.Pi * earFlick);
            m.EarL = Toward(m.EarL, back + (earSide == 0 ? flick : 0f), 16f, dt);
            m.EarR = Toward(m.EarR, back + (earSide == 1 ? flick : 0f), 16f, dt);
            var g = new Gait(Gait.Of(s, HorseFrame.Leg));
            m.ManeUp = g.Run * (0.026f + 0.03f * Mathf.Cos(Mathf.Tau * (m.Phase - 0.35f))) + g.Trot * (0.012f + 0.016f * Mathf.Cos(2f * Mathf.Tau * (m.Phase - 0.3f))) + 0.03f * m.Toss + 0.03f * m.Air * -m.Rise;
            m.ManeBack = 0.045f * g.Run + 0.015f * g.Trot + 0.012f * g.Gallop * Mathf.Sin(2f * Mathf.Tau * m.Phase);
            bool rider_() => Rider != null || PuppetRider != null;
        }

        /// <summary>Different for every horse, so a herd does not graze in step.</summary>
        float rnd01 => mine < 0f ? mine = (float)rnd.NextDouble() * 6f : mine;
        float mine = -1f;

        /// <summary>The ground it goes over: its slope along the horse, how high it is under each hoof, and whether the horse is over it, jumping.</summary>
        void Ground(GameWorld w, Vector3 p, float dt, float far, float s)
        {
            float vy = Mathf.Clamp((p.Y - lastY) / dt, -12f, 12f);
            lastY = p.Y;
            climbing = Toward(climbing, vy, 22f, dt);
            if (w == null || far > 90f || !IsInsideTree())
            {
                slope = Toward(slope, 0f, 4f, dt); m.Air = Toward(m.Air, 0f, 8f, dt);
                m.Ground0 = m.Ground1 = m.Ground2 = m.Ground3 = 0f;
                rig.Position = Vector3.Zero;
                return;
            }
            float h = w.Terrain.HeightAt(p), gap = p.Y - h;
            // in the air: as its own body says, or for a copy by how it rises and falls clear of the ground
            bool own = !Puppet && !(SharedWorld.Follower && Rider == null);
            bool was = flying;
            if (own) { groundedFor = IsOnFloor() ? 0f : groundedFor + dt; flying = groundedFor > 0.07f && (gap > 0.12f || Mathf.Abs(Velocity.Y) > 2f); }
            else if (!flying) flying = gap > 0.2f && Mathf.Abs(climbing) > 3.4f;
            else { groundedFor = Mathf.Abs(climbing) < 0.8f ? groundedFor + dt : 0f; if (gap < 0.12f || groundedFor > 0.16f) flying = false; }
            if (flying != was && !own) groundedFor = 0f;
            m.Air = Toward(m.Air, flying ? 1f : 0f, flying ? 14f : 11f, dt);
            if (flying) m.Rise = Toward(m.Rise, Mathf.Clamp((own ? Velocity.Y : climbing) / 6f, -1f, 1f), 14f, dt);
            // on the ground itself (not a bridge, a floor): along its slope, each hoof as high as it lies there
            onLand = Toward(onLand, !flying && Mathf.Abs(gap) < 0.4f ? 1f : 0f, 9f, dt);
            var f = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw)); var r = new Vector3(-f.Z, 0, f.X);
            float along = 0f;
            if (onLand > 0.01f) along = Mathf.Clamp(Mathf.Atan2(w.Terrain.HeightAt(p + f * 0.5f) - w.Terrain.HeightAt(p - f * 0.5f), 1f), -0.7f, 0.7f) * onLand;
            slope = Toward(slope, along, 10f, dt);
            float sink = Mathf.Clamp(-gap, -0.25f, 0.25f) * onLand;
            rig.Position = new Vector3(0, sink, 0);
            float Under(int leg)
            {
                if (onLand <= 0.01f) return 0f;
                var toe = frame.Toe[leg];
                float z = toe.Z * Mathf.Cos(slope);
                var at = p + r * toe.X - f * z;
                return Mathf.Clamp(w.Terrain.HeightAt(at) - (p.Y + sink) + toe.Z * Mathf.Sin(slope), -0.2f, 0.2f) * onLand;
            }
            rig.Rotation = new Vector3(slope, Yaw, 0);
            m.Ground0 = Under(0); m.Ground1 = Under(1); m.Ground2 = Under(2); m.Ground3 = Under(3);
        }

        /// <summary>Takes the rider along: where the saddle is now against where it is on a horse standing level, how it is tipped, and
        /// the stride, which they rise and sit to.</summary>
        void Seat(CharacterRig rider)
        {
            var tip = new Basis(Vector3.Right, slope);
            var at = new System.Numerics.Vector3(0, SeatHeight, -0.08f);
            var now = tip * V(frame.Now(HorseFrame.Loin, at)) + rig.Position;
            var g = GaitNow;
            float pitch = 2f * MathF.Atan2(frame.Turn[HorseFrame.Loin].X, frame.Turn[HorseFrame.Loin].W);
            rider.Saddle = new CharacterRig.SaddleSeat
            {
                Move = now - V(at), Pitch = pitch + slope, Roll = m.Lean, Phase = m.Phase, Walk = g.Walk * g.Go, Trot = g.Trot, Run = g.Run, Gallop = g.Gallop, Air = m.Air, Rise = m.Rise,
            };
        }
    }
}
