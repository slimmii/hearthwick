// A flight of the contest, as this player flies it: on their mark beside Falka's they are counted down, run and leap by themselves, and the racing
// wing opens; from there on they steer (Player/PlayerCharacter.Glide.cs). Falka leaps a little before them and flies the flight that was worked out
// for her (Model/SoarRival.cs). The columns of rising air (Model/SoarAir.cs, UpdraftNode.cs) are only there for who flies. It ends where the wing folds:
// on the ground, in the water, against a rock, or because they fold it. Who is carried off or thrown down by the storm has flown nothing.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.Soaring.Model;
using Hearthwick.World;

namespace Hearthwick.Soaring
{
    public enum SoarPhase { Count, Run, Air, Down, Over }

    public sealed partial class SoarRun : Node3D
    {
        /// <summary>How long they stand on their marks before the count, and how long the run to the lip takes (s).</summary>
        const float Settle = 1.2f;
        static readonly float RunFor = 2f * (SoarSpot.Deep + 0.3f + SoarSpot.Mark.Z) / SoarRival.Leap;
        /// <summary>Who is down first waits so long at most for the other.</summary>
        const float WaitFor = 5f;

        public SoaringFeature Feature;
        public GameWorld World;
        public SoarKind Kind;
        public int Day;
        public SoarPhase Phase { get; private set; } = SoarPhase.Count;
        /// <summary>Seconds since the player's leap (before it: minus).</summary>
        public float T { get; private set; } = -(Settle + 3f + RunFor);
        public SoarAir Air { get; private set; }
        public SoarFlight Hers { get; private set; }
        /// <summary>How many seconds are left to count (3, 2, 1; 0: go).</summary>
        public int Count => Phase == SoarPhase.Count ? Math.Clamp(Mathf.CeilToInt(-T - RunFor), 0, 3) : 0;
        /// <summary>Before that: on the mark, nobody counts yet.</summary>
        public bool Settling => -T - RunFor > 3f;
        /// <summary>How far each is from the platform, and how many columns the player flew through.</summary>
        public float Metres { get; private set; }
        public float HerMetres { get; private set; }
        public int Caught => lift.Caught;
        public bool SheIsDown => Hers != null && T + SoarRival.Lead >= Hers.Time;
        public SoarLift Lift => lift;
        /// <summary>The band of columns the player comes to next.</summary>
        public int Band { get; private set; }

        readonly SoarLift lift = new();
        readonly List<UpdraftNode> columns = new();
        Task<(SoarAir, SoarFlight)> making;
        int put;
        float downT, asked = -10f;
        bool was;
        /// <summary>Till the leap no key does anything (GameInput.Only).</summary>
        static readonly HashSet<string> nothing = new();
        Vector3 last;

        PlayerCharacter P => World.Player;
        SoarSpot Spot => Feature.Spot;

        public override void _Ready()
        {
            var (spot, hf, kind, seed, day) = (Spot, World.HF, Kind, WorldLayout.Seed, Day);
            making = Task.Run(() => { var air = SoarAir.Make(spot, kind, hf, seed, day); return (air, SoarRival.Make(spot, hf, air, seed + day)); });
            var p = P;
            was = p.ControlsEnabled;
            p.ControlsEnabled = false;
            GameInput.Only = nothing;
            p.Racing = true;
            p.MayFold = MayFold;
            p.Carried = Walk;
            p.Facing = Spot.Yaw;
            World.Cam.Yaw = Spot.Yaw; World.Cam.Pitch = 0.24f;
            World.Cam.Snap();
        }

        /// <summary>Along the planks from a mark: the run speeds up evenly to the leap.</summary>
        Vector3 Along(P2 mark, float since)
        {
            float a = SoarRival.Leap / RunFor, t = Mathf.Clamp(since, 0f, RunFor);
            return Feature.On(new P2(mark.X, mark.Z - 0.5f * a * t * t), 0.02f);
        }
        Vector3 Walk(Vector3 _) => Along(SoarSpot.Mark, T + RunFor);

        bool MayFold()
        {
            if (T - asked < 3f) return true;
            asked = T;
            World.Toast(Loc.T("Again to fold the wing: your flight ends here then"));
            return false;
        }

        /// <summary>No more of it: everything as it was.</summary>
        public void End()
        {
            if (Phase == SoarPhase.Over) return;
            Phase = SoarPhase.Over;
            Free(P);
        }

