// The job guide_player: follow_player the other way round: shows another player the way to a place. Goes ahead of them at their pace, stands and turns to
// them when they fall behind, goes on when they have come up, goes back for them when they stay away, takes them through Emberhold's gate, down
// in the mine's lift and up the rock, and is there when they are both there. When they do not come it tells the agent (Job.Call), who can say something.
using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Mcp;
using Hearthwick.Net;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        const string GuideName = "guide_player";

        void RegisterGuide(McpRegistry r)
        {
            r.Add(GuideName, "A job: shows a player the way to a place: for when somebody asks where something is, or to be brought there. You go ahead at their pace, wait and turn to them when they fall behind, " +
                "go back for them if they stay away, and it is done when you are both there. Up in the mountains it climbs with them. " +
                "It keeps going while you talk or look; with no arguments it waits on (it stops waiting when someone speaks to you, or when they do not come along: say something to them then), stop ends it.", S.Object(
                    ("to", S.Str("Where: a name from places, a lot, a villager, a trader, ...")), ("x", S.Num("Or: east-west, metres.")), ("z", S.Num("... and north-south, metres (north is -z).")),
                    ("player", S.Str("Whom: a player's name. Default: whoever spoke to you last.")),
                    ("lag", S.Num("How far they may fall behind before you wait, metres (default 11).", 5, 40)), WaitArg), (c, a) => Tool(c, a, GuideName, () =>
                {
                    var (name, _) = Whom(a, "guide whom");
                    var (at, place, within) = Where(a);
                    if (string.Equals(place, name, StringComparison.OrdinalIgnoreCase)) throw new McpToolException($"to {name} themselves? to is the place, player whom you take there");
                    if (P.Riding is not null and not Horses.Horse) throw new McpToolException("you are riding: get off first");
                    if (P.OnLadder != null) throw new McpToolException("you are on a ladder: get off it first");
                    float lag = (float)a.Num("lag", 11);
                    return j => Guide(j, new Led { Name = name, Lag = lag }, at, place, within);
                }), mutates: true, timeout: 280);
        }

        /// <summary>The player a job is about: `player`, or whoever spoke last.</summary>
        (string Name, RemotePlayer Who) Whom(McpArgs a, string ask)
        {
            if (NetFeature.Instance is not { Online: true } net) throw new McpToolException("there is nobody else here: you are not in a game with others");
            string all = string.Join(", ", net.Others.Select(o => o.PlayerName));
            string q = a.Str("player") is { Length: > 0 } asked ? asked.Trim() : f.LastSpeaker ?? throw new McpToolException($"{ask}? player: {all}");
            var who = Named(q) ?? net.Others.FirstOrDefault(o => o.PlayerName.Contains(q, StringComparison.OrdinalIgnoreCase))
                      ?? throw new McpToolException($"no player '{q}' here now ({(all.Length > 0 ? all : "nobody else is")})");
            return (who.PlayerName, who);
        }

        /// <summary>Whom one leads, and how that goes.</summary>
        sealed class Led { public string Name; public float Lag, Dist; public bool Waiting; public double Since, Gone, Called, Turned; public int Fetched; }

        /// <summary>How long one waits before the agent is told, before one goes back for them, and before one gives up.</summary>
        const double GuideCall = 15, GuideFetch = 25, GuidePatience = 240;

        /// <summary>Are they too far behind to go on? Stands turned to them while they are. Gives up in the end.</summary>
        bool Behind(Job j, Led l, Vector3 goal)
        {
            if (Named(l.Name) is not { } who)
            {
                if (l.Gone == 0) l.Gone = Clock;
                if (Clock - l.Gone > FollowGone) throw new McpToolException($"{l.Name} has left the valley");
                j.Doing = $"looking about for {l.Name}, who is gone";
                return true;
            }
            l.Gone = 0;
            var at = who.Ground;
            float up = Mathf.Abs(at.Y - f.Me.Y), d = Flat(at - f.Me) + (up > 4f ? up : 0f);
            l.Dist = d;
            j.More["behind_m"] = Math.Round(d, 1);
            float lag = OnHorse(who) ? l.Lag * 1.6f : l.Lag;
            // (ahead of one on the way there they are not behind)
            bool ahead = d < 25f && Flat(goal - at) < Flat(goal - f.Me) - 1.5f;
            bool wait = !ahead && d > (l.Waiting ? Mathf.Min(6f, lag * 0.6f) : lag);
            if (wait && !l.Waiting) { l.Since = Clock; l.Called = 0; }
            l.Waiting = wait;
            if (!wait) return false;
            j.Doing = $"waiting for {l.Name}, {d:0} m behind";
            double since = Clock - l.Since;
            if (since > GuidePatience) throw new McpToolException($"{l.Name} does not come along: {d:0} m away, and you have waited {GuidePatience / 60:0} minutes");
            if (since > GuideCall && l.Called == 0) { l.Called = Clock; j.Call = $"{l.Name} is {d:0} m behind and does not come: say something to them ({GuideName} with no arguments waits on)"; }
            if (Clock > l.Turned && !P.OnCliff && P.IsOnFloor() && P.Riding == null)
            {
                l.Turned = Clock + 1.5;
                var to = at - f.Me;
                float yaw = Mathf.Atan2(-to.X, -to.Z);
                if (Mathf.Abs(Mathf.AngleDifference(P.Facing, yaw)) > 0.5f) f.Nav.Face(yaw);
            }
            return true;
        }

        async Task<string> Guide(Job j, Led l, Func<Vector3?> to, string place, float within)
        {
            j.More["player"] = l.Name; j.More["to"] = place;
            if (P.Seated != null) { P.StandUp(); await j.C.WaitUntil(() => P.Seated == null && !P.Sitting, 5, "standing up"); }
            var mine = W.Feature<MineFeature>();
            var halls = W.Feature<HallsFeature>();
            for (int legs = 0; ; legs++)
            {
                if (legs > 12) throw new McpToolException($"you do not get to {place}");
                if (to() is not Vector3 goal) throw new McpToolException($"{place} is gone");
                bool under = UnderMountain(goal) || UnderMountain(f.Me);
                string no;
                if (!under && (High(goal) || High(f.Me)))
                {
                    await OnFoot(j);
                    no = await Trek(j, to, within, place, () => Behind(j, l, to() ?? goal));
                    if (no != null) throw new McpToolException(no);
                    break;
                }
                no = await Lead(j, l, to, within, place);
                if (no != null) throw new McpToolException($"you cannot get to {place}: {no}");
                // (there, or at a gate or a lift on the way)
                if (f.Nav.Why?.StartsWith("at Emberhold's gate") == true) { await Knock(j); continue; }
                if (mine != null && halls?.PlayerIn == true && mine.Holds(goal) != mine.PlayerIn)
                {
                    await Lift(j, mine, mine.PlayerIn ? 0 : 1, () =>
                    {
                        j.Doing = $"in the lift, waiting for {l.Name} to step in";
                        Behind(j, l, goal);
                        return Named(l.Name) is { } who && mine.CageHolds(who.Ground);
                    });
                    continue;
                }
                break;
            }
            // there: till they are too
            l.Waiting = true; l.Since = Clock; l.Called = 0;
            while (Behind(j, l, f.Me)) { j.Doing = $"at {place}, waiting for {l.Name}, {l.Dist:0} m behind"; await j.C.Frames(3); }
            if (Named(l.Name) is { } they && !f.Nav.Turning) { var v = they.Ground - f.Me; f.Nav.Face(Mathf.Atan2(-v.X, -v.Z)); }
            return $"you and {l.Name} are at {place}";
        }

        /// <summary>One stretch on foot (or on horseback) ahead of them, to the end or to a gate or a lift. Null when there, or why not.</summary>
        async Task<string> Lead(Job j, Led l, Func<Vector3?> to, float within, string place)
        {
            bool went = false;
            int again = 0;
            while (true)
            {
                await j.C.Frames(2);
                if (to() is not Vector3 goal) return $"{place} is gone";
                if (Behind(j, l, goal))
                {
                    if (f.Nav.Busy) f.Nav.Stop("waiting for them");
                    went = false;
                    // (they stay away: back to them)
                    if (Clock - l.Since > GuideFetch * (1 + l.Fetched) && l.Dist > 20f && l.Fetched < 3 && Named(l.Name) is { OnTrain: false, InCarriage: false } who && !InBoat(who) && !UnderMountain(who.Ground) && !UnderMountain(f.Me))
                    {
                        l.Fetched++;
                        j.Doing = $"going back for {l.Name}";
                        double since = l.Since;
                        await Walk(j, () => Named(l.Name)?.Ground ?? f.Me, 4f, l.Name, () => Named(l.Name) != null, true, 90);
                        l.Since = since;
                    }
                    continue;
                }
                if (f.Nav.Busy)
                {
                    j.Doing = $"showing {l.Name} the way to {place}, {f.Nav.Remaining:0} m to go";
                    float speed = Named(l.Name) is { } w ? OnHorse(w) ? Mathf.Abs(w.Latest.HorseSpeed) : w.Rig.Speed : 0f;
                    f.Nav.Pace = l.Dist > l.Lag * 0.65f ? Pace.Walk : speed > 6.5f ? Pace.Sprint : Pace.Run;
                    continue;
                }
                if (went)
                {
                    if (f.Nav.State == NavState.Arrived) return null;
                    if (++again > 2) return f.Nav.Why ?? "no way there";
                }
                if (Flat(goal - f.Me) <= within && Mathf.Abs(goal.Y - f.Me.Y) < 2.5f) return null;
                f.Nav.Go(to, within, Pace.Run, place);
                went = true;
            }
        }

        /// <summary>At Emberhold's gate: knocks, if it is shut, and waits till it stands open.</summary>
        async Task Knock(Job j)
        {
            if (W.Feature<DwarfHoldFeature>()?.Gate is not { } gate) return;
            j.Doing = "knocking at Emberhold's gate";
            if (gate.CanInteract(P)) await f.Use(j.C, gate, "the gate");
            await j.C.WaitUntil(() => gate.Along >= 1f, 40, "the gate to open");
        }
    }
}
