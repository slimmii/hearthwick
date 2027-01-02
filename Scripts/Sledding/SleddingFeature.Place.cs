// What stands at the sled run (where: Model/SledRun.cs; what it looks like: SledMeshes.cs): by the finish Signe's shed, open to the run, the fire with two logs to sit
// on, the board with the best times and the sleds that wait; the gates at the start and the finish, the wooden ramps, wands and lanterns along the edges. E by
// Signe opens the page (SledScreen.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Campfire;
using Hearthwick.Core;
using Hearthwick.Records.Model;
using Hearthwick.Sledding.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Sledding
{
    public sealed partial class SleddingFeature
    {
        const float Sight = 300f;

        public SledRun Run { get; private set; }
        /// <summary>Signe, Ansgar and Liv.</summary>
        readonly SledFolk[] folk = new SledFolk[3];
        public SledFolk Signe => folk[0];
        readonly List<(MeshInstance3D Node, Baked Mesh)> toCome = new();
        readonly List<(OmniLight3D Light, Vector3 At)> lamps = new();
        readonly List<(InstKind Kind, Baked Mesh)> wands = new();
        readonly Instancer along = new();
        OmniLight3D fireLight;
        CpuParticles3D smoke;
        Label3D title, names, times;
        SledScreen screen;
        SledPanel panel;
        int boardRev = -1, chat;
        string boardLang;
        bool controlsWere = true, pointerWas, warm;

        /// <summary>What Signe says to whoever comes (English, Loc.N), in turn.</summary>
        static readonly string[] Hello =
        {
            Loc.N("A kilometre of snow, and it only goes one way. Shall we?"), Loc.N("I built the ramps myself. Hold on to the rope and keep your teeth together."),
            Loc.N("Bring your friends. It is twice the fun when somebody is right behind you."), Loc.N("No walking up! You would only slide back down. I bring you to the top."),
        };

        public bool IsOpen => screen != null && screen.Visible;

        /// <summary>A point of Signe's place (SledRun.OnPlace), so far over the snow.</summary>
        public Vector3 On(float x, float z, float up = 0f) { var p = Run.OnPlace(x, z); return new Vector3(p.X, world.HF.Height(p.X, p.Z) + up, p.Z); }
        public Vector3 KeeperAt => On(1.5f, 1.2f);
        /// <summary>Where whoever talks to her stands.</summary>
        public Vector3 CustomerAt => On(1.3f, -0.9f);
        public float KeeperYaw { get { var d = CustomerAt - KeeperAt; return Mathf.Atan2(-d.X, -d.Z); } }
        static readonly (float X, float Z)[] stands = { (-2.9f, 0.6f), (3.4f, -1.4f) };

        void BuildPlace()
        {
            Run = SledRun.Current;
            if (Run == null) { GD.PrintErr("[sledding] no way down for sleds in this world"); return; }
            _ = Mat.NightGlow; _ = Mat.Emissive; _ = Mat.Fire;
            var (run, hf) = (Run, world.HF);
            probe = new Sled(run, hf);
            var shapes = new StaticShapes(GetWorld3D());
            MeshInstance3D Stand(string name, Transform3D at, float far, Func<MeshBuilder> mesh)
            {
                var n = new MeshInstance3D { Name = name, Transform = at, VisibilityRangeEnd = far };
                AddChild(n);
                toCome.Add((n, new Baked(mesh).Start()));
                return n;
            }
            void Solid(Transform3D on, Vector3 at, Vector3 size) => shapes.Box(on * new Transform3D(Basis.Identity, at), size);
            Transform3D Here(float x, float z, float turn) => new(new Basis(Vector3.Up, run.PlaceYaw + turn), On(x, z));
            void Light(Vector3 at, float range, float bright, string colour)
            {
                var l = new OmniLight3D { Position = at, LightColor = Palette.Hex(colour), LightEnergy = bright, OmniRange = range, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 25f };
                AddChild(l);
                lamps.Add((l, at));
            }

            // Signe's place
            var frame = Here(0f, 0f, 0f);
            Stand("Shed", frame, 700f, SledMeshes.Shed);
            Stand("ShedSnow", frame, 700f, SledMeshes.ShedSnow);
            foreach (var (at, size) in SledMeshes.ShedSolid()) Solid(frame, at, size);
            Light(frame * SledMeshes.ShedLamp, 8f, 1.6f, "#ffd59a");
            var fire = Here(-4.6f, -1.2f, 0f);
            Stand("Fire", fire, 250f, SledMeshes.Basket).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            shapes.Cylinder(fire.Origin.X, fire.Origin.Y, fire.Origin.Z, 0.62f, 0.8f);
            fireLight = new OmniLight3D { Position = fire.Origin + Vector3.Up * 1f, LightColor = Palette.Hex("#ff9a4a"), LightEnergy = 1.4f, OmniRange = 7f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 70f, DistanceFadeLength = 20f };
            AddChild(fireLight);
            smoke = new CpuParticles3D
            {
                Name = "Smoke", Position = fire.Origin + Vector3.Up * 1.1f, Amount = 16, Lifetime = 3.6f, Preprocess = 3f, Emitting = false, Visible = false,
                Mesh = Soaring.SoaringFeature.Puff(), Direction = Vector3.Up, Spread = 8f, Gravity = new Vector3(0.3f, 0.35f, 0.2f), InitialVelocityMin = 0.35f, InitialVelocityMax = 0.6f, ScaleAmountMin = 0.6f, ScaleAmountMax = 1.1f,
                ScaleAmountCurve = Soaring.SoaringFeature.Grow(), ColorRamp = Soaring.SoaringFeature.Fade(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 160f,
            };
            AddChild(smoke);
            Hearths.Add(new Hearth { Owner = this, At = fire.Origin + Vector3.Up * 0.6f, Floor = fire.Origin.Y, Reach = 2.2f });
            var body = Seating.Body("camp_log") ?? (0.95f, 0.36f, 0.36f);
            foreach (float a in new[] { 2.1f, -2.3f })
            {
                var at = fire.Origin + new Basis(Vector3.Up, run.PlaceYaw + a) * new Vector3(0f, 0f, -1.75f);
                at.Y = hf.Height(at.X, at.Z);
                var to = fire.Origin - at;
                var xf = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-to.X, -to.Z)), at);
                AddChild(new MeshInstance3D { Name = "Log", Mesh = CampfireMeshes.SeatLog(true), Transform = xf, VisibilityRangeEnd = 160f });
                shapes.Box(xf * new Transform3D(Basis.Identity, Vector3.Up * (body.H * 0.5f)), new Vector3(body.W, body.H, body.D));
                Seats.AddProp(this, "camp_log", -1, xf, ground: p => hf.Height(p.X, p.Z), key: a > 0f ? 1 : 2);
            }
            foreach (var (x, z, turn, paint) in new[] { (2.6f, -3.4f, 0.2f, 2), (0.9f, -3.9f, -0.15f, 4), (-1.3f, -3.6f, 0.35f, 3) })
            {
                var at = Here(x, z, turn);
                float yaw = run.PlaceYaw + turn;
                var l = Lies(at.Origin, yaw);
                Stand("Waiting", new Transform3D(Basis.FromEuler(new Vector3(l.X, yaw, l.Y)), at.Origin), 220f, () => SledMeshes.Sled(paint));
            }

            // the board, turned to whoever comes off the run
            var board = Stand("Board", Here(5.1f, 0.6f, 0.5f * run.Hand), 400f, SledMeshes.Board);
            Solid(board.Transform, SledMeshes.BoardSolid.At, SledMeshes.BoardSolid.Size);
            var slate = SledMeshes.SlateAt;
            title = Text(board, new Vector3(0f, SledMeshes.TitleY, SledMeshes.TitleZ), 64, Palette.Hex("#ffe9b8"), HorizontalAlignment.Center, VerticalAlignment.Center);
            names = Text(board, new Vector3(SledMeshes.SlateHalfW - 0.07f, slate.Y + SledMeshes.SlateHalfH - 0.05f, slate.Z - 0.012f), 48, Palette.Hex("#f3eedd"), HorizontalAlignment.Left, VerticalAlignment.Top);
            times = Text(board, new Vector3(-SledMeshes.SlateHalfW + 0.07f, slate.Y + SledMeshes.SlateHalfH - 0.05f, slate.Z - 0.012f), 48, Palette.Hex("#ffdf8c"), HorizontalAlignment.Right, VerticalAlignment.Top);

            // the gates: the finish, the start at the top and the one halfway
            void Gate(string name, float s, float half, Vector3 lamp, Func<MeshBuilder> mesh)
            {
                var p = run.At(s);
                float y = hf.Height(p.X, p.Z), yaw = run.Yaw(s);
                var at = new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(p.X, y, p.Z));
                Stand(name, at, 900f, mesh);
                foreach (int q in new[] { -1, 1 })
                {
                    var foot = at * new Vector3(q * half, 0f, 0f);
                    shapes.Cylinder(foot.X, foot.Y - 1f, foot.Z, 0.25f, 4f);
                    Light(at * new Vector3(q * lamp.X, lamp.Y, lamp.Z), 9f, 1.5f, "#ffd59a");
                }
            }
            Gate("Finish", run.Length, SledMeshes.FinishHalf, SledMeshes.FinishLamp, SledMeshes.Finish_);
            foreach (float s in SledKinds.All.Select(k => SledKinds.StartOf(k, run)).Distinct()) Gate("Start", s, SledMeshes.StartHalf, SledMeshes.StartLamp, SledMeshes.Start);

            // the ramps: one bumps into their planks as they are drawn
            foreach (var r in run.Ramps)
            {
                var o = run.At(r.S - r.Length * 0.5f);
                var origin = new Vector3(o.X, hf.Height(o.X, o.Z), o.Z);
                Vector3 Snow(float s, float d) { var p = run.At(r.S - r.Length + s, d); return new Vector3(p.X, hf.Height(p.X, p.Z), p.Z) - origin; }
                Stand("Ramp", new Transform3D(Basis.Identity, origin), 600f, () => SledMeshes.Ramp(r, Snow));
                var solid = new StaticBody3D { Name = "RampBody", Position = origin, CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
                solid.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = SledMeshes.RampFaces(r, Snow), BackfaceCollision = true } });
                AddChild(solid);
            }

            Ridden();

            // wands along the edges, every eighth pair with lanterns
            for (int i = 0; i < 2; i++) { bool lantern = i == 1; wands.Add((new InstKind { Id = lantern ? "sled_lantern" : "sled_wand", VisibleTo = lantern ? 420f : 200f, Chunk = 64f }, new Baked(() => SledMeshes.Wand(lantern)).Start())); }

            SledFolk Folk(int who, Vector3 at, float yaw)
            {
                var f = new SledFolk { Name = who < 0 ? SledKinds.Keeper : SledKinds.Riders[who], Feature = this, Who = who, Home = at, Rest = yaw, Position = at };
                AddChild(f);
                world.Interactables.Add(f);
                return f;
            }
            folk[0] = Folk(-1, KeeperAt, KeeperYaw);
            for (int i = 0; i < 2; i++)
            {
                var at = On(stands[i].X, stands[i].Z);
                var to = (i == 0 ? fire.Origin : KeeperAt) - at;
                folk[i + 1] = Folk(i, at, Mathf.Atan2(-to.X, -to.Z));
            }
        }

        void PlantWands()
        {
            var (run, hf) = (Run, world.HF);
            int n = 0;
            for (float s = -6f; s < run.Length + 30f; s += 14f, n++)
                foreach (int q in new[] { -1, 1 })
                {
                    // (none in the way of whoever walks over from Signe's)
                    if (s > run.Length - 6f && (run.At(s, q * 8.2f) - run.Place).Length < SledRun.PlaceRadius + 4f) continue;
                    var p = run.At(s, q * 8.2f);
                    along.Add(wands[n % 8 == 3 ? 1 : 0].Kind, Instancer.Stand(p.X, hf.Height(p.X, p.Z), p.Z, run.Yaw(s) + (q < 0 ? Mathf.Pi : 0f)));
                }
            along.Build(this, "Wands");
        }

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
            MakeUi();
            // (a mesh a frame, once they are made)
            for (int i = 0, made = 0; i < toCome.Count && made < 1; )
            {
                var (n, mesh) = toCome[i];
                if (!mesh.Built) { i++; continue; }
                n.Mesh = mesh.Mesh;
                made++;
                toCome.RemoveAt(i);
            }
            if (wands.Count > 0 && toCome.Count == 0 && wands.TrueForAll(static w => w.Mesh.Built)) { foreach (var (k, m) in wands) k.Mesh = m.Mesh; PlantWands(); wands.Clear(); }
            var eye = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition : KeeperAt;
            float far = eye.DistanceTo(KeeperAt);
            bool show = far < Sight;
            foreach (var f in folk)
            {
                float off = eye.DistanceTo(f.GlobalPosition);
                bool seen = off < Sight;
                if (f.Visible != seen) f.Visible = seen;
                f.Rig.Animate = f.Riding || off < 120f;
                if (f.Riding || f.Walking) f.Voice(dt); else if (seen) f.Step(dt, world);
            }
            if (!warm && (far < 250f || Waiting != null || Racing != null)) { warm = true; Warm(); }
            if (show && (boardRev != Revision || boardLang != Loc.Lang)) Write();
            if (smoke.Visible != far < 160f) { smoke.Visible = far < 160f; smoke.Emitting = smoke.Visible; }
            bool lit = world.Time.Night > 0.3f;
            foreach (var (l, at) in lamps) { bool on = lit && eye.DistanceTo(at) < 120f; if (l.Visible != on) l.Visible = on; }
            if (fireLight.Visible != far < 95f) fireLight.Visible = far < 95f;
            if (fireLight.Visible) { float t = (float)(FilmFeature.Seconds % 3600.0); fireLight.LightEnergy = (lit ? 1.7f : 0.7f) * (0.9f + 0.1f * Mathf.Sin(t * 9.1f) * Mathf.Sin(t * 5.3f + 1f)); }
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted || Lifting) Close();
            else world.InteractUsed = true;
        }

        /// <summary>The best times of every race on the board.</summary>
        void Write()
        {
            boardRev = Revision; boardLang = Loc.Lang;
            title.Text = Loc.T("The fastest sleds");
            title.PixelSize = Mathf.Min(0.17f / title.FontSize, 1.7f / LotNode.SignFont.GetStringSize(title.Text, HorizontalAlignment.Left, -1, title.FontSize).X);
            StringBuilder a = new(), b = new();
            foreach (var k in SledKinds.All)
            {
                a.Append(a.Length > 0 ? "\n" : "").Append(Loc.T(k.Name)); b.Append(b.Length > 0 ? "\n" : "").Append(Mathf.RoundToInt(Run.Length - SledKinds.StartOf(k, Run))).Append(" m");   // (a line of spaces alone is left out: each has something in it)
                var l = Book.Of(k.Id);
                for (int i = 0; i < 2; i++)
                {
                    a.Append("\n\u00a0\u00a0\u00a0").Append(i + 1).Append(". ").Append(i >= l.Count ? "…" : l[i].Name.Length > 15 ? l[i].Name[..14] + "…" : l[i].Name);
                    b.Append('\n').Append(i < l.Count ? RecordBook.Clock(l[i].Best) : "–");
                }
            }
            names.Text = a.ToString(); times.Text = b.ToString();
        }

        void MakeUi()
        {
            if (screen != null || UiRoot.Instance == null) return;
            UiRoot.Instance.AddScreen(panel = new SledPanel { Name = "SledPanel", Feature = this, World = world });
            UiRoot.Instance.AddScreen(screen = new SledScreen { Name = "SledScreen", Feature = this });
        }

        public bool AtKeeper(float within = 5f) => Run != null && KeeperAt.DistanceTo(world.Player.GlobalPosition) < within;

        public void Open()
        {
            if (Signe == null || Ride != null || Lifting) return;
            if (AgentMode.Active) { Signe.Say("sled_list says what races there are; sled_start, and you go down with whoever comes along. Ask a friend to race you!"); return; }
            if (screen == null || IsOpen) return;
            Signe.Wave();
            Signe.Say(Hello[chat++ % Hello.Length]);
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
