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
        // (meshes are made off the main thread too, and look their materials up here)
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ShaderMaterial> cache = new();

        public static Shader ToonShader => toon ??= Surface("res://Shaders/toon.gdshader");

        /// <summary>A shader that has a plain version (SURFACE_SIMPLE: no grain, no faint highlights, fewer readings of its textures),
        /// which is the one on the Low and the Lowest level (PlainSurfaces).</summary>
        public static Shader Surface(string path)
        {
            var full = GD.Load<Shader>(path);
            if (!World.GraphicsFeature.Started.PlainSurfaces) return full;
            var plain = new Shader { Code = "#define SURFACE_SIMPLE\n" + full.Code };
            lock (plains) plains[plain] = path;
            return plain;
        }
        // (a plain version is made here and has no path of its own: which file it is of)
        static readonly Dictionary<Shader, string> plains = new();
        static string FileOf(Shader sh) { lock (plains) return plains.TryGetValue(sh, out var path) ? path : sh.ResourcePath; }

        /// <summary>What a material is to a mesh builder, worked out once: whether it is a toon one (its vertex alpha is the
        /// finish), whether it is one without a pattern (its UVs are for the grain), what its pattern is made of (Auto: goes by
        /// the colour), and whether the creases are shaded on it (not on what shines of itself).</summary>
        sealed record Traits(bool Toon, bool Plain, Finish Finish, bool Shaded);
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Material, Traits> traits = new();

        static Traits Of(Material m) => traits.GetValue(m, static k =>
        {
            if (k is not ShaderMaterial s || s.Shader is not { } sh) return new Traits(false, false, Finish.Auto, false);
            string file = FileOf(sh);
            bool isToon = file == "res://Shaders/toon.gdshader";
            float Num(string name) => s.GetShaderParameter(Names.Of(name)) is var v && v.VariantType == Variant.Type.Float ? (float)v : 0f;
            bool shines = isToon && (Num("night_emission") > 0f || (s.GetShaderParameter(Names.Of("emission")) is var e && e.VariantType == Variant.Type.Color));
            string pattern = null;
            lock (patterns) patterns.TryGetValue(k, out pattern);
            var finish = pattern switch
            {
                "stone" or "brick" or "cobble" or "slate" or "ashlar" or "slabs" => Finish.Stone, "planks" or "boards" or "shingles" => Finish.Wood, "rooftiles" => Finish.Clay,
                "chainmail" => Finish.Metal, "weave" or "quilt" => Finish.Cloth, "scales" => Finish.Wet, "thatch" => Finish.Straw, _ => Finish.Auto,
            };
            return new Traits(isToon, isToon && Num("pattern_mix") <= 0f, finish, !shines && (isToon || file is "res://Shaders/foliage.gdshader" or "res://Shaders/sealife.gdshader"));
        });
        static readonly Dictionary<Material, string> patterns = new();

        public static (bool Toon, bool Plain) Kind(Material m) { var t = Of(m); return (t.Toon, t.Plain); }
        public static Finish FinishOf(Material m) => Of(m).Finish;
        public static bool TakesShade(Material m) => Of(m).Shaded;

        /// <summary>Plain vertex-coloured toon material (shared).</summary>
        public static ShaderMaterial Toon => Get("toon", () => New());

        /// <summary>Vertex colour x a greyscale pattern (ProcTex), UVs in metres / scale.</summary>
        public static ShaderMaterial Pattern(string pattern, float mix = 1f) => Get("pat:" + pattern + mix, () =>
        {
            var m = New();
            m.SetShaderParameter(Names.Of("pattern"), ProcTex.Get(pattern));
            m.SetShaderParameter(Names.Of("pattern_mix"), mix);
            lock (patterns) patterns[m] = pattern;
            return m;
        });

        /// <summary>A mermaid's scales and fins: a wet sheen at the edges, the scales' pattern or none; in the dark of
        /// the sea they shine of themselves (Diving/MermaidGlow.cs).</summary>
        public static ShaderMaterial Fishy(bool scales) => Get("fishy:" + scales, () =>
        {
            var m = New();
            if (scales) { m.SetShaderParameter(Names.Of("pattern"), ProcTex.Get("scales")); m.SetShaderParameter(Names.Of("pattern_mix"), 0.85f); lock (patterns) patterns[m] = "scales"; }
            m.SetShaderParameter(Names.Of("rim"), scales ? 0.75f : 0.5f);
            m.SetShaderParameter(Names.Of("sea_glow"), scales ? 0.35f : 0.28f);
            return m;
        });

        /// <summary>Glows warmly at night (windows, lantern glass, fire).</summary>
        public static ShaderMaterial NightGlow => Get("glow", () =>
        {
            var m = New();
            m.SetShaderParameter(Names.Of("night_emission"), 1.6f);
            m.SetShaderParameter(Names.Of("rim"), 0.0f);
            return m;
        });

        /// <summary>Always emissive (fire, magic).</summary>
        public static ShaderMaterial Emissive => Get("emissive", () =>
        {
            var m = New();
            m.SetShaderParameter(Names.Of("emission"), new Color(0.9f, 0.5f, 0.15f));
            m.SetShaderParameter(Names.Of("rim"), 0.0f);
            return m;
        });

        /// <summary>Flames and coals that move of themselves in whatever mesh they are part of (Shaders/fire.gdshader): put them on it with
        /// MeshBuilder.Flames, which tells the shader where each tongue begins.</summary>
        public static ShaderMaterial Fire => Get("fire", () => new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/fire.gdshader") });

        /// <summary>Does it shine of itself (what is weathered, snowed under or put out leaves it alone or puts it out)?</summary>
        public static bool Shines(Material m) => m == NightGlow || m == Emissive || m == Fire;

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

        static ShaderMaterial New()
        {
            var m = new ShaderMaterial { Shader = ToonShader };
            m.SetShaderParameter(Names.Of("detail_tex"), ProcTex.Detail);
            return m;
        }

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
