// Placing furniture: a prop picked from the shelves follows the pointer as a ghost, its back turned to the wall it stands
// against by itself till R turns it. One class for all that is placed: the Furniture page, the Garden page's plants and
// village things, and the stairs and ladders of the Rooms page are the same tool with other shelves.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildTints;

namespace Hearthwick.Building
{
    public sealed class PropTool : BuildTool
    {
        /// <summary>The prop in hand.</summary>
        public string Held { get; private set; }
        readonly string first;
        string shelf;
        /// <summary>The player (or the MCP) turned it: it no longer turns to the walls by itself.</summary>
        bool turned;

        public PropTool(BuildController c, string id, string group, string first) : base(c)
        {
            Id = id; Group = group; this.first = first; Held = first;
            GroundOnly = group == BuildTools.Garden;
            bool stairs = group == BuildTools.Rooms;
            Name = stairs ? Loc.N("Stairs and ladders") : group == BuildTools.Garden ? Loc.N("Garden and yard") : Loc.N("Furniture");
            Tab = stairs ? Loc.N("Stairs") : group == BuildTools.Garden ? Loc.N("Things") : Loc.N("Place");
            Icon = stairs ? "stairs" : group == BuildTools.Garden ? "plant" : "chair";
            Hint = stairs ? Loc.N("They come up through an opening in the floor above.") : Loc.N("Pick something, then click where it goes. It turns its back to a wall by itself.");
        }

        /// <summary>What the lot can have at all: on the seabed what is made for it, and the stairs; on land never that; in the rock of the halls the dwarves' own as well, and nothing of a garden.</summary>
        bool Fits(PropInfo p) => p.Anywhere || (Lot.Sea ? p.Sea || p.Stairs : Lot.Rock ? !p.Sea && p.Place != PropPlace.Outdoor : !p.Sea && !p.Rock);

        /// <summary>(nothing grows in the rock)</summary>
        public override bool Offered(LotNode lot) => !lot.Rock || Group != BuildTools.Garden;

        /// <summary>Does this tool place it?</summary>
        public bool Takes(PropInfo p) => p != null && BuildTools.ShelfOf(p).Group == Group;

        List<PropInfo> Stock() => PropInfos.All.All.Where(p => Takes(p) && Fits(p)).ToList();

        public override void Suit()
        {
            if (PropInfos.Get(Held) is PropInfo p && Takes(p) && Fits(p)) return;
            var stock = Stock();
            Held = stock.FirstOrDefault(s => s.Id == first)?.Id ?? stock.FirstOrDefault()?.Id;
        }

        public void Hold(string id, bool keepTurn = false)
        {
            Held = id;
            turned = keepTurn;
            if (PropInfos.Get(id) is PropInfo p) shelf = p.Category;
        }

        public override void Dropped() { base.Dropped(); turned = false; C.HoverStairs = null; }
        public override void Rotate() { C.PropRot = (C.PropRot + 1) & 3; turned = true; }

        /// <summary>The prop as it would stand with the pointer on this tile.</summary>
        Prop At(Spot s, PropInfo info)
        {
            if (!turned && ToWall(M, info, Level, s, C.PropRot) is int rot) C.PropRot = rot;
            var (w, d) = LotModel.Footprint(info, C.PropRot);
            return new Prop { Uid = -5, Id = info.Id, Level = Level, X = s.X - (w - 1) / 2, Z = s.Z - (d - 1) / 2, Rot = C.PropRot, Color = C.PropColor };
        }

        /// <summary>The turn that puts the back of something that belongs against a wall to the wall it is by (the present one
        /// if that does), or null: it stands free, or by no wall.</summary>
        public static int? ToWall(LotModel m, PropInfo info, int level, Spot s, int now)
        {
            if (info.Place != PropPlace.Wall) return null;
            foreach (int by in new[] { 0, 1, 3, 2 })
            {
                int rot = (now + by) & 3;
                var (w, d) = LotModel.Footprint(info, rot);
                int x0 = s.X - (w - 1) / 2, z0 = s.Z - (d - 1) / 2;
                var (fx, fz) = LotModel.PropFront(new Prop { Rot = rot });
                bool back = fz != 0
                    ? Enumerable.Range(x0, w).All(x => m.IsWall(new Edge(level, x, fz < 0 ? z0 + d : z0, false)))
                    : Enumerable.Range(z0, d).All(z => m.IsWall(new Edge(level, fx < 0 ? x0 + w : x0, z, true)));
                if (back) return rot;
            }
            return null;
        }

