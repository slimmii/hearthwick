// Where people sit on the furniture (engine-free: residents' HomeNav, the player's seats in World/Seats.cs and the tests
// share it). Each seat prop has a few places, measured on its mesh (Building/PropMeshes.cs): the point on the seat right
// under the sitter's hips, how high the seat is there, which way they face and how far the seat runs on in front of the
// hips (Reach). The rig lowers its thighs onto Top and picks its legs from Reach (CharacterRig.SitReach): a seat that ends
// just past the hips lets the shins hang down in front of it, a deep one (a chair, sat back against its backrest) has
// the legs out along it. A backless seat can be sat on from either side (TwoSided: the same place mirrored).
//
// Prop-local metres: x across the prop, z toward its back (the front faces -z), y up from the floor.
using System;
using System.Collections.Generic;

namespace Hearthwick.Building.Model
{
    /// <summary>One place to sit on a prop (prop-local): under the hips, the seat's height there, the way the sitter faces
    /// (Back: toward the prop's back, +z), how far the seat runs on in front of the hips, and whether it may be sat on facing
    /// the other way too. StandAt: where one stands to sit down, along the sitter's facing from the hips (NaN: a step in
    /// front of the seat; negative: behind it, as at a picnic table, where one steps over the bench).</summary>
    public readonly record struct SeatPlace(float X, float Z, float Top, float Reach, bool Back = false, bool TwoSided = false, float StandAt = float.NaN)
    {
        /// <summary>The same place sat on facing the other way (mirrored front to back).</summary>
        public SeatPlace Turned => this with { Z = -Z, Back = !Back };
        /// <summary>How far ahead of the hips (along the sitter's facing) one stands to sit down.</summary>
        public float Stand => float.IsNaN(StandAt) ? Reach + Seating.StandAhead : StandAt;
    }

    /// <summary>A seat in a lot (lot-local): the prop and its place, where the hips go (X, Z on the seat, Top its height),
    /// the lot-local yaw the sitter faces (a yaw of y faces (-sin y, -cos y)) and the floor it stands on. Turned: a backless
    /// seat's place sat on facing the other way (the same Key: one sitter between them).</summary>
    public readonly record struct LotSeat(long PropUid, int Slot, int Level, float X, float Z, float Top, float Yaw, float Reach, float Floor, float StandAt, bool Turned = false)
    {
        public (long, int) Key => (PropUid, Slot);
        /// <summary>Where one stands to sit down and gets up to (lot-local x, z): a step in front of the seat, mostly.</summary>
        public (float X, float Z) Stand => (X - MathF.Sin(Yaw) * StandAt, Z - MathF.Cos(Yaw) * StandAt);
    }

    /// <summary>A place to lie in a bed of a lot (lot-local; a double bed has two): where the feet go on the mattress (X, Y,
    /// Z: a little in front of the middle, so the head lies on the pillow), the yaw the sleeper's rig faces before it tips
    /// back (toward the foot of the bed: the head points the other way), the floor, the bed's front (Fx, Fz: toward its
    /// foot, a unit vector), its +x across (Sx, Sz) and the stand points beside it (Sides: where one stands to get in and
    /// gets out to, the best first: the open side of the bed, then its foot).</summary>
    public readonly record struct LotBed(long PropUid, int Slot, int Level, float X, float Y, float Z, float Yaw, float Floor, int Fx, int Fz,
        int Sx, int Sz, (float X, float Z)[] Sides)
    {
        public (long, int) Key => (PropUid, Slot);
    }

    public static class Seating
    {
        /// <summary>The feet of a sleeper over the floor (on the mattress: Building/PropMeshes.cs BedImpl).</summary>
        public const float BedTop = 0.68f;
        /// <summary>How far the side of a bed is from the middle of its place, and the foot from where the feet go.</summary>
        const float BedHalf = 0.55f, BedFoot = 1.25f, BedStand = 0.42f;

        /// <summary>Can one lie down in it? A sickbed too, but nobody lives in one (HomeNav.IsBed).</summary>
        public static bool IsBunk(string propId) => HomeNav.IsBed(propId) || propId == "sickbed";

