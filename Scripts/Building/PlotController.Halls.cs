// Plot mode in the dwarves' halls: rock to carve in place of land to level. One street at a time is laid open (all that is over it
// on its side of the hall taken away, the rock cut level: Dwarves/HallsFeature.Homes.cs), and a home is dragged out along its
// face, always from the street in; its front is on the street, so there is nothing to turn. Everything else (the name, the
// claim, choosing one's own, giving it back) is as on open ground (PlotController.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.World;
using HP = Hearthwick.Dwarves.Model.HallsPlan;

namespace Hearthwick.Building
{
    public sealed partial class PlotController
    {
        HallsFeature Halls => W?.Feature<HallsFeature>();

        /// <summary>The street one marks along: the side of the hall, the terrace (null: on open ground).</summary>
        public (int Side, int Terrace)? Street { get; private set; }
        public bool Rock => Street != null;

        /// <summary>Where the rock is cut, over the street.</summary>
        static float Cap => BuildingDims.FloorY(1);
        (int Along, int Deep) from, to;

        /// <summary>A point of the street's face: metres along the hall, into the rock, over the street.</summary>
        Vector3 On(float z, float deep, float up) => Halls.At(Street.Value.Side * (HP.Face(Street.Value.Terrace) + deep), HP.Street(Street.Value.Terrace) + up, z);

        /// <summary>The middle of a tile on the rock's cut top (deep below 0: of the face under it), for the MCP's pointer.</summary>
        internal Vector3 RockPoint(float along, float deep) => On(HP.BayZ + (along + 0.5f) * T, deep < 0f ? 0f : (deep + 0.5f) * T, deep < 0f ? 1.5f : Cap);

        /// <summary>Opens on the street the player stands on (false: they are not in the halls).</summary>
        bool EnterRock()
        {
            if (Halls is not { PlayerIn: true, Solid: true } h) { Street = null; return false; }
            var p = W.Player.GlobalPosition;
            var (x, z) = h.Plan.Local(p.X, p.Z);
            int t = Mathf.Clamp(Mathf.RoundToInt((p.Y - h.Plan.Floor) / HP.Rise), 0, HP.Terraces - 1);
            if (Mathf.Abs(x) < HP.Face(0) - 4f && t > 0) t = 0;
            GoTo(x < 0f ? -1 : 1, t, z);
            return true;
        }

        /// <summary>Lays another street open.</summary>
        public void GoTo(int side, int terrace, float? at = null)
        {
            Street = (side, terrace);
            Halls.Lay(Street);
            ResetSelection();
            var cam = W.Cam;
            float z = Mathf.Clamp(at ?? Halls.Plan.Local(cam.OrbitCenter.X + cam.OrbitPan.X, cam.OrbitCenter.Z + cam.OrbitPan.Y).Z, HP.BayZ + 17f, HP.BaysEnd - 15f);
            cam.OrbitCenter = On(z, 3f, 3f);
            cam.OrbitPan = Vector2.Zero;
            cam.OrbitPanLimit = new Vector2(70f, 70f);
            var off = On(z, 0f, 0f) - On(z, 1f, 0f);
            cam.Yaw = Mathf.Atan2(off.X, off.Z) + 0.22f * side;
            cam.Pitch = 0.85f;
            cam.Distance = 27f;
            cam.MinDistance = 10f; cam.MaxDistance = 60f;
            cam.Snap();
            ShowMine();
            panel.Refresh();
        }

        void ExitRock()
        {
            if (Street == null) return;
            Street = null;
            Halls?.Lay(null);
        }

        /// <summary>The tile of rock the pointer is on: along the face, how deep in, and whether it is the face itself that is pointed at.
        /// near: also from beside the rock (a drag that leaves it).</summary>
        (int Along, int Deep, bool Face)? PointerRock(bool near)
        {
            var (side, terrace) = Street.Value;
            var (o, d) = W.Cam.Ray(GameInput.Pointer);
            var inv = Halls.City.AffineInverse();
            o = inv * o; d = inv.Basis * d;
            float face = HP.Face(terrace), street = HP.Street(terrace), top = street + Cap;
            float ahead = float.MaxValue;
            (int, int, bool)? best = null;
            (int, int, bool) Tile(Vector3 p, bool f) => (Mathf.Clamp(Mathf.FloorToInt((p.Z - HP.BayZ) / T), 0, HP.BaysLong * HP.BayTiles - 1), Mathf.Clamp(Mathf.FloorToInt((side * p.X - face) / T), 0, HP.Deep - 1), f);
            if (d.Y < -0.01f)
            {
                float t = (top - o.Y) / d.Y;
                var p = o + d * t;
                float into = side * p.X - face;
                if (t > 0f && (near || into >= 0f && into < HP.Deep * T + 1f && p.Z > HP.BayZ - 1f && p.Z < HP.BaysEnd + 1f)) { ahead = t; best = Tile(p, into < 0f); }
            }
            if (d.X * side > 0.01f)
            {
                float t = (side * face - o.X) / d.X;
                var p = o + d * t;
                if (t > 0f && t < ahead && p.Y > street - 0.3f && p.Y < top && p.Z > HP.BayZ - 1f && p.Z < HP.BaysEnd + 1f) best = Tile(p, true);
            }
            return best;
        }

