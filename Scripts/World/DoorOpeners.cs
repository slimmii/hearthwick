// Who swings doors open as they come near (remote players, residents, villagers, horses: the nodes in the group
// "door_openers"). The group is asked once a frame for the whole world and the positions are kept in a list that is
// reused, so the lots and the windmill do not each make a Godot array, a StringName and an enumerator per door.
using System.Collections.Generic;
using Godot;

namespace Hearthwick.World
{
    public static class DoorOpeners
    {
        static readonly StringName Group = "door_openers";
        static readonly List<Vector3> positions = new();
        static ulong frame = ulong.MaxValue;

        /// <summary>A headless game (a dedicated host, an agent's body) draws nothing: a door's angle is only for the eye
        /// (doors have no collision; gates are shut or open by their shape, not by their angle), so they are not swung there.</summary>
        public static readonly bool Headless = DisplayServer.GetName() == "headless";

        /// <summary>Where every door opener stands this frame (asked of the tree at most once a frame).</summary>
        public static List<Vector3> Positions(SceneTree tree)
        {
            ulong now = Engine.GetProcessFrames();
            if (now == frame) return positions;
            frame = now;
            positions.Clear();
            var nodes = tree.GetNodesInGroup(Group);
            for (int i = 0, n = nodes.Count; i < n; i++)
                if (nodes[i] is Node3D c) positions.Add(c.GlobalPosition);
            // (freed now rather than left to the finalizer: Array<T> is a view of an Array, which holds the native one)
            ((Godot.Collections.Array)nodes).Dispose();
            return positions;
        }
    }
}
