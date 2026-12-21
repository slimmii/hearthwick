// Tidecoil, the castle of the nagas, under the sea in its south-east, in a rock whose crags and towers stand out of the
// water (where, and the rock round it: World/WorldLayout.Naga.cs; what stands where: Model/NagaPlan.cs; its meshes:
// NagaMeshes.cs). Seen from the sea it is the crags and the towers on them, the windows over the water lit after dark, and a
// glow far down. One rows or swims out and dives: on the reef 40 m down an avenue of pillars leads to the steps, the court
// and the gate, the bowls burning sea-green (a diver gets there and back on one breath, if only just). The gate is shut: one may knock (E), three blows
// go round the halls in the rock, something hisses, and somebody behind it says that they are not open yet. The gate is a
// node of its own (NagaGate), so that a later day can open it.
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
        /// <summary>From here on its simpler stand-in is drawn, clustered on a grid of FarCell metres; the windows in the rock
        /// are drawn this far.</summary>
        static readonly float FarFrom = GraphicsFeature.Started.SimpleAfar ? 180f : 320f;
        const float FarCell = 0.45f, WindowSight = 170f;

        GameWorld world;
        MeshInstance3D far;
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
            var court = Transform3D.Identity.Translated(Vector3.Up * NagaHold.Ground);
            Mesh house = NagaMeshes.Make(NagaMeshes.House), gate = NagaMeshes.Make(NagaMeshes.Gate);
            Mesh yard = NagaMeshes.Make(b => { NagaMeshes.Court(b); NagaMeshes.Steps(b); });
            Mesh towers = NagaMeshes.Make(b => { for (int i = 0; i < Plan.Towers.Count; i++) NagaMeshes.Tower(b, Plan.Towers[i], 100 + i * 7); });
            Mesh avenue = NagaMeshes.Make(b => NagaMeshes.Avenue(b, Plan));
            // (with its mesh from the start: the near ones are its visibility children)
            far = new MeshInstance3D
            {
                Name = "Far", VisibilityRangeBegin = FarFrom, VisibilityRangeBeginMargin = FarFrom * 0.08f,
                Mesh = MeshClusters.Make(MeshClusters.Take(new[] { (house, court), (gate, court), (yard, Transform3D.Identity), (towers, Transform3D.Identity), (avenue, Transform3D.Identity) })
                    .Select(s => MeshClusters.Cluster(s, FarCell)).ToList()),
            };
            AddChild(far);
            MeshInstance3D Part(Node3D to, string name, Mesh m, float sight = 0f, Transform3D? at = null)
            {
                var mi = new MeshInstance3D { Name = name, Mesh = m, VisibilityRangeEnd = sight, Transform = at ?? Transform3D.Identity };
                to.AddChild(mi);
                // (the far one's stand-in: one of the two is always drawn)
                if (sight <= 0f) mi.VisibilityParent = mi.GetPathTo(far);
                return mi;
            }
            Part(this, "House", house, at: court);
            Part(this, "Towers", towers);
            Part(this, "Court", yard);
            Part(this, "Avenue", avenue);
            Part(this, "Windows", NagaMeshes.Make(b => NagaMeshes.Windows(b, Plan)), WindowSight);
            Gate = new NagaGate { Name = "Gate", Position = Vector3.Up * NagaHold.Ground };
            AddChild(Gate);
            Part(Gate, "Leaves", gate);
            w.Interactables.Add(Gate);
            NagaGate.Prepare();
            Fires();
            Shapes();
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
            // (one light between a pair of pillars, at their pearls)
            for (int i = 0; i + 1 < Plan.Pillars.Count; i += 2)
                Lamp(new Vector3(0f, Math.Max(Plan.Pillars[i].Y, Plan.Pillars[i + 1].Y) + NagaPlan.PillarH, Plan.Pillars[i].Z - 0.8f), 10f, 1.1f);
        }

        void Lamp(Vector3 at, float range, float energy)
        {
            var l = new OmniLight3D
            {
                Position = at, LightColor = Palette.Hex("#7ff0d2"), LightEnergy = energy, OmniRange = range, Visible = false, ShadowEnabled = false,
                DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 40f,
            };
            AddChild(l);
            lamps.Add(l);
        }

        /// <summary>What one walks on and bumps into: the paving, the steps, the gatehouse with its gate shut, the walls, the
        /// bowls, the stone nagas, the serpents along the steps, the pillars and the towers.</summary>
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
            // is over the arch, the turrets, the roof, the crown and the fan
            Box(-NagaMeshes.R2 - 0.2f, NagaMeshes.R2 + 0.2f, g - 1f, g + bodyH, NagaMeshes.DoorZ - 0.2f, NagaMeshes.DoorZ + 3f);
            foreach (int s in new[] { -1, 1 })
            {
                void Side(float a, float b, float y0, float y1, float z0, float z1) => Box(Mathf.Min(s * a, s * b), Mathf.Max(s * a, s * b), g + y0, g + y1, z0, z1);
                Side(NagaMeshes.R0, hw + 0.9f, -2f, 1f, -1.9f, 10f);
                Side(NagaMeshes.R0, hw, -2f, bodyH, 0f, 10f);
                Side(NagaMeshes.R1, NagaMeshes.R0, -2f, bodyH, 0.7f, 5f);
                Side(NagaMeshes.R2, NagaMeshes.R1, -2f, bodyH, 1.4f, 5f);
                Side(6.6f, 11.8f, -1f, bodyH + 3f, -1.4f, 8f);
                Side(NagaMeshes.WallX - 0.4f, NagaMeshes.WallX + 0.4f, 0f, 1.08f, -NagaHold.CourtDeep, 0.4f);
                Side(NagaMeshes.QuayFrom, NagaMeshes.QuayTo, 0f, 1.08f, -NagaHold.CourtDeep - 0.3f, -NagaHold.CourtDeep + 0.5f);
                Side(NagaMeshes.RailX - 0.75f, NagaMeshes.RailX + 0.75f, 0f, 2.6f, -NagaHold.CourtDeep - 1.15f, -NagaHold.CourtDeep + 0.35f);
                Box(s * NagaMeshes.GuardX - 1.9f, s * NagaMeshes.GuardX + 1.9f, g - 0.3f, g + 1.35f, NagaMeshes.GuardZ - 1.9f, NagaMeshes.GuardZ + 1.9f);
                Post(s * NagaMeshes.GuardX, g + 1.3f, NagaMeshes.GuardZ, 1.6f, 5.6f);
            }
            Box(-NagaMeshes.R0, NagaMeshes.R0, g + NagaMeshes.Apex(NagaMeshes.R0), g + bodyH, 0f, 5f);
            Box(-hw - 0.5f, hw + 0.5f, g + bodyH, g + bodyH + 0.85f, -0.5f, 9.5f);
            Box(-5.6f, 5.6f, g + bodyH + 0.85f, g + bodyH + 6.9f, 0.4f, 8f);
            Box(-3.6f, 3.6f, g + NagaMeshes.Apex(NagaMeshes.R0 + 0.85f) - 1.4f, g + NagaMeshes.Apex(NagaMeshes.R0 + 0.85f) + 2.6f, -0.9f, 0f);
            foreach (var (at, size) in NagaMeshes.Bowls) Post(at.X, at.Y - 0.2f, at.Z, 0.9f * size, 1.95f * size + 0.2f);
            foreach (var p in Plan.Pillars) { Box(p.X - 1.05f, p.X + 1.05f, p.Y - 0.5f, p.Y + 1.15f, p.Z - 1.05f, p.Z + 1.05f); Post(p.X, p.Y, p.Z, 0.9f, NagaPlan.PillarH - 0.9f); }
            foreach (var t in Plan.Towers)
            {
                Post(t.X, t.Foot, t.Z, t.R * 1.05f, t.Top - t.Foot);
                Post(t.X, t.Top - 0.3f, t.Z, t.R * 1.3f, 1.6f);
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
            bool dark = night > 0.15f || world.Time.Submerged > 0f;
            foreach (var l in lamps) l.Visible = near && dark;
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
            r.Add("naga", "Tidecoil, the nagas' castle under the sea in its south-east (for tests): where it is, whether the player has found it, its " +
                "towers and windows. go: 'surface' floats the player at the surface off the end of the drowned avenue, facing the rock; the others dive " +
                "them in (breath full), facing the gate: 'avenue' at the avenue's end on the reef, 'steps' at the foot of the steps, 'court' at the court's " +
                "outer edge, 'gate' before the gate; 'window' off the first of the lit windows in the rock, facing it (under the water, or at the surface " +
                "under one over it). knock: knocks on the gate, as the interact key does there (the answer, 'saying', comes after some three seconds).", S.Object(
                    ("go", S.Str("where to put the player", "surface", "avenue", "steps", "court", "gate", "window")), ("knock", S.Bool("Knock on the gate."))), async (c, a) =>
                {
                    if (Plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false, ["why"] = WorldLayout.NagaReport });
                    var p = c.W.Player;
                    string go = a.Str("go", "");
                    float yaw = Naga.Yaw + Mathf.Pi;
                    if (go == "window" && Plan.Windows.Count > 0)
                    {
                        // (some metres out from the window, at its height under the water, at the surface for one over it, facing it)
                        var w = Plan.Windows[0];
                        float sx = -Mathf.Sin(w.Yaw), sz = -Mathf.Cos(w.Yaw);
                        var q = Naga.ToWorld(w.X + sx * 7f, w.Z + sz * 7f);
                        var at = new Vector3(q.X, w.Y < 0f ? w.Y : 0f, q.Z);
                        var to = ToGlobal(new Vector3(w.X, w.Y, w.Z)) - at;
                        float face = Mathf.Atan2(-to.X, -to.Z);
                        if (w.Y < 0f) await SeaRuinsFeature.DiveTo(c, at, face);
                        else { p.Teleport(at, face); c.W.Cam.Yaw = face; c.W.Cam.Pitch = 0.05f; c.W.Cam.Snap(); await c.Frames(6); }
                    }
                    else if (go == "surface")
                    {
                        var q = Naga.ToWorld(0f, NagaHold.AvenueEnd - 12f);
                        p.Teleport(new Vector3(q.X, 0f, q.Z), yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.05f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    else if (go != "")
                    {
                        var at = go switch
                        {
                            "gate" => Under(0f, 0.4f, 1.4f),
                            "court" => Under(0f, -NagaHold.CourtDeep + 2f),
                            "steps" => Under(0f, NagaHold.StairFoot - 2f),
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
                        ["at"] = McpCtx.V3(ToGlobal(new Vector3(t.X, t.Top, t.Z))), ["radius"] = t.R, ["tall"] = Math.Round(t.Top - t.Foot, 1),
                    }).ToArray());
                    s["windows"] = new JsonArray(Plan.Windows.Select(w => (JsonNode)McpCtx.V3(ToGlobal(new Vector3(w.X, w.Y, w.Z)))).ToArray());
                    s["pillars"] = Plan.Pillars.Count;
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
