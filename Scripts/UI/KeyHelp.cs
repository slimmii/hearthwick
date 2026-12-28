// The keys, for the pause menu's Controls: those that always mean the same, by what one is doing (KeyHelp.Lines; a feature
// adds its own with Add), and the pages and deeds, which come from the list of what one can do (PlayerActions), so a new page
// stands there by itself. The caps show the keys as they are bound.
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Core;

namespace Hearthwick.UI
{
    public readonly record struct KeyLine(string Group, string Text, string[] Inputs);

    public static class KeyHelp
    {
        public const string Walking = "Getting about", Around = "People and things", Building = "Building", Plots = "Marking out plots";
        static readonly List<KeyLine> lines = new();

        /// <summary>A line of help. An input starting with '=' is a cap with that text ("=Drag"), shown in the player's language.</summary>
        public static void Add(string group, string text, params string[] inputs) => lines.Add(new KeyLine(group, text, inputs));

        static KeyHelp()
        {
            Loc.N("Getting about"); Loc.N("People and things"); Loc.N("Building"); Loc.N("Marking out plots");
            Add(Walking, Loc.N("Move"), GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
            Add(Walking, Loc.N("Run"), GameInput.Sprint);
            Add(Walking, Loc.N("Run or ride on by yourself, along the road"), Player.AutoRunFeature.Action);
            Add(Walking, Loc.N("Stroll; under water: down"), GameInput.Walk);
            Add(Walking, Loc.N("Jump, in the air a flip; swimming: up"), GameInput.Jump);
            Add(Walking, Loc.N("Turn the view"), "=" + Loc.N("Right-drag"), GameInput.CamLeft, GameInput.CamRight);
            Add(Walking, Loc.N("Closer, further"), "=" + Loc.N("Wheel"));
            Add(Around, Loc.N("Talk, open, ride, pick up, build: what the marker is on"), GameInput.Interact);
            Add(Around, Loc.N("The next thing in reach"), GameInput.CycleFocus);
            Add(Around, Loc.N("Hold: everything you can do anywhere"), GameInput.CycleFocus);
            Add(Around, Loc.N("Show or hide the keys"), GameInput.ToggleHud);
            Add(Building, Loc.N("Use the tool, choose a thing"), "=" + Loc.N("Click"));
            Add(Building, Loc.N("Draw a room, move furniture"), "=" + Loc.N("Drag"));
            Add(Building, Loc.N("The pages of tools"), "=1", "=...", "=6");
            Add(Building, Loc.N("Turn it"), GameInput.Rotate);
            Add(Building, Loc.N("Take it away"), GameInput.Delete);
            Add(Building, Loc.N("A floor up or down"), GameInput.LevelUp, GameInput.LevelDown);
            Add(Building, Loc.N("Undo, redo"), "=Ctrl+Z", "=Ctrl+Y");
            Add(Building, Loc.N("Put the tool away, then done"), GameInput.Cancel);
            Add(Plots, Loc.N("Draw a plot on open ground"), "=" + Loc.N("Drag"));
            Add(Plots, Loc.N("Turn its front"), GameInput.Rotate);
            Add(Plots, Loc.N("Claim it"), GameInput.Accept);
        }

        /// <summary>Every line there is now, by group: the fixed ones, then the pages and what can be done anywhere.</summary>
        public static IEnumerable<(string Group, List<(string Text, string[] Inputs)> Lines)> Now(IReadOnlyList<PlayerAction> actions)
        {
            foreach (var g in lines.GroupBy(l => l.Group))
                yield return (Loc.T(g.Key), g.Select(l => (Loc.T(l.Text), l.Inputs.Select(i => i.StartsWith('=') ? "=" + Loc.T(i[1..]) : i).ToArray())).ToList());
            foreach (var (slot, name) in new[] { (ActionSlot.Page, Loc.N("Pages")), (ActionSlot.Deed, Loc.N("Anywhere")) })
            {
                var of = actions.Where(a => a.Slot == slot && a.Inputs.Length > 0).Select(a => (a.Label, a.Inputs)).ToList();
                if (of.Count > 0) yield return (Loc.T(name), of);
            }
        }
    }
}
