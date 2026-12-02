// Sizes of buildings, in metres. A tile of the building grid is WorldLayout.Tile (1.5 m).
namespace Hearthwick.Building
{
    public static class BuildingDims
    {
        public const float Tile = World.WorldLayout.Tile;
        /// <summary>From one floor's surface to the next.</summary>
        public const float StoryH = 2.8f;
        /// <summary>The ground floor's surface above the lot's ground (the foundation).</summary>
        public const float Foundation = 0.25f;
        public const float WallT = 0.24f;
        public const float SlabT = 0.2f;
        public const float DoorW = 1.0f, DoorH = 2.05f;
        public const float WindowW = 0.85f, WindowSill = 0.95f, WindowTop = 2.0f;
        public const float RoofOverhang = 0.55f;
        public const float RoofPitch = 0.75f;

        /// <summary>Floor surface height of a level above the lot's ground.</summary>
        public static float FloorY(int level) => Foundation + level * StoryH;
    }
}
