// What the pointer is on in build mode: the point on the floor being worked on (for what is drawn on the grid), and the
// thing it touches (for the hand and for removing): the pointer's ray against what stands there, as tall as it is, so one
// points at a wardrobe's top or at a door in a wall and not at the floor behind them.
using System;
using System.Linq;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class BuildController
    {
        (Vector3 From, Vector3 Dir) PointerRay()
        {
            var (o, d) = GameWorld.Current.Cam.Ray(GameInput.Pointer);
            return (Lot.WorldToLocal(o), Lot.GlobalTransform.Basis.Inverse() * d);
        }

        /// <summary>The pointer on the current floor's plane (null when the ray misses it).</summary>
        Spot? PointerOnFloor()
        {
            var (o, d) = PointerRay();
            float y = Level == 0 ? Foundation : FloorY(Level);
            if (Mathf.Abs(d.Y) < 1e-4f) return null;
            float t = (y - o.Y) / d.Y;
            return t < 0 ? null : new Spot(o + d * t);
        }

        public static Edge? NearestEdge(Vector3 local, int level, float maxDist = 0.4f)
        {
            float fx = local.X / Tile, fz = local.Z / Tile;
            float dv = Mathf.Abs(fx - Mathf.Round(fx)), dh = Mathf.Abs(fz - Mathf.Round(fz));
            if (Mathf.Min(dv, dh) > maxDist) return null;
            if (dv < dh) return new Edge(level, (int)Mathf.Round(fx), (int)Mathf.Floor(fz), true);
            return new Edge(level, (int)Mathf.Floor(fx), (int)Mathf.Round(fz), false);
        }

        /// <summary>The slot of a round room's wall under the pointer (within reach of the circle).</summary>
        public ArcSlot? NearestSlot(Vector3 local, float maxDist = 0.6f)
        {
            foreach (var rd in Lot.Model.Rounds)
            {
                if (rd.Level != Level) continue;
                float d = new Vector2(local.X - rd.Cx * Tile, local.Z - rd.Cz * Tile).Length();
                if (Mathf.Abs(d - rd.R * Tile) > maxDist) continue;
                int slot = rd.SlotAt(local.X / Tile, local.Z / Tile);
                if (rd.SlotOk(slot)) return LotModel.SlotOf(rd, slot);   // (a squared quarter has ordinary walls)
            }
            return null;
        }

        public Rect Clip(Rect r)
        {
            int x0 = Math.Max(0, r.X), z0 = Math.Max(0, r.Z), x1 = Math.Min(Lot.Model.W - 1, r.X + r.W - 1), z1 = Math.Min(Lot.Model.D - 1, r.Z + r.D - 1);
            return x1 < x0 || z1 < z0 ? new Rect(0, 0, 0, 0) : new Rect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        }

        /// <summary>What the pointer is on, on the floor being worked on: the first thing its ray meets.</summary>
        public BuildThing ThingUnder()
        {
            var m = Lot.Model;
            var (o, d) = PointerRay();
            float floor = FloorY(Level), walls = Lot.Cutaway ? 0.95f : StoryH;
            float best = float.MaxValue;
            BuildThing hit = default;
            void Try(Vector3 lo, Vector3 hi, BuildThing thing)
            {
                if (RayBox(o, d, lo, hi) is float t && t < best) { best = t; hit = thing; }
            }
            foreach (var p in m.Props)
            {
                if (p.Level != Level || PropInfos.Get(p.Id) is not PropInfo info) continue;
                var (w, dp) = LotModel.Footprint(info, p.Rot);
                float y = BuildingMesher.PropTransform(m, p).Origin.Y, h = info.Stairs ? StoryH * 0.6f : Mathf.Max(info.Height, 0.05f);
                const float inset = 0.12f;
                Try(new Vector3(p.X * Tile + inset, y, p.Z * Tile + inset), new Vector3((p.X + w) * Tile - inset, y + h, (p.Z + dp) * Tile - inset), BuildThing.Of(p));
            }
            (Vector3, Vector3) Slab(Edge e, float y0, float y1, float t) => e.Vertical
                ? (new Vector3(e.X * Tile - t, y0, e.Z * Tile), new Vector3(e.X * Tile + t, y1, (e.Z + 1) * Tile))
                : (new Vector3(e.X * Tile, y0, e.Z * Tile - t), new Vector3((e.X + 1) * Tile, y1, e.Z * Tile + t));
            foreach (var e in m.Walls(Level))
            {
                if (m.ArcCovers(e)) continue;
                // a door or a window stands out from its wall a little: it is met first. The wall itself is the room's on the
                // side one looks from (from outside: the room behind it)
                if (m.Openings.TryGetValue(e, out var op))
                {
                    var (a0, a1) = Slab(e, floor + (op.Kind == "door" ? 0f : WindowSill - 0.3f), floor + Mathf.Min(walls, op.Kind == "door" ? DoorH + 0.1f : WindowTop + 0.2f), 0.3f);
                    Try(a0, a1, new BuildThing(ThingKind.Opening, Edge: e));
                }
                var (sa, sb) = m.Sides(e);
                bool fromA = e.Vertical ? o.X < e.X * Tile : o.Z < e.Z * Tile;
                int room = fromA ? sa != 0 ? sa : sb : sb != 0 ? sb : sa;
                var (w0, w1) = Slab(e, floor, floor + walls, WallT * 0.5f);
                Try(w0, w1, BuildThing.OfRoom(room));
            }
            if (Level == 0)
                foreach (var (e, _) in m.Fences)
                {
                    var (f0, f1) = Slab(e, 0f, 1.15f, 0.2f);
                    Try(f0, f1, new BuildThing(ThingKind.Fence, Edge: e));
                }
            // round walls: by the circle on the floor; and the floor itself
            float ft = Mathf.Abs(d.Y) < 1e-4f ? -1f : (floor - o.Y) / d.Y;
            if (ft > 0 && ft < best + 1.5f)
            {
                var p = new Spot(o + d * ft);
                if (NearestSlot(p.P, 0.4f) is ArcSlot s && m.ArcOpenings.ContainsKey(s)) return new BuildThing(ThingKind.Slot, Slot: s);
                if (ft < best) hit = BuildThing.OfRoom(m.RoomAt(Level, p.X, p.Z));
            }
            return hit;
        }

        /// <summary>How far along a ray it enters a box (null: it misses).</summary>
        static float? RayBox(Vector3 o, Vector3 d, Vector3 lo, Vector3 hi)
        {
            float t0 = 0f, t1 = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f) { if (o[i] < lo[i] || o[i] > hi[i]) return null; continue; }
                float a = (lo[i] - o[i]) / d[i], b = (hi[i] - o[i]) / d[i];
                if (a > b) (a, b) = (b, a);
                t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b);
                if (t0 > t1) return null;
            }
            return t0;
        }

        /// <summary>Takes a thing away, as one step.</summary>
        public bool RemoveThing(BuildThing t) => t.Kind switch
        {
            ThingKind.Prop => Apply(m => m.RemoveProp(t.Uid)),
            ThingKind.Opening => Apply(m => m.RemoveOpening(t.Edge)),
            ThingKind.Slot => Apply(m => m.RemoveArcOpening(t.Slot)),
            ThingKind.Fence => Apply(m => m.RemoveFence(t.Edge)),
            ThingKind.Room => Apply(m => { if (!m.Rooms.ContainsKey(t.Room)) return false; m.DeleteRoom(t.Room); return true; }),
            _ => false,
        };
    }
}
