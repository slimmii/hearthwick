// The record keeper's place in Hearthwick (where: Model/RecordSpot.cs): Osric beside his board with the best names and times and the
// book they are written in, and the pavilion where Argent waits for whoever wants to ride (RecordMeshes.cs). E by him opens the page
// (RecordScreen.cs). He is the same in every game and talks to its own player only.
using System;
using System.Text;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Player;
using Hearthwick.Records.Model;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;

namespace Hearthwick.Records
{
    /// <summary>Osric, who keeps the times.</summary>
    public sealed partial class RecordKeeper : Stander
    {
        public RecordsFeature Feature;
        public override string Called => RecordKinds.Towns.Keeper;
        protected override string Over => Loc.F("{0}, keeper of records", Called);
        public override float InteractRadius => 3.2f;
        public override string InteractPrompt => Loc.F("Take a record with {0}", Called);
        public override string InteractVerb => Loc.T("Take a record");
        public override void Interact(PlayerCharacter p) => Feature.Open();

        protected override Appearance Looks
        {
            get
            {
                // (an old gentleman in blue and gold, as his pavilion is)
                return new Appearance
                {
                    Name = Called, Skin = 1, Hair = "wavy", HairColor = 7, Brows = "arched", Mouth = "moustache", Outfit = "noble", OutfitColor = 6, OutfitColor2 = 2, PantsColor = 11, ShoeColor = 13,
                    Hat = "feathercap", HatColor = 6, Extra = "cape", ExtraColor = 0, Height = 1.06f, Build = 0.95f,
                };
            }
        }
    }

    public sealed partial class RecordsFeature
    {
        const float Sight = 260f;
        /// <summary>So many names go on the board.</summary>
        const int Rows = 7;

        public RecordSpot Spot { get; private set; }
        RecordKeeper osric;
        Horse argent;
        MeshInstance3D tent, pennant, board, desk;
        Baked tentMesh, pennantMesh, boardMesh, deskMesh;
        Label3D names, times;
        OmniLight3D lantern;
        RecordScreen screen;
        RecordPanel panel;
        int boardRev = -1, chat;
        string boardLang;
        bool controlsWere = true, pointerWas, warm;

        /// <summary>What Osric says to whoever comes (English, Loc.N), in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("Welcome! Names, times, glory: I write it all down."), Loc.N("Argent stands ready. The question is: do you?"),
            Loc.N("Every town, one ring each, and back to me. How hard can it be?"),
            Loc.N("Short of time? Race to just one town! Ride them all, and a golden horse is yours."), Loc.N("The board is only as good as the last rider. Show me something!"),
        };

        public bool IsOpen => screen != null && screen.Visible;

        Vector3 On(P2 local, float up = 0f) { var p = Spot.ToWorld(local); return new Vector3(p.X, world.HF.Height(p.X, p.Z) + up, p.Z); }
        public Vector3 KeeperAt => On(RecordSpot.Keeper);
        /// <summary>Where whoever talks to him stands, and where a ride ends.</summary>
        public Vector3 FinishAt => On(RecordSpot.Customer);
        /// <summary>Before the pavilion: a steed that comes home goes there.</summary>
        Vector3 HomeAt => On(new P2(RecordSpot.Stall.X, -RecordSpot.Front - 0.6f));

        /// <summary>Where a ride starts: on the road before him, looking along it the way that is clear farthest.</summary>
        public (Vector3 At, float Yaw) StartAt()
        {
            var at = On(new P2(0f, -RecordSpot.Front - 1.9f), 0.15f);
            float best = -1f, yaw = Spot.Yaw + Mathf.Pi / 2f;
            foreach (int s in new[] { 1, -1 })
            {
                float y = Spot.Yaw + s * Mathf.Pi / 2f;
                var way = new Vector3(-Mathf.Sin(y), 0f, -Mathf.Cos(y));
                var to = at + way * 30f;
                to.Y = world.HF.Height(to.X, to.Z);
                float free = Rays.Hit(GetWorld3D().DirectSpaceState, at + Vector3.Up * 1.4f, to + Vector3.Up * 1.4f, Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp, out var hit) ? hit.DistanceTo(at) : 30f;
                if (free > best + 0.5f) { best = free; yaw = y; }
            }
            return (at, yaw);
        }

