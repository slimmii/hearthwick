// What the meshes take of the graphics card's memory, by kind of node (MCP graphics, memory=true). It matters more than its share of
// the work: when the card is full (another program on it is enough) the driver keeps part of the game's meshes in the computer's
// own memory, the card fetches them over the bus for every frame, some 8 of them a second, and they are never moved back while the
// game runs, however much of the card comes free.
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Godot;

namespace Hearthwick.World
{
    public static class MeshMemory
    {
        /// <summary>How many corners the simpler versions of a mesh have (PlainMeshes.AddSurface): a mesh does not tell itself.</summary>
        static readonly ConditionalWeakTable<Mesh, StrongBox<long>> versions = new();
        public static void Note(Mesh mesh, long corners) => versions.GetOrCreateValue(mesh).Value += corners;

        public static (long Vertices, long Bytes) Of(Mesh mesh)
        {
            long nv = 0, bytes = 0;
            bool wide = false;
            if (mesh is ArrayMesh am)
                for (int s = 0; s < am.GetSurfaceCount(); s++)
                {
                    int n = am.SurfaceGetArrayLen(s);
                    var f = (RenderingServer.ArrayFormat)(ulong)am.SurfaceGetFormat(s);
                    nv += n;
                    wide |= n > 65536;
                    bytes += n * (long)(RenderingServer.MeshSurfaceGetFormatVertexStride(f, n) + RenderingServer.MeshSurfaceGetFormatNormalTangentStride(f, n)
                        + RenderingServer.MeshSurfaceGetFormatAttributeStride(f, n) + RenderingServer.MeshSurfaceGetFormatSkinStride(f, n));
                    bytes += am.SurfaceGetArrayIndexLen(s) * (n > 65536 ? 4L : 2L);
                }
            if (versions.TryGetValue(mesh, out var c)) bytes += c.Value * (wide ? 4 : 2);
            return (nv, bytes);
        }

        /// <summary>Every mesh in the tree once, under the first node that has it: the heaviest kinds first, and all of it.</summary>
        public static JsonObject Census(Node world, System.Func<string, string> kind)
        {
            var sums = new Dictionary<string, (long Bytes, long Vertices, int Meshes, long Hidden)>();
            var seen = new HashSet<ulong>();
            var stack = new Stack<(Node N, string Feature)>();
            foreach (var ch in world.GetChildren()) stack.Push((ch, kind(ch.Name)));
            long all = 0, places = 0;
            while (stack.Count > 0)
            {
                var (n, feature) = stack.Pop();
                foreach (var ch in n.GetChildren()) stack.Push((ch, feature));
                Mesh mesh = null;
                if (n is MeshInstance3D mi) mesh = mi.Mesh;
                else if (n is MultiMeshInstance3D { Multimesh: { } mm })
                {
                    mesh = mm.Mesh;
                    if (seen.Add(mm.GetInstanceId())) places += mm.InstanceCount * (48L + (mm.UseColors ? 16 : 0) + (mm.UseCustomData ? 16 : 0));
                }
                if (mesh == null || !seen.Add(mesh.GetInstanceId())) continue;
                var (nv, bytes) = Of(mesh);
                all += bytes;
                string key = feature + " " + kind(n.GetParent()?.Name ?? "") + "/" + kind(n.Name);
                sums.TryGetValue(key, out var v);
                sums[key] = (v.Bytes + bytes, v.Vertices + nv, v.Meshes + 1, v.Hidden + (((Node3D)n).IsVisibleInTree() ? 0 : bytes));
            }
            static double Mb(long b) => System.Math.Round(b / 1048576.0, 1);
            return new JsonObject
            {
                ["meshes_mb"] = Mb(all), ["instances_mb"] = Mb(places),
                ["kinds"] = new JsonArray(sums.OrderByDescending(k => k.Value.Bytes).Take(60).Select(k => (JsonNode)new JsonObject
                { ["kind"] = k.Key, ["mb"] = Mb(k.Value.Bytes), ["hidden_mb"] = Mb(k.Value.Hidden), ["vertices"] = k.Value.Vertices, ["meshes"] = k.Value.Meshes }).ToArray()),
            };
        }
    }
}
