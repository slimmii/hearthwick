// The dwarves of the halls (Resident.Halls.cs): who lives in the homes in the rock when a world begins, and when they are there.
// Nothing of them is made before somebody comes to the halls, and nobody steps them while no player is in there.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves;

namespace Hearthwick.Villagers
{
    public sealed partial class ResidentsFeature
    {
        /// <summary>Somebody new for a lot's house: down in the rock a dwarf, else one of the valley.</summary>
        public static Appearance Roll(LotNode lot, Random r) => lot.Rock ? CharacterParts.RandomDwarf(r) : Appearance.Random(r);

        /// <summary>Who lives in the dwarves' own homes (the same in every world): so many of each trade by the kind of home, no name twice.
        /// They move into the lots' models, so whatever becomes of them is saved with the lots.</summary>
        public static void Settle(IEnumerable<LotNode> homes)
        {
            var dice = new Random(4711);
            var men = new Queue<string>(CharacterParts.DwarfMen.OrderBy(_ => dice.Next()));
            var women = new Queue<string>(CharacterParts.DwarfWomen.OrderBy(_ => dice.Next()));
            int nth = 0;
            foreach (var lot in homes.OrderBy(l => l.Site.Id, StringComparer.Ordinal))
            {
                string[] trades = lot.Site.Template switch
                {
                    "dwarf_tavern" => new[] { "brewer", "brewer", "baker" }, "dwarf_hall" => new[] { "elder", "elder", "warden" }, "dwarf_forge" => new[] { "smith", "smith" },
                    "dwarf_shop" => new[] { lot.Site.Name.Contains("Oven") ? "baker" : lot.Site.Name.Contains("Gems") ? "smith" : "miner" },
                    _ => (nth++ % 5) switch { 0 => new[] { "miner", "baker" }, 1 => new[] { "warden" }, 2 => new[] { "miner", "miner" }, 3 => new[] { "elder" }, _ => new[] { "smith", "brewer" } },
                };
                bool woman = dice.Next(2) == 0;
                foreach (var t in trades)
                {
                    var a = CharacterParts.RandomDwarf(dice, t, woman);
                    var names = woman ? women : men;
                    if (names.Count > 0) a.Name = names.Dequeue();
                    lot.Model.AddResident(a.Name, a.ToJson());
                    woman = !woman;
                }
            }
        }

        readonly List<(Resident Who, string Look, Task<Dictionary<string, MeshBuilder>> Made)> rising = new();
        bool someone;

        /// <summary>Once somebody is on the way into the halls its people are made, one a frame at most; whenever somebody comes they are put
        /// where they would be at that hour.</summary>
        void StepHalls(HallsFeature halls)
        {
            if (halls == null) return;
            if (halls.AnyoneIn != someone)
            {
                someone = halls.AnyoneIn;
                if (someone && !SharedWorld.Follower) foreach (var r in All) if (!r.Waits && IsInstanceValid(r.Lot) && r.Lot.Rock) r.Place(this, false);
            }
            for (int i = 0; i < rising.Count; i++)
            {
                var (who, look, made) = rising[i];
                if (!made.IsCompleted) continue;
                if (!made.IsFaulted && !CharacterRig.MakeSome(made.Result)) break;
                rising.RemoveAt(i);
                if (made.IsFaulted) GD.PushError("[residents] " + made.Exception);
                // (gone, or somebody else by now: next time)
                if (IsInstanceValid(who) && who.Waits && who.LookText == look && IsInstanceValid(who.Lot)) who.Rise(made.IsFaulted ? null : made.Result, this);
                break;
            }
            if (rising.Count >= 2 || !someone && !(halls.Built && halls.HomesUp)) return;
            foreach (var r in All)
                if (r.Waits && !rising.Exists(x => x.Who == r))
                {
                    _ = CharacterParts.TradeIds;
                    rising.Add((r, r.LookText, CharacterRig.Bake(r.Look)));
                    return;
                }
        }
    }
}
