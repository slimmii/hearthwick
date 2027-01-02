// The run while somebody races on it: the day's flags, which bow when one goes between them, Ansgar and Liv on their way down and back, and a sled under everybody
// who sits on one. The others' games send no more than how they sit (RigPose.Sled, SledFlat) and where they are; how the sled lies on the snow follows from the
// ground under it. And what one hears: the runners, the bells on the flags, a landing, the count.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.SeaLife;
using Hearthwick.Sledding.Model;
using Hearthwick.World;

namespace Hearthwick.Sledding
{
    public sealed partial class SleddingFeature
    {
        // ---------------------------------------------------------------- the flags

        sealed class FlagNode { public MeshInstance3D Node; public Baked Mesh; public Basis Stands; public float Bow = -1f; }
        readonly List<FlagNode> flags = new();
        (string Kind, int Day) flagsOf;
        static readonly Dictionary<(float, int), Baked> pairs = new();
        /// <summary>How long a pair swings after somebody went between it (s).</summary>
        const float BowFor = 1.5f;

        static Baked Pair(float half, int colour)
        {
            if (!pairs.TryGetValue((half, colour), out var b)) pairs[(half, colour)] = b = new Baked(() => SledMeshes.Pair(half, colour)).Start();
            return b;
        }

        /// <summary>The flags that stand on the run: those of the race that is on or waits, else the day's for the Fox Run.</summary>
        void StepFlags(float dt, bool near)
        {
            var v = Waiting != null && Racing is not { Meet.Phase: SledPhase.Up or SledPhase.Run } ? Waiting : Racing;
            var kind = v?.Kind ?? SledKinds.Fox;
            int day = v?.Meet.Day ?? Today;
            if (near && flagsOf != (kind.Id, day))
            {
                flagsOf = (kind.Id, day);
                foreach (var f in flags) f.Node.QueueFree();
                flags.Clear();
                int i = 0;
                foreach (var f in SledKinds.Flags(kind, Run, WorldLayout.Seed, day))
                {
                    var dir = Run.Dir(f.S);
                    P2 mid = Run.At(f.S, f.D), l = Run.At(f.S, f.D - f.Half), r = Run.At(f.S, f.D + f.Half);
                    float a = world.HF.Height(l.X, l.Z), b = world.HF.Height(r.X, r.Z);
                    var n = new FlagNode { Mesh = Pair(f.Half, i++ & 1), Stands = new Basis(Vector3.Up, Mathf.Atan2(-dir.X, -dir.Z)) * new Basis(Vector3.Back, Mathf.Atan2(b - a, 2f * f.Half)) };
                    n.Node = new MeshInstance3D { Name = "Flags", Transform = new Transform3D(n.Stands, new Vector3(mid.X, (a + b) * 0.5f, mid.Z)), VisibilityRangeEnd = 420f };
                    AddChild(n.Node);
                    flags.Add(n);
                }
            }
            foreach (var f in flags)
            {
                if (f.Node.Mesh == null && f.Mesh.Built) { bool made = f.Mesh.Made; f.Node.Mesh = f.Mesh.Mesh; if (!made) break; }
                if (f.Bow < 0f) continue;
                f.Bow += dt;
                float u = f.Bow / BowFor;
                f.Node.Basis = u >= 1f ? f.Stands : f.Stands * new Basis(Vector3.Right, -0.5f * Mathf.Sin(u * 15f) * Mathf.Exp(-u * 3.6f) * (1f - u));
                if (u >= 1f) f.Bow = -1f;
            }
        }

        void ClearRun()
        {
            foreach (var s in sleds.Values) s.QueueFree();
            sleds.Clear();
            foreach (var f in folk) f?.GoHome();
        }

        public void TookFlags(int i)
        {
            if (i < flags.Count) flags[i].Bow = 0f;
            Play(ref ring, SeaSound.Get(ref flagSound, SledSounds.RenderFlags), 0.55f, Mathf.Pow(2f, Mathf.Min(14, Ride?.Flags ?? 0) / 30f));
        }
        public void MissedFlags(int i) { }
        public void Landed(float hard) { Play(ref knock, SeaSound.Get(ref landSound, SledSounds.RenderLand), 0.25f + 0.55f * hard, 1.1f - 0.25f * hard); if (Ride != null && sleds.TryGetValue(world.Player.Rig, out var s)) s.Burst(); }
        public void Bumped() => Play(ref knock, SeaSound.Get(ref bumpSound, SledSounds.RenderBump), 0.5f, 1f);
        public void PulledBack() => world.Toast(Loc.T("Out of the deep snow and back on the run"));

