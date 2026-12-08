// A dressing room for the character creator when it dresses someone other than the player (a resident of a house):
// a world of its own in a viewport behind the creator's panel, with a stand-in rig on a round rug, lit like a warm
// afternoon and framed as the creator camera frames the player (a little to the right, so the panel fits on the left).
// Drag on it (or A / D) to turn the character.
using Godot;
using Hearthwick.Characters;

namespace Hearthwick.UI
{
    public sealed partial class CreatorStage : SubViewportContainer
    {
        SubViewport view;
        CharacterRig rig;
        bool dragging;

        /// <summary>The stand-in's yaw (0 faces the camera).</summary>
        public float Facing;

        public override void _Ready()
        {
            Stretch = true;
            MouseFilter = MouseFilterEnum.Stop;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
            AddChild(view);

            var env = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Color.FromHtml("#e9d6b4"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Color.FromHtml("#fff1dc"),
                AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
            };
            view.AddChild(new WorldEnvironment { Environment = env });
            var sun = new DirectionalLight3D { LightEnergy = 1.1f, LightColor = Color.FromHtml("#fff4e0"), ShadowEnabled = true };
            view.AddChild(sun);
            sun.RotationDegrees = new Vector3(-50f, 200f, 0f);
            var fill = new DirectionalLight3D { LightEnergy = 0.3f, LightColor = Color.FromHtml("#dbe6ff") };
            view.AddChild(fill);
            fill.RotationDegrees = new Vector3(-20f, 30f, 0f);

            // a round rug to stand on, on a floor that fades into the backdrop
            var floorMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#e9d6b4"), Roughness = 1f };
            view.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(40, 40), Material = floorMat } });
            var rugMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#b5523b"), Roughness = 1f };
            view.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.85f, BottomRadius = 0.88f, Height = 0.03f, RadialSegments = 40, Material = rugMat }, Position = new Vector3(0, 0.015f, 0) });
            var rimMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#e8b04a"), Roughness = 1f };
            view.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 0.032f, RadialSegments = 40, Material = rimMat }, Position = new Vector3(0, 0.016f, 0) });
            var inMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#b5523b"), Roughness = 1f };
            view.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.62f, Height = 0.034f, RadialSegments = 40, Material = inMat }, Position = new Vector3(0, 0.017f, 0) });

            rig = new CharacterRig { Name = "StandIn" };
            view.AddChild(rig);
            rig.Position = new Vector3(0, 0.034f, 0);

            // as CameraDirector.CreatorView frames the player (facing -Z: in front is -Z, its right +X)
            var cam = new Camera3D { Fov = 70f, Current = true };
            view.AddChild(cam);
            cam.Position = new Vector3(0.45f, 1.05f, -3.0f);
            cam.LookAt(new Vector3(0.42f, 0.78f, 0f), Vector3.Up);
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
            if (GetViewport().GuiGetFocusOwner() is not LineEdit)
            {
                if (Input.IsActionPressed(Core.GameInput.Left)) Facing -= (float)delta * 2f;
                if (Input.IsActionPressed(Core.GameInput.Right)) Facing += (float)delta * 2f;
            }
            rig.Rotation = new Vector3(0, Facing, 0);
        }
    }
}
