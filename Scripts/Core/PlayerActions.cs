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
            new(One(input), label, slot, order, blocked, more);

        // (one shared array per single input: actions are made every frame, and nobody writes into Inputs)
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> ones = new();
        static string[] One(string input) => input == null ? new string[] { null } : ones.GetOrAdd(input, static i => new[] { i });

        public static PlayerAction Keys(string label, ActionSlot slot, int order, params string[] inputs) => new(inputs, label, slot, order);

        /// <summary>Key sets for Keys, made once (actions are made every frame; a params list is a new array each call).</summary>
        public static readonly string[] Wasd = { GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right },
            UpDown = { GameInput.Forward, GameInput.Back }, LeftRight = { GameInput.Left, GameInput.Right };

        public static PlayerAction Note(string text, int order = 0) => new(null, text, ActionSlot.Note, order);

        public bool Usable => Blocked == null;

        /// <summary>The text on one key cap.</summary>
        public static string CapText(string input)
        {
            // (kept: asked every frame by the HUD; dropped when the bindings or the language change)
            lock (caps)
            {
                if (capsVersion != GameInput.Version) { caps.Clear(); capsVersion = GameInput.Version; }
                if (caps.TryGetValue(input, out var c)) return c;
            }
            string t;
            if (input.StartsWith('=')) t = input[1..];
            else
            {
                string k = GameInput.KeyName(input);
                t = k switch { "Escape" => "Esc", "Space" => Loc.T("Space"), "PageUp" => "PgUp", "PageDown" => "PgDn", "Kp Enter" => "Enter", _ => k };
            }
            lock (caps) caps[input] = t;
            return t;
        }

        static readonly Dictionary<string, string> caps = new();
        static int capsVersion = -1;

        /// <summary>Shows the same as `o` (the same caps, text, slot, reason): what the HUD redraws on. Key caps that
        /// change with the bindings or the language are the HUD's to watch (GameInput.Version).</summary>
        public bool Same(in PlayerAction o)
        {
            if (Slot != o.Slot || More != o.More || Label != o.Label || Blocked != o.Blocked) return false;
            if (ReferenceEquals(Inputs, o.Inputs)) return true;
            if (Inputs.Length != o.Inputs.Length) return false;
            for (int i = 0; i < Inputs.Length; i++) if (Inputs[i] != o.Inputs[i]) return false;
            return true;
        }

        public string Caps => string.Join(" ", Inputs.Select(CapText));


        public override string ToString() => Inputs.Length == 0 ? Label : $"[{Caps}] {Label}" + (Blocked != null ? $" (not now: {Blocked})" : "");
    }

    /// <summary>Something that says what keys do here and now: a feature, the thing in focus, the thing being ridden. Asked
    /// once a frame (keep it cheap: cache what costs, and make no garbage).</summary>
    public interface IActionSource
    {
        /// <summary>Adds what its keys do now to `into` (a list the caller keeps: no iterator per source and frame).</summary>
        void Actions(GameWorld w, List<PlayerAction> into);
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
            Collect(w, list);
            return list;
        }

        /// <summary>Collect into a list of the caller's (emptied first): the HUD asks every frame and keeps its list.</summary>
        public static void Collect(GameWorld w, List<PlayerAction> list)
        {
            list.Clear();
            if (w == null || !w.Ready || w.Mode != GameMode.Play || w.Player == null) return;
            asked.Clear();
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
            // by slot then order, a stable sort (an insertion sort: a source's own order within one Order value stays; a few
            // dozen actions, and no garbage)
            for (int i = 1; i < list.Count; i++)
            {
                var a = list[i];
                int j = i - 1;
                while (j >= 0 && After(list[j], a)) { list[j + 1] = list[j]; j--; }
                list[j + 1] = a;
            }
        }

        static bool After(in PlayerAction x, in PlayerAction y) => x.Slot != y.Slot ? x.Slot > y.Slot : x.Order > y.Order;

        static void Ask(object o, GameWorld w, List<PlayerAction> into)
        {
            if (o is not IActionSource s || !asked.Add(o)) return;
            try { s.Actions(w, into); }
            catch (Exception e) { GD.PrintErr($"[actions] {o.GetType().Name}: {e.Message}"); }
        }
    }
}
