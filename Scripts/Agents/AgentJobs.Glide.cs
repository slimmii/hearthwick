// The job glide_to: by paraglider to a place, or as far as the wing carries in a direction: finds a place near by to run off (WingRoute.Leaps), goes there, leaps,
// opens the wing, flies round the mountains (WingRoute.Need, WingPilot) and circles down by the place; what is left it walks. What it cannot
// reach by air it flies as near to as it gets, if that is worth it. In the air already, it takes over from there.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        void RegisterGlide(McpRegistry r)
        {
            r.Add("glide_to", "A job: flies to a place with your paraglider: walks to where one can leap off near you, opens the wing, flies there round the mountains, circles down and walks the last bit. You have to be up high " +
                "(a summit, a ledge in the mountains: climb_to, or cablecar_ride): a wing sinks a metre for every eight it flies. If the place is too far it flies as near as it gets and walks on. " +
                "With bearing instead of a place it flies that way as far as the wing carries (for a contest). In the air already, it flies on from there. " +
                "It keeps going while you talk or look; with no arguments it waits for it again, stop ends it (in the air: the wing stays open, and you steer).", S.Object(
                    ("to", S.Str("Where: a name from places, a lot, a player, ...")), ("x", S.Num("Or: east-west, metres.")), ("z", S.Num("... and north-south, metres (north is -z).")),
                    ("bearing", S.Num("Or: as far as it goes this way (compass degrees: 0 north, 90 east, 180 south, 270 west).", 0, 360)), WaitArg), (c, a) => Tool(c, a, "glide_to", () =>
                {
                    bool far = a.Has("bearing") && !a.Has("to") && !a.Has("x");
                    (Func<Vector3?> At, string Name, float Within) t = far ? (null, AgentTools.CompassName((float)a.Num("bearing", 180)), 0f) : Where(a);
                    if (P.Riding is not null and not Horses.Horse) throw new McpToolException("you are riding: get off first");
                    if (P.Swimming) throw new McpToolException("you are in the water: the wing is for high places");
                    if (P.Mermaid) throw new McpToolException("a mermaid does not fly");
                    if (UnderMountain(f.Me)) throw new McpToolException("you are under the mountain: get out first");
                    if (!far && Flat(t.At().Value - f.Me) < 60f) throw new McpToolException($"{t.Name} is {Flat(t.At().Value - f.Me):0} m away: walk_to or climb_to");
                    float bearing = (float)a.Num("bearing", 0);
                    return j => Glide(j, far ? null : t.At, t.Name, t.Within, bearing);
                }), mutates: true, timeout: 280);
        }

        static Task<WingRoute> wings;
        static ulong wingsMade;

        /// <summary>The air over the world, worked out beside the game; anew when it is old (somebody may have built since).</summary>
        Task<WingRoute> Wings()
        {
            ulong now = Godot.Time.GetTicksMsec();
            if (wings != null && !wings.IsFaulted && now - wingsMade < 600_000) return wings;
            wingsMade = now;
            var hf = W.HF;
            return wings = Task.Run(() => new WingRoute(hf));
        }

        /// <summary>What to fly: from where (none: in the air already), the way to the landing.</summary>
        sealed class Flight { public WingRoute.Leap? From; public WingRoute.Need Need; public bool Short; }

        async Task<string> Glide(Job j, Func<Vector3?> to, string name, float within, float bearing)
        {
            var c = j.C;
            if (to != null) j.More["to"] = name;
            if (!P.Gliding) await OnFoot(j);
            var air = await Off(c, Wings());
            var map = await Off(c, Navigator.Map(W));
            var hf = W.HF;
            var stands = Standing();
            float rad = Mathf.DegToRad(bearing);
            var way = new P2(Mathf.Sin(rad), -Mathf.Cos(rad));
            Vector3? took = null;
            float flown = 0f;
            var bumps = new Bumps();
            P2 land = default;
            for (int tries = 0; ; tries++)
            {
                if (to != null && to() == null) throw new McpToolException($"{name} is gone");
                var goal = to?.Invoke() is Vector3 g ? new P2(g.X, g.Z) : (P2?)null;
                bool up = P.Gliding;
                var me = f.Me;
                j.Doing = up ? "looking where the wing gets to" : "looking for a place to leap off";
                var extra = bumps.Extra();
                var plan = await Off(c, Task.Run(() => Plan(air, hf, map, stands, extra, new P2(me.X, me.Z), me.Y, up, goal, way)));
                if (plan == null)
                {
                    if (took != null) break;   // (it flew, and there is no more to fly)
                    throw new McpToolException(goal == null ? "there is nowhere to leap off near you: get up high first (climb_to a summit, or cablecar_ride)"
                        : $"the wing does not get you any nearer to {name} from here: you are not high enough, or something higher stands between (climb_to a summit first, or cablecar_ride; or walk_to)");
                }
                land = plan.Need.To;
                if (plan.From is { } leap && await Leap(j, leap) is string no)
                {
                    // (another place, then)
                    bumps.Add(new Vector3(leap.At.X, leap.Y, leap.At.Z), 5f);
                    if (tries >= 4) throw new McpToolException($"could not get off the ground: {no}");
                    continue;
                }
                took ??= f.Me;
                // (as far as it goes was reckoned with something in hand: what is left of that near the end takes one farther still)
                for (int more = 0; await Fly(j, new WingPilot(hf, air, plan.Need, plan.Short), name, to != null, plan.Short && more < 6); more++)
                {
                    var here = f.Me;
                    if (await Off(c, Task.Run(() => Plan(air, hf, map, stands, null, new P2(here.X, here.Z), here.Y, true, goal, way))) is { } next &&
                        (!next.Short || (goal is P2 g2 ? (land - g2).Length - (next.Need.To - g2).Length : Ahead(next.Need.To - land, way)) > 25f)) { plan = next; land = next.Need.To; }
                    else more = 6;
                }
                if (plan.Short && goal != null) j.Note($"the wing does not carry as far as {name}: the last {(land - goal.Value).Length:0} m on foot");
                flown += P.Flown;
                j.More["flown_m"] = Math.Round(flown);
                j.More["came_down_at"] = McpCtx.V3(f.Me);
                // (folded against a rock on the way: once more from there, if that gets one on)
                if (tries >= 4 || Flat(new Vector3(land.X, 0f, land.Z) - f.Me) < 60f) break;
                await Settle(c);
            }
            j.More["straight_m"] = Math.Round(Flat(f.Me - took.Value));
            if (to == null) return $"down, {Flat(f.Me - took.Value):0} m from where you leapt off";
            await Settle(c);
            if (to() is not Vector3 last) return "down (whom you flew to is gone)";
            if (There(last, within)) return $"you are at {name}";
            j.Doing = $"walking the last bit to {name}";
            string why = High(f.Me) || High(last) ? await Trek(j, to, within, name) : await Walk(j, () => to() ?? last, within, name);
            return why == null ? $"you are at {name}" : throw new McpToolException($"you came down {Flat(last - f.Me):0} m from {name}, but the way from there: {why}");
        }

        /// <summary>Back on one's feet after coming down.</summary>
        async Task Settle(McpCtx c)
        {
            for (double end = Clock + 6; Clock < end && !P.IsOnFloor() && !P.Swimming && !P.OnCliff && !P.Wedged;) await c.Frames(1);
            if (P.OnCliff) await Drop(c);
        }

        /// <summary>From where to leap, and where to come down. Null: the wing is of no use here. (Off the main thread.)</summary>
        static Flight Plan(WingRoute air, Heightfield hf, CoarseMap map, Func<float, float, bool> stands, Func<float, float, float> extra, P2 me, float y, bool up, P2? goal, P2 way)
        {
            var leaps = up ? new List<WingRoute.Leap>() : air.Leaps(new RockRoute(hf, map, stands, extra).Round(me, 75f));
            if (!up && leaps.Count == 0) return null;
            // all the way there, from the place soonest got to
            if (goal is P2 g && air.LandingBy(g) is P2 land)
            {
                var need = air.NeedTo(land);
                if (up) { if (y > need.Height[air.At(me)]) return new Flight { Need = need }; }
                else foreach (var l in leaps) if (l.OutY > need.Height[air.At(l.Out)]) return new Flight { From = l, Need = need };
            }
            // as near (or as far that way) as it goes, from the few places that promise most
            var from = up ? new List<WingRoute.Leap?> { null } : leaps.OrderByDescending(l => l.OutY - l.Time * 0.4f + 12f * Toward(l, goal is P2 gg ? Unit(gg - me) : way)).Take(5).Select(l => (WingRoute.Leap?)l).ToList();
            WingRoute.Leap? best = null; P2 bestAt = default; float bestD = float.MaxValue;
            foreach (var l in from)
            {
                var got = air.From(l?.Out ?? me, l?.OutY ?? y);
                for (int i = 0; i < got.Length; i++)
                {
                    if (float.IsNegativeInfinity(got[i])) continue;
                    var p = air.Mid(i);
                    float d;
                    if (goal is P2 to) d = (p - to).Length;
                    else { var v = p - me; if (Ahead(v, way) < v.Length * 0.85f) continue; d = -v.Length; }
                    if (d >= bestD - 1f || !air.Lands(p.X, p.Z)) continue;
                    bestD = d; bestAt = p; best = l;
                }
            }
            // (only if it is worth the leap)
            if (bestD == float.MaxValue || !up && (goal is P2 there && bestD > (there - me).Length * 0.7f || goal == null && -bestD < 60f)) return null;
            return new Flight { From = best, Need = air.NeedTo(bestAt), Short = true };
        }

        static float Ahead(P2 v, P2 way) => v.X * way.X + v.Z * way.Z;
        static P2 Unit(P2 v) => v.Length > 0.01f ? new P2(v.X / v.Length, v.Z / v.Length) : new P2(0f, 1f);
        static float Toward(WingRoute.Leap l, P2 dir) => -MathF.Sin(l.Yaw) * dir.X - MathF.Cos(l.Yaw) * dir.Z;

        /// <summary>To the place, a run, a jump, and the wing open. Null when flying, or why not.</summary>
        async Task<string> Leap(Job j, WingRoute.Leap l)
        {
            var c = j.C;
            j.Doing = "on the way to a place to leap off";
            var at = new Vector3(l.At.X, l.Y, l.At.Z);
            if (await Trek(j, () => at, 1.2f, "a place to leap off", most: 200) is string no) return no;
            j.Doing = "leaping off";
            LetGo();
            f.Nav.Face(l.Yaw);
            for (int i = 0; i < 40 && f.Nav.Turning; i++) await c.Frames(1);
            float top = f.Me.Y;
            bool jumped = false;
            try
            {
                double end = Clock + 6;
                while (Clock < end)
                {
                    W.Cam.Yaw = l.Yaw;
                    Hold(GameInput.Forward, true); Hold(GameInput.Sprint, true);
                    // (a step or two to get up speed, then the jump, and again where it did not take one over the edge)
                    bool jump = P.IsOnFloor() && !P.OnCliff && new Vector2(P.Velocity.X, P.Velocity.Z).Length() > 6.5f;
                    Hold(GameInput.Jump, jump);
                    jumped |= jump;
                    if (P.GliderReady && P.Velocity.Y < 3f && P.OpenGlider()) return null;
                    if (P.OnCliff) { await Drop(c); return "ran into the rock"; }
                    if (P.Swimming) return "fell into the water";
                    await c.Frames(1);
                }
                return jumped ? "the ground did not fall away" : "could not get up speed";
            }
            finally { LetGo(); }
        }

        /// <summary>Flies till one is down (or the wing has folded). farther: also till near the landing with height to spare, which might take one
        /// farther; true then.</summary>
        async Task<bool> Fly(Job j, WingPilot pilot, string name, bool to, bool farther)
        {
            var c = j.C;
            try
            {
                while (P.Gliding)
                {
                    var p = P.GlobalPosition;
                    var (yaw, bar) = pilot.Steer(p.X, p.Y, p.Z, P.Facing);
                    W.Cam.Yaw = yaw;
                    Hold(GameInput.Forward, true);
                    Hold(GameInput.Sprint, bar > 0.5f);
                    Hold(GameInput.Walk, bar < -0.5f);
                    float d = pilot.Dist(p.X, p.Z);
                    if (farther && d < 150f && P.GlideOpen >= 1f && pilot.High(p.Y) > d * WingRoute.Loss + 14f) return true;
                    j.Doing = pilot.Circling ? "circling down to land" : to ? $"flying, {d:0} m to go to {name}" : $"flying {name}, {d:0} m to go";
                    j.More["high_m"] = Math.Round(p.Y - W.Terrain.HeightAt(p));
                    await c.Frames(1);
                }
                return false;
            }
            finally { LetGo(); j.More.Remove("high_m"); }
        }
    }
}
