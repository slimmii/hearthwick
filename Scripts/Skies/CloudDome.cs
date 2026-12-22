// The clouds of the sky: real volumes of cloud, marched through (Shaders/cloud_dome.gdshader) and painted into a panorama
// that the sky (Shaders/sky.gdshader) shows. Clouds change slowly, so a panorama is painted a strip a frame over a second
// or two, and the sky passes from the last whole one to the next, moving each along with the wind meanwhile: many steps a
// ray for a small, steady share of every frame, the same at any resolution of the screen. There are three: the two shown
// and the one at work, taking turns. A leap of the clock or of the weather (Redraw) is painted whole, at once.
//
// How fine it is painted is the graphics' row "Clouds" (GraphicsPreset.Clouds, Sizes below).
using System;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Skies.Model;
using Hearthwick.World;

namespace Hearthwick.Skies
{
    public sealed partial class CloudDome : Node
    {
        /// <summary>How finely they are painted: across and up the panorama, the steps of a ray and of the light's; and how
        /// long a whole panorama takes, seconds.</summary>
        public readonly record struct Fineness(int W, int H, int Steps, int Light, float Period);
        public static readonly Fineness[] Sizes = { new(1024, 288, 36, 4, 2.8f), new(2048, 512, 56, 5, 1.6f), new(3072, 768, 72, 6, 1.6f) };

        /// <summary>The map of where clouds stand is this wide, and their shadows are cast from this high (Shaders/cloud_dome.gdshader
        /// MAP_METRES, clouds.gdshaderinc).</summary>
        public const float MapMetres = 9600f, ShadeHeight = 1150f;
        /// <summary>After this many metres of wind everything the clouds are read from has come round again.</summary>
        public const double Round = 576000.0;

        sealed class Pano
        {
            public SubViewport View;
            public ColorRect Brush;
            public ShaderMaterial Mat;
            public Vector2 Drift;
            public ViewportTexture Tex;
        }

        /// <summary>What the clouds are like now (the weather sets them, World/DayNight.cs).</summary>
        public float Cover = 0.45f, Deck, Heavy, Wisps = 0.5f;

        readonly Pano[] panos = new Pano[3];
        int older, newer = 1, work = 2, turn;
        float done;          // how much of the one at work is painted, 0..1
        bool begun, whole = true, ready;
        Task<(byte[] Map, byte[] Shape, byte[] Detail)> making;
        Fineness fine;

        /// <summary>Where the clouds stand and how high they heap (Skies/Model/CloudNoise.cs), for the shadows on the ground.</summary>
        public ImageTexture Map { get; private set; }
        /// <summary>The billows, large and small (the wall of cloud is made of them too, World/Clouds.Wall.cs).</summary>
        public ImageTexture3D Shape { get; private set; }
        public ImageTexture3D Detail { get; private set; }
        /// <summary>There are clouds to show.</summary>
        public bool Ready => ready;
        public Fineness Fine => fine;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            making = Task.Run(() => (CloudNoise.Map(), CloudNoise.Shape(), CloudNoise.Detail()));
        }

        static ImageTexture3D Volume(byte[] px, int n)
        {
            var slices = new Godot.Collections.Array<Image>();
            for (; n >= 1; px = CloudNoise.Halved(px, n), n /= 2)
            {
                for (int z = 0; z < n; z++) slices.Add(Image.CreateFromData(n, n, false, Image.Format.R8, px.AsSpan(z * n * n, n * n).ToArray()));
                if (n == 1) break;
            }
            int size = slices[0].GetWidth();
            var t = new ImageTexture3D();
            var e = t.Create(Image.Format.R8, size, size, size, true, slices);
            if (e != Error.Ok) GD.PrintErr($"[clouds] no 3D texture: {e}");
            GC.KeepAlive(slices);
            return t;
        }

        void Build()
        {
            foreach (var p in panos) p?.View.QueueFree();
            fine = Sizes[Math.Clamp(GraphicsFeature.Preset.Clouds, 0, Sizes.Length - 1)];
            var shader = GD.Load<Shader>("res://Shaders/cloud_dome.gdshader");
            for (int i = 0; i < 3; i++)
            {
                var view = new SubViewport
                {
                    Name = "Clouds" + i, Size = new Vector2I(fine.W, fine.H), TransparentBg = true, UseHdr2D = true, Disable3D = true,
                    RenderTargetClearMode = SubViewport.ClearMode.Never, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
                    GuiDisableInput = true, Msaa2D = Viewport.Msaa.Disabled,
                };
                var mat = new ShaderMaterial { Shader = shader };
                mat.SetShaderParameter(Names.Of("map_tex"), Map);
                mat.SetShaderParameter(Names.Of("shape_tex"), Shape);
                mat.SetShaderParameter(Names.Of("detail_tex"), Detail);
                mat.SetShaderParameter(Names.Of("pano"), new Vector2(fine.W, fine.H));
                mat.SetShaderParameter(Names.Of("steps"), fine.Steps);
                mat.SetShaderParameter(Names.Of("light_steps"), fine.Light);
                var brush = new ColorRect { Material = mat, Size = new Vector2(fine.W, fine.H) };
                view.AddChild(brush);
                AddChild(view);
                panos[i] = new Pano { View = view, Brush = brush, Mat = mat, Tex = view.GetTexture() };
            }
            whole = true; begun = false; ready = false;
        }

