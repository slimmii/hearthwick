// The job mine: down into the mine under Emberhold (by the lift, if one is up in the city), to a level of it, and there block after block: a gem
// that shows in a wall first, else a tunnel to where there is most new rock to see (Dwarves/Model/MinePlan.Prospect.cs, which knows no more than
// a miner's eyes do). It ends with so many gems, when there is no room for more, or as the bell rings; with up it takes the lift back.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public sealed partial class AgentJobs
    {
        void RegisterMine(McpRegistry r)
        {
            r.Add("mine", "A job: digs for gems in the mine under the Halls of Emberhold till it has count of them, your bag has no room for more or the morning bell rings. From the city it takes the lift down (you need a pickaxe: walk_to mine_smith, interact); " +
                "it digs out the gems that show in the walls and makes tunnels to find more. The deeper, the dearer the gems and the harder the stone. up: takes the lift back to the city at the end (Kaupi's stall there buys gems at half; the traders in the valley who want them pay double). " +
                "It keeps going while you talk, look or wait; with no arguments it waits for the job again, stop ends it.", S.Object(
                    ("count", S.Int("How many gems (default 10).", 1, 200)),
                    ("level", S.Str("gallery (the upper one), lower or deep. Default: the one you are on, or deep if you come down from the city.", MineFeature.Levels)),
                    ("up", S.Bool("Back up to the city afterwards (default false).")), WaitArg), (c, a) => Tool(c, a, "mine", () =>
                {
                    var m = W.Feature<MineFeature>();
                    if (m?.Plan == null) throw new McpToolException("this world has no mine");
                    if (W.Feature<HallsFeature>()?.PlayerIn != true) throw new McpToolException("the mine is under the Halls of Emberhold: go there first (walk_to mine; the gate opens at a knock: interact)");
                    if (!m.HasPick) throw new McpToolException("you have no pickaxe: Tinna, the toolsmith by the lift, makes you one (walk_to mine_smith, interact)");
                    if (m.CartState != null) throw new McpToolException("you are in a cart: hop out first (input_tap jump)");
                    int level = a.Str("level") is { Length: > 0 } l ? Array.IndexOf(MineFeature.Levels, l) : m.PlayerIn ? m.LevelHere : 2;
                    if (level < 0) throw new McpToolException($"no level '{a.Str("level")}': {string.Join(", ", MineFeature.Levels)}");
                    if (!m.RoomOn(level)) throw new McpToolException("your bag has no room for any gem that lies there: sell some first (trader_list)");
                    int count = a.Int("count", 10);
                    bool up = a.Bool("up", false);
                    return j => Mine(j, m, level, count, up);
                }), mutates: true, timeout: 280);
        }

        async Task<string> Mine(Job j, MineFeature m, int level, int count, bool up)
        {
            await OnFoot(j);
            if (P.HandsFull) throw new McpToolException("your hands are full");
            if (!m.PlayerIn) await Lift(j, m, 1);
            int blocks = m.Dug;
            string why = null;
            var no = new HashSet<int>();
            int failed = 0;
            void Tell() => j.More["blocks"] = m.Dug - blocks;
            while (why == null && j.All < count)
            {
                Tell();
                if (m.Closing) { why = "the bell rings: the mountain is closing"; break; }
                if (!m.PlayerIn) { why = "you are not in the mine any more"; break; }
                if (!m.RoomOn(level)) { why = "your bag has no room for more of the gems here"; break; }
                if (!m.OnLevel(level))
                {
                    j.Doing = $"on the way to the {MineFeature.Levels[level]} level";
                    if (await Walk(j, () => m.PlaceOf(MineFeature.Levels[level]), 1.2f, "the " + MineFeature.Levels[level] + " level", () => !m.Closing) is string no0 && !m.Closing) throw new McpToolException("could not walk there: " + no0);
                    if (!m.OnLevel(level) && !m.Closing && ++failed > 3) throw new McpToolException("could not get to that level");
                    continue;
                }
                if (m.Next(level, no.Contains) is not { } step) { why = "there is nothing left to dig on this level"; break; }
                j.Doing = step.Gem ? $"at a {m.GemIn(step.Block)} in the wall" : "digging a tunnel";
                if (!m.Reaches(step.Block) || Flat(m.StandIn(step.Stand) - P.GlobalPosition) > 1.1f)
                {
                    if (await Walk(j, () => m.StandIn(step.Stand), 0.45f, "the rock face", () => m.ThereIs(step.Block) && !m.Closing) is string no1)
                    {
                        if (no1 == "it is gone") continue;
                        if (!m.Reaches(step.Block)) { no.Add(step.Block); if (++failed > 6) { why = "could not get at the rock: " + no1; break; } continue; }
                    }
                }
                string gem = m.GemIn(step.Block);
                int gems = m.GemsFound, had = gem == null ? 0 : Bag.Count(gem);
                m.DigAt(step.Block);
                double end = Godot.Time.GetTicksMsec() / 1000.0 + 9;
                while (m.ThereIs(step.Block) && m.PlayerIn && Godot.Time.GetTicksMsec() / 1000.0 < end) await j.C.Frames(1);
                m.DigAt(-1);
                if (m.ThereIs(step.Block)) { no.Add(step.Block); if (++failed > 6) { why = "the pickaxe does not get at the rock here"; break; } continue; }
                failed = 0;
                if (m.GemsFound > gems && gem != null && Bag.Count(gem) > had) j.Add(gem);
            }
            Tell();
            // (the bell brings everybody up by itself; whoever is by the lift may as well take it)
            if (up && m.PlayerIn && !m.Closing) await Lift(j, m, 0);
            else if (m.Closing && m.PlayerIn) { j.Doing = "being hauled up"; for (int i = 0; i < 60 && m.PlayerIn; i++) await j.C.Seconds(1); }
            j.More["in"] = m.PlayerIn ? "the mine" : "the city";
            return why;
        }

        /// <summary>By the lift to an end of it (0 the city, 1 the mine): rings for it if it is away, walks in, pulls the lever.</summary>
        async Task Lift(Job j, MineFeature m, int to, Func<bool> all = null)
        {
            int from = 1 - to;
            j.Doing = to == 1 ? "on the way down in the lift" : "on the way up in the lift";
            for (int tries = 0; tries < 4; tries++)
            {
                await j.C.WaitUntil(() => !m.Running, 30, "the lift");
                if (!m.LiftIsAt(from))
                {
                    if (await Walk(j, () => m.LiftSpot(from, false), 1f, "the lift's bell") is string no) throw new McpToolException("could not walk to the lift: " + no);
                    if (!m.Running && !m.LiftIsAt(from) && m.RingFor(from) is string silent) j.Note(silent);
                    await j.C.Frames(5);
                    await j.C.WaitUntil(() => !m.Running, 30, "the lift");
                    if (!m.LiftIsAt(from)) continue;
                }
                if (await Walk(j, () => m.LiftSpot(from, true), 0.8f, "the lift", () => m.LiftIsAt(from)) is string away) { if (away == "it is gone") continue; throw new McpToolException("could not walk into the lift: " + away); }
                await j.C.Frames(6);
                if (!m.PlayerInCage) continue;
                // (whoever comes along steps in first)
                if (all != null) await j.C.WaitUntil(() => all() || !m.PlayerInCage || m.Running, 90, "them to step into the lift");
                if (m.Running) { await j.C.WaitUntil(() => !m.Running, 30, "the lift"); await j.C.Frames(10); if (m.PlayerIn == (to == 1)) return; continue; }
                if (m.PullLever() is string why) throw new McpToolException(why);
                await j.C.Frames(5);
                await j.C.WaitUntil(() => !m.Running, 30, "the lift");
                await j.C.Frames(10);
                if (m.PlayerIn == (to == 1)) return;
            }
            throw new McpToolException("the lift would not take you: try mine_lift yourself");
        }
    }
}
