// Plainer meshes, for graphics where the triangles are what is slow (the Lowest level's, and rows of their own on the graphics
// screen: World/GraphicsOptions.cs). All of it is decided when the game starts, from GraphicsFeature.Started:
//  - PlainShapes: round shapes have half their segments (MeshBuilder.Coarse), and what stands in its hundreds is built with
//    fewer faces: distant trees, hedges, the crops in the fields (World/NatureMeshes.cs);
//  - SimpleAfar: what is far off gives way to something simpler sooner. A house gives way to its far stand-in and loses its furniture sooner
//    (Building/LotNode.cs), trees to their distant ones (World/Vegetation.cs), crops to tufts (World/WorldDecor.cs);
//  - HalfGrass: every other tuft (World/Vegetation.cs);
//  - SmallShadows off: hedges, bean poles and what is in and round a house cast none;
//  - CoarseWaves: the water sheet is half as fine (World/Terrain.cs).
// Every mesh has simpler versions inside (made here, whatever the level; not without a screen): Godot draws a surface by the
// simplest list of triangles whose error stays under so many pixels (Viewport.MeshLodThreshold: one of the picture's own,
// three of the window's with SimpleAfar), in the picture and in the shadows, so nothing else has to know. The lists are made
// by vertex clustering (MeshClusters) on other threads, and their vertices follow the mesh's own: it is there at once
// without them, and is made again with them when they are done (Apply: whenever the next mesh is made, and every frame).
// With none of the rows every mesh is, up close, exactly what it was. What one bumps into keeps its faces whatever they are (Coarse = 1).
using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hearthwick.World;

namespace Hearthwick.Art
{
    public static class PlainMeshes
    {
        /// <summary>How far (in pixels of the window) a simpler version may be off. The Lowest level draws a pixel for about
        /// 1.7 of the window's. Without SimpleAfar: a pixel of the picture as it is drawn, so nobody sees it.</summary>
        const float Pixels = 3f, Fine = 1f;
        static readonly bool Versions = DisplayServer.GetName() != "headless";

        /// <summary>Nobody ever looks at this game (a dedicated host, an AI player's: no window). The engine would keep every mesh all the
        /// same, half a gigabyte of them: each surface is one triangle as large as the mesh instead (Stand), so whoever asks how big a thing
        /// is still hears it. What one bumps into is made apart from the meshes and is always there. (--build-unseen: the real ones, to
        /// check them without a window.)</summary>
        public static readonly bool Unseen = !Versions && !Core.Args.Has("build-unseen");

        /// <summary>Adds a surface of one triangle that fills the box round these points.</summary>
        public static void Stand(ArrayMesh mesh, ReadOnlySpan<Vector3> points)
        {
            if (points.Length == 0) return;
            Vector3 lo = points[0], hi = points[0];
            foreach (var p in points) { lo = lo.Min(p); hi = hi.Max(p); }
            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            using (var v = Variant.CreateFrom(stackalloc Vector3[] { lo, hi, lo })) arrays[(int)Mesh.ArrayType.Vertex] = v;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            GC.KeepAlive(arrays);
        }

        /// <summary>Tells the window how simple a mesh may be drawn: a step of World/Pace.cs takes it further, and turned off the
        /// versions are used only where nobody sees them.</summary>
        public static void SetThreshold(Viewport vp)
        {
            if (Versions) vp.MeshLodThreshold = GraphicsFeature.Preset.SimpleAfar ? Pixels * Pace.Lods : Fine / Mathf.Max(0.25f, vp.Scaling3DScale);
        }

        /// <summary>The cells the versions are clustered on, in metres: from about 9, 26 and 80 m on.</summary>
        static readonly float[] Cells = { 0.035f, 0.1f, 0.3f };
        /// <summary>A surface of fewer triangles is left alone, and so is a version that does not take off a third.</summary>
        const int Least = 300;
        const float Worth = 0.67f;

        /// <summary>One surface of a mesh, as it was made and (Lods) as it is to be.</summary>
        public sealed class Part
        {
            public MeshClusters.Surface S;
            /// <summary>The simpler versions' indices, N of them each (the arrays are borrowed, as the surface's are).</summary>
            public List<(float Cell, int[] I, int N)> Lods;

            /// <summary>It has been handed over, or is not to be: gives its arrays back.</summary>
            public void Free()
            {
                S.Free();
                if (Lods != null) foreach (var (_, i, _) in Lods) ArrayPool<int>.Shared.Return(i);
                Lods = null;
            }
        }

        sealed class Job { public WeakReference<ArrayMesh> Mesh; public List<Part> Parts; }

