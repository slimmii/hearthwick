// A debug view of the farm animals: run with --animal-gallery and a few of each kind (different seeds, so different
// looks) stand still in a row near (40, 38), facing the camera. Best with --disable=vegetation,decor,ambient.
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    [GameFeature("animal_gallery", 902)]
    public sealed partial class AnimalGallery : Node3D, IGameFeature
    {
        GameWorld world;
        bool active;
        Vector3 camFrom, camTo;

        public void Init(GameWorld world)
        {
            if (!Args.Has("animal-gallery")) return;
            this.world = world;
            var plan = WorldPlan.Get(world.HF);
            var origin = new Vector2(40f, 38f);
            var rows = new (Func<int, Animal> Make, int Count, float Step)[]
            {
                (i => new Cow(), 5, 2.0f), (i => i < 4 ? new Pig { Look = i } : new Sheep(), 7, 1.5f),
                (i => i < 5 ? new Chicken() : new Duck { Duckling = i == 8, PondLevel = world.Terrain.HeightAt(origin.X, origin.Y) + 0.02f }, 9, 0.8f),
            };
            float z = origin.Y + 2.4f;
            for (int r = 0; r < rows.Length; r++)
            {
                var (make, count, step) = rows[r];
                float x = origin.X + step * (count - 1) * 0.5f;
                for (int i = 0; i < count; i++)
                {
                    var a = make(i);
                    AddChild(a);
                    a.Setup(world, plan, new P2(x, z), 0.01f, 11 + i * 7 + r * 100);
                    a.ProcessMode = ProcessModeEnum.Disabled;
                    // some show their poses: grazing, lying down, mid stride
                    if (a is Cow) a.Pose(i == 1 ? AnimalState.Graze : i == 3 ? AnimalState.Rest : i == 4 ? AnimalState.Walk : AnimalState.Idle);
                    else if (a is Pig && i == 1 || a is Chicken && i == 1) a.Pose(AnimalState.Graze);
                    else if (a is Pig && i == 2 || a is Chicken && i == 3) a.Pose(AnimalState.Walk);
                    else if (a is Sheep && i > 4) a.Pose(i == 5 ? AnimalState.Graze : AnimalState.Rest);
                    float y = a is Duck d && d.PondLevel is float lv ? lv + 0.05f : world.Terrain.HeightAt(x, z);
                    a.Position = new Vector3(x, y, z);
                    a.Rotation = new Vector3(0, -0.5f, 0);   // (front is -Z: towards the camera, turned a little)
                    a.Visible = true;
                    x -= step;
                }
                z -= r == 0 ? 2.2f : 1.5f;
            }
            float zoom = Mathf.Max(0.3f, Args.GetFloat("animal-gallery-zoom", 1f));
            camTo = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, origin.Y) + 0.5f, origin.Y + 0.3f);
            camFrom = camTo + new Vector3(0, 3.6f, -7.5f) / zoom;
            active = true;
        }

        public override void _Process(double delta)
        {
            if (active && world?.Cam != null && world.Mode == GameMode.Play) world.Cam.Shot(camFrom, camTo);
        }
    }
}
