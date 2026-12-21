// A tool of build mode: what it is called, what pointing at the lot shows, what a click or a drag does, what its page has to
// pick from and which keys do something with it. One class per tool, listed in BuildTools; the controller hands it the
// pointer (BuildController.cs), the panel draws its page (UI/ModePage.cs) and the bar at the bottom says what Actions says.
using System.Collections.Generic;
using Godot;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.UI;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    /// <summary>Where the pointer is on the floor being worked on: lot-local metres, and the tile.</summary>
    public readonly record struct Spot(Vector3 P, int X, int Z)
    {
        public Spot(Vector3 p) : this(p, (int)Mathf.Floor(p.X / Tile), (int)Mathf.Floor(p.Z / Tile)) { }
        public (int X, int Z) At => (X, Z);
        /// <summary>How far apart two points are over the floor (m).</summary>
        public float To(Spot o) => new Vector2(P.X - o.P.X, P.Z - o.P.Z).Length();
    }

    public abstract class BuildTool : IHasId
    {
        protected readonly BuildController C;
        protected LotNode Lot => C.Lot;
        protected LotModel M => C.Lot.Model;
        protected int Level => C.Level;

        protected BuildTool(BuildController c) { C = c; }

        /// <summary>For the MCP and the code; Name is its title and Tab what its tab says (both English, shown through Loc).</summary>
        public string Id { get; init; }
        public string Name { get; init; }
        public string Tab { get; init; }
        public string Icon { get; init; }
        /// <summary>The BuildGroup whose page it is on.</summary>
        public string Group { get; init; }
        /// <summary>One line under the title: how it works.</summary>
        public string Hint { get; init; }
        /// <summary>Only on the ground floor (fences).</summary>
        public bool GroundOnly { get; init; }
        /// <summary>Its page is there at all (else only the bar).</summary>
        public virtual bool HasPage => true;
        /// <summary>What it is about stands under the roof: taken in hand, the roof comes off (or, for the roof, on).</summary>
        public virtual bool? Roof => false;

        public virtual bool Offered(LotNode lot) => true;

        /// <summary>Makes what it holds suit the lot (on the seabed the sea's things, on land never those).</summary>
        public virtual void Suit() { }

        // ---- in hand

        public virtual void Taken() { }
        public virtual void Dropped() { Drag = null; }

        /// <summary>Where a drag began (null: none).</summary>
        public Spot? Drag { get; protected set; }

        /// <summary>What is wrong with a click here, for the bar (null: nothing).</summary>
        public string Wrong { get; protected set; }

        /// <summary>The pointer is on the lot's floor: show what a click would do. (The previews are hidden before.)</summary>
        public virtual void Hover(Spot s) { }
        /// <summary>The pointer is elsewhere: over the panel (ui), or past the lot's floor.</summary>
        public virtual void Away(bool ui) { }
        public virtual void Press(Spot s) { }
        public virtual void Release(Spot s) { Drag = null; }

        /// <summary>Esc: true when there was something to take back (a drag, a choice); else the tool is put away.</summary>
        public virtual bool Cancel()
        {
            if (Drag == null) return false;
            Drag = null;
            return true;
        }

        /// <summary>R.</summary>
        public virtual void Rotate() { }
        /// <summary>X or Delete.</summary>
        public virtual void Delete() { }

        // ---- what the player sees of it

        /// <summary>The page: what there is to pick.</summary>
        public virtual void Page(ModePage p) { }

        /// <summary>What the keys and the mouse do with it now, for the bar.</summary>
        public virtual IEnumerable<PlayerAction> Actions() { yield break; }

        /// <summary>The name on the bar (null: the tool's).</summary>
        public virtual string Title => null;

        /// <summary>Buttons that float over what is chosen, and where (null: nowhere).</summary>
        public virtual Vector3? QuickAt => null;
        public virtual IEnumerable<QuickButton> Quick() { yield break; }

        protected static PlayerAction Click(string label) => PlayerAction.Key("=" + Loc.T("Click"), label);
        protected static PlayerAction Pull(string label) => PlayerAction.Key("=" + Loc.T("Drag"), label);
        protected static PlayerAction Turn(string label) => PlayerAction.Key(GameInput.Rotate, label);
    }

    /// <summary>The colours of build mode's previews: it goes here, it does not, it goes away, look at this.</summary>
    public static class BuildTints
    {
        public static readonly Color Good = new(0.55f, 0.95f, 0.5f, 0.45f), Bad = new(1f, 0.45f, 0.4f, 0.5f), GoodWall = new(0.5f, 1f, 0.5f, 0.7f),
            BadWall = new(1f, 0.5f, 0.45f, 0.6f), GoneWall = new(1f, 0.45f, 0.4f, 0.8f), Look = new(0.6f, 0.85f, 1f, 0.4f), LookWall = new(0.62f, 0.86f, 1f, 0.55f),
            Chosen = new(1f, 0.82f, 0.36f, 0.55f), Pen = new(0.95f, 0.8f, 0.45f, 0.45f);
    }
}
