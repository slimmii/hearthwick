// The two cascades of Pearlspire: the water its queens pour from their shells down into the sea on either side of the island
// (where from, which way and how wide: PalacePlan.Pour*; sketched in tools/blender_sketch/nereids.py: pour). Each is two
// sheets lying along the fall (Shaders/cascade.gdshader), the spray round its foot, and under the surface the bubbles it drives
// down (Shaders/spray.gdshader); the sea foams there of itself (hw_pour, Shaders/water.gdshader). Heard from some way off
// (Model/PalaceSounds.cs). All of it follows from the clock: nothing is sent or saved.
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nereids.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;

namespace Hearthwick.Nereids
{
    public sealed partial class PalaceCascades : Node3D
    {
        /// <summary>From how far they are drawn, and heard.</summary>
        const float Seen = 1100f, SprayTo = 420f, Heard = 240f;
        const float Bubbles = 11f;

        readonly List<Node3D> falls = new(), sprays = new(), bubbles = new();
        readonly List<AudioStreamPlayer3D> sounds = new();
        static Task<AudioStreamWav> roar;

        static Vector3 V(System.Numerics.Vector3 p, int side) => new(p.X * side, p.Y, p.Z);

        public override void _Ready()
        {
            Name = "Cascades";
            bool plain = GraphicsFeature.Started.PlainShapes;
            var water = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/cascade.gdshader"), RenderPriority = 1 };
            ShaderMaterial Spray(float rise, float rate, float dense, float deep, int order)
            {
                var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/spray.gdshader"), RenderPriority = order };
                m.SetShaderParameter("rise", rise); m.SetShaderParameter("rate", rate); m.SetShaderParameter("dense", dense); m.SetShaderParameter("deep", deep);
                return m;
            }
            Material mist = Spray(14f, 0.15f, 0.42f, 0f, 2), foam = Spray(3.2f, 0.75f, 0.62f, 0f, 2), under = Spray(0f, 0.32f, 0.5f, Bubbles, 3);
            foreach (int side in new[] { -1, 1 })
            {
                var foot = V(PalacePlan.PourFoot, side);
                MeshInstance3D Put(string name, Mesh mesh, Material mat, Vector3 at, float far, List<Node3D> into)
                {
                    var mi = new MeshInstance3D { Name = name + (side < 0 ? "Right" : "Left"), Mesh = mesh, MaterialOverride = mat, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = far, VisibilityRangeEndMargin = far * 0.1f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self };
                    AddChild(mi);
                    into.Add(mi);
                    return mi;
                }
                Put("Fall", Sheets(side), water, Vector3.Zero, Seen, falls);
                Put("Mist", Puffs(plain ? 8 : 20, 10f, 6f, 11 + side), mist, foot, SprayTo, sprays).CustomAabb = new Aabb(new Vector3(-20, -3, -20), new Vector3(40, 24, 40));
                Put("Spray", Puffs(plain ? 10 : 26, 5.6f, 1.7f, 31 + side), foam, foot, SprayTo, sprays).CustomAabb = new Aabb(new Vector3(-14, -3, -14), new Vector3(28, 12, 28));
                Put("Bubbles", Puffs(plain ? 16 : 44, 4.2f, 0.8f, 51 + side), under, foot, 90f, bubbles).CustomAabb = new Aabb(new Vector3(-8, -Bubbles - 2f, -8), new Vector3(16, Bubbles + 3f, 16));
                var s = new AudioStreamPlayer3D { Name = "Roar" + side, Position = foot, UnitSize = 16f, MaxDistance = Heard, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance };
                AddChild(s);
                sounds.Add(s);
            }
            // (where the sea foams: in the world)
            Vector3 a = GlobalTransform * V(PalacePlan.PourFoot, -1), b = GlobalTransform * V(PalacePlan.PourFoot, 1);
            RenderingServer.GlobalShaderParameterSet("hw_pour", new Vector4(a.X, a.Z, b.X, b.Z));
        }

        public override void _ExitTree() => RenderingServer.GlobalShaderParameterSet("hw_pour", new Vector4(1e6f, 1e6f, 1e6f, 1e6f));

