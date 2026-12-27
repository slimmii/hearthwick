// Rays cast every frame, or by the dozen in one. The engine answers a ray with a Dictionary, and that, like the question (a
// query object and the list of what it leaves out), is a wrapper with a finalizer, a weak reference to it and a place in the
// engine's list of disposables. A garbage collection goes through all that were made since the last one: that is what makes
// its pauses long (World/Hitches.cs reports them; Core/Names.cs is the same for names). Here the question is one object that
// is asked again and again, and the answer is let go of at once.
using Godot;

namespace Hearthwick.World
{
    /// <summary>Rays that leave nothing behind for the garbage collector. Main thread only.</summary>
    public static class Rays
    {
        static PhysicsRayQueryParameters3D ray;
        static readonly Variant Position = "position", Normal = "normal";

        /// <summary>Whether something on the layers of `mask` lies between a and b, and where the ray meets it first (b if nothing does).</summary>
        public static bool Hit(PhysicsDirectSpaceState3D space, Vector3 a, Vector3 b, uint mask, out Vector3 at)
        {
            ray ??= new PhysicsRayQueryParameters3D();
            ray.From = a; ray.To = b; ray.CollisionMask = mask;
            using var hit = space.IntersectRay(ray);
            bool met = hit.TryGetValue(Position, out var p);
            at = met ? p.AsVector3() : b;
            return met;
        }

        /// <summary>The same, and which way what it meets faces there (up if nothing does).</summary>
        public static bool Hit(PhysicsDirectSpaceState3D space, Vector3 a, Vector3 b, uint mask, out Vector3 at, out Vector3 normal)
        {
            ray ??= new PhysicsRayQueryParameters3D();
            ray.From = a; ray.To = b; ray.CollisionMask = mask;
            using var hit = space.IntersectRay(ray);
            bool met = hit.TryGetValue(Position, out var p);
            at = met ? p.AsVector3() : b;
            normal = met ? hit[Normal].AsVector3() : Vector3.Up;
            return met;
        }
    }
}
