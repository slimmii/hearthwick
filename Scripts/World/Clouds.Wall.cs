// The wall of cloud round the world's end: a bank of cloud standing just outside the world's outline (and one out at sea,
// beyond where the storm throws a swimmer down), so that from anywhere in the valley or on the peaks the world ends in
// cloud and not along a straight cut. It stands where nobody gets to: on the way there the storm's mist closes in first
// (World/Storm.cs), and the wall goes into that mist like everything else. What is built here, once, from the seed's storm
// line, is a ribbon along the outline that says where its front is, how high its foot and how high it may heap; the cloud
// itself is marched through behind it by Shaders/clouds.gdshader.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.World
{
    public sealed partial class Clouds
    {
        /// <summary>The ribbon has a post about every so many metres.</summary>
        const float WallStep = 28f;
        /// <summary>How far outside the outline its front stands, and how high the cloud heaps on land and at sea.</summary>
        const float WallOut = 24f, WallHigh = 190f, SeaHigh = 105f;
        Node3D wall;

        void BuildWall()
        {
            wall = new Node3D { Name = "StormWall", Visible = false };
            AddChild(wall);
            // round the outline: a rectangle with its corners rounded off, WallOut out from the world's
            var line = new List<P2>();
            const float half = WorldLayout.HalfSize + WallOut, corner = WorldLayout.EdgeCorner + WallOut;
            float north = WorldLayout.MinZ - WallOut, south = WorldLayout.MaxZ + WallOut;
            void Side(P2 a, P2 b)
            {
                int n = Math.Max(1, (int)MathF.Round((b - a).Length / WallStep));
                for (int i = 0; i < n; i++) line.Add(a + (b - a) * (i / (float)n));
            }
            void Corner(float cx, float cz, float from)
            {
                int n = Math.Max(3, (int)MathF.Round(corner * MathF.PI * 0.5f / WallStep));
                for (int i = 0; i < n; i++)
                {
                    float a = from + MathF.PI * 0.5f * i / n;
                    line.Add(new P2(cx + MathF.Cos(a) * corner, cz + MathF.Sin(a) * corner));
                }
            }
            Side(new P2(half, north + corner), new P2(half, south - corner));
            Corner(half - corner, south - corner, 0f);
            Side(new P2(half - corner, south), new P2(-half + corner, south));
            Corner(-half + corner, south - corner, MathF.PI * 0.5f);
            Side(new P2(-half, south - corner), new P2(-half, north + corner));
            Corner(-half + corner, north + corner, MathF.PI);
            Side(new P2(-half + corner, north), new P2(half - corner, north));
            Corner(half - corner, north + corner, MathF.PI * 1.5f);
            line.Add(line[0]);
            Ribbon("Round", line, WallHigh);
            // out at sea, beyond where the storm throws one down (from the east to the west, so that it faces the coast)
            var sea = new List<P2>();
            for (float x = WorldLayout.HalfSize; x >= -WorldLayout.HalfSize; x -= WallStep)
            {
                float z = WorldLayout.CoastZ(x) + WorldLayout.OffCoast * 0.8f, last = WorldLayout.MaxZ;
                for (float q = z; q < last; q += 12f) if (!WorldLayout.Lost(x, q)) z = q;
                sea.Add(new P2(x, MathF.Min(z + 75f, last)));
            }
            // (its front runs on smoothly)
            for (int round = 0; round < 6; round++)
                for (int i = 1; i < sea.Count - 1; i++) sea[i] = new P2(sea[i].X, MathF.Max(sea[i].Z, (sea[i - 1].Z + sea[i + 1].Z) * 0.5f));
            Ribbon("Sea", sea, SeaHigh);
        }

        /// <summary>The ground a bank stands on: the world's own, or the nearest of the rim's where it stands outside.</summary>
        float Foot(P2 p)
        {
            float x = Math.Clamp(p.X, -WorldLayout.HalfSize + 4f, WorldLayout.HalfSize - 4f), z = Math.Clamp(p.Z, WorldLayout.MinZ + 4f, WorldLayout.MaxZ - 4f);
            return MathF.Max(world.HF.Height(x, z), WorldLayout.WaterLevel);
        }

        void Ribbon(string name, List<P2> line, float high)
        {
            int n = line.Count;
            bool ring = (line[0] - line[^1]).Length < 1f;
            var foot = new float[n];
            for (int i = 0; i < n; i++) foot[i] = Foot(line[i]);
            // (the foot runs level over the ground's lumps)
            var smooth = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0f; int c = 0;
                for (int k = -5; k <= 5; k++)
                {
                    int j = ring ? ((i + k) % (n - 1) + n - 1) % (n - 1) : Math.Clamp(i + k, 0, n - 1);
                    sum += foot[j]; c++;
                }
                smooth[i] = sum / c;
            }
            var v = new Vector3[n * 2]; var nrm = new Vector3[n * 2]; var uv = new Vector2[n * 2];
            var idx = new List<int>();
            for (int i = 0; i < n; i++)
            {
                var a = line[i > 0 ? i - 1 : ring ? n - 2 : 0]; var b = line[i < n - 1 ? i + 1 : ring ? 1 : n - 1];
                var along = (b - a).Normalized;
                // (the line runs so that the world is on its right: outward is the left of it)
                var outward = new Vector3(along.Z, 0f, -along.X);
                const float under = 40f;
                float lean = high * 0.3f;
                var at = new Vector3(line[i].X, smooth[i], line[i].Z);
                v[i * 2] = at - Vector3.Up * under; v[i * 2 + 1] = at + Vector3.Up * high + outward * lean;
                nrm[i * 2] = nrm[i * 2 + 1] = outward;
                uv[i * 2] = new Vector2(-under, high); uv[i * 2 + 1] = new Vector2(high, high);
                if (i < n - 1) { int k = i * 2; idx.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v;
            arrays[(int)Mesh.ArrayType.Normal] = nrm;
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            arrays[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays);
            mesh.SurfaceSetMaterial(0, mat);
            wall.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
            });
        }
    }
}
