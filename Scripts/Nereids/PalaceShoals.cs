// The shoals that circle in Pearlspire's grounds: round the sea gate's piers, the guardians, the low wards' towers and high over
// the court. A shoal is one MultiMesh of fish on a ring, each a little off it, and the ring turns by the shared clock (in every
// game the same, nothing is sent); how they wag is the shader's (sealife.gdshader). Seen only from under the water.
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Fishing;
using Hearthwick.Nereids.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;

namespace Hearthwick.Nereids
{
    public sealed partial class PalaceShoals : Node3D
    {
        /// <summary>A ring: its middle, how wide and how high in the water, the kind of fish (SeaCreatureMeshes.Shoals), how many, how
        /// fast (metres a second, the sign says which way round), how much of the ring they fill (1: all of it).</summary>
        readonly record struct Ring(float X, float Y, float Z, float R, int Kind, int Count, float Speed, float Arc, float Size);

        static readonly Ring[] Rings =
        {
            new(-PalacePlan.ColX, -17f, PalacePlan.ColZ, 13.5f, 2, 64, 1.5f, 0.55f, 1.7f), new(PalacePlan.ColX, -24f, PalacePlan.ColZ, 14f, 1, 52, -1.3f, 0.5f, 1.6f),
            new(-PalacePlan.ColX, -30f, PalacePlan.ColZ, 15f, 0, 34, -1.1f, 0.35f, 1.5f), new(0f, -13f, -22f, 17f, 2, 90, 1.7f, 0.7f, 1.9f),
            new(-46f, -17f, -16f, 8f, 4, 30, 1f, 0.6f, 1.5f), new(46f, -15f, -16f, 8.5f, 3, 34, -1f, 0.6f, 1.5f), new(0f, -25.5f, -8f, 9f, 0, 26, -0.9f, 0.4f, 1.3f),
        };
        const float Sees = 95f;

        readonly List<(Ring Ring, MultiMeshInstance3D Node)> made = new();
        readonly Task<List<MeshClusters.Surface>>[] fish = new Task<List<MeshClusters.Surface>>[SeaCreatureMeshes.Shoals.Length];
        readonly Mesh[] meshes = new Mesh[SeaCreatureMeshes.Shoals.Length];

        static float H(int a, int b) => Faceted.H(a, b);

        /// <summary>One ring more, as soon as its fish have a mesh (a frame each).</summary>
        void Make()
        {
            int k = made.Count;
            var r = Rings[k];
            // (far simpler than those of the sea's own shoals: there are hundreds of them, seen from some way off)
            fish[r.Kind] ??= Task.Run(() => MeshClusters.Join(FishMeshes.Builder(SeaCreatureMeshes.Shoals[r.Kind].Look, true).Surfaces()).Select(s => MeshClusters.Cluster(s, 0.075f)).ToList());
            if (!fish[r.Kind].IsCompletedSuccessfully) return;
            var mesh = meshes[r.Kind] ??= MeshClusters.Make(fish[r.Kind].Result);
            int n = GraphicsFeature.Started.PlainShapes ? r.Count / 2 : r.Count;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = n };
            float way = Mathf.Sign(r.Speed), size = SeaCreatureMeshes.Shoals[r.Kind].Size * r.Size;
            for (int i = 0; i < n; i++)
            {
                // (thickest in the middle of the shoal, thin at its ends; they swim a little in and out of the ring)
                float along = (H(k, i * 6) + H(k, i * 6 + 1) - 1f) * Mathf.Pi * r.Arc, off = (H(k, i * 6 + 2) - 0.5f) * 3.4f, up = (H(k, i * 6 + 3) + H(k, i * 6 + 4) - 1f) * 2.6f, ph = H(k, i * 6 + 5);
                var at = new Vector3(Mathf.Cos(along), 0f, Mathf.Sin(along));
                var dir = (new Vector3(at.Z, 0f, -at.X) * way + at * (0.16f * (ph - 0.5f)) + Vector3.Up * (0.12f * (H(k + 9, i) - 0.5f))).Normalized();
                mm.SetInstanceTransform(i, new Transform3D(Basis.LookingAt(dir, Vector3.Up).Scaled(Vector3.One * size * (0.8f + 0.5f * ph)), at * (r.R + off) + Vector3.Up * up));
                mm.SetInstanceColor(i, Colors.White);
                mm.SetInstanceCustomData(i, new Color(ph, 0.25f + 0.2f * H(k + 7, i), 0f, 0f));
            }
            var node = new MultiMeshInstance3D { Name = "Shoal" + k, Multimesh = mm, MaterialOverride = SeaMat.Fish, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(r.X, r.Y, r.Z), Visible = false };
            AddChild(node);
            made.Add((r, node));
        }

        /// <summary>eye: the camera's place in the palace's frame; clock: the shared one, in seconds.</summary>
        public void Step(Vector3 eye, bool under, double clock)
        {
            if (Visible != under) Visible = under;
            if (made.Count < Rings.Length && eye.LengthSquared() < 300f * 300f) Make();
            if (!under) return;
            foreach (var (r, node) in made)
            {
                bool show = node.Position.DistanceSquaredTo(eye) < Sees * Sees && Sight.Sees(ToGlobal(node.Position), r.R + 3f);
                if (node.Visible != show) node.Visible = show;
                if (!show) continue;
                float t = (float)(clock % 36000.0);
                node.Transform = new Transform3D(new Basis(Vector3.Up, (float)(clock * r.Speed / r.R % Mathf.Tau)), new Vector3(r.X, r.Y + 0.9f * Mathf.Sin(t * 0.13f + r.X), r.Z));
            }
        }
    }
}
