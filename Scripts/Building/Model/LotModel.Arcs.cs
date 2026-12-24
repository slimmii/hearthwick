// Round rooms (towers): a room whose tiles are the ones with their centre inside a circle of a whole number of tiles
// around a grid point. The tiles keep everything tile-based working (being inside, props, floors above); the Round on
// top says the wall is the circle, not the stair-stepped tile edges. Doors and windows stand in slots around the circle
// (slot 0 faces the lot front, -z; they count on toward +x). Each quarter of the circle stands by itself: where another
// room meets a quarter, or its tiles change, that quarter turns into plain tiles with straight walls and the rest stays
// round. So a tower joins a house with ordinary walls and doors.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hearthwick.Building.Model
{
    /// <summary>A circle of radius R tiles around the grid point (Cx, Cz) of a level. Q says which quarters are still
    /// round (bit q = the quarter turn starting at angle q * 90 degrees: 0 front to +x, 1 +x to back, 2 back to -x,
    /// 3 -x to front); the others are plain tiles with straight walls.</summary>
    public readonly record struct Round(int Level, int Cx, int Cz, int R, int Q = 15)
    {
        /// <summary>Is the tile in the circle's square?</summary>
        public bool Covers(int x, int z) => x >= Cx - R && x < Cx + R && z >= Cz - R && z < Cz + R;
        /// <summary>Is the tile's centre inside the circle? (Those are the room's tiles in a round quarter.)</summary>
        public bool Inside(int x, int z) { float dx = x + 0.5f - Cx, dz = z + 0.5f - Cz; return dx * dx + dz * dz < R * R; }
        public Rect Square => new(Cx - R, Cz - R, R * 2, R * 2);
        /// <summary>The quarter a tile lies in.</summary>
        public int Quad(int x, int z) => x >= Cx ? (z < Cz ? 0 : 1) : (z >= Cz ? 2 : 3);
        public bool Curved(int q) => (Q >> q & 1) != 0;
        /// <summary>Is the tile in a quarter that is still round?</summary>
        public bool CurvedAt(int x, int z) => Covers(x, z) && Curved(Quad(x, z));
        public Rect QuadRect(int q) => new(q < 2 ? Cx : Cx - R, q == 1 || q == 2 ? Cz : Cz - R, R, R);
        /// <summary>The tile of a quarter that touches the centre.</summary>
        public (int X, int Z) Anchor(int q) => (q < 2 ? Cx : Cx - 1, q == 1 || q == 2 ? Cz : Cz - 1);
        /// <summary>Wall slots around the circle, each about a tile long (an even number).</summary>
        public int Slots => 2 * (int)(MathF.PI * R / 0.966f);
        /// <summary>The angle of a slot's middle: 0 faces -z, a quarter turn faces +x. The direction is (sin, -cos).</summary>
        public float Angle(int slot) => slot * MathF.Tau / Slots;
        /// <summary>The slot facing a point (tile units, lot-local).</summary>
        public int SlotAt(float x, float z)
        {
            float a = MathF.Atan2(x - Cx, -(z - Cz));
            int n = Slots;
            return (((int)MathF.Round(a / (MathF.Tau / n)) % n) + n) % n;
        }
        static int QuadOfAngle(float a) => (int)MathF.Floor((a % MathF.Tau + MathF.Tau) % MathF.Tau / (MathF.PI * 0.5f)) & 3;
        /// <summary>Is the whole slot on round wall? (Only those can hold a door or a window.)</summary>
        public bool SlotOk(int slot)
        {
            if (slot < 0 || slot >= Slots) return false;
            float mid = Angle(slot), half = MathF.PI / Slots - 0.001f;
            return Curved(QuadOfAngle(mid - half)) && Curved(QuadOfAngle(mid)) && Curved(QuadOfAngle(mid + half));
        }
        /// <summary>The round stretches of the wall, as angle ranges (a range may run past a full turn).</summary>
        public IEnumerable<(float A0, float A1)> Arcs()
        {
            if (Q == 15) { yield return (0f, MathF.Tau); yield break; }
            for (int s = 0; s < 4; s++)
            {
                if (!Curved(s) || Curved((s + 3) & 3)) continue;
                int e = s;
                while (Curved((e + 1) & 3)) e++;
                yield return (s * MathF.PI * 0.5f, (e + 1) * MathF.PI * 0.5f);
            }
        }
        /// <summary>The parts of an angle range that lie on round wall.</summary>
        public IEnumerable<(float A0, float A1)> Clip(float a0, float a1)
        {
            if (Q == 15) { yield return (a0, a1); yield break; }
            foreach (var (r0, r1) in Arcs())
                for (int k = -1; k <= 1; k++)
                {
                    float lo = MathF.Max(a0, r0 + k * MathF.Tau), hi = MathF.Min(a1, r1 + k * MathF.Tau);
                    if (hi - lo > 1e-4f) yield return (lo, hi);
                }
        }
    }

    public readonly record struct ArcSlot(int Level, int Cx, int Cz, int Slot)
    {
        public override string ToString() => $"A{Level}:{Cx},{Cz}:{Slot}";
        public static ArcSlot Parse(string s)
        {
            var p = s[1..].Split(':', ',');
            return new ArcSlot(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
        }
    }

    /// <summary>What a tower's roof does over one of its quarters.</summary>
    public enum RoofQuarter { Curved, Square, Over, None }

    public sealed partial class LotModel
    {
        public readonly List<Round> Rounds = new();
        public readonly Dictionary<ArcSlot, Opening> ArcOpenings = new();

        /// <summary>The room a tower belongs to: the one at the centre of its first round quarter.</summary>
        public int RoomOf(Round r)
        {
            for (int q = 0; q < 4; q++)
            {
                if (!r.Curved(q)) continue;
                var (x, z) = r.Anchor(q);
                int id = RoomAt(r.Level, x, z);
                if (id != 0) return id;
            }
            return 0;
        }

        public Round? RoundOf(int roomId)
        {
            if (roomId == 0) return null;
            foreach (var r in Rounds) if (RoomOf(r) == roomId) return r;
            return null;
        }

        public Round? RoundAt(int level, int cx, int cz)
        {
            foreach (var r in Rounds) if (r.Level == level && r.Cx == cx && r.Cz == cz) return r;
            return null;
        }

        /// <summary>The tower whose round quarter this tile lies in (its empty corner tiles included).</summary>
        public Round? CurveAt(int level, int x, int z)
        {
            foreach (var r in Rounds) if (r.Level == level && r.CurvedAt(x, z)) return r;
            return null;
        }

        /// <summary>Is this tile edge replaced by a round wall? (The edge between a tower's tile in a round quarter and
        /// the open air beyond it. Edges along the lines through the centre stay ordinary walls.)</summary>
        public bool ArcCovers(Edge e)
        {
            if (Rounds.Count == 0) return false;
            var (a, b) = Sides(e);
            if ((a == 0) == (b == 0)) return false;
            var (t, o) = a != 0 ? (e.A, e.B) : (e.B, e.A);
            if (CurveAt(e.Level, t.X, t.Z) is not Round r || RoomOf(r) != (a != 0 ? a : b)) return false;
            return !r.Covers(o.X, o.Z) || r.Quad(o.X, o.Z) == r.Quad(t.X, t.Z);
        }

        /// <summary>The square a dragged rectangle turns into for a round room: from the rectangle's corner, as wide as its
        /// short side, an even number of tiles (2 at least).</summary>
        public static Rect RoundSquare(Rect r)
        {
            int side = Math.Max(2, Math.Min(r.W, r.D) / 2 * 2);
            return new Rect(r.X, r.Z, side, side);
        }

        /// <summary>A round room filling the square of the rectangle (RoundSquare), taking tiles from rooms there. A
        /// quarter that meets another room is square instead of round. 0 when it does not fit on the lot, or, upstairs,
        /// is not wholly above rooms.</summary>
        public int AddRoundRoom(int level, Rect rect, string type, bool autoOpenings = true)
        {
            if (level < 0 || level >= MaxLevels || Rock) return 0;   // (nobody carves a tower out of the inside of a mountain)
            var sq = RoundSquare(rect);
            if (sq.X < 0 || sq.Z < 0 || sq.X + sq.W > W || sq.Z + sq.D > D) return 0;
            var rd = new Round(level, sq.X + sq.W / 2, sq.Z + sq.W / 2, sq.W / 2);
            bool Held(int x, int z) => level == 0 || RoomAt(level - 1, x, z) != 0;
            for (int z = sq.Z; z < sq.Z + sq.D; z++)
                for (int x = sq.X; x < sq.X + sq.W; x++)
                    if (rd.Inside(x, z) && !Held(x, z)) return 0;
            var rt = RoomTypes.GetOrDefault(type);
            int id = nextRoom++;
            for (int q = 0; q < 4; q++)
            {
                // a quarter with someone's tiles in its corner cannot be round: the tower takes the whole of it
                var qr = rd.QuadRect(q);
                bool whole = false;
                for (int z = qr.Z; z < qr.Z + qr.D; z++)
                    for (int x = qr.X; x < qr.X + qr.W; x++)
                        if (!rd.Inside(x, z) && RoomAt(level, x, z) != 0) whole = true;
                for (int z = qr.Z; z < qr.Z + qr.D; z++)
                    for (int x = qr.X; x < qr.X + qr.W; x++)
                        if (rd.Inside(x, z) || (whole && Held(x, z))) Set(level, x, z, id);
            }
            Rooms[id] = new Room
            {
                Id = id, Type = rt.Id, WallStyle = rt.WallStyle, WallColor = rt.WallColor, InteriorColor = rt.InteriorColor,
                FloorStyle = rt.FloorStyle, FloorColor = rt.FloorColor,
            };
            if (level > 0 && Rooms.TryGetValue(RoomAt(level - 1, rd.Cx, rd.Cz), out var below))
            {
                Rooms[id].WallStyle = below.WallStyle == "stone" ? "timber" : below.WallStyle;
                Rooms[id].WallColor = below.WallColor;
            }
            if (Sea) SeaStyle.NewRoom(this, Rooms[id]);
            Rounds.RemoveAll(o => o.Level == level && o.Cx == rd.Cx && o.Cz == rd.Cz);
            Rounds.Add(rd);
            Cleanup();
            if (autoOpenings && Rooms.ContainsKey(id)) AutoOpenings(id);
            return Rooms.ContainsKey(id) ? id : 0;
        }

        /// <summary>A room drawn exactly over a tower below is a round room too.</summary>
        void RoundLikeBelow(int roomId, int level)
        {
            if (level <= 0 || RoundOf(roomId) != null) return;
            foreach (var b in Rounds.Where(r => r.Level == level - 1).ToList())
            {
                var up = b with { Level = level, Q = 15 };
                if (RoundAt(level, b.Cx, b.Cz) != null || RoomOf(up) != roomId) continue;
                if (!Enumerable.Range(0, 4).Any(q => QuarterState(up, q, roomId) == 0)) continue;
                Rounds.Add(up);
                CleanupRounds();
                return;
            }
        }

        /// <summary>Is a quarter still round? 0: yes. 1: no, a tile of its own is gone. 2: no, something else is in the
        /// way (a tile in its corner, or a room against it).</summary>
        int QuarterState(Round r, int q, int id)
        {
            var qr = r.QuadRect(q);
            int state = 0;
            for (int z = qr.Z; z < qr.Z + qr.D; z++)
                for (int x = qr.X; x < qr.X + qr.W; x++)
                {
                    int here = RoomAt(r.Level, x, z);
                    if (!r.Inside(x, z)) { if (here != 0) state = 2; continue; }
                    if (here != id) return 1;
                    // (inside the square the neighbours are the tower's other quarters: a room there shares a straight wall)
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (!r.Covers(x + dx, z + dz) && RoomAt(r.Level, x + dx, z + dz) != 0) state = 2;
                }
            return state;
        }

        /// <summary>After tile changes: a quarter that is no longer the circle's turns square. When a room came against
        /// it, its corner tiles fill in, so the tower gets a straight side there. A tower with no round quarter left is
        /// plain tiles.</summary>
        void CleanupRounds()
        {
            for (int pass = 0; pass < 4; pass++)
            {
                bool changed = false;
                for (int i = Rounds.Count - 1; i >= 0; i--)
                {
                    var r = Rounds[i];
                    int id = RoomOf(r), mask = r.Q;
                    if (id != 0 && TileCount(id) != TilesOf(id, r.Level).Count(t => r.Covers(t.X, t.Z))) id = 0;
                    for (int q = 0; q < 4 && id != 0; q++)
                    {
                        if (!r.Curved(q)) continue;
                        int state = QuarterState(r, q, id);
                        if (state == 0) continue;
                        mask &= ~(1 << q);
                        if (state != 2) continue;
                        var qr = r.QuadRect(q);
                        for (int z = qr.Z; z < qr.Z + qr.D; z++)
                            for (int x = qr.X; x < qr.X + qr.W; x++)
                                if (RoomAt(r.Level, x, z) == 0 && (r.Level == 0 || RoomAt(r.Level - 1, x, z) != 0)) Set(r.Level, x, z, id);
                    }
                    if (id == 0 || mask == 0) { Rounds.RemoveAt(i); changed = true; }
                    else if (mask != r.Q) { Rounds[i] = r with { Q = mask }; changed = true; }
                }
                if (!changed) break;
            }
            foreach (var s in ArcOpenings.Keys.ToList())
                if (!CanOpenArc(s, null)) ArcOpenings.Remove(s);
            foreach (var e in Openings.Keys.ToList())
                if (ArcCovers(e)) Openings.Remove(e);
        }

        /// <summary>Does a prop stay inside a tower's wall? Its footprint, less the margin most props leave on their tiles,
        /// may reach into the round wall but not through its outer face.</summary>
        bool InsideRound(Round r, Prop p, PropInfo info)
        {
            var (w, d) = Footprint(info, p.Rot);
            return RectInsideRound(r, p.X, p.Z, w, d);
        }

        /// <summary>Does a rectangle of tiles keep inside the round wall (where that quarter is still curved)?</summary>
        bool RectInsideRound(Round r, int px, int pz, int w, int d)
        {
            float s = r.R == 1 ? 0.3f : 0.2f, reach = r.R + 0.05f;
            foreach (float x in new[] { px + s, px + w - s })
                foreach (float z in new[] { pz + s, pz + d - s })
                    if (r.Curved(x >= r.Cx ? (z < r.Cz ? 0 : 1) : (z >= r.Cz ? 2 : 3))
                        && (x - r.Cx) * (x - r.Cx) + (z - r.Cz) * (z - r.Cz) > reach * reach) return false;
            return true;
        }

        // ---- openings in the round wall

        public bool CanOpenArc(ArcSlot s, string kind) => RoundAt(s.Level, s.Cx, s.Cz) is Round r && r.SlotOk(s.Slot);

        public bool SetArcOpening(ArcSlot s, string kind, string style = null, int color = -1)
        {
            if (!CanOpenArc(s, kind)) return false;
            ArcOpenings[s] = new Opening { Kind = kind, Style = style ?? (kind == "door" ? "wood" : "shutters"), Color = color };
            return true;
        }

        public bool RemoveArcOpening(ArcSlot s) => ArcOpenings.Remove(s);

        public static ArcSlot SlotOf(Round r, int slot) => new(r.Level, r.Cx, r.Cz, slot);

        /// <summary>A tower's own doors and windows: on the ground floor a door in the round wall, as near the lot front
        /// as it goes (unless the building it stands against has a door out already), and a window in every second slot.</summary>
        void AutoArcOpenings(Round r)
        {
            int n = r.Slots, id = RoomOf(r);
            var ok = Enumerable.Range(0, n).Where(r.SlotOk).ToList();
            if (ok.Count == 0) return;
            int door = ok.Cast<int?>().FirstOrDefault(k => ArcOpenings.TryGetValue(SlotOf(r, k.Value), out var o) && o.Kind == "door") ?? -1;
            if (r.Level == 0 && door < 0 && !BuildingHasDoorOut(id))
            {
                door = ok.OrderBy(k => Math.Min(k, n - k)).First();
                SetArcOpening(SlotOf(r, door), "door");
            }
            int phase = door < 0 ? 0 : door & 1;
            foreach (int k in ok)
                if ((k & 1) == phase && !ArcOpenings.ContainsKey(SlotOf(r, k))) SetArcOpening(SlotOf(r, k), "window");
        }

        /// <summary>Towers of a level with nothing built on them: each gets a round roof of its own.</summary>
        public List<Round> RoofRounds(int level)
        {
            var list = new List<Round>();
            foreach (var r in Rounds)
            {
                if (r.Level != level) continue;
                int id = RoomOf(r);
                if (id != 0 && TilesOf(id, level).All(t => RoomAt(level + 1, t.X, t.Z) == 0)) list.Add(r);
            }
            return list;
        }

        /// <summary>What a tower's roof does over a quarter. Round: the cone. Square, all the tower's own: a pyramid
        /// corner. Another building's, with nothing higher on it: the cone carries on over that roof. Otherwise nothing.
        /// (A flat roof is round over the round quarters only.)</summary>
        public RoofQuarter RoofOver(Round r, int q)
        {
            if (r.Curved(q)) return RoofQuarter.Curved;
            if (RoofShape == "flat") return RoofQuarter.None;
            int id = RoomOf(r);
            var qr = r.QuadRect(q);
            bool own = true, full = true;
            for (int z = qr.Z; z < qr.Z + qr.D; z++)
                for (int x = qr.X; x < qr.X + qr.W; x++)
                {
                    int here = RoomAt(r.Level, x, z);
                    if (RoomAt(r.Level + 1, x, z) != 0) return RoofQuarter.None;
                    if (here != id) own = false;
                    if (here == 0 && r.Inside(x, z)) full = false;
                }
            return own ? RoofQuarter.Square : full ? RoofQuarter.Over : RoofQuarter.None;
        }

        /// <summary>Is this tile of a tower under its round roof? (The others get ordinary roofs.)</summary>
        public bool RoundRoofCovers(Round r, int x, int z)
        {
            if (!r.Covers(x, z) || RoomAt(r.Level, x, z) != RoomOf(r)) return false;
            return RoofOver(r, r.Quad(x, z)) switch
            {
                RoofQuarter.Curved or RoofQuarter.Square => true,
                RoofQuarter.Over => r.Inside(x, z),
                _ => false,
            };
        }
    }
}
