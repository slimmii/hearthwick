// The rune stones: twenty-four menhirs standing about the world, nine of them on the bottom of the sea (where:
// Model/RuneStones.cs, from the seed), each with a rune of its own cut into its face (Model/Runes.cs). E with a hand on one wakes its rune: the light runs through the grooves
// stroke by stroke while the stone hums and chimes (Model/RuneSounds.cs), it flares, and a rubbing of the rune goes into
// the journal's chapter of runes (JournalBook.Rune). Collect them all: the deeds rune_first, rune_half, sea_runes and every_rune.
//
// Each stone, once woken, hums toward the nearest one nobody has told this player of yet: that one is marked on the map,
// roughly (a "?" somewhere within HintRadius of it), and its hint said aloud; the one by Hearthwick is known from the
// start. A woken rune glows softly at night; one still asleep has a faint shimmer running along its strokes after dark,
// so a stone in the dark gives itself away.
//
// What one has woken is in the player's own journal, so nothing of it is sent or saved with the world. Someone else at a
// stone with a hand on it is in RigPose.Touch, which every game sees: the stone lights for them there too.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Caves;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Runestones.Model;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Runestones
{
    /// <summary>One stone in the world.</summary>
    public sealed partial class StoneNode : Node3D, IInteractable
    {
        public RuneStonesFeature Feature;
        public RuneStone Stone;
        public MeshInstance3D Rock, Light;
        public OmniLight3D Lamp;
        public AudioStreamPlayer3D Sound;
        /// <summary>The light as it is drawn now: how far along the rune, how bright, the shimmer.</summary>
        public float Lit, Glow, Sweep = -1f, Shine;

        public Rune Rune => Stone.Rune;
        public RuneRoom Room => Stone.Look switch { StoneLook.Cave => RuneRoom.Cave, StoneLook.Sea => RuneRoom.Sea, _ => RuneRoom.Open };
        /// <summary>Where one stands to touch it (on the ground there), and the middle of its rune.</summary>
        public Vector3 StandAt => new(Stone.Stand.X, Stone.Ground, Stone.Stand.Z);
        public Vector3 RuneAt => ToGlobal(RuneMeshes.OnFace(Stone, Rune.Middle.X, Rune.Middle.Y));
        public bool Here => Visible;

        public Vector3 InteractPoint => ToGlobal(new Vector3(0f, 0.9f, -Stone.Thick));
        public float InteractRadius => 2.1f;
        public Vector3 MarkerPoint => ToGlobal(RuneMeshes.OnFace(Stone, 0f, -0.6f, 0.1f));
        public string InteractPrompt => Feature.Woken(Rune.Id) ? Loc.T("Touch the rune stone again") : Loc.T("Touch the rune stone");
        public string InteractTitle => Feature.Woken(Rune.Id) ? Rune.Name : Loc.T("Rune stone");
        public string InteractVerb => Feature.Woken(Rune.Id) ? Loc.T("Touch it again") : Loc.T("Touch it");
        public bool CanInteract(PlayerCharacter p) => Feature.Problem(this, p) == null;
        public void Interact(PlayerCharacter p) => Feature.Touch(this);
    }

    [GameFeature("runestones", 346)]
    public sealed partial class RuneStonesFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>How far off a stone is drawn, and its rune's light.</summary>
        const float Sight = 420f, LightSight = 160f;
        /// <summary>After the rune is lit: how long it flares, and when the hand comes off the stone.</summary>
        const float Flare = 0.9f, HandOff = 1.1f, Linger = 3.2f;
        const int Motes = 28;

        GameWorld world;
        readonly List<StoneNode> nodes = new();
        ShaderMaterial glowMat;
        Swarm motes;
        float clock;

        /// <summary>The player's own touch: the stone, how long since it began, whether the rune was written down.</summary>
        sealed class Waking { public StoneNode Node; public float T; public bool Wrote; public IAvatar Who; }
        Waking mine;
        /// <summary>Others with a hand on a stone (as their rigs show it).</summary>
        readonly Dictionary<IAvatar, Waking> theirs = new();
        /// <summary>A flare of motes from a stone just woken: when it began.</summary>
        StoneNode burstAt;
        float burstT = -1f;
        List<(float X0, float Y0, float X1, float Y1, float From, float To, int Stroke)> burstSegs;

        public IReadOnlyList<StoneNode> Stones => nodes;
        JournalFeature Journal => world.Feature<JournalFeature>();
        JournalBook Book => Journal?.Book;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "RuneStones";
            glowMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/rune_glow.gdshader"), RenderPriority = 3 };
            glowMat.SetShaderParameter(Names.Of("color"), RuneMeshes.Glow);
            bool caves = w.Feature<CavesFeature>() != null;
            foreach (var s in RuneStones.Get(w.HF))
            {
                if (s.Cave >= 0 && !caves) continue;
                var n = new StoneNode { Name = "Rune_" + s.Rune.Id, Feature = this, Stone = s };
                n.Transform = new Transform3D(new Basis(Vector3.Up, s.Yaw), new Vector3(s.At.X, s.Ground - 0.02f, s.At.Z));
                if (s.Look == StoneLook.Green) { World.Lawn.KeepOff(s.ToWorld(-0.1f, -s.Thick - 0.6f), 0.62f); World.Lawn.KeepOff(s.ToWorld(0.1f, -s.Thick - 1.12f), 0.5f); }
                n.Rock = new MeshInstance3D { Name = "Stone", Mesh = RuneMeshes.Stone(s), VisibilityRangeEnd = s.Cave >= 0 ? 70f : Sight };
                n.AddChild(n.Rock);
                n.Light = new MeshInstance3D { Name = "Light", Mesh = RuneMeshes.Light(s), MaterialOverride = glowMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = LightSight };
                n.AddChild(n.Light);
                n.Lamp = new OmniLight3D
                {
                    Name = "Lamp", LightColor = RuneMeshes.Glow, OmniRange = 5f, OmniAttenuation = 1.3f, ShadowEnabled = false, LightEnergy = 0f, Visible = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 20f, Position = RuneMeshes.OnFace(s, s.Rune.Middle.X, s.Rune.Middle.Y * 0.6f, 0.9f),
                };
                n.AddChild(n.Lamp);
                n.Sound = new AudioStreamPlayer3D { Name = "Hum", UnitSize = 9f, MaxDistance = 90f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = n.Lamp.Position };
                n.AddChild(n.Sound);
                // (a box for the slab, leaning as it does)
                var body = new StaticBody3D { Name = "Body", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
                body.AddChild(new CollisionShape3D
                {
                    Shape = new BoxShape3D { Size = new Vector3(s.Width * 1.75f, s.Height, s.Thick * 1.9f) },
                    Transform = new Transform3D(RuneMeshes.Lean(s), RuneMeshes.Lean(s) * new Vector3(s.Bend * 0.6f, s.Height * 0.5f, 0f)),
                });
                n.AddChild(body);
                AddChild(n);
                nodes.Add(n);
                w.Interactables.Add(n);
                _ = RuneSound.Of(s.Rune, n.Room);
            }
            var b = new MeshBuilder();
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.45f, 0, 0), new(0, 0, 0.45f), new(-0.45f, 0, 0), new(0, 0, -0.45f) };
            for (int i = 0; i < 4; i++) { b.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); b.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            motes = new Swarm("RuneMotes", b.ToMesh(), new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 3 }, Motes);
            AddChild(motes.Node);
            motes.Node.Visible = false;
        }

        public void NewGame() => Stop();
        public void Load(JsonNode data) => Stop();

        // ---------------------------------------------------------------- what the player knows

        /// <summary>Has this player woken the rune (it is in their journal)?</summary>
        public bool Woken(string id) => Book?.Has(JournalBook.Rune, id) ?? false;
        /// <summary>Has the player been told where its stone stands (the one by Hearthwick they know from the start)?</summary>
        public bool Told(RuneStone s) => s.Rune.Setting == RuneSetting.Hearth || (Book?.Has(JournalFeature.Place, s.ToldId) ?? false);

        /// <summary>The stone a woken one hums toward: the nearest one not woken and not told of yet.</summary>
        public RuneStone ToTell(P2 from) =>
            nodes.Select(n => n.Stone).Where(s => !Woken(s.Rune.Id) && !Told(s)).OrderBy(s => (s.At - from).Length).FirstOrDefault();

        // ---------------------------------------------------------------- touching a stone

        /// <summary>Why the player cannot lay a hand on this stone now (null: they can).</summary>
        public string Problem(StoneNode n, PlayerCharacter p)
        {
            if (!n.Here) return Loc.T("It is not there");
            if (mine != null) return Loc.T("The rune is waking");
            if (p.Riding != null || p.Gliding || p.OnCliff || p.OnLadder != null || p.Seated != null || p.HandsFull) return Loc.T("Not now");
            return null;
        }

        /// <summary>The player lays a hand on the stone: it wakes.</summary>
        public void Touch(StoneNode n)
        {
            var p = world.Player;
            if (Problem(n, p) != null) return;
            mine = new Waking { Node = n, T = 0f, Who = p };
            p.Facing = n.Stone.Yaw + Mathf.Pi;
            if (!p.Swimming) p.Rig.Pose = RigPose.Touch;
            p.Rig.TouchGlad = false;
            Play(n);
        }

        void Play(StoneNode n)
        {
            if (RuneSound.Of(n.Rune, n.Room) is AudioStreamWav wav) { n.Sound.Stream = wav; n.Sound.Play(); }
        }

        /// <summary>Lets go of the stone (walked off, or done).</summary>
        void Stop()
        {
            var p = world?.Player;
            if (p != null && p.Rig.Pose == RigPose.Touch) p.Rig.Pose = RigPose.Normal;
            if (p != null) { p.Rig.TouchAt = null; p.Rig.TouchGlad = false; }
            if (mine != null && !mine.Wrote) mine.Node.Sound.Stop();
            mine = null;
        }

        /// <summary>The rune is lit through: written in the journal, said aloud, and the next stone told of.</summary>
        void Woke(StoneNode n)
        {
            var j = Journal;
            var r = n.Rune;
            burstAt = n; burstT = 0f; burstSegs = Runes.Segments(r);
            if (j == null) return;
            bool first = j.Note(JournalBook.Rune, r.Id, r.Name).New;
            world.Toast(Loc.F("{0}, the rune of {1}: \"{2}\"", r.Name, Loc.T(r.Meaning), Loc.T(r.Saying)));
            if (!first) return;
            if (ToTell(n.Stone.At) is RuneStone next)
            {
                j.Note(JournalFeature.Place, next.ToldId, next.Rune.Name);
                world.Toast(Loc.F("The stone hums toward another one, {0}. It is on your map.", Loc.T(next.Rune.Where)));
            }
            else if (nodes.All(q => Woken(q.Rune.Id))) world.Toast(Loc.T("Every rune in the world is awake."));
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (nodes.Count == 0 || world.Player == null) return;
            float dt = (float)delta;
            clock += dt;
            var p = world.Player;
            var cam = world.Cam?.Camera;
            var eye = cam?.GlobalPosition ?? p.GlobalPosition;
            float night = world.Time.Night;
            bool under = world.Time.Submerged > 0f;
            var caveSeen = world.Feature<CavesFeature>()?.CameraCave;

            // the player's own touch
            if (mine != null)
            {
                mine.T += dt;
                var n = mine.Node;
                float end = RuneSounds.Start + RuneSounds.Trace;
                // stepping in to the stone and turning to it, at first
                if (mine.T < 0.3f && !p.Swimming)
                {
                    var to = n.StandAt;
                    var at = p.GlobalPosition;
                    float k = 1f - Mathf.Exp(-dt * 14f);
                    p.GlobalPosition = new Vector3(Mathf.Lerp(at.X, to.X, k), at.Y, Mathf.Lerp(at.Z, to.Z, k));
                    p.Facing = Mathf.LerpAngle(p.Facing, n.Stone.Yaw + Mathf.Pi, k);
                }
                bool moved = mine.T > 0.45f && new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.9f;
                if (moved || p.Fainted || p.Riding != null || !n.Here) Stop();
                else
                {
                    if (!mine.Wrote && mine.T >= end) { mine.Wrote = true; Woke(n); p.Rig.TouchGlad = true; }
                    if (!p.Swimming && mine.T < end + HandOff) { p.Rig.Pose = RigPose.Touch; p.Rig.TouchAt = Palm(n, p.Rig); }
                    else if (p.Rig.Pose == RigPose.Touch) { p.Rig.Pose = RigPose.Normal; p.Rig.TouchAt = null; }
                    if (mine.T > end + Linger) { mine.Node.Sound.Stop(); mine = null; if (p.Rig.Pose == RigPose.Touch) p.Rig.Pose = RigPose.Normal; }
                }
            }
            // the others with a hand on a stone (their rig says so)
            Theirs(dt);

            foreach (var n in nodes)
            {
                var s = n.Stone;
                float far = new Vector2(eye.X - s.At.X, eye.Z - s.At.Z).Length();
                bool show = s.Look switch
                {
                    StoneLook.Sea => under || far < 30f,
                    StoneLook.Cave => caveSeen != null && caveSeen.Index == s.Cave || far < 40f,
                    _ => far < Sight,
                };
                n.Visible = show;
                if (!show || far > LightSight) { n.Lamp.Visible = false; continue; }
                // at rest: a woken rune glows softly after dark; one still asleep shimmers faintly along its strokes
                bool woken = Woken(s.Rune.Id);
                float dark = Mathf.Max(night, s.Look is StoneLook.Cave or StoneLook.Sea ? 0.85f : 0f);
                float lit = woken ? 1f : 0f, glow = woken ? 0.12f + 0.5f * dark * (0.9f + 0.1f * Mathf.Sin(clock * 1.3f + s.Seed)) : 0f;
                float sweep = -1f, shine = 0f;
                if (!woken && dark > 0.2f)
                {
                    float period = 5.5f, f = (clock / period + Faceted.H(s.Seed, 3)) % 1f;
                    sweep = f * 1.4f - 0.2f;
                    shine = 0.7f * Mathf.Clamp((dark - 0.2f) / 0.5f, 0f, 1f);
                }
                // waking: the light runs along the strokes, then flares and settles
                if (mine != null || theirs.Count > 0)
                foreach (var wk in Wakings())
                {
                    if (wk.Node != n) continue;
                    float end = RuneSounds.Start + RuneSounds.Trace;
                    float run = Mathf.Clamp((wk.T - RuneSounds.Start) / RuneSounds.Trace, 0f, 1f);
                    float flare = wk.T < end ? 0f : Mathf.Exp(-(wk.T - end) / Flare);
                    float rest = 0.12f + 0.5f * dark;
                    lit = Mathf.Max(woken && wk.T > end ? 1f : 0f, run);
                    glow = Mathf.Max(glow, Mathf.Lerp(rest, 1.25f, Mathf.Clamp(1f - (wk.T - end - Flare) / 2f, 0f, 1f)) + 2.2f * flare);
                    if (wk.T < RuneSounds.Start) glow = Mathf.Max(glow, 1.25f);
                    sweep = -1f; shine = 0f;
                }
                n.Lit = lit; n.Glow = glow; n.Sweep = sweep; n.Shine = shine;
                n.Light.SetInstanceShaderParameter(Names.Of("lit"), lit);
                n.Light.SetInstanceShaderParameter(Names.Of("glow"), glow);
                n.Light.SetInstanceShaderParameter(Names.Of("sweep"), sweep);
                n.Light.SetInstanceShaderParameter(Names.Of("shine"), shine);
                // (the lamp lights whoever stands at the stone: hardly by day, when it would only wash the rock out)
                float energy = (lit * glow * 0.4f + shine * 0.12f) * (0.25f + 0.75f * dark);
                n.Lamp.Visible = energy > 0.01f;
                n.Lamp.LightEnergy = Mathf.Min(energy, 1.4f);
            }
            Burst(dt, eye);
        }

        IEnumerable<Waking> Wakings()
        {
            if (mine != null) yield return mine;
            foreach (var w in theirs.Values) yield return w;
        }

        /// <summary>Where the right palm rests on the face: a little over the shoulder's height, in front of it; in the rig's
        /// own frame.</summary>
        static Vector3 Palm(StoneNode n, CharacterRig rig)
        {
            var shoulder = n.ToLocal(rig.ToGlobal(new Vector3(0.17f, 0.78f, 0f)));
            var palm = n.ToGlobal(RuneMeshes.Lean(n.Stone) * new Vector3(shoulder.X, shoulder.Y + 0.06f, -n.Stone.Thick - 0.03f));
            return rig.GlobalTransform.AffineInverse() * palm;
        }

        /// <summary>Others in RigPose.Touch by a stone: it wakes for them too (as far as this game can tell, from when it
        /// first saw them so).</summary>
        void Theirs(float dt)
        {
            List<IAvatar> gone = null;
            foreach (var o in SharedWorld.Others)
            {
                var rig = o.Rig;
                bool touching = o.Present && rig != null && IsInstanceValid(rig) && rig.Pose == RigPose.Touch;
                if (!touching) { if (theirs.ContainsKey(o)) (gone ??= new()).Add(o); continue; }
                if (!theirs.TryGetValue(o, out var wk))
                {
                    var g = o.Ground;
                    var n = nodes.Where(q => q.Here).OrderBy(q => new Vector2(q.StandAt.X - g.X, q.StandAt.Z - g.Z).Length()).FirstOrDefault();
                    if (n == null || new Vector2(n.StandAt.X - g.X, n.StandAt.Z - g.Z).Length() > 1.8f) continue;
                    theirs[o] = wk = new Waking { Node = n, Who = o };
                    if (mine?.Node != n) Play(n);
                }
                wk.T += dt;
                rig.TouchAt = Palm(wk.Node, rig);
                rig.TouchGlad = wk.T > RuneSounds.Start + RuneSounds.Trace;
            }
            foreach (var o in theirs.Keys) if (!SharedWorld.Others.Contains(o)) (gone ??= new()).Add(o);
            if (gone == null) return;
            foreach (var o in gone)
            {
                if (o.Rig != null && IsInstanceValid(o.Rig)) o.Rig.TouchAt = null;
                theirs.Remove(o);
            }
        }

        /// <summary>The motes that fly up from a rune as it flares.</summary>
        void Burst(float dt, Vector3 eye)
        {
            if (burstT < 0f) { if (motes.Node.Visible) motes.Node.Visible = false; return; }
            burstT += dt / 2.2f;
            if (burstT > 1f || burstAt == null) { burstT = -1f; motes.Node.Visible = false; return; }
            motes.Node.Visible = true;
            var n = burstAt;
            Color warm = RuneMeshes.Glow, white = new(1f, 0.98f, 0.9f);
            for (int i = 0; i < Motes; i++)
            {
                // (each from a point along the strokes, out from the face and up)
                var sg = burstSegs[i % burstSegs.Count];
                float f = Faceted.H(i, 8100);
                var from = n.ToGlobal(RuneMeshes.OnFace(n.Stone, Mathf.Lerp(sg.X0, sg.X1, f), Mathf.Lerp(sg.Y0, sg.Y1, f), 0.05f));
                var outward = n.ToGlobal(RuneMeshes.OnFace(n.Stone, 0f, 2f, 1f)) - n.ToGlobal(RuneMeshes.OnFace(n.Stone, 0f, 2f, 0f));
                float q = 1f - Mathf.Pow(1f - burstT, 2.5f);
                var at = from + outward * q * (0.4f + 0.8f * Faceted.H(i, 8101)) + Vector3.Up * burstT * (0.6f + 1.4f * Faceted.H(i, 8102))
                    + new Vector3(Mathf.Sin(clock * 2f + i), 0f, Mathf.Cos(clock * 1.7f + i)) * 0.06f * burstT;
                float size = (0.02f + 0.02f * Faceted.H(i, 8103)) * (1f - 0.5f * burstT) * Mathf.Clamp(at.DistanceTo(eye) / 12f, 1f, 5f);
                float alpha = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, burstT * 1.3f)) * (0.8f + 0.2f * Mathf.Sin(clock * 11f + i));
                motes.Set(i, new Transform3D(new Basis(Vector3.Up, clock * 2f + i).Scaled(new Vector3(size, size * 1.6f, size)), at), new Color(warm.Lerp(white, Faceted.H(i, 8104)), alpha), default);
            }
            motes.Commit();
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var n in nodes)
            {
                var s = n.Stone;
                if (Woken(s.Rune.Id)) yield return new MapMark(new Vector3(s.At.X, s.Ground, s.At.Z), s.Rune.Name, MarkOf(s), MapSign.Rune);
                else if (Told(s)) yield return new MapMark(new Vector3(s.Hint.X, s.Ground, s.Hint.Z), "", MarkOf(s), MapSign.RuneHint, RuneStones.HintRadius);
            }
        }

        public static string MarkOf(RuneStone s) => "rune:" + s.Rune.Id;

        // ---------------------------------------------------------------- MCP

        public string StateKey => "runes";
        public JsonNode McpState() => new JsonObject
        {
            ["stones"] = nodes.Count, ["woken"] = nodes.Count(n => Woken(n.Rune.Id)), ["told"] = nodes.Count(n => !Woken(n.Rune.Id) && Told(n.Stone)),
            ["touching"] = mine?.Node.Rune.Id, ["touch_seconds"] = mine == null ? null : Math.Round(mine.T, 2), ["lit"] = mine == null ? null : Math.Round(mine.Node.Lit, 2),
        };

        JsonObject StoneJson(StoneNode n, bool all)
        {
            var s = n.Stone;
            bool woken = Woken(s.Rune.Id), told = Told(s);
            var g = world.Player.GlobalPosition;
            var o = new JsonObject
            {
                ["id"] = s.Rune.Id, ["rune"] = s.Rune.Name, ["meaning"] = s.Rune.Meaning, ["where"] = s.Rune.Where, ["woken"] = woken, ["told"] = told,
            };
            if (woken || all)
            {
                o["stand"] = McpCtx.V3(n.StandAt);
                o["distance"] = Math.Round(new Vector2(n.StandAt.X - g.X, n.StandAt.Z - g.Z).Length(), 1);
                o["saying"] = s.Rune.Saying;
                o["region"] = s.Cave >= 0 ? world.Feature<CavesFeature>()?.Layout?.Caves[s.Cave].Name : WorldLayout.RegionAt(s.At);
            }
            else if (told)
            {
                o["somewhere_near"] = new JsonArray(Math.Round(s.Hint.X, 1), Math.Round(s.Hint.Z, 1));
                o["within_m"] = RuneStones.HintRadius;
                o["distance"] = Math.Round(new Vector2(s.Hint.X - g.X, s.Hint.Z - g.Z).Length(), 1);
            }
            if (all)
            {
                o["setting"] = s.Rune.Setting.ToString(); o["look"] = s.Look.ToString(); o["height_m"] = Math.Round(s.Height, 2);
                if (s.Cave >= 0) o["cave_room"] = s.Room;
                o["visible"] = n.Visible;
            }
            return o;
        }

        StoneNode Nearest => nodes.Where(n => n.Here || true).OrderBy(n => n.StandAt.DistanceTo(world.Player.GlobalPosition)).FirstOrDefault();

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("rune_list", "The rune stones (menhirs with a rune cut into each, twenty-four in the world, nine of them on the bottom of the sea): which runes the player has woken " +
                "(touched: they are in the journal), the stones they were told of (roughly where: somewhere within within_m of somewhere_near; " +
                "every woken stone tells of the next) and, for the rest, the hint of where to look. all: every stone with where it stands (for tests).",
                S.Object(("all", S.Bool("every stone and where it stands, known or not (for tests)"))), (c, a) =>
                {
                    bool all = a.Bool("all", false);
                    var arr = new JsonArray();
                    foreach (var n in nodes.OrderBy(n => n.Rune.Index)) arr.Add(StoneJson(n, all));
                    var o = (JsonObject)McpState();
                    o["list"] = arr;
                    return McpToolResult.Json(o);
                });
            r.Add("rune_touch", "Lays the player's hand on a rune stone (E in front of one): its rune wakes, stroke by stroke (about three seconds), " +
                "and goes into the journal; a first waking tells where another stone stands. Stand by the stone (within 2 m of its face). id: which " +
                "rune (default: the nearest stone). go: puts the player in front of it first (for tests). wait: false returns at once.",
                S.Object(("id", S.Str("the rune's id (rune_list)")), ("go", S.Bool("put the player in front of the stone first")), ("wait", S.Bool("wait until the rune is awake (default true)"))), async (c, a) =>
                {
                    var n = a.Has("id") ? nodes.FirstOrDefault(q => q.Rune.Id == a.Str("id")) : Nearest;
                    if (n == null) throw new McpToolException(a.Has("id") ? $"no rune stone '{a.Str("id")}' (rune_list)" : "there are no rune stones in this world");
                    var p = c.W.Player;
                    if (a.Bool("go", false))
                    {
                        Stop();
                        float yaw = n.Stone.Yaw + Mathf.Pi;
                        var at = n.StandAt + Vector3.Up * 0.15f;
                        if (n.Stone.Look == StoneLook.Sea) at = n.StandAt + Vector3.Up * 1.0f;
                        p.Teleport(at, yaw);
                        if (n.Stone.Look == StoneLook.Sea) { p.Rest(); p.DiveNow(); }
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.05f; c.W.Cam.Snap();
                        await c.Frames(8);
                    }
                    float far = new Vector2(n.InteractPoint.X - p.GlobalPosition.X, n.InteractPoint.Z - p.GlobalPosition.Z).Length();
                    if (far > n.InteractRadius + 0.3f) throw new McpToolException($"the {n.Rune.Name} stone is {far:0.0} m away: walk up to its face first (stand: {n.StandAt.X:0.0}, {n.StandAt.Z:0.0})");
                    if (Problem(n, p) is string why) throw new McpToolException(why);
                    bool before = Woken(n.Rune.Id);
                    Touch(n);
                    if (a.Bool("wait", true)) await c.WaitUntil(() => mine == null || mine.Wrote, 10, "the rune to wake");
                    await c.Frames(2);
                    var o = StoneJson(n, false);
                    o["woke_now"] = Woken(n.Rune.Id) && !before;
                    o["state"] = McpState();
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
