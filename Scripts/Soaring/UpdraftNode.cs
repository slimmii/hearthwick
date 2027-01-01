// A column of rising air (Model/SoarAir.cs) as whoever flies sees it: threads of light winding up round it, and a shaft in its middle that is
// seen from afar (Shaders/updraft.gdshader moves them). Flown through, it shoots up and is gone.
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Soaring.Model;
using Hearthwick.World;

namespace Hearthwick.Soaring
{
    public sealed partial class UpdraftNode : Node3D
    {
        const float High = 210f, Gone = 0.9f;
        static readonly System.Collections.Generic.Dictionary<int, CylinderMesh> walls = new();
        static CylinderMesh shaft;
        static ShaderMaterial outer, inner;

        public readonly Updraft Of;
        MeshInstance3D wall, core;
        float gone = -1f, faded = 1f, next = -1f, shownGone = -1f;

        public UpdraftNode(Updraft u) { Of = u; Name = "Updraft" + u.Index; }

        /// <summary>Reads the shader and has it made ready for the card before anybody flies.</summary>
        public static void Prepare()
        {
            if (outer != null) return;
            var s = GD.Load<Shader>("res://Shaders/updraft.gdshader");
            outer = new ShaderMaterial { Shader = s, RenderPriority = 3 }; inner = new ShaderMaterial { Shader = s, RenderPriority = 3 };
            inner.SetShaderParameter("core", 1f);
            shaft = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, CapTop = false, CapBottom = false, RadialSegments = 12, Rings = 1, Material = inner };
        }

        public override void _Ready()
        {
            Prepare();
            int key = Mathf.RoundToInt(Of.Wide * 10f);
            if (!walls.TryGetValue(key, out var mesh)) walls[key] = mesh = new CylinderMesh { TopRadius = Of.Wide * 1.06f, BottomRadius = Of.Wide * 0.94f, Height = 1f, CapTop = false, CapBottom = false, RadialSegments = 40, Rings = 1, Material = outer };
            // (from under the lowest anybody can be there to over the highest)
            float foot = Mathf.Max(Of.Ground - 2f, Of.Height - High * 0.5f), top = Mathf.Max(foot + 90f, Of.Height + High * 0.5f);
            Position = new Vector3(Of.At.X, (foot + top) * 0.5f, Of.At.Z);
            MeshInstance3D Put(string name, Mesh m, float far) { var n = new MeshInstance3D { Name = name, Mesh = m, Scale = new Vector3(1f, top - foot, 1f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = far }; AddChild(n); GraphicsFeature.Keep(n); return n; }
            wall = Put("Wall", mesh, 780f);
            core = Put("Core", shaft, 2400f);
            core.ExtraCullMargin = 30f;
        }

        public void Go() { if (gone < 0f) gone = 0f; }

        /// <summary>A frame: where it is so long after the leap, whether it is still to be had, and whether it is one of the next ones.</summary>
        public void Step(float dt, float t, bool there, bool nextOne)
        {
            if (gone >= 0f) gone += dt / Gone;
            faded = Mathf.MoveToward(faded, there || gone >= 0f ? 0f : 1f, dt * 1.2f);
            float g = Mathf.Max(faded, Mathf.Clamp(gone, 0f, 1f)), n = Mathf.MoveToward(next < 0f ? 0f : next, nextOne ? 1f : 0f, dt * 1.5f);
            bool show = g < 0.999f;
            if (Visible != show) Visible = show;
            if (!show) return;
            if (Of.Drift > 0f) { var at = Of.Now(t); Position = new Vector3(at.X, Position.Y, at.Z); }
            if (g != shownGone) { shownGone = g; wall.SetInstanceShaderParameter(Names.Of("gone"), g); core.SetInstanceShaderParameter(Names.Of("gone"), g); }
            if (n != next) { next = n; wall.SetInstanceShaderParameter(Names.Of("next"), n); core.SetInstanceShaderParameter(Names.Of("next"), n); }
        }
    }
}
