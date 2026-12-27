// The walls of the dwarves' castle are shells: one bumps into their faces, and there is room inside (the throne's arms are 16 m
// wide). Nobody belongs in there, and nobody walks in; but what is put down somewhere (a horse that was whistled for, a rider who
// gets off) must not end up there, and who does all the same has to get out again: PlayerCharacter.Wedge.cs, HorsesFeature.
using Godot;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;

namespace Hearthwick.World
{
    public static class Hollow
    {
        const uint Walls = Terrain.LayerWorld | Terrain.LayerBuilding;

        /// <summary>Is p shut in within a wall of the castle: over its footprint, with stone over it and on every side? (Rays: not
        /// for every frame.)</summary>
        public static bool Holds(GameWorld w, Vector3 p)
        {
            if (w?.Terrain == null || HoldPlan.Current?.Within(p.X, p.Z) != true || Caves.Caverns.InHalls(p.X, p.Y + 0.5f, p.Z)) return false;
            var space = w.GetWorld3D().DirectSpaceState;
            var from = p + Vector3.Up;
            if (OpenSky(space, from)) return false;
            for (int k = 0; k < 8; k++)
                if (!Rays.Hit(space, from, from + new Vector3(Mathf.Cos(k * Mathf.Pi / 4f), 0f, Mathf.Sin(k * Mathf.Pi / 4f)) * 45f, Walls, out _)) return false;
            return true;
        }

        /// <summary>Nothing built over a point: no roof, no vault, no inside of a wall.</summary>
        public static bool OpenSky(PhysicsDirectSpaceState3D space, Vector3 from) => !Rays.Hit(space, from, from + Vector3.Up * 60f, Walls, out _);
    }
}