        static readonly ConcurrentQueue<Job> todo = new(), done = new();
        static readonly int Workers = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 4);
        static int working;
        /// <summary>The vertices of what is done and not handed over yet (some 60 bytes each).</summary>
        static long held;
        const long Most = 1_000_000;
        /// <summary>Somebody plays: then the frames do the handing over, a little each, and what comes in a burst waits its turn.</summary>
        static bool Playing => Core.GameWorld.Current is { Ready: true, Loading: false };
        /// <summary>How many meshes got simpler versions, and what giving them took the main thread (MCP world_perf).</summary>
        public static int Given;
        public static double Ms;

        /// <summary>Has the simpler versions of a mesh just made worked out (parts: its surfaces, in order; they are this one's from here on).</summary>
        public static void Later(ArrayMesh mesh, List<Part> parts)
        {
            if (!Versions || !parts.Exists(p => p.S.Indices >= Least * 3)) { Free(parts); return; }
            todo.Enqueue(new Job { Mesh = new(mesh), Parts = parts });
            if (Volatile.Read(ref working) < Workers) { Interlocked.Increment(ref working); Task.Run(Work); }
            // (while the game starts the frames do not come: no more than so much is held till they do)
            // (in play all of it at once stood still for half a second on a slow driver: two thousand buffers; far too much of it goes faster)
            long waits = Volatile.Read(ref held);
            if (waits > Most && !Playing) Apply(double.MaxValue);
            else if (waits > Most * 5) Apply(3.0);
        }

        static void Free(List<Part> parts) { foreach (var p in parts) p.Free(); }

        static void Work()
        {
            try
            {
                while (todo.TryDequeue(out var job))
                {
                    bool any = false;
                    foreach (var p in job.Parts) any |= Make(p);
                    if (!any) { Free(job.Parts); continue; }
                    foreach (var p in job.Parts) Interlocked.Add(ref held, p.S.Verts);
                    done.Enqueue(job);
                }
            }
            catch (Exception e) { GD.PushError(e.ToString()); }
            finally { Interlocked.Decrement(ref working); }
        }

        /// <summary>A frame's share of it, more when much is waiting.</summary>
        public static void Step() => Apply(Volatile.Read(ref held) > Most ? 3.0 : 1.5);