        /// <summary>Why a prop cannot stand there, as the player reads it (null: it can).</summary>
        public static string WhyNot(LotModel m, Prop p, long ignore = -1)
        {
            if (m.PropFits(p, ignoreUid: ignore) || PropInfos.Get(p.Id) is not PropInfo info) return null;
            var tiles = m.FootprintTiles(p).ToList();
            if (tiles.Any(t => !m.InBounds(t.X, t.Z))) return Loc.T("That is off the plot");
            bool grass = tiles.Any(t => m.RoomAt(p.Level, t.X, t.Z) == 0), room = tiles.Any(t => m.RoomAt(p.Level, t.X, t.Z) != 0);
            if (info.Place == PropPlace.Outdoor && room) return Loc.T("That goes outside, on open ground");
            if (info.Ladder && grass) return Loc.T("A ladder stands on a room's floor, on a free tile");
            if (info.Place is PropPlace.Indoor or PropPlace.Wall && grass) return Loc.T("That goes inside, on a room's floor");
            if (info.Stairs && m.StairwellOf(p) is { Refused: true } well) return BuildController.StairWarning(well, info.Ladder);
            if (p.Level > 0 && m.StairHoles(p.Level).Overlaps(tiles)) return Loc.T("Stairs come up here");
            if (tiles.Any(t => m.PropAt(p.Level, t.X, t.Z, includeFlat: false) is Prop o && o.Uid != p.Uid && o.Uid != ignore)) return Loc.T("Something stands there already");
            return Loc.T("It doesn't fit there");
        }

        public override void Hover(Spot s)
        {
            Wrong = null;
            C.HoverStairs = null;
            if (PropInfos.Get(Held) is not PropInfo info) return;
            var p = At(s, info);
            Wrong = WhyNot(M, p);
            if (info.Stairs) C.HoverStairs = p;
            var (w, d) = LotModel.Footprint(info, p.Rot);
            // (out past the lot's edge there is nothing to say yet)
            if (Wrong != null && !M.InBounds(s.X, s.Z)) Wrong = null;
            C.ShowGhost(p, Wrong == null && M.InBounds(s.X, s.Z));
            C.ShowRect(new Rect(p.X, p.Z, w, d), Wrong == null ? new Color(Good, 0.3f) : new Color(Bad, 0.4f));
        }

        public override void Away(bool ui) { C.HoverStairs = null; Wrong = null; }

        public override void Press(Spot s)
        {
            if (PropInfos.Get(Held) is not PropInfo info) return;
            var p = At(s, info);
            Prop made = null;
            // (stairs that only lead nowhere yet go in, and say so)
            if (C.Apply(m => (made = m.AddProp(p.Id, p.Level, p.X, p.Z, p.Rot, p.Color)) != null, WhyNot(M, p)) && info.Stairs
                && BuildController.StairWarning(M.StairwellOf(made), info.Ladder) is string later)
                C.Say(later);
            if (info.Stairs) C.RefreshPage();
        }

        static string Where(PropInfo p) => Loc.T(p.Place switch { PropPlace.Outdoor => "outside", PropPlace.Wall => "against a wall", PropPlace.Any => "anywhere", _ => "inside" });

        public override void Page(ModePage p)
        {
            var stock = Stock();
            var shelves = BuildTools.Shelves.All.Where(s => stock.Any(i => i.Category == s.Id)).ToList();
            shelf = shelves.Any(s => s.Id == shelf) ? shelf : PropInfos.Get(Held)?.Category;
            if (shelves.Count > 1)
                p.Chips(shelves.Select(s => (s.Icon, Loc.T(s.Name), s.Id == shelf, (System.Action)(() => { shelf = s.Id; p.Top(); }))));
            var grid = p.Cards(3);
            foreach (var i in stock.Where(i => i.Category == shelf).OrderByDescending(i => i.Rock))   // (in the halls the dwarves' own first)
                grid.Card(Loc.T(i.Name), BuildPictures.Prop(i.Id, C.PropColor), i.Id == Held, () => Hold(i.Id), small: i.Cost > 0 ? Loc.F("{0} coins", i.Cost) : null,
                    hint: $"{Loc.T(i.Name)}\n{i.W} × {i.D}, {Where(i)}" + (i.Cost > 0 ? "\n" + Loc.F("Costs {0} coins", i.Cost) : ""));
            if (stock.Any(i => i.Category == shelf && i.Shows > 0))
            {
                p.Note(Loc.F("For showing off the best things you found: put one up, walk up to it and press {0}. These are paid with your own coins ({1} in your purse), and you get them back if it goes.",
                    PlayerAction.CapText(GameInput.Interact), GameWorld.Current.Feature<Bags.BagFeature>()?.Bag.Coins ?? 0));
            }
            if (Group == BuildTools.Rooms) StairNotes(p);
            p.Foot();
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.Fabric, C.PropColor, i => C.PropColor = i, own: Loc.T("Its own colour"));
        }

        void StairNotes(ModePage p)
        {
            var ladders = M.Props.Where(x => PropInfos.Get(x.Id)?.Ladder == true).ToList();
            int dead = ladders.Count(x => M.LadderExit(x) == null);
            p.Note(Loc.T("A ladder takes one tile and climbs straight up through a hatch into the room above. Its back goes against the wall: you climb it from the front."));
            if (dead > 0) p.Note(dead == 1 ? Loc.T("One leads nowhere: a ladder needs a room above it, with floor next to its hatch.")
                : Loc.F("{0} lead nowhere: a ladder needs a room above it, with floor next to its hatch.", dead), warn: true);
            p.Note(Loc.T("Out in the game, walk into a ladder to climb it, or toward its hatch to climb down. The people living here use it too."));
        }

        public override IEnumerable<PlayerAction> Actions()
        {
            if (PropInfos.Get(Held) is not PropInfo i) yield break;
            yield return Click(Loc.F("Place: {0}", Loc.T(i.Name)));
            yield return Turn(Loc.T("Turn it"));
        }
    }
}