        void BuildPlace()
        {
            Spot = RecordSpot.Get(world.HF);
            if (Spot == null) { GD.PrintErr("[records] no room for the record keeper in this world"); return; }
            _ = Mat.NightGlow;
            var turn = new Basis(Vector3.Up, Spot.Yaw);
            MeshInstance3D Put(string name, P2 at, float far)
            {
                var n = new MeshInstance3D { Name = name, Transform = new Transform3D(turn, On(at)), VisibilityRangeEnd = far };
                AddChild(n);
                return n;
            }
            tentMesh = new Baked(RecordMeshes.Tent).Start(); pennantMesh = new Baked(RecordMeshes.Pennant).Start();
            boardMesh = new Baked(RecordMeshes.Board).Start(); deskMesh = new Baked(RecordMeshes.Desk).Start();
            tent = Put("Pavilion", RecordSpot.Stall, 700f);
            // (level ground, but its floor lies over the highest of it)
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            {
                var c = Spot.ToWorld(RecordSpot.Stall + new P2(x * RecordMeshes.TentW, z * RecordMeshes.TentD));
                tent.Position = new Vector3(tent.Position.X, Mathf.Max(tent.Position.Y, world.HF.Height(c.X, c.Z)), tent.Position.Z);
            }
            tent.AddChild(pennant = new MeshInstance3D { Name = "Pennant", Position = RecordMeshes.PennantAt, VisibilityRangeEnd = 300f });
            board = Put("Board", RecordSpot.Board, 400f);
            desk = Put("Desk", RecordMeshes.Lectern, 160f);

            var shapes = new StaticShapes(GetWorld3D());
            foreach (var (at, size) in RecordMeshes.BoardSolid) shapes.Box(board.Transform * new Transform3D(Basis.Identity, at), size);
            foreach (var (at, size) in RecordMeshes.TentSolid) shapes.Box(tent.Transform * new Transform3D(Basis.Identity, at), size);
            shapes.Cylinder(desk.Position.X, desk.Position.Y, desk.Position.Z, 0.32f, 1.2f);
            var k = KeeperAt;
            shapes.Cylinder(k.X, k.Y, k.Z, 0.28f, 1.5f);

            // what is written on the board: it looks at the road, as he does
            Label3D Text(Vector3 at, int px, float letter, Color c, HorizontalAlignment h, VerticalAlignment v)
            {
                var l = new Label3D
                {
                    Position = at, Rotation = new Vector3(0f, Mathf.Pi, 0f), Font = LotNode.SignFont, FontSize = px, PixelSize = letter / px, Modulate = c, OutlineSize = 0, HorizontalAlignment = h, VerticalAlignment = v,
                    DoubleSided = false, Shaded = true, LineSpacing = 6f, VisibilityRangeEnd = 60f,
                };
                board.AddChild(l);
                return l;
            }
            var s = RecordMeshes.SlateAt;
            var chalk = Palette.Hex("#f3eedd");
            title = Text(new Vector3(0f, RecordMeshes.TitleY, RecordMeshes.TitleZ), 64, 0.17f, Palette.Hex("#ffe3a0"), HorizontalAlignment.Center, VerticalAlignment.Center);
            names = Text(new Vector3(RecordMeshes.SlateHalfW - 0.1f, s.Y + RecordMeshes.SlateHalfH - 0.07f, s.Z - 0.012f), 48, RowLetter, chalk, HorizontalAlignment.Left, VerticalAlignment.Top);
            times = Text(new Vector3(-RecordMeshes.SlateHalfW + 0.1f, s.Y + RecordMeshes.SlateHalfH - 0.07f, s.Z - 0.012f), 48, RowLetter, Palette.Hex("#ffdf8c"), HorizontalAlignment.Right, VerticalAlignment.Top);

            osric = new RecordKeeper { Name = "RecordKeeper", Feature = this, Rest = Spot.Yaw, Position = k };
            AddChild(osric);
            world.Interactables.Add(osric);

            argent = new Horse { Id = "steed_home", Name = "Argent", Steed = true, Puppet = true, Yaw = Spot.Yaw };
            argent.SetLook(SteedLook);
            AddChild(argent);
            DoorOpeners.Remove(argent);
            argent.PuppetTo(new Vector3(tent.Position.X, tent.Position.Y + 0.02f, tent.Position.Z), Spot.Yaw, 0f);

            AddChild(lantern = new OmniLight3D
            {
                Position = tent.Transform * RecordMeshes.LanternAt, LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.4f, OmniRange = 7f, Visible = false,
                ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 80f, DistanceFadeLength = 25f,
            });
        }
        const float RowLetter = 0.15f;
        Label3D title;