        void Free(PlayerCharacter p)
        {
            if (GameInput.Only == nothing) GameInput.Only = null;
            if (p.Carried == (Func<Vector3, Vector3>)Walk) { p.Carried = null; p.ControlsEnabled = was; }
            p.Racing = false; p.Updraft = 0f; p.GlideTo = null; p.MayFold = null;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (Phase == SoarPhase.Over) return;
            float dt = (float)delta;
            if (Air == null && making.IsCompleted)
            {
                if (making.IsFaulted) { GD.PrintErr("[soaring] " + making.Exception); Feature.Lost(this, null); return; }
                (Air, Hers) = making.Result;
            }
            // (she runs before the player does: nobody goes before her flight is there)
            if (Air != null || T + dt < -(SoarRival.Lead + RunFor)) T += dt;
            She(dt);
            var p = P;
            if (Phase is SoarPhase.Count or SoarPhase.Run)
            {
                if (p.Fainted || p.Riding != null || p.Spirit != null) { Feature.Lost(this, null); return; }
                if (Phase == SoarPhase.Count && T >= -RunFor) Phase = SoarPhase.Run;
                if (T < 0f) return;
                T = 0f;
                Phase = SoarPhase.Air;
                p.Carried = null;
                p.ControlsEnabled = was;
                GameInput.Only = null;
                p.LaunchGlider(Feature.On(new P2(SoarSpot.Mark.X, -SoarSpot.Deep - 0.3f)), Spot.Yaw, SoarRival.Leap, SoarRival.Hop);
                last = p.GlobalPosition;
                return;
            }
            if (Phase == SoarPhase.Air)
            {
                var at = p.GlobalPosition;
                if (p.Fainted) { Feature.Lost(this, Loc.N("The storm took you: that one does not count. Once more?")); return; }
                if (p.Riding != null || p.Spirit != null || at.DistanceTo(last) > 6f) { Feature.Lost(this, null); return; }
                if (p.Gliding)
                {
                    last = at;
                    Metres = Spot.Metres(at.X, at.Z);
                    p.Updraft = lift.Step(Air, at.X, at.Z, T, dt, out var into);
                    if (into != null) { Feature.Whoosh(); foreach (var c in columns) if (c.Of == into) c.Go(); }
                    while (Band < Air.Bands && Metres > SoarAir.First + Band * SoarAir.Step + 30f) Band++;
                    return;
                }
                Phase = SoarPhase.Down;
                Metres = Spot.Metres(last.X, last.Z);
                Free(p);
            }
            if (Phase == SoarPhase.Down && (SheIsDown || (downT += dt) > WaitFor)) Feature.Finish(this);
        }

        /// <summary>Falka: on her mark, on the run, in the air, down.</summary>
        void She(float dt)
        {
            float t = T + SoarRival.Lead;
            var she = Feature.Falka;
            if (t < 0f || Hers == null) { she.OnMark(Along(SoarSpot.HerMark, t + RunFor), Spot.Yaw, t > -RunFor ? SoarRival.Leap * (t + RunFor) / RunFor : 0f); return; }
            if (t >= Hers.Time) { if (she.Flying) she.Land(Hers); HerMetres = Hers.Metres; return; }
            var m = Hers.At(t);
            if (!she.Flying) Feature.Cry();
            she.Fly(m);
            HerMetres = Spot.Metres(m.X, m.Z);
        }

        public override void _Process(double delta)
        {
            if (Air == null || World.Player == null || Sight.Blind) return;
            // (two columns a frame, the nearest first)
            for (int i = 0; i < 2 && put < Air.All.Count; i++) { var c = new UpdraftNode(Air.All[put++]); columns.Add(c); AddChild(c); }
            bool show = Phase is not (SoarPhase.Down or SoarPhase.Over);
            foreach (var c in columns) c.Step((float)delta, Mathf.Max(0f, T), show && !lift.Spent(c.Of), c.Of.Band == Band);
        }

        // ---------------------------------------------------------------- flown by the tools (an agent's, a test's)

        /// <summary>The columns still ahead, nearest first.</summary>
        public IEnumerable<Updraft> Ahead()
        {
            if (Air == null) yield break;
            foreach (var u in Air.All) if (!lift.Spent(u) && Spot.Metres(u.At.X, u.At.Z) > Metres - 10f) yield return u;
        }

        /// <summary>The yaw to a column: to where it will be by the time one gets there.</summary>
        public float To(Updraft u)
        {
            var me = P.GlobalPosition;
            var at = new P2(me.X, me.Z);
            var d = u.Now(Mathf.Max(0f, T) + (u.At - at).Length / Mathf.Max(6f, P.Airspeed)) - at;
            return Mathf.Atan2(-d.X, -d.Z);
        }
    }
}
