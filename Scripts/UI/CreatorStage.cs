// A dressing room for the character creator when it dresses someone other than the player (a resident of a house):
// a world of its own in a viewport behind the creator's panel, with a stand-in rig on a round rug, lit like a warm
// afternoon and framed as the creator camera frames the player (a little to the right, so the panel fits on the left).
// Drag on it (or A / D) to turn the character. Sea(true) puts it under water, over the sand, for choosing a mermaid's
// tail: the stand-in hangs there as one, the camera a little further off.
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;

namespace Hearthwick.UI
{
    public sealed partial class CreatorStage : SubViewportContainer
    {
        SubViewport view;
        CharacterRig rig;
        bool dragging, sea;
        Godot.Environment env;
        StandardMaterial3D floorMat;
        DirectionalLight3D sun, fill;
        Camera3D cam;
        Node3D rug, seabed;
        float clock;

        /// <summary>The stand-in's yaw (0 faces the camera).</summary>
        public float Facing;

        public override void _Ready()
        {
            Stretch = true;
            MouseFilter = MouseFilterEnum.Stop;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
            AddChild(view);

            env = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Color.FromHtml("#e9d6b4"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Color.FromHtml("#fff1dc"),
                AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
            };
            view.AddChild(new WorldEnvironment { Environment = env });
            sun = new DirectionalLight3D { LightEnergy = 1.1f, LightColor = Color.FromHtml("#fff4e0"), ShadowEnabled = true };
            view.AddChild(sun);
            sun.RotationDegrees = new Vector3(-50f, 200f, 0f);
            fill = new DirectionalLight3D { LightEnergy = 0.3f, LightColor = Color.FromHtml("#dbe6ff") };
            view.AddChild(fill);
            fill.RotationDegrees = new Vector3(-20f, 30f, 0f);

            // a round rug to stand on, on a floor that fades into the backdrop
            rug = new Node3D();
            view.AddChild(rug);
            floorMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#e9d6b4"), Roughness = 1f };
            view.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(40, 40), Material = floorMat } });
            var rugMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#b5523b"), Roughness = 1f };
            rug.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.85f, BottomRadius = 0.88f, Height = 0.03f, RadialSegments = 40, Material = rugMat }, Position = new Vector3(0, 0.015f, 0) });
            var rimMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#e8b04a"), Roughness = 1f };
            rug.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 0.032f, RadialSegments = 40, Material = rimMat }, Position = new Vector3(0, 0.016f, 0) });
            var inMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#b5523b"), Roughness = 1f };
            rug.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.62f, Height = 0.034f, RadialSegments = 40, Material = inMat }, Position = new Vector3(0, 0.017f, 0) });

            rig = new CharacterRig { Name = "StandIn" };
            view.AddChild(rig);
            rig.Position = new Vector3(0, 0.034f, 0);

            // as CameraDirector.CreatorView frames the player (facing -Z: in front is -Z, its right +X)
            cam = new Camera3D { Fov = 70f, Current = true };
            view.AddChild(cam);
            Frame();
        }

        void Frame()
        {
            cam.Position = sea ? new Vector3(0.62f, 1.3f, -3.15f) : new Vector3(0.45f, 1.05f, -3.0f);
            cam.LookAt(sea ? new Vector3(0.58f, 1.1f, 0f) : new Vector3(0.42f, 0.78f, 0f), Vector3.Up);
        }

        /// <summary>Under water (a mermaid's look), or the room with the rug.</summary>
        public void Sea(bool on)
        {
            if (sea == on || rig == null) return;
            sea = on;
            rug.Visible = !on;
            if (on && seabed == null) { seabed = Seabed(); view.AddChild(seabed); }
            if (seabed != null) seabed.Visible = on;
            env.BackgroundColor = Color.FromHtml(on ? "#3f9fb6" : "#e9d6b4");
            env.AmbientLightColor = Color.FromHtml(on ? "#d5f2f4" : "#fff1dc");
            env.AmbientLightEnergy = on ? 0.62f : 0.55f;
            env.FogEnabled = on;
            env.FogLightColor = env.BackgroundColor;
            env.FogLightEnergy = 1f;
            env.FogSunScatter = 0f;
            env.FogDensity = 0.075f;
            sun.LightColor = Color.FromHtml(on ? "#e8fffb" : "#fff4e0");
            fill.LightColor = Color.FromHtml(on ? "#9fe6ef" : "#dbe6ff");
            floorMat.AlbedoColor = Color.FromHtml(on ? "#dcc998" : "#e9d6b4");
            rig.SetMermaid(on);
            rig.Swimming = on;
            rig.Grounded = !on;
            rig.WaterLine = on ? 9f : 0f;
            rig.TailRoom = float.NaN;
            rig.Position = new Vector3(0, on ? 0.95f : 0.034f, 0);
            Frame();
        }

        /// <summary>Some rocks, weed and shells on the sand behind.</summary>
        static Node3D Seabed()
        {
            var b = new MeshBuilder();
            Color rock = Color.FromHtml("#8fa3a6"), weed = Color.FromHtml("#4f9a6a"), coral = Color.FromHtml("#f2806b"), pink = Color.FromHtml("#e88cc0");
            foreach (var (x, z, r) in new[] { (-1.9f, 2.6f, 0.75f), (-2.8f, 2.2f, 0.45f), (2.9f, 3.2f, 0.95f), (3.8f, 2.4f, 0.5f), (0.9f, 4.6f, 0.6f) })
                b.Lump(new Vector3(x, r * 0.35f, z), new Vector3(r, r * 0.75f, r * 0.85f), rock.Darkened(0.1f * Faceted.H((int)(x * 10f), 3)), (int)(x * 31f) + 7, 1, 0.16f);
            for (int k = 0; k < 11; k++)
            {
                float x = -3.2f + 0.72f * k + 0.3f * Faceted.H(k, 5), z = 1.9f + 1.8f * Faceted.H(k, 6), h = 0.9f + 1.5f * Faceted.H(k, 7), s = 0.2f * (Faceted.H(k, 8) - 0.5f);
                if (k % 4 == 3)
                    for (int i = 0; i < 5; i++)
                    {
                        float q = i * 1.26f;
                        b.Limb(new Vector3[] { new(x, 0, z), new(x + 0.1f * Mathf.Cos(q), 0.2f, z + 0.1f * Mathf.Sin(q)), new(x + 0.2f * Mathf.Cos(q), 0.42f + 0.1f * Faceted.H(k + i, 9), z + 0.2f * Mathf.Sin(q)) }, new[] { 0.06f, 0.05f, 0.035f }, k % 8 == 3 ? coral : pink, 6, seed: 40 + k + i);
                    }
                else
                    b.Limb(new Vector3[] { new(x, 0, z), new(x + s, h * 0.35f, z), new(x - s, h * 0.7f, z), new(x + s, h, z) }, new[] { 0.05f, 0.075f, 0.06f, 0.015f }, weed.Lerp(Color.FromHtml("#9fc75a"), 0.5f * Faceted.H(k, 10)), 5, seed: 60 + k);
            }
            return b.ToInstance("Seabed");
        }

        /// <summary>Dresses the stand-in.</summary>
        public void Show(Appearance a) => rig?.Build(a);

        /// <summary>Back to facing the camera.</summary>
        public void Reset()
        {
            Facing = 0f;
            dragging = false;
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left) dragging = mb.Pressed;
            if (e is InputEventMouseMotion mm && dragging) Facing += mm.Relative.X * 0.01f;
            AcceptEvent();
        }

        public override void _Process(double delta)
        {
            if (!Visible || rig == null) return;
            if (!Core.GameInput.Typing)
            {
                if (Input.IsActionPressed(Names.Of(Core.GameInput.Left))) Facing -= (float)delta * 2f;
                if (Input.IsActionPressed(Names.Of(Core.GameInput.Right))) Facing += (float)delta * 2f;
            }
            clock += (float)delta;
            if (sea) rig.Position = new Vector3(0, 0.95f + 0.03f * Mathf.Sin(clock * 1.1f), 0);
            rig.Rotation = new Vector3(0, Facing, 0);
        }
    }
}
