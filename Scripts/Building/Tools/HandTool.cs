// The hand: point at anything on the floor being worked on and it lights up, click it and it can be changed (its page: the
// colour, the kind of room, door or window; the buttons over it: turn, copy, take away), drag a piece of furniture and it
// goes along. The tool in hand when none of the others is.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildingDims;
using static Hearthwick.Building.BuildTints;

namespace Hearthwick.Building
{
    public sealed class HandTool : BuildTool
    {
        BuildThing over, chosen, pressed;
        /// <summary>The piece of furniture in the hand (0: none), whether the button is held while it goes along (else it was
        /// taken up with Move and a click puts it down), where it was taken hold of and how it is turned.</summary>
        long carried;
        bool dragged;
        (int X, int Z) hold;
        int rot;
        Prop at;

        public HandTool(BuildController c) : base(c)
        {
            Id = "Hand"; Name = Loc.N("Hand"); Tab = Name; Icon = "select"; Group = BuildTools.Hand;
            Hint = Loc.N("Click anything to change it, drag furniture to move it.");
        }

        public BuildThing Chosen => chosen;
        public override bool HasPage => chosen.Kind != ThingKind.None;
        Prop Piece => chosen.Kind == ThingKind.Prop ? M.PropById(chosen.Uid) : null;

        public override void Dropped()
        {
            base.Dropped();
            PutBack();
            over = chosen = pressed = default;
        }

        public void Choose(BuildThing t)
        {
            if (carried != 0) PutBack();
            if (t == chosen) return;
            chosen = t;
            C.RefreshPage();
        }

        // ---- carrying

        void TakeUp(Prop p, Spot from, bool drag)
        {
            carried = p.Uid; dragged = drag; rot = p.Rot;
            hold = (from.X - p.X, from.Z - p.Z);
            at = null;
        }

        void PutBack()
        {
            if (carried != 0) Lot?.EndLook();
            carried = 0; at = null; Wrong = null;
            C.HoverStairs = null;
        }

        void PutDown()
        {
            var to = at;
            long uid = carried;
            string no = Wrong;
            PutBack();
            if (to == null) return;
            if (no != null) { C.Say(no); return; }
            C.Apply(m => m.MoveProp(uid, to.Level, to.X, to.Z, to.Rot));
        }

        void Carry(Spot s)
        {
            if (M.PropById(carried) is not Prop p || PropInfos.Get(p.Id) is not PropInfo info) { PutBack(); return; }
            Lot.HideProp(carried);
            // (taken hold of by one tile of it; turned, the hold stays within it)
            var (w, d) = LotModel.Footprint(info, rot);
            int hx = Math.Clamp(hold.X, 0, w - 1), hz = Math.Clamp(hold.Z, 0, d - 1);
            at = LotModel.Moved(p, Level, s.X - hx, s.Z - hz, rot);
            Wrong = PropTool.WhyNot(M, at);
            C.HoverStairs = info.Stairs ? at : null;
            C.ShowGhost(at, Wrong == null);
            C.ShowRect(new Rect(at.X, at.Z, w, d), Wrong == null ? new Color(Good, 0.3f) : new Color(Bad, 0.4f));
        }

        // ---- the pointer

        public override void Hover(Spot s)
        {
            if (chosen.Kind != ThingKind.None && !chosen.In(M)) { chosen = default; C.RefreshPage(); }
            if (carried == 0 && Drag is Spot from && pressed.Kind == ThingKind.Prop && s.To(from) > Tile * 0.35f && M.PropById(pressed.Uid) is Prop p) TakeUp(p, from, drag: true);
            if (carried != 0) { over = default; Carry(s); return; }
            over = C.ThingUnder();
            C.Mark(over == chosen ? default : over, over.Kind is ThingKind.Room or ThingKind.Prop ? Look : LookWall, false);
            C.Mark(chosen, Chosen_, true);
        }

        static readonly Color Chosen_ = BuildTints.Chosen;

        public override void Away(bool ui)
        {
            over = default;
            if (carried != 0 && !dragged) return;
            if (chosen.In(M)) C.Mark(chosen, Chosen_, true);
        }

