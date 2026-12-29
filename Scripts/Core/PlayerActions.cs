// What the player can do right now. Every feature with keys says what they do here and now (IActionSource), and the HUD
// (UI/Hud.cs: the action bar, the dock of pages, the wheel of deeds, the keys of moving about), the pause menu, the MCP and
// the agents read the one list (PlayerActions.Collect). Nobody hand-writes HUD lines: a new key is an action its feature
// yields, and its slot says where it shows.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Core
{
    /// <summary>Where an action shows. Focus: on the thing the interact key would use (the bar, first). Context: what the
    /// situation offers (the bar). Move: how one moves in the present state, riding, climbing, swimming (the keys, bottom left,
    /// for a while when the state begins). Page: opens a page (a button of the dock, bottom right, and of the pause menu; give
    /// it an Icon). Deed: something one can do about anywhere (the wheel, Tab; give it an Icon). Global: the basics (walking,
    /// the camera), only in the list of keys (F1). Note: a line of text over the bar ("Next stop: Crowcross").</summary>
    public enum ActionSlot { Focus, Context, Move, Page, Deed, Global, Note }

    public readonly struct PlayerAction
    {
        /// <summary>GameInput actions, shown as one key cap each; one starting with '=' is a cap with that text ("=Right-drag").</summary>
        public readonly string[] Inputs;
        public readonly string Label;
        public readonly ActionSlot Slot;
        /// <summary>Within a slot, lower first.</summary>
        public readonly int Order;
        /// <summary>Why it cannot be done now (shown greyed, with the reason in the bar); null: it can.</summary>
        public readonly string Blocked;
        /// <summary>Only in the long list (F1, and the first seconds of a game): the basics everyone learns once.</summary>
        public readonly bool More;
        /// <summary>What the action bar calls it, where the thing's name already stands over the bar ("Treat" for "Give Biscuit a
        /// treat"); null: the label. The label stays whole: the MCP and the agents read that.</summary>
        public string Short { get; init; }
        /// <summary>Whom or what a Short action is about (the same name as its InteractTitle): under another thing's name the
        /// bar says the whole label. Null: about the thing in focus.</summary>
        public string About { get; init; }
        /// <summary>Its icon (UI/Icons.cs), in the dock, the wheel and the menu.</summary>
        public string Icon { get; init; }
        /// <summary>How many new things there are to see behind it (a page's button gets a dot with it); 0: none.</summary>
        public int News { get; init; }
        public PlayerAction(string[] inputs, string label, ActionSlot slot, int order = 0, string blocked = null, bool more = false)
        {
            Inputs = inputs ?? Array.Empty<string>(); Label = label; Slot = slot; Order = order; Blocked = blocked; More = more;
            Short = About = Icon = null; News = 0;
        }

        public static PlayerAction Key(string input, string label, ActionSlot slot = ActionSlot.Context, int order = 0, string blocked = null, bool more = false) =>
            new(new[] { input }, label, slot, order, blocked, more);

        public static PlayerAction Keys(string label, ActionSlot slot, int order, params string[] inputs) => new(inputs, label, slot, order);

        public static PlayerAction Note(string text, int order = 0) => new(null, text, ActionSlot.Note, order);

        /// <summary>A page of the game: a button in the dock and the pause menu.</summary>
        public static PlayerAction Page(string input, string label, string icon, int order, string blocked = null, int news = 0) =>
            new(new[] { input }, label, ActionSlot.Page, order, blocked) { Icon = icon, News = news };

        /// <summary>Something one can do about anywhere: a place on the wheel.</summary>
        public static PlayerAction Deed(string input, string label, string icon, int order, string blocked = null) =>
            new(new[] { input }, label, ActionSlot.Deed, order, blocked) { Icon = icon };

        public bool Usable => Blocked == null;

        /// <summary>The text on one key cap.</summary>
        public static string CapText(string input)
        {
            if (input.StartsWith('=')) return input[1..];
            string k = GameInput.KeyName(input);
            return k switch { "Escape" => "Esc", "Space" => Loc.T("Space"), "PageUp" => "PgUp", "PageDown" => "PgDn", "Kp Enter" => "Enter", _ => k };
        }

        public string Caps => string.Join(" ", Inputs.Select(CapText));

        /// <summary>The fingerprint of how these actions look: what shows them is made anew when it changes. (Asked every frame,
        /// so a number and no text.)</summary>
        public static int Sig(IReadOnlyList<PlayerAction> acts, object with = null)
        {
            var h = new HashCode();
            h.Add(with);
            foreach (var a in acts)
            {
                h.Add((int)a.Slot);
                foreach (var i in a.Inputs) h.Add(CapText(i));
                h.Add(a.Label); h.Add(a.Short); h.Add(a.About); h.Add(a.Blocked); h.Add(a.More); h.Add(a.News);
            }
            return h.ToHashCode();
        }

        public override string ToString() => Inputs.Length == 0 ? Label : $"[{Caps}] {Label}" + (Blocked != null ? $" (not now: {Blocked})" : "");
    }

    /// <summary>Something that says what keys do here and now: a feature, the thing in focus, the thing being ridden. Asked
    /// once a frame (keep it cheap: cache what costs).</summary>
    public interface IActionSource
    {
        IEnumerable<PlayerAction> Actions(GameWorld w);
    }

    public static class PlayerActions
    {
        /// <summary>The player's own states (walking, swimming, climbing, a ladder): Player/PlayerMoves.cs.</summary>
        public static readonly IActionSource Own = new Player.PlayerMoves();

        static readonly HashSet<object> asked = new(ReferenceEqualityComparer.Instance);

        /// <summary>Everything the player can do now, by slot then order. Empty outside play.
        /// into: a list to put them in (what is in it goes), for who asks every frame; none: a new one.</summary>
        public static List<PlayerAction> Collect(GameWorld w, List<PlayerAction> into = null)
        {
            var list = into ?? new List<PlayerAction>(48);
            list.Clear();
            if (w == null || !w.Ready || w.Mode != GameMode.Play || w.Player == null) return list;
            asked.Clear();
            // in an animal (Hopping/): its keys are all the player has
            if (w.Player.Spirit != null && w.Feature<Hopping.HopFeature>() is Hopping.HopFeature hop)
            {
                Ask(hop, w, list);
                return Sorted(list);
            }
            if (w.Focus is IInteractable f)
            {
                string prompt = null;
                try { prompt = f.InteractPrompt; } catch (Exception e) { GD.PrintErr($"[actions] prompt: {e.Message}"); }
                if (!string.IsNullOrEmpty(prompt)) list.Add(PlayerAction.Key(GameInput.Interact, prompt, ActionSlot.Focus, -100) with { Short = f.InteractVerb });
                Ask(f, w, list);
            }
            Ask(w.Player.Riding, w, list);
            foreach (var feat in w.Features) Ask(feat, w, list);
            Ask(Own, w, list);
            return Sorted(list);
        }

        /// <summary>By slot, then by Order; a source's own order within one Order value stays. (Each goes back past those that
        /// come after it: there are a few dozen, most of them in place already, and it leaves no garbage every frame.)</summary>
        static List<PlayerAction> Sorted(List<PlayerAction> list)
        {
            for (int i = 1; i < list.Count; i++)
            {
                var a = list[i];
                int j = i;
                for (; j > 0 && (list[j - 1].Slot > a.Slot || (list[j - 1].Slot == a.Slot && list[j - 1].Order > a.Order)); j--) list[j] = list[j - 1];
                list[j] = a;
            }
            return list;
        }

        static void Ask(object o, GameWorld w, List<PlayerAction> into)
        {
            if (o is not IActionSource s || !asked.Add(o)) return;
            try { into.AddRange(s.Actions(w)); }
            catch (Exception e) { GD.PrintErr($"[actions] {o.GetType().Name}: {e.Message}"); }
        }
    }
}
