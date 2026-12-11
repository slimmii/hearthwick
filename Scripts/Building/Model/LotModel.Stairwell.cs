// Where stairs and ladders come out upstairs, and what is wrong there: the opening they leave in the floor above (all
// of a staircase but its lowest tile, a ladder's own tile), the walls of the floor above that would cut through it, what
// stands upstairs where the opening goes, and the floor one steps off onto at the top. Build mode draws it on the floor
// above (BuildController.Stairwells.cs), and stairs whose opening a wall would cut, or where something stands upstairs,
// do not fit (PropFits).
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    public enum StairTrouble
    {
        None,
        /// <summary>It stands on the top floor: there is nothing to climb to.</summary>
        NoFloorAbove,
        /// <summary>No room over the opening yet: it leads nowhere until one is built there.</summary>
        NoRoomAbove,
        /// <summary>A wall of the floor above runs through the opening (or the opening sticks out of the room up there).</summary>
        Wall,
        /// <summary>Something stands upstairs where the opening goes.</summary>
        Blocked,
        /// <summary>Nowhere to step off at the top: no free floor of the same room behind or beside the top step.</summary>
        NoLanding,
    }

    public sealed class Stairwell
    {
        public Prop Stairs;
        /// <summary>The floor the opening is in (the stairs' level + 1).</summary>
        public int Upper;
        /// <summary>The tiles of the floor above left open.</summary>
        public List<(int X, int Z)> Opening = new();
        /// <summary>The top step's tile.</summary>
        public (int X, int Z) Top;
        /// <summary>Where one can step off at the top (empty: nowhere).</summary>
        public List<(int X, int Z)> Landing = new();
        /// <summary>Walls of the floor above that cut the opening.</summary>
        public List<Edge> Walls = new();
        /// <summary>Tiles of the opening where something stands upstairs.</summary>
        public List<(int X, int Z)> Blocked = new();
        public StairTrouble Trouble;
        /// <summary>Stairs like this do not fit (the others only lead nowhere yet).</summary>
        public bool Refused => Trouble is StairTrouble.Wall or StairTrouble.Blocked;
    }

    public sealed partial class LotModel
    {
        /// <summary>The tiles of the floor above that stairs (or a ladder) leave open: all but the lowest tile of a
        /// staircase (it climbs toward the prop's back), a ladder's own tile.</summary>
        public List<(int X, int Z)> OpeningOf(Prop p)
        {
            var tiles = FootprintTiles(p).ToList();
            if (PropInfos.Get(p.Id) is not { Stairs: true } info) return new List<(int X, int Z)>();
            if (info.Ladder) return tiles;
            var (fx, fz) = PropFront(p);
            int lowest = tiles.Max(t => t.X * fx + t.Z * fz);
            return tiles.Where(t => t.X * fx + t.Z * fz != lowest).ToList();
        }

        /// <summary>What stairs or a ladder (placed or not) make of the floor above, and what is wrong there. Null for
        /// anything else.</summary>
        public Stairwell StairwellOf(Prop p)
        {
            if (PropInfos.Get(p.Id) is not { Stairs: true } info) return null;
            var w = new Stairwell { Stairs = p, Upper = p.Level + 1, Opening = OpeningOf(p) };
            var (fx, fz) = PropFront(p);
            w.Top = FootprintTiles(p).OrderBy(t => t.X * fx + t.Z * fz).First();
            if (w.Upper >= MaxLevels) { w.Trouble = StairTrouble.NoFloorAbove; return w; }
            int up = w.Upper;
            var open = w.Opening.ToHashSet();

            // walls up there between two tiles of the opening
            foreach (var (x, z) in w.Opening)
                foreach (var e in new[] { new Edge(up, x + 1, z, true), new Edge(up, x, z + 1, false) })
                    if (open.Contains(e.A) && open.Contains(e.B) && RoomAt(up, e.A.X, e.A.Z) != RoomAt(up, e.B.X, e.B.Z))
                        w.Walls.Add(e);
            var rooms = w.Opening.Select(t => RoomAt(up, t.X, t.Z)).Distinct().ToList();
            bool anyRoom = rooms.Any(r => r != 0);
            // (a tower's curved wall through the opening)
            bool curved = false;
            if (anyRoom && rooms.Count == 1 && RoundOf(rooms[0]) is Round rd)
            {
                int x0 = w.Opening.Min(t => t.X), z0 = w.Opening.Min(t => t.Z);
                curved = !RectInsideRound(rd, x0, z0, w.Opening.Max(t => t.X) - x0 + 1, w.Opening.Max(t => t.Z) - z0 + 1);
            }

            // what stands up there on the opening (stairs going on up from it too)
            foreach (var o in Props)
            {
                if (o.Level != up || o.Uid == p.Uid) continue;
                foreach (var t in FootprintTiles(o)) if (open.Contains(t) && !w.Blocked.Contains(t)) w.Blocked.Add(t);
            }

            // where one steps off: behind the top step or beside it (a ladder: next to its hatch, LadderExit)
            if (anyRoom)
            {
                if (info.Ladder) { if (LadderExit(p) is (int, int) ex) w.Landing.Add(ex); }
                else
                {
                    int room = RoomAt(up, w.Top.X, w.Top.Z);
                    var holes = StairHoles(up);
                    foreach (var o in open) holes.Add(o);
                    foreach (var (dx, dz) in new[] { (-fx, -fz), (-fz, fx), (fz, -fx) })
                    {
                        var t = (X: w.Top.X + dx, Z: w.Top.Z + dz);
                        if (room == 0 || !InBounds(t.X, t.Z) || RoomAt(up, t.X, t.Z) != room || holes.Contains(t)) continue;
                        if (PropAt(up, t.X, t.Z, includeFlat: false) is Prop o && PropInfos.Get(o.Id)?.Solid == true) continue;
                        w.Landing.Add(t);
                    }
                }
            }

            w.Trouble = w.Walls.Count > 0 || curved || (anyRoom && rooms.Contains(0)) ? StairTrouble.Wall
                : w.Blocked.Count > 0 ? StairTrouble.Blocked
                : !anyRoom ? StairTrouble.NoRoomAbove
                : w.Landing.Count == 0 ? StairTrouble.NoLanding
                : StairTrouble.None;
            return w;
        }

        /// <summary>Every stairs and ladder going up from a floor, with its stairwell.</summary>
        public IEnumerable<Stairwell> StairwellsFrom(int level) =>
            Props.Where(p => p.Level == level && PropInfos.Get(p.Id)?.Stairs == true).Select(StairwellOf);
    }
}
