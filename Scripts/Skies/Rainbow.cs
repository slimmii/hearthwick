// The rainbow: it stands opposite the sun while the sky clears up after rain (Skies/Model/Weather.cs: Rainbow), a ring drawn
// by Shaders/rainbow.gdshader some hundred metres from the camera, wherever that goes. A real one sinks below the horizon
// while the sun is high; this one only sinks a third as far, so there is one to be seen at any hour of the day.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;

namespace Hearthwick.Skies
{
    public sealed partial class Rainbow : MeshInstance3D
    {
        const int Posts = 72;
        /// <summary>How far its middle sinks as the sun climbs.</summary>
        const float Sinks = 0.34f;
        ShaderMaterial mat;

        /// <summary>The way to the middle of the ring.</summary>
        public static Vector3 Middle(Vector3 sun)
        {
            var flat = new Vector3(-sun.X, 0f, -sun.Z);
            flat = flat.LengthSquared() > 1e-5f ? flat.Normalized() : Vector3.Forward;
            float down = Mathf.Asin(Mathf.Clamp(sun.Y, -1f, 1f)) * Sinks;
            return flat * Mathf.Cos(down) - Vector3.Up * Mathf.Sin(down);
        }

        public override void _Ready()
        {
            mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/rainbow.gdshader") };
            var v = new Vector3[(Posts + 1) * 2]; var uv = new Vector2[v.Length]; var idx = new int[Posts * 6];
            for (int i = 0; i <= Posts; i++)
                for (int k = 0; k < 2; k++) uv[i * 2 + k] = new Vector2(i / (float)Posts, k);
            for (int i = 0; i < Posts; i++)
            {
                int a = i * 2, o = i * 6;
                idx[o] = a; idx[o + 1] = a + 1; idx[o + 2] = a + 3; idx[o + 3] = a; idx[o + 4] = a + 3; idx[o + 5] = a + 2;
            }
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = v;
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            arrays[(int)Mesh.ArrayType.Index] = idx;
            var mesh = new ArrayMesh();
            PlainMeshes.AddSurface(mesh, arrays);
            mesh.SurfaceSetMaterial(0, mat);
            Mesh = mesh;
            // (the shader puts it where it is: never out of view, and drawn before what is nearer and see-through)
            CustomAabb = new Aabb(new Vector3(-9000, -9000, -9000), new Vector3(18000, 18000, 18000));
            SortingOffset = -3000f;
            CastShadow = ShadowCastingSetting.Off;
            Visible = false;
        }

        public void Stand(DayNight time, float strength)
        {
            strength *= (1f - time.Night) * (1f - time.Submerged) * (1f - time.Underground);
            Visible = strength > 0.01f;
            if (!Visible) return;
            mat.SetShaderParameter(Names.Of("middle"), Middle(time.SunDir));
            mat.SetShaderParameter(Names.Of("strength"), strength);
            var c = time.SkyHorizon.Lerp(Colors.White, 0.5f);
            mat.SetShaderParameter(Names.Of("light"), c);
        }
    }
}