        /// <summary>Every place to lie in a lot's beds (lot-local); sick: the sickbeds as well.</summary>
        public static IEnumerable<LotBed> BedsInLot(LotModel m, bool sick = false)
        {
            foreach (var p in m.Props)
            {
                if (!(sick ? IsBunk(p.Id) : HomeNav.IsBed(p.Id))) continue;
                var tiles = new List<(int X, int Z)>(m.FootprintTiles(p));
                if (tiles.Count == 0) continue;
                var (fx, fz) = LotModel.PropFront(p);
                float cx = 0f, cz = 0f;
                foreach (var t in tiles) { cx += t.X; cz += t.Z; }
                cx = (cx / tiles.Count + 0.5f) * HomeNav.Tile; cz = (cz / tiles.Count + 0.5f) * HomeNav.Tile;
                // across the prop's width: its own +x, turned with it (the same turn takes its -z to the front)
                int sx = -fz, sz = fx;
                int room = m.RoomAt(p.Level, tiles[0].X, tiles[0].Z);
                float floor = room != 0 ? HomeNav.FloorY(p.Level) : 0f;
                float yaw = MathF.Atan2(-fx, -fz);
                bool dbl = p.Id is "bed_double" or "dwarf_bed";
                var along = dbl ? new[] { -0.53f, 0.53f } : new[] { 0f };
                for (int i = 0; i < along.Length; i++)
                {
                    float ox = cx + sx * along[i] + fx * 0.1f, oz = cz + sz * along[i] + fz * 0.1f;
                    float side = BedHalf + BedStand;
                    var foot = (ox + fx * (BedFoot + BedStand), oz + fz * (BedFoot + BedStand));
                    // a single bed is got into from either side; each half of a double one from its own side or its foot
                    var sides = dbl
                        ? new[] { (ox + sx * MathF.Sign(along[i]) * side, oz + sz * MathF.Sign(along[i]) * side), foot }
                        : new[] { (ox + sx * side, oz + sz * side), (ox - sx * side, oz - sz * side) };
                    yield return new LotBed(p.Uid, i, p.Level, ox, floor + (p.Id == "sickbed" ? 0.61f : BedTop), oz, yaw, floor, fx, fz, sx, sz, sides);
                }
            }
        }

        /// <summary>How far in front of the seat's front edge one stands to sit down.</summary>
        public const float StandAhead = 0.36f;

        /// <summary>The seats of a prop (by its colour: a coloured bench has cushions on it), or none.</summary>
        public static IReadOnlyList<SeatPlace> Of(string propId, int color = -1)
        {
            switch (propId)
            {
                // a cushioned chair: sat back against the backrest, the legs out over the deep seat
                case "chair": return Chair;
                // a round stool: sat on its front half, the feet forward over the edge
                case "stool": return Stool;
                // the dwarves' own, low (Building/PropMeshes.Dwarf.cs)
                case "dwarf_chair": return DwarfChair;
                case "dwarf_stool": return DwarfStool;
                case "dwarf_bench": return DwarfBench;
                // two planks on trestles (cushions when coloured), a place at each end; backless
                case "bench": return color >= 0 ? BenchCushioned : Bench;
                // a log on two stumps, a plank on top
                case "log_bench": return LogBench;
                // the log one sits on by a campfire (Campfire/CampfireMeshes.cs): lying on the ground, the top split flat
                case "camp_log": return CampLog;
                // a bench on either side of the table, facing it
                case "picnic_table": return Picnic;
                // two pupils on the bench behind a school desk, facing it (one steps in over the bench from behind)
                case "school_desk": return SchoolDesk;
                // (not a prop: the windmill's bench, World/WorldDecor.Windmill.cs; it stands out from the wall, its +x end
                // against it)
                case "mill_bench": return MillBench;
                default: return Array.Empty<SeatPlace>();
            }
        }

        public static bool IsSeat(string propId) => Of(propId).Count > 0;

        /// <summary>How much room a seat prop takes up (prop-local metres, centred): its collision box, the size of the
        /// furniture itself rather than of its tiles, so one can walk up to it, stand in front of it and sit down.</summary>
        public static (float W, float D, float H)? Body(string propId) => propId switch
        {
            "chair" => (0.62f, 0.6f, 0.6f),
            "stool" => (0.56f, 0.56f, 0.52f),
            "bench" => (2.4f, 0.54f, 0.6f),
            "dwarf_chair" => (0.8f, 0.66f, 0.6f),
            "dwarf_stool" => (0.5f, 0.5f, 0.42f),
            "dwarf_bench" => (2.1f, 0.48f, 0.4f),
            "log_bench" => (2.25f, 0.44f, 0.65f),
            "camp_log" => (0.95f, 0.36f, 0.36f),
            "picnic_table" => (2.3f, 1.42f, 0.78f),
            "school_desk" => (2.5f, 1.4f, 0.82f),
            _ => null,
        };

