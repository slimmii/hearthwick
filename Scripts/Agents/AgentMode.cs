// Agent mode (--agent, docs/agents.md): this game is an AI agent's body in someone's multiplayer world, driven over MCP.
// It usually runs headless (no window: the gateway starts one per agent), at a modest frame rate, without what is only
// for the eye (clouds, splashes, footprints, the galleries).
//
// An agent plays fair and looks like any other player: what a player can do, it can do, the way a player does it, and
// it never jumps from place to place. So the MCP tools that are a tester's shortcuts are hidden (teleporting, setting
// the clock, filling the journal, the camera and the UI), the arguments that cheat are refused (a fish at once, the
// storm on), and the tools that act on something far off want the agent there first (a lot's build mode, a gate). The
// tools that would carry the player somewhere (train_board, cablecar_ride, horse_mount, seat_sit, fetch, go, teleport,
// sit...) are walked instead: AgentTools.Fair replaces them with walking there (Navigator: it holds the keys like a
// person) and pressing E on the thing. On top of that no tool may move the agent further than MaxNudge
// (PlayerCharacter.Teleport asks Guard): the little snap of sitting down is all. --agent-cheats lifts all of it.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;

namespace Hearthwick.Agents
{
    public static class AgentMode
    {
        /// <summary>This game is an agent's body (--agent).</summary>
        public static bool Active => Args.Has("agent");
        /// <summary>The agent plays by the rules (agent mode without --agent-cheats).</summary>
        public static bool Fair => Active && !Args.Has("agent-cheats");
        /// <summary>How far one tool may move the agent at most: the snaps a player gets too (off a horse, onto a seat or
        /// a ladder, up onto a ledge); anything farther is walked.</summary>
        public const float MaxNudge = 4f;
        /// <summary>The features an agent's game does without (only for the eye; it has no window).</summary>
        public static readonly string[] Unneeded =
        {
            "clouds", "foliage_push", "water_fx", "footprints", "snowfall", "world_perf", "planes_check", "wedge_check", "hitches",
            "prop_gallery", "character_gallery", "nature_gallery", "animal_gallery", "seat_gallery",
        };

        /// <summary>Tools an agent never sees: a tester's shortcuts, the window, the camera and the UI, the network (the
        /// agent's own game joins and leaves with agent_join / agent_leave).</summary>
        public static readonly HashSet<string> Hidden = new()
        {
            "player_teleport", "time_set", "game_new", "game_save", "get_screenshot", "camera_set", "camera_focus",
            "ui_list", "ui_click", "pointer", "plot_mode", "plot_pointer", "build_pointer", "build_tool", "sky_debug",
            "snowfall", "weather", "footprints", "world_perf", "planes_check", "wedge_check", "hitches", "graphics", "journal_note", "journal_open", "bag_put", "bag_open", "trade_open", "crystal_state", "shack", "hold", "halls", "nereids", "sea_places", "sea_life", "cave_go", "resident_nav",
            "net_host", "net_join", "net_leave", "agents_open", "agents_close", "agents_state", "pets_open", "boat_home",
            "shop_open", "carriage_open", "friend_note", "moon", "store_open", "project_view", "record_view", "archery_view", "soar_view", "sled_view", "crew_state", "crew_open", "crew_set",
        };

