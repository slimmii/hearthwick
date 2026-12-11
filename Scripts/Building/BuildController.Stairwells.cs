// Build mode's help with stairs and ladders: where they come out upstairs. The floors above the one being worked on are
// hidden, so the stairwell (LotModel.Stairwell.cs) is drawn on the floor above: the opening (green, amber while it
// leads nowhere yet, red where it cannot go), the walls up there round it (red where one cuts through it), what stands
// in the way, the floor one steps off onto at the top, and posts up from the stairs to show where that is. Drawn for the
// stairs or ladder about to be placed, for every one while placing stairs, and always for those that come out wrong.
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class BuildController
    {
        MeshInstance3D wellPreview;
        /// <summary>The stairs or ladder under the pointer, about to be placed (null: none).</summary>
        Prop hoverStairs;

        static readonly Color WellOk = new(0.45f, 0.95f, 0.45f), WellLater = new(1f, 0.78f, 0.25f), WellBad = new(1f, 0.3f, 0.25f),
            LandingC = new(0.55f, 0.85f, 1f), WallC = new(0.92f, 0.88f, 0.78f);

        static Color WellColor(Stairwell w) => w.Refused ? WellBad : w.Trouble == StairTrouble.None ? WellOk : WellLater;

        /// <summary>Why the stairs (or ladder) about to be placed would not go up as they should, or null.</summary>
        public static string StairWarning(Stairwell w, bool ladder) => w?.Trouble switch
        {
            StairTrouble.Wall => Loc.T(ladder ? "The hatch would come out in a wall of the floor above: move the ladder"
                : "The stairs would come up through a wall of the floor above (shown in red): move them or turn them with R"),
            StairTrouble.Blocked => Loc.T("Something stands upstairs where it comes up: clear that spot first"),
            StairTrouble.NoFloorAbove => Loc.T("There is no floor above this one: it leads nowhere"),
            StairTrouble.NoRoomAbove => Loc.T("It leads nowhere yet: it needs a room above (go up with +)"),
            StairTrouble.NoLanding => Loc.T(ladder ? "Nowhere to step off at the top: the hatch needs free floor next to it, in the same room"
                : "Nowhere to step off at the top: the top step needs free floor behind or beside it, in the same room"),
            _ => null,
        };

        /// <summary>Stairwells that come out wrong (a wall through them, something standing in them).</summary>
        static int Refused(LotModel m) => Enumerable.Range(0, LotModel.MaxLevels).Sum(l => m.StairwellsFrom(l).Count(w => w.Refused));

        void ShowStairwells()
        {
            if (wellPreview == null)
            {
                wellPreview = new MeshInstance3D { Name = "Stairwells", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, SortingOffset = 3f };
                AddChild(wellPreview);
            }
            var m = Lot?.Model;
            if (m == null) { wellPreview.Visible = false; return; }
            bool placingStairs = hoverStairs != null && PropInfos.Get(hoverStairs.Id) is { Ladder: false };
            var wells = new List<(Stairwell W, bool Full)>();
            if (hoverStairs != null && m.StairwellOf(hoverStairs) is Stairwell hw) wells.Add((hw, true));
            foreach (var w in m.StairwellsFrom(Level))
                if (w.Refused || placingStairs) wells.Add((w, false));
            if (Level > 0)
                foreach (var w in m.StairwellsFrom(Level - 1)) wells.Add((w, false));
            if (wells.Count == 0) { wellPreview.Visible = false; return; }

            var b = new MeshBuilder(Mat.Overlay(0.55f, noDepth: true));
            foreach (var (w, full) in wells) DrawWell(b, m, w, full);
            wellPreview.Mesh = b.ToMesh();
            wellPreview.GlobalTransform = Lot.GlobalTransform;
            wellPreview.Visible = true;
        }

        /// <summary>One stairwell on the floor above its stairs. Full: the one about to be placed (the walls round it and
        /// posts up to it too).</summary>
        void DrawWell(MeshBuilder b, LotModel m, Stairwell w, bool full)
        {
            if (w.Trouble == StairTrouble.NoFloorAbove || w.Opening.Count == 0) return;
            int up = w.Upper;
            float y = FloorY(up) + 0.04f;
            var col = WellColor(w);
            Vector3 Mid((int X, int Z) t, float h) => new((t.X + 0.5f) * Tile, h, (t.Z + 0.5f) * Tile);
            // the opening, and a rim round it
            foreach (var t in w.Opening)
                b.Box(Mid(t, y), new Vector3(Tile - 0.16f, 0.04f, Tile - 0.16f), w.Blocked.Contains(t) ? WellBad : col);
            var open = w.Opening.ToHashSet();
            foreach (var t in w.Opening)
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (open.Contains((t.X + dx, t.Z + dz))) continue;
                    var c = Mid(t, y + 0.02f) + new Vector3(dx, 0, dz) * (Tile * 0.5f - 0.04f);
                    b.Box(c, dx != 0 ? new Vector3(0.08f, 0.06f, Tile) : new Vector3(Tile, 0.06f, 0.08f), col);
                }
            // what stands in the way up there
            foreach (var t in w.Blocked) b.Box(Mid(t, y + 0.35f), new Vector3(Tile * 0.6f, 0.7f, Tile * 0.6f), WellBad);
            // where one steps off at the top (an arrow from the top step onto it)
            if (!w.Refused)
                foreach (var t in w.Landing)
                {
                    b.Box(Mid(t, y), new Vector3(Tile - 0.5f, 0.05f, Tile - 0.5f), LandingC);
                    Vector3 from = Mid(w.Top, y + 0.05f), to = Mid(t, y + 0.05f);
                    b.Box((from + to) * 0.5f, new Vector3(Mathf.Abs(to.X - from.X) + 0.12f, 0.04f, Mathf.Abs(to.Z - from.Z) + 0.12f), LandingC);
                }
            // the walls up there: those through the opening in red, full height; for the one about to be placed the
            // floor above's plan, low (its doors green), as that floor is hidden
            foreach (var e in w.Walls) WallSlab(b, e, y, 2.2f, WellBad);
            if (full)
                for (int z = 0; z <= m.D; z++)
                    for (int x = 0; x <= m.W; x++)
                        foreach (var e in new[] { new Edge(up, x, z, true), new Edge(up, x, z, false) })
                        {
                            if ((e.Vertical ? z >= m.D : x >= m.W) || w.Walls.Contains(e) || !m.IsWall(e)) continue;
                            WallSlab(b, e, y, 0.35f, m.Openings.ContainsKey(e) ? WellOk : WallC);
                        }
            // posts from the stairs up to the opening's corners
            if (full)
            {
                float lo = FloorY(w.Stairs.Level);
                float ax = w.Opening.Min(t => t.X) * Tile, bx = (w.Opening.Max(t => t.X) + 1) * Tile;
                float az = w.Opening.Min(t => t.Z) * Tile, bz = (w.Opening.Max(t => t.Z) + 1) * Tile;
                foreach (var (px, pz) in new[] { (ax, az), (bx, az), (ax, bz), (bx, bz) })
                    b.Box(new Vector3(px, (lo + y) * 0.5f, pz), new Vector3(0.05f, y - lo, 0.05f), col);
            }
        }

        static void WallSlab(MeshBuilder b, Edge e, float y, float h, Color c)
        {
            var center = e.Vertical ? new Vector3(e.X * Tile, y + h * 0.5f, (e.Z + 0.5f) * Tile) : new Vector3((e.X + 0.5f) * Tile, y + h * 0.5f, e.Z * Tile);
            b.Box(center, e.Vertical ? new Vector3(0.16f, h, Tile) : new Vector3(Tile, h, 0.16f), c);
        }

        string shownWarning;
        /// <summary>Puts the hovered stairs' trouble in the panel's hint line (null: the tool's own hint).</summary>
        void WarnStairs()
        {
            string warn = hoverStairs == null ? null : StairWarning(Lot.Model.StairwellOf(hoverStairs), PropInfos.Get(hoverStairs.Id)?.Ladder == true);
            if (warn == shownWarning) return;
            shownWarning = warn;
            panel.Warn(warn);
        }
    }
}
