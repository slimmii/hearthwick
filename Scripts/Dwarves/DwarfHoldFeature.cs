// Emberhold, the castle of the dwarves in the mountains in the north-west corner of the world (where, and the rock round it:
// World/WorldLayout.Hold.cs; what stands where: Model/HoldPlan.cs; its meshes: HoldMeshes*.cs, the snow on them HoldSnow.cs).
// It is a king of stone, as high as the crags, enthroned against the mountain: the citadel is his crown, with a beacon that
// is seen from far off after dark, the fortress his throne. Molten metal runs out of the forges in its arms into the gorge
// before it, a causeway leads over that between stone wardens to the court, and the gate stands between his boots, under
// his beard. It is shut: one may knock (E), three blows go round the halls behind it, and somebody in there says that they
// are not open yet. The gate is a node of its own (Gate), so that a later day can open it.
//
// Whoever has stood in its court has it in their journal (a place, JournalBook.HoldId) and on their map. All of it follows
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
using Hearthwick.Dwarves.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Dwarves
{
    /// <summary>The shut gate: one knocks, and is answered from behind it.</summary>
    public sealed partial class HoldGate : Node3D, IInteractable
    {
        public const string Voice = "a voice behind the gate";
        /// <summary>How long after the first blow the answer comes.</summary>
        const float AnswerAfter = 2.6f;

        static readonly string[] Answers =
        {
            Loc.N("We're not open yet! Come back another day."),
            Loc.N("Still not open. The hinges want another hundred years of oil. Well, weeks."),
            Loc.N("We heard you. The whole mountain heard you. Not yet!"),
            Loc.N("When these gates open there will be horns. Big ones. You won't miss it."),
            Loc.N("Yes, there is a key. No, you can't have it."),
        };

        Label3D bubble;
        AudioStreamPlayer3D sound;
        float bubbleT, answerIn = -1f;
        int knocks;
        static Task<AudioStreamWav> knock;
        static AudioStreamWav Knocking => SeaSound.Get(ref knock, HoldSounds.RenderKnock);

        public string Saying => bubbleT > 0f ? bubble.Text : null;
        public int Knocks => knocks;

        public override void _Ready()
        {
            bubble = new Label3D
            {
                Position = new Vector3(0f, 3.1f, HoldMeshes.DoorZ - 0.9f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40, OutlineSize = 14,
                Modulate = Palette.Hex("#4a2f20"), OutlineModulate = Palette.Hex("#fff8ea"), Visible = false, Width = 720,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Bottom, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            sound = new AudioStreamPlayer3D { Name = "Knock", UnitSize = 14f, MaxDistance = 160f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = new Vector3(0f, 1.5f, HoldMeshes.DoorZ) };
            AddChild(sound);
        }

        public Vector3 InteractPoint => ToGlobal(new Vector3(0f, 1f, HoldMeshes.DoorZ - 0.6f));
        public float InteractRadius => 2.6f;
        public Vector3 MarkerPoint => ToGlobal(new Vector3(0f, 2f, HoldMeshes.DoorZ - 0.6f));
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

    [GameFeature("hold", 348)]
    public sealed partial class DwarfHoldFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>From here on its simpler stand-in is drawn, clustered on a grid of FarCell metres; the way up and its posts
        /// are drawn this far.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 200f : 340f;
        const float FarCell = 0.5f, WaySight = 260f;

        GameWorld world;
        MeshInstance3D far;
        readonly List<(OmniLight3D Light, float Energy, float Day)> lamps = new();
        float pollIn;

        public HoldPlan Plan { get; private set; }
        public DwarfHold Hold => Plan?.Hold;
        public HoldGate Gate { get; private set; }
        JournalFeature Journal => world.Feature<JournalFeature>();
        /// <summary>Has this player stood in its court?</summary>
        public bool Been => Journal?.Book.Has(JournalFeature.Place, JournalBook.HoldId) ?? false;

        public void Init(GameWorld w)
        {
            world = w;
            Plan = HoldPlan.Get(w.HF);
            if (Plan == null) return;
            Transform = new Transform3D(new Basis(Vector3.Up, Hold.Yaw), new Vector3(Hold.At.X, Hold.Ground, Hold.At.Z));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var plan = Plan;
            var parts = new List<Part>();
            // (walked: no snow to lie on it, it is kept swept)
            void Add(string name, Action<MeshBuilder> shape, bool walked = false, bool high = false)
            {
                var b = HoldMeshes.Stone(high);
                shape(b);
                if (!walked) HoldSnow.Weather(b, Mat.NightGlow, Mat.Emissive);
                parts.Add(new Part { Name = name, Stone = b, Swept = walked });
            }
            Add("Gatehouse", HoldMeshes.GateArch);
            Add("Legs", HoldMeshes.KingLegs);
            Add("Body", HoldMeshes.KingBody, high: true);
            Add("Arms", b => { HoldMeshes.KingArms(b); HoldMeshes.EmberBowl(b); HoldMeshes.KingHammer(b); }, high: true);
            Add("Head", b => { HoldMeshes.KingHead(b); HoldMeshes.KingBeard(b); }, high: true);
            Add("Crown", HoldMeshes.KingCrown, high: true);
            Add("Throne", HoldMeshes.ThroneBack, high: true);
            Add("Court", HoldMeshes.Court, true);
            Add("Causeway", b => HoldMeshes.Causeway(b, plan), true);
            Add("Wardens", b => HoldMeshes.Wardens(b, plan));
            foreach (int s in new[] { -1, 1 })
            {
                string side = s < 0 ? "Right" : "Left";
                Add("Arm" + side, b => HoldMeshes.ThroneArm(b, plan, s), high: true);
                Add("Wing" + side, b => HoldMeshes.Wing(b, plan, s), high: true);
            }
            var leaves = HoldMeshes.Stone();
            HoldMeshes.Gate(leaves);
            // (with its mesh from the start: the near ones are its visibility children. The snow is added to it when it has
            // been laid)
            far = new MeshInstance3D { Name = "Far", VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f, Mesh = MeshClusters.Make(Afar(parts.Select(p => p.Stone).Append(leaves))) };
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
            AddChild(new MeshInstance3D { Name = "Way", Mesh = HoldMeshes.Make(b => HoldMeshes.Way(b, plan)), VisibilityRangeEnd = WaySight });
            Gate = new HoldGate { Name = "Gate" };
            AddChild(Gate);
            Put(Gate, "Leaves", leaves.ToMesh());
            w.Interactables.Add(Gate);
            HoldGate.Prepare();
            Fires();
            Shapes();
            Triangles = parts.Sum(p => p.Stone.TriangleCount);
            BuiltIn = (int)watch.ElapsedMilliseconds;
            if (DisplayServer.GetName() != "headless") LaySnow(parts, leaves);
        }

        /// <summary>A part of the castle: its stone, the snow on it once it has been laid.</summary>
        sealed class Part
        {
            public string Name;
            public MeshBuilder Stone, Snow;
            public bool Swept;
        }

        /// <summary>How many triangles its stone and its snow have, how long building it took and laying the snow (ms).</summary>
        public int Triangles { get; private set; }
        public int SnowTriangles { get; private set; }
        public int BuiltIn { get; private set; }
        public int SnowedIn { get; private set; }

        /// <summary>The simpler version for seeing it from afar.</summary>
        static List<MeshClusters.Surface> Afar(IEnumerable<MeshBuilder> parts) =>
            MeshClusters.Join(parts.SelectMany(p => p.Surfaces())).Select(s => MeshClusters.Cluster(s, FarCell)).ToList();

        Task<(List<Part> Parts, List<MeshClusters.Surface> Afar)> snowing;
        readonly Queue<Part> snowed = new();

        /// <summary>The snow is laid off the main thread (it goes over every edge of the stone), and is put in a part a frame.</summary>
        void LaySnow(List<Part> parts, MeshBuilder leaves)
        {
            Material stone = Mat.Toon;
            Material[] glows = { Mat.NightGlow, Mat.Emissive };
            var xf = Transform;
            var hf = world.HF;
            bool plain = GraphicsFeature.Started.PlainShapes;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            snowing = Task.Run(() =>
            {
                bool Under(Vector3 p) { var q = xf * p; return q.Y < hf.Height(q.X, q.Z) - 0.1f; }
                var sky = new HoldSnow.Sky(parts.Select(p => p.Stone));
                for (int i = 0; i < parts.Count; i++) if (!parts[i].Swept) parts[i].Snow = HoldSnow.Lay(parts[i].Stone, stone, glows, sky, 1200 + i * 13, plain, Under);
                var afar = Afar(parts.SelectMany(p => p.Snow == null ? new[] { p.Stone } : new[] { p.Stone, p.Snow }).Append(leaves));
                SnowedIn = (int)watch.ElapsedMilliseconds;
                return (parts, afar);
            });
        }

        void Snowed()
        {
            if (snowing is { IsCompleted: true })
            {
                if (snowing.IsFaulted) GD.PushError("No snow on Emberhold: " + snowing.Exception);
                else
                {
                    far.Mesh = MeshClusters.Make(snowing.Result.Afar);
                    foreach (var p in snowing.Result.Parts) if (p.Snow is { IsEmpty: false }) { snowed.Enqueue(p); SnowTriangles += p.Snow.TriangleCount; }
                }
                snowing = null;
            }
            if (snowed.Count == 0) return;
            var part = snowed.Dequeue();
            var mi = new MeshInstance3D { Name = part.Name + "Snow", Mesh = part.Snow.ToMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(mi);
            mi.VisibilityParent = mi.GetPathTo(far);
        }

        /// <summary>The fires (the campfire's flames) in the court's bowls, in his left hand and on his crown, the metal out of the
        /// forges, and the light by them all.</summary>
        void Fires()
        {
            ShaderMaterial Burning(float speed)
            {
                var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/flame.gdshader") };
                m.SetShaderParameter(Names.Of("speed"), speed);
                return m;
            }
            void Fire(Vector3 at, float scale, Material mat, float sight) =>
                AddChild(new MeshInstance3D { Name = "Fire", Mesh = CampfireMeshes.Flames, MaterialOverride = mat, Position = at, Scale = Vector3.One * scale, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = sight });
            var quick = Burning(0.7f);
            var slow = Burning(0.42f);
            foreach (var (at, size) in HoldMeshes.Bowls)
            {
                var p = at + Vector3.Up * (HoldMeshes.FireUp * size);
                Fire(p, size * 2.1f, quick, 900f);
                Lamp(p + new Vector3(0f, size * 0.8f, -0.6f), 26f, 2.6f);
            }
            Fire(HoldMeshes.EmberFire, 11.5f, slow, 0f);
            Lamp(HoldMeshes.EmberFire + new Vector3(0f, 7f, -1f), 48f, 5f, sight: 500f);
            Fire(HoldMeshes.Beacon, 14f, slow, 0f);
            Lamp(HoldMeshes.Beacon + new Vector3(0f, 7f, -6f), 60f, 5f, sight: 700f);
            // (his face from below, by the light of the bowls and the forges)
            Lamp(new Vector3(0f, 41f, -36f), 52f, 2.6f, sight: 500f);
            Lamp(new Vector3(0f, 13f, -5f), 15f, 1.6f);
            var molten = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/molten.gdshader") };
            foreach (int s in new[] { -1, 1 })
            {
                int i = s < 0 ? 0 : 1;
                if (Plan.Pours(i)) AddChild(new MeshInstance3D { Name = "Molten", Mesh = HoldMeshes.Molten(Plan, s), MaterialOverride = molten, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                Lamp(HoldMeshes.Mouth(s, Plan.ArmFoot[i]) + new Vector3(0f, 0f, -4.5f), 23f, 3.6f, "#ffa040", 260f, day: 0.3f);
                if (Plan.Pours(i)) Lamp(new Vector3(s * HoldPlan.BasinX, Plan.BasinY[i] + 4.5f, HoldPlan.BasinZ - 1f), 27f, 4.2f, "#ff983a", 260f, day: 0.25f);
            }
            foreach (var p in HoldMeshes.PillarLights) Lamp(p, 22f, 2.4f, sight: 300f);
            // (one lamp between a pair of posts)
            for (int i = 0; i + 1 < Plan.Posts.Count; i += 2)
                Lamp(new Vector3(0f, (Plan.Posts[i].Y + Plan.Posts[i + 1].Y) * 0.5f + HoldMeshes.LampY + 0.4f, Plan.Posts[i].Z), 11f, 1.2f);
        }

        /// <summary>day: how much of its light there is by day.</summary>
        void Lamp(Vector3 at, float range, float energy, string hex = "#ffb066", float sight = 130f, float day = 0f)
        {
            var l = new OmniLight3D
            {
                Position = at, LightColor = Palette.Hex(hex), LightEnergy = energy, OmniRange = range, Visible = false, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = sight, DistanceFadeLength = 40f,
            };
            AddChild(l);
            lamps.Add((l, energy, day));
        }

        /// <summary>What one walks on and bumps into: the paving, what is behind the gate and the lantern posts as boxes and
        /// cylinders, everything else by its faces (HoldMeshes.Solid). `check` of the MCP tool `hold` compares it with what
        /// is drawn: run it after changing a mesh.</summary>
        void Shapes()
        {
            var shapes = new StaticShapes(GetWorld3D());
            var xf = Transform;
            void Box(float x0, float x1, float y0, float y1, float z0, float z1) =>
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f)), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            void Post(float x, float y, float z, float r, float h) { var p = xf * new Vector3(x, y, z); shapes.Cylinder(p.X, p.Y, p.Z, r, h); }
            const float pave = HoldMeshes.Paving, half = DwarfHold.CourtHalf;
            Box(-half - 0.6f, half + 0.6f, pave - 1f, pave, -DwarfHold.CourtDeep - 2.6f, 0.1f);
            Box(-HoldMeshes.ArchHalf, HoldMeshes.ArchHalf, pave - 1f, pave, 0f, HoldMeshes.DoorZ + 0.2f);
            // (the gate, shut: the leaves by their faces below, and nothing behind them)
            Box(-HoldMeshes.ArchHalf, HoldMeshes.ArchHalf, -1f, HoldMeshes.ArchTop, HoldMeshes.DoorZ, HoldMeshes.DoorZ + 3f);
            foreach (var p in Plan.Posts) Post(p.X, p.Y - 0.3f, p.Z, 0.5f, HoldMeshes.PostH + 0.3f);
            // (nobody sinks into the metal)
            for (int i = 0; i < 2; i++) if (Plan.Pours(i)) Post(i == 0 ? -HoldPlan.BasinX : HoldPlan.BasinX, Plan.BasinY[i] - 4f, HoldPlan.BasinZ, HoldPlan.BasinR + 0.3f, 4f + HoldMeshes.MetalUp);
            var body = new StaticBody3D { Name = "Stone", CollisionLayer = Terrain.LayerWorld, CollisionMask = 0 };
            void Faces(Action<MeshBuilder> shape) => body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = HoldMeshes.Solid(shape), BackfaceCollision = true } });
            Faces(b => { HoldMeshes.GateArch(b); HoldMeshes.Gate(b); });
            Faces(HoldMeshes.KingLegs);
            Faces(b => { HoldMeshes.KingBody(b); HoldMeshes.KingArms(b); HoldMeshes.EmberBowl(b); HoldMeshes.KingHammer(b); });
            Faces(b => { HoldMeshes.KingHead(b); HoldMeshes.KingBeard(b); HoldMeshes.KingCrown(b); });
            Faces(HoldMeshes.ThroneBack);
            Faces(b => { HoldMeshes.CourtEdge(b); HoldMeshes.Causeway(b, Plan); HoldMeshes.Wardens(b, Plan); });
            foreach (int s in new[] { -1, 1 }) Faces(b => { HoldMeshes.ThroneArm(b, Plan, s); HoldMeshes.Wing(b, Plan, s); });
            AddChild(body);
        }

        public void NewGame() => Gate?.Hush();
        public void Load(JsonNode data) => Gate?.Hush();

        public void Tick(double delta)
        {
            if (Plan == null || world.Player == null) return;
            Gate.Step((float)delta);
            Snowed();
            float night = world.Time.Night;
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            float away = eye.DistanceTo(GlobalPosition) - 60f;
            foreach (var (l, energy, day) in lamps)
            {
                l.Visible = (day > 0f || night > 0.15f) && away < l.DistanceFadeBegin + l.DistanceFadeLength;
                if (l.Visible && day > 0f) l.LightEnergy = energy * Mathf.Lerp(day, 1f, night);
            }
            if ((pollIn -= (float)delta) > 0f) return;
            pollIn = 0.5f;
            if (world.Mode != GameMode.Play || SharedWorld.LocalAbsent || Been) return;
            var p = world.Player.GlobalPosition;
            var (lx, lz) = Hold.Local(p.X, p.Z);
            if (Mathf.Abs(lx) > DwarfHold.CourtHalf + 2f || lz < -DwarfHold.CourtDeep - 3f || lz > 6f || Mathf.Abs(p.Y - Hold.Ground) > 8f) return;
            if (Journal?.Note(JournalFeature.Place, JournalBook.HoldId, DwarfHold.Name, DwarfHold.Name).New == true)
                world.Toast(Loc.F("{0}, the castle of the dwarves. The gates are not open yet.", DwarfHold.Name));
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Plan != null && Been) yield return new MapMark(GlobalPosition, DwarfHold.Name, "hold", MapSign.Hold);
        }

        // ---------------------------------------------------------------- MCP

        /// <summary>A place of the hold's frame on the ground there (or on the paving), and the yaw that faces the gate.</summary>
        public Vector3 Spot(float x, float z)
        {
            var q = Hold.ToWorld(x, z);
            return world.Terrain.OnGround(q.X, q.Z) + Vector3.Up * 0.1f;
        }

        /// <summary>Its stone as it is drawn from close by (not the snow on it).</summary>
        IEnumerable<MeshInstance3D> Drawn => GetChildren().Concat(Gate.GetChildren()).OfType<MeshInstance3D>().Where(m => m.VisibilityParent != null && !m.VisibilityParent.IsEmpty && !m.Name.ToString().EndsWith("Snow"));

        public string StateKey => "hold";
        public JsonNode McpState() => Plan == null ? null : new JsonObject
        {
            ["name"] = DwarfHold.Name, ["at"] = new JsonArray(Math.Round(Hold.At.X, 1), Math.Round(Hold.At.Z, 1)),
            ["distance"] = Math.Round(world.Player.GlobalPosition.DistanceTo(GlobalPosition), 1), ["been"] = Been, ["gate"] = "shut", ["knocks"] = Gate.Knocks, ["saying"] = Gate.Saying,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("hold", "Emberhold, the dwarves' castle in the north-west mountains (for tests): where it is, whether the player has found it, its triangles. " +
                "go: 'way' stands the player where the lantern posts begin, 'causeway' on it between the wardens, 'court' at the court's outer edge, 'gate' before the gate, all facing it. " +
                "knock: knocks on the gate, as the interact key does there (the answer, 'saying', comes after some three seconds).", S.Object(
                    ("go", S.Str("where to put the player", "way", "causeway", "court", "gate")), ("knock", S.Bool("Knock on the gate.")),
                    ("check", S.Int("Compares what is drawn with what one bumps into (WallsCheck), with rays from this many places (8000 is a good look): holes and invisible walls, their places in the castle's own frame."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false });
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    float yaw = Hold.Yaw + Mathf.Pi;
                    if (go != "")
                    {
                        p.Teleport(go == "gate" ? Spot(0f, 0.6f) : go == "court" ? Spot(0f, -DwarfHold.CourtDeep + 2f) : go == "causeway" ? Spot(0f, -62f) : Spot(0f, -HoldPlan.WayOut), yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.05f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    if (a.Bool("knock", false)) { Gate.Knock(); await c.Frames(2); }
                    var s = (JsonObject)McpState();
                    s["found"] = true; s["ground"] = Math.Round(Hold.Ground, 2); s["yaw_facing_gate"] = Math.Round(Mathf.RadToDeg(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi)), 1);
                    s["position"] = McpCtx.V3(p.GlobalPosition);
                    s["triangles"] = Triangles; s["snow_triangles"] = SnowTriangles; s["built_in_ms"] = BuiltIn; s["snowed_in_ms"] = SnowedIn;
                    if (a.Int("check", 0) is > 0 and int rays) s["check"] = await WallsCheck.Run(c, this, Drawn, rays);
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
