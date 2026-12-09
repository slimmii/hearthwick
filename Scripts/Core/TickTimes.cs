// What each feature's Tick costs, for world_perf (Scripts/World/WorldPerf.cs). GameWorld._Process reads On once a
// frame and only then takes the time around each Tick, so while nobody measures it costs one flag. The sums are kept
// per feature (and for the interact focus, which GameWorld works out after the ticks) until the next Start.
using System.Collections.Generic;
using System.Diagnostics;

namespace Hearthwick.Core
{
    public static class TickTimes
    {
        /// <summary>Whether the ticks are timed this frame (set by whoever measures, read once a frame).</summary>
        public static bool On;
        /// <summary>The frames timed since Start.</summary>
        public static int Frames { get; private set; }

        sealed class Acc { public long Sum, Max; }
        static readonly Dictionary<object, Acc> accs = new();

        /// <summary>Forgets what was timed and starts timing from the next frame.</summary>
        public static void Start() { accs.Clear(); Frames = 0; On = true; }
        public static void Stop() => On = false;

        /// <summary>A frame begins (GameWorld, before the ticks).</summary>
        public static void Frame() => Frames++;

        /// <summary>The time since t0 (a Stopwatch timestamp) goes to key: a feature, or a name for other work.</summary>
        public static void Add(object key, long t0)
        {
            long el = Stopwatch.GetTimestamp() - t0;
            if (!accs.TryGetValue(key, out var a)) accs[key] = a = new Acc();
            a.Sum += el;
            if (el > a.Max) a.Max = el;
        }

        /// <summary>Every key timed: its mean and its longest, in ms per frame, the dearest first.</summary>
        public static List<(object Key, double Mean, double Max)> Report()
        {
            var r = new List<(object, double, double)>();
            double toMs = 1000.0 / Stopwatch.Frequency;
            int n = System.Math.Max(1, Frames);
            foreach (var kv in accs) r.Add((kv.Key, kv.Value.Sum * toMs / n, kv.Value.Max * toMs));
            r.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            return r;
        }
    }
}
