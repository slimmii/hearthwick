// The wall of cloud round the world's end: banks of cumulus standing on the ground just outside the world's outline
// (and a lower bank out at sea, beyond where the storm throws a swimmer down), so that from anywhere in the valley or
// on the peaks the world ends in cloud and not along a straight cut. They stand where nobody gets to: on the way there
// the storm's mist closes in first (World/Storm.cs), and the clouds go into that mist like everything else. Built
// once, from the seed's storm line; lit with the other clouds. Nothing of a bank changes once it stands, so the banks
// are merged into a few dozen meshes, a stretch of the wall each (BuildWall), drawn exactly as one instance per bank was.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.World
{
    public sealed partial class Clouds
    {
        const int WallVariants = 6;
        /// <summary>One bank about every so many metres along the outline, in each of its rows.</summary>
        const float WallStep = 62f;

        /// <summary>A bank of the wall: which of the wall's clouds it is, where it stands (scaled and turned) and which way
        /// is out of the world there.</summary>
        readonly record struct WallBank(Transform3D Xf, int Variant, Vector3 Outward);

        /// <summary>The banks are merged into stretches of the wall, each one mesh (one draw call, culled as a whole), never
        /// more banks than fit under 16-bit indices.</summary>
        const int StretchVertices = 65535;
        /// <summary>A stretch is the banks standing in a square of the ground this wide (m): small enough that the frustum
        /// drops most of what is out of sight (bigger ones draw more triangles for fewer draw calls).</summary>
        const float StretchCell = 256f;

        static readonly StringName WallXfP = "wall_xf";

        /// <summary>Where the wall's banks stand, from the seed's storm line (the rng follows on from the clouds' shapes).</summary>
        List<WallBank> WallBanks(Random rng)
        {
            var hf = world.HF;
            var banks = new List<WallBank>();
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Bank(float x, float z, float y, float size, float flat, float yaw, P2 n)
            {
                var xf = new Transform3D(new Basis(Vector3.Up, yaw).Scaled(new Vector3(size, size * flat, size)), new Vector3(x, y - size * flat * 0.14f, z));
                var outward = n.Length > 1e-4f ? new Vector3(-n.X, 0f, -n.Z).Normalized() : Vector3.Zero;
                banks.Add(new WallBank(xf, banks.Count % WallVariants, outward));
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
                    if (d > -65f && d <= -20f) Bank(x, z, Ground(x, z), 55f + 25f * u, 0.75f + 0.3f * v, along + (w - 0.5f) * 0.5f, n);
                    else if (d > -150f && d <= -85f) Bank(x, z, Ground(x, z) - 8f, 85f + 35f * u, 0.8f + 0.35f * v, along + (w - 0.5f) * 0.7f, n);
                    // out at sea: a low bank beyond where the mist throws a swimmer down, a higher one behind it
                    float off = z - WorldLayout.CoastZ(x) - WorldLayout.OffCoast * 1.25f;
                    if (d > 30f && off > 70f && off <= 130f) Bank(x, z, WorldLayout.WaterLevel, 60f + 25f * u, 0.45f + 0.2f * v, (w - 0.5f) * 0.6f, n);
                    else if (d > 30f && off > 150f && off <= 215f) Bank(x, z, WorldLayout.WaterLevel - 4f, 85f + 30f * u, 0.55f + 0.25f * v, (w - 0.5f) * 0.6f, n);
                }
            return banks;
        }

        /// <summary>Stands the banks (variants: the wall's clouds, BuildCloud coarse) as a few meshes, each a stretch of the
        /// wall: the banks' vertices stay in their own model space (the shader's noise and lighting go by it), with the
        /// bank's number in UV.x, and the shader puts each where it stands from wall_xf, a texture of the banks' transforms.
        /// So it is the picture of one instance per bank, in a draw call per stretch that the frustum still drops.</summary>
        void BuildWall(List<WallBank> banks, ReadOnlySpan<CloudGeometry> variants)
        {
            // each cloud with only the vertices its triangles use (a puff's vertices buried in another are dropped)
            var clouds = new CloudGeometry[WallVariants];
            var boxes = new Aabb[WallVariants];
            for (int k = 0; k < WallVariants; k++)
            {
                var g = variants[k];
                var map = new int[g.V.Length];
                Array.Fill(map, -1);
                var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>();
                var I = new int[g.I.Length];
                for (int t = 0; t < g.I.Length; t++)
                {
                    int i = g.I[t];
                    if (map[i] < 0) { map[i] = V.Count; V.Add(g.V[i]); N.Add(g.N[i]); C.Add(g.C[i]); }
                    I[t] = map[i];
                }
                clouds[k] = new CloudGeometry(V.ToArray(), N.ToArray(), C.ToArray(), I);
                var box = new Aabb(V[0], Vector3.Zero);
                foreach (var p in V) box = box.Expand(p);
                boxes[k] = box;
            }
            // the banks' transforms, a column per bank: three rows of the transform, three of its normal matrix
            // (the inverse transpose, as the engine takes it for a scaled instance)
            var xf = new float[banks.Count * 6 * 4];
            void Put(int bank, int row, Vector3 r, float w)
            {
                int o = (row * banks.Count + bank) * 4;
                xf[o] = r.X; xf[o + 1] = r.Y; xf[o + 2] = r.Z; xf[o + 3] = w;
            }
            for (int b = 0; b < banks.Count; b++)
            {
                var t = banks[b].Xf;
                var nm = t.Basis.Inverse().Transposed();
                Put(b, 0, t.Basis.Row0, t.Origin.X); Put(b, 1, t.Basis.Row1, t.Origin.Y); Put(b, 2, t.Basis.Row2, t.Origin.Z);
                Put(b, 3, nm.Row0, 0f); Put(b, 4, nm.Row1, 0f); Put(b, 5, nm.Row2, 0f);
            }
            var image = Image.CreateFromData(banks.Count, 6, false, Image.Format.Rgbaf, System.Runtime.InteropServices.MemoryMarshal.AsBytes(xf.AsSpan()).ToArray());
            mat.SetShaderParameter(WallXfP, ImageTexture.CreateFromImage(image));

            // the stretches: the banks by square of the ground they stand in (so a stretch is compact and the frustum
            // drops what is behind the camera), in turn round the world's middle, cut where the next would not fit
            var mid = new Vector2(0f, (WorldLayout.MinZ + WorldLayout.HalfSize) * 0.5f);
            var round = new List<int>(banks.Count);
            for (int b = 0; b < banks.Count; b++) round.Add(b);
            float Angle(int b) => MathF.Atan2(banks[b].Xf.Origin.Z - mid.Y, banks[b].Xf.Origin.X - mid.X);
            long Cell(int b) => ((long)MathF.Floor(banks[b].Xf.Origin.X / StretchCell) << 32) ^ (uint)(int)MathF.Floor(banks[b].Xf.Origin.Z / StretchCell);
            float CellAngle(int b) => MathF.Atan2((MathF.Floor(banks[b].Xf.Origin.Z / StretchCell) + 0.5f) * StretchCell - mid.Y,
                (MathF.Floor(banks[b].Xf.Origin.X / StretchCell) + 0.5f) * StretchCell - mid.X);
            round.Sort((a, b) => Cell(a) == Cell(b) ? Angle(a).CompareTo(Angle(b))
                : CellAngle(a) != CellAngle(b) ? CellAngle(a).CompareTo(CellAngle(b)) : Cell(a).CompareTo(Cell(b)));
            var stretches = new List<List<int>>();
            long cell = long.MinValue;
            int verts = 0;
            foreach (int b in round)
            {
                int n = clouds[banks[b].Variant].V.Length;
                if (stretches.Count == 0 || verts + n > StretchVertices || Cell(b) != cell) { stretches.Add(new List<int>()); verts = 0; }
                cell = Cell(b);
                stretches[^1].Add(b);
                verts += n;
            }
            // each stretch's arrays side by side, its mesh on this thread
            var built = new (CloudGeometry Geometry, Vector2[] UV, Aabb Box)[stretches.Count];
            System.Threading.Tasks.Parallel.For(0, stretches.Count, k =>
            {
                var stretch = stretches[k];
                // drawn as one, outermost first: from inside the world (where every camera is) that is back to front, as
                // the engine sorted the banks one by one
                var outward = Vector3.Zero;
                foreach (int b in stretch) outward += banks[b].Outward;
                stretch.Sort((a, b) => banks[b].Xf.Origin.Dot(outward).CompareTo(banks[a].Xf.Origin.Dot(outward)));
                int nv = 0, ni = 0;
                foreach (int b in stretch) { nv += clouds[banks[b].Variant].V.Length; ni += clouds[banks[b].Variant].I.Length; }
                var V = new Vector3[nv]; var N = new Vector3[nv]; var C = new Color[nv]; var UV = new Vector2[nv]; var I = new int[ni];
                int v0 = 0, i0 = 0;
                var aabb = new Aabb();
                foreach (int b in stretch)
                {
                    var g = clouds[banks[b].Variant];
                    Array.Copy(g.V, 0, V, v0, g.V.Length);
                    Array.Copy(g.N, 0, N, v0, g.N.Length);
                    Array.Copy(g.C, 0, C, v0, g.C.Length);
                    Array.Fill(UV, new Vector2(b + 1, 0f), v0, g.V.Length);
                    for (int t = 0; t < g.I.Length; t++) I[i0 + t] = g.I[t] + v0;
                    var box = banks[b].Xf * boxes[banks[b].Variant];
                    aabb = v0 == 0 ? box : aabb.Merge(box);
                    v0 += g.V.Length; i0 += g.I.Length;
                }
                built[k] = (new CloudGeometry(V, N, C, I), UV, aabb);
            });
            var wall = new Node3D { Name = "StormWall" };
            AddChild(wall);
            for (int k = 0; k < built.Length; k++)
            {
                var mesh = CloudMesh(built[k].Geometry, built[k].UV);
                // (the vertices are in the banks' model space: where the stretch stands is told, not measured)
                mesh.CustomAabb = built[k].Box;
                wall.AddChild(new MeshInstance3D
                {
                    Name = "Stretch" + k, Mesh = mesh,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                });
            }
            GD.Print($"[clouds] the wall round the world's end: {banks.Count} banks in {stretches.Count} stretches");
        }
    }
}
