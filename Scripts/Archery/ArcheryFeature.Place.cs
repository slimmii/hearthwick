// The archery range itself (where: Model/ArcherySpot.cs; what it looks like: ArcheryMeshes.cs): four lanes with three targets each, a bank of straw
// behind them under the streamer that shows the wind, the booth with Robyn in it, the board with the best names, lamps, and a signpost where the
// path leaves the road. E by Robyn opens the page (ArcheryScreen.cs). Corwin and Aldith shoot on the outer lanes (Archer.cs).
using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Archery.Model;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Archery
{
    public sealed partial class ArcheryFeature
    {
        const float Sight = 260f;

        public ArcherySpot Spot { get; private set; }
        /// <summary>Out of the targets' faces toward the archers, and to the archers' right.</summary>
        public Vector3 Back { get; private set; }
        public Vector3 Across { get; private set; }
        /// <summary>Halfway down the range.</summary>
        public Vector3 Middle { get; private set; }
        RangeKeeper robyn;
        readonly Archer[] archers = new Archer[ArcheryKinds.Rivals.Length];
        readonly Vector3[,] faces = new Vector3[ArcherySpot.Lanes, ArcherySpot.Distances.Length];
        readonly List<(MeshInstance3D Node, Baked Mesh)> toCome = new();
        readonly Node3D[] streamer = new Node3D[ArcheryMeshes.Streamers];
        readonly List<OmniLight3D> lamps = new();
        MeshInstance3D hoop;
        Label3D title, names, coins;
        ArcheryScreen screen;
        bool prepared;
        ArcheryPanel panel;
        int boardRev = -1, chat;
        string boardLang;
        float streamYaw, streamLift;
        bool controlsWere = true, pointerWas, warm;

        /// <summary>What Robyn says to whoever comes (English, Loc.N), in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("Welcome to the quietest noisy place in the woods."), Loc.N("Every ring is worth coins. The gold one is worth the most, and it is the smallest. That's life."),
            Loc.N("Corwin and Aldith are warm already. Shall I tell them you're coming?"), Loc.N("What hits the straw, you get back. What doesn't, the hedgehogs keep."),
        };

        public bool IsOpen => screen != null && screen.Visible;

        Vector3 On(P2 local, float up = 0f) { var p = Spot.ToWorld(local); return new Vector3(p.X, world.HF.Height(p.X, p.Z) + up, p.Z); }
        Vector3 Ground(P2 p) => new(p.X, world.HF.Height(p.X, p.Z), p.Z);
        public Vector3 KeeperAt => On(ArcherySpot.Keeper, 0.07f);
        /// <summary>Where whoever talks to her stands.</summary>
        public Vector3 CustomerAt => On(ArcherySpot.Customer);
        public Vector3 LineAt(int lane) => Ground(Spot.LineAt(lane));
        /// <summary>The middle of a target's gold.</summary>
        public Vector3 FaceAt(int lane, int of) => faces[lane, of];
        /// <summary>The target to shoot at wears a hoop (-1: none does).</summary>
        public void Mark(int lane, int of)
        {
            bool on = lane >= 0;
            if (hoop.Visible != on) hoop.Visible = on;
            if (on) hoop.Position = faces[lane, of] + Back * 0.01f;
        }

        void BuildPlace()
        {
            Spot = ArcherySpot.Get(world.HF);
            if (Spot == null) { GD.PrintErr("[archery] no room for the archery range in this world"); return; }
            _ = Mat.NightGlow; _ = Mat.Emissive;
            var turn = new Basis(Vector3.Up, Spot.Yaw);
            var about = turn * new Basis(Vector3.Up, Mathf.Pi);
            Back = turn.Z; Across = turn.X;
            Middle = On(new P2(0f, -15f));
            MeshInstance3D Put(string name, Vector3 at, Basis way, float far, Baked mesh)
            {
                var n = new MeshInstance3D { Name = name, Transform = new Transform3D(way, at), VisibilityRangeEnd = far };
                AddChild(n);
                toCome.Add((n, mesh.Start()));
                return n;
            }
            var shapes = new StaticShapes(GetWorld3D());

            var booth = Put("Booth", On(ArcherySpot.Stall), turn, 500f, new Baked(ArcheryMeshes.Booth));
            foreach (var (at, size) in ArcheryMeshes.BoothSolid) shapes.Box(booth.Transform * new Transform3D(Basis.Identity, at), size);
            var board = Put("Board", On(ArcherySpot.Board), turn, 400f, new Baked(ArcheryMeshes.Board));
            foreach (var (at, size) in ArcheryMeshes.BoardSolid) shapes.Box(board.Transform * new Transform3D(Basis.Identity, at), size);

            // the targets look at the archers
            for (int i = 0; i < ArcherySpot.Distances.Length; i++)
            {
                float high = ArcherySpot.High[i];
                var mesh = new Baked(() => ArcheryMeshes.TargetOn(high));
                for (int l = 0; l < ArcherySpot.Lanes; l++)
                {
                    var foot = Ground(Spot.TargetAt(l, i));
                    Put($"Target{l}{i}", foot, about, 420f, mesh);
                    faces[l, i] = foot + Vector3.Up * high + Back * ArcheryMeshes.FaceZ;
                    shapes.Box(new Transform3D(about, foot + Vector3.Up * high - Back * (ArcheryMeshes.BossDeep * 0.5f)), new Vector3(0.8f, 0.8f, ArcheryMeshes.BossDeep));
                    shapes.Cylinder(foot.X, foot.Y, foot.Z, 0.28f, high - 0.45f);
                }
            }
            for (int l = 0; l < ArcherySpot.Lanes; l++)
            {
                int lane = l;
                var at = LineAt(l);
                Put("Line" + l, at, turn, 160f, new Baked(() => ArcheryMeshes.Line(lane)));
                var keg = at + turn * new Vector3(1.15f, 0f, 0.35f);
                shapes.Cylinder(keg.X, keg.Y, keg.Z, 0.16f, 0.36f);
            }

            // the bank of straw: as many bales as it takes, one mesh
            var bale = new Baked(ArcheryMeshes.Bale);
            var row = new P2(0f, -32.4f);
            int b = 0;
            foreach (var (at, yaw) in ArcheryMeshes.Bales())
            {
                var w = Spot.ToWorld(row) is var c ? new Vector3(c.X, 0f, c.Z) + about * new Vector3(at.X, 0f, at.Z) : default;
                w.Y = world.HF.Height(w.X, w.Z) + at.Y - 0.03f;
                var n = Put("Bale" + b++, w, about * new Basis(Vector3.Up, yaw), 300f, bale);
                shapes.Box(n.Transform * new Transform3D(Basis.Identity, new Vector3(0f, 0.25f, 0f)), new Vector3(1.1f, 0.5f, 0.56f));
            }

            // the streamer on its mast, over the bank
            var mast = Put("Mast", On(new P2(0f, -33.1f)), turn, 400f, new Baked(ArcheryMeshes.Mast));
            shapes.Cylinder(mast.Position.X, mast.Position.Y, mast.Position.Z, 0.2f, 5f);
            Node3D hold = mast;
            for (int i = 0; i < streamer.Length; i++)
            {
                int k = i;
                var n = new MeshInstance3D { Name = "Streamer", Position = i == 0 ? new Vector3(0f, ArcheryMeshes.MastHigh, 0f) : new Vector3(ArcheryMeshes.StreamerLong, 0f, 0f), VisibilityRangeEnd = 260f };
                hold.AddChild(n);
                toCome.Add((n, new Baked(() => ArcheryMeshes.Streamer(k)).Start()));
                streamer[i] = hold = n;
            }

            // lamps on either side, leaning over the lanes
            var lamp = new Baked(ArcheryMeshes.Lamp);
            void Light(Vector3 at, float range, float bright)
            {
                var l = new OmniLight3D { Position = at, LightColor = Palette.Hex("#ffd59a"), LightEnergy = bright, OmniRange = range, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 80f, DistanceFadeLength = 25f };
                AddChild(l);
                lamps.Add(l);
            }
            foreach (float z in new[] { -9.5f, -27.5f }) foreach (int s in new[] { -1, 1 })
            {
                var n = Put("Lamp", On(new P2(s * 9.3f, z)), s < 0 ? turn : about, 220f, lamp);
                shapes.Cylinder(n.Position.X, n.Position.Y, n.Position.Z, 0.14f, 2.6f);
                Light(n.Transform * (ArcheryMeshes.LampAt + new Vector3(0.1f, -0.1f, 0f)), 13f, 2.2f);
            }
            Light(booth.Transform * ArcheryMeshes.LanternAt, 7f, 1.4f);

            // the signpost where the path meets the road, pointing down the path
            if (Spot.Path.Length > 1)
            {
                var d = Spot.Path[^2] - Spot.Path[^1];
                var sign = Put("Signpost", Ground(Spot.Sign), new Basis(Vector3.Up, Mathf.Atan2(d.Z, -d.X)), 260f, new Baked(ArcheryMeshes.Signpost));
                shapes.Cylinder(sign.Position.X, sign.Position.Y, sign.Position.Z, 0.12f, 2f);
                foreach (int s in new[] { -1, 1 })
                {
                    var l = Text(sign, new Vector3(ArcheryMeshes.SignAt.X, ArcheryMeshes.SignAt.Y, s * -ArcheryMeshes.SignAt.Z), 64, 0.19f, Palette.Hex("#4a2f20"), HorizontalAlignment.Center, VerticalAlignment.Center);
                    if (s > 0) l.Rotation = Vector3.Zero;
                    signs.Add(l);
                }
            }

            // what is written on the board
            var slate = ArcheryMeshes.SlateAt;
            title = Text(board, new Vector3(0f, ArcheryMeshes.TitleY, ArcheryMeshes.TitleZ), 64, 0.17f, Palette.Hex("#ffe3a0"), HorizontalAlignment.Center, VerticalAlignment.Center);
            names = Text(board, new Vector3(ArcheryMeshes.SlateHalfW - 0.08f, slate.Y + ArcheryMeshes.SlateHalfH - 0.06f, slate.Z - 0.012f), 48, Letter, Palette.Hex("#f3eedd"), HorizontalAlignment.Left, VerticalAlignment.Top);
            coins = Text(board, new Vector3(-ArcheryMeshes.SlateHalfW + 0.08f, slate.Y + ArcheryMeshes.SlateHalfH - 0.06f, slate.Z - 0.012f), 48, Letter, Palette.Hex("#ffdf8c"), HorizontalAlignment.Right, VerticalAlignment.Top);

            hoop = new MeshInstance3D { Name = "Hoop", Basis = about, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(hoop);
            toCome.Add((hoop, new Baked(ArcheryMeshes.Hoop).Start()));

            robyn = new RangeKeeper { Name = "RangeKeeper", Feature = this, Rest = Spot.Yaw, Position = KeeperAt };
            AddChild(robyn);
            world.Interactables.Add(robyn);
            for (int i = 0; i < archers.Length; i++)
            {
                archers[i] = new Archer { Name = ArcheryKinds.Rivals[i], Feature = this, Index = i, Lane = ArcherySpot.RivalLanes[i], Rest = Spot.Yaw, Position = LineAt(ArcherySpot.RivalLanes[i]) };
                AddChild(archers[i]);
                world.Interactables.Add(archers[i]);
                shapes.Cylinder(archers[i].Position.X, archers[i].Position.Y, archers[i].Position.Z, 0.26f, 1.5f);
            }
        }
        const float Letter = 0.118f;
        readonly List<Label3D> signs = new();

        static Label3D Text(Node3D on, Vector3 at, int px, float letter, Color c, HorizontalAlignment h, VerticalAlignment v)
        {
            var l = new Label3D
            {
                Position = at, Rotation = new Vector3(0f, Mathf.Pi, 0f), Font = LotNode.SignFont, FontSize = px, PixelSize = letter / px, Modulate = c, OutlineSize = 0, HorizontalAlignment = h, VerticalAlignment = v,
                DoubleSided = false, Shaded = true, LineSpacing = 4f, VisibilityRangeEnd = 60f,
            };
            on.AddChild(l);
            return l;
        }

        public Archer ArcherOf(int i) => archers[i];

        /// <summary>The archers' bows stay in their hands while they wave or talk.</summary>
        bool KeepsBow(CharacterRig rig) { foreach (var a in archers) if (a != null && a.Rig == rig) return true; return false; }

        /// <summary>Where the tip of the arrow on somebody's string is, as they shoot that way.</summary>
        public Vector3 TipOf(CharacterRig rig, Vector3 way)
        {
            if (gear.TryGetValue(rig, out var g) && IsInstanceValid(g)) { var at = g.Nock.Origin; if (at.DistanceTo(rig.GlobalPosition) < 2.5f) return at + way * ArcheryMeshes.ArrowLong; }
            return rig.GlobalPosition + Vector3.Up * 0.8f + way * 0.5f;
        }

        void TickPlace(float dt)
        {
            if (Spot == null) return;
            MakeUi();
            // (a mesh a frame, once they are made; the next of the same kind cost nothing)
            for (int i = 0, made = 0; i < toCome.Count && made < 1; )
            {
                var (n, mesh) = toCome[i];
                if (!mesh.Built) { i++; continue; }
                if (!mesh.Made) made++;
                n.Mesh = mesh.Mesh;
                toCome.RemoveAt(i);
            }
            float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(Middle) : 0f;
            bool show = far < Sight, match = Round != null && Round.Match.Rivals.Length > 0;
            if (robyn.Visible != show) robyn.Visible = show;
            robyn.Rig.Animate = far < 110f;
            bool near = world.Player.Here.DistanceTo(Middle) < 75f;
            foreach (var a in archers)
            {
                if (a.Visible != show) a.Visible = show;
                a.Rig.Animate = far < 110f;
                if (!show && !a.Busy) continue;
                GearOf(a.Rig, 1 + a.Index);
                a.Step(dt, world, match, near);
            }
            if (show)
            {
                robyn.Step(dt, world);
                Blow(dt);
                if (boardRev != Revision || boardLang != Loc.Lang) Write();
                if (!warm && far < 90f) { warm = true; Warm(); }
            }
            bool lit = show && world.Time.Night > 0.3f;
            foreach (var l in lamps) if (l.Visible != lit) l.Visible = lit;
            if (Round != null) world.InteractUsed = true;
            if (!IsOpen)
            {
                // (whoever walks up to Robyn finds the page's pictures ready: one a frame)
                if (!prepared && screen != null && !Hearthwick.World.Sight.Blind && !AgentMode.Active && world.Mode == GameMode.Play && AtKeeper(9f)) prepared = !screen.Prepare();
                return;
            }
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }

        /// <summary>The streamer: it hangs in still air, and stands out the way the wind blows, the farther the harder.</summary>
        void Blow(float dt)
        {
            float wind = Wind, k = 1f - Mathf.Exp(-dt * 3f), t = (float)(FilmFeature.Seconds % 3600.0), strong = Mathf.Clamp(Mathf.Abs(wind) / 2.6f, 0f, 1f);
            streamYaw = Mathf.LerpAngle(streamYaw, wind >= 0f ? 0.12f : Mathf.Pi - 0.12f, k * 1.4f);
            streamLift = Mathf.Lerp(streamLift, strong, k);
            // (what is left of hanging straight down is shared out, most of it near the mast)
            float hang = (1f - Mathf.Sqrt(streamLift)) * 1.45f;
            streamer[0].Rotation = new Vector3(0f, streamYaw + 0.1f * Mathf.Sin(t * 2.1f), -hang * 0.62f + 0.05f * Mathf.Sin(t * 3.7f));
            for (int i = 1; i < streamer.Length; i++)
                streamer[i].Rotation = new Vector3(0f, (0.1f + 0.22f * streamLift) * Mathf.Sin(t * (3.2f + 4f * streamLift) - i * 1.1f), -hang * 0.38f / (streamer.Length - 1) + (0.03f + 0.07f * streamLift) * Mathf.Sin(t * (4.1f + 3f * streamLift) - i * 0.9f));
        }

        /// <summary>The best names of every round on the board.</summary>
        void Write()
        {
            boardRev = Revision; boardLang = Loc.Lang;
            title.Text = Loc.T("The best archers");
            title.PixelSize = Mathf.Min(0.17f / title.FontSize, 1.7f / LotNode.SignFont.GetStringSize(title.Text, HorizontalAlignment.Left, -1, title.FontSize).X);
            foreach (var l in signs) { l.Text = Loc.T("Archery"); l.PixelSize = Mathf.Min(0.19f / l.FontSize, 1.05f / LotNode.SignFont.GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.FontSize).X); }
            StringBuilder a = new(), b = new();
            foreach (var k in ArcheryKinds.All)
            {
                if (k.Purse <= 0) continue;
                a.Append(a.Length > 0 ? "\n" : "").Append(Loc.T(k.Name)); b.Append(b.Length > 0 ? "\n" : "").Append(' ');
                var l = Book.Of(k.Id);
                for (int i = 0; i < 2; i++)
                {
                    a.Append("\n   ").Append(i + 1).Append(". ").Append(i >= l.Count ? "…" : l[i].Name.Length > 15 ? l[i].Name[..14] + "…" : l[i].Name);
                    b.Append('\n').Append(i < l.Count ? l[i].Best.ToString() : " ");
                }
            }
            names.Text = a.ToString(); coins.Text = b.ToString();
        }

        void MakeUi()
        {
            if (screen != null || UiRoot.Instance == null) return;
            UiRoot.Instance.AddScreen(panel = new ArcheryPanel { Name = "ArcheryPanel", Feature = this, World = world });
            UiRoot.Instance.AddScreen(screen = new ArcheryScreen { Name = "ArcheryScreen", Feature = this });
        }

        /// <summary>Is the player with Robyn?</summary>
        public bool AtKeeper(float within = 5f) => robyn != null && robyn.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within;

        public void Open()
        {
            if (robyn == null || Round != null) return;
            if (AgentMode.Active) { robyn.Say("archery_list says what there is to shoot and what it costs; archery_buy gets you a bow, archery_start puts you on the line!"); return; }
            if (screen == null || IsOpen) return;
            robyn.Wave();
            robyn.Say(Hello[chat++ % Hello.Length]);
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            Warm();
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
