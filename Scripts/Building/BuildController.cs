// Build mode on one lot: the orbit camera over the lot, the tools (draw rooms, erase, doors, windows, furniture, remove,
// paint outside walls / inside walls / floors, furnish, roof, templates), the pointer picking (tiles on the current floor's
// plane, wall edges), previews (the rectangle being drawn, the highlighted wall, a ghost of the prop, the room pointed at
// with the paint it would get: LotNode.ShowLook), and undo / redo per lot.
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
    // (PaintWall is the outside walls, PaintInterior the inside ones; new tools go at the end)
    public enum BuildTool { Room, Erase, Door, Window, Prop, Remove, PaintWall, PaintFloor, Furnish, Roof, Templates, Fence, Gate, Residents, Ladder, PaintInterior }

    public sealed partial class BuildController : Node3D
    {
        public LotNode Lot { get; private set; }
        public BuildTool Tool { get; private set; } = BuildTool.Room;
        public int Level { get; private set; }
        public string RoomType = "living";
        /// <summary>Draw round rooms (towers) with the Room tool: the drag gives the square the circle fills.</summary>
        public bool RoundRoom;
        public string PropId = "table";
        /// <summary>What a click places: the Ladders tool always a ladder, the Furniture tool the prop picked.</summary>
        string PlaceId => Tool == BuildTool.Ladder ? "ladder" : PropId;
        public int PropRot;
        public int PropColor = -1;
        public string WallStyle = "timber";
        public int WallColor;
        public string InteriorStyle = Styles.PlainInside;
        /// <summary>The inside walls' colour; -1: the one the room's type comes with.</summary>
        public int InteriorColor = -1;
        public string FloorStyle = "boards";
        public int FloorColor = 10;
        public int OpeningColor = -1;
        public int FenceColor = -1;
        public string FenceStyle = "fence";

        BuildPanel panel;
        MeshInstance3D rectPreview, edgePreview, ghost;
        string ghostId; int ghostRot = -1;
        (int X, int Z)? dragStart;
        (int X, int Z) hoverTile;
        Edge? hoverEdge, pressEdge;
        ArcSlot? hoverSlot;
        Vector3 pressLocal;
        bool hoverValid;
        /// <summary>The room last pointed at with a paint tool, and what is tried on it now (null: nothing).</summary>
        int lookRoom, lookShown;
        string lookKey, waitKey;
        ulong waitSince;
        /// <summary>How long the pointer rests on a room before it is tried on (sweeping over a house builds nothing).</summary>
        const ulong TryOnDelayMs = 80;
        (int Room, int Level, int Revision)? outlined;
        readonly Dictionary<string, (List<JsonObject> Undo, List<JsonObject> Redo)> history = new();

        public override void _Ready()
        {
            panel = new BuildPanel(this) { Name = "BuildPanel", Visible = false };
            UiRoot.Instance?.AddScreen(panel);
            rectPreview = new MeshInstance3D { Name = "RectPreview", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            edgePreview = new MeshInstance3D { Name = "EdgePreview", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            ghost = new MeshInstance3D { Name = "Ghost", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            // (drawn after the lot's own see-through grid and floor tiles, which lie at the same height)
            rectPreview.SortingOffset = 2f; edgePreview.SortingOffset = 2f;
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
            GameWorld.Current.Toast(lot.Model.IsEmpty ? Loc.F("Building on {0}: pick a ready-made house or draw your own rooms", lot.Site.Name) : Loc.F("Building on {0}", lot.Site.Name));
        }

        public void Exit(bool save = true)
        {
            if (Lot == null) return;
            var w = GameWorld.Current;
            if (Dressing) UiRoot.Instance.Creator.Close();
            EndLook();
            Lot.Editing = false;
            Lot.ShowRoof = true;
            Lot.Cutaway = false;
            Lot.ViewLevel = LotModel.MaxLevels - 1;
            Lot.ApplyView();
            Lot = null;
            panel.Visible = false;
            HidePreviews();
            if (wellPreview != null) wellPreview.Visible = false;
            w.Cam.MinDistance = 2.2f; w.Cam.MaxDistance = 16f;
            w.Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
            w.SetMode(GameMode.Play);
            if (save) SaveSystem.Save(w);
        }

        // ---- dressing a resident

        /// <summary>Opens the character creator on one of the lot's residents (build mode's Residents tool): their name and
        /// look, in a dressing room of their own. Done makes it one build step (undo brings the old look back).</summary>
        public void Dress(long uid)
        {
            var creator = UiRoot.Instance?.Creator;
            if (Lot == null || creator == null || Lot.Model.ResidentById(uid) is not Resident r) return;
            var lot = Lot;
            var w = GameWorld.Current;
            var start = Villagers.ResidentsFeature.LookOf(lot.Site.Id, r);
            // the build panel steps aside and the camera holds still until they are dressed
            panel.Visible = false;
            HidePreviews();
            EndLook();
            dragStart = null;
            w.Cam.Mode = CamMode.Fixed;
            void Back()
            {
                if (Lot != lot || w.Mode != GameMode.Build) return;
                w.Cam.Mode = CamMode.Orbit;
                panel.Visible = true;
                panel.ShowOptions();
            }
            creator.OpenFor(start, Loc.F("Dress up {0}", r.Name), look =>
            {
                bool same = look.ToJson().ToJsonString() == start.ToJson().ToJsonString();
                if (Lot == lot && w.Mode == GameMode.Build && !same)
                {
                    string name = look.Name;
                    var json = look.ToJson();
                    // (another player may have moved them out meanwhile)
                    if (Apply(mm => mm.ResidentById(uid) != null && (mm.SetResidentLook(uid, json) | mm.RenameResident(uid, name))))
                        w.Toast(Loc.F("{0} likes the new look!", name));
                }
                Back();
            }, Back);
        }

        /// <summary>The character creator is open on a resident: build mode keeps its hands off.</summary>
        bool Dressing => UiRoot.Instance?.Creator.DressingOther == true;

        public void SetTool(BuildTool t)
        {
            // fences stand on the ground
            if (t is BuildTool.Fence or BuildTool.Gate && Level != 0) SetLevel(0);
            Tool = t;
            dragStart = null;
            HidePreviews();
            EndLook();
            panel.ShowOptions();
        }

        public void SetLevel(int level)
        {
            if (Lot == null) return;
            int max = Math.Min(LotModel.MaxLevels - 1, Lot.Model.TopLevel + 1);
            Level = Math.Clamp(level, 0, Math.Max(0, max));
            EndLook();
            if (Level != 0 && Tool is BuildTool.Fence or BuildTool.Gate) { Tool = BuildTool.Room; panel.ShowOptions(); }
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
            Events.Emit(Events.LotChanged, lot);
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
            Events.Emit(Events.LotChanged, lot);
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
            int refused = Refused(Lot.Model);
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
            // (a room drawn upstairs across a stairwell, say: the stairs stay, drawn red, and the player is told)
            if (Refused(Lot.Model) > refused) GameWorld.Current.Toast(Loc.T("Stairs from below now come up against a wall or under something: they are shown in red"));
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

        /// <summary>The slot of a round room's wall under the pointer (within reach of the circle).</summary>
        ArcSlot? NearestSlot(Vector3 local, int level, float maxDist = 0.6f)
        {
            foreach (var rd in Lot.Model.Rounds)
            {
                if (rd.Level != level) continue;
                float d = new Vector2(local.X - rd.Cx * Tile, local.Z - rd.Cz * Tile).Length();
                if (Mathf.Abs(d - rd.R * Tile) > maxDist) continue;
                int slot = rd.SlotAt(local.X / Tile, local.Z / Tile);
                if (rd.SlotOk(slot)) return LotModel.SlotOf(rd, slot);   // (a squared quarter has ordinary walls)
            }
            return null;
        }

        /// <summary>Upstairs, over a tower: the square of its next floor, exactly on top. Whatever shape is picked, a room
        /// begun there takes the tower's shape (a click is enough).</summary>
        Rect? TowerBelow((int X, int Z) tile)
        {
            if (Level > 0)
                foreach (var rd in Lot.Model.Rounds)
                    if (rd.Level == Level - 1 && rd.Covers(tile.X, tile.Z)) return rd.Square;
            return null;
        }

        /// <summary>The square a round room is dragged out as: from the tile the drag began on toward the pointer, as wide as
        /// the shorter reach, an even number of tiles. Null when it would leave the lot.</summary>
        Rect? RoundDrag((int X, int Z) from, (int X, int Z) to)
        {
            if (TowerBelow(from) is Rect on) return on;
            int side = Math.Max(2, (Math.Min(Math.Abs(to.X - from.X), Math.Abs(to.Z - from.Z)) + 1) / 2 * 2);
            int x0 = to.X >= from.X ? from.X : from.X - side + 1, z0 = to.Z >= from.Z ? from.Z : from.Z - side + 1;
            if (x0 < 0 || z0 < 0 || x0 + side > Lot.Model.W || z0 + side > Lot.Model.D) return null;
            return new Rect(x0, z0, side, side);
        }

        public override void _Process(double delta)
        {
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build || Dressing) return;
            if (GetTree().Paused) return;
            hoverStairs = null;
            Hover();
            // (where stairs come out upstairs: BuildController.Stairwells.cs)
            ShowStairwells();
            WarnStairs();
        }

        void Hover()
        {
            var lp = PointerLocal();
            bool overUi = panel.PointerOverUi();
            var m = Lot.Model;
            if (lp == null || overUi)
            {
                HidePreviews();
                // the room last pointed at keeps showing the paint while it is picked in the panel, and follows the picks
                if (overUi && Painting && m.Rooms.ContainsKey(lookRoom) && m.LevelOf(lookRoom) == Level) { ShowRoomOutline(lookRoom); TryOn(lookRoom); }
                else TryOn(0);
                return;
            }
            var p = lp.Value;
            hoverTile = ((int)Mathf.Floor(p.X / Tile), (int)Mathf.Floor(p.Z / Tile));
            switch (Tool)
            {
                case BuildTool.Room:
                case BuildTool.Erase:
                {
                    var a = dragStart ?? hoverTile;
                    if (Tool == BuildTool.Room && (RoundRoom || TowerBelow(a) != null))
                    {
                        if (RoundDrag(a, hoverTile) is Rect sq) ShowDisc(sq, new Color(0.55f, 0.95f, 0.5f, 0.45f));
                        else rectPreview.Visible = false;
                        edgePreview.Visible = false; ghost.Visible = false;
                        break;
                    }
                    var r = Rect.FromCorners(a.X, a.Z, hoverTile.X, hoverTile.Z);
                    r = Clip(r);
                    ShowRect(r, Tool == BuildTool.Erase ? new Color(1f, 0.45f, 0.4f, 0.45f) : new Color(0.55f, 0.95f, 0.5f, 0.45f));
                    edgePreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Door:
                case BuildTool.Window:
                {
                    hoverSlot = NearestSlot(p, Level);
                    if (hoverSlot is ArcSlot sl) { ShowSlot(sl, new Color(0.5f, 1f, 0.5f, 0.7f)); rectPreview.Visible = false; ghost.Visible = false; break; }
                    hoverEdge = NearestEdge(p, Level);
                    hoverValid = hoverEdge is Edge e && m.CanOpen(e, Tool == BuildTool.Door ? "door" : "window");
                    ShowEdge(hoverEdge, hoverValid ? new Color(0.5f, 1f, 0.5f, 0.7f) : new Color(1f, 0.5f, 0.45f, 0.6f));
                    rectPreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Fence:
                {
                    if (FenceDrag(p) is Rect fr)
                    {
                        ShowRect(fr, new Color(0.95f, 0.8f, 0.45f, 0.45f));
                        edgePreview.Visible = false; ghost.Visible = false;
                        break;
                    }
                    hoverEdge = NearestEdge(p, 0, 0.5f);
                    bool there = hoverEdge is Edge fe && m.Fences.ContainsKey(fe);
                    hoverValid = there || (hoverEdge is Edge fe2 && m.CanFence(fe2));
                    ShowEdge(hoverEdge, there ? new Color(1f, 0.6f, 0.4f, 0.7f) : hoverValid ? new Color(0.5f, 1f, 0.5f, 0.7f) : new Color(1f, 0.5f, 0.45f, 0.6f), 1.2f);
                    rectPreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Gate:
                {
                    hoverEdge = NearestEdge(p, 0, 0.5f);
                    hoverValid = hoverEdge is Edge ge && m.CanFence(ge);
                    ShowEdge(hoverEdge, hoverValid ? new Color(0.5f, 1f, 0.5f, 0.7f) : new Color(1f, 0.5f, 0.45f, 0.6f), 1.2f);
                    rectPreview.Visible = false; ghost.Visible = false;
                    break;
                }
                case BuildTool.Remove:
                {
                    hoverEdge = NearestEdge(p, Level, 0.25f);
                    var prop = m.PropAt(Level, hoverTile.X, hoverTile.Z);
                    if (NearestSlot(p, Level, 0.4f) is ArcSlot rs && m.ArcOpenings.ContainsKey(rs)) { ShowSlot(rs, new Color(1f, 0.45f, 0.4f, 0.8f)); rectPreview.Visible = false; }
                    else if (hoverEdge is Edge e && m.Openings.ContainsKey(e)) { ShowEdge(e, new Color(1f, 0.45f, 0.4f, 0.8f)); rectPreview.Visible = false; }
                    else if (Level == 0 && hoverEdge is Edge fe && m.Fences.ContainsKey(fe)) { ShowEdge(fe, new Color(1f, 0.45f, 0.4f, 0.8f), 1.2f); rectPreview.Visible = false; }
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
                case BuildTool.Ladder:
                {
                    var info = PropInfos.Get(PlaceId);
                    if (info == null) break;
                    var (w, d) = LotModel.Footprint(info, PropRot);
                    int x0 = hoverTile.X - (w - 1) / 2, z0 = hoverTile.Z - (d - 1) / 2;
                    var pr = new Prop { Uid = -5, Id = PlaceId, Level = Level, X = x0, Z = z0, Rot = PropRot };
                    hoverValid = m.PropFits(pr);
                    if (info.Stairs) hoverStairs = pr;
                    ShowGhost(pr, hoverValid);
                    ShowRect(new Rect(x0, z0, w, d), hoverValid ? new Color(0.55f, 0.95f, 0.5f, 0.3f) : new Color(1f, 0.45f, 0.4f, 0.4f));
                    edgePreview.Visible = false;
                    break;
                }
                case BuildTool.PaintWall:
                case BuildTool.PaintInterior:
                case BuildTool.PaintFloor:
                {
                    // the room pointed at, as it would look: only its outline drawn over it, so the paint shows
                    int id = m.RoomAt(Level, hoverTile.X, hoverTile.Z);
                    lookRoom = id;
                    if (id != 0) ShowRoomOutline(id);
                    else rectPreview.Visible = false;
                    TryOn(id);
                    edgePreview.Visible = false; ghost.Visible = false;
                    break;
                }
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
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build || Dressing) return;
            if (e.IsActionPressed(GameInput.Cancel) && !e.IsEcho())
            {
                if (dragStart != null) { dragStart = null; GetViewport().SetInputAsHandled(); return; }
                Exit();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (GameInput.Typing && e is InputEventKey) return;   // (keys typed into a name field are not shortcuts)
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
                case BuildTool.Fence:
                    dragStart = tile;
                    pressEdge = NearestEdge(p, 0, 0.5f);
                    pressLocal = p;
                    break;
                case BuildTool.Gate:
                {
                    // a fence piece becomes a gate (and a gate a fence piece again); on open ground a gate goes up by itself
                    if (NearestEdge(p, 0, 0.5f) is not Edge e) return;
                    int col = FenceColor;
                    string st = FenceStyle;
                    Apply(mm => mm.Fences.TryGetValue(e, out var f) ? mm.SetFence(e, !f.Gate, f.Color) : mm.SetFence(e, true, col, st), Loc.T("Gates go on open ground, in a fence or a hedge"));
                    break;
                }
                case BuildTool.Door:
                case BuildTool.Window:
                {
                    string kind = Tool == BuildTool.Door ? "door" : "window";
                    if (NearestSlot(p, Level) is ArcSlot sl) { Apply(mm => mm.SetArcOpening(sl, kind, null, OpeningColor)); break; }
                    var e = NearestEdge(p, Level);
                    if (e == null) return;
                    Apply(mm => mm.SetOpening(e.Value, kind, null, OpeningColor), kind == "window" ? Loc.T("Windows go in outside walls") : Loc.T("Doors go in walls"));
                    break;
                }
                case BuildTool.Remove:
                {
                    if (NearestSlot(p, Level, 0.4f) is ArcSlot rs && m.ArcOpenings.ContainsKey(rs)) { Apply(mm => mm.RemoveArcOpening(rs)); break; }
                    var e = NearestEdge(p, Level, 0.25f);
                    if (e is Edge ed && m.Openings.ContainsKey(ed)) { Apply(mm => mm.RemoveOpening(ed)); break; }
                    if (Level == 0 && e is Edge fd && m.Fences.ContainsKey(fd)) { Apply(mm => mm.RemoveFence(fd)); break; }
                    var prop = m.PropAt(Level, tile.X, tile.Z);
                    if (prop != null) Apply(mm => mm.RemoveProp(prop.Uid));
                    break;
                }
                case BuildTool.Prop:
                case BuildTool.Ladder:
                {
                    string id = PlaceId;
                    var info = PropInfos.Get(id);
                    if (info == null) return;
                    var (w, d) = LotModel.Footprint(info, PropRot);
                    int x0 = tile.X - (w - 1) / 2, z0 = tile.Z - (d - 1) / 2;
                    Prop made = null;
                    var well = m.StairwellOf(new Prop { Uid = -5, Id = id, Level = Level, X = x0, Z = z0, Rot = PropRot });
                    string no = well is { Refused: true } ? StairWarning(well, info.Ladder)
                        : Loc.T(info.Ladder ? "A ladder stands on a room's floor, on a free tile" : info.Place == PropPlace.Outdoor ? "That goes outside, on open ground" : "It doesn't fit there");
                    // (stairs that only lead nowhere yet go in, and say so)
                    if (Apply(mm => (made = mm.AddProp(id, Level, x0, z0, PropRot, PropColor)) != null, no) && info.Stairs
                        && StairWarning(Lot.Model.StairwellOf(made), info.Ladder) is string later)
                        GameWorld.Current.Toast(later);
                    if (info.Ladder) panel.ShowOptions();
                    break;
                }
                case BuildTool.PaintWall:
                case BuildTool.PaintInterior:
                case BuildTool.PaintFloor:
                {
                    int id = m.RoomAt(Level, tile.X, tile.Z);
                    if (id == 0) return;
                    // (it looks like that already: no undo step for nothing)
                    Apply(mm => Paint(mm, id));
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
            var fenceRect = Tool == BuildTool.Fence ? FenceDrag(p) : null;
            var r = Clip(Rect.FromCorners(dragStart.Value.X, dragStart.Value.Z, tile.X, tile.Z));
            bool roundNow = Tool == BuildTool.Room && (RoundRoom || TowerBelow(dragStart.Value) != null);
            var roundSq = roundNow ? RoundDrag(dragStart.Value, tile) : null;
            dragStart = null;
            if (Tool == BuildTool.Fence)
            {
                int col = FenceColor;
                string st = FenceStyle;
                if (fenceRect is Rect fr) r = fr;
                else
                {
                    // a click: one piece on the nearest grid line, or away with the piece that stands there
                    if (pressEdge is not Edge e || new Vector2(p.X - pressLocal.X, p.Z - pressLocal.Z).Length() >= Tile * 0.4f) return;
                    Apply(mm => mm.Fences.ContainsKey(e) ? mm.RemoveFence(e) : mm.SetFence(e, false, col, st), Loc.T("Fences and hedges go on open ground"));
                    return;
                }
                if (r.Area == 0) return;
                if (Apply(mm => mm.FenceRect(r, col, st) > 0, Loc.T("Fences and hedges go on open ground")) && Lot.Model.PenAt(r.X, r.Z) is Pen pen && pen.Gates.Count == 0)
                    GameWorld.Current.Toast(Loc.T("A pen! Give it a way in with the Gate tool."));
                return;
            }
            if (r.Area == 0) return;
            if (Tool == BuildTool.Room)
            {
                string type = RoomType;
                int lvl = Level;
                if (roundNow && roundSq == null) { GameWorld.Current.Toast(Loc.T("A round room must fit on the lot")); return; }
                bool ok = roundSq is Rect sq
                    ? Apply(mm => mm.AddRoundRoom(lvl, sq, type) != 0, Loc.T(Level > 0 ? "A round room upstairs needs rooms under all of it" : "A round room must fit on the lot"))
                    : Apply(mm => mm.AddRoom(lvl, r, type) != 0, Level > 0 ? Loc.T("Upper floors need a room below them") : null);
                if (ok)
                {
                    var rt = RoomTypes.GetOrDefault(type);
                    GameWorld.Current.Toast(Loc.F("New {0}! Use Furnish to fill it, or place furniture yourself.", Loc.T(rt.Name)));
                }
            }
            else
            {
                int lvl = Level;
                Apply(mm => { mm.EraseTiles(lvl, r); return true; });
            }
        }

        /// <summary>The pen being dragged out with the Fence tool: it starts at the grid line that was lit up when the button
        /// went down (the fence piece shown there is its first side) and reaches to the tile under the pointer. Null until
        /// the pointer has moved: a click is one fence piece.</summary>
        Rect? FenceDrag(Vector3 p)
        {
            if (dragStart == null || pressEdge is not Edge e) return null;
            if (new Vector2(p.X - pressLocal.X, p.Z - pressLocal.Z).Length() < Tile * 0.4f) return null;
            int tx = (int)Mathf.Floor(p.X / Tile), tz = (int)Mathf.Floor(p.Z / Tile);
            // the first tile lies against that line, on the side the pointer went to
            var first = e.Vertical ? (X: p.X >= e.X * Tile ? e.X : e.X - 1, Z: e.Z) : (X: e.X, Z: p.Z >= e.Z * Tile ? e.Z : e.Z - 1);
            var r = Clip(Rect.FromCorners(first.X, first.Z, tx, tz));
            return r.Area == 0 ? null : r;
        }

        // ---- painting, and trying the paint on

        bool Painting => Tool is BuildTool.PaintWall or BuildTool.PaintInterior or BuildTool.PaintFloor;

        /// <summary>Gives a room what the paint tool in hand is set to: the outside walls' style and colour, the inside
        /// walls' finish and colour (-1: the room type's own), or the floor. False when it changes nothing.</summary>
        bool Paint(LotModel mm, int id)
        {
            if (!mm.Rooms.TryGetValue(id, out var r)) return false;
            var was = (r.WallStyle, r.WallColor, r.InteriorStyle, r.InteriorColor, r.FloorStyle, r.FloorColor);
            switch (Tool)
            {
                case BuildTool.PaintWall:
                    // (snow blocks only in the snow: the brush may still hold them from a lot up north)
                    if (WallStyle == Styles.SnowWall && Lot?.Snowy != true) return false;
                    r.WallStyle = WallStyle; r.WallColor = WallColor;
                    break;
                case BuildTool.PaintInterior:
                    r.InteriorStyle = InteriorStyle;
                    r.InteriorColor = InteriorColor >= 0 ? InteriorColor : RoomTypes.GetOrDefault(r.Type).InteriorColor;
                    break;
                case BuildTool.PaintFloor: r.FloorStyle = FloorStyle; r.FloorColor = FloorColor; break;
                default: return false;
            }
            return was != (r.WallStyle, r.WallColor, r.InteriorStyle, r.InteriorColor, r.FloorStyle, r.FloorColor);
        }

        /// <summary>Shows a room (0: none) as the paint tool would leave it, on a copy of the lot's model: the lot itself,
        /// what is saved and what goes over the net stay as they are until the click. Built again only when the room, the
        /// picks or the lot change.</summary>
        void TryOn(int id)
        {
            string key = id != 0 && Painting && Lot.Model.Rooms.ContainsKey(id)
                ? $"{Tool}|{id}|{Level}|{Lot.Revision}|{Lot.Cutaway}|{WallStyle}|{WallColor}|{InteriorStyle}|{InteriorColor}|{FloorStyle}|{FloorColor}"
                : null;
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
            if (Paint(look, id)) Lot.ShowLook(look, Level, Lot.Cutaway);
            else Lot.EndLook();   // (it looks like that already)
        }

        void EndLook()
        {
            lookKey = waitKey = null;
            lookRoom = 0;
            Lot?.EndLook();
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
            outlined = null;
            rectPreview.Mesh = b.ToMesh();
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        /// <summary>The circle a round room would fill in its square.</summary>
        void ShowDisc(Rect sq, Color c)
        {
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: false));
            var centre = new Vector3((sq.X + sq.W * 0.5f) * Tile, PreviewY, (sq.Z + sq.D * 0.5f) * Tile);
            b.Cylinder(centre - Vector3.Up * 0.02f, centre + Vector3.Up * 0.02f, sq.W * 0.5f * Tile, sq.W * 0.5f * Tile, new Color(c.R, c.G, c.B), 40);
            outlined = null;
            rectPreview.Mesh = b.ToMesh();
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        /// <summary>A slot of a round room's wall.</summary>
        void ShowSlot(ArcSlot s, Color c, float height = 2.4f)
        {
            if (Lot.Model.RoundAt(s.Level, s.Cx, s.Cz) is not Round rd) { edgePreview.Visible = false; return; }
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
            float a = rd.Angle(s.Slot), rm = rd.R * Tile;
            var outward = BuildingMesher.ADir(a);
            var along = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var pos = BuildingMesher.RoundCentre(rd) + outward * rm + Vector3.Up * (PreviewY + height * 0.5f);
            using (b.PushXf(new Transform3D(new Basis(along, Vector3.Up, -outward), pos)))
                b.Box(Vector3.Zero, new Vector3(Mathf.Tau * rm / rd.Slots, height, 0.34f), new Color(c.R, c.G, c.B));
            edgePreview.Mesh = b.ToMesh();
            edgePreview.GlobalTransform = Lot.GlobalTransform;
            edgePreview.Visible = true;
        }

        void ShowRoomTiles(int roomId, Color c)
        {
            var b = new MeshBuilder(Mat.Overlay(c.A));
            var cc = new Color(c.R, c.G, c.B);
            foreach (var (x, z) in Lot.Model.TilesOf(roomId, Level))
                b.Box(new Vector3((x + 0.5f) * Tile, PreviewY, (z + 0.5f) * Tile), new Vector3(Tile - 0.04f, 0.04f, Tile - 0.04f), cc);
            outlined = null;
            rectPreview.Mesh = b.ToMesh();
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        /// <summary>A room's outline on its floor: a thin band just inside its walls (the paint tools, which leave the floor
        /// itself to be seen). Built again only when the room, the floor or the lot change.</summary>
        void ShowRoomOutline(int roomId)
        {
            var now = (roomId, Level, Lot.Revision);
            if (outlined != now)
            {
                outlined = now;
                var m = Lot.Model;
                var tiles = m.TilesOf(roomId, Level).ToHashSet();
                var b = new MeshBuilder(Mat.Overlay(0.8f));
                var cc = new Color(0.6f, 0.85f, 1f);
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
                rectPreview.Mesh = b.ToMesh();
            }
            rectPreview.GlobalTransform = Lot.GlobalTransform;
            rectPreview.Visible = true;
        }

        void ShowEdge(Edge? e, Color c, float height = 2.4f)
        {
            if (e == null) { edgePreview.Visible = false; return; }
            var ed = e.Value;
            var b = new MeshBuilder(Mat.Overlay(c.A, noDepth: true));
            var cc = new Color(c.R, c.G, c.B);
            float y = PreviewY;
            var center = ed.Vertical ? new Vector3(ed.X * Tile, y + height * 0.5f, (ed.Z + 0.5f) * Tile) : new Vector3((ed.X + 0.5f) * Tile, y + height * 0.5f, ed.Z * Tile);
            var size = ed.Vertical ? new Vector3(0.34f, height, Tile) : new Vector3(Tile, height, 0.34f);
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
