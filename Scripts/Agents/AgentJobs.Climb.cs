// The job climb_to: to a place in the mountains, a summit, a ledge, a flower up there, all the way from wherever one is: walks to the foot of the rock,
// climbs, gets its breath back on the ledges, goes on. The way is RockRoute's (Model/, worked out off the main thread); it is gone with a
// player's keys: forward and the camera on one's feet, the four keys on the rock, letting oneself drop where it goes down. What
// goes otherwise than reckoned (a slip, something in the way) is reckoned anew from where one is then. glide_to and guide_player go the
// same way where there is rock (Trek).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Model;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        void RegisterClimb(McpRegistry r)
        {
            r.Add("climb_to", "A job: goes to a place in the mountains from wherever you are, a summit, a ledge, a cave's mouth, or x, z (edelweiss from harvest_list): walks to the foot of the rock, climbs it, rests on the ledges " +
                "when your breath runs low, and goes on till you are there. It also brings you down again: give it a place in the valley (glide_to is quicker, if you are high up). Some minutes for a summit. " +
                "It keeps going while you talk, look or wait; with no arguments it waits for it again, stop ends it.", S.Object(
                    ("to", S.Str("Where: a peak or another name from places, a lot, a player, ...")), ("x", S.Num("Or: east-west, metres.")), ("z", S.Num("... and north-south, metres (north is -z).")),
                    ("within", S.Num("How near is near enough, metres (default 2.5, a summit 5).", 1, 50)), WaitArg), (c, a) => Tool(c, a, "climb_to", () =>
                {
                    var (at, name, within) = Where(a);
                    if (UnderMountain(f.Me)) throw new McpToolException("you are under the mountain: get out first");
                    if (UnderMountain(at() ?? f.Me)) throw new McpToolException($"{name} is inside the mountain: walk_to goes there");
                    if (P.Riding is not null and not Horses.Horse) throw new McpToolException("you are riding: get off first");
                    return async j =>
                    {
                        j.More["to"] = name;
                        await OnFoot(j);
                        if (await Trek(j, at, within, name) is string no) throw new McpToolException(no);
                        return $"you are at {name}";
                    };
                }), mutates: true, timeout: 280);
        }

        /// <summary>Where a job is to go: `to` (a name, as walk_to) or x and z.</summary>
        (Func<Vector3?> At, string Name, float Within) Where(McpArgs a)
        {
            if (a.Str("to") is { Length: > 0 } to)
            {
                var t = AgentTools.Resolve(W, to) ?? throw new McpToolException($"don't know '{to}' (places, lot_list, look)");
                if (t.At() == null) throw new McpToolException($"{t.Name} is gone");
                bool peak = WorldLayout.Peaks.Any(p => p.Name == t.Name);
                return (t.At, t.Name, (float)a.Num("within", peak ? 5 : Math.Max(t.Within, 2.5f)));
            }
            if (!a.Has("x") || !a.Has("z")) throw new McpToolException("where to? to (a name from places) or x and z");
            float x = (float)a.ReqNum("x"), z = (float)a.ReqNum("z");
            if (!WorldLayout.Inside(x, z, WorldLayout.EdgeMargin)) throw new McpToolException("that is beyond the end of the world");
            var at = W.Terrain.OnGround(x, z);
            return (() => at, $"({x:0}, {z:0})", (float)a.Num("within", 2.5));
        }

        bool UnderMountain(Vector3 p) => W.Feature<HallsFeature>()?.In(p) == true || Caves.Caverns.At(p.X, p.Y + 0.9f, p.Z) != null && !Caves.Caverns.Covered(p.X, p.Z);

        /// <summary>Is this up in the mountains, where walk_to's map ends?</summary>
        static bool High(Vector3 p) => WorldLayout.Into(p.X, p.Z) > -1f;

        /// <summary>What a job has bumped into on its way: dearer cells for the next plan.</summary>
        sealed class Bumps
        {
            readonly List<(P2 At, float R)> at = new();
            public void Add(Vector3 p, float r = 3f) => at.Add((new P2(p.X, p.Z), r));
            public Func<float, float, float> Extra()
            {
                if (at.Count == 0) return null;
                var l = at.ToArray();
                return (x, z) => { float s = 0f; foreach (var (p, r) in l) if ((p - new P2(x, z)).Length < r) s += 12f; return s; };
            }
        }

        static Func<float, float, bool> Standing()
        {
            // (what is built in the mountains, houses on wild plots, is gone round)
            var lots = WorldLayout.Lots.Where(l => WorldLayout.Into(l.Center.X, l.Center.Z) > -30f).ToArray();
            return (x, z) => RockRoute.Stands(x, z) || lots.Any(l => WorldLayout.LotDist(new P2(x, z), l) < 0.6f);
        }

        /// <summary>All the way to a place, over the valley and up (or down) the rock. pause: stands and waits wherever it can while this is so.
        /// Null when there, or why not.</summary>
        async Task<string> Trek(Job j, Func<Vector3?> to, float within, string name, Func<bool> pause = null, double most = 1500)
        {
            var c = j.C;
            var hf = W.HF;
            var bumps = new Bumps();
            double end = Clock + most, waited = 0;
            float bestLeft = float.MaxValue;
            int sinceBest = 0;
            var map = await Off(c, Navigator.Map(W));
            var stands = Standing();
            try
            {
                for (int plans = 0; ; plans++)
                {
                    if (to() is not Vector3 goal) return $"{name} is gone";
                    if (There(goal, within)) return null;
                    LetGo();
                    var from = f.Me;
                    float breath = P.Winded ? 0f : P.Stamina;
                    if (P.IsOnFloor() || P.Swimming) breath = Cliffs.Stamina;   // (one gets it back before setting off)
                    var extra = bumps.Extra();
                    var way = await Off(c, Task.Run(() => new RockRoute(hf, map, stands, extra).Find(new P2(from.X, from.Z), new P2(goal.X, goal.Z), within, breath)));
                    if (way == null || way.Count == 0)
                    {
                        // (hanging on with too little breath for any way: down, and from there)
                        if (P.OnCliff) { await Drop(c); continue; }
                        if (WorldLayout.Storm(goal.X, goal.Z) > 0.12f) return $"{name} lies in the storm at the world's end: nobody gets through that";
                        return $"there is no way to {name} from here, not even climbing";
                    }
                    // (getting nowhere, however one tries it)
                    if (way[0].Left < bestLeft - 6f) { bestLeft = way[0].Left; sinceBest = 0; }
                    else if (++sinceBest > 7) return $"you do not get any nearer to {name}: something is in the way at ({f.Me.X:0}, {f.Me.Z:0}, {f.Me.Y:0} m up)";
                    if (Clock > end) return "it took too long";
                    string no = await GoAlong(j, way, to, goal, within, name, bumps, pause, end);
                    if (no != null) return no;
                }
            }
            finally { LetGo(); j.More.Remove("left_s"); }
        }

        bool There(Vector3 goal, float within) => !P.OnCliff && (P.IsOnFloor() || P.Swimming) && Flat(goal - f.Me) <= within && Mathf.Abs(goal.Y - f.Me.Y) < 3f;

        /// <summary>Waits for what is worked out beside the game.</summary>
        static async Task<T> Off<T>(McpCtx c, Task<T> t)
        {
            while (!t.IsCompleted) await c.Frames(1);
            return await t;
        }

        /// <summary>Lets go of the rock, and waits till one is down.</summary>
        async Task Drop(McpCtx c)
        {
            LetGo();
            Hold(GameInput.Walk, true);
            for (int i = 0; i < 30 && P.OnCliff; i++) await c.Frames(1);
            Hold(GameInput.Walk, false);
            for (double end = Clock + 6; Clock < end && !P.IsOnFloor() && !P.Swimming && !P.Wedged;) await c.Frames(1);
        }

        /// <summary>Goes along a way as far as it goes well. Null: there, or it has to be worked out anew; else why there is no going on.</summary>
        async Task<string> GoAlong(Job j, List<RockRoute.Step> way, Func<Vector3?> to, Vector3 goal, float within, string name, Bumps bumps, Func<bool> pause, double end)
        {
            var c = j.C;
            var hf = W.HF;
            int i = 0, stuck = 0;
            var last = f.Me;
            double sample = Clock, down = 0, gained = Clock;
            float least = float.MaxValue;
            while (true)
            {
                await c.Frames(1);
                var me = f.Me;
                if (There(goal, within) || Clock > end) return null;
                if (to() is not Vector3 now || Flat(now - goal) > Math.Max(5f, Flat(goal - me) * 0.15f)) return null;   // (they went elsewhere)

                // how far along
                // (by height too: on a wall a step on is a good deal higher, and hardly farther)
                float By(int k) { var v = To3(way[k]) - me; return Flat(v) + Mathf.Abs(v.Y) * 0.35f; }
                float near = By(i);
                for (int k = i + 1; k < Math.Min(way.Count, i + 9); k++) if (By(k) <= near + 0.1f) { i = k; near = By(k); }
                if (way[i].Left < least - 1f) { least = way[i].Left; gained = Clock; }
                float off = Flat(To3(way[i]) - me);
                if (off > 7f) return null;
                j.More["left_s"] = Math.Round(way[i].Left);

                // the valley: as walk_to does it, to where the mountains begin
                if (way[i].Valley && !P.OnCliff)
                {
                    int k = i;
                    while (k + 1 < way.Count && way[k + 1].Valley) k++;
                    if ((way[k].At - way[i].At).Length > 14f)
                    {
                        LetGo();
                        bool all = k == way.Count - 1;
                        var foot = all ? goal : To3(way[k]);
                        j.Doing = all ? $"walking to {name}" : $"walking to the foot of the rock, on the way to {name}";
                        string no = await Paused(j, () => all ? to() ?? goal : foot, all ? within : 1.5f, name, pause);
                        if (no == null) return null;
                        // (as near as one gets on foot is near enough to climb from)
                        if (Flat(foot - f.Me) > 25f) return $"could not walk there: {no}";
                        bumps.Add(foot, 6f);
                        return null;
                    }
                }

                // where to: a step or two on, no farther than the edge of what comes next
                int t = Math.Min(i + 1, way.Count - 1);
                // (up on one's feet over the edge: on to where it goes on, not back to the rock one has come up)
                if (!P.OnCliff && P.IsOnFloor()) while (t + 1 < way.Count && t < i + 6 && way[t].Rock && way[t].Y < me.Y + 0.6f && way[t + 1].Y > way[t].Y - 1f) t++;
                if (!way[i].Rock && !P.OnCliff) while (t + 1 < way.Count && !way[t + 1].Rock && t < i + 3 && !Edge(way, i, t + 1)) t++;
                var aim = t == way.Count - 1 && Flat(goal - me) < 6f ? goal : To3(way[t]);
                var d = aim - me;

                if (P.OnCliff)
                {
                    down = 0;
                    Hold(GameInput.Sprint, false); Hold(GameInput.Jump, false);
                    j.Doing = $"climbing, on the way to {name}";
                    var (gx, gz) = Cliffs.Grad(hf, P.CliffAt.X, P.CliffAt.Z);
                    var up = new Vector3(gx, 0f, gz).Normalized();
                    var right = new Vector3(-up.Z, 0f, up.X);
                    var dir = new Vector3(d.X, 0f, d.Z).Normalized();
                    float u = dir.Dot(up), s = dir.Dot(right);
                    // (it goes down from here: no climbing down, one lets oneself drop)
                    if (u < -0.6f && aim.Y < me.Y - 1.5f) { await Drop(c); return null; }
                    Hold(GameInput.Forward, u > 0.35f); Hold(GameInput.Back, u < -0.35f);
                    Hold(GameInput.Right, s > 0.4f); Hold(GameInput.Left, s < -0.4f);
                }
                else
                {
                    Hold(GameInput.Back, false); Hold(GameInput.Left, false); Hold(GameInput.Right, false);
                    bool stands = P.IsOnFloor() || P.Wedged;
                    if (stands && pause?.Invoke() == true) { LetGo(); last = me; sample = gained = Clock; continue; }
                    // breath for the rock that comes now
                    float need = 0f;
                    for (int k = i; k < Math.Min(way.Count, i + 3); k++) need = Math.Max(need, way[k].Need);
                    if (stands && need > 0f && (P.Winded || P.Stamina < Math.Min(Cliffs.Stamina - 1f, need + 25f)))
                    {
                        j.Doing = $"getting its breath back, on the way to {name}";
                        LetGo(); last = me; sample = gained = Clock;
                        continue;
                    }
                    j.Doing = $"on the way to {name}, over the mountains";
                    if (Flat(d) > 0.1f) W.Cam.Yaw = Mathf.Atan2(-d.X, -d.Z);
                    Hold(GameInput.Forward, true);
                    Hold(GameInput.Sprint, !way[t].Rock && !P.Swimming && Flat(goal - me) > 6f);
                    // (over a bank one can neither walk up nor hold on to: jumping)
                    Hold(GameInput.Jump, stuck is 1 or 2 && !P.Wedged && Clock - sample < 0.15);
                    // (a long slide: wherever it ends one looks again)
                    if (!stands && !P.Swimming) { if (down == 0) down = Clock; } else if (down > 0) { bool long_ = Clock - down > 1.2; down = 0; if (long_) return null; }
                }

                // (busy, and yet no farther: round about here there is something it did not reckon with)
                if (Clock - gained > 12) { bumps.Add(aim); if (P.OnCliff) await Drop(c); return null; }
                if (Clock - sample < (P.OnCliff ? 1.6 : 1.1)) continue;
                float moved = me.DistanceTo(last);
                last = me; sample = Clock;
                if (moved > (P.OnCliff ? 0.8f : 0.5f)) { stuck = 0; continue; }
                stuck++;
                // (wedged, one pushes on for a while and gets out of it: PlayerCharacter.Wedge)
                if (stuck < (P.Wedged ? 8 : 3)) continue;
                bumps.Add(aim);
                if (P.OnCliff) await Drop(c);
                return null;
            }
        }

        static Vector3 To3(RockRoute.Step s) => new(s.At.X, s.Y, s.At.Z);

        /// <summary>Would going straight from one step to a later one leave the way (over an edge, up a rock)?</summary>
        static bool Edge(List<RockRoute.Step> way, int i, int k)
        {
            var (a, b) = (To3(way[i]), To3(way[k]));
            for (int m = i + 1; m < k; m++)
            {
                float t = (m - i) / (float)(k - i);
                if (a.Lerp(b, t).DistanceTo(To3(way[m])) > 1.2f) return true;
            }
            return false;
        }

        /// <summary>Walks somewhere (Walk), standing still while it is to pause.</summary>
        async Task<string> Paused(Job j, Func<Vector3> to, float within, string name, Func<bool> pause)
        {
            while (true)
            {
                while (pause?.Invoke() == true) await j.C.Frames(3);
                string no = await Walk(j, to, within, name, pause == null ? null : () => !pause(), most: 900);
                if (no != "it is gone" || pause == null) return no;
            }
        }
    }
}