        /// <summary>Arguments an agent may not pass, and why.</summary>
        static readonly Dictionary<string, (string Arg, string Why)[]> refused = new()
        {
            ["fish_cast"] = new[] { ("quick", "fish bite in their own time: wait for one") },
            ["train_alight"] = new[] { ("force", "the train stops at every station: get off there") },
            ["train_drive"] = new[] { ("teleport", "walk up to the locomotive's cab yourself") },
            ["cablecar_drive"] = new[] { ("teleport", "walk into the cable car's station yourself") },
            ["storm_state"] = new[] { ("force", "the storm is where it is"), ("go", "walk there yourself, if you dare"), ("faint", "only the storm throws one down") },
            ["horse_look"] = new[] { ("id", "only the horse you ride: leave id out") },
            ["resident_edit"] = new[] { ("ui", "the character creator is for the eye: pass name, set or random") },
            ["dog_name"] = new[] { ("ask", "the naming card is for the eye: pass name") },
            ["glide"] = new[] { ("go", "climb up there and jump off yourself") },
            ["dive"] = new[] { ("go", "swim out there yourself"), ("air", "hold your breath like everyone else") },
            ["dolphin_pet"] = new[] { ("go", "swim out to the dolphins yourself (dolphin_list says where the pods are)") },
            ["harvest_pick"] = new[] { ("go", "walk (or dive) to it yourself: harvest_list gives x and z") },
            ["notice_read"] = new[] { ("go", "walk to the board on a town's plaza yourself"), ("open", "the page is for the eye"), ("map", "the map is for the eye") },
            ["boat_board"] = new[] { ("teleport", "walk to the boat's bank yourself (boat_list gives it)") },
            ["sleep"] = new[] { ("bed", "walk to a bed and lie down in it first (seat_sit with bed=true and its x, z from seat_list)") },
            ["hop"] = new[] { ("teleport", "walk up to the animal yourself (hop_list gives where it is)") },
            ["hop_back"] = new[] { ("now", "the spirit flies home in its own time") },
            ["gift_give"] = new[] { ("go", "walk up to them yourself (villager_list, resident_list)"), ("open", "the page is for the eye") },
            ["player_trade"] = new[] { ("go", "walk up to them yourself (walk_to their name)") },
            ["rune_touch"] = new[] { ("go", "walk up to the stone's face yourself (rune_list gives where the ones you know of stand)") },
            ["mine_state"] = new[] { ("go", "walk there yourself (walk_to mine)"), ("pickaxe", "Tinna, the toolsmith, gives you one (walk_to mine_smith, interact)"), ("renew", "the rock closes by itself, in the morning") },
            ["mine_lift"] = new[] { ("go", "walk into the cage yourself (walk_to mine_gallery goes as far as that)") },
            ["mine_dig"] = new[] { ("go", "walk up to the block yourself, or dig your way to it (ahead)") },
            ["cook"] = new[] { ("go", "walk up to a fire that burns yourself (cook_state lists those near; fire_make lights one)"), ("page", "the page is for the eye: pass herb and with") },
            ["spring_fill"] = new[] { ("go", "climb up there yourself (climb_to with the spring's name, spring_list)"), ("spring", "it is the one you stand by") },
            ["meal_eat"] = new[] { ("left", "it wears off by itself") },
            ["store_list"] = new[] { ("all", "you see what is in the houses near you: walk there") },
            ["store_put"] = new[] { ("go", "walk up to it yourself (store_list gives x and z; go in by the door)") },
            ["store_take"] = new[] { ("go", "walk up to it yourself (store_list gives x and z; go in by the door)") },
            ["store_lock"] = new[] { ("go", "walk up to it yourself (store_list gives x and z; go in by the door)") },
            ["project_give"] = new[] { ("go", "walk up to its board yourself (project_list gives x and z)") },
            ["project_tonight"] = new[] { ("go", "walk up to its board yourself (project_list gives x and z)") },
            ["project_drop"] = new[] { ("go", "walk up to its board yourself (project_list gives x and z)") },
            ["carriage_buy"] = new[] { ("go", "walk to the yard yourself (walk_to cartwright)") },
            ["carriage_keep"] = new[] { ("go", "walk to the yard yourself (walk_to cartwright)") },
            ["carriage_hitch"] = new[] { ("go", "walk up to the carriage yourself (carriage_list gives where it is)") },
            ["carriage_board"] = new[] { ("go", "walk up to the carriage yourself (carriage_list gives where it is)") },
            ["record_start"] = new[] { ("go", "walk to the record keeper yourself (walk_to records)") },
            ["archery_buy"] = new[] { ("go", "walk to the archery range yourself (walk_to archery)") },
            ["archery_start"] = new[] { ("go", "walk to the archery range yourself (walk_to archery)") },
            ["soar_start"] = new[] { ("go", "go up to Falka's platform yourself (climb_to or the cable car, then walk_to soaring)") },
            ["sled_start"] = new[] { ("go", "walk to the sled run yourself (walk_to sledding)"), ("by_hand", "for tests: say how instead") },
            ["use_object"] = new[] { ("go", "leave go out: you walk up to it by yourself"), ("page", "the page is for the eye: pass to, text or item") },
            ["rune_list"] = new[] { ("all", "the stones you were not told of are for finding: rune_list says where to look") },
        };