        // ---------------------------------------------------------------- a sled under everybody who sits on one

        readonly Dictionary<CharacterRig, SledNode> sleds = new();
        readonly List<CharacterRig> gone = new();
        Sled probe;
        Footprints prints;

        /// <summary>How a sled lies on the snow here (x: nose up, y: right side up; radians).</summary>
        Vector2 Lies(Vector3 at, float yaw)
        {
            const float r = 0.6f;
            float fx = -Mathf.Sin(yaw), fz = -Mathf.Cos(yaw);
            float pitch = probe.Ground(at.X + fx * r, at.Z + fz * r) - probe.Ground(at.X - fx * r, at.Z - fz * r), roll = probe.Ground(at.X - fz * r, at.Z + fx * r) - probe.Ground(at.X + fz * r, at.Z - fx * r);
            return new Vector2(Mathf.Atan(pitch / (2f * r)), Mathf.Atan(roll / (2f * r)));
        }

        static int PaintOf(string name) { int h = 17; foreach (char c in name ?? "") h = h * 31 + c; return 2 + (h & 0xffff) % (SledMeshes.Paints.Length - 2); }

        SledNode SledOf(CharacterRig rig, int paint)
        {
            if (!sleds.TryGetValue(rig, out var s)) { sleds[rig] = s = new SledNode(paint) { Name = "Sled" }; AddChild(s); }
            return s;
        }

        void StepSleds(float dt)
        {
            prints ??= world.Feature<Footprints>();
            foreach (var who in SharedWorld.Everyone(world.Player))
            {
                if (who.Rig is not { } rig || rig.Pose is not (RigPose.Sled or RigPose.SledFlat)) continue;
                bool me = who is Player.PlayerCharacter;
                var at = me ? world.Player.GlobalPosition : who.Ground;
                float yaw = rig.Rotation.Y;
                if (!me)
                {
                    var tilt = rig.Grounded ? Lies(at, yaw) : new Vector2(Mathf.Atan2(rig.VerticalSpeed, Mathf.Max(4f, rig.Speed)) * 0.6f, 0f);
                    rig.SledTilt = rig.SledTilt.Lerp(tilt, 1f - Mathf.Exp(-dt * 12f));
                }
                SledOf(rig, PaintOf(who.DisplayName)).Put(at, yaw, rig.SledTilt, rig.Speed, rig.Grounded, me && Ride is { Brakes: true }, me ? null : runSound, dt);
            }
            foreach (var (rig, s) in sleds)
            {
                s.Cut(prints);
                s.Step(dt);
                if (s.Gone) gone.Add(rig);
            }
            foreach (var rig in gone) { sleds[rig].QueueFree(); sleds.Remove(rig); }
            gone.Clear();
        }

        // ---------------------------------------------------------------- Ansgar and Liv

        void StepRivals(float dt, Vector3 eye)
        {
            var v = Racing;
            var rides = v?.Rides is { IsCompletedSuccessfully: true } r && (v.Off || v.Meet.Phase == SledPhase.Up) ? r.Result : null;
            for (int i = 0; i < folk.Length; i++)
            {
                var f = folk[i];
                if (f == null || f.Who < 0) continue;
                var ride = rides?[f.Who];
                float t = v == null || float.IsNaN(v.T) ? 0f : Mathf.Max(0f, v.T), end = ride == null ? 0f : (ride.Way.Count - 1) * SledRide.Every;
                if (ride != null && t < end)
                {
                    var m = ride.At(t);
                    f.OnSled(m, (ride.At(t + 0.1f).Y - m.Y) * 10f);
                    SledOf(f.Rig, f.Who).Put(f.GlobalPosition, m.Yaw, f.Rig.SledTilt, m.Speed, !m.InAir, false, runSound, dt);
                    continue;
                }
                if (f.Riding) { if (ride == null) f.GoHome(); else f.Walk(); }
                if (!f.Walking) continue;
                f.StepHome(dt, world.HF.Height(f.GlobalPosition.X, f.GlobalPosition.Z), eye.DistanceTo(f.GlobalPosition) < 130f);
                if (f.Walking) { var to = f.GlobalPosition - f.Towed; float yaw = Mathf.Atan2(-to.X, -to.Z); var at = f.Towed; at.Y = world.HF.Height(at.X, at.Z); SledOf(f.Rig, f.Who).Put(at, yaw, Lies(at, yaw), 0f, true, false, null, dt); }
                else if (sleds.TryGetValue(f.Rig, out var s)) s.Away();
            }
        }

