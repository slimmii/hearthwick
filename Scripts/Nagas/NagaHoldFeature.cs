// Tidecoil, the fortress of the nagas, under the sea in its south-east (where, and the island round it:
// World/WorldLayout.Naga.cs; what stands where: Model/NagaPlan.cs; the great serpent: Model/GreatSerpent.cs; its meshes:
// NagaMeshes.cs, the moss over them NagaMoss.cs). Seen from the shore a stone serpent with seven heads stands out of the sea
// over an island's cliff, her hood spread behind a tower with a pearl that shines after dark, her body coming up out of the
// waves again and again. One rows in under it and dives: tiered towers and walled wards step down the island under the
// water, and on the reef 40 m down an avenue of cobras with pearls in their jaws leads to the steps, that two colossal nagas
// bar with their tridents, and the court, where the gate stands in a serpent's open jaws under her burning eyes (a diver
// gets there and back on one breath, if only just). The gate is shut: one may knock (E), three blows go round the halls,
// something hisses, and somebody behind it says that they are not open yet. The gate is a node of its own (NagaGate), so
// that a later day can open it. The water over the grounds is darker and greener than elsewhere, but stiller: what stands in
// it looms (Gloom).
//
// Whoever has been in its court has it in their journal (a place, JournalBook.NagaId) and on their map. All of it follows
// from the seed, and the knock is heard by the one who knocks, so nothing is sent or saved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Campfire;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Nagas.Model;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Nagas
{
    /// <summary>The shut gate: one knocks, and is answered from behind it.</summary>
    public sealed partial class NagaGate : Node3D, IInteractable
    {
        public const string Voice = "a hissing voice behind the gate";
        /// <summary>How long after the first blow the answer comes (after the hiss).</summary>
        const float AnswerAfter = NagaSounds.HissTo + 0.1f;

        static readonly string[] Answers =
        {
            Loc.N("Ssso. Someone from the dry world knocks. We are not open yet."),
            Loc.N("The tide is not right for guests. Come back when it turns. Not that tide. A later one."),
            Loc.N("Hush, air-breather. The queen is sleeping. Not yet."),
            Loc.N("We heard you. The fish heard you. The whole sea heard you. Not yet!"),
            Loc.N("You knock well, for one without gills. Still: not yet."),
        };

        Label3D bubble;
        AudioStreamPlayer3D sound;
        float bubbleT, answerIn = -1f;
        int knocks;
        static Task<AudioStreamWav> knock;
        static AudioStreamWav Knocking => SeaSound.Get(ref knock, NagaSounds.RenderKnock);

        public string Saying => bubbleT > 0f ? bubble.Text : null;
        public int Knocks => knocks;

        public override void _Ready()
        {
            bubble = new Label3D
            {
                Position = new Vector3(0f, 3.1f, NagaMeshes.DoorZ - 0.9f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40, OutlineSize = 14,
                Modulate = Palette.Hex("#1f4a44"), OutlineModulate = Palette.Hex("#f0fff8"), Visible = false, Width = 720,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Bottom, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            sound = new AudioStreamPlayer3D { Name = "Knock", UnitSize = 14f, MaxDistance = 160f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = new Vector3(0f, 1.5f, NagaMeshes.DoorZ) };
            AddChild(sound);
        }

        // (a little up, and a little further: a diver floats at the door rather than standing at it)
        public Vector3 InteractPoint => ToGlobal(new Vector3(0f, 1.6f, NagaMeshes.DoorZ - 0.6f));
        public float InteractRadius => 3f;
        public Vector3 MarkerPoint => ToGlobal(new Vector3(0f, 2f, NagaMeshes.DoorZ - 0.6f));
        public string InteractPrompt => Loc.T("Knock on the gate");
        public string InteractTitle => Loc.T("Gate");
        public string InteractVerb => Loc.T("Knock");
        public bool CanInteract(PlayerCharacter p) => p.Riding == null && answerIn < 0f;
        public void Interact(PlayerCharacter p) => Knock();

        public void Knock()
        {
            if (answerIn >= 0f) return;
            if (Knocking is AudioStreamWav s) { sound.Stream = s; sound.Play(); }
            bubbleT = 0f;
            bubble.Visible = false;
            answerIn = AnswerAfter;
        }

        /// <summary>Makes the knock's sound beforehand (it takes a moment).</summary>
        public static void Prepare() => _ = Knocking;

        public void Hush() { answerIn = -1f; bubbleT = 0f; knocks = 0; if (bubble != null) bubble.Visible = false; }

        public void Step(float dt)
        {
            if (bubbleT > 0f && (bubbleT -= dt) <= 0f) bubble.Visible = false;
            if (answerIn < 0f || (answerIn -= dt) > 0f) return;
            answerIn = -1f;
            var line = SpokenLine.Unpack(SpokenLine.Pack(null, Answers[knocks++ % Answers.Length]));
            bubble.Text = line.Shown;
            bubble.Visible = true;
            bubbleT = Mathf.Clamp(1.8f + line.Shown.Length * 0.062f, 3.5f, 16f);
            Events.Emit(Events.Spoke, new Speech(this, Voice, line.English));
        }
    }

    [GameFeature("naga", 349)]
    public sealed partial class NagaHoldFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>From here on its simpler stand-in is drawn, clustered on a grid of FarCell metres.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 180f : 320f;
        const float FarCell = 0.45f;
        /// <summary>How far outside its grounds the sea mist round it begins.</summary>
        const float HazeReach = 170f;

        GameWorld world;
        MeshInstance3D far;
        NagaShafts shafts;
        readonly List<OmniLight3D> lamps = new();
        float pollIn;

        public NagaPlan Plan { get; private set; }
        public NagaHold Naga => Plan?.Naga;
        public NagaGate Gate { get; private set; }
        JournalFeature Journal => world.Feature<JournalFeature>();
        /// <summary>Has this player stood in its court?</summary>
        public bool Been => Journal?.Book.Has(JournalFeature.Place, JournalBook.NagaId) ?? false;

        public void Init(GameWorld w)
        {
            world = w;
            Plan = NagaPlan.Get(w.HF);
            if (Plan == null) return;
            Transform = new Transform3D(new Basis(Vector3.Up, Naga.Yaw), new Vector3(Naga.At.X, 0f, Naga.At.Z));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var parts = new List<Part>();
            void Add(string name, NagaMoss.Growth moss, Action<MeshBuilder> shape)
            {
                var b = new MeshBuilder();
                shape(b);
                NagaMoss.Weather(b, Mat.NightGlow);
                parts.Add(new Part { Name = name, Stone = b, Moss = moss });
            }
            var plan = Plan;
            var over = Vector3.Up * NagaHold.Ground;
            Add("House", new(1f), b => { using (b.PushXf(over)) NagaMeshes.House(b); });
            Add("Court", new(1f, Walked: true), b => { NagaMeshes.Court(b); NagaMeshes.Steps(b); });
            Add("Avenue", new(1f, Walked: true), b => NagaMeshes.Slabs(b, plan));
            Add("Cobras", new(0.6f), b => NagaMeshes.Cobras(b, plan));
            Add("Serpent", new(0.6f, 1.9f), b => { foreach (int run in new[] { GreatSerpent.Tail, GreatSerpent.Hump, GreatSerpent.Arch }) NagaMeshes.SerpentRun(b, run); });
            Add("Coils", new(0.6f, 1.9f), b => NagaMeshes.SerpentRun(b, GreatSerpent.Coils));
            Add("Hood", new(0.6f, 1.8f), b => { NagaMeshes.Hood(b); NagaMeshes.Necks(b); });
            Add("Great", new(0.8f, 1.9f), b => NagaMeshes.Tower(b, NagaPlan.Great, 300, NagaPlan.GreatPearl));
            foreach (int s in new[] { -1, 1 })
            {
                string side = s < 0 ? "Right" : "Left";
                Add("Guard" + side, new(0.5f), b => NagaMeshes.Guard(b, plan, s));
                Add("Towers" + side, new(0.8f), b => { for (int i = 0; i < plan.Towers.Count; i++) if (plan.Towers[i].X * s > 0f) NagaMeshes.Tower(b, plan.Towers[i], 100 + i * 40); });
                Add("Walls" + side, new(1f), b => { for (int i = 0; i < plan.Walls.Count; i++) if ((plan.Walls[i].X0 + plan.Walls[i].X1) * s > 0f || s > 0 && plan.Walls[i].X0 + plan.Walls[i].X1 == 0f) NagaMeshes.Wall(b, plan.Walls[i], 400 + i); });
                Add("Shrines" + side, new(1f), b => { for (int i = 0; i < NagaPlan.Shrines.Length; i++) if (NagaPlan.Shrines[i].X * s > 0f) NagaMeshes.Shrine(b, NagaPlan.Shrines[i], 500 + i); });
            }
            var leaves = new MeshBuilder();
            NagaMeshes.Gate(leaves);
            NagaMoss.Weather(leaves, Mat.NightGlow, NagaHold.Ground);
            // (with its mesh from the start: the near ones are its visibility children. The moss is added to it when it has grown)
            far = new MeshInstance3D { Name = "Far", VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f, Mesh = MeshClusters.Make(Afar(parts.Select(p => p.Stone))) };
            AddChild(far);
            MeshInstance3D Put(Node3D to, string name, Mesh m)
            {
                var mi = new MeshInstance3D { Name = name, Mesh = m };
                to.AddChild(mi);
                // (the far one's stand-in: one of the two is always drawn)
                mi.VisibilityParent = mi.GetPathTo(far);
                return mi;
            }
            foreach (var p in parts) Put(this, p.Name, p.Stone.ToMesh());
            Gate = new NagaGate { Name = "Gate", Position = Vector3.Up * NagaHold.Ground };
            AddChild(Gate);
            Put(Gate, "Leaves", leaves.ToMesh());
            w.Interactables.Add(Gate);
            NagaGate.Prepare();
            Fires();
            Shapes();
            AddChild(shafts = new NagaShafts());
            Triangles = parts.Sum(p => p.Stone.TriangleCount);
            BuiltIn = (int)watch.ElapsedMilliseconds;
            if (DisplayServer.GetName() != "headless") GrowMoss(parts);
        }

        /// <summary>A part of the fortress: its stone, what grows on it, the moss once it has grown.</summary>
        sealed class Part
        {
            public string Name;
            public MeshBuilder Stone, Green;
            public NagaMoss.Growth Moss;
        }

        /// <summary>How many triangles its stone and its moss have, how long building it took and growing the moss (ms).</summary>
        public int Triangles { get; private set; }
        public int MossTriangles { get; private set; }
        public int BuiltIn { get; private set; }
        public int GrownIn { get; private set; }

        /// <summary>The simpler version for seeing it from afar.</summary>
        static List<MeshClusters.Surface> Afar(IEnumerable<MeshBuilder> parts) =>
            MeshClusters.Join(parts.SelectMany(p => p.Surfaces())).Select(s => MeshClusters.Cluster(s, FarCell)).ToList();

        Task<(List<Part> Parts, List<MeshClusters.Surface> Afar)> growing;
        readonly Queue<Part> grown = new();

        /// <summary>The moss grows off the main thread (it goes over every edge of the stone), and is put in a part a frame.</summary>
        void GrowMoss(List<Part> parts)
        {
            Material stone = Mat.Toon, glow = Mat.NightGlow;
            var xf = Transform;
            var hf = world.HF;
            bool plain = GraphicsFeature.Started.PlainShapes;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            growing = Task.Run(() =>
            {
                bool Under(Vector3 p) { var q = xf * p; return p.Y < hf.Height(q.X, q.Z) - 0.15f; }
                for (int i = 0; i < parts.Count; i++) parts[i].Green = NagaMoss.Grow(parts[i].Stone, stone, glow, 900 + i * 13, parts[i].Moss, plain, Under);
                var afar = Afar(parts.SelectMany(p => new[] { p.Stone, p.Green }));
                GrownIn = (int)watch.ElapsedMilliseconds;
                return (parts, afar);
            });
        }

        void Grown()
        {
            if (growing is { IsCompleted: true })
            {
                if (growing.IsFaulted) GD.PushError("Tidecoil's moss did not grow: " + growing.Exception);
                else
                {
                    far.Mesh = MeshClusters.Make(growing.Result.Afar);
                    foreach (var p in growing.Result.Parts) { grown.Enqueue(p); MossTriangles += p.Green.TriangleCount; }
                }
                growing = null;
            }
            if (grown.Count == 0) return;
            var part = grown.Dequeue();
            if (part.Green.IsEmpty) return;
            var mi = new MeshInstance3D { Name = part.Name + "Moss", Mesh = part.Green.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(mi);
            mi.VisibilityParent = mi.GetPathTo(far);
        }

        /// <summary>The fires in the bowls (the campfire's flames, burning sea-green), and the light by them and by the pearls
        /// on the pillars.</summary>
        void Fires()
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/flame.gdshader") };
            mat.SetShaderParameter("speed", 0.6f);
            foreach (var (at, size) in NagaMeshes.Bowls)
            {
                var p = at + Vector3.Up * (NagaMeshes.FireUp * size);
                AddChild(new MeshInstance3D { Name = "Fire", Mesh = CampfireMeshes.SeaFlames, MaterialOverride = mat, Position = p, Scale = Vector3.One * (size * 2.1f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 900f });
                if (size > 1.4f) Lamp(p + new Vector3(0f, size * 0.8f, -0.6f), 16f, 2.2f);
            }
            // (one light between a pair of cobras, at their pearls)
            for (int i = 0; i + 1 < Plan.Cobras.Count; i += 2)
            {
                var p = NagaMeshes.PearlOf(Plan.Cobras[i]);
                Lamp(new Vector3(0f, p.Y, p.Z), 12f, 1.3f);
            }
            // (the two giants at the steps, lit from their feet; the hood over the gate, from behind her jaws)
            foreach (int s in new[] { -1, 1 })
            {
                Lamp(new Vector3(s * (NagaPlan.GuardX - 5.5f), NagaPlan.GuardY + 3f, NagaPlan.GuardZ - 6.5f), 24f, 3.2f, "#8adfe6");
                Lamp(new Vector3(s * 9f, NagaHold.Ground + 12f, -6f), 22f, 2f, "#7fd4e0");
            }
            // the serpent's eyes over the gate, and the light in her jaws; the pearl on the great tower, a beacon at night
            foreach (var e in NagaMeshes.MawEyes) Lamp(e + new Vector3(e.X * 0.2f, -0.4f, -1.6f), 13f, 1.6f, "#ffb846");
            Lamp(new Vector3(0f, NagaHold.Ground + 8.5f, -3.2f), 15f, 3f, "#ffa64a");
            Lamp(new Vector3(0f, NagaPlan.Great.Top + NagaPlan.GreatPearl * 1.75f, NagaPlan.Great.Z - 4.5f), 34f, 3f, "#b8fff0", 700f);
        }

        void Lamp(Vector3 at, float range, float energy, string hex = "#7ff0d2", float sight = 110f)
        {
            var l = new OmniLight3D
            {
                Position = at, LightColor = Palette.Hex(hex), LightEnergy = energy, OmniRange = range, Visible = false, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = sight, DistanceFadeLength = 40f,
            };
            AddChild(l);
            lamps.Add(l);
        }

        /// <summary>What one walks on and bumps into: the paving, the steps, the gatehouse with its gate shut, the bowls, the
        /// wards' walls, the towers and the shrines as boxes and cylinders; the serpents (the great one, the gate's, the
        /// guardians, the cobras) by their faces.</summary>
        void Shapes()
        {
            var shapes = new StaticShapes(GetWorld3D());
            var xf = Transform;
            const float g = NagaHold.Ground, pave = NagaMeshes.Paving, hw = NagaMeshes.HalfW, bodyH = NagaMeshes.BodyH;
            void Box(float x0, float x1, float y0, float y1, float z0, float z1) =>
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f)), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            void Post(float x, float y, float z, float r, float h) { var p = xf * new Vector3(x, y, z); shapes.Cylinder(p.X, p.Y, p.Z, r, h); }
            // the court (over its ground) and in under the arch, the landing at the steps' head
            Box(-NagaHold.CourtHalf - 0.9f, NagaHold.CourtHalf + 0.9f, g + pave - 1f, g + pave, -NagaHold.CourtDeep - 0.7f, 0.1f);
            Box(-NagaMeshes.R0, NagaMeshes.R0, g + pave - 1f, g + pave, 0f, NagaMeshes.DoorZ + 0.2f);
            Box(-NagaHold.StairHalf, NagaHold.StairHalf, g + pave - 1f, g + pave, -NagaHold.CourtDeep - 1.5f, -NagaHold.CourtDeep);
            // the steps: a slope over their treads' noses (a little over the rock's), the serpents' bodies along it
            var top = new Vector3(0f, g + 0.18f, -NagaHold.CourtDeep - 1.5f);
            var foot = new Vector3(0f, -NagaHold.ApronDepth + 0.18f, NagaHold.StairFoot);
            var up = (top - foot).Normalized();
            var basis = new Basis(Vector3.Right, up.Cross(Vector3.Right), up);
            float len = (top - foot).Length();
            var mid = (top + foot) * 0.5f;
            shapes.Box(xf * new Transform3D(basis, mid - basis.Y * 0.5f), new Vector3(2f * NagaHold.StairHalf, 1f, len));
            foreach (int s in new[] { -1, 1 })
                shapes.Box(xf * new Transform3D(basis, mid + new Vector3(s * NagaMeshes.RailX, 0f, 0f) + basis.Y * 0.4f), new Vector3(1f, 1.8f, len));
            // the gatehouse: the plinth either side, the walls stepping in to the gate as the arch's rings do, the gate, what
            // is over the arch, the roof
            foreach (int s in new[] { -1, 1 })
            {
                void Side(float a, float b, float y0, float y1, float z0, float z1) => Box(Mathf.Min(s * a, s * b), Mathf.Max(s * a, s * b), g + y0, g + y1, z0, z1);
                Side(NagaMeshes.R0, hw + 0.9f, -2f, 1f, -1.9f, 10f);
                Side(NagaMeshes.R0, hw, -2f, bodyH, 0f, 10f);
                Side(NagaMeshes.R1, NagaMeshes.R0, -2f, bodyH, 0.7f, 5f);
                Side(NagaMeshes.R2, NagaMeshes.R1, -2f, bodyH, 1.4f, 5f);
                Side(NagaMeshes.QuayFrom, NagaMeshes.QuayTo, 0f, 1.08f, -NagaHold.CourtDeep - 0.3f, -NagaHold.CourtDeep + 0.5f);
                Post(s * NagaMeshes.RailX, g, -NagaHold.CourtDeep + 0.1f, 0.7f, 6.4f);
            }
            Box(-NagaMeshes.R0, NagaMeshes.R0, g + NagaMeshes.Apex(NagaMeshes.R0), g + bodyH, 0f, 5f);
            Box(-hw - 0.5f, hw + 0.5f, g + bodyH, g + bodyH + 1.2f, -0.3f, 9.3f);
            foreach (var (at, size) in NagaMeshes.Bowls) Post(at.X, at.Y - 0.2f, at.Z, 0.9f * size, 1.95f * size + 0.2f);
            foreach (var t in Plan.Towers) Tower(t, t.R * 0.2f);
            Tower(NagaPlan.Great, NagaPlan.GreatPearl);
            void Tower(NagaTower t, float pearl)
            {
                Post(t.X, t.Foot, t.Z, t.R * 1.08f, t.Body - t.Foot);
                float h = (t.Top - t.Body) / t.Tiers;
                for (int i = 0; i < t.Tiers; i++) Post(t.X, t.Body + h * i, t.Z, t.At(t.Body + h * i) * 1.08f, h);
                Post(t.X, t.Top, t.Z, pearl * 1.5f, pearl * 2.7f);
            }
            // the wards' walls (to their railings), the shrines (their vaults in two steps)
            foreach (var w in Plan.Walls)
            {
                float x0 = Mathf.Min(w.X0, w.X1), x1 = Mathf.Max(w.X0, w.X1), z0 = Mathf.Min(w.Z0, w.Z1), z1 = Mathf.Max(w.Z0, w.Z1);
                // (from the face back: the wall; its railing)
                const float walk = NagaMeshes.WalkUp;
                (float, float, float, float) Back(float depth, float from) => w.Nx < 0f ? (x0 - from, x0 - from + depth, z0, z1) : w.Nx > 0f ? (x1 + from - depth, x1 + from, z0, z1)
                    : w.Nz < 0f ? (x0, x1, z0 - from, z0 - from + depth) : (x0, x1, z1 + from - depth, z1 + from);
                var (a0, a1, b0, b1) = Back(NagaHold.Skirt, 0f);
                Box(a0, a1, w.Foot, w.Y + walk, b0, b1);
                (a0, a1, b0, b1) = Back(0.6f, 0f);
                Box(a0, a1, w.Y + walk, w.Y + walk + NagaMeshes.RailH, b0, b1);
            }
            foreach (var h in NagaPlan.Shrines)
            {
                Box(h.X - h.HalfL - 0.3f, h.X + h.HalfL + 0.3f, h.Y - 1f, h.Y + h.Wall + h.Roof * 0.3f, h.Z - h.HalfD, h.Z + h.HalfD);
                Box(h.X - h.HalfL - 0.3f, h.X + h.HalfL + 0.3f, h.Y + h.Wall, h.Y + h.Wall + h.Roof * 0.64f, h.Z - h.HalfD * 0.72f, h.Z + h.HalfD * 0.72f);
                Box(h.X - h.HalfL - 0.3f, h.X + h.HalfL + 0.3f, h.Y + h.Wall, h.Y + h.Wall + h.Roof, h.Z - h.HalfD * 0.3f, h.Z + h.HalfD * 0.3f);
            }
            // the serpents
            var body = new StaticBody3D { Name = "Serpents", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            void Faces(Action<MeshBuilder> shape)
            {
                // (the same on every graphics level)
                var b = new MeshBuilder { Coarse = 1, Bevel = 0f };
                shape(b);
                body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = b.Faces(), BackfaceCollision = true } });
            }
            for (int run = 0; run < GreatSerpent.Runs.Length; run++) { int k = run; Faces(b => NagaMeshes.SerpentRun(b, k, true)); }
            Faces(b => { NagaMeshes.Hood(b, true); NagaMeshes.Necks(b, true); });
            Faces(b => { using (b.PushXf(Vector3.Up * g)) NagaMeshes.HouseSolid(b); });
            foreach (int s in new[] { -1, 1 }) Faces(b => NagaMeshes.Guard(b, Plan, s, true));
            Faces(b => NagaMeshes.Cobras(b, Plan, true));
            AddChild(body);
        }

        public void NewGame() => Gate?.Hush();
        public void Load(JsonNode data) => Gate?.Hush();

        public void Tick(double delta)
        {
            if (Plan == null || world.Player == null) return;
            Gate.Step((float)delta);
            Grown();
            float night = world.Time.Night;
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            float away = Naga.Outside(eye.X, eye.Z);
            world.Time.Gloom = Mathf.Clamp(-away / 40f, 0f, 1f);
            world.Time.Haze = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(1f - away / HazeReach, 0f, 1f));
            bool dark = night > 0.15f || world.Time.Submerged > 0f;
            var sun = world.Time.SunDir;
            shafts.Step(Transform.Basis.Inverse() * sun, away < 60f ? world.Time.Submerged * Mathf.Clamp(sun.Y * 2.2f, 0f, 1f) : 0f, world.Time.Murk);
            foreach (var l in lamps) l.Visible = dark && away < l.DistanceFadeBegin + l.DistanceFadeLength;
            if ((pollIn -= (float)delta) > 0f) return;
            pollIn = 0.5f;
            if (world.Mode != GameMode.Play || SharedWorld.LocalAbsent || Been) return;
            var p = world.Player.GlobalPosition;
            var (lx, lz) = Naga.Local(p.X, p.Z);
            // (on the paving, or swimming over it)
            if (Mathf.Abs(lx) > NagaHold.CourtHalf + 2f || lz < -NagaHold.CourtDeep - 3f || lz > 3f || p.Y < NagaHold.Ground - 2f || p.Y > NagaHold.Ground + 9f) return;
            if (Journal?.Note(JournalFeature.Place, JournalBook.NagaId, NagaHold.Name, NagaHold.Name).New == true)
                world.Toast(Loc.F("{0}, the castle of the nagas. The gates are not open yet.", NagaHold.Name));
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Plan != null && Been) yield return new MapMark(GlobalPosition, NagaHold.Name, "naga", MapSign.Naga);
        }

        // ---------------------------------------------------------------- MCP

        /// <summary>A place of the castle's frame `up` over the ground there (on the paving, the steps, the reef), kept under
        /// the surface, where a diver floats.</summary>
        public Vector3 Under(float x, float z, float up = 1.6f)
        {
            var q = Naga.ToWorld(x, z);
            float floor = world.HF.Height(q.X, q.Z);
            return new Vector3(q.X, Mathf.Min(floor + up, -2.5f), q.Z);
        }

        /// <summary>The sea's surface over the gate.</summary>
        public Vector3 OverGate { get { var q = Naga.ToWorld(0f, -2.4f); return new Vector3(q.X, 0f, q.Z); } }

        public string StateKey => "naga";
        public JsonNode McpState() => Plan == null ? null : new JsonObject
        {
            ["name"] = NagaHold.Name, ["at"] = new JsonArray(Math.Round(Naga.At.X, 1), Math.Round(Naga.At.Z, 1)), ["rock"] = new JsonArray(Math.Round(Naga.Rock.X, 1), Math.Round(Naga.Rock.Z, 1)),
            ["distance"] = Math.Round(world.Player.GlobalPosition.DistanceTo(GlobalPosition), 1), ["been"] = Been, ["gate"] = "shut", ["knocks"] = Gate.Knocks, ["saying"] = Gate.Saying,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("naga", "Tidecoil, the nagas' fortress under the sea in its south-east (for tests): where it is, whether the player has found it, its " +
                "towers, walls and shrines, the great serpent. go: 'surface' floats the player at the surface off the end of the drowned avenue, facing the " +
                "island and the serpent's arch over the avenue; 'tower' at the surface before her coils and the great tower, facing it; the others dive them " +
                "in (breath full), facing into the rock: 'avenue' at the avenue's end on the reef, 'steps' at the foot of the steps, before the guardians, " +
                "'court' at the court's outer edge, 'gate' before the gate, 'ward' on a low ward before its shrine. knock: knocks on the gate, as the " +
                "interact key does there (the answer, 'saying', comes after some three seconds).", S.Object(
                    ("go", S.Str("where to put the player", "surface", "tower", "avenue", "steps", "court", "gate", "ward")), ("knock", S.Bool("Knock on the gate."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false, ["why"] = WorldLayout.NagaReport });
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    float yaw = Naga.Yaw + Mathf.Pi;
                    if (go == "surface" || go == "tower")
                    {
                        var q = go == "tower" ? Naga.ToWorld(-6f, NagaHold.Wards[2].Z0 - 4f) : Naga.ToWorld(0f, NagaHold.AvenueEnd - 12f);
                        p.Teleport(new Vector3(q.X, 0f, q.Z), yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = go == "tower" ? 0.35f : 0.05f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    else if (go != "")
                    {
                        var at = go switch
                        {
                            "gate" => Under(0f, 0.4f, 1.4f),
                            "court" => Under(0f, -NagaHold.CourtDeep + 2f),
                            "steps" => Under(0f, NagaHold.StairFoot - 2f),
                            "ward" => Under(NagaPlan.Shrines[0].X, NagaPlan.Shrines[0].Z - NagaPlan.Shrines[0].HalfD - 9f),
                            _ => Under(0f, NagaHold.AvenueEnd - 4f, 2.4f),
                        };
                        await SeaRuinsFeature.DiveTo(c, at, yaw);
                    }
                    if (a.Bool("knock", false)) { Gate.Knock(); await c.Frames(2); }
                    var s = (JsonObject)McpState();
                    s["found"] = true; s["ground"] = NagaHold.Ground; s["yaw_facing_gate"] = Math.Round(Mathf.RadToDeg(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi)), 1);
                    s["position"] = McpCtx.V3(p.GlobalPosition);
                    s["off_coast"] = Math.Round(-WorldLayout.CoastDist(Naga.Rock.X, Naga.Rock.Z), 1);
                    s["towers"] = new JsonArray(Plan.Towers.Select(t => (JsonNode)new JsonObject
                    {
                        ["at"] = McpCtx.V3(ToGlobal(new Vector3(t.X, t.Top, t.Z))), ["radius"] = t.R, ["tall"] = Math.Round(t.Top - t.Foot, 1), ["tiers"] = t.Tiers,
                    }).ToArray());
                    s["wards"] = new JsonArray(NagaHold.Wards.Select(w => (JsonNode)Math.Round(w.Y, 1)).ToArray());
                    s["walls"] = Plan.Walls.Count; s["shrines"] = NagaPlan.Shrines.Length; s["great_tower_top"] = NagaPlan.Great.Top; s["serpent_crown"] = Math.Round(GreatSerpent.Crown, 1);
                    s["cobras"] = Plan.Cobras.Count; s["triangles"] = Triangles; s["moss_triangles"] = MossTriangles; s["built_ms"] = BuiltIn; s["moss_ms"] = GrownIn;
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
