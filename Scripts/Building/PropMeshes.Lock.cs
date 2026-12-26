// The padlock one buys for a chest (Scripts/Storage/): dark iron with a brass face, hanging by its shackle from a staple on the
// chest's front. Shut, or open: the body has dropped off one leg and swung aside, so one sees from across the room whether a
// chest is locked. Sketched in tools/blender_sketch/showlook.py (view lock).
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        /// <summary>Where a padlock hangs on each chest, in the prop's own frame: the staple its shackle goes through.</summary>
        public static readonly IReadOnlyDictionary<string, Vector3> LockSpots = new Dictionary<string, Vector3>
        {
            ["chest"] = V(0, 0.47f, Back1 - 0.7f),
            ["clam_chest"] = V(0, 0.255f, -0.2f),
            ["dwarf_chest"] = V(0, 0.5f, -0.17f),
        };

        static readonly Vector2[] LockBody = { new(-0.045f, 0), new(0.045f, 0), new(0.082f, -0.022f), new(0.092f, -0.07f), new(0.075f, -0.125f), new(0.04f, -0.158f), new(0, -0.17f), new(-0.04f, -0.158f), new(-0.075f, -0.125f), new(-0.092f, -0.07f), new(-0.082f, -0.022f) };
        static readonly ArrayMesh[] padlocks = new ArrayMesh[2];

        /// <summary>The padlock, hanging from the origin, its face to -z.</summary>
        public static ArrayMesh Padlock(bool shut) => padlocks[shut ? 1 : 0] ??= MakePadlock(shut);

        static ArrayMesh MakePadlock(bool shut)
        {
            var b = new MeshBuilder();
            const float leg = 0.048f, top = 0.014f;
            float drop = shut ? -0.075f : -0.125f;
            Color steel = Iron.Lightened(0.3f), ink = Palette.Ink;
            // the staple, let into the wood behind it
            Rod(b, 0.009f, Brass, V(0, 0.026f, 0.05f), V(0, 0.022f, -0.012f), V(0, -0.004f, -0.018f), V(0, -0.016f, 0.05f));
            b.Pipe([V(-leg, drop - 0.03f, 0), V(-leg, -0.045f, 0), V(-leg * 0.72f, top - 0.016f, 0), V(0, top, 0), V(leg * 0.72f, top - 0.016f, 0), V(leg, -0.045f, 0), V(leg, -0.08f, 0)], 0.0135f, steel, N(18, 9), N(8, 5));
            var at = shut ? new Transform3D(Basis.Identity, V(0, drop, 0))
                : new Transform3D(Basis.Identity, V(-leg, drop, 0)) * new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(-24f)), Vector3.Zero) * new Transform3D(Basis.Identity, V(leg, 0, 0));
            using (b.PushXf(at))
            {
                Sawn(b, LockBody, 1f, -0.03f, 0.026f, Iron);
                Sawn(b, LockBody, 0.8f, -0.036f, -0.028f, Brass);
                Sawn(b, LockBody, 0.66f, -0.04f, -0.034f, Brass.Lightened(0.25f));
                var hole = new Vector2[8];
                for (int i = 0; i < 8; i++) hole[i] = new(0.016f * Mathf.Cos(Mathf.Tau * i / 8), -0.066f + 0.016f * Mathf.Sin(Mathf.Tau * i / 8));
                Face(b, hole, -0.0425f, ink);
                Face(b, [new(-0.006f, -0.07f), new(0.006f, -0.07f), new(0.012f, -0.112f), new(-0.012f, -0.112f)], -0.0435f, ink);
                foreach (var (x, y) in new[] { (-0.058f, -0.038f), (0.058f, -0.038f), (0f, -0.142f) }) b.Rivet(V(x, y, -0.036f), Fwd, 0.0085f, Brass.Darkened(0.2f));
                foreach (int s in Sides) Turn(b, V(s * leg, -0.004f, 0), Brass, 10, 0.022f, 0, 0.022f, 0.012f, 0.0137f, 0.017f);
            }
            return b.ToMesh();
        }

        static void Face(MeshBuilder b, Vector2[] shape, float z, Color c)
        {
            var p = new Vector3[shape.Length];
            for (int i = 0; i < p.Length; i++) p[i] = V(shape[i].X, shape[i].Y, z);
            b.Fan(c, Fwd, p);
        }

        /// <summary>The padlock's outline, k times as large about its middle, as a plate from z front to z back.</summary>
        static void Sawn(MeshBuilder b, Vector2[] shape, float k, float front, float back, Color c)
        {
            const float mid = -0.082f;
            var p = new Vector3[shape.Length]; var q = new Vector3[shape.Length];
            for (int i = 0; i < p.Length; i++) { p[i] = V(shape[i].X * k, mid + (shape[i].Y - mid) * k, front); q[i] = p[i] with { Z = back }; }
            using var _ = b.Of(Finish.Metal);
            b.Fan(c, Fwd, p);
            b.Fan(c.Darkened(0.1f), -Fwd, q);
            for (int i = 0; i < p.Length; i++) { int j = (i + 1) % p.Length; b.Fan(c.Darkened(0.12f), (p[i] + p[j]) * 0.5f - V(0, mid, front), [p[i], p[j], q[j], q[i]]); }
        }
    }
}
