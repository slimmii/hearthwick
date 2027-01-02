// Falka's Leap itself (where: Model/SoarSpot.cs; what it looks like: SoarMeshes.cs): the platform on the highest summit with the falcon over its lip, her
// nook with the stove that smokes, the rack, the board with the farthest flights, lamps and the windsock. E by Falka opens the page (SoarScreen.cs).
using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Soaring.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Soaring
{
    public sealed partial class SoaringFeature
    {
        const float Sight = 300f;

        public SoarSpot Spot { get; private set; }
        public Falka Falka { get; private set; }
        readonly List<(MeshInstance3D Node, Baked Mesh)> toCome = new();
        readonly Node3D[] sock = new Node3D[SoarMeshes.Socks];
        readonly List<OmniLight3D> lamps = new();
        CpuParticles3D smoke;
        Label3D title, names, metres;
        SoarScreen screen;
        SoarPanel panel;
        int boardRev = -1, chat;
        string boardLang;
        float sockYaw, awayT;
        bool controlsWere = true, pointerWas, warm;

        /// <summary>What Falka says to whoever comes (English, Loc.N), in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("You climbed all this way. Surely you don't mean to walk back down?"), Loc.N("The air over the valley rises in columns. Learn to read it, and you never have to land."),
            Loc.N("Everybody flies down. Flying far, that's another thing."), Loc.N("I have a wing here that is faster than yours. It falls faster too. That's the fun of it."),
        };

        public bool IsOpen => screen != null && screen.Visible;

        /// <summary>A point of the platform's own frame, so far over its planks.</summary>
        public Vector3 On(P2 local, float up = 0f) { var p = Spot.ToWorld(local); return new Vector3(p.X, Spot.Floor + up, p.Z); }
        Vector3 Put(P2 place, float up = 0f) { var p = Spot.Place(place); return new Vector3(p.X, Spot.Floor + up, p.Z); }
        public Vector3 KeeperAt => Put(SoarSpot.Keeper);
        /// <summary>She looks to where people come from.</summary>
        public float KeeperYaw { get { var d = CustomerAt - KeeperAt; return Mathf.Atan2(-d.X, -d.Z); } }
        /// <summary>Where whoever talks to her stands.</summary>
        public Vector3 CustomerAt => Put(SoarSpot.Customer);

        void BuildPlace()
        {
            Spot = SoarSpot.Get(world.HF);
            if (Spot == null) { GD.PrintErr("[soaring] no room for the gliding contest in this world"); return; }
            _ = Mat.NightGlow; _ = Mat.Emissive;
            var (spot, hf, hand) = (Spot, world.HF, Spot.Hand);
            var frame = new Transform3D(new Basis(Vector3.Up, spot.Yaw), new Vector3(spot.At.X, spot.Floor, spot.At.Z));
            MeshInstance3D Stand(string name, Transform3D at, float far, Func<MeshBuilder> mesh)
            {
                var n = new MeshInstance3D { Name = name, Transform = at, VisibilityRangeEnd = far };
                AddChild(n);
                toCome.Add((n, new Baked(mesh).Start()));
                return n;
            }
            float Ground(float x, float z) { var p = spot.ToWorld(new P2(x, z)); return hf.Height(p.X, p.Z) - spot.Floor; }
            var shapes = new StaticShapes(GetWorld3D());
            void Solid(Transform3D on, Vector3 at, Vector3 size) => shapes.Box(on * new Transform3D(Basis.Identity, at), size);

            Stand("Deck", frame, 1500f, () => SoarMeshes.Deck(Ground));
            Stand("Falcon", frame, 1500f, SoarMeshes.Falcon);
            Stand("Rails", frame, 500f, () => SoarMeshes.Rails(hand));
            Stand("Nook", frame, 500f, () => SoarMeshes.Nook(hand));
            Stand("Stove", frame, 120f, () => SoarMeshes.Glow(hand)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            foreach (var (at, size) in SoarMeshes.Solid(hand)) Solid(frame, at, size);
            float drop = Mathf.Clamp(-Mathf.Min(Ground(hand * (SoarSpot.HalfW + SoarMeshes.WayLong), SoarMeshes.WayZ), Mathf.Min(Ground(hand * (SoarSpot.HalfW + SoarMeshes.WayLong), 0f), Ground(hand * (SoarSpot.HalfW + SoarMeshes.WayLong), -SoarSpot.Entry))), 0.1f, 1f);
            Stand("Gangway", frame, 400f, () => SoarMeshes.Gangway(hand, drop));
            var (way, wide) = SoarMeshes.WaySolid(hand, drop);
            shapes.Box(frame * way, wide);

            // the board looks at whoever stands on the planks
            var board = Stand("Board", new Transform3D(new Basis(Vector3.Up, spot.Yaw - hand * Mathf.Pi * 0.5f), Put(SoarSpot.Board)), 400f, SoarMeshes.Board);
            Solid(board.Transform, SoarMeshes.BoardSolid.At, SoarMeshes.BoardSolid.Size);
            var slate = SoarMeshes.SlateAt;
            title = Text(board, new Vector3(0f, SoarMeshes.TitleY, SoarMeshes.TitleZ), 64, Palette.Hex("#ffe9b8"), HorizontalAlignment.Center, VerticalAlignment.Center);
            names = Text(board, new Vector3(SoarMeshes.SlateHalfW - 0.07f, slate.Y + SoarMeshes.SlateHalfH - 0.05f, slate.Z - 0.012f), 48, Palette.Hex("#f3eedd"), HorizontalAlignment.Left, VerticalAlignment.Top);
            metres = Text(board, new Vector3(-SoarMeshes.SlateHalfW + 0.07f, slate.Y + SoarMeshes.SlateHalfH - 0.05f, slate.Z - 0.012f), 48, Palette.Hex("#ffdf8c"), HorizontalAlignment.Right, VerticalAlignment.Top);

            // the windsock: each stretch hangs on the one before
            Node3D hold = Stand("Mast", new Transform3D(frame.Basis, Put(SoarSpot.Mast)), 700f, SoarMeshes.Mast);
            for (int i = 0; i < sock.Length; i++)
            {
                int k = i;
                var n = new MeshInstance3D { Name = "Sock", Position = i == 0 ? new Vector3(0.1f, SoarMeshes.MastHigh, 0f) : new Vector3(SoarMeshes.SockLong, 0f, 0f), VisibilityRangeEnd = 500f };
                hold.AddChild(n);
                toCome.Add((n, new Baked(() => SoarMeshes.Sock(k)).Start()));
                sock[i] = hold = n;
            }

            void Light(Vector3 at, float range, float bright, string colour)
            {
                var l = new OmniLight3D { Position = frame * at, LightColor = Palette.Hex(colour), LightEnergy = bright, OmniRange = range, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 80f, DistanceFadeLength = 25f };
                AddChild(l);
                lamps.Add(l);
            }
            Vector3 H(Vector3 v) => new(hand * v.X, v.Y, v.Z);
            foreach (var at in SoarMeshes.LampsAt) Light(H(at), 8f, 1.7f, "#ffd59a");
            Light(H(SoarMeshes.StoveAt) + Vector3.Up * 0.25f, 4f, 1.3f, "#ff9a4a");

            smoke = new CpuParticles3D
            {
                Name = "Smoke", Position = frame * H(SoarMeshes.PipeAt), Amount = 16, Lifetime = 3.6f, Preprocess = 3f, Emitting = false, Visible = false,
                Mesh = Puff(), Direction = Vector3.Up, Spread = 8f, Gravity = new Vector3(0.5f, 0.35f, 0.2f), InitialVelocityMin = 0.35f, InitialVelocityMax = 0.6f, ScaleAmountMin = 0.6f, ScaleAmountMax = 1.1f,
                ScaleAmountCurve = Grow(), ColorRamp = Fade(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 160f,
            };
            AddChild(smoke);

            AddChild(Falka = new Falka { Name = "Falka", Feature = this, Rest = KeeperYaw, Position = KeeperAt });
            world.Interactables.Add(Falka);
        }

        internal static Mesh Puff()
        {
            var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.86f, 0.88f, 0.92f) };
            return new SphereMesh { Radius = 0.13f, Height = 0.26f, RadialSegments = 8, Rings = 4, Material = m };
        }
        internal static Curve Grow() { var c = new Curve(); c.AddPoint(new Vector2(0f, 0.35f)); c.AddPoint(new Vector2(1f, 1f)); return c; }
        internal static Gradient Fade() => new() { Offsets = new[] { 0f, 0.15f, 1f }, Colors = new[] { new Color(1, 1, 1, 0f), new Color(1, 1, 1, 0.4f), new Color(1, 1, 1, 0f) } };

        static Label3D Text(Node3D on, Vector3 at, int px, Color c, HorizontalAlignment h, VerticalAlignment v)
        {
            var l = new Label3D
            {
                Position = at, Rotation = new Vector3(0f, Mathf.Pi, 0f), Font = LotNode.SignFont, FontSize = px, PixelSize = 0.112f / px, Modulate = c, OutlineSize = 0, HorizontalAlignment = h, VerticalAlignment = v,
                DoubleSided = false, Shaded = true, LineSpacing = 2f, VisibilityRangeEnd = 50f,
            };
            on.AddChild(l);
            return l;
        }

        void TickPlace(float dt)
        {
            if (Spot == null) return;
            MakeUi();
            Counting();
            // (a mesh a frame, once they are made)
            for (int i = 0, made = 0; i < toCome.Count && made < 1; )
            {
                var (n, mesh) = toCome[i];
                if (!mesh.Built) { i++; continue; }
                n.Mesh = mesh.Mesh;
                made++;
                toCome.RemoveAt(i);
            }
            var eye = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition : KeeperAt;
            var me = world.Player.GlobalPosition;
            float far = eye.DistanceTo(KeeperAt), her = eye.DistanceTo(Falka.GlobalPosition);
            bool show = far < Sight, seen = Falka.Busy || her < Sight;
            if (Falka.Visible != seen) Falka.Visible = seen;
            Falka.Rig.Animate = Falka.Busy || her < 120f;
            if (Falka.Busy) Falka.Voice(dt); else if (seen) Falka.Step(dt, world);
            // (come down somewhere she goes back up once nobody is there any more)
            if (Falka.Away && Run == null)
            {
                awayT = me.DistanceTo(Falka.GlobalPosition) > 90f || down == null || Clock - down.When > RiseFor ? awayT + dt : 0f;
                if (awayT > 2f) { awayT = 0f; Falka.Home(); }
            }
            if (!warm && eye.DistanceTo(KeeperAt) < 120f) { warm = true; Warm(); }
            // her red wing is there before she leaps
            if (!winged && warm && Paragliding.GliderMeshes.Racing(1).Built) { winged = true; world.Feature<Paragliding.ParagliderFeature>()?.Fly(Falka.Rig, Paragliding.GliderMeshes.Racing(1).Mesh); }
            else if (!lent && winged && Paragliding.GliderMeshes.Racing(0).Built) { lent = true; _ = Paragliding.GliderMeshes.Racing(0).Mesh; }
            if (show)
            {
                Blow(dt);
                if (boardRev != Revision || boardLang != Loc.Lang) Write();
            }
            if (smoke.Visible != far < 160f) { smoke.Visible = far < 160f; smoke.Emitting = smoke.Visible; }
            bool lit = show && world.Time.Night > 0.3f;
            foreach (var l in lamps) if (l.Visible != lit) l.Visible = lit;
            if (Run != null) world.InteractUsed = true;
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted) Close();
            else world.InteractUsed = true;
        }
        bool winged, lent;

        /// <summary>The windsock: always a wind up here, now from one side, now from the other.</summary>
        void Blow(float dt)
        {
            float t = (float)(FilmFeature.Seconds % 3600.0), gust = 0.62f + 0.38f * Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.23f + 1f);
            sockYaw = Mathf.LerpAngle(sockYaw, 0.7f * Mathf.Sin(t * 0.11f) + 0.3f * Mathf.Sin(t * 0.31f), 1f - Mathf.Exp(-dt * 2f));
            sock[0].Rotation = new Vector3(0f, sockYaw, -0.32f * (1.15f - gust) + 0.03f * Mathf.Sin(t * 5f));
            for (int i = 1; i < sock.Length; i++) sock[i].Rotation = new Vector3(0f, 0.1f * gust * Mathf.Sin(t * 6.1f - i * 1.2f), -0.2f * (1.1f - gust) + 0.07f * gust * Mathf.Sin(t * 7.3f - i));
        }

        /// <summary>The farthest of every flight on the board.</summary>
        void Write()
        {
            boardRev = Revision; boardLang = Loc.Lang;
            title.Text = Loc.T("The farthest flights");
            title.PixelSize = Mathf.Min(0.17f / title.FontSize, 1.7f / LotNode.SignFont.GetStringSize(title.Text, HorizontalAlignment.Left, -1, title.FontSize).X);
            StringBuilder a = new(), b = new();
            foreach (var k in SoarKinds.All)
            {
                a.Append(a.Length > 0 ? "\n" : "").Append(Loc.T(k.Name)); b.Append(b.Length > 0 ? "\n" : "").Append('\u00a0');   // (an ordinary space at a line's end or begin is left out, and with it the line)
                var l = Book.Of(k.Id);
                for (int i = 0; i < 2; i++)
                {
                    a.Append("\n\u00a0\u00a0\u00a0").Append(i + 1).Append(". ").Append(i >= l.Count ? "…" : l[i].Name.Length > 15 ? l[i].Name[..14] + "…" : l[i].Name);
                    b.Append('\n').Append(i < l.Count ? l[i].Best + " m" : "\u00a0");
                }
            }
            names.Text = a.ToString(); metres.Text = b.ToString();
        }

        void MakeUi()
        {
            if (screen != null || UiRoot.Instance == null) return;
            UiRoot.Instance.AddScreen(panel = new SoarPanel { Name = "SoarPanel", Feature = this, World = world });
            UiRoot.Instance.AddScreen(screen = new SoarScreen { Name = "SoarScreen", Feature = this });
        }

        /// <summary>Is the player with Falka, and she on her platform?</summary>
        public bool AtKeeper(float within = 5f) => Falka is { Away: false, Busy: false } && Falka.GlobalPosition.DistanceTo(world.Player.GlobalPosition) < within;

        public void Open()
        {
            if (Falka == null || Run != null) return;
            if (AgentMode.Active) { Falka.Say("soar_list says what flights there are and what they pay; soar_start, and we leap. In the air soar_fly takes you from column to column!"); return; }
            if (screen == null || IsOpen) return;
            Falka.Wave();
            Falka.Say(Hello[chat++ % Hello.Length]);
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