        void TickPlace(float dt)
        {
            MakeUi();
            if (Spot == null) return;
            // (a mesh a frame, once they are made)
            if (tent.Mesh == null) { if (tentMesh.Built) tent.Mesh = tentMesh.Mesh; }
            else if (board.Mesh == null) { if (boardMesh.Built) board.Mesh = boardMesh.Mesh; }
            else if (desk.Mesh == null) { if (deskMesh.Built) desk.Mesh = deskMesh.Mesh; }
            else if (pennant.Mesh == null && pennantMesh.Built) pennant.Mesh = pennantMesh.Mesh;
            float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(osric.GlobalPosition) : 0f;
            bool show = far < Sight;
            if (osric.Visible != show) osric.Visible = show;
            osric.Rig.Animate = far < 100f;
            if (show)
            {
                osric.Step(dt, world);
                // the pennant in the wind
                float t = (float)(Time.GetTicksMsec() % 3600000UL) / 1000f;
                pennant.Rotation = new Vector3(0.06f * Mathf.Sin(t * 5.1f), 0.35f * Mathf.Sin(t * 0.7f) + 0.12f * Mathf.Sin(t * 3.3f), 0.05f * Mathf.Sin(t * 4.3f + 1f));
                if (boardRev != Revision || boardLang != Loc.Lang) Write();
                // (the sounds of a ride are made before one is ridden)
                if (!warm && far < 40f) { warm = true; _ = SeaLife.SeaSound.Get(ref countSound, RecordSounds.RenderCount); _ = RingNode.Hoop; }
            }
            bool there = show && !SteedOut;
            if (argent.Visible != there) { argent.Visible = there; argent.CollisionLayer = there ? Terrain.LayerCreature : 0; }
            bool lit = show && world.Time.Night > 0.3f;
            if (lantern.Visible != lit) lantern.Visible = lit;
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        /// <summary>The names and times on the board.</summary>
        void Write()
        {
            boardRev = Revision; boardLang = Loc.Lang;
            title.Text = Loc.T(RecordKinds.Towns.Name);
            // (between the gilt clips of its plate)
            title.PixelSize = Mathf.Min(0.17f / title.FontSize, 1.7f / LotNode.SignFont.GetStringSize(title.Text, HorizontalAlignment.Left, -1, title.FontSize).X);
            var l = Book.Of(RecordKinds.Towns.Id);
            StringBuilder a = new(), b = new();
            for (int i = 0; i < Math.Min(Rows, l.Count); i++)
            {
                string n = l[i].Name.Length > 14 ? l[i].Name[..13] + "…" : l[i].Name;
                a.Append(i > 0 ? "\n" : "").Append(i + 1).Append(". ").Append(n);
                b.Append(i > 0 ? "\n" : "").Append(RecordBook.Clock(l[i].Best));
            }
            if (l.Count == 0) a.Append(Loc.T("Nobody yet.\nWill you be the first?"));
            names.Text = a.ToString(); times.Text = b.ToString();
        }

        void MakeUi()
        {
            if (screen != null || UiRoot.Instance == null) return;
            UiRoot.Instance.AddScreen(panel = new RecordPanel { Name = "RecordPanel", Feature = this, World = world });
            panel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            NewScreen();
        }

        string screenLang;
        void NewScreen() { screenLang = Loc.Lang; UiRoot.Instance.AddScreen(screen = new RecordScreen { Name = "Records", Feature = this }); }

        /// <summary>Is the player with him?</summary>
        public bool AtKeeper(float within = 4.5f) => osric != null && osric.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within;

        public void Open()
        {
            if (osric == null) return;
            if (AgentMode.Active) { osric.Say("record_list has the names, the times and where the rings are. record_start puts you in the saddle!"); return; }
            if (screen == null || IsOpen) return;
            // (its words are written once: in another language it is another page)
            if (screenLang != Loc.Lang) { screen.QueueFree(); NewScreen(); }
            osric.Wave();
            osric.Say(Hello[chat++ % Hello.Length]);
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
