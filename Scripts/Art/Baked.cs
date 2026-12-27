// A mesh made in two halves, so that what is only needed later costs the main thread little when it comes: Start builds
// it off the main thread (its builder, the creases shaded: MeshBuilder.Prepare), Mesh makes it on the main thread (the
// upload), building it there first if nobody started it or the worker failed. Whoever builds ahead (the sea's garden and
// creatures, before the first dive) starts them at load and asks for one Mesh a frame once they are Built.
using System;
using System.Threading.Tasks;
using Godot;

namespace Hearthwick.Art
{
    public sealed class Baked
    {
        readonly Func<MeshBuilder> build;
        Task<MeshBuilder> task;
        Mesh mesh;
        int triangles = -1;

        /// <summary>build: what makes the mesh, on any thread (the materials it uses must exist already: make them on the main
        /// thread first).</summary>
        public Baked(Func<MeshBuilder> build) { this.build = build; }

        /// <summary>Builds it off the main thread (once).</summary>
        public Baked Start()
        {
            task ??= Task.Run(() => build().Prepare());
            return this;
        }

        /// <summary>Waits so many milliseconds at most for it to be built off the main thread; is it (or was that never asked for)?</summary>
        public bool Wait(int ms) => mesh != null || task == null || Task.WaitAny(new Task[] { task }, ms) == 0;

        /// <summary>Started and done building (Mesh only uploads it now), or made already.</summary>
        public bool Built => mesh != null || task is { IsCompleted: true };
        public bool Made => mesh != null;

        /// <summary>The mesh (main thread).</summary>
        public Mesh Mesh
        {
            get
            {
                if (mesh != null) return mesh;
                MeshBuilder b = null;
                if (task != null)
                {
                    try { b = task.Result; }
                    catch (Exception e) { GD.PushError("a mesh was not built off the main thread: " + e.InnerException?.Message); }
                }
                b ??= build();
                triangles = b.TriangleCount;
                mesh = b.ToMesh();
                return mesh;
            }
        }

        /// <summary>Its triangles (makes it if it is not made yet).</summary>
        public int Triangles { get { _ = Mesh; return triangles; } }
    }
}
