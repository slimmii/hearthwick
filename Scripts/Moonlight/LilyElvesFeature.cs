// The night of the water lilies. In the lee of a bank of Mirror Lake grow seven great water lilies (where: Model/LilyGrove.cs), and
// small ones among the lily pads all over the lake and the ponds. They are shut, by day and by night; only when the moon is full
// (Model/Moon.cs, every eighth night) do they open, at midnight. Out of each great one comes an elf; they dance a waltz, bow, and
// are gone before the flowers shut. When what happens is Model/LilyNight.cs: a function of the shared clock, so every game sees
// the same and nothing is sent or saved. To have seen them dance is a deed in the journal (moon_dance).
//
// The flowers cost a mesh and a number for the hour (Shaders/lily.gdshader does the opening). The elves are only there on such a
// night, for a game whose camera is near: one is built every few frames, before they are due.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Moonlight.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Moonlight
{
    [GameFeature("lily_elves", 343)]
    public sealed partial class LilyElvesFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>The elves are there for a camera this near; whoever is as near as Seen while they dance has seen them.</summary>
        const float Near = 130f, Seen = 34f;
        /// <summary>How loud the waltz is (dB), how far it carries (metres to half loudness, and to nothing).</summary>
        const float Volume = 0f, Unit = 9f, Reach = 75f;
        /// <summary>The flowers float this far over the water (over the lake's highest wave, or they would show as foam).</summary>
        const float Float = 0.07f;
        /// <summary>Motes of light over the open flowers, and the dust an elf leaves behind it.</summary>
        const int Rising = 42, Dust = 9;

        GameWorld world;
        ShaderMaterial petals;
        readonly LilyElves[] elves = new LilyElves[LilyGrove.Ring + 1];
        float[] ringAngle, ringR;
        OmniLight3D light;
        Swarm motes;
        AudioStreamPlayer3D sound;
        Task<AudioStreamWav> waltz;
        Task<Dictionary<string, MeshBuilder>> baking;   // the next elf's parts, off the main thread
        float hours = float.NaN, clock, watched, sinceBuilt, sinceSync;
        int smalls;

        public LilyGrove Grove { get; private set; }

        public void Init(GameWorld w)
        {
            world = w;
            Grove = LilyGrove.Get(w.HF);
            petals = LilyMeshes.NewMaterial();
            Small();
            if (Grove == null) { GD.PrintErr("[lily_elves] no place for the great lilies on this lake"); return; }
            var g = Grove;
            var middle = new Vector3(g.At.X, g.Water, g.At.Z);

            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = LilyMeshes.Flower(great: true), InstanceCount = g.Lilies.Count };
            var body = new StaticBody3D { Name = "LilyBody", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            for (int i = 0; i < g.Lilies.Count; i++)
            {
                var l = g.Lilies[i];
                mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, l.Yaw).Scaled(Vector3.One * l.Size), Of(l) - middle));
                // (the one in the middle nearly white, the ring from one pink to another)
                mm.SetInstanceColor(i, i == LilyGrove.Ring ? new Color(1f, 1f, 1f) : new Color(1f, 0.94f + 0.05f * Faceted.H(i, 7101), 0.94f + 0.06f * Faceted.H(i, 7102)));
                mm.SetInstanceCustomData(i, new Color(l.Delay, 0f, 0f, 0f));
                body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.42f * l.Size, Height = 1.1f }, Position = Of(l) - middle });
            }
            AddChild(new MultiMeshInstance3D { Name = "GreatLilies", Multimesh = mm, MaterialOverride = petals, Position = middle, VisibilityRangeEnd = 260f, CustomAabb = new Aabb(new Vector3(-7f, -0.5f, -7f), new Vector3(14f, 3f, 14f)) });
            var leaves = LilyMeshes.Leaves(g).ToInstance("LilyLeaves", shadows: false);
            leaves.Position = middle + Vector3.Up * (Float - 0.005f);
            leaves.VisibilityRangeEnd = 200f;
            AddChild(leaves);
            body.Position = middle;
            AddChild(body);

            // where the ring's lilies are, as angles: they fly round from one to the next
            ringAngle = new float[LilyGrove.Ring]; ringR = new float[LilyGrove.Ring];
            for (int i = 0; i < LilyGrove.Ring; i++) { var d = g.Lilies[i].At - g.At; ringAngle[i] = MathF.Atan2(d.Z, d.X); ringR[i] = d.Length; }

            if (Sight.Blind) return;
            light = new OmniLight3D { Name = "LilyLight", LightColor = Palette.Hex("#ffd2dc"), OmniRange = 11.5f, OmniAttenuation = 0.7f, ShadowEnabled = false, Position = middle + new Vector3(Grove.ToBank.X, 0f, Grove.ToBank.Z) * 3.6f + Vector3.Up * 3.3f, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 20f };
            AddChild(light);
            var b = new MeshBuilder { Shade = 0f };
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.45f, 0, 0), new(0, 0, 0.45f), new(-0.45f, 0, 0), new(0, 0, -0.45f) };
            for (int i = 0; i < 4; i++) { b.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); b.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            motes = new Swarm("LilyMotes", b.ToMesh(), new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 }, Rising + Dust * elves.Length);
            motes.Node.Visible = false;
            AddChild(motes.Node);
            sound = new AudioStreamPlayer3D { Name = "Waltz", UnitSize = Unit, MaxDistance = Reach, VolumeDb = -80f, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, Position = middle + Vector3.Up };
            AddChild(sound);
        }

        Vector3 Of(GreatLily l) => new(l.At.X, Grove.Water + Float, l.At.Z);

        /// <summary>The small lilies: one among most of the lily pads, in cells, so what is far off is not drawn.</summary>
        void Small()
        {
            var pads = world.Feature<Vegetation>()?.Pads;
            if (pads == null || pads.Count == 0) return;
            const float cell = 56f;
            var cells = new Dictionary<(int, int), List<(Transform3D T, Color C, float Late)>>();
            for (int i = 0; i < pads.Count; i++)
            {
                var p = pads[i];
                // (one or two to a clump of leaves, some have none)
                int n = Faceted.H(i, 7110) < 0.22f ? 0 : Faceted.H(i, 7111) < 0.35f ? 2 : 1;
                var key = ((int)MathF.Floor(p.X / cell), (int)MathF.Floor(p.Z / cell));
                for (int k = 0; k < n; k++)
                {
                    if (!cells.TryGetValue(key, out var l)) cells[key] = l = new();
                    float a = Mathf.Tau * Faceted.H(i, 7112 + k), r = (k == 0 ? 0.12f : 0.75f) * p.W, size = (0.24f + 0.12f * Faceted.H(i, 7114 + k)) * p.W;
                    var at = new Vector3(p.X + Mathf.Cos(a) * r, p.Y + 0.012f, p.Z + Mathf.Sin(a) * r);
                    var tint = Faceted.H(i, 7116 + k) < 0.4f ? new Color(1f, 1f, 1f) : new Color(1f, 0.9f, 0.93f);
                    l.Add((new Transform3D(new Basis(Vector3.Up, a * 3f).Scaled(Vector3.One * size), at - new Vector3((key.Item1 + 0.5f) * cell, 0f, (key.Item2 + 0.5f) * cell)), tint, Faceted.H(i, 7118 + k)));
                    smalls++;
                }
            }
            if (smalls == 0) return;
            var mesh = LilyMeshes.Flower(great: false);
            foreach (var (key, l) in cells)
            {
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = l.Count };
                for (int i = 0; i < l.Count; i++) { mm.SetInstanceTransform(i, l[i].T); mm.SetInstanceColor(i, l[i].C); mm.SetInstanceCustomData(i, new Color(l[i].Late, 0f, 0f, 0f)); }
                AddChild(new MultiMeshInstance3D { Name = $"Lilies{key.Item1}_{key.Item2}", Multimesh = mm, MaterialOverride = petals, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3((key.Item1 + 0.5f) * cell, 0f, (key.Item2 + 0.5f) * cell), VisibilityRangeEnd = 140f + cell * 0.5f });
            }
        }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            clock += dt;
            var t = world.Time;
            float now = LilyNight.Hours(t.Day, t.Hour);
            if (now != hours) { hours = now; petals.SetShaderParameter(Names.Of("hours"), hours); }
            if (Grove == null) return;
            Witness(dt);
            if (Sight.Blind) return;
            var cam = world.Cam?.Camera;
            var middle = new Vector3(Grove.At.X, Grove.Water, Grove.At.Z);
            float away = cam == null ? float.MaxValue : cam.GlobalPosition.DistanceTo(middle);
            bool tonight = LilyNight.Tonight(t.Day, t.Hour);
            if (!tonight || away > Near * 1.3f)
            {
                if (elves[0] != null) for (int i = 0; i < elves.Length; i++) { elves[i]?.QueueFree(); elves[i] = null; baking = null; }
                light.Visible = motes.Node.Visible = false;
                if (sound.Playing) sound.Stop();
                return;
            }
            if (away > Near) { if (elves[0] == null) return; }
            else
            {
                waltz ??= Task.Run(Make);
                // (one every few frames, long before they are due)
                sinceBuilt += dt;
                int next = Array.IndexOf(elves, null);
                if (next >= 0 && sinceBuilt > 0.1f)
                {
                    baking ??= CharacterRig.Bake(LilyElves.Look(next));
                    if (baking.IsCompleted)
                    {
                        sinceBuilt = 0f;
                        elves[next] = LilyElves.New(next, baking.IsCompletedSuccessfully ? baking.Result : null);
                        baking = null;
                        AddChild(elves[next]);
                    }
                }
            }

            float open = LilyNight.Open(hours, 0.4f);
            light.Visible = open > 0.01f;
            light.LightEnergy = open * (0.95f + 0.1f * Mathf.Sin(clock * 1.3f));
            for (int k = 0; k < elves.Length; k++)
            {
                if (elves[k] == null) continue;
                var (at, yaw, size, m) = Place(k, hours);
                elves[k].Show(at, yaw, size, m, clock, k);
            }
            motes.Node.Visible = open > 0.01f;
            if (open > 0.01f) Motes(open, cam.GlobalPosition);
            Play(dt, away);
        }

        /// <summary>Elf k at an hour: where its feet are, the way it faces, its size, and the moment of the dance.</summary>
        (Vector3 At, float Yaw, float Size, ElfMoment M) Place(int k, float at)
        {
            var g = Grove;
            var m = LilyNight.At(at, k, LilyGrove.Ring);
            bool lead = k >= LilyGrove.Ring;
            var from = g.Lilies[m.From]; var to = g.Lilies[m.To];
            float lily = Mathf.Lerp(from.Size, to.Size, m.Fly);
            Vector3 p; float along = 0f;
            if (lead) p = Of(from);
            else
            {
                float a0 = ringAngle[m.From], a1 = ringAngle[m.To], turn = Mathf.Wrap(a1 - a0, -Mathf.Pi, Mathf.Pi), a = a0 + turn * m.Fly;
                // (out a little on the way, clear of the petals between)
                float r = Mathf.Lerp(ringR[m.From], ringR[m.To], m.Fly) + 0.35f * Mathf.Sin(Mathf.Pi * m.Fly);
                p = new Vector3(g.At.X + Mathf.Cos(a) * r, g.Water + Float, g.At.Z + Mathf.Sin(a) * r);
                var way = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * Mathf.Sign(turn);
                along = Mathf.Atan2(-way.X, -way.Y);
            }
            p.Y += LilyMeshes.HeartTop * lily - 0.12f * (1f - m.Out) + m.High;
            float face = Mathf.Atan2(-(g.Bank.X - p.X), -(g.Bank.Z - p.Z));
            float fly = lead ? 0f : Mathf.SmoothStep(0f, 0.16f, m.Fly) * (1f - Mathf.SmoothStep(0.84f, 1f, m.Fly));
            return (p, Mathf.LerpAngle(face, along, fly) + m.Turn, lead ? LilyElves.LeadSize : LilyElves.Size, m);
        }

        /// <summary>Motes that rise from the open flowers, and dust off the elves' wings: each a function of the clock.</summary>
        void Motes(float open, Vector3 eye)
        {
            Color gold = Palette.Hex("#ffe9a8"), rose = Palette.Hex("#ffc9dc"), pale = Palette.Hex("#f4fbff");
            float Far(Vector3 p) => Mathf.Clamp(p.DistanceTo(eye) / 14f, 1f, 5f);
            for (int i = 0; i < Rising; i++)
            {
                float t = clock / (4f + 4f * Faceted.H(i, 7200)) + Faceted.H(i, 7201);
                int n = (int)t; float f = t - n;
                float H(int q) => Faceted.H(i * 131 + n * 7, 7210 + q);
                var l = Grove.Lilies[i % Grove.Lilies.Count];
                float a = H(0) * Mathf.Tau + f * (i % 2 == 0 ? 2f : -2f), r = l.Size * (0.1f + 0.5f * H(1)) + 0.4f * f;
                var p = Of(l) + new Vector3(Mathf.Cos(a) * r, 0.25f + f * (0.9f + 1.7f * H(2)), Mathf.Sin(a) * r);
                Put(i, p, (0.010f + 0.012f * H(3)) * Far(p), gold.Lerp(rose, H(4)), open * Mathf.Sin(Mathf.Pi * f) * (0.7f + 0.3f * Mathf.Sin(clock * 7f + i)));
            }
            const float life = 1.5f;     // (seconds a grain of dust falls for)
            for (int k = 0; k < elves.Length; k++)
                for (int j = 0; j < Dust; j++)
                {
                    int i = Rising + k * Dust + j;
                    float t = clock / life + j / (float)Dust; int n = (int)t; float f = t - n;
                    var (at, _, size, m) = Place(k, hours - f * life / (60f * world.Time.MinutesPerHour));
                    float shed = m.Out * Mathf.Clamp((m.Flutter - 0.3f) * 2f, 0f, 1f);
                    if (shed <= 0.02f) { motes.Hide(i); continue; }
                    float H(int q) => Faceted.H(i * 71 + n * 13, 7230 + q);
                    var p = at + new Vector3((H(0) - 0.5f) * 0.45f, size * (0.55f + 0.5f * H(1)) - 0.45f * f * f - 0.05f * f, (H(2) - 0.5f) * 0.45f);
                    Put(i, p, (0.009f + 0.012f * H(3)) * Far(p) * (1f - 0.5f * f), pale.Lerp(gold, H(4)), shed * (1f - f));
                }
            motes.Commit();
        }

        void Put(int i, Vector3 at, float size, Color c, float alpha)
        {
            if (alpha < 0.01f) { motes.Hide(i); return; }
            motes.Set(i, new Transform3D(new Basis(Vector3.Up, clock * 2f + i).Scaled(new Vector3(size, size * 1.5f, size)), at), new Color(c, Mathf.Min(1f, alpha)), default);
        }

        static AudioStreamWav Make()
        {
            var s = MoonWaltz.Render();
            var data = new byte[s.Length * 2];
            for (int i = 0; i < s.Length; i++)
            {
                short v = (short)Math.Clamp((int)MathF.Round(s[i] * 32767f), short.MinValue, short.MaxValue);
                data[2 * i] = (byte)(v & 0xff); data[2 * i + 1] = (byte)((v >> 8) & 0xff);
            }
            return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = MoonWaltz.Rate, Stereo = false, Data = data, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = s.Length };
        }

        /// <summary>The waltz, in step with the dance: it is set right when the two have come apart (a player who comes in the middle,
        /// a clock that was moved on).</summary>
        void Play(float dt, float away)
        {
            float loud = LilyNight.Music(hours);
            if (loud <= 0f || away > Reach || waltz is not { IsCompletedSuccessfully: true }) { if (sound.Playing) sound.Stop(); return; }
            float at = Mathf.PosMod(LilyNight.Seconds(hours), LilyNight.RoundSeconds);
            sound.VolumeDb = Volume + Mathf.LinearToDb(loud);
            if (!sound.Playing) { sound.Stream = waltz.Result; sound.Play(at); sinceSync = 0f; return; }
            sinceSync += dt;
            if (sinceSync < 2f || Mathf.Abs(world.Time.MinutesPerHour - 1f) > 0.01f || world.Time.Frozen) return;
            sinceSync = 0f;
            float off = Mathf.Wrap(sound.GetPlaybackPosition() - at, -LilyNight.RoundSeconds * 0.5f, LilyNight.RoundSeconds * 0.5f);
            if (Mathf.Abs(off) > 0.3f) sound.Seek(at);
        }

        /// <summary>Whoever stands by for a few seconds while they dance has seen them.</summary>
        void Witness(float dt)
        {
            if (!LilyNight.Dancing(hours) || world.Player == null) { watched = 0f; return; }
            var p = world.Player.Here;
            if (new P2(p.X - Grove.At.X, p.Z - Grove.At.Z).Length > Seen) return;
            float before = watched;
            watched += dt;
            if (before < 4f && watched >= 4f) world.Feature<JournalFeature>()?.Deed("moon_dance");
        }

        // ---- MCP

        public string StateKey => "moon";

        public JsonNode McpState()
        {
            var t = world.Time;
            return new JsonObject
            {
                ["phase"] = Moon.Name(Moon.Phase(t.Day, t.Hour)), ["nights_till_full"] = Moon.TillFull(t.Day, t.Hour),
                ["lilies"] = LilyNight.Dancing(hours) ? "the elves dance" : LilyNight.Open(hours, 0f) > 0f ? "open" : "shut",
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("moon", "The moon and the water lilies of Mirror Lake (for tests): the phase, how many nights till it is full, where the great lilies grow, how far they are open, " +
                "what each elf does. phase: moves the clock on to the next night with that moon (0 new, 2 first quarter, 4 full, 6 last), at hour (default 23.9; hours before noon are the morning after). " +
                "look: only the sky's moon, whatever the day (-1 gives it back). go: stands the player on the bank before the lilies. open: holds every lily open so far (0..1; -1 gives them back to the night).", S.Object(
                    ("phase", S.Int("the next night with this phase (0..7)", 0, 7)), ("hour", S.Num("the hour of that night", 0, 24)), ("look", S.Int("force how the moon looks", -1, 7)),
                    ("go", S.Bool("to the bank")), ("open", S.Num("how far the lilies are open", -1, 1))), async (c, a) =>
                {
                    var t = c.W.Time;
                    if (a.OptNum("look") is double look) { t.MoonForce = (int)look; t.PushSkyNow(); }
                    if (a.OptNum("open") is double op) petals.SetShaderParameter(Names.Of("force"), (float)op);
                    if (a.OptNum("phase") is double ph)
                    {
                        float hour = Mathf.PosMod((float)(a.OptNum("hour") ?? 23.9), 24f);
                        int day = hour < 12f ? t.Day + (hour < t.Hour ? 1 : 0) : t.Day + (hour < t.Hour ? 1 : 0);
                        while (Moon.Phase(day, hour) != (int)ph) day++;
                        t.Day = day; t.SetHour(hour);
                    }
                    else if (a.OptNum("hour") is double h) t.SetHour((float)h);
                    if (a.Bool("go", false) && Grove != null)
                    {
                        float yaw = Mathf.Atan2(Grove.ToBank.X, Grove.ToBank.Z);
                        c.W.Player.Teleport(c.W.Terrain.OnGround(Grove.Bank.X, Grove.Bank.Z) + Vector3.Up * 0.1f, yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.25f; c.W.Cam.Snap();
                        await c.Frames(4);
                    }
                    await c.Frames(2);
                    var o = (JsonObject)McpState();
                    o["day"] = t.Day; o["clock"] = t.Clock; o["lit"] = Math.Round(t.MoonLit, 2); o["small_lilies"] = smalls;
                    if (Grove == null) return McpToolResult.Json(o);
                    o["grove"] = new JsonArray(Math.Round(Grove.At.X, 1), Math.Round(Grove.At.Z, 1)); o["bank"] = new JsonArray(Math.Round(Grove.Bank.X, 1), Math.Round(Grove.Bank.Z, 1));
                    o["water"] = Math.Round(Grove.Water, 2); o["open"] = Math.Round(LilyNight.Open(hours, 0.5f), 2); o["hours"] = Math.Round(hours, 3);
                    o["dance"] = new JsonObject { ["from"] = Math.Round(LilyNight.Dance, 2), ["to"] = Math.Round(LilyNight.Bow, 2), ["over"] = Math.Round(LilyNight.End, 2) };
                    o["music"] = sound?.Playing == true ? Math.Round(sound.GetPlaybackPosition(), 2) : null;
                    var list = new JsonArray();
                    for (int k = 0; k < elves.Length; k++)
                        if (elves[k] is { } e) list.Add(new JsonObject { ["at"] = McpCtx.V3(e.Position), ["out"] = e.Visible, ["built_ms"] = Math.Round(e.Rig.LastBuildMs, 1), ["vertices"] = e.Rig.LastVertexCount });
                    o["elves"] = list;
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
