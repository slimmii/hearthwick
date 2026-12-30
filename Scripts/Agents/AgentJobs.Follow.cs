// The job follow_player: goes along with another player wherever they go, till told to stop: a few steps behind them, at their pace, standing by
// (turned to them) when they stand. It gets on and off the train and the cable car with them, rides after a rider on its own horse if it has one
// about, goes up and down stairs and up a rock in their footsteps, knocks at Emberhold's gate, takes the mine's lift, and waits on the bank for whoever
// rows off in a boat. Where it cannot go (after a train it missed, behind a door that is shut) it says so and ends. All of it is done with the agent's own legs and keys, as walk_to is.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Boats;
using Hearthwick.CableCar;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Trains;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        const string FollowName = "follow_player";

        void RegisterFollow(McpRegistry r)
        {
            r.Add(FollowName, "A job: follows a player wherever they go, till you stop: for when somebody asks you to come along, follow them or stay with them. You keep a few steps behind at their pace, " +
                "wait by them when they stand still, get on and off the train and the cable car with them, and ride after them if your horse is about. " +
                "It keeps going while you talk, look or wait; with no arguments it waits on (it stops waiting when someone speaks to you, so you can answer), stop ends it. " +
                "Anything else you do with your body puts it down: call it again to go on following.", S.Object(
                    ("player", S.Str("Who: a player's name. Default: whoever spoke to you last.")),
                    ("near", S.Num("How near to stay, metres (default 3).", 1.5, 15)), WaitArg), (c, a) =>
                {
                    // (asked again for the one it follows already: that is waiting on)
                    if (Running && job.Name == FollowName && !a.Has("near") && a.Str("player") is string again && string.Equals(again.Trim(), job.More["player"]?.GetValue<string>(), StringComparison.OrdinalIgnoreCase))
                    {
                        var o = (JsonObject)a.Raw.DeepClone();
                        o.Remove("player");
                        a = new McpArgs(o);
                    }
                    return Tool(c, a, FollowName, () =>
                    {
                        var (name, _) = Whom(a, "follow whom");
                        if (P.Riding is Boat) throw new McpToolException("you are in a boat: boat_leave first");
                        if (P.OnLadder != null) throw new McpToolException("you are on a ladder: get off it first");
                        float near = (float)a.Num("near", 3);
                        return j => Follow(j, name, near);
                    });
                }, mutates: true, timeout: 280);
        }

        /// <summary>The player of this name, if they are here (looked up each time: one who comes back is another node).</summary>
        static RemotePlayer Named(string name) =>
            NetFeature.Instance?.Others.FirstOrDefault(o => string.Equals(o.PlayerName, name, StringComparison.OrdinalIgnoreCase) && o.HasState && o.Present);

        static double Clock => Godot.Time.GetTicksMsec() / 1000.0;

        /// <summary>How long one looks for a way to them, or for them themselves, before giving up.</summary>
        const double FollowPatience = 45, FollowGone = 30;

        async Task<string> Follow(Job j, string name, float near)
        {
            j.More["player"] = name;
            trail.Clear(); trailOf = name;
            double gone = 0, noWay = 0, next = 0, looked = 0, apart = 0, step = 0, hung = 0;   // (step: when to try the stairs or a step aside again)
            var trip = new Trip();
            Vector3 stood = default;    // where they were when one got as near as one can
            bool asNear = false;
            int aside = 0;
            bool went = false;          // (what the way finder says of a walk before this job is nothing to go by)
            Vector3 goneFrom = default, goneTo = default;   // where the last walk to them began, and where they were then
            float nearest = float.MaxValue;
            if (P.Seated != null) { P.StandUp(); await j.C.WaitUntil(() => P.Seated == null && !P.Sitting, 5, "standing up"); }
            for (; ; await j.C.Frames(3))
            {
                var who = Named(name);
                if (who == null)
                {
                    if (gone == 0) { gone = Clock; f.Nav.Stop("they are gone"); j.Doing = $"looking about for {name}, who is gone"; }
                    if (Clock - gone > FollowGone) return $"{name} has left the valley";
                    continue;
                }
                gone = 0;
                if (await Along(j, who, trip)) { noWay = 0; asNear = false; continue; }

                var at = who.Ground;
                float d = Flat(at - f.Me), speed = who.Rig.Speed;
                bool rides = P.Riding is Horse, boat = InBoat(who);
                if (OnHorse(who)) speed = who.Latest.HorseSpeed;
                bool moving = Mathf.Abs(speed) > 0.7f;
                float close = rides ? Math.Max(near, 5f) : near;
                if (Clock > apart) { apart = Clock + 0.5; j.More["apart_m"] = Math.Round(d, 1); }

                // on a rock behind them: up in their footsteps, or hanging on where they do (turning to them or stepping aside would be letting go)
                if (!P.OnCliff) hung = 0;
                else if (!f.Nav.Busy && (hung == 0 || Clock - hung < 8))
                {
                    if (hung == 0) hung = Clock;
                    noWay = 0;
                    if (who.Rig.Pose == RigPose.Cliff && at.DistanceTo(f.Me) < 2.2f) { hung = Clock; j.Doing = $"on the rock by {name}"; continue; }
                    if (at.Y < f.Me.Y - 1.8f)
                    {
                        // (they let go, or climbed down: down the rock as well)
                        j.Doing = $"climbing down to {name}";
                        double end = Clock + 6;
                        float top = f.Me.Y;
                        try { while (P.OnCliff && Clock < end && Named(name) is { } low && low.Ground.Y < f.Me.Y - 0.8f) { Hold(GameInput.Back, true); await j.C.Frames(1); } }
                        finally { Hold(GameInput.Back, false); }
                        if (f.Me.Y < top - 0.5f) hung = Clock;   // (getting on)
                        continue;
                    }
                    if (await OnTheirHeels(j, name)) hung = Clock;
                    continue;
                }

                // up in the mountains, on another level than they are: that is no walk
                if (!rides && Clock > step && P.IsOnFloor() && (High(at) || High(f.Me)) && (Mathf.Abs(at.Y - f.Me.Y) > 3f || d > 40f) && who.Rig.Grounded)
                {
                    step = Clock + 4;
                    if (await UpTo(j, who, close) || who.Rig.Pose == RigPose.Cliff && await OnTheirHeels(j, name)) { noWay = 0; step = Clock; asNear = false; continue; }
                }

                if (f.Nav.Busy)
                {
                    f.Nav.Pace = d > close + (rides ? 12f : moving ? 0.8f : 3f) && (rides || !moving || Mathf.Abs(speed) > 3.2f || d > close + 3f) ? Pace.Sprint : moving && Mathf.Abs(speed) < 3.2f && d < close + 2f ? Pace.Walk : Pace.Run;
                    if (d <= close) f.Nav.Stop("with them");
                    // (getting on: whatever stood in the way is behind one)
                    if (d < nearest - 8f) { nearest = d; noWay = 0; }
                    continue;
                }
                if (d <= close + (moving ? 0.4f : 1.5f))
                {
                    noWay = 0; asNear = false; nearest = float.MaxValue;
                    float up = at.Y - f.Me.Y;
                    j.Doing = up > 2.5f ? $"below {name}, who is {up:0} m up" : up < -2.5f ? $"above {name}, who is {-up:0} m down" : moving ? $"going along with {name}" : $"standing by {name}";
                    // (up or down the stairs in a house: the way they went)
                    if (Mathf.Abs(up) > 1.8f && !rides && who.Rig.Grounded && Clock > step && W.Feature<HallsFeature>()?.PlayerIn != true)
                    {
                        step = Clock + 4;
                        if (await OnTheirHeels(j, name) || await UpTo(j, who, close)) step = Clock;
                        continue;
                    }
                    // (off the train at the same door, or run into: a step out of them)
                    if (!moving && !rides && !P.Swimming && d < 0.7f && Mathf.Abs(up) < 1f && Clock > step && W.Feature<MineFeature>()?.PlayerInCage != true)
                    {
                        step = Clock + 5;
                        // (behind them; if there is no room, to a side of them, and so on round)
                        var spot = at - who.FacingDir.Rotated(Vector3.Up, aside++ * 1.9f) * 1.7f;
                        await Walk(j, () => spot, 0.4f, "a step aside", () => Named(name) is { } still && Flat(still.Ground - at) < 1f, most: 4);
                        continue;
                    }
                    if (!moving && !rides && !f.Nav.Turning && Clock > looked)
                    {
                        looked = Clock + 1.5;
                        var to = at - P.GlobalPosition;
                        float yaw = Mathf.Atan2(-to.X, -to.Z);
                        if (d > 0.4f && Mathf.Abs(Mathf.AngleDifference(P.Facing, yaw)) > 0.7f) f.Nav.Face(yaw);
                    }
                    continue;
                }
                // how the last walk went
                if (went && f.Nav.State == NavState.Failed && f.Nav.TargetName == name && f.Nav.Why != "with them")
                {
                    if (noWay == 0) noWay = Clock;
                    // (they turned round while one was on the stairs)
                    if (!rides && Mathf.Abs(at.Y - f.Me.Y) > 0.5f && Clock > step)
                    {
                        step = Clock + 4;
                        if (await OnTheirHeels(j, name) || await UpTo(j, who, close)) { noWay = 0; continue; }
                    }
                    if (Clock - noWay > FollowPatience) throw new McpToolException($"you cannot get to {name}, {d:0} m away: {f.Nav.Why}");
                    if (next < Clock - 0.5) { next = Clock + 4; j.Doing = $"looking for a way to {name}: {f.Nav.Why}"; }
                }
                else if (went && f.Nav.State == NavState.Arrived && f.Nav.TargetName == name && !asNear &&
                    (f.Nav.Why?.StartsWith("arrived") != true || Flat(f.Me - goneFrom) < 0.7f && Flat(at - goneTo) < 1f))   // (or it is there already, and yet not with them)
                {
                    if (await AtTheGate(j, who)) continue;
                    if (!rides && Clock > step)
                    {
                        step = Clock + 4;
                        if (await UpTo(j, who, close)) { noWay = 0; continue; }
                    }
                    // (as near as one gets: till they are elsewhere, or once in a while)
                    asNear = true; stood = at; next = Clock + 10;
                    j.Doing = boat ? $"on the bank: {name} is in a boat, {d:0} m off (boat_board to row after them)" : $"as near to {name} as {(rides ? "the horse gets" : "you can walk")}, {d:0} m off";
                }
                if (Clock < next && !(asNear && Flat(at - stood) > 3f)) continue;
                asNear = false;
                next = Clock;
                if (noWay == 0) j.Doing = $"on the way to {name}";
                nearest = Math.Min(nearest, d);
                goneFrom = f.Me; goneTo = at; went = true;
                f.Nav.Go(() => Named(name)?.Ground, close * 0.8f, d > close + 3f ? Pace.Sprint : Pace.Run, name, boat && !P.Swimming);
            }
        }

        // ---------------------------------------------------------------- up the stairs after them

        /// <summary>Where the one that is followed has walked, a point every half metre: the way finder knows one floor at a time, so from
        /// one to another it is their own steps one follows.</summary>
        readonly List<Vector3> trail = new();
        string trailOf;

        /// <summary>Every frame while a job goes on (Tick).</summary>
        void KeepTrail()
        {
            if (job.Name != FollowName || Named(trailOf) is not { } who) return;
            if (OnHorse(who) || InBoat(who) || who.OnTrain || who.InCarriage || who.Rig.Swimming) { trail.Clear(); return; }
            var at = who.GlobalPosition;
            if (trail.Count > 0)
            {
                float step = trail[^1].DistanceTo(at);
                if (step < 0.5f) return;
                if (step > 3f) trail.Clear();   // (carried off, or a fall)
            }
            trail.Add(at);
            if (trail.Count > 240) trail.RemoveRange(0, 60);
        }

        /// <summary>To the last of their steps on this floor, and on from there in their footsteps. False: they left none that lead there.</summary>
        async Task<bool> OnTheirHeels(Job j, string name)
        {
            // (halfway up the stairs, or on a rock: from here on; else from the last of them on this floor)
            int from = trail.FindLastIndex(p => p.DistanceTo(f.Me) < 0.9f);
            bool here = from >= 0;
            if (!here) from = trail.FindLastIndex(p => Mathf.Abs(p.Y - f.Me.Y) < 0.5f);
            if (from < 0 || from == trail.Count - 1) return false;
            j.Doing = $"going {(trail[^1].Y > f.Me.Y ? "up" : "down")} after {name}, in their footsteps";
            var foot = trail[from];
            if (!here && await Walk(j, () => foot, 0.5f, "the stairs", most: 20) != null) return false;
            var way = trail.Skip(Math.Max(0, trail.IndexOf(foot)) + 1).ToList();
            try
            {
                foreach (var p in way)
                {
                    double end = Clock + 2.5;
                    while (Flat(p - f.Me) > 0.4f || P.OnCliff && Mathf.Abs(p.Y - f.Me.Y) > 0.4f)   // (up a rock the next step is over one's head)
                    {
                        if (Clock > end || P.Riding != null || P.Seated != null) return false;
                        // (far enough: a step short of them)
                        if (Named(name) is { } who && (P.OnCliff ? who.Rig.Pose == RigPose.Cliff && who.Ground.DistanceTo(f.Me) < 1.8f : Flat(who.Ground - f.Me) < 1.6f && Mathf.Abs(who.Ground.Y - f.Me.Y) < 0.6f)) return true;
                        var d = p - f.Me;
                        if (Flat(d) > 0.15f) W.Cam.Yaw = Mathf.Atan2(-d.X, -d.Z);
                        Hold(GameInput.Forward, true);
                        await j.C.Frames(1);
                    }
                }
                return true;
            }
            finally { Hold(GameInput.Forward, false); }
        }

        /// <summary>In the mountains, where walking ends and they left no steps one can go in: up (or down) to them by a way of one's own, as climb_to
        /// goes. True when one has got to them.</summary>
        async Task<bool> UpTo(Job j, RemotePlayer who, float close)
        {
            string name = who.PlayerName;
            bool Afoot(RemotePlayer w) => !w.OnTrain && !w.InCarriage && !OnHorse(w) && !InBoat(w);
            if (!High(who.Ground) && !High(f.Me) || UnderMountain(who.Ground) || UnderMountain(f.Me) || !Afoot(who) || who.Rig.Pose == RigPose.Cliff) return false;
            if (Flat(who.Ground - f.Me) <= close && Mathf.Abs(who.Ground.Y - f.Me.Y) < 1.8f) return false;
            var last = who.Ground;
            f.Nav.Stop("climbing");
            // (while they hang on the rock, or fly, it is where they last stood that one goes to)
            return await Trek(j, () =>
            {
                if (Named(name) is not { } w || !Afoot(w)) return null;
                if (w.Rig.Grounded && w.Rig.Pose != RigPose.Cliff) last = w.Ground;
                return last;
            }, close, name, most: 240) == null;
        }

        // ---------------------------------------------------------------- what carries people

        static bool OnHorse(RemotePlayer o) => (o.Latest.Flags & StateFlags.OnHorse) != 0 && o.Latest.Horse?.StartsWith("boat") != true;
        static bool InBoat(RemotePlayer o) => (o.Latest.Flags & StateFlags.OnHorse) != 0 && o.Latest.Horse?.StartsWith("boat") == true;

        /// <summary>What was tried since they got on what they ride.</summary>
        sealed class Trip { public double Missed, Off, Shaft, Coach; public bool Whistled; public int Mounts; }

        /// <summary>On and off with them: trains, cabins, horses, the mine's lift. True: that is what one is at, there is nothing to walk.</summary>
        async Task<bool> Along(Job j, RemotePlayer who, Trip t)
        {
            string name = who.PlayerName;
            var rail = W.Feature<RailwayFeature>();
            var cable = W.Feature<CableCarFeature>();
            if (W.Feature<Carriages.CarriagesFeature>() is { } coaches)
            {
                // (behind them on the box, or beside them: as long as they sit in it)
                var theirs = coaches.SeatOf(who)?.In;
                if (P.Riding is Carriages.Carriage seat)
                {
                    if (seat == theirs) { j.Doing = $"riding along with {name} in the carriage"; return true; }
                    if (Mathf.Abs(seat.MoveSpeed) < 1f) { coaches.GetOut(); await j.C.Frames(10); }
                    else j.Doing = "getting out as soon as the carriage stands";
                    return true;
                }
                if (theirs != null && coaches.FreeSeat(theirs) >= 0 && Mathf.Abs(theirs.MoveSpeed) < 1f && Flat(theirs.GlobalPosition - f.Me) < 40f && Clock > t.Coach)
                {
                    f.Nav.Stop("to the carriage");
                    if (P.Riding is Horse) { W.Feature<HorsesFeature>()?.Dismount(); await j.C.Frames(10); }
                    j.Doing = $"getting into the carriage with {name}";
                    bool Waits() => GodotObject.IsInstanceValid(theirs) && coaches.FreeSeat(theirs) >= 0 && Mathf.Abs(theirs.MoveSpeed) < 1f;
                    if (P.Riding == null && await Walk(j, () => theirs.InteractPoint, theirs.InteractRadius * 0.8f, "the carriage", Waits, most: 30) == null && Waits()) coaches.GetIn(theirs);
                    // (it drove off, or there is no way to it: after it on foot or on horseback, and try again later)
                    if (P.Riding == null) t.Coach = Clock + 6;
                    await j.C.Frames(10);
                    return true;
                }
            }
            bool inCabin = who.OnTrain && who.Latest.TrainCar >= CableCarFeature.NetCar, onTrain = who.OnTrain && !inCabin;

            if (P.Riding is TrainCar or CableCabin)
            {
                bool train = P.Riding is TrainCar;
                t.Missed = 0;
                if (train ? onTrain : inCabin) { j.Doing = $"riding along with {name}"; return true; }
                j.Doing = $"getting off after {name} at the first stop";
                if (train && rail.Train.State == TrainState.Dwelling && rail.Train.AtStation != null) rail.Alight();
                else if (!train && cable.RidingCabin.State.Dock >= 0) cable.Alight();
                await j.C.Frames(10);
                return true;
            }
            if (who.OnTrain)
            {
                f.Nav.Stop("they got on");
                if (P.Riding is Horse) { W.Feature<HorsesFeature>()?.Dismount(); await j.C.Frames(10); }
                string prompt = onTrain ? "Board the train" : "Ride the cable car", what = onTrain ? "the train" : "the cable car";
                if (f.FindNear(i => i.InteractPrompt.StartsWith(prompt) && i.CanInteract(P), f.Me, 80f) is { } door)
                {
                    j.Doing = $"getting on {what} with {name}";
                    // (only as long as it stands there: the door goes along with what it is a door of)
                    if (f.InReach(door) || await Walk(j, () => door.InteractPoint, Math.Max(0.6f, door.InteractRadius * 0.55f), what, () => door.CanInteract(P), most: 40) == null)
                        try { await f.Use(j.C, door, what, 12f); await j.C.Frames(10); }
                        catch (McpToolException) { }   // (it left: found out below)
                    if (P.Riding != null) return true;
                }
                if (t.Missed == 0) t.Missed = Clock;
                if (Clock - t.Missed > 5)
                    throw new McpToolException(onTrain ? $"{name} {(rail.Train.State == TrainState.Dwelling ? $"is on the train at {rail.Train.AtStation?.Name}, too far off for you to catch it" : $"went off on the train without you, next stop {rail.Train.NextStop?.Name}")}: train_board takes the next one, then follow_player again"
                        : $"{name} went off in the cable car without you: cablecar_ride takes the next cabin, then follow_player again");
                return true;
            }
            t.Missed = 0;

            var horses = W.Feature<HorsesFeature>();
            if (OnHorse(who))
            {
                t.Off = 0;
                if (P.Riding == null && horses?.LastRidden is { } own && t.Mounts < 2 && !P.Swimming && !(W.Feature<HallsFeature>()?.PlayerIn ?? false))
                {
                    if (own.CanInteract(P) && Flat(own.GlobalPosition - f.Me) < 40f)
                    {
                        t.Mounts++;
                        j.Doing = $"getting on {own.Look.Name} to ride after {name}";
                        f.Nav.Stop("to the horse");
                        try { await f.Use(j.C, own, own.Look.Name); await j.C.Frames(10); }
                        catch (McpToolException e) { j.Note($"could not get on {own.Look.Name}: {e.Message}"); }
                        return P.Riding != null;
                    }
                    if (!t.Whistled && own.Rider == null && !own.Puppet) { t.Whistled = true; horses.Whistle(own); }
                }
                return false;
            }
            t.Whistled = false; t.Mounts = 0;
            if (P.Riding is Horse)
            {
                // (they are on foot again: so is one who has caught up with them)
                if (Flat(who.Ground - f.Me) > 12f) { t.Off = 0; return false; }
                if (t.Off == 0) t.Off = Clock;
                if (Clock - t.Off < 2) return false;
                f.Nav.Stop("getting off");
                horses.Dismount();
                await j.C.Frames(10);
                return true;
            }

            // down in the mine, or up again: by the lift, with them if they step in, else after them (never ringing it away from under them)
            if (W.Feature<MineFeature>() is { } mine && W.Feature<HallsFeature>()?.PlayerIn == true && P.Riding == null)
            {
                bool inCage = mine.CageHolds(who.Ground), apart = mine.Holds(who.Ground) != mine.PlayerIn;
                if (mine.Running && mine.PlayerInCage) { f.Nav.Stop("in the lift"); j.Doing = inCage ? $"in the lift with {name}" : "in the lift"; return true; }
                if (inCage && !apart && !mine.PlayerInCage && mine.LiftIsAt(mine.PlayerIn ? 1 : 0))
                {
                    int end = mine.PlayerIn ? 1 : 0;
                    await Walk(j, () => mine.LiftSpot(end, true), 0.8f, "the lift", () => mine.LiftIsAt(end) && Named(name) is { } still && mine.CageHolds(still.Ground), most: 15);
                    return true;
                }
                if (apart && !mine.Running)
                {
                    if (inCage) { t.Shaft = 0; f.Nav.Stop("they are in the lift"); j.Doing = $"by the shaft, waiting for {name} to step out of the lift"; return true; }
                    if (t.Shaft == 0) t.Shaft = Clock;
                    if (Clock - t.Shaft < 1.5) return true;
                    t.Shaft = 0;
                    f.Nav.Stop("to the lift");
                    await Lift(j, mine, mine.PlayerIn ? 0 : 1);
                    return true;
                }
            }
            t.Shaft = 0;
            return false;
        }

        /// <summary>The way ends at Emberhold's gate, and they are behind it: knocks, and waits till it stands open.</summary>
        async Task<bool> AtTheGate(Job j, RemotePlayer who)
        {
            if (W.Feature<DwarfHoldFeature>()?.Gate is not { } gate || W.Feature<HallsFeature>() is not { } halls || halls.PlayerIn || !halls.In(who.Ground)) return false;
            if (Flat(gate.InteractPoint - f.Me) > 12f) return false;
            await Knock(j);
            f.Nav.Go(() => Named(who.PlayerName)?.Ground, 2.4f, Pace.Run, who.PlayerName);
            return true;
        }
    }
}