        /// <summary>Hands over the versions that are done, for at most ms (main thread).</summary>
        public static void Apply(double ms)
        {
            if (done.IsEmpty || OS.GetThreadCallerId() != OS.GetMainThreadId()) return;
            long t0 = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(t0).TotalMilliseconds < ms && done.TryDequeue(out var job))
            {
                foreach (var p in job.Parts) Interlocked.Add(ref held, -p.S.Verts);
                if (!job.Mesh.TryGetTarget(out var mesh) || !GodotObject.IsInstanceValid(mesh) || mesh.GetSurfaceCount() != job.Parts.Count) { Free(job.Parts); continue; }
                // (its materials may have been changed since)
                var mats = new Material[job.Parts.Count];
                for (int i = 0; i < mats.Length; i++) mats[i] = mesh.SurfaceGetMaterial(i);
                mesh.ClearSurfaces();
                for (int i = 0; i < mats.Length; i++)
                {
                    var p = job.Parts[i];
                    Hand(mesh, p);
                    mesh.SurfaceSetMaterial(i, mats[i]);
                }
                Free(job.Parts);
                Given++;
            }
            Ms += Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        }

        /// <summary>Hands a surface over, with the simpler versions it has by now (main thread).</summary>
        public static void Hand(ArrayMesh mesh, Part p) => Hand(mesh, p.S, p.Lods);

        /// <summary>The same for a surface as MeshClusters has it. What Godot is given is a copy of its own, and is let go of here: left to
        /// the collector, megabytes of it would stay till that comes round.</summary>
        public static void Hand(ArrayMesh mesh, MeshClusters.Surface s, List<(float Cell, int[] I, int N)> versions)
        {
            if (Unseen) { Stand(mesh, s.V.AsSpan(0, s.Verts)); return; }
            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            void Put(Mesh.ArrayType at, Variant v) { using (v) arrays[(int)at] = v; }
            Put(Mesh.ArrayType.Vertex, Variant.CreateFrom(s.V.AsSpan(0, s.Verts)));
            Put(Mesh.ArrayType.Normal, Variant.CreateFrom(s.N.AsSpan(0, s.Verts)));
            Put(Mesh.ArrayType.Color, Variant.CreateFrom(s.C.AsSpan(0, s.Verts)));
            Put(Mesh.ArrayType.TexUV, Variant.CreateFrom(s.UV.AsSpan(0, s.Verts)));
            Put(Mesh.ArrayType.Index, Variant.CreateFrom(s.I.AsSpan(0, s.Indices)));
            if (s.B != null) AddBones(arrays, s.B.AsSpan(0, s.Verts));
            using var lods = new Godot.Collections.Dictionary();
            if (versions != null)
                foreach (var (cell, idx, n) in versions)
                {
                    using (var v = Variant.CreateFrom(idx.AsSpan(0, n))) lods[cell] = v;
                    MeshMemory.Note(mesh, n);
                }
            AddSurface(mesh, arrays, lods);
        }

        /// <summary>Works out a surface's simpler versions before it is handed over (any thread), where Later would do it after.</summary>
        public static void MakeVersions(Part p) { if (Versions) Make(p); }

        /// <summary>Works out a surface's simpler versions and puts their vertices behind its own (any thread); false when none is worth it.</summary>
        static bool Make(Part p)
        {
            var from = p.S;
            if (from.Indices < Least * 3) return false;
            var made = new List<(float Cell, MeshClusters.Surface S)>(Cells.Length);
            int nv = from.Verts, last = from.Indices;
            foreach (float cell in Cells)
            {
                // (each made of the one before it: there is ever less to go through)
                if (Hopeless(from, cell)) continue;
                var s = MeshClusters.Cluster(from, cell, (int)(last * Worth));
                if (s == null) continue;
                if (s.Indices == 0) { s.Free(); continue; }
                made.Add((cell, from = s));
                last = s.Indices;
                nv += s.Verts;
            }
            if (made.Count == 0) return false;
            var was = p.S;
            var all = new MeshClusters.Surface(nv, was.Indices, was.B != null) { Mat = was.Mat };
            all.CopyVertices(was, 0);
            Array.Copy(was.I, all.I, was.Indices);
            int first = was.Verts;
            was.Free();
            p.Lods = new();
            foreach (var (cell, s) in made)
            {
                all.CopyVertices(s, first);
                s.FreeVertices();
                for (int i = 0; i < s.Indices; i++) s.I[i] += first;
                p.Lods.Add((cell, s.I, s.Indices));
                first += s.Verts;
            }
            p.S = all;
            return true;
        }

        /// <summary>Whether clustering would leave too much of it, by a sample of its triangles: how many keep three cells.</summary>
        static bool Hopeless(MeshClusters.Surface s, float cell)
        {
            int tris = s.Indices / 3, step = Math.Max(1, tris / 1500), kept = 0, seen = 0;
            float inv = 1f / cell;
            (int, int, int) At(Vector3 p) => (Mathf.FloorToInt(p.X * inv), Mathf.FloorToInt(p.Y * inv), Mathf.FloorToInt(p.Z * inv));
            for (int t = 0; t < tris; t += step, seen++)
            {
                var a = At(s.V[s.I[t * 3]]); var b = At(s.V[s.I[t * 3 + 1]]); var c = At(s.V[s.I[t * 3 + 2]]);
                if (a != b && b != c && a != c) kept++;
            }
            return kept > seen * 0.8f;
        }

        /// <summary>The bones of a surface's vertices, as Godot takes them.</summary>
        public static void AddBones(Godot.Collections.Array arrays, ReadOnlySpan<MeshBuilder.Bones> b)
        {
            int n = b.Length * 4;
            var bones = ArrayPool<int>.Shared.Rent(n);
            var weights = ArrayPool<float>.Shared.Rent(n);
            for (int i = 0, k = 0; i < b.Length; i++, k += 4)
            {
                ref readonly var v = ref b[i];
                bones[k] = v.A; bones[k + 1] = v.B; bones[k + 2] = v.C; bones[k + 3] = v.D;
                weights[k] = v.Wa; weights[k + 1] = v.Wb; weights[k + 2] = v.Wc; weights[k + 3] = v.Wd;
            }
            using (var v = Variant.CreateFrom(bones.AsSpan(0, n))) arrays[(int)Mesh.ArrayType.Bones] = v;
            using (var v = Variant.CreateFrom(weights.AsSpan(0, n))) arrays[(int)Mesh.ArrayType.Weights] = v;
            ArrayPool<int>.Shared.Return(bones); ArrayPool<float>.Shared.Return(weights);
        }

        /// <summary>Adds a surface of triangles, with its simpler versions if it has any. Every mesh made here goes through this,
        /// never through AddSurfaceFromArrays itself: that only copies the handles of the collections it is given, and in an
        /// exported game the collector may free them while Godot still reads them (a piece of the world missing, or a crash).
        /// What one leaves out is made on the spot and is as little held, so nothing is left out.</summary>
        public static void AddSurface(ArrayMesh mesh, Godot.Collections.Array arrays, Godot.Collections.Dictionary lods = null)
        {
            if (Unseen)
            {
                using var v = arrays[(int)Mesh.ArrayType.Vertex];
                Stand(mesh, v.AsVector3Array());
                return;
            }
            lods ??= new();
            var blend = new Godot.Collections.Array<Godot.Collections.Array>();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, blend, lods);
            GC.KeepAlive(arrays);
            GC.KeepAlive(blend);
            GC.KeepAlive(lods);
        }
    }
}
