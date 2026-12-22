// Who swings doors open by coming near: other players, villagers, residents, horses and boats say so themselves (Add).
// Where they all are is gathered at most once a frame, for every door of every lot and the windmill's, so nobody asks the
// scene tree for them (each such question makes an array and a wrapper for everyone in it).
using System.Collections.Generic;
using Godot;

namespace Hearthwick.World
{
    public static class DoorOpeners
    {
        /// <summary>A game without a screen (a dedicated host, an agent's body): nobody sees a door swing there, and nobody
        /// bumps into one either (what blocks a gateway goes by whether the gate is open, not by its angle).</summary>
        public static readonly bool Unseen = DisplayServer.GetName() == "headless";

        static readonly List<Node3D> all = new();
        static readonly List<Vector3> now = new();
        static ulong frame = ulong.MaxValue;

        /// <summary>Doors open for this one from now on (until it is freed, or Remove).</summary>
        public static void Add(Node3D who) { if (!all.Contains(who)) all.Add(who); }
        public static void Remove(Node3D who) => all.Remove(who);

        /// <summary>Where all of them are this frame.</summary>
        public static List<Vector3> Now()
        {
            ulong f = Engine.GetProcessFrames();
            if (f == frame) return now;
            frame = f;
            now.Clear();
            for (int i = all.Count - 1; i >= 0; i--)
                if (!GodotObject.IsInstanceValid(all[i])) all.RemoveAt(i);
                else if (all[i].IsInsideTree()) now.Add(all[i].GlobalPosition);
            return now;
        }
    }
}
