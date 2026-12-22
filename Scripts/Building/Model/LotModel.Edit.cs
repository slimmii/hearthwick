// Changing what already stands on a lot: furniture moved, turned and painted, doors and windows swapped and painted. (What
// puts things up and takes them away is in LotModel.cs.) Each says false and changes nothing where it cannot be done.
using System.Linq;

namespace Hearthwick.Building.Model
{
    public sealed partial class LotModel
    {
        public Prop PropById(long uid) => Props.FirstOrDefault(p => p.Uid == uid);

        /// <summary>The prop as it would stand there: itself (the same uid, so it is not in its own way) at another place.</summary>
        public static Prop Moved(Prop p, int level, int x, int z, int rot) =>
            new() { Uid = p.Uid, Id = p.Id, Level = level, X = x, Z = z, Rot = rot & 3, Color = p.Color };

        public bool MoveProp(long uid, int level, int x, int z, int rot)
        {
            if (PropById(uid) is not Prop p) return false;
            rot &= 3;
            if ((p.Level, p.X, p.Z, p.Rot) == (level, x, z, rot) || !PropFits(Moved(p, level, x, z, rot))) return false;
            (p.Level, p.X, p.Z, p.Rot) = (level, x, z, rot);
            return true;
        }

        /// <summary>Turns a prop a quarter turn on the spot: about its middle, else about either end; when a quarter turn does
        /// not fit anywhere there, half a turn.</summary>
        public bool TurnProp(long uid)
        {
            if (PropById(uid) is not Prop p || PropInfos.Get(p.Id) is not PropInfo info) return false;
            var (w, d) = Footprint(info, p.Rot);
            foreach (int by in new[] { 1, 3, 2 })
            {
                var (nw, nd) = Footprint(info, p.Rot + by);
                int cx = p.X + (w - 1) / 2 - (nw - 1) / 2, cz = p.Z + (d - 1) / 2 - (nd - 1) / 2;
                foreach (var (x, z) in new[] { (cx, cz), (p.X, p.Z), (p.X + w - nw, p.Z + d - nd) })
                    if (MoveProp(uid, p.Level, x, z, p.Rot + by)) return true;
            }
            return false;
        }

        public bool ColorProp(long uid, int color)
        {
            if (PropById(uid) is not Prop p || p.Color == color) return false;
            p.Color = color;
            return true;
        }

        /// <summary>Paints a door or a window, or makes the one the other (kind).</summary>
        public bool ChangeOpening(Edge e, string kind, int color)
        {
            if (!Openings.TryGetValue(e, out var o) || (o.Kind, o.Color) == (kind, color)) return false;
            return o.Kind == kind ? Repaint(o, color) : SetOpening(e, kind, null, color);
        }

        public bool ChangeArcOpening(ArcSlot s, string kind, int color)
        {
            if (!ArcOpenings.TryGetValue(s, out var o) || (o.Kind, o.Color) == (kind, color)) return false;
            return o.Kind == kind ? Repaint(o, color) : SetArcOpening(s, kind, null, color);
        }

        static bool Repaint(Opening o, int color) { o.Color = color; return true; }
    }
}
