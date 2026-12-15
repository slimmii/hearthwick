// A debug view of the farm animals, the goats, the polar bears and the dogs: run with --animal-gallery and a few of each kind (different seeds, so
// different looks) stand still in a row near (40, 38), facing the camera; the dogs in front, one of every coat, some
// sitting, lying down, sniffing or mid stride, the tame ones with their collar, and a puppy. Best with
// --disable=vegetation,decor,ambient,dogs. --animal-gallery=dogs looks at the dogs only, from close by, =bears at the
// polar bears (standing, walking, up on their hind legs, asleep; the cubs), =dolphins at a row of dolphins out at sea by
// the nearest pod (bobbing, swimming, petted and happy, mid leap; a calf).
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
            if (Args.Get("animal-gallery", "") == "dolphins") { Dolphins(plan); return; }
            var origin = new Vector2(40f, 38f);
            var rows = new (Func<int, Animal> Make, int Count, float Step)[]
            {
                (i => new Cow(), 5, 2.0f), (i => i < 4 ? new Pig { Look = i } : new Sheep(), 7, 1.5f),
                (i => i < 5 ? new Chicken() : new Duck { Duckling = i == 8, PondLevel = world.Terrain.HeightAt(origin.X, origin.Y) + 0.02f }, 9, 0.8f),
                (i => new Goat { Kid = i >= 4 }, 6, 1.5f),
                (i => new PolarBear { Cub = i >= 4 }, 6, 2.3f),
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
                    else if (a is Goat) a.Pose(i == 1 ? AnimalState.Graze : i == 2 ? AnimalState.Walk : i == 3 || i == 5 ? AnimalState.Rest : AnimalState.Idle);
                    else if (a is PolarBear) a.Pose(i == 1 ? AnimalState.Walk : i == 2 || i == 5 ? AnimalState.Rear : i == 3 ? AnimalState.Rest : AnimalState.Idle);
                    float y = a is Duck d && d.PondLevel is float lv ? lv + 0.05f : world.Terrain.HeightAt(x, z);
                    a.Position = new Vector3(x, y, z);
                    a.Rotation = new Vector3(0, -0.5f, 0);   // (front is -Z: towards the camera, turned a little)
                    a.Visible = true;
                    x -= step;
                }
                z -= r == 0 ? 2.2f : r == rows.Length - 2 ? 2.4f : 1.5f;
            }
            // the dogs: every coat (Dog.cs), in their poses
            var dogs = new (int Look, bool Pup, DogPose Pose, float Walk, bool Tame)[]
            {
                (0, false, DogPose.Stand, 0f, false), (1, false, DogPose.Sit, 0f, true), (2, false, DogPose.Stand, 4f, false), (3, false, DogPose.Sit, 0f, true),
                (4, false, DogPose.Lie, 0f, false), (5, false, DogPose.Sniff, 0f, true), (5, true, DogPose.Stand, 0f, false), (1, true, DogPose.Sit, 0f, true),
            };
            float dx = origin.X + 1.15f * (dogs.Length - 1) * 0.5f;
            for (int i = 0; i < dogs.Length; i++)
            {
                var (look, pup, pose, walk, tame) = dogs[i];
                var d = new Dog();
                AddChild(d);
                d.Setup(i, look, pup, Dog.Names[i], pup ? 0.62f : 1f);
                if (tame) d.SetOwner("someone", null);
                d.ProcessMode = ProcessModeEnum.Disabled;
                d.Position = new Vector3(dx, world.Terrain.HeightAt(dx, z), z);
                d.Yaw = -0.5f;
                d.Hold(pose, walk, tame);
                dx -= 1.15f;
            }
            float zoom = Mathf.Max(0.3f, Args.GetFloat("animal-gallery-zoom", 1f));
            camTo = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, origin.Y) + 0.5f, origin.Y - 0.3f);
            camFrom = camTo + new Vector3(0, 4.3f, -8.8f) / zoom;
            // --animal-gallery=dogs: only the dogs, from close by; =bears the polar bears
            if (Args.Get("animal-gallery", "") == "dogs")
            {
                camTo = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, z) + 0.3f, z);
                camFrom = camTo + new Vector3(0, 2.1f, -5.4f) / zoom;
            }
            if (Args.Get("animal-gallery", "") == "bears")
            {
                float bz = origin.Y + 2.4f - 2.2f - 1.5f * 2f - 2.4f;
                camTo = new Vector3(origin.X, world.Terrain.HeightAt(origin.X, bz) + 0.7f, bz);
                camFrom = camTo + new Vector3(0, 2.2f, -7.5f) / zoom;
            }
            active = true;
        }

        /// <summary>A row of dolphins out at sea by the pod nearest the spawn, in their poses, seen from a little above the water.</summary>
        void Dolphins(WorldPlan plan)
        {
            var pods = Sea.Pods(world.HF);
            if (pods.Count == 0) return;
            var spawn = WorldLayout.Spawn;
            var pod = pods[0];
            foreach (var q in pods) if ((q.At - spawn).Length < (pod.At - spawn).Length) pod = q;
            var poses = new[] { AnimalState.Idle, AnimalState.Walk, AnimalState.Rear, AnimalState.Leap, AnimalState.Idle };
            const float step = 2.6f;
            float x = pod.At.X + step * (poses.Length - 1) * 0.5f, z = pod.At.Z;
            for (int i = 0; i < poses.Length; i++)
            {
                var d = new Dolphin { Calf = i == poses.Length - 1 };
                AddChild(d);
                d.Setup(world, plan, new P2(x, z), 0.01f, 31 + i * 7);
                d.ProcessMode = ProcessModeEnum.Disabled;
                if (poses[i] == AnimalState.Leap) d.PoseLeap(0.45f); else d.Pose(poses[i]);
                float water = world.HF.WaterAt(x, z);
                d.Position = new Vector3(x, float.IsNaN(water) ? 0f : water, z);
                d.Rotation = new Vector3(0, -Mathf.Pi * 0.5f, 0);   // (side on to the camera, heading east)
                d.Visible = true;
                x -= step;
            }
            float zoom = Mathf.Max(0.3f, Args.GetFloat("animal-gallery-zoom", 1f));
            float y = world.HF.WaterAt(pod.At.X, pod.At.Z);
            camTo = new Vector3(pod.At.X, (float.IsNaN(y) ? 0f : y) + 0.4f, z);
            camFrom = camTo + new Vector3(0, 2.2f, -9f) / zoom;
            active = true;
        }

        public override void _Process(double delta)
        {
            if (active && world?.Cam != null && world.Mode == GameMode.Play) world.Cam.Shot(camFrom, camTo);
        }
    }
}
