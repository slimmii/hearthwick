// Something on a lot one can point at and take in hand: a piece of furniture, a door or window (in a straight wall or in a
// round one), a piece of fence or a gate, a room.
using System.Linq;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public enum ThingKind { None, Prop, Opening, Slot, Fence, Room }

    public readonly record struct BuildThing(ThingKind Kind, long Uid = 0, int Room = 0, Edge Edge = default, ArcSlot Slot = default)
    {
        public static BuildThing Of(Prop p) => new(ThingKind.Prop, Uid: p.Uid);
        public static BuildThing OfRoom(int id) => id == 0 ? default : new(ThingKind.Room, Room: id);

        /// <summary>Is it (still) there?</summary>
        public bool In(LotModel m) => Kind switch
        {
            ThingKind.Prop => m.PropById(Uid) != null,
            ThingKind.Opening => m.Openings.ContainsKey(Edge),
            ThingKind.Slot => m.ArcOpenings.ContainsKey(Slot),
            ThingKind.Fence => m.Fences.ContainsKey(Edge),
            ThingKind.Room => m.Rooms.ContainsKey(Room),
            _ => false,
        };

        /// <summary>What it is, as the player reads it.</summary>
        public string Name(LotModel m)
        {
            switch (Kind)
            {
                case ThingKind.Prop: return m.PropById(Uid) is Prop p && PropInfos.Get(p.Id) is PropInfo i ? Loc.T(i.Name) : "";
                case ThingKind.Opening: return Loc.T(m.Openings.TryGetValue(Edge, out var o) && o.Kind == "door" ? "Door" : "Window");
                case ThingKind.Slot: return Loc.T(m.ArcOpenings.TryGetValue(Slot, out var a) && a.Kind == "door" ? "Door" : "Window");
                case ThingKind.Fence: return m.Fences.TryGetValue(Edge, out var f) ? Loc.T(f.Gate ? "Gate" : f.Style == "hedge" ? "Hedge" : "Fence") : "";
                case ThingKind.Room: return m.Rooms.TryGetValue(Room, out var r) ? Loc.T(RoomTypes.GetOrDefault(r.Type).Name) : "";
                default: return "";
            }
        }

        /// <summary>Just over it (lot-local metres): where its buttons float.</summary>
        public Vector3 Top(LotModel m)
        {
            switch (Kind)
            {
                case ThingKind.Prop when m.PropById(Uid) is Prop p && PropInfos.Get(p.Id) is PropInfo i:
                    return BuildingMesher.PropTransform(m, p).Origin + Vector3.Up * (Mathf.Clamp(i.Height, 0.2f, 3f) + 0.25f);
                case ThingKind.Opening: return Middle(Edge) + Vector3.Up * (FloorY(Edge.Level) + DoorH + 0.35f);
                case ThingKind.Slot when m.RoundAt(Slot.Level, Slot.Cx, Slot.Cz) is Round rd:
                    return BuildingMesher.RoundCentre(rd) + BuildingMesher.ADir(rd.Angle(Slot.Slot)) * rd.R * Tile + Vector3.Up * (FloorY(Slot.Level) + DoorH + 0.35f);
                case ThingKind.Fence: return Middle(Edge) + Vector3.Up * 1.35f;
                case ThingKind.Room when m.Bounds(Room) is Rect b:
                {
                    // (over a tile of its own nearest its middle: a room can have a corner bitten out)
                    int lvl = m.LevelOf(Room);
                    float cx = b.X + b.W * 0.5f, cz = b.Z + b.D * 0.5f;
                    var t = m.TilesOf(Room, lvl).OrderBy(t => (t.X + 0.5f - cx) * (t.X + 0.5f - cx) + (t.Z + 0.5f - cz) * (t.Z + 0.5f - cz)).FirstOrDefault();
                    bool square = m.RoomAt(lvl, (int)cx, (int)cz) == Room;
                    return new Vector3((square ? cx : t.X + 0.5f) * Tile, FloorY(lvl) + 1.1f, (square ? cz : t.Z + 0.5f) * Tile);
                }
                default: return Vector3.Zero;
            }
        }

        static Vector3 Middle(Edge e) => e.Vertical ? new Vector3(e.X * Tile, 0, (e.Z + 0.5f) * Tile) : new Vector3((e.X + 0.5f) * Tile, 0, e.Z * Tile);
    }
}