        public override void Press(Spot s)
        {
            if (carried != 0) { Hover(s); PutDown(); return; }
            pressed = C.ThingUnder();
            Drag = s;
        }

        public override void Release(Spot s)
        {
            if (Drag == null) return;
            Drag = null;
            if (carried != 0) { Hover(s); var moved = pressed; PutDown(); chosen = moved; C.RefreshPage(); return; }
            Choose(pressed);
        }

        public override bool Cancel()
        {
            Drag = null;
            if (carried != 0) { PutBack(); return true; }
            if (chosen.Kind == ThingKind.None) return false;
            Choose(default);
            return true;
        }

        public override void Rotate()
        {
            if (carried != 0) { rot = (rot + 1) & 3; return; }
            if (Piece is not Prop p) return;
            C.Apply(m => m.TurnProp(p.Uid), Loc.T("There is no room to turn it here"));
        }

        public override void Delete()
        {
            if (carried != 0) { long uid = carried; PutBack(); C.Apply(m => m.RemoveProp(uid)); Choose(default); return; }
            if (chosen.Kind == ThingKind.None) return;
            var gone = chosen;
            if (C.RemoveThing(gone)) Choose(default);
        }

        // ---- what can be done with what is chosen

        void Copy(Prop p)
        {
            C.PropRot = p.Rot; C.PropColor = p.Color;
            C.HoldProp(p.Id, keepTurn: true);
        }

        void PaintLike(int room)
        {
            if (!M.Rooms.TryGetValue(room, out var r)) return;
            (C.WallStyle, C.WallColor, C.InteriorStyle, C.InteriorColor, C.FloorStyle, C.FloorColor) = (r.WallStyle, r.WallColor, r.InteriorStyle, r.InteriorColor, r.FloorStyle, r.FloorColor);
            C.SetTool("PaintInterior");
        }

        public override Vector3? QuickAt
        {
            get
            {
                if (carried != 0 || chosen.Kind == ThingKind.None || !chosen.In(M)) return null;
                return Lot.LocalToWorld(chosen.Top(M));
            }
        }

        public override IEnumerable<QuickButton> Quick()
        {
            var t = chosen;
            switch (t.Kind)
            {
                case ThingKind.Prop when Piece is Prop p:
                    yield return new QuickButton("move", Loc.T("Move it"), () => TakeUp(p, new Spot(new Vector3((p.X + 0.5f) * Tile, 0, (p.Z + 0.5f) * Tile)), drag: false));
                    yield return new QuickButton("rotate", Loc.T("Turn it"), Rotate);
                    yield return new QuickButton("copy", Loc.T("Another one"), () => Copy(p));
                    break;
                case ThingKind.Room when M.Rooms.ContainsKey(t.Room):
                    yield return new QuickButton("sparkles", Loc.T("Furnish this room"), () => C.Apply(m => { Furnisher.Furnish(m, t.Room, System.Environment.TickCount); return true; }));
                    yield return new QuickButton("roller", Loc.T("Paint it"), () => PaintLike(t.Room));
                    break;
                case ThingKind.Fence when M.Fences.TryGetValue(t.Edge, out var f):
                    yield return new QuickButton(f.Gate ? "fence" : "gate", Loc.T(f.Gate ? "Make it a fence again" : "Make it a gate"), () => C.Apply(m => m.SetFence(t.Edge, !f.Gate, f.Color, f.Style)));
                    break;
            }
            yield return new QuickButton("trash", Loc.T("Remove"), Delete, Danger: true);
        }

