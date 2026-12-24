// The Garden page's fences and gates, on the grid lines of the ground floor. (What stands in the garden is placed with the
// PropTool.)
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildingDims;
using static Hearthwick.Building.BuildTints;

namespace Hearthwick.Building
{
    /// <summary>Drag out a pen of fence or hedge; a click puts up or takes away one piece.</summary>
    public sealed class FenceTool : BuildTool
    {
        public override bool Offered(LotNode lot) => !lot.Rock;

        Edge? pressed;

        public FenceTool(BuildController c) : base(c)
        {
            Id = "Fence"; Name = Loc.N("Fences and hedges"); Tab = Loc.N("Fence"); Icon = "fence"; Group = BuildTools.Garden; GroundOnly = true;
            Hint = Loc.N("Drag to draw a pen (one drawn next to or over another joins it), click a grid line for one piece.");
        }

        /// <summary>The pen being dragged out: it starts at the grid line that was lit up when the button went down (the fence
        /// piece shown there is its first side) and reaches to the tile under the pointer. Null until the pointer has moved:
        /// a click is one fence piece.</summary>
        Rect? Pen(Spot s)
        {
            if (Drag is not Spot from || pressed is not Edge e || s.To(from) < Tile * 0.4f) return null;
            // the first tile lies against that line, on the side the pointer went to
            var first = e.Vertical ? (X: s.P.X >= e.X * Tile ? e.X : e.X - 1, Z: e.Z) : (X: e.X, Z: s.P.Z >= e.Z * Tile ? e.Z : e.Z - 1);
            var r = C.Clip(Rect.FromCorners(first.X, first.Z, s.X, s.Z));
            return r.Area == 0 ? null : r;
        }

        bool there;

        public override void Hover(Spot s)
        {
            Wrong = null;
            there = false;
            if (Pen(s) is Rect r) { C.ShowRect(r, BuildTints.Pen); return; }
            if (BuildController.NearestEdge(s.P, 0, 0.5f) is not Edge e) return;
            there = M.Fences.ContainsKey(e);
            bool ok = there || M.CanFence(e);
            C.ShowEdge(e, there ? new Color(1f, 0.6f, 0.4f, 0.7f) : ok ? GoodWall : BadWall, 1.2f);
        }

        public override void Press(Spot s)
        {
            Drag = s;
            pressed = BuildController.NearestEdge(s.P, 0, 0.5f);
        }

        public override void Release(Spot s)
        {
            if (Drag is not Spot from) return;
            var pen = Pen(s);
            Drag = null;
            int col = C.FenceColor;
            string st = C.FenceStyle, no = Loc.T("Fences and hedges go on open ground");
            if (pen is Rect r)
            {
                if (C.Apply(m => m.FenceRect(r, col, st) > 0, no) && M.PenAt(r.X, r.Z) is Pen made && made.Gates.Count == 0)
                    GameWorld.Current.Toast(Loc.T("A pen! Give it a way in with the Gate tool."));
                return;
            }
            // a click: one piece on the nearest grid line, or away with the piece that stands there
            if (pressed is Edge e && s.To(from) < Tile * 0.4f) C.Apply(m => m.Fences.ContainsKey(e) ? m.RemoveFence(e) : m.SetFence(e, false, col, st), no);
        }

        public override void Page(ModePage p)
        {
            var grid = p.Cards(2);
            foreach (var (id, name) in new[] { ("fence", Loc.N("Picket fence")), ("hedge", Loc.N("Hedge")) })
                grid.Card(Loc.T(name), BuildPictures.Fence(id, C.FenceColor), C.FenceStyle == id, () => C.FenceStyle = id);
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.Fabric, C.FenceColor, i => C.FenceColor = i, own: Loc.T("Its own colour"));
            PenNote(p);
        }

        internal static void PenNote(ModePage p) =>
            p.Note(Loc.T("A pen is open ground closed in all round by fences, gates and house walls. Put a rope on a sheep, a cow or a pig (E), lead it in through the gate and take the rope off: it stays."));

        public override IEnumerable<PlayerAction> Actions()
        {
            yield return Pull(Loc.T("Draw a pen"));
            yield return Click(Loc.T(there ? "Take this piece away" : "One piece"));
        }
    }

    /// <summary>Makes a piece of fence a gate, and a gate a piece of fence.</summary>
    public sealed class GateTool : BuildTool
    {
        public override bool Offered(LotNode lot) => !lot.Rock;

        public GateTool(BuildController c) : base(c)
        {
            Id = "Gate"; Name = Loc.N("Gates"); Tab = Loc.N("Gate"); Icon = "gate"; Group = BuildTools.Garden; GroundOnly = true;
            Hint = Loc.N("Click a piece of fence or hedge to make it a gate. Out in the game, E opens and shuts it.");
        }

        bool gate;

        public override void Hover(Spot s)
        {
            Wrong = null;
            gate = false;
            if (BuildController.NearestEdge(s.P, 0, 0.5f) is not Edge e) return;
            gate = M.Fences.TryGetValue(e, out var f) && f.Gate;
            C.ShowEdge(e, M.CanFence(e) ? GoodWall : BadWall, 1.2f);
        }

        public override void Press(Spot s)
        {
            // a fence piece becomes a gate (and a gate a fence piece again); on open ground a gate goes up by itself
            if (BuildController.NearestEdge(s.P, 0, 0.5f) is not Edge e) return;
            int col = C.FenceColor;
            string st = C.FenceStyle;
            C.Apply(m => m.Fences.TryGetValue(e, out var f) ? m.SetFence(e, !f.Gate, f.Color) : m.SetFence(e, true, col, st), Loc.T("Gates go on open ground, in a fence or a hedge"));
        }

        public override void Page(ModePage p)
        {
            p.Picture(BuildPictures.Fence("gate", C.FenceColor));
            p.Section(Loc.T("Colour"));
            p.Swatches(Palette.Fabric, C.FenceColor, i => C.FenceColor = i, own: Loc.T("Its own colour"));
            FenceTool.PenNote(p);
        }

        public override IEnumerable<PlayerAction> Actions() { yield return Click(Loc.T(gate ? "Make it a fence again" : "Make it a gate")); }
    }
}
