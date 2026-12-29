// The extension point of the game. A feature is a class marked [GameFeature] that implements IGameFeature: the world
// finds it by reflection, creates it once per world and calls it at the right moments (init, every frame, new game,
// save / load, MCP tools). Adding a feature means adding one file; nothing else needs to change. When the class is a
// Node it is added to the world's tree, so it can own nodes, timers and _Process.
//
// Order (lower first) decides the init order: 0..99 world dressing (sky, vegetation), 100..199 places (lots, building),
// 200..299 creatures (horses, villagers), 300+ systems that use the others.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Godot;

namespace Hearthwick.Core
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class GameFeatureAttribute : Attribute
    {
        public readonly string Id;
        public readonly int Order;
        public GameFeatureAttribute(string id, int order = 500) { Id = id; Order = order; }
    }

    public interface IGameFeature
    {
        /// <summary>The world exists (terrain, player); create nodes and register interactables.</summary>
        void Init(GameWorld world);
        /// <summary>A fresh game (no save): set up the starting state.</summary>
        void NewGame() { }
        /// <summary>This feature's part of the save file (null: nothing to save).</summary>
        JsonNode Save() => null;
        /// <summary>Restore what Save returned (called after Init, instead of NewGame).</summary>
        void Load(JsonNode data) { }
        /// <summary>The same as Load (data) or NewGame (null) in parts, for the loading screen to draw between them: how much of it is
        /// done (0..1) after each. Whoever takes more than a few hundredths of a second over it writes this one, and has the other two
        /// run through it. Between two parts nothing of the world runs.</summary>
        IEnumerable<float> Loading(JsonNode data)
        {
            if (data != null) Load(data); else NewGame();
            yield return 1f;
        }
        /// <summary>Every frame while playing (also in build mode; not while paused).</summary>
        void Tick(double dt) { }
        /// <summary>Add MCP tools for this feature (the server's tool list is built from every feature).</summary>
        void RegisterMcp(Mcp.McpRegistry registry) { }
    }

    public static class FeatureCatalog
    {
        public sealed record Entry(string Id, int Order, Type Type);

        static List<Entry> entries;

        /// <summary>Every [GameFeature] class of the assembly, in init order.</summary>
        public static IReadOnlyList<Entry> All
        {
            get
            {
                if (entries != null) return entries;
                entries = new List<Entry>();
                foreach (var t in Assembly.GetExecutingAssembly().GetTypes())
                {
                    var a = t.GetCustomAttribute<GameFeatureAttribute>();
                    if (a == null || t.IsAbstract || !typeof(IGameFeature).IsAssignableFrom(t)) continue;
                    entries.Add(new Entry(a.Id, a.Order, t));
                }
                entries = entries.OrderBy(e => e.Order).ThenBy(e => e.Id).ToList();
                return entries;
            }
        }

        /// <summary>Feature ids turned off with --disable=a,b (for testing one thing at a time).</summary>
        public static HashSet<string> Disabled
        {
            get
            {
                var d = new HashSet<string>((Args.Get("disable", "") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries));
                // (an agent's game has no window: what is only for the eye is left out)
                if (Agents.AgentMode.Active || Net.Dedicated.Active) d.UnionWith(Agents.AgentMode.Unneeded);
                return d;
            }
        }
    }

    /// <summary>Something a villager or a resident said (Events.Spoke): who (their body), their name, what.</summary>
    public readonly record struct Speech(Node3D Who, string Name, string Text)
    {
        /// <summary>What was said, and by whom, in this game's language (null: as Text and Name).</summary>
        public string Shown { get; init; }
        public string Called { get; init; }
        /// <summary>Said to this game's player, not in passing: it goes into their chat too.</summary>
        public bool ToYou { get; init; }
    }

    /// <summary>Whom this game's player spoke to last (or gave something): what they say in the next moments is the answer. The
    /// words of a villager come from the game that walks them, which does not say to whom.</summary>
    public static class Conversation
    {
        const ulong Lasts = 8000;   // ms
        static ulong with, until;

        public static void Start(Node3D who) { with = who.GetInstanceId(); until = Time.GetTicksMsec() + Lasts; }
        public static bool With(Node3D who) => who.GetInstanceId() == with && Time.GetTicksMsec() < until;
    }

    /// <summary>A tiny publish / subscribe hub so features can react to each other without references.</summary>
    public static class Events
    {
        static readonly Dictionary<string, List<Action<object>>> subs = new();

        public static void On(string name, Action<object> handler)
        {
            if (!subs.TryGetValue(name, out var l)) subs[name] = l = new List<Action<object>>();
            l.Add(handler);
        }

        public static void Off(string name, Action<object> handler)
        {
            if (subs.TryGetValue(name, out var l)) l.Remove(handler);
        }

        public static void Emit(string name, object payload = null)
        {
            if (!subs.TryGetValue(name, out var l)) return;
            foreach (var h in l.ToArray())
            {
                try { h(payload); }
                catch (Exception e) { GD.PrintErr($"[events] {name}: {e}"); }
            }
        }

        public static void Clear() => subs.Clear();

        // well-known event names
        public const string ModeChanged = "mode_changed";          // GameMode
        public const string LotChanged = "lot_changed";            // Building.Lot
        public const string LotBuilt = "lot_built";                // Building.LotNode (an edit made while one plays now stands there: LotNode.RebuildSoon)
        public const string Mounted = "mounted";                   // Horses.Horse
        public const string Dismounted = "dismounted";             // Horses.Horse
        public const string AppearanceChanged = "appearance_changed";
        public const string HourChanged = "hour_changed";          // int hour
        public const string Toast = "toast";                       // string message
        public const string GroundChanged = "ground_changed";      // World.GroundChange (a plot's pad came or went)
        public const string Splash = "splash";                     // Player.WaterSplash (the player landed in / hopped out of water)
        public const string PlotAdded = "plot_added";              // World.LotSite (the player marked out a plot; before its LotChanged)
        public const string PlotRemoved = "plot_removed";          // World.LotSite (the player took a plot away)
        public const string GateChanged = "gate_changed";          // Building.GateChange (a gate was opened or shut)
        public const string Spoke = "spoke";                       // Core.Speech (a villager or a resident said something, in this game)
    }
}