        public override void Page(ModePage p)
        {
            var t = chosen;
            switch (t.Kind)
            {
                case ThingKind.Prop when Piece is Prop pr:
                {
                    p.Picture(BuildPictures.Prop(pr.Id, pr.Color));
                    p.Section(Loc.T("Colour"));
                    p.Swatches(Palette.Fabric, pr.Color, i => C.Apply(m => m.ColorProp(pr.Uid, i)), own: Loc.T("Its own colour"));
                    break;
                }
                case ThingKind.Opening when M.Openings.TryGetValue(t.Edge, out var o):
                    OpeningPage(p, o, M.IsExterior(t.Edge), (kind, col) => C.Apply(m => m.ChangeOpening(t.Edge, kind, col)));
                    break;
                case ThingKind.Slot when M.ArcOpenings.TryGetValue(t.Slot, out var ao):
                    OpeningPage(p, ao, true, (kind, col) => C.Apply(m => m.ChangeArcOpening(t.Slot, kind, col)));
                    break;
                case ThingKind.Fence when M.Fences.TryGetValue(t.Edge, out var f):
                    if (!f.Gate)
                    {
                        p.Choices((Loc.T("Picket fence"), f.Style != "hedge", () => C.Apply(m => m.SetFence(t.Edge, false, f.Color, "fence"))),
                            (Loc.T("Hedge"), f.Style == "hedge", () => C.Apply(m => m.SetFence(t.Edge, false, f.Color, "hedge"))));
                    }
                    p.Section(Loc.T("Colour"));
                    p.Swatches(Palette.Fabric, f.Color, i => C.Apply(m => m.SetFence(t.Edge, f.Gate, i, f.Style)), own: Loc.T("Its own colour"));
                    break;
                case ThingKind.Room when M.Rooms.TryGetValue(t.Room, out var r):
                    RoomPage(p, r);
                    break;
            }
        }

        static void OpeningPage(ModePage p, Opening o, bool window, Func<string, int, bool> change)
        {
            if (window) p.Choices((Loc.T("Door"), o.Kind == "door", () => change("door", o.Color)), (Loc.T("Window"), o.Kind == "window", () => change("window", o.Color)));
            p.Section(Loc.T(o.Kind == "door" ? "Door colour" : "Shutter colour"));
            p.Swatches(Palette.Fabric, o.Color, i => change(o.Kind, i), own: Loc.T("Bare wood"));
        }

        void RoomPage(ModePage p, Room r)
        {
            int id = r.Id;
            var types = RoomTypes.All.All.Where(x => x.Sea == Lot.Sea && x.Rock == Lot.Rock).ToList();
            if (types.Count > 1)
            {
                p.Section(Loc.T("What kind of room it is"));
                var grid = p.Cards(3);
                foreach (var rt in types)
                    grid.Card(Loc.T(rt.Name), BuildPictures.Room(rt), rt.Id == r.Type, () => C.Apply(m => m.SetRoomType(id, rt.Id, restyle: true)));
                p.Note(Loc.T("Another kind gets the floor and the inside walls that go with it. Furnish puts in what belongs there."));
            }
            p.Foot();
            int lvl = Level;
            bool any = M.Props.Any(x => x.Level == lvl && M.RoomAt(lvl, x.X, x.Z) == id && PropInfos.Get(x.Id)?.Stairs != true);
            p.Button("erase", Loc.T("Clear out the furniture"), () => C.Apply(m => m.Props.RemoveAll(x => x.Level == lvl && m.RoomAt(lvl, x.X, x.Z) == id && PropInfos.Get(x.Id)?.Stairs != true) > 0), enabled: any);
        }

        public override string Title => carried != 0 && M.PropById(carried) is Prop p ? Loc.T(PropInfos.Get(p.Id).Name) : chosen.Kind != ThingKind.None ? chosen.Name(M) : over.Kind != ThingKind.None ? over.Name(M) : null;

        public override IEnumerable<PlayerAction> Actions()
        {
            if (carried != 0)
            {
                yield return PlayerAction.Key("=" + Loc.T(dragged ? "Let go" : "Click"), Loc.T("Put it down"));
                yield return Turn(Loc.T("Turn it"));
                yield break;
            }
            if (chosen.Kind == ThingKind.None)
            {
                yield return Click(Loc.T(over.Kind == ThingKind.Room ? "Change this room" : "Change it"));
                if (over.Kind == ThingKind.Prop) yield return Pull(Loc.T("Move it"));
                yield break;
            }
            if (chosen.Kind == ThingKind.Prop)
            {
                yield return Pull(Loc.T("Move it"));
                yield return Turn(Loc.T("Turn it"));
            }
            yield return PlayerAction.Key(GameInput.Delete, Loc.T("Remove"));
        }
    }
}
