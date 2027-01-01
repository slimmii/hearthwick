// Taking a record: what one does from the keeper's word to the end, in the racer's own game. A record of its own kind is a run of its
// own (RecordRun) and an entry in Model/RecordKinds.cs; RecordsFeature starts it, asks it every physics step how it goes, hands the time in
// and shows it (RecordPanel.cs). The first: the races on the keeper's noble steed, to one town or round them all (Model/TownRide.cs has the
// rules). One to a town leaves its rider there on Argent, the clock stopped: they may ride him back (Back), or get off.
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Records.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Records
{
    /// <summary>Counted down; under way; at its end, the time taken; riding home at leisure, the time long taken; over.</summary>
    public enum RunPhase { Counting, Running, Done, Back, Over }

    /// <summary>A line of the panel: a town's name, whether it is done and when, or where it is and how far.</summary>
    public readonly record struct RunStep(string Name, bool Done, float At, Vector3 Where);

    public abstract partial class RecordRun : Node3D
    {
        public RecordKind Kind { get; init; }
        public RecordsFeature Feature;
        public GameWorld World;
        public RunPhase Phase { get; protected set; } = RunPhase.Counting;
        /// <summary>Seconds to go before the start.</summary>
        public abstract float Count { get; }
        /// <summary>It began a moment ago: the panel waits till the saddle, the keys and the rings are there.</summary>
        public abstract bool Fresh { get; }
        /// <summary>The time on the clock (hundredths of a second).</summary>
        public abstract int Hundredths { get; }
        /// <summary>What there is to do, for the panel; it changes when Revision does.</summary>
        public abstract IReadOnlyList<RunStep> Steps { get; }
        public int Revision { get; protected set; }
        /// <summary>Everything is done but coming back.</summary>
        public abstract bool Homeward { get; }
        public abstract Vector3 Finish { get; }

        public abstract void Begin();
        /// <summary>The world as it is after this step of the physics; it says so itself when the time is taken (Phase Done) or when it is lost (Lose).</summary>
        protected abstract void Step(float dt);
        /// <summary>Everything it put in the world goes.</summary>
        public abstract void End();
        public abstract IEnumerable<MapMark> Marks();
        public abstract JsonObject State();

        /// <summary>After everything that moves has moved.</summary>
        protected RecordRun() { ProcessPhysicsPriority = 20; }

        public override void _PhysicsProcess(double delta) { if (Phase != RunPhase.Over) Step((float)delta); }

        /// <summary>It is over without a time (English, Loc.N; null: nothing is said).</summary>
        public void Lose(string why)
        {
            if (Phase == RunPhase.Over) return;
            Phase = RunPhase.Over;
            Feature.Lost(this, why);
        }
    }

    public sealed partial class TownsRun : RecordRun
    {
        TownRide ride;
        readonly List<RingNode> rings = new();
        readonly List<RunStep> steps = new();
        FinishNode finish;
        Horse steed;
        /// <summary>Whoever won a race in a town has him so long to ride back on (seconds).</summary>
        const float Lent = 300f;
        float rein, warned = -10f, clock, back;
        int beat = int.MaxValue;

        public TownsRun() { Name = "TownsRun"; }

        public Horse Steed => steed;
        public TownRide Ride => ride;
        public override float Count => ride?.Count ?? 0f;
        public override bool Fresh => clock < 0.25f;
        public override int Hundredths => ride?.Hundredths ?? 0;
        public override IReadOnlyList<RunStep> Steps => steps;
        public override bool Homeward => ride is { AllDone: true };
        /// <summary>The rings of this ride.</summary>
        IReadOnlyList<TownRing> Rings => Kind.To != null ? new[] { Kind.To } : TownRings.Get(World.HF);
        public override Vector3 Finish => Feature.FinishAt;

        /// <summary>Why it cannot begin now (English), or null.</summary>
        public static string Problem(GameWorld w, RecordsFeature f)
        {
            var p = w.Player;
            if (f.Spot == null || TownRings.Get(w.HF).Count == 0) return Loc.N("There is no tour to ride in this world");
            if (p.Riding != null) return Loc.N("Get off first");
            if (p.Fainted || p.Swimming || p.Mermaid || p.Spirit != null || p.OnLadder != null || p.Climbing || p.OnCliff || p.HandsFull) return Loc.N("Not now");
            return null;
        }

        public override void Begin()
        {
            var p = World.Player;
            if (p.Seated != null) p.StandUp(now: true);
            var spot = Feature.Spot;
            var (at, yaw) = Feature.StartAt();

            steed = Feature.Saddle(at, yaw);
            steed.Held = true;
            steed.MayGetOff = MayGetOff;
            World.Feature<HorsesFeature>().Mount(steed);
            ride = new TownRide(Rings, spot.Finish, new P2(at.X, at.Z), Kind.To != null);
            List();
        }

        void List()
        {
            steps.Clear();
            for (int i = 0; i < ride.Rings.Count; i++)
            {
                var r = ride.Rings[i];
                steps.Add(new RunStep(r.Town.Name, ride.Passed(i), ride.PassedAt(i), new Vector3(r.At.X, r.Ground, r.At.Z)));
            }
            Revision++;
        }

        /// <summary>E in the saddle: the first press only says what it would do.</summary>
        bool MayGetOff()
        {
            if (Phase is RunPhase.Done or RunPhase.Back or RunPhase.Over || clock - warned < 4f || AgentMode.Active) return true;
            warned = clock;
            World.Toast(Loc.T("Getting off ends the ride. Press it again if you mean it."));
            return false;
        }

        protected override void Step(float dt)
        {
            clock += dt;
            // (the rings one after the other: in the frame one gets into the saddle there is enough to do)
            if (rings.Count < ride.Rings.Count) { var n = new RingNode(ride.Rings[rings.Count]); rings.Add(n); AddChild(n); }
            var p = World.Player;
            if (Phase == RunPhase.Done)
            {
                // (he takes the bridle: off the horse once it stands)
                rein += dt;
                if (p.Riding == steed && steed.MoveSpeed > 0.3f && rein < 3f) return;
                if (p.Riding == steed) World.Feature<HorsesFeature>().Dismount();
                Phase = RunPhase.Over;
                Feature.Over(this);
                return;
            }
            if (Phase == RunPhase.Back) { RideBack(p, dt); return; }
            if (p.Riding != steed || p.Fainted) { Lose(Loc.N("You got off {0}: the ride is over")); return; }
            var was = ride.Phase;
            int through = ride.Step(dt, new P2(steed.GlobalPosition.X, steed.GlobalPosition.Z), AgentMode.Active ? 3.4f : 1.2f);
            if (ride.Phase == RidePhase.Counting)
            {
                int now = Mathf.CeilToInt(ride.Count);
                if (now != beat) { beat = now; Feature.Beat(now); }
                return;
            }
            if (was == RidePhase.Counting) { steed.Held = false; Phase = RunPhase.Running; Feature.Beat(0); }
            if (through >= 0)
            {
                rings[through].Go();
                List();
                Feature.Through(this, through, ride.Done, ride.Rings.Count);
                if (ride.AllDone) { AddChild(finish = new FinishNode()); finish.GlobalPosition = Finish; }
            }
            if (ride.Phase != RidePhase.Home) return;
            if (ride.OneWay)
            {
                // (the time is taken, in the town: he is still theirs to ride home on)
                Phase = RunPhase.Back;
                steed.MayGetOff = null;
                Revision++;
                Feature.HandIn(this);
                return;
            }
            Phase = RunPhase.Done;
            steed.Held = true;
            if (finish != null) finish.Visible = false;
            Feature.HandIn(this);
        }

        /// <summary>The race is ridden: back to the keeper at leisure, where he takes the bridle, or off somewhere on the way.</summary>
        void RideBack(Player.PlayerCharacter p, float dt)
        {
            back += dt;
            bool off = p.Riding != steed || p.Fainted, late = back > Lent && !off;
            if (off || late)
            {
                if (late) World.Toast(Loc.F("{0} has had enough for now, and trots home", RecordKinds.Steed));
                Phase = RunPhase.Over;
                Feature.Over(this);
                return;
            }
            if (new Vector2(steed.GlobalPosition.X - Finish.X, steed.GlobalPosition.Z - Finish.Z).Length() > RecordSpot.Home) return;
            Phase = RunPhase.Done;
            rein = 0f;
            steed.Held = true;
            if (finish != null) finish.Visible = false;
        }

        public override void End()
        {
            if (steed != null)
            {
                if (World.Player.Riding == steed) World.Feature<HorsesFeature>().Dismount();
                steed.MayGetOff = null;
                Feature.LetGo(steed);
                steed = null;
            }
            QueueFree();
        }

        public override IEnumerable<MapMark> Marks()
        {
            if (ride == null) yield break;
            for (int i = 0; i < rings.Count; i++)
                if (!steps[i].Done) yield return new MapMark(steps[i].Where, Loc.F("Ring of {0}", steps[i].Name), "record:ring" + i, MapSign.Ring);
        }

        public override JsonObject State()
        {
            var o = new JsonObject { ["kind"] = Kind.Id, ["name"] = Kind.English, ["phase"] = Phase.ToString(), ["count"] = Phase == RunPhase.Counting ? System.Math.Round(Count, 2) : null, ["time"] = RecordBook.Clock(Phase == RunPhase.Counting ? 0 : Hundredths), ["rings_done"] = ride?.Done, ["rings"] = ride?.Rings.Count };
            if (ride == null || steed == null) return o;
            var at = new P2(steed.GlobalPosition.X, steed.GlobalPosition.Z);
            o["steed"] = Mcp.McpCtx.V3(steed.GlobalPosition); o["speed"] = System.Math.Round(steed.MoveSpeed, 1);
            int next = ride.Nearest(at, out float d);
            if (next >= 0) o["nearest"] = new JsonObject { ["town"] = ride.Rings[next].Town.Name, ["x"] = System.Math.Round(ride.Rings[next].At.X, 1), ["z"] = System.Math.Round(ride.Rings[next].At.Z, 1), ["distance"] = System.Math.Round(d, 1) };
            else o["back_to"] = new JsonObject { ["x"] = System.Math.Round(ride.Finish.X, 1), ["z"] = System.Math.Round(ride.Finish.Z, 1), ["distance"] = System.Math.Round((ride.Finish - at).Length, 1) };
            return o;
        }
    }
}
