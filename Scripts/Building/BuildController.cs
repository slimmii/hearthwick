// Build mode on one lot: the orbit camera over the lot, the tools (draw rooms, erase, doors, windows, furniture, remove,
// paint walls / floors, furnish, roof, templates), the pointer picking (tiles on the current floor's plane, wall edges),
// previews (the rectangle being drawn, the highlighted wall, a ghost of the prop), and undo / redo per lot.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public enum BuildTool { Room, Erase, Door, Window, Prop, Remove, PaintWall, PaintFloor, Furnish, Roof, Templates }

    public sealed partial class BuildController : Node3D
    {
        public LotNode Lot { get; private set; }
        public BuildTool Tool { get; private set; } = BuildTool.Room;
        public int Level { get; private set; }
        public string RoomType = "living";
        public string PropId = "table";
        public int PropRot;
        public int PropColor = -1;
        public string WallStyle = "timber";
        public int WallColor;
        public int InteriorColor = -1;
        public string FloorStyle = "boards";
        public int FloorColor = 10;
        public int OpeningColor = -1;

        BuildPanel panel;
        MeshInstance3D rectPreview, edgePreview, ghost;
        string ghostId; int ghostRot = -1;
        (int X, int Z)? dragStart;
        (int X, int Z) hoverTile;
        Edge? hoverEdge;
        bool hoverValid;
        readonly Dictionary<string, (List<JsonObject> Undo, List<JsonObject> Redo)> history = new();

        public override void _Ready()
        {
            panel = new BuildPanel(this) { Name = "BuildPanel", Visible = false };
            UiRoot.Instance?.AddScreen(panel);
            rectPreview = new MeshInstance3D { Name = "RectPreview", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            edgePreview = new MeshInstance3D { Name = "EdgePreview", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            ghost = new MeshInstance3D { Name = "Ghost", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(rectPreview); AddChild(edgePreview); AddChild(ghost);
        }

        public override void _EnterTree()
        {
            if (panel != null && panel.GetParent() == null) UiRoot.Instance?.AddScreen(panel);
        }

        // ---- entering / leaving

        public void Enter(LotNode lot)
        {
            var w = GameWorld.Current;
            if (Lot != null) Exit(save: false);
            Lot = lot;
            lot.Editing = true;
            Level = 0;
            lot.ViewLevel = Math.Max(0, lot.Model.TopLevel);
            Level = 0;
            lot.ViewLevel = 0;
            lot.ShowRoof = false;
            lot.Cutaway = false;
            lot.SetGridLevel(0);
            lot.ApplyView();
            w.SetMode(GameMode.Build);
            var cam = w.Cam;
            cam.OrbitCenter = lot.CenterWorld + Vector3.Up * Foundation;
            cam.OrbitPan = Vector2.Zero;
            float ex = lot.Site.Width * Tile, ez = lot.Site.Depth * Tile;
            cam.OrbitPanLimit = new Vector2(Math.Max(ex, ez) * 0.6f, Math.Max(ex, ez) * 0.6f);
            var f = World.WorldLayout.FrontDir(lot.Site.Turns);
            cam.Yaw = Mathf.Atan2(f.X, f.Z) + 0.35f;
            cam.Pitch = 0.9f;
            cam.Distance = Math.Max(ex, ez) * 1.2f;
            cam.MinDistance = 6f; cam.MaxDistance = 70f;
            cam.Snap();
            panel.Open();
            SetTool(lot.Model.IsEmpty ? BuildTool.Templates : BuildTool.Room);
            GameWorld.Current.Toast(lot.Model.IsEmpty ? $"Building on {lot.Site.Name}: pick a ready-made house or draw your own rooms" : $"Building on {lot.Site.Name}");
        }

        public void Exit(bool save = true)
        {
            if (Lot == null) return;
            var w = GameWorld.Current;
            Lot.Editing = false;
            Lot.ShowRoof = true;
            Lot.Cutaway = false;
            Lot.ViewLevel = LotModel.MaxLevels - 1;
            Lot.ApplyView();
            Lot = null;
            panel.Visible = false;
            HidePreviews();
            w.Cam.MinDistance = 2.2f; w.Cam.MaxDistance = 16f;
            w.Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
            w.SetMode(GameMode.Play);
            if (save) SaveSystem.Save(w);
        }

        public void SetTool(BuildTool t)
        {
            Tool = t;
            dragStart = null;
            HidePreviews();
            panel.ShowOptions();
        }

        public void SetLevel(int level)
        {
            if (Lot == null) return;
            int max = Math.Min(LotModel.MaxLevels - 1, Lot.Model.TopLevel + 1);
            Level = Math.Clamp(level, 0, Math.Max(0, max));
            Lot.ViewLevel = Level;
            Lot.SetGridLevel(Level);
            Lot.ApplyView();
            GameWorld.Current.Cam.OrbitCenter = Lot.CenterWorld + Vector3.Up * (Level == 0 ? Foundation : FloorY(Level));
            panel.Refresh();
        }

        // ---- undo

        (List<JsonObject> Undo, List<JsonObject> Redo) Hist(LotNode lot)
        {
            if (!history.TryGetValue(lot.Site.Id, out var h)) history[lot.Site.Id] = h = (new List<JsonObject>(), new List<JsonObject>());
            return h;
        }

        public void PushUndo(LotNode lot, JsonObject before)
        {
            var h = Hist(lot);
            h.Undo.Add(before);
            if (h.Undo.Count > 60) h.Undo.RemoveAt(0);
            h.Redo.Clear();
        }

        public bool Undo(LotNode lot)
        {
            var h = Hist(lot);
            if (h.Undo.Count == 0) return false;
            h.Redo.Add(lot.Model.ToJson());
            lot.Model = LotModel.FromJson(h.Undo[^1]);
            h.Undo.RemoveAt(h.Undo.Count - 1);
            lot.Rebuild();
            panel.Refresh();
            return true;
        }

        public bool Redo(LotNode lot)
        {
            var h = Hist(lot);
            if (h.Redo.Count == 0) return false;
            h.Undo.Add(lot.Model.ToJson());
            lot.Model = LotModel.FromJson(h.Redo[^1]);
            h.Redo.RemoveAt(h.Redo.Count - 1);
            lot.Rebuild();
            panel.Refresh();
            return true;
        }

        /// <summary>Drops a lot's undo history (the lot is gone; a later one may reuse its id).</summary>
        public void Forget(string lotId) => history.Remove(lotId);

        public bool CanUndo => Lot != null && Hist(Lot).Undo.Count > 0;
        public bool CanRedo => Lot != null && Hist(Lot).Redo.Count > 0;

        /// <summary>Runs an edit on the current lot with an undo step; returns false (and changes nothing) when op says so.</summary>
        public bool Apply(Func<LotModel, bool> op, string failMessage = null)
        {
            if (Lot == null) return false;
            var before = Lot.Model.ToJson();
            bool ok;
            try { ok = op(Lot.Model); }
            catch (Exception e) { GD.PrintErr($"[build] {e}"); ok = false; }
            if (!ok)
            {
                Lot.Model = LotModel.FromJson(before);
                if (failMessage != null) GameWorld.Current.Toast(failMessage);
                return false;
            }
            PushUndo(Lot, before);
            Lot.Rebuild();
            Events.Emit(Events.LotChanged, Lot);
            panel.Refresh();
            return true;
        }

        // ---- picking

        /// <summary>The pointer on the current floor's plane, in lot-local metres (null when the ray misses).</summary>
        Vector3? PointerLocal()
        {
            var cam = GameWorld.Current.Cam;
            var (o, d) = cam.Ray(GameInput.Pointer);
            var lo = Lot.WorldToLocal(o);
            var ld = Lot.GlobalTransform.Basis.Inverse() * d;
            float y = Level == 0 ? Foundation : FloorY(Level);
            if (Mathf.Abs(ld.Y) < 1e-4f) return null;
            float t = (y - lo.Y) / ld.Y;
            if (t < 0) return null;
            return lo + ld * t;
        }

        static Edge? NearestEdge(Vector3 local, int level, float maxDist = 0.4f)
        {
            float fx = local.X / Tile, fz = local.Z / Tile;
            float dv = Mathf.Abs(fx - Mathf.Round(fx)), dh = Mathf.Abs(fz - Mathf.Round(fz));
            if (Mathf.Min(dv, dh) > maxDist) return null;
            if (dv < dh) return new Edge(level, (int)Mathf.Round(fx), (int)Mathf.Floor(fz), true);
            return new Edge(level, (int)Mathf.Floor(fx), (int)Mathf.Round(fz), false);
        }

        public override void _Process(double delta)
        {
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build) return;
            if (GetTree().Paused) return;
            var lp = PointerLocal();
            bool overUi = panel.PointerOverUi();
            if (lp == null || overUi) { HidePreviews(); return; }
            var p = lp.Value;
            hoverTile = ((int)Mathf.Floor(p.X / Tile), (int)Mathf.Floor(p.Z / Tile));
            var m = Lot.Model;
            switch (Tool)
            {
                case BuildTool.Room:
                case BuildTool.Erase:
                {
                    var a = dragStart ?? hoverTile;
                    var r = Rect.FromCorners(a.X, a.Z, hoverTile.X, hoverTile.Z);
                    r = Clip(r);
                    ShowRect(r, Tool == BuildTool.Erase ? new Color(1f, 0.45f, 0.4f, 0.45f) : new Color(0.55f, 0.95f, 0.5f, 0.45f));
                    edgePreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Door:
                case BuildTool.Window:
                {
                    hoverEdge = NearestEdge(p, Level);
                    hoverValid = hoverEdge is Edge e && m.CanOpen(e, Tool == BuildTool.Door ? "door" : "window");
                    ShowEdge(hoverEdge, hoverValid ? new Color(0.5f, 1f, 0.5f, 0.7f) : new Color(1f, 0.5f, 0.45f, 0.6f));
                    rectPreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Remove:
                {
                    hoverEdge = NearestEdge(p, Level, 0.25f);
                    var prop = m.PropAt(Level, hoverTile.X, hoverTile.Z);
                    if (hoverEdge is Edge e && m.Openings.ContainsKey(e)) { ShowEdge(e, new Color(1f, 0.45f, 0.4f, 0.8f)); rectPreview.Visible = false; }
                    else if (prop != null)
                    {
                        var info = PropInfos.Get(prop.Id);
                        var (w, d) = LotModel.Footprint(info, prop.Rot);
                        ShowRect(new Rect(prop.X, prop.Z, w, d), new Color(1f, 0.45f, 0.4f, 0.5f));
                        edgePreview.Visible = false;
                    }
                    else { rectPreview.Visible = false; edgePreview.Visible = false; }
                    ghost.Visible = false;
                    break;
                }
                case BuildTool.Prop:
                {
                    var info = PropInfos.Get(PropId);
                    if (info == null) break;
                    var (w, d) = LotModel.Footprint(info, PropRot);
                    int x0 = hoverTile.X - (w - 1) / 2, z0 = hoverTile.Z - (d - 1) / 2;
                    var pr = new Prop { Uid = -5, Id = PropId, Level = Level, X = x0, Z = z0, Rot = PropRot };
                    hoverValid = m.PropFits(pr);
                    ShowGhost(pr, hoverValid);
                    ShowRect(new Rect(x0, z0, w, d), hoverValid ? new Color(0.55f, 0.95f, 0.5f, 0.3f) : new Color(1f, 0.45f, 0.4f, 0.4f));
                    edgePreview.Visible = false;
                    break;
                }
                case BuildTool.PaintWall:
                case BuildTool.PaintFloor:
                case BuildTool.Furnish:
                {
                    int id = m.RoomAt(Level, hoverTile.X, hoverTile.Z);
                    if (id != 0 && m.Bounds(id) is Rect rb) ShowRoomTiles(id, new Color(0.6f, 0.85f, 1f, 0.4f));
                    else rectPreview.Visible = false;
                    edgePreview.Visible = false; ghost.Visible = false;
                    break;
                }
                default:
                    HidePreviews();
                    break;
            }
        }

        Rect Clip(Rect r)
        {
            int x0 = Math.Max(0, r.X), z0 = Math.Max(0, r.Z), x1 = Math.Min(Lot.Model.W - 1, r.X + r.W - 1), z1 = Math.Min(Lot.Model.D - 1, r.Z + r.D - 1);
            return x1 < x0 || z1 < z0 ? new Rect(0, 0, 0, 0) : new Rect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build) return;
            if (e.IsActionPressed(GameInput.Cancel) && !e.IsEcho())
            {
                if (dragStart != null) { dragStart = null; GetViewport().SetInputAsHandled(); return; }
                Exit();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (e.IsActionPressed(GameInput.Undo)) { Undo(Lot); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(GameInput.Redo)) { Redo(Lot); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(GameInput.Rotate) && !e.IsEcho()) { PropRot = (PropRot + 1) % 4; ghostRot = -1; return; }
            if (e.IsActionPressed(GameInput.LevelUp) && !e.IsEcho()) { SetLevel(Level + 1); return; }
            if (e.IsActionPressed(GameInput.LevelDown) && !e.IsEcho()) { SetLevel(Level - 1); return; }
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (panel.PointerOverUi()) return;
                var lp = PointerLocal();
                if (lp == null) return;
                var p = lp.Value;
                var tile = ((int)Mathf.Floor(p.X / Tile), (int)Mathf.Floor(p.Z / Tile));
                if (mb.Pressed) OnPress(p, tile);
                else OnRelease(p, tile);
                GetViewport().SetInputAsHandled();
            }
        }

        void OnPress(Vector3 p, (int X, int Z) tile)
        {
            var m = Lot.Model;
            switch (Tool)
            {
                case BuildTool.Room:
                case BuildTool.Erase:
                    dragStart = tile;
                    break;
                case BuildTool.Door:
                case BuildTool.Window:
                {
                    var e = NearestEdge(p, Level);
                    if (e == null) return;
                    string kind = Tool == BuildTool.Door ? "door" : "window";
                    Apply(mm => mm.SetOpening(e.Value, kind, null, OpeningColor), kind == "window" ? "Windows go in outside walls" : "Doors go in walls");
                    break;
                }
                case BuildTool.Remove:
                {
                    var e = NearestEdge(p, Level, 0.25f);
                    if (e is Edge ed && m.Openings.ContainsKey(ed)) { Apply(mm => mm.RemoveOpening(ed)); break; }
                    var prop = m.PropAt(Level, tile.X, tile.Z);
                    if (prop != null) Apply(mm => mm.RemoveProp(prop.Uid));
                    break;
                }
                case BuildTool.Prop:
                {
                    var info = PropInfos.Get(PropId);
                    if (info == null) return;
                    var (w, d) = LotModel.Footprint(info, PropRot);
                    int x0 = tile.X - (w - 1) / 2, z0 = tile.Z - (d - 1) / 2;
                    Apply(mm => mm.AddProp(PropId, Level, x0, z0, PropRot, PropColor) != null, info.Place == PropPlace.Outdoor ? "That goes outside, on open ground" : "It doesn't fit there");
                    break;
                }
                case BuildTool.PaintWall:
                {
                    int id = m.RoomAt(Level, tile.X, tile.Z);
                    if (id == 0) return;
                    Apply(mm =>
                    {
                        var r = mm.Rooms[id];
                        r.WallStyle = WallStyle; r.WallColor = WallColor;
                        if (InteriorColor >= 0) r.InteriorColor = InteriorColor;
                        return true;
                    });
                    break;
                }
                case BuildTool.PaintFloor:
                {
                    int id = m.RoomAt(Level, tile.X, tile.Z);
                    if (id == 0) return;
                    Apply(mm => { var r = mm.Rooms[id]; r.FloorStyle = FloorStyle; r.FloorColor = FloorColor; return true; });
                    break;
                }
                case BuildTool.Furnish:
                {
                    int id = m.RoomAt(Level, tile.X, tile.Z);
                    if (id == 0) return;
                    Apply(mm => { Furnisher.Furnish(mm, id, System.Environment.TickCount); return true; });
                    break;
                }
            }
        }

        void OnRelease(Vector3 p, (int X, int Z) tile)
        {
            if (dragStart == null) return;
            var r = Clip(Rect.FromCorners(dragStart.Value.X, dragStart.Value.Z, tile.X, tile.Z));
            dragStart = null;
            if (r.Area == 0) return;
            if (Tool == BuildTool.Room)
            {
                string type = RoomType;
                int lvl = Level;
                bool ok = Apply(mm => mm.AddRoom(lvl, r, type) != 0, Level > 0 ? "Upper floors need a room below them" : null);
                if (ok)
                {
                    var rt = RoomTypes.GetOrDefault(type);
                    GameWorld.Current.Toast($"New {rt.Name}! Use Furnish to fill it, or place furniture yourself.");
                }
            }
            else
            {
                int lvl = Level;
                Apply(mm => { mm.EraseTiles(lvl, r); return true; });
            }
        }

        // ---- previews

        void HidePreviews()
        {
            if (rectPreview != null) rectPreview.Visible = false;
            if (edgePreview != null) edgePreview.Visible = false;
            if (ghost != null) ghost.Visible = false;
        }

        float PreviewY => (Level == 0 ? Foundation : FloorY(Level)) + 0.03f;

        void ShowRect(Rect r, Color c)
        {
            if (r.Area == 0) { rectPreview.Visible = false; return; }
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: false));
            var cc = new Color(c.R, c.G, c.B);
            b.Box(new Vector3((r.X + r.W * 0.5f) * Tile, PreviewY, (r.Z + r.D * 0.5f) * Tile), new Vector3(r.W * Tile - 0.06f, 0.04f, r.D * Tile - 0.06f), cc);
            rectPreview.Mesh = b.ToMesh();
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        void ShowRoomTiles(int roomId, Color c)
        {
            var b = new MeshBuilder(Mat.Overlay(c.A));
            var cc = new Color(c.R, c.G, c.B);
            foreach (var (x, z) in Lot.Model.TilesOf(roomId, Level))
                b.Box(new Vector3((x + 0.5f) * Tile, PreviewY, (z + 0.5f) * Tile), new Vector3(Tile - 0.04f, 0.04f, Tile - 0.04f), cc);
            rectPreview.Mesh = b.ToMesh();
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        void ShowEdge(Edge? e, Color c)
        {
            if (e == null) { edgePreview.Visible = false; return; }
            var ed = e.Value;
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
            var cc = new Color(c.R, c.G, c.B);
            float y = PreviewY;
            var center = ed.Vertical ? new Vector3(ed.X * Tile, y + 1.2f, (ed.Z + 0.5f) * Tile) : new Vector3((ed.X + 0.5f) * Tile, y + 1.2f, ed.Z * Tile);
            var size = ed.Vertical ? new Vector3(0.34f, 2.4f, Tile) : new Vector3(Tile, 2.4f, 0.34f);
            b.Box(center, size, cc);
            edgePreview.Mesh = b.ToMesh();
            edgePreview.GlobalTransform = Lot.GlobalTransform;
            edgePreview.Visible = true;
        }

        void ShowGhost(Prop p, bool valid)
        {
            if (ghostId != p.Id || ghostRot != p.Rot)
            {
                var b = new MeshBuilder();
                PropMeshes.Build(b, p.Id, PropColor, 1);
                ghost.Mesh = b.ToMesh();
                ghostId = p.Id; ghostRot = p.Rot;
            }
            ghost.MaterialOverride = Mat.Ghost(valid ? new Color(0.75f, 1f, 0.75f, 0.75f) : new Color(1f, 0.55f, 0.5f, 0.6f));
            var xf = BuildingMesher.PropTransform(Lot.Model, p);
            ghost.GlobalTransform = Lot.GlobalTransform * xf;
            ghost.Visible = true;
        }
    }
}