        /// <summary>The falling water: two sheets, the second a little behind the first and slower off the lip.</summary>
        static Mesh Sheets(int side)
        {
            const int cols = 12, rows = 26;
            Vector3 at = V(PalacePlan.PourAt, side), way = V(PalacePlan.PourWay, side), across = new(-way.Z, 0f, way.X);
            float time = PalacePlan.PourTime;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var idx = new List<int>();
            for (int sheet = 0; sheet < 2; sheet++)
            {
                int first = v.Count;
                for (int i = 0; i <= rows; i++)
                    for (int j = 0; j <= cols; j++)
                    {
                        // (the lip is round: the water at its sides leaves it farther back, and slower)
                        float f = i / (float)rows, t = f * time, u = -1f + 2f * j / cols, speed = PalacePlan.PourSpeed * (1f - 0.3f * u * u) * (sheet == 0 ? 1f : 0.68f);
                        float wide = PalacePlan.PourWidth * 0.5f * (sheet == 0 ? 1f : 0.8f) * (1f + 0.22f * f);
                        v.Add(at + across * (u * wide) + way * (speed * t - 1.5f * u * u - 0.5f * sheet) - Vector3.Up * (0.5f * PalacePlan.Gravity * t * t + 0.06f * u * u * PalacePlan.QueenSize * 0.1f - 0.12f));
                        n.Add((way + Vector3.Up * 0.2f + across * (0.5f * u)).Normalized()); uv.Add(new Vector2(j / (float)cols, f)); uv2.Add(new Vector2(sheet, time));
                    }
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++) { int a = first + i * (cols + 1) + j, b = a + cols + 1; idx.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); }
            }
            return Made(v, n, uv, uv2, idx);
        }

        /// <summary>So many puffs headed out to `reach` round the middle, about `size` metres each.</summary>
        internal static Mesh Puffs(int count, float reach, float size, int seed)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var idx = new List<int>();
            for (int k = 0; k < count; k++)
            {
                float a = k * 2.399963f, r = reach * Mathf.Sqrt(Faceted.H(seed, k)), big = size * (0.65f + 0.7f * Faceted.H(seed + 1, k)), ph = (k + Faceted.H(seed + 2, k)) / count;
                int first = v.Count;
                for (int c = 0; c < 4; c++)
                {
                    v.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); n.Add(Vector3.Up);
                    uv.Add(new Vector2(c == 1 || c == 2 ? 1f : 0f, c >= 2 ? 1f : 0f)); uv2.Add(new Vector2(ph, big));
                }
                idx.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            return Made(v, n, uv, uv2, idx);
        }

        internal static Mesh Made(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Vector2> uv2, List<int> idx)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = n.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arrays[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); arrays[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var m = new ArrayMesh();
            PlainMeshes.AddSurface(m, arrays);
            return m;
        }

        /// <summary>eye: the camera's place in the palace's frame; under: how far it is under water, 0..1.</summary>
        public void Step(Vector3 eye, float under)
        {
            // (from below only the bubbles are seen: the rest would be painted over the surface)
            bool below = under > 0.5f;
            foreach (var f in falls) f.Visible = !below;
            foreach (var f in sprays) f.Visible = !below;
            foreach (var f in bubbles) f.Visible = below;
            for (int i = 0; i < sounds.Count; i++)
            {
                var s = sounds[i];
                bool near = eye.DistanceSquaredTo(s.Position) < Heard * Heard;
                if (!near) { if (s.Playing) s.Stop(); continue; }
                if (s.Stream == null)
                {
                    if (SeaSound.Get(ref roar, PalaceSounds.RenderFall) is not { } wav) continue;
                    s.Stream = SeaSound.Looped(wav);
                }
                float db = below ? -13f : -3f;
                if (!Mathf.IsEqualApprox(s.VolumeDb, db)) s.VolumeDb = db;
                float cut = below ? 500f : 5000f;
                if (!Mathf.IsEqualApprox(s.AttenuationFilterCutoffHz, cut)) s.AttenuationFilterCutoffHz = cut;
                // (each from a place of its own in the sound, so the two are not one)
                if (!s.Playing) s.Play(i * 2.7f);
            }
        }
    }
}
