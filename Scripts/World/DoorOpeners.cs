// Who swings doors open as they come near: remote players, residents, villagers and horses say so themselves (Add),
// and their positions are gathered once a frame for the whole world into a list that is reused, so the lots and the
// windmill ask nothing of the scene tree per door (a group query makes a Godot array and its wrappers every time).
using System.Collections.Generic;
using Godot;

namespace Hearthwick.World
{
    public static class DoorOpeners
    {
        static readonly List<Node3D> openers = new();
        static readonly List<Vector3> positions = new();
        static ulong frame = ulong.MaxValue;

        /// <summary>A headless game (a dedicated host, an agent's body) draws nothing: a door's angle is only for the eye
        /// (doors have no collision; gates are shut or open by their shape, not by their angle), so they are not swung there.</summary>
        public static readonly bool Headless = DisplayServer.GetName() == "headless";

        /// <summary>Doors open for this one from now on (until it is freed, or Remove).</summary>
        public static void Add(Node3D who) { if (!openers.Contains(who)) openers.Add(who); }

        public static void Remove(Node3D who) => openers.Remove(who);

        /// <summary>Where every door opener in the tree stands this frame (gathered at most once a frame).</summary>
        public static List<Vector3> Positions()
        {
            ulong now = Engine.GetProcessFrames();
            if (now == frame) return positions;
            frame = now;
            positions.Clear();
            for (int i = openers.Count - 1; i >= 0; i--)
            {
                var n = openers[i];
                if (!GodotObject.IsInstanceValid(n)) { openers.RemoveAt(i); continue; }
                if (n.IsInsideTree()) positions.Add(n.GlobalPosition);
            }
            return positions;
        }
    }
}
