// What build mode draws over the lot while the pointer moves: the tiles of a room or a pen being drawn, a wall lit up, the
// ghost of a piece of furniture, the thing pointed at and the thing chosen, and a room tried on in other paint. Everything
// is hidden at the start of a frame and shown again by the tool in hand, and only made anew when it looks different.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class BuildController
    {
        /// <summary>A preview: its mesh is made again only when its key changes.</summary>
        sealed class Shown
        {
            public readonly MeshInstance3D Node;
            string key;

            public Shown(BuildController c, string name, float over)
            {
                // (drawn after the lot's own see-through grid and floor tiles, which lie at the same height)
                Node = new MeshInstance3D { Name = name, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, SortingOffset = over };
                c.AddChild(Node);
            }

            public void Show(LotNode lot, string k, Func<MeshBuilder> make)
            {
                if (k != key) { Node.Mesh = make().ToMesh(); key = k; }
                Node.GlobalTransform = lot.GlobalTransform;
                Node.Visible = true;
            }
        }

        Shown rect, edge, hoverMark, chosenMark;
        MeshInstance3D ghost;
        string ghostKey;

        void MakePreviews()
        {
            rect = new Shown(this, "RectPreview", 2f);
            edge = new Shown(this, "EdgePreview", 2f);
            hoverMark = new Shown(this, "HoverMark", 2.2f);
            chosenMark = new Shown(this, "ChosenMark", 2.1f);
            ghost = new MeshInstance3D { Name = "Ghost", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(ghost);
        }

        void HidePreviews()
        {
            if (ghost == null) return;
            foreach (var s in new[] { rect, edge, hoverMark, chosenMark }) s.Node.Visible = false;
            ghost.Visible = false;
        }

        // ---- a room tried on in other paint

        /// <summary>What is tried on now (null: nothing), and on which room.</summary>
        string lookKey, waitKey;
        int lookShown;
        ulong waitSince;
        /// <summary>How long the pointer rests on a room before it is tried on (sweeping over a house builds nothing).</summary>
        const ulong TryOnDelayMs = 80;

        /// <summary>Shows a room (0: none) as a brush would leave it, on a copy of the lot's model: the lot itself, what is
        /// saved and what goes over the net stay as they are until the click. brush: what is on the brush, so it is built
        /// again only when the room, the picks or the lot change.</summary>
        public void TryOn(int id, string brush, Func<LotModel, int, bool> paint)
        {
            string key = id != 0 && Lot.Model.Rooms.ContainsKey(id) ? $"{id}|{Level}|{Lot.Revision}|{Lot.Cutaway}|{brush}" : null;
            if (key == lookKey) return;
            // another room (or none): the last one is itself again at once; a new pick on the same room shows until the
            // next is ready
            if ((key == null || id != lookShown) && lookKey != null) { lookKey = null; Lot.EndLook(); }
            if (key == null) return;
            ulong now = Time.GetTicksMsec();
            if (key != waitKey) { waitKey = key; waitSince = now; }
            if (now - waitSince < TryOnDelayMs) return;
            lookKey = key;
            lookShown = id;
            var look = Lot.Model.Clone();
            if (paint(look, id)) Lot.ShowLook(look, Level, Lot.Cutaway);
            else Lot.EndLook();   // (it looks like that already)
        }

        void EndLook()
        {
            lookKey = waitKey = null;
            Lot?.EndLook();
        }

        // ---- the previews

        float FloorTop => Level == 0 ? Foundation : FloorY(Level);
        float PreviewY => FloorTop + 0.03f;
        static Color Solid(Color c) => new(c.R, c.G, c.B);

        public void ShowRect(Rect r, Color c)
        {
            if (r.Area == 0) return;
            rect.Show(Lot, $"rect|{r}|{Level}|{c}", () =>
            {
                var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: false));
                b.Box(new Vector3((r.X + r.W * 0.5f) * Tile, PreviewY, (r.Z + r.D * 0.5f) * Tile), new Vector3(r.W * Tile - 0.06f, 0.04f, r.D * Tile - 0.06f), Solid(c));
                return b;
            });
        }

        /// <summary>The circle a round room would fill in its square.</summary>
        public void ShowDisc(Rect sq, Color c) => rect.Show(Lot, $"disc|{sq}|{Level}|{c}", () =>
        {
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: false));
            var centre = new Vector3((sq.X + sq.W * 0.5f) * Tile, PreviewY, (sq.Z + sq.D * 0.5f) * Tile);
            b.Cylinder(centre - Vector3.Up * 0.02f, centre + Vector3.Up * 0.02f, sq.W * 0.5f * Tile, sq.W * 0.5f * Tile, Solid(c), 40);
            return b;
        });

        /// <summary>A slot of a round room's wall.</summary>
        public void ShowSlot(ArcSlot s, Color c) => edge.Show(Lot, $"slot|{s}|{c}", () => SlotBox(s, c, 2.4f, false));

        MeshBuilder SlotBox(ArcSlot s, Color c, float height, bool tight)
        {
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
            if (Lot.Model.RoundAt(s.Level, s.Cx, s.Cz) is not Round rd) return b;
            float a = rd.Angle(s.Slot), rm = rd.R * Tile;
            var outward = BuildingMesher.ADir(a);
            var along = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var pos = BuildingMesher.RoundCentre(rd) + outward * rm + Vector3.Up * (PreviewY + height * 0.5f);
            using (b.PushXf(new Transform3D(new Basis(along, Vector3.Up, -outward), pos)))
                b.Box(Vector3.Zero, new Vector3(tight ? DoorW + 0.2f : Mathf.Tau * rm / rd.Slots, height, 0.34f), Solid(c));
            return b;
        }

        public void ShowEdge(Edge e, Color c, float height = 2.4f) => edge.Show(Lot, $"edge|{e}|{c}|{height}", () => EdgeBox(e, c, 0f, height, false));

        MeshBuilder EdgeBox(Edge e, Color c, float from, float height, bool tight)
        {
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
            float y = (e.Level == 0 ? Foundation : FloorY(e.Level)) + 0.03f + from + height * 0.5f, len = tight ? DoorW + 0.24f : Tile;
            b.Box(e.Vertical ? new Vector3(e.X * Tile, y, (e.Z + 0.5f) * Tile) : new Vector3((e.X + 0.5f) * Tile, y, e.Z * Tile),
                e.Vertical ? new Vector3(0.34f, height, len) : new Vector3(len, height, 0.34f), Solid(c));
            return b;
        }

        public void ShowRoomTiles(int roomId, Color c) => rect.Show(Lot, $"tiles|{roomId}|{Level}|{Lot.Revision}|{c}", () =>
        {
            var b = new MeshBuilder(Mat.Overlay(c.A));
            foreach (var (x, z) in Lot.Model.TilesOf(roomId, Level))
                b.Box(new Vector3((x + 0.5f) * Tile, PreviewY, (z + 0.5f) * Tile), new Vector3(Tile - 0.04f, 0.04f, Tile - 0.04f), Solid(c));
            return b;
        });

        /// <summary>A room's outline on its floor: a thin band just inside its walls (the brushes and the hand, which leave the
        /// floor itself to be seen).</summary>
        public void ShowRoomOutline(int roomId) => rect.Show(Lot, $"outline|{roomId}|{Level}|{Lot.Revision}", () => Outline(roomId, new Color(0.45f, 0.8f, 1f), 0f));

        /// <summary>tint: how much of the colour lies over the floor itself.</summary>
        MeshBuilder Outline(int roomId, Color c, float tint)
        {
            var m = Lot.Model;
            var tiles = m.TilesOf(roomId, Level).ToHashSet();
            var cc = Solid(c);
            var b = new MeshBuilder(Mat.Overlay(tint > 0f ? tint : 0.9f, noDepth: tint <= 0f));
            if (tint > 0f)
            {
                foreach (var (x, z) in tiles)
                    b.Quad(new Vector3(x * Tile, PreviewY, z * Tile), new Vector3((x + 1) * Tile, PreviewY, z * Tile), new Vector3((x + 1) * Tile, PreviewY, (z + 1) * Tile), new Vector3(x * Tile, PreviewY, (z + 1) * Tile), cc, Vector3.Up);
                // (its edge is seen through the walls in front of it)
                b.Use(Mat.Overlay(0.9f, noDepth: true));
            }
            const float band = 0.14f, k = WallT * 0.5f;   // (from the wall's face inward)
            float y = PreviewY + 0.01f;
            int lv = Level;
            // (a tower's round wall has a ring of its own, below)
            bool Side(int nx, int nz, Edge e) => !tiles.Contains((nx, nz)) && !m.ArcCovers(e);
            foreach (var (x, z) in tiles)
            {
                float x0 = x * Tile, z0 = z * Tile;
                // a band along each side of the tile that is the room's edge, running into the corners
                bool n = Side(x, z - 1, new Edge(lv, x, z, false)), s = Side(x, z + 1, new Edge(lv, x, z + 1, false)),
                    w = Side(x - 1, z, new Edge(lv, x, z, true)), e = Side(x + 1, z, new Edge(lv, x + 1, z, true));
                float a0 = w ? k : 0, a1 = e ? Tile - k : Tile, c0 = n ? k : 0, c1 = s ? Tile - k : Tile;
                if (n) b.Box(new Vector3(x0 + (a0 + a1) * 0.5f, y, z0 + k + band * 0.5f), new Vector3(a1 - a0, 0.04f, band), cc);
                if (s) b.Box(new Vector3(x0 + (a0 + a1) * 0.5f, y, z0 + Tile - k - band * 0.5f), new Vector3(a1 - a0, 0.04f, band), cc);
                if (w) b.Box(new Vector3(x0 + k + band * 0.5f, y, z0 + (c0 + c1) * 0.5f), new Vector3(band, 0.04f, c1 - c0), cc);
                if (e) b.Box(new Vector3(x0 + Tile - k - band * 0.5f, y, z0 + (c0 + c1) * 0.5f), new Vector3(band, 0.04f, c1 - c0), cc);
            }
            if (m.RoundOf(roomId) is Round rd && rd.Level == lv)
            {
                float rr = rd.R * Tile - k - band * 0.5f;
                var centre = BuildingMesher.RoundCentre(rd) + Vector3.Up * y;
                foreach (var (p0, p1) in rd.Clip(0f, Mathf.Tau))
                {
                    int segs = Math.Max(1, Mathf.CeilToInt((p1 - p0) * rr / 0.25f));
                    for (int i = 0; i < segs; i++)
                    {
                        float a0 = p0 + (p1 - p0) * i / segs, a1 = p0 + (p1 - p0) * (i + 1) / segs, mid = (a0 + a1) * 0.5f;
                        var outward = BuildingMesher.ADir(mid);
                        using (b.PushXf(new Transform3D(new Basis(new Vector3(Mathf.Cos(mid), 0, Mathf.Sin(mid)), Vector3.Up, -outward), centre + outward * rr)))
                            b.Box(Vector3.Zero, new Vector3(2f * rr * Mathf.Sin((a1 - a0) * 0.5f) + 0.02f, 0.04f, band), cc);
                    }
                }
            }
            return b;
        }

        /// <summary>Lights up a thing where it stands: the one pointed at, or the one chosen.</summary>
        public void Mark(BuildThing t, Color c, bool chosen)
        {
            if (!t.In(Lot.Model)) return;
            (chosen ? chosenMark : hoverMark).Show(Lot, $"{t}|{Lot.Revision}|{c}", () =>
            {
                switch (t.Kind)
                {
                    case ThingKind.Prop: return PropBox(Lot.Model.PropById(t.Uid), c);
                    case ThingKind.Opening:
                    {
                        bool door = Lot.Model.Openings[t.Edge].Kind == "door";
                        return EdgeBox(t.Edge, c, door ? 0f : WindowSill - 0.15f, door ? DoorH + 0.1f : WindowTop - WindowSill + 0.3f, true);
                    }
                    case ThingKind.Slot: return SlotBox(t.Slot, c, DoorH + 0.1f, true);
                    case ThingKind.Fence:
                    {
                        // (it stands on the ground, not on the floor)
                        var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
                        var e = t.Edge;
                        b.Box(e.Vertical ? new Vector3(e.X * Tile, 0.6f, (e.Z + 0.5f) * Tile) : new Vector3((e.X + 0.5f) * Tile, 0.6f, e.Z * Tile),
                            e.Vertical ? new Vector3(0.3f, 1.2f, Tile) : new Vector3(Tile, 1.2f, 0.3f), Solid(c));
                        return b;
                    }
                    default: return Outline(t.Room, c, chosen ? 0.22f : 0.14f);
                }
            });
        }

        /// <summary>A frame on the floor round a piece of furniture and a thin glow as tall as it is.</summary>
        MeshBuilder PropBox(Prop p, Color c)
        {
            var info = PropInfos.Get(p.Id);
            var (w, d) = LotModel.Footprint(info, p.Rot);
            float y = BuildingMesher.PropTransform(Lot.Model, p).Origin.Y + 0.035f, h = Mathf.Clamp(info.Height, 0.12f, 3f);
            float x0 = p.X * Tile + 0.03f, x1 = (p.X + w) * Tile - 0.03f, z0 = p.Z * Tile + 0.03f, z1 = (p.Z + d) * Tile - 0.03f;
            var cc = Solid(c);
            var b = new MeshBuilder(Mat.Overlay(0.9f));
            const float band = 0.09f;
            b.Box(new Vector3((x0 + x1) * 0.5f, y, z0 + band * 0.5f), new Vector3(x1 - x0, 0.04f, band), cc);
            b.Box(new Vector3((x0 + x1) * 0.5f, y, z1 - band * 0.5f), new Vector3(x1 - x0, 0.04f, band), cc);
            b.Box(new Vector3(x0 + band * 0.5f, y, (z0 + z1) * 0.5f), new Vector3(band, 0.04f, z1 - z0 - band * 2f), cc);
            b.Box(new Vector3(x1 - band * 0.5f, y, (z0 + z1) * 0.5f), new Vector3(band, 0.04f, z1 - z0 - band * 2f), cc);
            b.Use(Mat.Overlay(0.2f));
            b.Box(new Vector3((x0 + x1) * 0.5f, y + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 - 0.08f, h, z1 - z0 - 0.08f), cc);
            return b;
        }

        /// <summary>A piece of furniture as it would stand there, green or red.</summary>
        public void ShowGhost(Prop p, bool valid)
        {
            string key = $"{p.Id}|{p.Color}";
            if (ghostKey != key)
            {
                ghostKey = key;
                var b = new MeshBuilder();
                PropMeshes.Build(b, p.Id, p.Color, 1);
                ghost.Mesh = b.ToMesh();
            }
            ghost.MaterialOverride = Mat.Ghost(valid ? new Color(0.75f, 1f, 0.75f, 0.75f) : new Color(1f, 0.55f, 0.5f, 0.6f));
            ghost.GlobalTransform = Lot.GlobalTransform * BuildingMesher.PropTransform(Lot.Model, p);
            ghost.Visible = true;
        }
    }
}
