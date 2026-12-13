// The wall of cloud round the world's end: banks of cumulus standing on the ground just outside the world's outline
// (and a lower bank out at sea, beyond where the storm throws a swimmer down), so that from anywhere in the valley or
// on the peaks the world ends in cloud and not along a straight cut. They stand where nobody gets to: on the way there
// the storm's mist closes in first (World/Storm.cs), and the clouds go into that mist like everything else. Built
// once, from the seed's storm line; lit with the other clouds.
using System;
using Godot;

namespace Hearthwick.World
{
    public sealed partial class Clouds
    {
        const int WallVariants = 6;
        /// <summary>One bank about every so many metres along the outline, in each of its rows.</summary>
        const float WallStep = 62f;
        Node3D wall;

        void BuildWall(Random rng)
        {
            var hf = world.HF;
            var meshes = new ArrayMesh[WallVariants];
            for (int i = 0; i < WallVariants; i++) meshes[i] = BuildCloud(rng, 0.3f * i / (WallVariants - 1), coarse: true);
            wall = new Node3D { Name = "StormWall" };
            AddChild(wall);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            int count = 0;
            void Bank(float x, float z, float y, float size, float flat, float yaw)
            {
                var node = new MeshInstance3D
                {
                    Name = "Bank" + count, Mesh = meshes[count % WallVariants],
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                };
                node.Transform = new Transform3D(new Basis(Vector3.Up, yaw).Scaled(new Vector3(size, size * flat, size)), new Vector3(x, y - size * flat * 0.14f, z));
                wall.AddChild(node);
                count++;
            }
            // (the ground under a bank: the world's own where it stands in it, the rim's nearest ground where it stands outside)
            float Ground(float x, float z)
            {
                float cx = Math.Clamp(x, -WorldLayout.HalfSize + 4f, WorldLayout.HalfSize - 4f), cz = Math.Clamp(z, WorldLayout.MinZ + 4f, WorldLayout.HalfSize - 4f);
                return MathF.Max(hf.Height(cx, cz), WorldLayout.WaterLevel);
            }
            // a jittered grid over the world and a margin round it: a point of it in a band along the outline is a bank
            const float margin = 200f;
            for (float gz = WorldLayout.MinZ - margin; gz < WorldLayout.HalfSize + margin; gz += WallStep)
                for (float gx = -WorldLayout.HalfSize - margin; gx < WorldLayout.HalfSize + margin; gx += WallStep)
                {
                    float x = gx + R(0.1f, 0.9f) * WallStep, z = gz + R(0.1f, 0.9f) * WallStep;
                    float u = R(0f, 1f), v = R(0f, 1f), w = R(0f, 1f);
                    float d = WorldLayout.EdgeDist(x, z);
                    // along the outline: which way it runs here (the bank lies along it)
                    var n = new P2(WorldLayout.EdgeDist(x + 4f, z) - WorldLayout.EdgeDist(x - 4f, z), WorldLayout.EdgeDist(x, z + 4f) - WorldLayout.EdgeDist(x, z - 4f));
                    float along = n.Length > 1e-4f ? MathF.Atan2(n.X, n.Z) : 0f;
                    // two rows on and outside the outline: the nearer one lower, the one behind it bigger
                    if (d > -65f && d <= -20f) Bank(x, z, Ground(x, z), 55f + 25f * u, 0.75f + 0.3f * v, along + (w - 0.5f) * 0.5f);
                    else if (d > -150f && d <= -85f) Bank(x, z, Ground(x, z) - 8f, 85f + 35f * u, 0.8f + 0.35f * v, along + (w - 0.5f) * 0.7f);
                    // out at sea: a low bank beyond where the mist throws a swimmer down, a higher one behind it
                    float off = z - WorldLayout.CoastZ(x) - WorldLayout.OffCoast * 1.25f;
                    if (d > 30f && off > 70f && off <= 130f) Bank(x, z, WorldLayout.WaterLevel, 60f + 25f * u, 0.45f + 0.2f * v, (w - 0.5f) * 0.6f);
                    else if (d > 30f && off > 150f && off <= 215f) Bank(x, z, WorldLayout.WaterLevel - 4f, 85f + 30f * u, 0.55f + 0.25f * v, (w - 0.5f) * 0.6f);
                }
            GD.Print($"[clouds] the wall round the world's end: {count} banks");
        }
    }
}
