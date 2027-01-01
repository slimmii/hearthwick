// The prize horse: whoever rode every race of the record keeper (Records/) is given Oriel, golden, garlanded, faster than any horse one meets in a
// meadow, and theirs for good. It is a horse of the world's like the others (in the list, the save, whistled for, renamed, hitched to
// a carriage), but it carries nobody else: PrizeOf is its rider's bag's key, as people go by with the records themselves, so everybody who
// rode them all has one of their own. The game that thinks for the horses puts it there (Award), by the keeper's place, and tells every
// other ("horse_prize": the horse as it is saved), and a newcomer before they hear the names.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed partial class HorsesFeature
    {
        public static readonly HorseLook PrizeLook = new() { Name = RecordKinds.Prize, Pattern = HorseLook.PrizePattern, Tack = true };

        string Me => world.Feature<Bags.BagFeature>()?.Bag?.Key;
        /// <summary>Does it carry this game's player (somebody else's prize does not)?</summary>
        public bool Carries(Horse h) => h.PrizeOf == null || h.PrizeOf == Me;
        /// <summary>Is it one of this player's own?</summary>
        public bool Mine(Horse h) => h.Owned && Carries(h);
        bool AnyMine() { foreach (var h in Horses) if (Mine(h)) return true; return false; }
        public bool HasHorse => AnyMine();

        /// <summary>The prize somebody has, or null.</summary>
        public Horse PrizeFor(string key) { if (key != null) foreach (var h in Horses) if (h.PrizeOf == key) return h; return null; }

        void InitPrize() => SharedWorld.OnEvent("horse_prize", data => { if (JsonNode.Parse(data) is JsonObject o && Horses.All(h => h.Id != (string)o["id"])) Put(o); });

        /// <summary>A horse as it is saved (its look is there already, or is made now).</summary>
        Horse Put(JsonNode n, HorseLook look = null)
        {
            var pos = V(n["pos"]); var home = V(n["home"]);
            float g = world.Terrain.HeightAt(pos);
            if (pos.Y < g) pos.Y = g;
            var h = Spawn((string)n["id"], look ?? HorseLook.FromJson(n["look"]), pos, (float?)n["yaw"] ?? 0, home, (float?)n["radius"] ?? 20f, (bool?)n["owned"] ?? false);
            h.PrizeOf = (string)n["prize"];
            h.Winner = (string)n["winner"];
            return h;
        }

        /// <summary>Gives somebody their prize, near `at` (the game that thinks for the horses); null: they have it already.</summary>
        public Horse Award(string key, string name, Vector3 at, float yaw)
        {
            if (string.IsNullOrEmpty(key) || SharedWorld.Follower || PrizeFor(key) != null) return null;
            int n = 0;
            while (Horses.Any(x => x.Id == "prize" + n)) n++;
            var spot = Room(at);
            var h = Spawn("prize" + n, HorseLook.FromJson(PrizeLook.ToJson()), spot, yaw, spot, 4f, true);
            h.PrizeOf = key;
            h.Winner = name ?? "";
            SharedWorld.Tell(null, "horse_prize", h.ToJson().ToJsonString());
            return h;
        }

        /// <summary>The nearest place to `at` where a horse can stand, off the other horses.</summary>
        Vector3 Room(Vector3 at)
        {
            for (float r = 0f; r < 16f; r += 2f)
                for (int i = 0; i < (r == 0f ? 1 : 12); i++)
                {
                    var p = at + new Vector3(r, 0, 0).Rotated(Vector3.Up, i * Mathf.Tau / 12f);
                    var (floor, cost) = HorseWay.Measure(world, p.X, p.Z, at.Y);
                    if (cost is < 0f or >= HorseWay.Wet || Mathf.Abs(floor - at.Y) > 1.5f) continue;
                    p.Y = floor;
                    bool free = true;
                    foreach (var h in Horses) if (h.GlobalPosition.DistanceTo(p) < 2.4f) free = false;
                    if (free) return p;
                }
            return at;
        }
    }
}
