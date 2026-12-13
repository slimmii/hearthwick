// Igloos: a round room on the ground floor whose outside wall is snow blocks (Styles.SnowWall), whole (all four
// quarters round) and with nothing built on it, is not a tower but an igloo: a dome of snow blocks from the ground
// up, an entrance tunnel at each door slot, ice panes at the window slots (BuildingMesher.Igloo.cs draws it; sketched
// in tools/blender_sketch/igloo.py). Nothing new is saved: it is a round room painted with snow blocks, so painting it
// timber gives back a tower and painting a lone tower with snow blocks makes an igloo. Snow blocks and the "igloo"
// template are only offered on lots in the snow of the north (Template.NeedsSnow; the build panel and the MCP tools
// ask WorldLayout.Snowy). Engine-free.
using System;
using System.Linq;

namespace Hearthwick.Building.Model
{
    /// <summary>The dome's shape, in lot-local metres around the round room's centre, y up from the lot's ground. The
    /// profile is a superellipse: steep at the foot, round over the top. Its shell stands a little outside the round
    /// room's circle, so what fits in the circle fits under it at the foot.</summary>
    public static class Dome
    {
        public const float Shell = 0.4f, Exp = 3f;
        /// <summary>How far the middle of the shell stands outside the room's circle at the foot.</summary>
        public const float Out = 0.28f;
        /// <summary>The entrance tunnel: inner half width and height (from the ground), the shell, its length past the dome.</summary>
        public const float TunW = 0.7f, TunH = 2.4f, TunT = 0.32f, TunL = 1.6f;

        /// <summary>The shell's middle at the foot, for a round room of radius rm metres.</summary>
        public static float Radius(float rm) => rm + Out;
        /// <summary>The shell's middle at the top, above the ground.</summary>
        public static float Height(float rm) => 1.7f + 0.5f * rm;