        /// <summary>The build tools that work on a lot: an agent uses them in build mode on that lot (build_enter at the lot first).</summary>
        static readonly HashSet<string> buildOnLot = new()
        {
            "build_room", "build_erase", "build_room_update", "build_opening", "build_fence", "build_prop", "build_prop_remove",
            "build_furnish", "build_roof", "build_template", "build_clear", "build_undo",
        };

        /// <summary>Every tool these rules have looked at (the rest are let through as they are; the agent's game says
        /// which at start, so a new tool gets a look).</summary>
        static readonly HashSet<string> reviewed = new()
        {
            "game_state", "input_hold", "input_tap", "appearance_options", "player_appearance", "wait", "plot_check", "plot_create",
            "plot_remove", "lot_list", "lot_get", "build_catalog", "build_enter", "build_exit", "gate_set", "cave_list", "cave_state",
            "railway_info", "train_skip", "cablecar_info", "cablecar_skip", "cablecar_alight",
            "horse_list", "horse_whistle", "horse_name", "villager_list", "resident_list", "resident_add", "resident_edit", "resident_remove",
            "ambient_list", "dolphin_list", "dog_list", "dog_pet", "dog_treat", "dog_stay", "dog_release", "dog_name", "herd_state", "ladder_list", "seat_list", "seat_stand", "climb_state", "train_alight", "storm_state", "dive_state", "mermaid", "bag_list", "harvest_list", "trader_list", "trader_sell",
            "fire_list", "fire_make", "fire_toggle", "sleep_state", "pets_list", "pet_do", "fish_list", "fish_pull", "fish_keep", "journal_get", "net_state", "net_chat",
            "boat_list", "boat_row", "boat_leave",
            "snowman_list", "snowball_roll", "snowball_carry", "snowball_put", "snowman_decorate",
            "hop_list", "hop_act",
            "friend_list", "use_list", "shop_list", "shop_buy", "cook_state", "spring_list", "project_list", "project_found",
            "player_trade_offer", "player_trade_agree", "player_trade_close", "respawn", "carriage_list", "carriage_leave", "record_list", "record_leave", "archery_list", "archery_shoot", "archery_leave", "soar_list", "soar_fly", "soar_leave",
            "sled_list", "sled_ride", "sled_leave",
        };

        public static bool Visible(string tool) => !Fair || !Hidden.Contains(tool);

        /// <summary>Says which tools nobody has looked at for agents yet (the log, at start).</summary>
        public static IEnumerable<string> Unreviewed(IEnumerable<string> tools) =>
            tools.Where(t => !Hidden.Contains(t) && !refused.ContainsKey(t) && !buildOnLot.Contains(t) && !reviewed.Contains(t) && !t.StartsWith("agent_")
                             && !AgentTools.Names.Contains(t) && !AgentTools.Walked.Contains(t));

