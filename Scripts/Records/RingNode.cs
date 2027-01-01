// A ring of the tour in the world (where: Model/TownRings.cs): the hoop across the road (RecordMeshes.Ring), a veil of light in it,
// a column of light over it that is seen from the next town, and what it does when one rides through: it flares, sparks fly out of it, and it
// is gone. And the mark where the ride ends: a low wall of light round the keeper's road, with a column of its own.
// Only the racer's own game has any of it, for as long as their ride lasts.
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Records.Model;

namespace Hearthwick.Records
{
    static class RecordLight
    {
        static Shader shader, solid;
        /// <summary>The column's: laid over the scene, as light added to a bright sky is only white.</summary>
        static Shader Solid => solid ??= new Shader { Code = Shader.Code.Replace("blend_add", "blend_mix") };
        static Shader Shader => shader ??= GD.Load<Shader>("res://Shaders/record_light.gdshader");
        static CylinderMesh column, wall;
        static QuadMesh quad;
        public const float ColumnH = 110f, WallH = 1.8f;
        public static readonly Color Gold = Palette.Hex("#ffc64a"), Pale = Palette.Hex("#8fc4ff");

        static ShaderMaterial Of(int kind, Color tint, float strength, float widen = 0f)
        {
            var m = new ShaderMaterial { Shader = kind == 1 ? Solid : Shader, RenderPriority = 2 };
            m.SetShaderParameter("kind", kind); m.SetShaderParameter("tint", tint); m.SetShaderParameter("strength", strength); m.SetShaderParameter("widen", widen);
            return m;
        }

        static Material[] ready;
        /// <summary>Reads the light's shader and has it made ready for the card, before anybody rides (some 20 ms).</summary>
        public static void Prepare() => ready ??= new Material[] { Of(0, Gold, 1f), Of(1, Gold, 1f), Of(2, Gold, 1f) };

        static MeshInstance3D Made(string name, Mesh mesh, Material m, Vector3 at) => new() { Name = name, Mesh = mesh, MaterialOverride = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

        public static MeshInstance3D Disc(string name, int kind, float half) =>
            Made(name, quad ??= new QuadMesh { Size = new Vector2(2, 2) }, Of(kind, Gold, 1f), Vector3.Zero) is var n ? Scaled(n, half) : null;
        static MeshInstance3D Scaled(MeshInstance3D n, float half) { n.Scale = new Vector3(half, half, 1f); return n; }

        public static MeshInstance3D Column(Color tint)
        {
            column ??= new CylinderMesh { TopRadius = 0.9f, BottomRadius = 0.9f, Height = ColumnH, CapTop = false, CapBottom = false, RadialSegments = 20, Rings = 1 };
            var n = Made("Column", column, Of(1, tint, 0.62f, 130f), Vector3.Up * (ColumnH * 0.5f - 2f));
            // (it is widened by the shader)
            n.ExtraCullMargin = 30f;
            return n;
        }

        public static MeshInstance3D Wall(Color tint)
        {
            wall ??= new CylinderMesh { TopRadius = RecordSpot.Home, BottomRadius = RecordSpot.Home, Height = WallH, CapTop = false, CapBottom = false, RadialSegments = 48, Rings = 1 };
            return Made("Wall", wall, Of(1, tint, 1.1f), Vector3.Up * (WallH * 0.5f - 0.5f));
        }
    }

    public sealed partial class RingNode : Node3D
    {
        const float Flare = 0.8f;
        static Baked mesh;
        public static Baked Hoop => mesh ??= new Baked(RecordMeshes.Ring).Start();

        public readonly TownRing Ring;
        MeshInstance3D hoop, veil, sparks, column;
        OmniLight3D light;
        float gone = -1f;
        /// <summary>Ridden through, and nothing of it left.</summary>
        public bool Over => gone >= Flare;

        public RingNode(TownRing r)
        {
            Ring = r;
            Name = "Ring" + r.Index;
            Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(r.Way.X, r.Way.Z)), new Vector3(r.At.X, r.Ground + TownRing.Up, r.At.Z));
        }

        public override void _Ready()
        {
            float k = Ring.R / RecordMeshes.RingR;
            AddChild(hoop = new MeshInstance3D { Name = "Hoop", Scale = Vector3.One * k, VisibilityRangeEnd = 420f });
            AddChild(veil = RecordLight.Disc("Veil", 0, Ring.R));
            veil.VisibilityRangeEnd = 420f;
            AddChild(sparks = RecordLight.Disc("Sparks", 2, Ring.R * 2.2f));
            sparks.Visible = false;
            AddChild(column = RecordLight.Column(RecordLight.Gold));
            AddChild(light = new OmniLight3D { LightColor = RecordLight.Gold, LightEnergy = 1.1f, OmniRange = 9f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 30f });
        }

        /// <summary>Somebody rode through.</summary>
        public void Go() { if (gone < 0f) { gone = 0f; sparks.Visible = true; column.Visible = false; } }

        public override void _Process(double delta)
        {
            if (hoop.Mesh == null && Hoop.Built) hoop.Mesh = Hoop.Mesh;
            if (gone < 0f || Over) return;
            gone += (float)delta;
            float t = Mathf.Clamp(gone / Flare, 0f, 1f), k = Ring.R / RecordMeshes.RingR;
            ((ShaderMaterial)veil.MaterialOverride).SetShaderParameter(Names.Of("burst"), t);
            ((ShaderMaterial)sparks.MaterialOverride).SetShaderParameter(Names.Of("burst"), t);
            hoop.Scale = Vector3.One * (k * (1f + 0.12f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 1.6f))) * (1f - Mathf.SmoothStep(0.45f, 1f, t)) + 1e-3f);
            veil.Scale = new Vector3(Ring.R, Ring.R, 1f) * (1f - 0.9f * Mathf.SmoothStep(0.5f, 1f, t));
            light.LightEnergy = 1.1f + 5f * t * (1f - t);
            if (Over) Visible = false;
        }
    }

    /// <summary>Where the ride ends, once every ring is done.</summary>
    public sealed partial class FinishNode : Node3D
    {
        public override void _Ready()
        {
            AddChild(RecordLight.Wall(RecordLight.Pale));
            AddChild(RecordLight.Column(RecordLight.Pale));
        }
    }

    /// <summary>A steed that goes: a burst of light where it stood.</summary>
    public sealed partial class SteedGone : Node3D
    {
        float t;
        MeshInstance3D sparks;

        public override void _Ready() => AddChild(sparks = RecordLight.Disc("Sparks", 2, 3.2f));

        public override void _Process(double delta)
        {
            t += (float)delta / 0.9f;
            if (t >= 1f) { QueueFree(); return; }
            ((ShaderMaterial)sparks.MaterialOverride).SetShaderParameter(Names.Of("burst"), t);
            if (GetViewport()?.GetCamera3D() is { } cam) { var d = cam.GlobalPosition - GlobalPosition; Rotation = new Vector3(0f, Mathf.Atan2(d.X, d.Z), 0f); }
        }
    }
}
