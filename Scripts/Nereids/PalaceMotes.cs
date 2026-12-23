// What drifts in the still water over Pearlspire's grounds: specks that catch the light by day and glimmer here and there
// at night, all round the camera (one mesh, moved by Shaders/seamotes.gdshader alone); it is by them that one feels how one swims.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;

namespace Hearthwick.Nereids
{
    public sealed partial class PalaceMotes : MeshInstance3D
    {
        ShaderMaterial mat;

        public override void _Ready()
        {
            Name = "Motes";
            int count = GraphicsFeature.Started.PlainShapes ? 260 : 900;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var idx = new List<int>();
            for (int k = 0; k < count; k++)
            {
                float big = 0.006f + 0.016f * Mathf.Pow(Faceted.H(83, k), 3f);
                int first = v.Count;
                for (int c = 0; c < 4; c++)
                {
                    v.Add(new Vector3(Faceted.H(80, k), Faceted.H(81, k), Faceted.H(82, k))); n.Add(Vector3.Up);
                    uv.Add(new Vector2(c == 1 || c == 2 ? 1f : 0f, c >= 2 ? 1f : 0f)); uv2.Add(new Vector2((k * 0.618034f) % 1f, big));
                }
                idx.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            Mesh = PalaceCascades.Made(v, n, uv, uv2, idx);
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/seamotes.gdshader"), RenderPriority = 4 };   // (over the water's surface, seen from below)
            MaterialOverride = mat;
            CastShadow = ShadowCastingSetting.Off;
            // (they are wherever the camera is over the grounds)
            CustomAabb = new Aabb(new Vector3(-250, -90, -250), new Vector3(500, 100, 500));
            Visible = false;
        }

        /// <summary>much: how much of them there is to see, 0..1; water: its colour here.</summary>
        public void Step(float much, Color water)
        {
            Visible = much > 0.02f;
            if (!Visible) return;
            mat.SetShaderParameter(Names.Of("strength"), much);
            mat.SetShaderParameter(Names.Of("water"), water);
        }
    }
}