        /// <summary>Why an agent may not call this tool so (null: it may). Runs on the main thread, before the tool.</summary>
        public static string Check(string tool, McpArgs a)
        {
            if (!Fair) return null;
            if (Hidden.Contains(tool)) return $"{tool} is not for players";
            if (refused.TryGetValue(tool, out var rules))
                foreach (var (arg, why) in rules)
                    if (a.Has(arg) && !(a.Node(arg) is System.Text.Json.Nodes.JsonValue v && v.TryGetValue(out bool b) && !b))
                        return $"{tool}: '{arg}' is not allowed: {why}";
            var w = GameWorld.Current;
            if (w == null) return null;
            var me = w.Player.Riding?.GlobalPosition ?? w.Player.GlobalPosition;
            var here = new P2(me.X, me.Z);
            var lots = w.Feature<Building.LotsFeature>();
            if (buildOnLot.Contains(tool))
            {
                var on = w.Mode == GameMode.Build ? lots?.Build.Lot : null;
                if (on == null) return $"{tool}: open build mode on the lot first (walk to it, then build_enter)";
                string id = a.Str("lot");
                if (id != null && !string.Equals(id, on.Site.Id, StringComparison.OrdinalIgnoreCase))
                    return $"{tool}: you are building on {on.Site.Id}, not {id} (build_exit, walk there, build_enter)";
                return null;
            }
            switch (tool)
            {
                case "build_enter":
                case "resident_add":
                case "resident_edit":
                case "resident_remove":
                {
                    var site = WorldLayout.FindLot(a.Str("lot") ?? "") ?? WorldLayout.Lots.FirstOrDefault(l => string.Equals(l.Id, a.Str("lot"), StringComparison.OrdinalIgnoreCase))
                               ?? w.Feature<Dwarves.HallsFeature>()?.Rooms.FirstOrDefault(l => string.Equals(l.Site.Id, a.Str("lot"), StringComparison.OrdinalIgnoreCase))?.Site;
                    if (site == null) return null;   // (the tool says what is wrong)
                    float d = WorldLayout.LotDist(here, site);
                    // (in the dwarves' halls: on another street, or over it on the mountain)
                    if (site.Halls && w.Feature<Dwarves.HallsFeature>().Plan is { } city) d = Math.Max(d, MathF.Abs(me.Y - city.StreetOf(site)) * 3f);
                    return d > 12f ? $"{tool}: {site.Name} is {d:0} m away: walk to it first (walk_to {{\"to\": \"{site.Id}\"}})" : null;
                }
                case "plot_create" when a.Obj("halls") != null:
                    return w.Feature<Dwarves.HallsFeature>() is { PlayerIn: true } ? null : "plot_create: the dwarves carve for whoever stands in their city: go there first (walk_to halls)";
                case "gate_set":
                {
                    var site = WorldLayout.FindLot(a.Str("lot") ?? "");
                    if (site == null) return null;
                    float d = WorldLayout.LotDist(here, site);
                    return d > 4f ? $"gate_set: walk up to the gate first ({site.Name} is {d:0} m away)" : null;
                }
                case "plot_create":
                {
                    var from = a.OptPoint("from"); var to = a.OptPoint("to");
                    if (from == null || to == null) return null;
                    var mid = new P2((float)(from.Value.X + to.Value.X) / 2f, (float)(from.Value.Y + to.Value.Y) / 2f);
                    float d = (mid - here).Length;
                    return d > 40f ? $"plot_create: stand by the ground you mark out (its middle is {d:0} m away)" : null;
                }
                case "fire_make":
                {
                    if (a.OptNum("x") is double fx && a.OptNum("z") is double fz && (new P2((float)fx, (float)fz) - here).Length > 5f)
                        return "fire_make: light it where you stand (leave x, z out, or walk there)";
                    return null;
                }
            }
            return null;
        }

        /// <summary>PlayerCharacter.Teleport asks this: a tool (running now) may not carry an agent far.</summary>
        public static void Guard(Vector3 from, Vector3 to)
        {
            if (!Fair || !McpHost.InToolCode) return;
            float d = new Vector2(to.X - from.X, to.Z - from.Z).Length();
            if (d > MaxNudge) throw new McpToolException($"that is {d:0} m away: walk there first (walk_to), then try again");
        }

        /// <summary>The instructions an agent's MCP client gets.</summary>
        public const string Instructions = AgentGateway.PlayInstructions;
    }
}
