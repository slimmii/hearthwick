// The game's materials. Almost everything is drawn with one toon shader (Shaders/toon.gdshader) and vertex colours, so
// a whole house or prop is a single mesh with one material; patterned surfaces (stone, planks, roof tiles) share one
// material per pattern and get their colour from the vertex colours too.
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class Mat
    {
        static Shader toon;
        static readonly Dictionary<string, ShaderMaterial> cache = new();

        public static Shader ToonShader => toon ??= GD.Load<Shader>("res://Shaders/toon.gdshader");

        /// <summary>Plain vertex-coloured toon material (shared).</summary>
        public static ShaderMaterial Toon => Get("toon", () => New());

        /// <summary>Vertex colour x a greyscale pattern (ProcTex), UVs in metres / scale.</summary>
        public static ShaderMaterial Pattern(string pattern, float mix = 1f) => Get("pat:" + pattern + mix, () =>
        {
            var m = New();
            m.SetShaderParameter("pattern", ProcTex.Get(pattern));
            m.SetShaderParameter("pattern_mix", mix);
            return m;
        });

        /// <summary>A mermaid's scales and fins: a wet sheen at the edges, the scales' pattern or none; in the dark of
        /// the sea they shine of themselves (Diving/MermaidGlow.cs).</summary>
        public static ShaderMaterial Fishy(bool scales) => Get("fishy:" + scales, () =>
        {
            var m = New();
            if (scales) { m.SetShaderParameter("pattern", ProcTex.Get("scales")); m.SetShaderParameter("pattern_mix", 0.85f); }
            m.SetShaderParameter("rim", scales ? 0.75f : 0.5f);
            m.SetShaderParameter("sea_glow", scales ? 0.35f : 0.28f);
            return m;
        });

        /// <summary>Glows warmly at night (windows, lantern glass, fire).</summary>
        public static ShaderMaterial NightGlow => Get("glow", () =>
        {
            var m = New();
            m.SetShaderParameter("night_emission", 1.6f);
            m.SetShaderParameter("rim", 0.0f);
            return m;
        });

        /// <summary>Always emissive (fire, magic).</summary>
        public static ShaderMaterial Emissive => Get("emissive", () =>
        {
            var m = New();
            m.SetShaderParameter("emission", new Color(0.9f, 0.5f, 0.15f));
            m.SetShaderParameter("rim", 0.0f);
            return m;
        });

        /// <summary>See-through ghost for build previews (tinted by the vertex colours).</summary>
        public static StandardMaterial3D Ghost(Color tint)
        {
            string key = "ghost:" + tint.ToHtml();
            if (ghosts.TryGetValue(key, out var g)) return g;
            g = new StandardMaterial3D
            {
                AlbedoColor = tint,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                NoDepthTest = false,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            ghosts[key] = g;
            return g;
        }
        static readonly Dictionary<string, StandardMaterial3D> ghosts = new();

        /// <summary>Unshaded vertex colours (overlays: the build grid, markers).</summary>
        public static StandardMaterial3D Overlay(float alpha = 1f, bool noDepth = false)
        {
            string key = $"ov:{alpha}:{noDepth}";
            if (ghosts.TryGetValue(key, out var g)) return g;
            g = new StandardMaterial3D
            {
                AlbedoColor = new Color(1, 1, 1, alpha),
                Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                NoDepthTest = noDepth,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                RenderPriority = noDepth ? 10 : 0,
            };
            ghosts[key] = g;
            return g;
        }

        static ShaderMaterial New() => new ShaderMaterial { Shader = ToonShader };

        static ShaderMaterial Get(string key, System.Func<ShaderMaterial> make)
        {
            if (!cache.TryGetValue(key, out var m)) cache[key] = m = make();
            return m;
        }

        /// <summary>The global shader parameters every material reads (registered once at start).</summary>
        /// <summary>(Declared in project.godot [shader_globals]: hw_night, hw_time.)</summary>
        public static void RegisterGlobals() { }
    }
}