        LotSite OwnRockAt((int Along, int Deep, bool Face) at)
        {
            foreach (var s in plots.Sites)
                if (s.Halls && Halls.Plan.Find(s, out int side, out int terrace, out int along) && (side, terrace) == Street && at.Along >= along && at.Along < along + s.Width && at.Deep < s.Depth) return s;
            return null;
        }

        void RockProcess()
        {
            var at = panel.PointerOverUi() ? null : PointerRock(Dragging);
            if (at is not { } p) { cursor.Visible = false; Over = null; hover = (int.MinValue, 0); return; }
            if (Dragging) SetRock((p.Along, p.Deep), p.Face);
            if (hover != (p.Along, p.Deep)) { hover = (p.Along, p.Deep); Over = OwnRockAt(p); RockCursor(); }
            if (Candidate != null || Selected != null) cursor.Visible = false;
        }

        void RockMouse(InputEventMouseButton mb)
        {
            if (panel.PointerOverUi() && mb.Pressed) return;
            if (mb.Pressed)
            {
                if (PointerRock(false) is not { } p) return;
                ResetSelection();
                dragStart = from = (p.Along, p.Deep);
                SetRock((p.Along, p.Deep), p.Face);
                return;
            }
            if (dragStart == null) return;
            dragStart = null;
            if (from.Along == to.Along)
            {
                Candidate = null; reason = null;
                HidePreview();
                Selected = PointerRock(false) is { } q ? OwnRockAt(q) : null;
                if (Selected != null) ShowSelected(Selected);
            }
            panel.Refresh();
        }

        /// <summary>What is dragged out: along the face from where it began to here, as deep as the pointer goes in (along the face itself:
        /// as deep as it can be).</summary>
        void SetRock((int Along, int Deep) at, bool face)
        {
            int deep = Math.Max(from.Deep, at.Deep) + 1;
            if (deep < 2) deep = HP.Deep;
            to = at;
            int a = Math.Min(from.Along, at.Along), n = Math.Abs(at.Along - from.Along) + 1;
            var (side, terrace) = Street.Value;
            var s = Halls.Plan.Site(side, terrace, a, n, deep);
            if (Candidate != null && Candidate.Center.X == s.Center.X && Candidate.Center.Z == s.Center.Z && Candidate.Width == s.Width && Candidate.Depth == s.Depth) return;
            Candidate = s;
            s.Name = "";
            reason = Halls.Plan.Problem(s, Halls.Rooms.Select(l => l.Site));
            RockPreview();
            panel.Refresh();
        }

        // ---- previews

        static readonly Color Carve = Palette.Hex("#7ff0e4"), CarveEdge = Palette.Hex("#e9fffb"), Taken = Palette.Hex("#e0b25a");

        /// <summary>Tiles of rock marked: on the cut over them and on the face before them.</summary>
        void Tiles(MeshBuilder b, int along, int n, int deep, Color c, float up = 0.3f)
        {
            const float g = 0.05f;
            for (int i = along; i < along + n; i++)
            {
                float a = HP.BayZ + i * T + g, z = a + T - 2f * g;
                for (int k = 0; k < deep; k++) b.Quad(On(a, k * T + g, Cap + up), On(z, k * T + g, Cap + up), On(z, (k + 1) * T - g, Cap + up), On(a, (k + 1) * T - g, Cap + up), c, Vector3.Up);
                for (int k = 0; k < 2; k++) b.Quad(On(a, -0.95f, k * T + 0.1f), On(z, -0.95f, k * T + 0.1f), On(z, -0.95f, (k + 1) * T), On(a, -0.95f, (k + 1) * T), c, Vector3.Up);
            }
        }

