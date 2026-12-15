// What the player can do right now. Every feature with keys says what they do here and now (IActionSource), and the HUD
// (UI/Hud.cs: the action bar, the strip of keys, the marker over what the interact key would use), the MCP and the agents
// read the one list (PlayerActions.Collect). Nobody hand-writes HUD lines: a new key is an action its feature yields.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hearthwick.Core
{
    /// <summary>Where an action shows. Focus: on the thing the interact key would use (the bar, first). Context: what the
    /// situation offers (the bar). Move: how one moves in the present state, riding, climbing, swimming (the strip, in place of
    /// the global keys). Global: keys that work about anywhere (the strip). Note: a line of text over the bar ("Next stop:
    /// Crowcross").</summary>
    public enum ActionSlot { Focus, Context, Move, Global, Note }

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
        public PlayerAction(string[] inputs, string label, ActionSlot slot, int order = 0, string blocked = null, bool more = false)
        {
            Inputs = inputs ?? Array.Empty<string>(); Label = label; Slot = slot; Order = order; Blocked = blocked; More = more;
        }

        public static PlayerAction Key(string input, string label, ActionSlot slot = ActionSlot.Context, int order = 0, string blocked = null, bool more = false) =>
            new(new[] { input }, label, slot, order, blocked, more);

        public static PlayerAction Keys(string label, ActionSlot slot, int order, params string[] inputs) => new(inputs, label, slot, order);

        public static PlayerAction Note(string text, int order = 0) => new(null, text, ActionSlot.Note, order);

        public bool Usable => Blocked == null;

        /// <summary>The text on one key cap.</summary>
        public static string CapText(string input)
        {
            if (input.StartsWith('=')) return input[1..];
            string k = GameInput.KeyName(input);
            return k switch { "Escape" => "Esc", "Space" => Loc.T("Space"), "PageUp" => "PgUp", "PageDown" => "PgDn", "Kp Enter" => "Enter", _ => k };
        }

        public string Caps => string.Join(" ", Inputs.Select(CapText));

        /// <summary>The fingerprint the HUD redraws on.</summary>
        public string Sig => $"{(int)Slot}|{Caps}|{Label}|{Blocked}|{More}";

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

        /// <summary>Everything the player can do now, by slot then order. Empty outside play.</summary>
        public static List<PlayerAction> Collect(GameWorld w)
        {
            var list = new List<PlayerAction>();
            if (w == null || !w.Ready || w.Mode != GameMode.Play || w.Player == null) return list;
            asked.Clear();
            // in an animal (Hopping/): its keys are all the player has
            if (w.Player.Spirit != null && w.Feature<Hopping.HopFeature>() is Hopping.HopFeature hop)
            {
                Ask(hop, w, list);
                return list.Select((a, i) => (a, i)).OrderBy(t => (int)t.a.Slot).ThenBy(t => t.a.Order).ThenBy(t => t.i).Select(t => t.a).ToList();
            }
            if (w.Focus is IInteractable f)
            {
                string prompt = null;
                try { prompt = f.InteractPrompt; } catch (Exception e) { GD.PrintErr($"[actions] prompt: {e.Message}"); }
                if (!string.IsNullOrEmpty(prompt)) list.Add(PlayerAction.Key(GameInput.Interact, prompt, ActionSlot.Focus, -100));
                Ask(f, w, list);
            }
            Ask(w.Player.Riding, w, list);
            foreach (var feat in w.Features) Ask(feat, w, list);
            Ask(Own, w, list);
            // (a stable sort: a source's own order within one Order value stays)
            return list.Select((a, i) => (a, i)).OrderBy(t => (int)t.a.Slot).ThenBy(t => t.a.Order).ThenBy(t => t.i).Select(t => t.a).ToList();
        }

        static void Ask(object o, GameWorld w, List<PlayerAction> into)
        {
            if (o is not IActionSource s || !asked.Add(o)) return;
            try { into.AddRange(s.Actions(w)); }
            catch (Exception e) { GD.PrintErr($"[actions] {o.GetType().Name}: {e.Message}"); }
        }
    }
}
