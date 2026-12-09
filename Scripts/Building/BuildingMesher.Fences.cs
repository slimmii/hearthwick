// The fences of a lot (LotModel.Fences), in the garden picket fence of PropMeshes: posts on the grid corners, a run of
// pickets per piece, and gates as separate leaves the lot node swings open and shut. Lot-local metres, standing on the lot's ground (y = 0).
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public sealed class GateLeaf
    {
        public Edge Edge;
        public Transform3D Hinge;      // lot-local; the leaf runs along +X from the hinge and turns around Y
        public ArrayMesh Mesh;
        public Vector3 Center;         // the middle of the gateway (lot-local, on the ground)
        public BoxShapeSpec Box;       // what blocks the way while it is shut
    }

    public static partial class BuildingMesher
    {
        public const float FenceH = 1.0f, GateSwing = 1.9f;
        const float HingeInset = 0.1f;

        /// <summary>The frame of an edge: +X along it from its start corner, y up.</summary>
        static Transform3D EdgeFrame(Edge e) =>
            new(e.Vertical ? new Basis(Vector3.Up, -Mathf.Pi * 0.5f) : Basis.Identity, new Vector3(e.X * T, 0, e.Z * T));

        static void Fences(MeshBuilder b, LotModel m, BuildingMeshes r)
        {
            if (m.Fences.Count == 0) return;
            UseToon(b);
            // the garden picket fence and the hedge (PropMeshes), piece by piece. A post stands on every grid corner a
            // fence piece or a gate touches; where only hedge meets, a leafy mound closes the corner
            var posts = new Dictionary<(int X, int Z), int>();
            var mounds = new Dictionary<(int X, int Z), int>();
            foreach (var (e, f) in m.Fences)
                foreach (var v in new[] { (e.X, e.Z), e.Vertical ? (e.X, e.Z + 1) : (e.X + 1, e.Z) })
                    (f.Gate || f.Style != "hedge" ? posts : mounds)[v] = f.Color;
            foreach (var (v, color) in posts) PropMeshes.FencePost(b, color, new Vector3(v.X * T, 0, v.Z * T));
            foreach (var (v, color) in mounds)
                if (!posts.ContainsKey(v))
                    using (b.PushXf(new Transform3D(Basis.Identity, new Vector3(v.X * T, 0, v.Z * T))))
                        PropMeshes.HedgeCorner(b, color, v.X * 31 + v.Z * 17);
            foreach (var (e, f) in m.Fences)
            {
                var xf = EdgeFrame(e);
                if (!f.Gate)
                {
                    bool hedge = f.Style == "hedge";
                    using (b.PushXf(xf * new Transform3D(Basis.Identity, new Vector3(T * 0.5f, 0, 0))))
                    {
                        if (hedge) PropMeshes.HedgeRun(b, f.Color, e.X * 73 + e.Z * 29 + (e.Vertical ? 7 : 0));
                        else PropMeshes.FenceRun(b, f.Color);
                    }
                    r?.FenceBoxes.Add(new BoxShapeSpec { Center = xf * new Vector3(T * 0.5f, 0.7f, 0), Size = new Vector3(T, 1.4f, hedge ? 0.6f : 0.16f), Basis = xf.Basis, Layer = World.Terrain.LayerProp });
                    continue;
                }
                if (r == null) continue;
                r.Gates.Add(new GateLeaf
                {
                    Edge = e,
                    Hinge = xf * new Transform3D(Basis.Identity, new Vector3(HingeInset, 0, 0)),
                    Mesh = GateMesh(f.Color),
                    Center = xf * new Vector3(T * 0.5f, 0, 0),
                    Box = new BoxShapeSpec { Center = xf * new Vector3(T * 0.5f, 0.7f, 0), Size = new Vector3(T - 0.2f, 1.4f, 0.14f), Basis = xf.Basis, Layer = World.Terrain.LayerProp },
                });
            }
        }

        static ArrayMesh GateMesh(int color)
        {
            var b = new MeshBuilder();
            PropMeshes.FenceGate(b, color, T - HingeInset * 2f);
            return b.ToMesh();
        }
    }
}
