// The daylight over Tidecoil as a diver sees it: a few shafts standing down through the dark water onto what it has to show
// (the avenue, the guardians, the gate, the wards, the great serpent's coils), leaning the way the sun does. Only under
// water, only by day (Shaders/seashaft.gdshader).
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Nagas
{
    public sealed partial class NagaShafts : MeshInstance3D
    {
        // where they come down (x, z of the castle's frame), how far (the height they end at), half their width at the top
        static readonly (float X, float Z, float Foot, float R)[] Shafts =
        {
            (-3f, 1f, -36f, 2.6f), (6f, -5f, -36f, 1.8f), (-12f, -20f, -36f, 2.4f), (15f, -22f, -36f, 2.7f), (2f, -30f, -41f, 1.9f), (-7f, -47f, -42f, 2.3f), (8f, -61f, -42f, 2.1f),
            (-4f, -76f, -42f, 2.8f), (-30f, -4f, -30f, 2.6f), (31f, -6f, -30f, 2.3f), (-45f, -22f, -40f, 2.9f), (47f, -25f, -40f, 2.5f), (-37f, 18f, -19f, 2.2f), (39f, 20f, -19f, 2.4f), (-14f, 24f, -18f, 2.6f), (17f, 22f, -18f, 2.2f),
        };
        const float Top = -0.6f;

        ShaderMaterial mat;

        public override void _Ready()
        {
            Name = "Shafts";
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/seashaft.gdshader"), RenderPriority = 3 };   // (over the water's surface, seen from below)
            MaterialOverride = mat;
            CastShadow = ShadowCastingSetting.Off;
            ExtraCullMargin = 8f;
            Visible = false;
        }

        /// <summary>Stands them the way the sun does (its direction in the castle's frame; in the water it is steeper).</summary>
        void Lean(Vector3 sun)
        {
            var axis = new Vector3(-sun.X * 0.45f, -Mathf.Max(0.5f, sun.Y), -sun.Z * 0.45f).Normalized();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var idx = new List<int>();
            const int rows = 6;
            for (int k = 0; k < Shafts.Length; k++)
            {
                var s = Shafts[k];
                var foot = new Vector3(s.X, s.Foot, s.Z);
                var top = foot - axis * ((Top - s.Foot) / -axis.Y);
                int first = v.Count;
                for (int i = 0; i <= rows; i++)
                    for (int side = 0; side < 2; side++)
                    {
                        float t = i / (float)rows;
                        v.Add(top.Lerp(foot, t)); n.Add(axis); uv.Add(new Vector2(side, t)); uv2.Add(new Vector2(s.R, (k * 0.381966f) % 1f));
                    }
                for (int i = 0; i < rows; i++) { int a = first + i * 2; idx.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = n.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arrays[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); arrays[(int)Mesh.ArrayType.Index] = idx.ToArray();
            var m = new ArrayMesh();
            PlainMeshes.AddSurface(m, arrays);
            Mesh = m;
            leant = sun;
        }

        Vector3 leant;

        /// <summary>sun: the way to it, in the castle's frame; day: how bright it is, 0..1; murk: the water's fog.</summary>
        public void Step(Vector3 sun, float day, float murk)
        {
            Visible = day > 0.01f;
            if (!Visible) return;
            // (a new lean only where one would see it: it is a mesh of its own)
            if (leant == default || leant.AngleTo(sun) > 0.05f) Lean(sun);
            mat.SetShaderParameter(Names.Of("strength"), day * 0.5f);
            mat.SetShaderParameter(Names.Of("murk"), murk);
        }
    }
}