        static readonly SeatPlace[] Chair = { new(0f, 0.04f, 0.57f, 0.32f) };
        static readonly SeatPlace[] Stool = { new(0f, -0.09f, 0.508f, 0.155f, TwoSided: true) };
        static readonly SeatPlace[] Bench = { new(-0.57f, -0.13f, 0.495f, 0.11f, TwoSided: true), new(0.57f, -0.13f, 0.495f, 0.11f, TwoSided: true) };
        static readonly SeatPlace[] BenchCushioned = { new(-0.57f, -0.11f, 0.585f, 0.11f, TwoSided: true), new(0.57f, -0.11f, 0.585f, 0.11f, TwoSided: true) };
        static readonly SeatPlace[] DwarfChair = { new(0f, 0.02f, 0.425f, 0.27f) };
        static readonly SeatPlace[] DwarfStool = { new(0f, -0.07f, 0.41f, 0.14f, TwoSided: true) };
        static readonly SeatPlace[] DwarfBench = { new(-0.5f, -0.11f, 0.38f, 0.11f, TwoSided: true), new(0.5f, -0.11f, 0.38f, 0.11f, TwoSided: true) };
        static readonly SeatPlace[] LogBench = { new(-0.55f, -0.08f, 0.625f, 0.12f, TwoSided: true), new(0.55f, -0.08f, 0.625f, 0.12f, TwoSided: true) };
        static readonly SeatPlace[] CampLog = { new(0f, 0.02f, 0.36f, 0.12f) };
        static readonly SeatPlace[] MillBench = { new(-0.25f, -0.06f, 0.455f, 0.11f, TwoSided: true) };
        static readonly SeatPlace[] SchoolDesk = { new(-0.6f, 0.44f, 0.48f, 0.14f, StandAt: -0.62f), new(0.6f, 0.44f, 0.48f, 0.14f, StandAt: -0.62f) };
        static readonly SeatPlace[] Picnic =
        {
            // (one steps in over the bench from behind it)
            new(-0.6f, -0.545f, 0.465f, 0.115f, Back: true, StandAt: -0.5f), new(0.6f, -0.545f, 0.465f, 0.115f, Back: true, StandAt: -0.5f),
            new(-0.6f, 0.545f, 0.465f, 0.115f, StandAt: -0.5f), new(0.6f, 0.545f, 0.465f, 0.115f, StandAt: -0.5f),
        };

        /// <summary>A prop-local point turned with the prop (a turn of a radians about y, as Godot turns: -z goes to
        /// (-sin a, -cos a)).</summary>
        public static (float X, float Z) Turn(float x, float z, float a)
        {
            float c = MathF.Cos(a), s = MathF.Sin(a);
            return (x * c + z * s, -x * s + z * c);
        }

        /// <summary>Every seat of a lot's props (lot-local); bothWays adds a backless seat's places turned round as well.</summary>
        public static IEnumerable<LotSeat> InLot(LotModel m, bool bothWays = false)
        {
            foreach (var p in m.Props)
            {
                var places = Of(p.Id, p.Color);
                if (places.Count == 0) continue;
                var info = PropInfos.Get(p.Id);
                var (w, d) = info != null ? LotModel.Footprint(info, p.Rot) : (1, 1);
                float floor = p.Level == 0 && m.RoomAt(0, p.X, p.Z) == 0 ? 0f : HomeNav.FloorY(p.Level);
                float cx = (p.X + w * 0.5f) * HomeNav.Tile, cz = (p.Z + d * 0.5f) * HomeNav.Tile;
                float a = p.Rot * MathF.PI * 0.5f;
                for (int i = 0; i < places.Count; i++)
                {
                    foreach (var s in bothWays && places[i].TwoSided ? new[] { places[i], places[i].Turned } : new[] { places[i] })
                    {
                        var (ox, oz) = Turn(s.X, s.Z, a);
                        yield return new LotSeat(p.Uid, i, p.Level, cx + ox, cz + oz, floor + s.Top, a + (s.Back ? MathF.PI : 0f), s.Reach, floor, s.Stand, s != places[i]);
                    }
                }
            }
        }
    }
}