        // ---------------------------------------------------------------- sounds

        Task<AudioStreamWav> countSound, goSound, recordSound, homeSound, lostSound, runMade, landSound, bumpSound, flagSound;
        AudioStreamWav runSound;
        AudioStreamPlayer voice, ring, knock, runners;
        int counted;

        void Warm()
        {
            foreach (var k in SledKinds.All) { Pair(k.Gap, 0); Pair(k.Gap, 1); }
            SledNode.Prepare();
            _ = SeaSound.Get(ref countSound, RecordSounds.RenderCount); _ = SeaSound.Get(ref goSound, RecordSounds.RenderGo);
            _ = SeaSound.Get(ref recordSound, RecordSounds.RenderRecord); _ = SeaSound.Get(ref homeSound, RecordSounds.RenderHome); _ = SeaSound.Get(ref lostSound, RecordSounds.RenderLost);
            _ = SeaSound.Get(ref landSound, SledSounds.RenderLand); _ = SeaSound.Get(ref bumpSound, SledSounds.RenderBump); _ = SeaSound.Get(ref flagSound, SledSounds.RenderFlags);
            _ = SeaSound.Get(ref runMade, SledSounds.RenderRun);
        }

        void Play(ref AudioStreamPlayer on, AudioStreamWav made, float loud, float pitch)
        {
            if (made == null) return;
            if (on == null) AddChild(on = new AudioStreamPlayer());
            on.Stream = made; on.VolumeDb = Mathf.LinearToDb(loud); on.PitchScale = pitch;
            on.Play();
        }
        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, float loud) => Play(ref voice, SeaSound.Get(ref what, render), loud, 1f);

        /// <summary>How many seconds are left to count (3, 2, 1; 0: go or later; -1: not yet).</summary>
        public int Count => Ride == null || !Ride.Race.Off ? -1 : Ride.Race.T >= 0f ? 0 : Ride.Race.T < -3f ? -1 : Math.Clamp(Mathf.CeilToInt(-Ride.Race.T), 1, 3);

        void StepSounds(float dt)
        {
            int n = Count;
            if (n != counted)
            {
                if (n > 0) Sound(ref countSound, RecordSounds.RenderCount, 0.5f); else if (n == 0 && counted > 0) Sound(ref goSound, RecordSounds.RenderGo, 0.55f);
                counted = n;
            }
            if (runSound == null && runMade != null && SeaSound.Get(ref runMade, SledSounds.RenderRun) is { } made) runSound = SeaSound.Looped(made);
            if (Ride == null || runSound == null) { if (runners is { Playing: true }) runners.Stop(); return; }
            if (runners == null) AddChild(runners = new AudioStreamPlayer { Stream = runSound, VolumeDb = -60f });
            if (!runners.Playing) runners.Play();
            var s = Ride.Sled;
            float v = Mathf.Clamp(s.Speed / 24f, 0f, 1f), loud = (s.InAir ? 0.16f : 0.5f + Mathf.Min(0.35f, Mathf.Abs(s.Slide) * 0.09f) + (Ride.Brakes ? 0.2f : 0f)) * v + 0.001f;
            runners.VolumeDb = Mathf.Lerp(runners.VolumeDb, Mathf.LinearToDb(loud), 1f - Mathf.Exp(-dt * 14f));
            runners.PitchScale = 0.7f + 0.65f * v;
        }

