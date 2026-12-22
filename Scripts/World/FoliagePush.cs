// Tells the foliage shader (Shaders/foliage.gdshader: hw_push0..3) who is walking through the plants, so bushes, tall
// grass and meadow grass part round them and close again behind: the player (or the horse being ridden), the camera
// (leaves open round the lens instead of filling the view) and the two nearest horses.
using Godot;
using Hearthwick.Core;
using Hearthwick.Horses;

namespace Hearthwick.World
{
    [GameFeature("foliage_push", 20)]
    public sealed partial class FoliagePush : Node, IGameFeature
    {
        const float PlayerRadius = 0.8f, HorseRadius = 1.25f, CameraRadius = 0.7f, Near = 30f;
        static readonly StringName[] Slots = { "hw_push0", "hw_push1", "hw_push2", "hw_push3" };
        GameWorld world;

        public void Init(GameWorld w) { world = w; }

        public override void _ExitTree()
        {
            foreach (var s in Slots) RenderingServer.GlobalShaderParameterSet(Names.Of(s), new Vector4());
        }

        public override void _Process(double delta)
        {
            if (world?.Player == null) return;
            var player = world.Player;
            var riding = player.Riding;
            var centre = (riding ?? player).GlobalPosition;
            Set(0, centre, riding != null ? HorseRadius : PlayerRadius);
            // the camera: its feet-level point is 0.7 m under the lens (the shader looks 0.7 m above a body's feet)
            var cam = world.Cam?.Camera;
            if (cam != null) Set(1, cam.GlobalPosition - new Vector3(0, 0.7f, 0), CameraRadius); else Clear(1);
            // the two nearest other horses
            int slot = 2;
            var horses = world.Feature<HorsesFeature>()?.Horses;
            if (horses != null)
            {
                Horse a = null, b = null; float da = Near * Near, db = Near * Near;
                foreach (var h in horses)
                {
                    if (h == riding || !IsInstanceValid(h)) continue;
                    float d = h.GlobalPosition.DistanceSquaredTo(centre);
                    if (d < da) { b = a; db = da; a = h; da = d; } else if (d < db) { b = h; db = d; }
                }
                if (a != null) Set(slot++, a.GlobalPosition, HorseRadius);
                if (b != null) Set(slot++, b.GlobalPosition, HorseRadius);
            }
            for (; slot < Slots.Length; slot++) Clear(slot);
        }

        static void Set(int i, Vector3 p, float r) => RenderingServer.GlobalShaderParameterSet(Names.Of(Slots[i]), new Vector4(p.X, p.Y, p.Z, r));
        static void Clear(int i) => RenderingServer.GlobalShaderParameterSet(Names.Of(Slots[i]), new Vector4());
    }
}
