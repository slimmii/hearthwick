// The cartwright's yard (where: Model/CarriageYard.cs): the workshop (CartwrightMeshes.cs), a rail behind the places where what was
// bought is put, and Axel before it, who sells carriages (CarriageScreen.cs), brings one's own to the yard and buys them back.
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Carriages.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Carriages
{
    /// <summary>Axel, the cartwright.</summary>
    public sealed partial class Cartwright : Stander
    {
        public CarriagesFeature Feature;
        public override string Called => CarriageYard.Cartwright;
        protected override string Over => Loc.F("{0}, cartwright", Called);
        public override float InteractRadius => 3f;
        public override string InteractPrompt => Loc.F("Buy a carriage from {0}", Called);
        public override string InteractVerb => Loc.T("See the carriages");
        public override void Interact(PlayerCharacter p) => Feature.Open();

        protected override Appearance Looks
        {
            get
            {
                var a = Appearance.Random(new System.Random(4711));
                a.Name = Called;
                a.Outfit = "apron";
                return a;
            }
        }
    }

    public sealed partial class CarriagesFeature
    {
        const float YardSight = 260f;
        Cartwright axel;
        OmniLight3D[] yardLights = System.Array.Empty<OmniLight3D>();
        MeshInstance3D workshop, rail;
        Baked shopMesh, railMesh;
        CarriageScreen screen;
        bool controlsWere = true, pointerWas;
        int chat;

        /// <summary>What Axel says to whoever comes (English, Loc.N), in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("Mind the wheels! Looking for a carriage of your own?"), Loc.N("A horse can carry one. Give it wheels and it takes your friends along."),
            Loc.N("Every spoke by hand, every hub from old elm. Have a look!"), Loc.N("Bring a guitar. The road is twice as short with a song."),
        };

        public bool IsOpen => screen != null && screen.Visible;

        /// <summary>The workshop's place: its middle, on its floor.</summary>
        Transform3D shopXf;

        void BuildYard()
        {
            if (Yard == null) { GD.PrintErr("[carriages] no room for the cartwright's yard in this world"); return; }
            var y = Yard;
            var hf = world.HF;
            var turn = new Basis(Vector3.Up, y.Yaw);
            // (its floor lies over the highest ground under it)
            float floor = float.MinValue;
            for (float x = -1f; x <= 1.01f; x += 0.25f) for (float z = -1f; z <= 1.01f; z += 0.25f) { var p = y.ToWorld(CarriageYard.Shop + new P2(x * CarriageYard.ShopHalf.X, z * CarriageYard.ShopHalf.Z)); floor = Mathf.Max(floor, hf.Height(p.X, p.Z)); }
            var mid = y.ToWorld(CarriageYard.Shop);
            shopXf = new Transform3D(turn, new Vector3(mid.X, floor + 0.02f, mid.Z));
            _ = Mat.NightGlow; _ = Mat.Pattern("rooftiles");   // (materials are made on this thread)
            shopMesh = new Baked(CartwrightMeshes.Workshop).Start();
            float ground = y.Ground;
            const float x0 = -1.3f, x1 = 9.1f, zr = CarriageYard.Back - 0.25f;
            float At(float x, float z) { var p = y.ToWorld(new P2(x, z)); return hf.Height(p.X, p.Z) - ground; }
            railMesh = new Baked(() => CartwrightMeshes.Rail(x0, x1, zr, At)).Start();
            AddChild(workshop = new MeshInstance3D { Name = "Workshop", Transform = shopXf, VisibilityRangeEnd = 600f });
            AddChild(rail = new MeshInstance3D { Name = "YardRail", Transform = new Transform3D(turn, new Vector3(y.At.X, ground, y.At.Z)), VisibilityRangeEnd = 220f });

            var shapes = new StaticShapes(GetWorld3D());
            foreach (var (at, size) in CartwrightMeshes.Solid) shapes.Box(shopXf * new Transform3D(Basis.Identity, at), size);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Lerp(x0, x1, i / 4f), b = Mathf.Lerp(x0, x1, (i + 1) / 4f), ga = At(a, zr), gb = At(b, zr);
                shapes.Box(rail.Transform * new Transform3D(Basis.Identity, new Vector3((a + b) / 2f, (ga + gb) / 2f + 0.5f, zr)), new Vector3(b - a, 1f + Mathf.Abs(gb - ga), 0.18f));
            }

            var k = y.ToWorld(CarriageYard.Keeper);
            axel = new Cartwright { Name = "Cartwright", Feature = this, Rest = y.Yaw, Position = new Vector3(k.X, hf.Height(k.X, k.Z), k.Z) };
            AddChild(axel);
            shapes.Cylinder(k.X, axel.Position.Y, k.Z, 0.28f, 1.5f);
            world.Interactables.Add(axel);

            OmniLight3D Light(Vector3 at, string colour, float energy, float range) => new()
            {
                Position = shopXf * at, LightColor = Palette.Hex(colour), LightEnergy = energy, OmniRange = range, Visible = false,
                ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 80f, DistanceFadeLength = 25f,
            };
            yardLights = new[] { Light(CartwrightMeshes.LanternAt, "#ffd59a", 1.4f, 7f), Light(CartwrightMeshes.Coals, "#ff9a4a", 1.1f, 4f) };
            foreach (var l in yardLights) AddChild(l);
        }

        void TickYard(float dt)
        {
            if (axel == null) return;
            // (a mesh a frame, once they are made)
            if (workshop.Mesh == null) { if (shopMesh.Built) workshop.Mesh = shopMesh.Mesh; }
            else if (rail.Mesh == null && railMesh.Built) rail.Mesh = railMesh.Mesh;
            if (screen == null && UiRoot.Instance != null) UiRoot.Instance.AddScreen(screen = new CarriageScreen { Name = "Carriages", Feature = this });
            float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(axel.GlobalPosition) : 0f;
            bool show = far < YardSight;
            if (axel.Visible != show) axel.Visible = show;
            axel.Rig.Animate = far < 100f;
            bool lit = show && world.Time.Night > 0.3f;
            foreach (var l in yardLights) if (l.Visible != lit) l.Visible = lit;
            if (show) axel.Step(dt, world);
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        /// <summary>Where whoever talks to Axel stands.</summary>
        public Vector3 YardFront() { var p = Yard.ToWorld(CarriageYard.Customer); return new Vector3(p.X, world.HF.Height(p.X, p.Z), p.Z); }
        public bool AtYard(float within = 4.5f) => axel != null && axel.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within;

        public void Open()
        {
            if (axel == null) return;
            if (AgentMode.Active) { axel.Say("Have a look! carriage_list says what I make and what it costs, carriage_buy buys one."); return; }
            if (screen == null || IsOpen) return;
            axel.Wave();
            axel.Say(Hello[chat++ % Hello.Length]);
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }
    }
}