        void TickRun(float dt)
        {
            var eye = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition : world.Player.GlobalPosition;
            bool near = Run.Find(new P2(eye.X, eye.Z), out _, out _) || eye.DistanceTo(KeeperAt) < 400f;
            StepFlags(dt, near || Ride != null);
            StepRivals(dt, eye);
            StepSleds(dt);
            StepSounds(dt);
        }
    }

    /// <summary>A sled somebody sits on: with snow thrown up behind it; left alone it stays a while where it stopped, and is gone.</summary>
    public sealed partial class SledNode : Node3D
    {
        static readonly Baked[] made = new Baked[SledMeshes.Paints.Length];
        static Baked Of(int paint) => made[paint] ??= new Baked(() => SledMeshes.Sled(paint)).Start();
        public static void Prepare() { for (int i = 0; i < made.Length; i++) Of(i); }

        const float Rests = 6f;
        readonly int paint;
        MeshInstance3D body;
        CpuParticles3D spray;
        AudioStreamPlayer3D hiss;
        bool ridden, grounded = true;
        float idle, burst, yaw;
        Vector3 cut;
        public bool Gone => idle > Rests + 0.4f;

        public SledNode(int paint) { this.paint = paint; }

        public override void _Ready()
        {
            AddChild(body = new MeshInstance3D { VisibilityRangeEnd = 320f });
            AddChild(spray = new CpuParticles3D
            {
                Amount = 46, Lifetime = 0.75f, Emitting = false, LocalCoords = false, Position = new Vector3(0f, 0.06f, 0.45f), EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(0.28f, 0.02f, 0.3f),
                Mesh = Flake(), Direction = new Vector3(0f, 0.7f, 1f), Spread = 32f, InitialVelocityMin = 1.2f, InitialVelocityMax = 3.6f, Gravity = new Vector3(0f, -6.5f, 0f), ScaleAmountMin = 0.4f, ScaleAmountMax = 1.3f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 140f,
            });
        }

        static Mesh flake;
        static Mesh Flake()
        {
            if (flake != null) return flake;
            var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel, AlbedoColor = new Color(0.95f, 0.97f, 1f), Roughness = 1f };
            return flake = new SphereMesh { Radius = 0.05f, Height = 0.1f, RadialSegments = 5, Rings = 3, Material = m };
        }

        /// <summary>Where it is now, with somebody on it.</summary>
        public void Put(Vector3 at, float yawNow, Vector2 tilt, float speed, bool ground, bool brakes, AudioStreamWav sound, float dt)
        {
            if (body.Mesh == null && Of(paint).Built) body.Mesh = Of(paint).Mesh;
            float turn = ridden && dt > 1e-4f ? Mathf.Abs(Mathf.AngleDifference(yaw, yawNow)) / dt : 0f;
            yaw = yawNow;
            ridden = true; idle = 0f;
            Scale = Vector3.One;
            Position = at;
            Rotation = new Vector3(tilt.X, yaw, tilt.Y);
            if (ground && !grounded) Burst();
            grounded = ground;
            burst = Mathf.Max(0f, burst - dt);
            bool on = burst > 0f || ground && speed > 5f && (brakes || turn * speed > 9f);
            if (spray.Emitting != on) spray.Emitting = on;
            if (sound == null) return;
            if (hiss == null) { AddChild(hiss = new AudioStreamPlayer3D { Stream = sound, UnitSize = 7f, MaxDistance = 90f }); hiss.Play(); }
            float v = Mathf.Clamp(speed / 24f, 0f, 1f);
            hiss.VolumeDb = Mathf.LinearToDb(0.7f * v * (ground ? 1f : 0.3f) + 0.001f); hiss.PitchScale = 0.7f + 0.6f * v;
        }

        /// <summary>The lines its runners cut, a stamp every metre or so.</summary>
        public void Cut(Footprints snow)
        {
            if (snow == null || !grounded || !ridden) { cut = Position; return; }
            var way = Position - cut; way.Y = 0f;
            float l = way.Length();
            if (l > 12f) cut = Position;
            else if (l > 1f) { var mid = (Position + cut) * 0.5f; snow.Runners(mid.X, mid.Z, way / l, l); cut = Position; }
        }

        public void Burst() => burst = 0.22f;
        /// <summary>Put away at once.</summary>
        public void Away() => idle = Mathf.Max(idle, Rests);

        /// <summary>After whoever sits on theirs has put it: the ones nobody sat on this frame.</summary>
        public void Step(float dt)
        {
            if (ridden) { ridden = false; return; }
            idle += dt;
            if (spray.Emitting) spray.Emitting = false;
            if (hiss != null) { hiss.QueueFree(); hiss = null; }
            if (idle > Rests) Scale = Vector3.One * Mathf.Max(0.02f, 1f - (idle - Rests) / 0.4f);
        }
    }
}
