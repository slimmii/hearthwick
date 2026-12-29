// Build mode on one lot: the orbit camera over the lot, the tool in hand (Tools/, listed in BuildTools) with the pointer and
// the keys passed on to it, the floor being worked on, and undo / redo per lot. What the pointer is on is in
// BuildController.Pick.cs, the previews in BuildController.Previews.cs, the screen in BuildPanel.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed partial class BuildController : Node3D
    {
        public LotNode Lot { get; private set; }
        /// <summary>Every tool, in the order of the pages' tabs, and the one in hand.</summary>
        public IReadOnlyList<BuildTool> Tools { get; }
        public BuildTool Tool { get; private set; }
        public int Level { get; private set; }

        // ---- what the tools are set to (picked on their pages, by the hand's copy, or by the MCP)

        public string RoomType = "living";
        /// <summary>Draw round rooms (towers) with the Room tool: the drag gives the square the circle fills.</summary>
        public bool RoundRoom;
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
        readonly Dictionary<string, (List<JsonObject> Undo, List<JsonObject> Redo)> history = new();

        public BuildController()
        {
            Tools = BuildTools.Make(this);
            Tool = Tools[0];
        }

        public BuildTool Find(string id) => Tools.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
        /// <summary>The tools of a group that this lot has.</summary>
        public IEnumerable<BuildTool> ToolsOf(string group) => Tools.Where(t => t.Group == group && (Lot == null || t.Offered(Lot)));
        HandTool Hand => (HandTool)Tools.First(t => t is HandTool);

        public override void _Ready()
        {
            panel = new BuildPanel(this) { Name = "BuildPanel", Visible = false };
            UiRoot.Instance?.AddScreen(panel);
            MakePreviews();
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
            if (lot.Rock) w.Feature<Dwarves.HallsFeature>()?.DoneDigging(lot);   // (nobody waits for the dwarves who wants to go in)
            Lot = lot;
            lot.Editing = true;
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
            foreach (var t in Tools) t.Suit();
            Tool = Hand;
            panel.Open();
            SetTool(lot.Model.IsEmpty ? "Templates" : Tool.Id);
        }

        public void Exit(bool save = true)
        {
            if (Lot == null) return;
            var w = GameWorld.Current;
            if (Dressing) UiRoot.Instance.Creator.Close();
            Tool.Dropped();
            Tool = Hand;
            EndLook();
            Lot.Editing = false;
            Lot.ShowRoof = true;
            Lot.Cutaway = false;
            Lot.ViewLevel = LotModel.MaxLevels - 1;
            Lot.ApplyView();
            Lot = null;
            panel.Close();
            HidePreviews();
            if (wellPreview != null) wellPreview.Visible = false;
            w.Cam.MinDistance = 2.2f; w.Cam.MaxDistance = 16f;
            w.Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
            w.SetMode(GameMode.Play);
            if (save) SaveSystem.Save(w, later: true);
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
            Tool.Cancel();
            w.Cam.Mode = CamMode.Fixed;
            void Back()
            {
                if (Lot != lot || w.Mode != GameMode.Build) return;
                w.Cam.Mode = CamMode.Orbit;
                panel.Visible = true;
                panel.RefreshPage();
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

        // ---- the tool in hand

        public bool SetTool(string id)
        {
            if (Lot == null || Find(id) is not BuildTool t || !t.Offered(Lot)) return false;
            if (t != Tool) Tool.Dropped();
            HidePreviews();
            EndLook();
            HoverStairs = null;
            Tool = t;
            t.Suit();
            // (fences stand on the ground)
            if (t.GroundOnly && Level != 0) SetLevel(0);
            if (t.Roof is bool on) ShowRoof(on);
            t.Taken();
            panel.ShowTool();
            return true;
        }

        /// <summary>Takes a prop in hand, with the tool that places it. keepTurn: turned as PropRot says, also by a wall.</summary>
        public bool HoldProp(string id, bool keepTurn = false)
        {
            if (PropInfos.Get(id) is not PropInfo p || Tools.OfType<PropTool>().FirstOrDefault(t => t.Takes(p)) is not PropTool tool) return false;
            if (Tool != tool) SetTool(tool.Id);
            tool.Hold(id, keepTurn);
            panel.RefreshPage();
            return true;
        }

        public void SetLevel(int level)
        {
            if (Lot == null) return;
            level = Math.Clamp(level, 0, TopFloor);
            bool other = level != Level;
            Level = level;
            EndLook();
            Lot.SetGridLevel(Level);
            Look();
            GameWorld.Current.Cam.OrbitCenter = Lot.CenterWorld + Vector3.Up * (Level == 0 ? Foundation : FloorY(Level));
            if (other && Level != 0 && Tool.GroundOnly) SetTool(Hand.Id);
            else if (other) { Tool.Cancel(); panel.RefreshPage(); }
            panel.Refresh();
        }

        /// <summary>The highest floor one can go to: the one over the top one, to draw it.</summary>
        public int TopFloor => Math.Max(0, Math.Min(Lot.Rock ? RockStyle.Floors - 1 : LotModel.MaxLevels - 1, Lot.Model.TopLevel + 1));

        public void ShowRoof(bool on)
        {
            if (Lot == null || Lot.Rock) on = false;   // (it has none: one looks down into it)
            if (Lot == null || Lot.ShowRoof == on) return;
            Lot.ShowRoof = on;
            Look();
            panel.Refresh();
        }

        /// <summary>Under its roof the building is seen whole; without it, up to the floor being worked on.</summary>
        void Look()
        {
            Lot.ViewLevel = Lot.ShowRoof ? LotModel.MaxLevels - 1 : Level;
            Lot.ApplyView();
        }

        public void CutWalls(bool cut)
        {
            if (Lot == null || Lot.Cutaway == cut) return;
            Lot.Cutaway = cut;
            Lot.ApplyView();
            panel.Refresh();
        }

        /// <summary>The page anew (what the tool offers changed).</summary>
        public void RefreshPage() => panel.RefreshPage();

        /// <summary>Tells the player why something was not done, on the bar where they look.</summary>
        public void Say(string why) { if (why != null) panel.Say(why); }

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

        /// <summary>Why the last undo or redo was refused (null: it was not).</summary>
        public Refusal? WhyNot { get; private set; }
        static Refusal? Settle(LotNode lot, IReadOnlyList<(long, string)> had) => GameWorld.Current.Feature<LotsFeature>()?.Settle?.Invoke(lot, had);

        public bool Undo(LotNode lot) => Step(lot, Hist(lot).Undo, Hist(lot).Redo);
        public bool Redo(LotNode lot) => Step(lot, Hist(lot).Redo, Hist(lot).Undo);

        bool Step(LotNode lot, List<JsonObject> from, List<JsonObject> to)
        {
            WhyNot = null;
            if (from.Count == 0) return false;
            var was = lot.Model;
            lot.Model = LotModel.FromJson(from[^1]);
            // (it may bring back what has to be paid again, or take away a chest that has something in it by now)
            if (Settle(lot, LotsFeature.Furniture(was)) is Refusal no)
            {
                lot.Model = was;
                WhyNot = no;
                Say(no.Shown);
                return false;
            }
            to.Add(was.ToJson());
            from.RemoveAt(from.Count - 1);
            lot.RebuildSoon();
            Events.Emit(Events.LotChanged, lot);
            Changed();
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
            var had = LotsFeature.Furniture(Lot.Model);
            int refused = Refused(Lot.Model);
            bool ok;
            try { ok = op(Lot.Model); }
            catch (Exception e) { GD.PrintErr($"[build] {e}"); ok = false; }
            if (ok && Settle(Lot, had) is Refusal no) (ok, failMessage) = (false, no.Shown);
            if (!ok)
            {
                Lot.Model = LotModel.FromJson(before);
                Say(failMessage);
                return false;
            }
            PushUndo(Lot, before);
            Lot.RebuildSoon();
            Events.Emit(Events.LotChanged, Lot);
            Changed();
            // (a room drawn upstairs across a stairwell, say: the stairs stay, drawn red, and the player is told)
            if (Refused(Lot.Model) > refused) Say(Loc.T("Stairs from below now come up against a wall or under something: they are shown in red"));
            return true;
        }

        /// <summary>The lot is another than it was: the floor one is on may be gone, and the page shows how things are.</summary>
        void Changed()
        {
            if (Lot == null) return;
            if (Level > TopFloor) SetLevel(TopFloor);
            panel.Refresh();
            panel.RefreshPage();
        }

        // ---- every frame, and the keys

        public override void _Process(double delta)
        {
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build || Dressing) return;
            if (GetTree().Paused) return;
            HidePreviews();
            bool ui = panel.PointerOverUi();
            if (!ui && PointerOnFloor() is Spot s) Tool.Hover(s);
            else Tool.Away(ui);
            // (where stairs come out upstairs: BuildController.Stairwells.cs)
            ShowStairwells();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (Lot == null || GameWorld.Current.Mode != GameMode.Build || Dressing) return;
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                // (let go over the panel, a drag is over too)
                if (PointerOnFloor() is not Spot s || (mb.Pressed && panel.PointerOverUi())) { if (!mb.Pressed) Tool.Cancel(); return; }
                if (mb.Pressed) Tool.Press(s); else Tool.Release(s);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (e.IsEcho()) return;
            if (e.IsActionPressed(Names.Of(GameInput.Cancel))) StepBack();
            else if (GameInput.Typing && e is InputEventKey) return;   // (keys typed into a name field are not shortcuts)
            else if (e.IsActionPressed(Names.Of(GameInput.Undo))) Undo(Lot);
            else if (e.IsActionPressed(Names.Of(GameInput.Redo))) Redo(Lot);
            else if (e.IsActionPressed(Names.Of(GameInput.Rotate))) Tool.Rotate();
            else if (e.IsActionPressed(Names.Of(GameInput.Delete))) Tool.Delete();
            else if (e.IsActionPressed(Names.Of(GameInput.LevelUp))) SetLevel(Level + 1);
            else if (e.IsActionPressed(Names.Of(GameInput.LevelDown))) SetLevel(Level - 1);
            else if (e.IsActionPressed(Names.Of(GameInput.ToggleHud))) panel.ToggleKeys();
            else if (e is InputEventKey { Pressed: true } k && panel.GroupKey(k.PhysicalKeycode)) { }
            else return;
            if (IsInsideTree()) GetViewport().SetInputAsHandled();
        }

        /// <summary>Esc: takes back what is being done, else puts the tool away, else leaves build mode.</summary>
        void StepBack()
        {
            if (GameInput.Typing) { GetViewport().GuiReleaseFocus(); return; }
            if (Tool.Cancel()) return;
            if (Tool != Hand) SetTool(Hand.Id);
            else Exit();
        }
    }
}
