// What follows when the ground changed (a plot is marked out, a tower begun, a town's wall): the plants and the things that stand there are
// lifted, hidden or made anew. All of that at once held the game still for a tenth of a second, and for nearly a whole one round a town. So
// in play it is done a part at a time, a few milliseconds a frame (PlotsFeature.Tick steps it); while a world is loaded, at once.
// A piece of work is an iterator: true after a part (go on if there is time), false when it has to wait for the next frame. What it does
// goes by the heights and the plots as they are, so before the ground changes again all of it has to be done: Finish.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.World
{
    public static class GroundWork
    {
        /// <summary>So many milliseconds of a frame.</summary>
        const double Budget = 2.5;
        static readonly List<IEnumerator<bool>> todo = new();
        static int next;

        public static bool Busy => todo.Count > 0;

        public static void Add(IEnumerable<bool> work)
        {
            todo.Add(work.GetEnumerator());
            if (GameWorld.Current is not { Loading: false }) Finish();
        }

        /// <summary>A frame's share of it, the pieces of work by turns.</summary>
        public static void Step()
        {
            if (todo.Count == 0) return;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int waiting = 0; waiting < todo.Count && System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds < Budget;)
            {
                if (next >= todo.Count) next = 0;
                switch (Part(todo[next]))
                {
                    case true: next++; waiting = 0; break;
                    case false: next++; waiting++; break;
                    case null: todo.RemoveAt(next); break;
                }
            }
        }

        /// <summary>All of it now.</summary>
        public static void Finish()
        {
            foreach (var w in todo)
                while (Part(w) is bool went) if (!went) System.Threading.Thread.Sleep(0);
            todo.Clear();
        }

        /// <summary>The world it was about is gone.</summary>
        public static void Forget() => todo.Clear();

        static bool? Part(IEnumerator<bool> w)
        {
            try { return w.MoveNext() ? w.Current : null; }
            catch (Exception e) { GD.PrintErr($"[ground] {e}"); return null; }
        }
    }
}
