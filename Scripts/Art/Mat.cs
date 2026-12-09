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
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ShaderMaterial> cache = new();

        public static Shader ToonShader { get { lock (cache) return toon ??= GD.Load<Shader>("res://Shaders/toon.gdshader"); } }

        /// <summary>Plain vertex-coloured toon material (shared).</summary>
        public static ShaderMaterial Toon => Get("toon", () => New());

        /// <summary>Vertex colour x a greyscale pattern (ProcTex), UVs in metres / scale.</summary>
        public static ShaderMaterial Pattern(string pattern, float mix = 1f)
        {
            if (patterns.TryGetValue((pattern, mix), out var got)) return got;
            lock (cache)
            {
                if (patterns.TryGetValue((pattern, mix), out got)) return got;
                var m = New();
                m.SetShaderParameter("pattern", ProcTex.Get(pattern));
                m.SetShaderParameter("pattern_mix", mix);
                patterns[(pattern, mix)] = m;
                return m;
            }
        }
        static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, float), ShaderMaterial> patterns = new();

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

        // (meshes are built on worker threads too: LotsFeature builds every lot's at once)
        static ShaderMaterial Get(string key, System.Func<ShaderMaterial> make)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            lock (cache)
            {
                if (!cache.TryGetValue(key, out m)) cache[key] = m = make();
                return m;
            }
        }

        /// <summary>Makes the shared materials (and the patterns' textures) now, on the main thread, before meshes are built
        /// on worker threads.</summary>
        public static void Warm()
        {
            _ = Toon; _ = NightGlow; _ = Emissive;
            foreach (var name in ProcTex.Names) Pattern(name);
        }

        /// <summary>The global shader parameters every material reads (registered once at start).</summary>
        /// <summary>(Declared in project.godot [shader_globals]: hw_night, hw_time.)</summary>
        public static void RegisterGlobals() { }
    }
}
