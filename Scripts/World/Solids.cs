// What one bumps into by its faces (the castles, the caves, the city in the mountain): megabytes of triangles each, and the engine makes as
// much again of them to find its way in them. Where several games share a program (Core/Copies.cs) they are the same in all of
// them, so they are made once: a shape may stand in any number of worlds.
using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Godot;

namespace Hearthwick.World
{
    public static class Solids
    {
        // (kept with the program, where every load of the game's code finds it: only types they have in common)
        const string Key = "hearthwick.solids";
        static readonly ConcurrentDictionary<(int, Guid), ConcavePolygonShape3D> made = Common();

        static ConcurrentDictionary<(int, Guid), ConcavePolygonShape3D> Common()
        {
            if (!Art.PlainMeshes.Unseen) return null;
            lock (typeof(GodotObject))
            {
                if (AppDomain.CurrentDomain.GetData(Key) is ConcurrentDictionary<(int, Guid), ConcavePolygonShape3D> d) return d;
                AppDomain.CurrentDomain.SetData(Key, d = new());
                return d;
            }
        }

        /// <summary>The shape of these faces, for what stands as long as the world does and is never changed (main thread).</summary>
        public static ConcavePolygonShape3D Of(Vector3[] faces)
        {
            static ConcavePolygonShape3D Make(Vector3[] f) => new() { Data = f, BackfaceCollision = true };
            if (made == null) return Make(faces);
            var key = (faces.Length, new Guid(System.Security.Cryptography.MD5.HashData(MemoryMarshal.AsBytes(faces.AsSpan()))));
            return made.GetOrAdd(key, _ => Make(faces));
        }
    }
}
