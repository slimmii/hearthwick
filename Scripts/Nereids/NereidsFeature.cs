// Pearlspire, the palace of the nereids, under the sea in its south-east (where, and the island round it:
// World/WorldLayout.Palace.cs; what stands where: Model/PalacePlan.cs; its meshes: PalaceMeshes*.cs, the moss over them
// SeaLife/SeaMoss.cs; its nereids are sculpted, NereidSculpt.cs, NereidCarving.cs). It is built round a great trident of marble and gold that stands out of the sea from the island's top,
// some 128 m to its middle tip, so that it is seen from far along the coast; its sea-glass and the great pearl before its
// crest shine at night. Two queens of marble, sixty metres of them, sit either side of it and pour the sea out of their shells
// (PalaceCascades.cs). One rows in under the sea gate, an arch on the heads of two colossi, and dives: towers with domes
// of glazed tiles and walled wards with temples step down the island under the water, and on the reef 40 m down an avenue of
// marble nereids holding up pearls that shine leads to the steps, where two great nereids blow their conches on bastions, and
// to the court, where the gate of mother-of-pearl stands under a great scallop (a diver gets there and back on one breath, if
// only just). The gate is shut: one may knock (E), three blows go round the halls, shells chime, and a soft voice behind it
// says that they are not open yet. The gate is a node of its own (PalaceGate), so that a later day can open it. The water
// over the grounds is clearer and bluer than elsewhere: what stands in it is seen from afar (Lagoon). Mood is what makes the
// place: shafts of daylight (PalaceShafts.cs), specks drifting in the water (PalaceMotes.cs), shoals going round the towers
// (PalaceShoals.cs), far voices in the water, and mist round the island over it (Haze). None of that in a headless game.
//
// Whoever has been in its court has it in their journal (a place, JournalBook.PalaceId) and on their map. All of it follows
// from the seed, and the knock is heard by the one who knocks, so nothing is sent or saved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Nereids.Model;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Nereids
{
    /// <summary>The shut gate: one knocks, and is answered from behind it.</summary>
    public sealed partial class PalaceGate : Node3D, IInteractable
    {
        public const string Voice = "a soft voice behind the gate";
        /// <summary>How long after the first blow the answer comes (after the chimes).</summary>
        const float AnswerAfter = PalaceSounds.ChimeTo + 0.1f;

        static readonly string[] Answers =
        {
            Loc.N("Welcome to Pearlspire, traveller. Forgive us: our gates are not open yet."),
            Loc.N("The halls are not ready for guests. Come back another tide."),
            Loc.N("We heard you in the lowest hall. Not yet, but we will remember your knock."),
            Loc.N("The queens are not receiving yet. Swim well, and come again."),
            Loc.N("Patience, friend of the sea. These gates open in their own time."),
        };

        Label3D bubble;
        AudioStreamPlayer3D sound;
        float bubbleT, answerIn = -1f;
        int knocks;
        static Task<AudioStreamWav> knock;
        static AudioStreamWav Knocking => SeaSound.Get(ref knock, PalaceSounds.RenderKnock);

        public string Saying => bubbleT > 0f ? bubble.Text : null;
        public int Knocks => knocks;

        public override void _Ready()
        {
            bubble = new Label3D
            {
                Position = new Vector3(0f, 3.1f, PalaceMeshes.DoorZ - 0.9f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40, OutlineSize = 14,
                Modulate = Palette.Hex("#1f4a44"), OutlineModulate = Palette.Hex("#f0fff8"), Visible = false, Width = 720,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Bottom, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            sound = new AudioStreamPlayer3D { Name = "Knock", UnitSize = 14f, MaxDistance = 160f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = new Vector3(0f, 1.5f, PalaceMeshes.DoorZ) };
            AddChild(sound);
        }

        // (a little up, and a little further: a diver floats at the door rather than standing at it)
        public Vector3 InteractPoint => ToGlobal(new Vector3(0f, 1.6f, PalaceMeshes.DoorZ - 0.6f));
        public float InteractRadius => 3f;
        public Vector3 MarkerPoint => ToGlobal(new Vector3(0f, 2f, PalaceMeshes.DoorZ - 0.6f));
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

    [GameFeature("nereids", 349)]
    public sealed partial class NereidsFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>From here on its simpler stand-in is drawn, clustered on a grid of FarCell metres.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 180f : 320f;
        const float FarCell = 0.45f;
        /// <summary>How far outside its grounds the sea mist round it begins.</summary>
        const float HazeReach = 170f;

        GameWorld world;
        MeshInstance3D far;
        /// <summary>What is drawn of stone, which one should bump into (not what grows, drifts or falls there).</summary>
        readonly List<MeshInstance3D> built = new();
        PalaceShafts shafts;
        PalaceCascades cascades;
        PalaceMotes motes;
        PalaceShoals shoals;
        AudioStreamPlayer3D song;
        static Task<AudioStreamWav> singing;
        readonly List<OmniLight3D> lamps = new();
        float pollIn;

        public PalacePlan Plan { get; private set; }
        public NereidPalace Palace => Plan?.Palace;
        public PalaceGate Gate { get; private set; }
        JournalFeature Journal => world.Feature<JournalFeature>();
        /// <summary>Has this player stood in its court?</summary>
        public bool Been => Journal?.Book.Has(JournalFeature.Place, JournalBook.PalaceId) ?? false;

        public void Init(GameWorld w)
        {
            world = w;
            Plan = PalacePlan.Get(w.HF);
            if (Plan == null) return;
            Transform = new Transform3D(new Basis(Vector3.Up, Palace.Yaw), new Vector3(Palace.At.X, 0f, Palace.At.Z));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var parts = new List<Part>();
            void Add(string name, SeaMoss.Growth? growth, Action<MeshBuilder> shape, float up = 0f)
            {
                var b = PalaceMeshes.Masonry();
                shape(b);
                PalaceMeshes.Weather(b, up);
                parts.Add(new Part { Name = name, Stone = b, Moss = growth, Shape = shape });
            }
            static SeaMoss.Growth Soft(float thick, bool walked = false) => new(thick, Walked: walked, Soft: true);
            var plan = Plan;
            var over = Vector3.Up * NereidPalace.Ground;
            Add("House", Soft(0.4f), b => { using (b.PushXf(over)) PalaceMeshes.House(b); });
            Add("Court", null, b => { PalaceMeshes.Court(b); PalaceMeshes.Steps(b); });
            Add("Avenue", Soft(0.5f, true), b => PalaceMeshes.Slabs(b, plan));
            Add("Plinths", Soft(0.4f), b => PalaceMeshes.Plinths(b, plan));
            Add("SeaGate", Soft(0.6f), PalaceMeshes.SeaGate);
            Add("Keep", Soft(0.5f), b => { using (b.PushXf(new Vector3(0f, 0f, PalacePlan.TridentZ))) PalaceMeshes.Keep(b); });
            foreach (int s in new[] { -1, 1 })
            {
                string side = s < 0 ? "Right" : "Left";
                Add("Bastion" + side, Soft(0.4f), b => PalaceMeshes.Bastion(b, plan, s));
                Add("Towers" + side, Soft(0.6f), b => { for (int i = 0; i < plan.Towers.Count; i++) if (plan.Towers[i].X * s > 0f) PalaceMeshes.Tower(b, plan.Towers[i], 100 + i * 40); });
                Add("Walls" + side, Soft(0.8f), b => { for (int i = 0; i < plan.Walls.Count; i++) if ((plan.Walls[i].X0 + plan.Walls[i].X1) * s > 0f || s > 0 && plan.Walls[i].X0 + plan.Walls[i].X1 == 0f) PalaceMeshes.Wall(b, plan.Walls[i], 400 + i); });
                Add("Temples" + side, Soft(0.3f), b => { for (int i = 0; i < PalacePlan.Temples.Length; i++) if (PalacePlan.Temples[i].X * s > 0f) PalaceMeshes.Temple(b, PalacePlan.Temples[i], 500 + i); });
            }
            // (the trident is what one sees of it from afar: drawn whole at any distance, its sea-glass too thin for the stand-in)
            Add("Trident", null, b => { using (b.PushXf(new Vector3(0f, 0f, PalacePlan.TridentZ))) PalaceMeshes.Trident(b); });
            var leaves = PalaceMeshes.Masonry();
            PalaceMeshes.Gate(leaves);
            PalaceMeshes.Weather(leaves, NereidPalace.Ground);
            // (with its mesh from the start: the near ones are its visibility children. The moss is added to it when it has grown)
            far = new MeshInstance3D { Name = "Far", VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f, Mesh = MeshClusters.Make(Afar(parts.Where(p => !Whole(p)).Select(p => p.Stone))) };
            AddChild(far);
            MeshInstance3D Put(Node3D to, string name, Mesh m, bool whole = false)
            {
                var mi = new MeshInstance3D { Name = name, Mesh = m };
                to.AddChild(mi);
                built.Add(mi);
                // (the far one's stand-in: one of the two is always drawn)
                if (!whole) mi.VisibilityParent = mi.GetPathTo(far);
                return mi;
            }
            foreach (var p in parts) Put(this, p.Name, p.Stone.ToMesh(), Whole(p));
            Gate = new PalaceGate { Name = "Gate", Position = Vector3.Up * NereidPalace.Ground };
            AddChild(Gate);
            Put(Gate, "Leaves", leaves.ToMesh());
            w.Interactables.Add(Gate);
            PalaceGate.Prepare();
            Lamps();
            Shapes(parts);
            Carve();
            if (DisplayServer.GetName() != "headless")
            {
                AddChild(shafts = new PalaceShafts());
                AddChild(cascades = new PalaceCascades());
                AddChild(motes = new PalaceMotes());
                AddChild(shoals = new PalaceShoals { Name = "Shoals" });
                // (heard in the water over all of the grounds, the clearer the nearer the gate)
                AddChild(song = new AudioStreamPlayer3D { Name = "Song", UnitSize = 30f, MaxDistance = SongTo, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = new Vector3(0f, NereidPalace.Ground + 8f, 0f), VolumeDb = -80f });
            }
            Triangles = parts.Sum(p => p.Stone.TriangleCount);
            foreach (var p in parts) PartTriangles[p.Name] = p.Stone.TriangleCount;
            BuiltIn = (int)watch.ElapsedMilliseconds;
            if (DisplayServer.GetName() != "headless") GrowMoss(parts);
        }

        /// <summary>A part of the palace: its stone, what grows on it (null: nothing), the moss once it has grown.</summary>
        sealed class Part
        {
            public string Name;
            public MeshBuilder Stone, Green;
            public Action<MeshBuilder> Shape;
            public SeaMoss.Growth? Moss;
        }

        /// <summary>Drawn whole at any distance, not in the far stand-in.</summary>
        static bool Whole(Part p) => p.Name == "Trident";

        /// <summary>How many triangles its stone and its moss have, how long building it took and growing the moss (ms).</summary>
        public int Triangles { get; private set; }
        readonly Dictionary<string, int> PartTriangles = new();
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
                for (int i = 0; i < parts.Count; i++)
                    if (parts[i].Moss is SeaMoss.Growth how) parts[i].Green = SeaMoss.Grow(parts[i].Stone, stone, glow, 900 + i * 13, how, plain, Under);
                var afar = Afar(parts.Where(p => !Whole(p)).SelectMany(p => p.Green == null ? new[] { p.Stone } : new[] { p.Stone, p.Green }));
                GrownIn = (int)watch.ElapsedMilliseconds;
                return (parts, afar);
            });
        }

        void Grown()
        {
            if (growing is { IsCompleted: true })
            {
                if (growing.IsFaulted) GD.PushError("Pearlspire's moss did not grow: " + growing.Exception);
                else
                {
                    far.Mesh = MeshClusters.Make(growing.Result.Afar);
                    foreach (var p in growing.Result.Parts) if (p.Green != null) { grown.Enqueue(p); MossTriangles += p.Green.TriangleCount; }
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

        // ---------------------------------------------------------------- the carved nereids

        /// <summary>A figure ready to be put up: her marble, painted for where she stands, what she holds, what one bumps into.</summary>
        sealed record Carved(PalaceFigure Figure, NereidCarving Marble, Color[] Paint, MeshBuilder Held, Vector3[] Solid);

        readonly System.Collections.Concurrent.ConcurrentQueue<Carved> carved = new();
        StaticBody3D stone;
        int toCarve;

        /// <summary>Have all its nereids been put up?</summary>
        public bool Peopled => toCarve == 0;
        public int CarvedIn { get; private set; }

        /// <summary>The nereids are sculpted off the main thread while the rest of the world is made, one pose after the other (each on
        /// every core), and put up one a frame.</summary>
        void Carve()
        {
            var figures = PalaceMeshes.Figures(Plan);
            toCarve = figures.Count;
            _ = Mat.Toon; _ = Mat.NightGlow;
            Task.Run(() =>
            {
                foreach (var f in figures)
                    try
                    {
                        var m = NereidCarving.Get(f.Pose, f.Seed, f.Queen, 1f);
                        CarvedIn += m.Took;
                        var at = f.At[0];
                        var normals = at.Basis.Inverse().Transposed();
                        var paint = new Color[m.P.Length];
                        Parallel.For(0, paint.Length, i => { var p = at * m.P[i]; paint[i] = PalaceMeshes.Weathered(p, (normals * m.N[i]).Normalized(), m.C[i], p.Y, coated: true); });
                        var held = PalaceMeshes.Masonry();
                        held.Bevel = 0f; held.Coarse = 1; held.Grain /= f.Size;
                        PalaceMeshes.Held(held, m.Figure, f.Seed);
                        var solid = new List<Vector3>();
                        foreach (var a in f.At) { solid.AddRange(m.Faces(a)); foreach (var q in held.Faces()) solid.Add(a * q); }
                        held.Recolour((p, n, c) => { var q = at * p; return PalaceMeshes.Weathered(q, (normals * n).Normalized(), c, q.Y); }, Mat.NightGlow);
                        carved.Enqueue(new(f, m, paint, held.Prepare(), solid.ToArray()));
                    }
                    catch (Exception e) { GD.PushError("Pearlspire's " + f.Name + " were not carved: " + e); }
            });
        }

        void PutUp()
        {
            if (!carved.TryDequeue(out var c)) return;
            toCarve--;
            var f = c.Figure;
            stone.AddChild(new CollisionShape3D { Name = f.Name, Shape = new ConcavePolygonShape3D { Data = c.Solid, BackfaceCollision = true } });
            if (DisplayServer.GetName() == "headless") return;
            int skip = !GraphicsFeature.Started.PlainShapes ? 0 : f.Size < 10f ? 2 : 1;
            Mesh marble = c.Marble.ToMesh(f.Size, c.Paint, skip), held = c.Held.ToMesh();
            for (int i = 0; i < f.At.Length; i++)
                foreach (var (name, mesh) in new[] { (f.Name + i, marble), (f.Name + i + "Held", held) })
                {
                    var mi = new MeshInstance3D { Name = name, Mesh = mesh, Transform = f.At[i] };
                    if (f.Sight > 0f) { mi.VisibilityRangeEnd = f.Sight; mi.VisibilityRangeEndMargin = f.Sight * 0.05f; }
                    AddChild(mi);
                    built.Add(mi);
                }
            int n = c.Marble.Triangles(skip) + c.Held.TriangleCount;
            PartTriangles[f.Name] = n;
            Triangles += n * f.At.Length;
        }

        /// <summary>The light by the pearls: the lamps on the court and at the steps, the statues', the gate's and the sea gate's,
        /// the guardians and the queens lit from their feet, and the great pearl before the trident's crest on either side, a
        /// beacon at night.</summary>
        void Lamps()
        {
            foreach (var (at, size) in PalaceMeshes.Lamps) Lamp(at + Vector3.Up * (0.3f * size), 7f + 4f * size, 1.3f, "#fff1d6");
            // (one light between a pair of statues, at their pearls)
            for (int i = 0; i + 1 < Plan.Statues.Count; i += 2)
            {
                var p = PalaceMeshes.PearlOf(Plan.Statues[i]);
                Lamp(new Vector3(0f, p.Y, p.Z), 12f, 1.3f, "#fff4e0");
            }
            foreach (int s in new[] { -1, 1 })
            {
                Lamp(new Vector3(s * (PalacePlan.GuardX - 5.5f), PalacePlan.GuardY + 3f, PalacePlan.GuardZ - 6.5f), 24f, 2.6f, "#cdf4ef");
                // (the queens and the sea gate's bearers from below, and by the pearl she holds)
                Lamp(new Vector3(s * (PalacePlan.QueenX + 3f), 14f, PalacePlan.QueenZ - 34f), 62f, 3.2f, "#dcefff", 700f);
                Lamp(new Vector3(s * PalacePlan.ColX, 0f, PalacePlan.ColZ) + new Vector3(0f, PalacePlan.ColHips + PalaceMeshes.PearlInHands.Y * PalacePlan.ColSize + 1f, PalaceMeshes.PearlInHands.Z * PalacePlan.ColSize - 3f), 34f, 3f, "#fff1d6", 500f);
            }
            Lamp(new Vector3(0f, NereidPalace.Ground + PalaceMeshes.BodyH - 1f, -3.2f), 16f, 2.4f, "#ffe9c4");
            Lamp(PalaceMeshes.SeaGatePearl + new Vector3(0f, 0f, -1.5f), 18f, 2f, "#e9fff8", 400f);
            foreach (float face in new[] { -1f, 1f })
                Lamp(new Vector3(0f, PalacePlan.PearlY, PalacePlan.TridentZ + face * (PalacePlan.PearlOut + 4f)), 40f, 3.2f, "#fff4e6", 900f);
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

        /// <summary>What one walks on and bumps into: the paving, the slope of the steps, what is behind the gate and in the walls
        /// as boxes, everything (the gate too) by its faces. `check` of the MCP tool `nereids` compares it with what is drawn: run
        /// it after changing a mesh.</summary>
        void Shapes(List<Part> parts)
        {
            var shapes = new StaticShapes(GetWorld3D());
            var xf = Transform;
            const float g = NereidPalace.Ground, pave = PalaceMeshes.Paving, hw = PalaceMeshes.HalfW, bodyH = PalaceMeshes.BodyH;
            void Box(float x0, float x1, float y0, float y1, float z0, float z1) =>
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f)), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            // the court (over its ground) and in under the arch, the landing at the steps' head
            Box(-NereidPalace.CourtHalf - 0.9f, NereidPalace.CourtHalf + 0.9f, g + pave - 1f, g + pave, -NereidPalace.CourtDeep - 0.7f, 0.1f);
            Box(-PalaceMeshes.R0, PalaceMeshes.R0, g + pave - 1f, g + pave, 0f, PalaceMeshes.DoorZ + 0.2f);
            Box(-NereidPalace.StairHalf, NereidPalace.StairHalf, g + pave - 1f, g + pave, -NereidPalace.CourtDeep - 1.5f, -NereidPalace.CourtDeep);
            // the steps: a slope over their treads' noses (a little over the rock's)
            var top = new Vector3(0f, g + 0.18f, -NereidPalace.CourtDeep - 1.5f);
            var foot = new Vector3(0f, -NereidPalace.ApronDepth + 0.18f, NereidPalace.StairFoot);
            var up = (top - foot).Normalized();
            var basis = new Basis(Vector3.Right, up.Cross(Vector3.Right), up);
            shapes.Box(xf * new Transform3D(basis, (top + foot) * 0.5f - basis.Y * 0.5f), new Vector3(2f * NereidPalace.StairHalf, 1f, (top - foot).Length()));
            // the gate, shut, and what is behind it; the gatehouse either side of the arch
            Box(-PalaceMeshes.R0, PalaceMeshes.R0, g - 1f, g + bodyH, PalaceMeshes.DoorZ, PalaceMeshes.DoorZ + 4f);
            foreach (int s in new[] { -1, 1 }) Box(Mathf.Min(s * PalaceMeshes.R0, s * hw), Mathf.Max(s * PalaceMeshes.R0, s * hw), g - 2f, g + bodyH, 0.2f, 9.8f);
            var body = stone = new StaticBody3D { Name = "Stone", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            void Faces(Vector3[] faces) => body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = faces, BackfaceCollision = true } });
            // (the same on every graphics level: built anew where the shapes one sees are plainer)
            Vector3[] Built(Action<MeshBuilder> shape) { var b = new MeshBuilder { Coarse = 1, Bevel = MeshBuilder.Edge }; shape(b); return b.Faces(); }
            foreach (var p in parts)
                // (the flagstones lie on the reef, as good as level with it)
                if (p.Name != "Avenue") Faces(p.Stone.Coarse == 1 && p.Stone.Bevel == MeshBuilder.Edge ? p.Stone.Faces() : Built(p.Shape));
            Faces(Built(b => { using (b.PushXf(Vector3.Up * g)) PalaceMeshes.Gate(b); }));
            AddChild(body);
        }

        public void NewGame() => Gate?.Hush();
        public void Load(JsonNode data) => Gate?.Hush();

        public void Tick(double delta)
        {
            if (Plan == null || world.Player == null) return;
            Gate.Step((float)delta);
            Grown();
            PutUp();
            float night = world.Time.Night;
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            float away = Palace.Outside(eye.X, eye.Z);
            world.Time.Lagoon = Mathf.Clamp(-away / 40f, 0f, 1f);
            world.Time.Haze = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(1f - away / HazeReach, 0f, 1f));
            bool dark = night > 0.15f || world.Time.Submerged > 0f;
            var sun = world.Time.SunDir;
            if (shafts != null) Mood((float)delta, eye, away, sun);
            foreach (var l in lamps) l.Visible = dark && away < l.DistanceFadeBegin + l.DistanceFadeLength;
            if ((pollIn -= (float)delta) > 0f) return;
            pollIn = 0.5f;
            if (world.Mode != GameMode.Play || SharedWorld.LocalAbsent || Been) return;
            var p = world.Player.GlobalPosition;
            var (lx, lz) = Palace.Local(p.X, p.Z);
            // (on the paving, or swimming over it)
            if (Mathf.Abs(lx) > NereidPalace.CourtHalf + 2f || lz < -NereidPalace.CourtDeep - 3f || lz > 3f || p.Y < NereidPalace.Ground - 2f || p.Y > NereidPalace.Ground + 9f) return;
            if (Journal?.Note(JournalFeature.Place, JournalBook.PalaceId, NereidPalace.Name, NereidPalace.Name).New == true)
                world.Toast(Loc.F("{0}, the palace of the nereids. Its gates are not open yet.", NereidPalace.Name));
        }

        /// <summary>How far from the gate its song is heard.</summary>
        const float SongTo = 190f;
        float singingAt;

        /// <summary>What makes the place: the shafts of light, the cascades, what drifts and swims in the water, the song in it.</summary>
        void Mood(float dt, Vector3 eye, float away, Vector3 sun)
        {
            float under = world.Time.Submerged;
            var here = ToLocal(eye);
            shafts.Step(Transform.Basis.Inverse() * sun, away < 60f ? under * Mathf.Clamp(sun.Y * 2.2f, 0f, 1f) : 0f, world.Time.Murk);
            cascades.Step(here, under);
            motes.Step(under * world.Time.Lagoon * 0.8f, world.Time.WaterColor);
            shoals.Step(here, under > 0f, world.Feature<SeaCreaturesFeature>()?.Clock ?? 0.0);
            // (it comes up slowly once one is under, and is gone soon after)
            singingAt = Mathf.MoveToward(singingAt, under > 0.5f && here.DistanceTo(song.Position) < SongTo ? 1f : 0f, dt * (under > 0.5f ? 0.3f : 1.5f));
            if (singingAt <= 0f) { if (song.Playing) song.Stop(); return; }
            if (song.Stream == null)
            {
                if (SeaSound.Get(ref singing, PalaceSounds.RenderSong) is not { } wav) { singingAt = 0.01f; return; }
                song.Stream = SeaSound.Looped(wav);
            }
            song.VolumeDb = -9f + Mathf.LinearToDb(singingAt);
            if (!song.Playing) song.Play();
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Plan != null && Been) yield return new MapMark(GlobalPosition, NereidPalace.Name, "nereids", MapSign.Palace);
        }

        // ---------------------------------------------------------------- MCP

        /// <summary>A place of the palace's frame `up` over the ground there (on the paving, the steps, the reef), kept under
        /// the surface, where a diver floats.</summary>
        public Vector3 Under(float x, float z, float up = 1.6f)
        {
            var q = Palace.ToWorld(x, z);
            float floor = world.HF.Height(q.X, q.Z);
            return new Vector3(q.X, Mathf.Min(floor + up, -2.5f), q.Z);
        }

        /// <summary>The sea's surface over the gate.</summary>
        public Vector3 OverGate { get { var q = Palace.ToWorld(0f, -2.4f); return new Vector3(q.X, 0f, q.Z); } }

        public string StateKey => "nereids";
        public JsonNode McpState() => Plan == null ? null : new JsonObject
        {
            ["name"] = NereidPalace.Name, ["at"] = new JsonArray(Math.Round(Palace.At.X, 1), Math.Round(Palace.At.Z, 1)), ["rock"] = new JsonArray(Math.Round(Palace.Rock.X, 1), Math.Round(Palace.Rock.Z, 1)),
            ["distance"] = Math.Round(world.Player.GlobalPosition.DistanceTo(GlobalPosition), 1), ["been"] = Been, ["gate"] = "shut", ["knocks"] = Gate.Knocks, ["saying"] = Gate.Saying,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("nereids", "Pearlspire, the nereids' palace under the sea in its south-east (for tests): where it is, whether the player has found it, its " +
                "towers, walls and temples, the great trident. go: 'surface' floats the player at the surface off the end of the drowned avenue, facing the " +
                "island and the sea gate over the avenue; 'tower' at the surface before the island, the keep and the trident, facing them; the others dive them " +
                "in (breath full), facing into the rock: 'avenue' at the avenue's end on the reef, 'steps' at the foot of the steps, before the guardians, " +
                "'court' at the court's outer edge, 'gate' before the gate, 'ward' on a low ward before its temple. knock: knocks on the gate, as the " +
                "interact key does there (the answer, 'saying', comes after some three seconds).", S.Object(
                    ("go", S.Str("where to put the player", "surface", "tower", "avenue", "steps", "court", "gate", "ward")), ("knock", S.Bool("Knock on the gate.")),
                    ("check", S.Int("Compares what is drawn with what one bumps into (WallsCheck), with rays from this many places (8000 is a good look): holes and invisible walls, their places in the palace's own frame."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false, ["why"] = WorldLayout.PalaceReport });
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    float yaw = Palace.Yaw + Mathf.Pi;
                    if (go == "surface" || go == "tower")
                    {
                        var q = go == "tower" ? Palace.ToWorld(-6f, NereidPalace.Wards[2].Z0 - 4f) : Palace.ToWorld(0f, NereidPalace.AvenueEnd - 12f);
                        p.Teleport(new Vector3(q.X, 0f, q.Z), yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = go == "tower" ? 0.35f : 0.05f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    else if (go != "")
                    {
                        var at = go switch
                        {
                            "gate" => Under(0f, 0.4f, 1.4f),
                            "court" => Under(0f, -NereidPalace.CourtDeep + 2f),
                            "steps" => Under(0f, NereidPalace.StairFoot - 2f),
                            "ward" => Under(PalacePlan.Temples[0].X, PalacePlan.Temples[0].Z - PalacePlan.Temples[0].HalfD - 9f),
                            _ => Under(0f, NereidPalace.AvenueEnd - 4f, 2.4f),
                        };
                        await SeaRuinsFeature.DiveTo(c, at, yaw);
                    }
                    if (a.Bool("knock", false)) { Gate.Knock(); await c.Frames(2); }
                    var s = (JsonObject)McpState();
                    s["found"] = true; s["ground"] = NereidPalace.Ground; s["yaw_facing_gate"] = Math.Round(Mathf.RadToDeg(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi)), 1);
                    s["position"] = McpCtx.V3(p.GlobalPosition);
                    s["off_coast"] = Math.Round(-WorldLayout.CoastDist(Palace.Rock.X, Palace.Rock.Z), 1);
                    s["towers"] = new JsonArray(Plan.Towers.Select(t => (JsonNode)new JsonObject
                    {
                        ["at"] = McpCtx.V3(ToGlobal(new Vector3(t.X, t.Top, t.Z))), ["radius"] = t.R, ["tall"] = Math.Round(t.Top - t.Foot, 1), ["tiers"] = t.Tiers,
                    }).ToArray());
                    s["wards"] = new JsonArray(NereidPalace.Wards.Select(w => (JsonNode)Math.Round(w.Y, 1)).ToArray());
                    s["walls"] = Plan.Walls.Count; s["temples"] = PalacePlan.Temples.Length; s["keep_top"] = PalacePlan.KeepTop; s["trident_tip"] = PalacePlan.Tip;
                    s["sea_gate_crown"] = Math.Round(PalacePlan.Arch.Max(q => q.Y), 1); s["peopled"] = Peopled; s["carved_ms"] = CarvedIn; s["statues"] = Plan.Statues.Count; s["triangles"] = Triangles; s["part_triangles"] = new JsonObject(PartTriangles.Select(kv => KeyValuePair.Create(kv.Key, (JsonNode)kv.Value))); s["moss_triangles"] = MossTriangles; s["built_ms"] = BuiltIn; s["moss_ms"] = GrownIn;
                    // (not before all the statues stand: they are put up one a frame once they are carved)
                    if (a.Int("check", 0) > 0) for (int i = 0; i < 3600 && !Peopled; i++) await c.Frames(1);
                    if (a.Int("check", 0) is > 0 and int rays) s["check"] = await WallsCheck.Run(c, this, built, rays);
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
