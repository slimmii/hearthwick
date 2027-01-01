// A horse's name: the player's own horses may be given another (from the Pets page, or the MCP tool horse_name). The
// game that thinks for the horses does it: a follower asks ("horse_name": id|name), and the new name goes to every game
// (event "horse_name"), to a newcomer as soon as they are there, and into the save with the horse's look.
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Ambient;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Horses
{
    public sealed partial class HorsesFeature
    {
        /// <summary>Players (net ids) told the horses' names.</summary>
        readonly HashSet<int> toldNames = new();

        void InitNames()
        {
            SharedWorld.On("horse_name", (who, arg) =>
            {
                int bar = arg.IndexOf('|');
                if (bar > 0) Rename(Horses.FirstOrDefault(x => x.Id == arg[..bar]), who, arg[(bar + 1)..]);
            });
            SharedWorld.OnEvent("horse_name", data =>
            {
                int bar = data.IndexOf('|');
                if (bar > 0 && Horses.FirstOrDefault(x => x.Id == data[..bar]) is Horse h) Named(h, data[(bar + 1)..]);
            });
        }

        /// <summary>This game's player gives one of their horses a new name (blank: it keeps its name).</summary>
        public void AskName(Horse h, string name)
        {
            if (h == null || !Mine(h) || name == null) return;
            name = DogsFeature.CleanName(name);
            if (name.Length == 0 || name == h.Look.Name) return;
            if (!SharedWorld.Ask("horse_name", $"{h.Id}|{name}")) Rename(h, world.Player, name);
        }

        /// <summary>Gives a horse of the players' a new name (the game that thinks for the horses does this).</summary>
        void Rename(Horse h, IAvatar who, string name)
        {
            if (h == null || who == null || SharedWorld.Follower) return;
            if (!h.Owned) { SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is one of the ranch's horses: only your own can be renamed."), h.Look.Name)); return; }
            name = DogsFeature.CleanName(name);
            if (name.Length == 0 || name == h.Look.Name) return;
            string old = h.Look.Name;
            Named(h, name);
            SharedWorld.Tell(null, "horse_name", $"{h.Id}|{name}");
            SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is called {1} now."), old, name));
        }

        /// <summary>The name a horse goes by now, in every game (only the name: the rig stays as it is, rider and all).</summary>
        static void Named(Horse h, string name)
        {
            name = DogsFeature.CleanName(name);
            if (name.Length > 0) h.Look.Name = name;
        }

        /// <summary>Every frame: a newcomer hears the own horses' names (the world they loaded may be a minute old).</summary>
        void TickNames()
        {
            if (SharedWorld.Follower) return;
            foreach (var o in SharedWorld.Others)
            {
                if (!toldNames.Add(o.NetId)) continue;
                foreach (var h in Horses) if (h.PrizeOf != null) SharedWorld.Tell(o, "horse_prize", h.ToJson().ToJsonString());
                foreach (var h in Horses.Where(x => x.Owned)) SharedWorld.Tell(o, "horse_name", $"{h.Id}|{h.Look.Name}");
            }
            SharedWorld.KeepPresent(toldNames);
        }

        void RegisterNameTools(McpRegistry r)
        {
            r.Add("horse_name", "Renames one of the player's own horses (as the Pets page does): the one with this id (horse_list), or the " +
                "last ridden / first own horse. Returns its id and name.", S.Object(("id", S.Str("Horse id. Default: the last ridden, else the first own one.")),
                ("name", S.Str("Its new name."))), async (c, a) =>
                {
                    var h = a.Has("id") ? Horses.FirstOrDefault(x => x.Id == a.Str("id")) ?? throw new McpToolException("unknown horse")
                        : (LastRidden is { Owned: true } ? LastRidden : Horses.FirstOrDefault(Mine)) ?? throw new McpToolException("the player has no horse");
                    if (!h.Owned) throw new McpToolException($"{h.Look.Name} is one of the ranch's horses: only an own horse can be renamed");
                    if (!Mine(h)) throw new McpToolException($"{h.Look.Name} is {h.Winner}'s prize, not yours to rename");
                    string name = DogsFeature.CleanName(a.Str("name"));
                    if (name.Length == 0) throw new McpToolException("give it a name (name)");
                    AskName(h, name);
                    if (SharedWorld.Follower) await c.WaitUntil(() => h.Look.Name == name, 5, "the new name (another game thinks for the horses)");
                    await c.Frames(1);
                    return McpToolResult.Json(new JsonObject { ["id"] = h.Id, ["name"] = h.Look.Name });
                }, mutates: true);
        }
    }
}
