// Which line of code drew this face? With --trace-faces=HoldMeshes,PropMeshes every triangle a MeshBuilder is given by those classes remembers it, for whoever looks for what
// is wrong with a mesh (World/PlanesCheck.cs names the lines). It makes building meshes many times slower: never on in play.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;

namespace Hearthwick.Art
{
    public static class FaceTrace
    {
        public static readonly bool On = Hearthwick.Core.Args.Has("trace-faces");
        static readonly ConcurrentDictionary<string, int> ids = new();
        static readonly ConcurrentDictionary<int, string> names = new();
        static readonly ConcurrentDictionary<(IntPtr, int), string> frames = new();
        static readonly ConditionalWeakTable<Mesh, int[][]> kept = new();
        static int next;
        static readonly string[] of = (Hearthwick.Core.Args.Get("trace-faces") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Whether one of the classes asked for makes this builder.</summary>
        public static bool Wanted() => new StackTrace(2, false).GetFrames().Any(f => f.GetMethod()?.DeclaringType is { } t && of.Any(o => t.Name.Contains(o) || t.DeclaringType?.Name.Contains(o) == true));

        /// <summary>The lines that led to this triangle, from the one that called the builder on out.</summary>
        public static int Here()
        {
            var st = new StackTrace(2, false);
            var parts = new List<string>(4);
            for (int i = 0; i < st.FrameCount && parts.Count < 4; i++)
            {
                var f = st.GetFrame(i);
                var m = f.GetMethod();
                if (m == null || m.DeclaringType == typeof(MeshBuilder)) continue;
                string name = frames.GetOrAdd((m.MethodHandle.Value, f.GetILOffset()), _ =>
                {
                    var g = new StackTrace(2 + 0, true).GetFrames().FirstOrDefault(x => x.GetMethod() == m && x.GetILOffset() == f.GetILOffset());
                    return System.IO.Path.GetFileNameWithoutExtension(g?.GetFileName() ?? "?") + ":" + (g?.GetFileLineNumber() ?? 0);
                });
                if (name.StartsWith('?')) break;
                parts.Add(name);
            }
            return ids.GetOrAdd(string.Join(" < ", parts), s => { int id = System.Threading.Interlocked.Increment(ref next); names[id] = s; return id; });
        }

        public static void Keep(Mesh mesh, int[][] of) => kept.AddOrUpdate(mesh, of);
        public static int Of(Mesh mesh, int surface, int triangle) => kept.TryGetValue(mesh, out var t) && surface < t.Length && triangle < t[surface].Length ? t[surface][triangle] : 0;
        public static string Name(int id) => names.TryGetValue(id, out var s) ? s : "?";
    }
}
