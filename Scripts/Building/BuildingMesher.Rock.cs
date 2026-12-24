// A home carved out of the rock of the dwarves' halls (LotModel.Rock, Model/RockStyle.cs): its rooms are walled like any other's, but
// round them is the mountain, so nothing is drawn of the outside of its walls but the front on the street
// (Dwarves/HoldMeshes.Fronts.cs): cut stone from the street to the next one over it, whatever is behind. It has no roof, only
// ceilings; what lies round the rooms when one looks down into them is the halls' (Dwarves/HallsFeature.Homes.cs: the cut).
// A window on the street is a lit pane on either face of the wall, so there is no hole in it.
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Dwarves;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        // (made when first asked for: LandTrim is another file's, and which file's statics are made first nobody says)
        static Trim rockTrim;
        static Trim RockTrim => rockTrim ??= LandTrim with { Beam = Palette.Hex("#6b4630"), Frame = Palette.Hex("#c9b8a6"), Stone = Palette.Hex("#857a74"), Wood = Palette.Hex("#6e4730"), Shutter = Palette.Hex("#8a5a34"), Knob = Palette.Hex("#e0b04a") };
        static readonly Color RockSkirt = Palette.Hex("#8d8179"), RockCeiling = Palette.Hex("#6f655f");

        /// <summary>The front of one floor (and, over the upper one, the crown), and what one bumps into of it.</summary>
        static void RockFront(MeshBuilder b, LotModel m, int storey, BuildingMeshes r)
        {
            HoldMeshes.Furnish(b, () => HoldMeshes.HomeFront(b, m, storey));
            UseToon(b);
            if (r == null) return;
            float w = m.W * T;
            if (storey == 2) { r.RockBox(0f, w, HoldMeshes.FrontTop1, HoldMeshes.FrontTop, -0.3f, 0.3f, 2); return; }
            for (int x = 0; x < m.W; x++)
                if (m.RoomAt(storey, x, 0) == 0) r.RockBox(x * T, (x + 1) * T, storey == 0 ? 0f : HoldMeshes.FrontTop0, storey == 0 ? HoldMeshes.FrontTop0 : HoldMeshes.FrontTop1, -0.4f, 0.12f, storey);
                else if (storey == 0 && HoldMeshes.HasCounter(m, x)) r.RockBox(x * T + 0.1f, (x + 1) * T - 0.1f, 0f, 1f, -0.95f, 0f, 0);
        }

        static void RockBox(this BuildingMeshes r, float x0, float x1, float y0, float y1, float z0, float z1, int level) =>
            r.Boxes.Add(new BoxShapeSpec { Center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), Size = new Vector3(x1 - x0, y1 - y0, z1 - z0), Level = level });

        /// <summary>A door onto the street, or a window's inner face.</summary>
        static void RockOpening(MeshBuilder b, Edge e, Opening op, float y0, float y1, BuildingMeshes r, bool cut)
        {
            float h = WallT * 0.5f, mid = (e.X + 0.5f) * T;
            if (op.Kind != "door")
            {
                if (y1 < y0 + HoldMeshes.FrontSill + HoldMeshes.FrontWindowH) return;
                using (b.PushXf(new Vector3(mid, 0f, h), 180f)) HoldMeshes.Furnish(b, () => HoldMeshes.HomeWindow(b, 0f, y0 + HoldMeshes.FrontSill, -0.01f));
                return;
            }
            float a = (T - DoorW) * 0.5f, d = T - a;
            if (!cut) using (b.PushXf(new Vector3(mid, y0, h), 180f)) HoldMeshes.Furnish(b, () => HoldMeshes.HomeDoorway(b, false));
            EdgeBox(b, e, a, d, y0 - 0.02f, y0 + 0.03f, -h, h, RockTrim.WoodDark);
            if (r != null)
            {
                var (p0, u, n) = Frame(e);
                Hang(r, HoldMeshes.HomeLeaf(op.Color >= 0 ? Fabric(op.Color) : (Color?)null), new Transform3D(new Basis(u, Vector3.Up, u.Cross(Vector3.Up)), p0 + u * a + Vector3.Up * (y0 + 0.01f)), -1f, p0 + u * (T * 0.5f) + Vector3.Up * (y0 + 1f), e.Level);
            }
            DoorStep(b, e, -1, a, d, r);
        }

        /// <summary>What is over a floor's rooms: their ceilings, and over the upper floor the crown of the front.</summary>
        static MeshBuilder RockTop(LotModel m, int level)
        {
            if (level >= RockStyle.Floors) return null;
            var b = new MeshBuilder();
            float y = FloorY(level + 1) - 0.01f;
            UsePattern(b, "slabs");
            for (int z = 0; z < m.D; z++)
                for (int x = 0; x < m.W; x++)
                    if (m.RoomAt(level, x, z) != 0 && m.RoomAt(level + 1, x, z) == 0)
                        b.Quad(new Vector3(x * T, y, z * T), new Vector3((x + 1) * T, y, z * T), new Vector3((x + 1) * T, y, (z + 1) * T), new Vector3(x * T, y, (z + 1) * T), RockCeiling, Vector3.Down);
            UseToon(b);
            if (level == RockStyle.Floors - 1) RockFront(b, m, 2, null);
            return b.IsEmpty ? null : b;
        }
    }
}
