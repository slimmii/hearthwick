// Emberhold, the castle of the dwarves, let into the mountains in the north-west corner of the world (where, and the rock
// round it: World/WorldLayout.Hold.cs; what stands where: Model/HoldPlan.cs; its meshes: HoldMeshes.cs). It is seen from
// far off, its windows lit after dark and its bowls always burning. The gate is shut: one may knock (E), three blows go
// round the hall behind it, and somebody in there says that they are not open yet. The gate is a node of its own (Gate), so
// that a later day can open it.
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
        /// <summary>From here on its simpler stand-in is drawn, clustered on a grid of FarCell metres; the way up, its posts
        /// and the court are drawn this far.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 180f : 320f;
        const float FarCell = 0.45f, WaySight = 260f;
        /// <summary>How near the gate one has found it.</summary>
        const float Found = 34f;

        GameWorld world;
        MeshInstance3D far;
        readonly List<OmniLight3D> lamps = new();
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
            Mesh house = HoldMeshes.Make(HoldMeshes.House), gate = HoldMeshes.Make(HoldMeshes.Gate), court = HoldMeshes.Make(HoldMeshes.Court);
            Mesh towers = HoldMeshes.Make(b => { for (int i = 0; i < Plan.Towers.Count; i++) HoldMeshes.Tower(b, Plan.Towers[i], 100 + i * 7); });
            // (with its mesh from the start: the near ones are its visibility children)
            far = new MeshInstance3D
            {
                Name = "Far", VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f,
                Mesh = MeshClusters.Make(MeshClusters.Take(new[] { (house, Transform3D.Identity), (gate, Transform3D.Identity), (court, Transform3D.Identity), (towers, Transform3D.Identity) })
                    .Select(s => MeshClusters.Cluster(s, FarCell)).ToList()),
            };
            AddChild(far);
            MeshInstance3D Part(Node3D to, string name, Mesh m, float sight = 0f)
            {
                var mi = new MeshInstance3D { Name = name, Mesh = m, VisibilityRangeEnd = sight };
                to.AddChild(mi);
                // (the far one's stand-in: one of the two is always drawn)
                if (sight <= 0f) mi.VisibilityParent = mi.GetPathTo(far);
                return mi;
            }
            Part(this, "House", house);
            Part(this, "Towers", towers);
            Part(this, "Court", court);
            Part(this, "Way", HoldMeshes.Make(b => HoldMeshes.Way(b, Plan)), WaySight);
            Gate = new HoldGate { Name = "Gate" };
            AddChild(Gate);
            Part(Gate, "Leaves", gate);
            w.Interactables.Add(Gate);
            HoldGate.Prepare();
            Fires();
            Shapes();
        }

        /// <summary>The fires in the bowls (the campfire's flames), and the light by them and at the lantern posts.</summary>
        void Fires()
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/flame.gdshader") };
            mat.SetShaderParameter("speed", 0.7f);
            foreach (var (at, size) in HoldMeshes.Bowls)
            {
                var p = at + Vector3.Up * (HoldMeshes.FireUp * size);
                AddChild(new MeshInstance3D { Name = "Fire", Mesh = CampfireMeshes.Flames, MaterialOverride = mat, Position = p, Scale = Vector3.One * (size * 2.1f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 900f });
                if (at.Y < 5f) Lamp(p + new Vector3(0f, size * 0.8f, -0.6f), 17f, 2.4f);
            }
            // (one lamp between a pair of posts: the pairs stand nine metres apart)
            for (int i = 0; i + 1 < Plan.Posts.Count; i += 2)
                Lamp(new Vector3(0f, (Plan.Posts[i].Y + Plan.Posts[i + 1].Y) * 0.5f + HoldMeshes.LampY + 0.4f, Plan.Posts[i].Z), 9f, 1.2f);
        }

        void Lamp(Vector3 at, float range, float energy)
        {
            var l = new OmniLight3D
            {
                Position = at, LightColor = Palette.Hex("#ffb066"), LightEnergy = energy, OmniRange = range, Visible = false, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 40f,
            };
            AddChild(l);
            lamps.Add(l);
        }

        /// <summary>What one walks on and bumps into: the paving, the gatehouse with its gate shut, the kerbs, the bowls, the
        /// stone guards, the lantern posts and the towers.</summary>
        void Shapes()
        {
            var shapes = new StaticShapes(GetWorld3D());
            var xf = Transform;
            void Box(float x0, float x1, float y0, float y1, float z0, float z1) =>
                shapes.Box(xf * new Transform3D(Basis.Identity, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f)), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            void Post(float x, float y, float z, float r, float h) { var p = xf * new Vector3(x, y, z); shapes.Cylinder(p.X, p.Y, p.Z, r, h); }
            const float hw = HoldMeshes.HalfW, pave = HoldMeshes.Paving;
            Box(-14.7f, 14.7f, pave - 1f, pave, -DwarfHold.CourtDeep, 0.1f);
            Box(-HoldMeshes.R0, HoldMeshes.R0, pave - 1f, pave, 0f, HoldMeshes.DoorZ + 0.2f);
            // the gatehouse: its piers, stepping in to the gate as the arch's rings do, the gate, what is over the arch
            Box(-HoldMeshes.R2 - 0.2f, HoldMeshes.R2 + 0.2f, -1f, HoldMeshes.BodyH, HoldMeshes.DoorZ - 0.2f, HoldMeshes.DoorZ + 3f);
            foreach (int s in new[] { -1, 1 })
            {
                void Side(float a, float b, float y1, float z0, float z1) => Box(Mathf.Min(s * a, s * b), Mathf.Max(s * a, s * b), -3f, y1, z0, z1);
                Side(HoldMeshes.R0, hw, HoldMeshes.BodyH, 0f, 15f);
                Side(HoldMeshes.R1, HoldMeshes.R0, HoldMeshes.BodyH, 0.85f, 5f);
                Side(HoldMeshes.R2, HoldMeshes.R1, HoldMeshes.BodyH, 1.7f, 5f);
                Side(7.2f, hw + 0.7f, 1.5f, -1.4f, 5f);
                Side(7.4f, hw + 0.2f, HoldMeshes.BodyH, -0.9f, 1f);
                Side(8.5f, 12.4f, 26.6f, 0f, 10f);
                Side(HoldMeshes.KerbX - 0.55f, HoldMeshes.KerbX + 0.55f, 0.98f, -25.5f, -1.2f);
                Box(s * HoldMeshes.GuardX - 2.1f, s * HoldMeshes.GuardX + 2.1f, -0.3f, 1.75f, HoldMeshes.GuardZ - 1.9f, HoldMeshes.GuardZ + 1.9f);
                Post(s * HoldMeshes.GuardX, 1.6f, HoldMeshes.GuardZ - 0.3f, 1.8f, 6.6f);
            }
            Box(-HoldMeshes.R0, HoldMeshes.R0, HoldMeshes.Spring + HoldMeshes.R0, HoldMeshes.BodyH, 0f, 5f);
            Box(-hw - 1.3f, hw + 1.3f, HoldMeshes.BodyH, 23.4f, -1.75f, 10.5f);
            Box(-8.8f, 8.8f, 23f, 34.6f, 0.6f, 12f);
            foreach (var (at, size) in HoldMeshes.Bowls) Post(at.X, at.Y - 0.2f, at.Z, 0.9f * size, 1.95f * size + 0.2f);
            foreach (var p in Plan.Posts) Post(p.X, p.Y - 0.3f, p.Z, 0.5f, HoldMeshes.PostH + 0.3f);
            foreach (var t in Plan.Towers)
            {
                Post(t.X, t.Foot, t.Z, t.R * 1.05f, t.Top - t.Foot - 1f);
                Post(t.X, t.Top - 4.5f, t.Z, t.R * 1.25f, 4.8f);
            }
        }

        public void NewGame() => Gate?.Hush();
        public void Load(JsonNode data) => Gate?.Hush();

        public void Tick(double delta)
        {
            if (Plan == null || world.Player == null) return;
            Gate.Step((float)delta);
            float night = world.Time.Night;
            var eye = world.Cam?.Camera?.GlobalPosition ?? world.Player.GlobalPosition;
            bool near = eye.DistanceSquaredTo(GlobalPosition) < 260f * 260f;
            foreach (var l in lamps) l.Visible = near && night > 0.15f;
            if ((pollIn -= (float)delta) > 0f) return;
            pollIn = 0.5f;
            if (world.Mode != GameMode.Play || SharedWorld.LocalAbsent || Been) return;
            var p = world.Player.GlobalPosition;
            var (lx, lz) = Hold.Local(p.X, p.Z);
            if (Mathf.Abs(lx) > DwarfHold.CourtHalf + 2f || lz < -Found || lz > 3f || Mathf.Abs(p.Y - Hold.Ground) > 8f) return;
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

        public string StateKey => "hold";
        public JsonNode McpState() => Plan == null ? null : new JsonObject
        {
            ["name"] = DwarfHold.Name, ["at"] = new JsonArray(Math.Round(Hold.At.X, 1), Math.Round(Hold.At.Z, 1)),
            ["distance"] = Math.Round(world.Player.GlobalPosition.DistanceTo(GlobalPosition), 1), ["been"] = Been, ["gate"] = "shut", ["knocks"] = Gate.Knocks, ["saying"] = Gate.Saying,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("hold", "Emberhold, the dwarves' castle in the north-west mountains (for tests): where it is, whether the player has found it, its towers. " +
                "go: 'way' stands the player where the lantern posts begin, 'court' at the court's outer edge, 'gate' before the gate, all facing it. " +
                "knock: knocks on the gate, as the interact key does there (the answer, 'saying', comes after some three seconds).", S.Object(
                    ("go", S.Str("where to put the player", "way", "court", "gate")), ("knock", S.Bool("Knock on the gate."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false });
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    float yaw = Hold.Yaw + Mathf.Pi;
                    if (go != "")
                    {
                        p.Teleport(go == "gate" ? Spot(0f, 0.6f) : go == "court" ? Spot(0f, -DwarfHold.CourtDeep + 2f) : Spot(0f, -HoldPlan.WayOut), yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.05f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    if (a.Bool("knock", false)) { Gate.Knock(); await c.Frames(2); }
                    var s = (JsonObject)McpState();
                    s["found"] = true; s["ground"] = Math.Round(Hold.Ground, 2); s["yaw_facing_gate"] = Math.Round(Mathf.RadToDeg(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi)), 1);
                    s["position"] = McpCtx.V3(p.GlobalPosition);
                    s["towers"] = new JsonArray(Plan.Towers.Select(t => (JsonNode)new JsonObject
                    {
                        ["at"] = McpCtx.V3(ToGlobal(new Vector3(t.X, t.Top, t.Z))), ["radius"] = t.R, ["tall"] = Math.Round(t.Top - t.Foot, 1),
                    }).ToArray());
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