        /// <summary>Another shader for the clouds (the sky_debug MCP tool), null for the game's own.</summary>
        public void Try(Shader s)
        {
            foreach (var p in panos) if (p != null) p.Mat.Shader = s ?? GD.Load<Shader>("res://Shaders/cloud_dome.gdshader");
            Redraw();
        }

        /// <summary>The clock or the weather has leapt: the clouds are painted anew at once.</summary>
        public void Redraw() { whole = true; begun = false; }

        /// <summary>The panoramas painted afresh in another size (the graphics have changed).</summary>
        public void Resize()
        {
            if (Map != null && fine != Sizes[Math.Clamp(GraphicsFeature.Preset.Clouds, 0, Sizes.Length - 1)]) Build();
        }

        /// <summary>Paints on. drift: how far the wind has carried the clouds (metres); light: what lights them. True when the
        /// sky must be told of it this very frame (another panorama is at work now).</summary>
        public bool Paint(double delta, Vector2 drift, Vector3 light)
        {
            if (Map == null)
            {
                if (!making.IsCompleted) return false;
                var (m, s, d) = making.Result;
                making = null;
                var img = Image.CreateFromData(CloudNoise.MapSize, CloudNoise.MapSize, false, Image.Format.Rg8, m);
                img.GenerateMipmaps();
                Map = ImageTexture.CreateFromImage(img);
                Shape = Volume(s, CloudNoise.ShapeSize);
                Detail = Volume(d, CloudNoise.DetailSize);
                Build();
            }
            bool changed = false;
            if (begun && done >= 1f)
            {
                // (it was finished in the last frame) it is the newest now, and the oldest is painted over
                panos[work].View.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
                older = whole ? work : newer;
                newer = work;
                whole = false;
                work = older != 0 && newer != 0 ? 0 : older != 1 && newer != 1 ? 1 : 2;
                begun = false; ready = true; changed = true;
            }
            var p = panos[work];
            if (!begun)
            {
                begun = true; done = 0f; turn = (turn + 1) % 64;
                p.Drift = drift;
                var last = panos[newer];
                p.Mat.SetShaderParameter(Names.Of("last_tex"), last.Tex);
                p.Mat.SetShaderParameter(Names.Of("last_moved"), drift - last.Drift);
                p.Mat.SetShaderParameter(Names.Of("keep"), whole ? 0f : 0.55f);
                p.Mat.SetShaderParameter(Names.Of("turn"), turn);
                p.Mat.SetShaderParameter(Names.Of("drift"), drift);
                p.Mat.SetShaderParameter(Names.Of("light_dir"), light);
                p.Mat.SetShaderParameter(Names.Of("cover"), Cover);
                p.Mat.SetShaderParameter(Names.Of("deck"), Deck);
                p.Mat.SetShaderParameter(Names.Of("heavy"), Heavy);
                p.Mat.SetShaderParameter(Names.Of("wisps"), Wisps);
            }
            float from = done;
            done = whole ? 1f : MathF.Min(1f, done + Math.Clamp((float)delta, 0.002f, 0.1f) / fine.Period);
            float x0 = MathF.Floor(from * fine.W), x1 = MathF.Ceiling(done * fine.W);
            p.Brush.Position = new Vector2(x0, 0f);
            p.Brush.Size = new Vector2(x1 - x0, fine.H);
            p.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            return changed;
        }

        /// <summary>Tells the sky which panoramas to show and how far the wind has moved them since they were painted.</summary>
        public void Show(ShaderMaterial sky, Vector2 drift)
        {
            sky.SetShaderParameter(Names.Of("cloud_on"), ready ? 1f : 0f);
            if (!ready) return;
            sky.SetShaderParameter(Names.Of("pano_a"), panos[older].Tex);
            sky.SetShaderParameter(Names.Of("pano_b"), panos[newer].Tex);
            sky.SetShaderParameter(Names.Of("moved_a"), drift - panos[older].Drift);
            sky.SetShaderParameter(Names.Of("moved_b"), drift - panos[newer].Drift);
            sky.SetShaderParameter(Names.Of("pano_mix"), begun && !whole ? done : 1f);
        }

        /// <summary>What painting costs (the sky_debug MCP tool): the viewports that measure themselves.</summary>
        public void Measure(bool on) { foreach (var p in panos) if (p != null) RenderingServer.ViewportSetMeasureRenderTime(p.View.GetViewportRid(), on); }
        public double Measured
        {
            get
            {
                double ms = 0;
                foreach (var p in panos) if (p != null && p.View.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled) ms += RenderingServer.ViewportGetMeasuredRenderTimeGpu(p.View.GetViewportRid());
                return ms;
            }
        }
    }
}