        void Bar(MeshBuilder b, Vector3 p, Vector3 q, float w, Color c) => b.Beam(p, q, w, w, c);

        void Frame(MeshBuilder b, int along, int n, int deep, float w, Color c, Color front)
        {
            float a = HP.BayZ + along * T, z = a + n * T, d = deep * T, y = Cap + 0.32f;
            Bar(b, On(a, d, y), On(z, d, y), w, c); Bar(b, On(a, -0.9f, y), On(a, d, y), w, c); Bar(b, On(z, -0.9f, y), On(z, d, y), w, c); Bar(b, On(a, -0.9f, y), On(z, -0.9f, y), w, c);
            Bar(b, On(a, -0.98f, 0.1f), On(a, -0.98f, y), w, front); Bar(b, On(z, -0.98f, 0.1f), On(z, -0.98f, y), w, front); Bar(b, On(a, -0.98f, 0.1f), On(z, -0.98f, 0.1f), w * 1.6f, front);
        }

        void RockPreview()
        {
            if (Candidate == null || !Halls.Plan.Find(Candidate, out _, out _, out int along)) { HidePreview(); return; }
            bool ok = Problem == null;
            var b = new MeshBuilder(Overlay(ok ? 0.42f : 0.5f));
            Tiles(b, along, Candidate.Width, Candidate.Depth, ok ? Carve : Bad);
            var line = b.Use(Overlay(0.92f, noDepth: true));
            Frame(line, along, Candidate.Width, Candidate.Depth, 0.09f, ok ? CarveEdge : BadEdge, ok ? FrontC : BadEdge);
            area.Mesh = b.ToMesh();
            area.Visible = true;
            ghost.Visible = false;
            info.Position = On(HP.BayZ + (along + Candidate.Width * 0.5f) * T, Candidate.Depth * T * 0.5f, Cap + 1.9f);
            info.Text = ok ? $"{Candidate.Width} × {Candidate.Depth}" : ProblemShown;
            info.Modulate = ok ? new Color(0.88f, 1f, 0.98f) : new Color(1f, 0.82f, 0.76f);
            info.Visible = true;
        }

        void RockCursor()
        {
            if (Candidate != null || Selected != null) { cursor.Visible = false; return; }
            var b = new MeshBuilder(Overlay(0.5f));
            Tiles(b, hover.Item1, 1, Math.Max(1, hover.Item2 + 1), CarveEdge, 0.33f);
            cursor.Mesh = b.ToMesh();
            cursor.Visible = true;
        }

        /// <summary>What is carved along this street already: one's own in blue, the others' and the dwarves' in the colour of brass; and,
        /// thinly, the rock that is free.</summary>
        void ShowMineRock()
        {
            var b = new MeshBuilder(Overlay(0.2f));
            var line = new MeshBuilder(Overlay(0.75f, noDepth: true));
            foreach (var l in Halls.Rooms)
                if (Halls.Plan.Find(l.Site, out int s, out int t, out int along) && (s, t) == Street)
                {
                    var c = plots.Sites.Contains(l.Site) ? Mine : Taken;
                    b.Use(Overlay(0.2f)); Tiles(b, along, l.Site.Width, l.Site.Depth, c, 0.26f);
                    b.Use(Overlay(0.7f, noDepth: true)); Frame(b, along, l.Site.Width, l.Site.Depth, 0.06f, c, c);
                }
            mine.Visible = !b.IsEmpty;
            if (!b.IsEmpty) mine.Mesh = b.ToMesh();
        }

        void ShowSelectedRock(LotSite s)
        {
            if (!Halls.Plan.Find(s, out int side, out int terrace, out int along)) return;
            if ((side, terrace) != Street) { GoTo(side, terrace, HP.BayZ + (along + s.Width * 0.5f) * T); Selected = s; }
            var b = new MeshBuilder(Overlay(0.92f, noDepth: true));
            Frame(b, along, s.Width, s.Depth, 0.13f, Mine, Mine);
            area.Mesh = b.ToMesh();
            area.Visible = true;
            info.Position = On(HP.BayZ + (along + s.Width * 0.5f) * T, s.Depth * T * 0.5f, Cap + 1.9f);
            info.Text = s.Name;
            info.Modulate = new Color(0.9f, 0.96f, 1f);
            info.Visible = true;
        }
    }
}