        /// <summary>How far from the centre the shell is at a height (off: out from its middle, -Shell/2 the inner face);
        /// 0 above the top.</summary>
        public static float RadiusAt(float rm, float y, float off = 0f)
        {
            float h = Height(rm) + off;
            if (y >= h) return 0f;
            return (Radius(rm) + off) * MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Max(0f, y) / h, Exp)), 1f / Exp);
        }

        /// <summary>How high the shell is at a distance from the centre (0 past its foot).</summary>
        public static float HeightAt(float rm, float r, float off = 0f)
        {
            float rr = Radius(rm) + off;
            if (r >= rr) return 0f;
            return (Height(rm) + off) * MathF.Pow(1f - MathF.Pow(MathF.Max(0f, r) / rr, Exp), 1f / Exp);
        }

        /// <summary>How far from the centre a tunnel's mouth is (where one walks out of it).</summary>
        public static float Mouth(float rm) => Radius(rm) + Shell * 0.5f + TunL;
    }

    public sealed partial class LotModel
    {
        /// <summary>Is this round room an igloo? (Ground floor, all four quarters round, snow-block walls, nothing on it.)</summary>
        public bool IsIgloo(Round r)
        {
            if (r.Level != 0 || r.Q != 15) return false;
            int id = RoomOf(r);
            if (!Rooms.TryGetValue(id, out var room) || room.WallStyle != Styles.SnowWall) return false;
            return TilesOf(id, 0).All(t => RoomAt(1, t.X, t.Z) == 0);
        }

        /// <summary>The igloo a room is, if it is one.</summary>
        public Round? IglooOf(int roomId) => RoundOf(roomId) is Round r && IsIgloo(r) ? r : null;

        /// <summary>Does a prop stand under an igloo's dome, its top clear of the shell at the corners of its footprint
        /// (less the margin InsideRound leaves)?</summary>
        bool UnderDome(Round r, Prop p, PropInfo info)
        {
            if (info.Flat) return true;
            var (w, d) = Footprint(info, p.Rot);
            float s = r.R == 1 ? 0.3f : 0.2f, rm = r.R * HomeNav.Tile, top = HomeNav.Foundation + info.Height + 0.05f;
            foreach (float x in new[] { p.X + s, p.X + w - s })
                foreach (float z in new[] { p.Z + s, p.Z + d - s })
                {
                    float dist = MathF.Sqrt((x - r.Cx) * (x - r.Cx) + (z - r.Cz) * (z - r.Cz)) * HomeNav.Tile;
                    if (Dome.HeightAt(rm, dist, -Dome.Shell * 0.5f) < top) return false;
                }
            return true;
        }
    }

    /// <summary>The ready-made igloo (the template "igloo"): as big a dome as the lot takes (3 tiles round, or 2 on a
    /// small plot) with its tunnel to the lot front, two ice windows, a bed under the dome, furs on the floor, a lamp,
    /// and the fishing gear and a barrel by the door.</summary>
    public static class Igloo
    {
        public const string Id = "igloo";

        public static void Build(LotModel m, int seed)
        {
            var rnd = new Random(seed);
            int R = m.W >= 8 && m.D >= 9 ? 3 : 2;
            // (room in front for the tunnel: it reaches about a tile and a half past the circle)
            int cx = m.W / 2, cz = Math.Min(m.D - R, 2 + R);
            int id = m.AddRoundRoom(0, new Rect(cx - R, cz - R, R * 2, R * 2), "living", autoOpenings: false);
            if (id == 0 || !m.Rooms.TryGetValue(id, out var room)) return;
            room.WallStyle = Styles.SnowWall; room.WallColor = 1;
            room.InteriorStyle = Styles.PlainInside; room.InteriorColor = 1;
            room.FloorStyle = "carpet"; room.FloorColor = 5;
            var rd = m.RoundOf(id).Value;
            int n = rd.Slots;
            m.SetArcOpening(LotModel.SlotOf(rd, 0), "door");
            m.SetArcOpening(LotModel.SlotOf(rd, n / 4), "window", "plain");
            m.SetArcOpening(LotModel.SlotOf(rd, n - n / 4), "window", "plain");
            m.RoofShape = "gable";   // (the dome is its own roof; a tower made of it later gets a cone)

            int fur = new[] { 12, 13, 10 }[rnd.Next(3)];   // Palette.Fabric: browns and cream, furs
            void Try(string prop, int color, params (int X, int Z, int Rot)[] at)
            {
                foreach (var (x, z, rot) in at)
                    if (m.AddProp(prop, 0, cx + x, cz + z, rot, color) != null) return;
            }
            if (R == 3)
            {
                Try("rug", fur, (-1, -1, 0));
                Try("bed_double", -1, (-1, 1, 0), (-1, 0, 0));
                Try("chest", -1, (1, 1, 0), (-2, 1, 0));
                Try("lantern_stand", -1, (-2, 1, 0), (-2, 0, 0), (1, 1, 0));
                Try("table_round", -1, (1, -1, 0));
                Try("stool", -1, (2, -1, 1), (1, 0, 0));
                Try("fishing_gear", -1, (-3, -1, 0), (-2, -2, 0));
            }
            else
            {
                Try("rug_small", fur, (-1, -1, 0));
                Try("bed", -1, (0, 0, 0), (-1, 0, 0));
                Try("chest", -1, (1, 0, 0), (1, -1, 0));
                Try("lantern_stand", -1, (-1, 0, 0), (-2, 0, 0));
                Try("stool", -1, (-2, -1, 0), (1, -1, 0));
            }
            // by the door, outside
            int front = cz - R - 2;
            if (front >= 0)
            {
                m.AddProp("fishing_gear", 0, Math.Max(0, cx - 3), front, 0);
                m.AddProp("barrel", 0, Math.Min(m.W - 1, cx + 2), front, 0);
            }
            m.AddProp("lamp_post", 0, Math.Min(m.W - 1, cx + 2), 0, 0);
        }
    }
}
