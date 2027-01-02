// A debug view of the character parts: run with --character-gallery[=filter] and characters are lined up on a flat
// stage on the north road (--character-gallery-at=x,z moves it), each look from every view side by side, labelled, with
// the camera held on them for a few seconds (then free for MCP camera_set).
//   filter: all (default: a bit of everything), hair, hats (each over a different hairstyle), outfits, eyes, brows,
//           mouths, noses, extras, skin, random[:count], poses (rigs walking / running in place, jumping, emotes, sitting,
//           riding, swimming in a pool of water, climbing out); add ":id+id" for a few (e.g. hair:bob+long,
//           poses:walk+ride_armor, poses:tread+swim+crawl, poses:trance)
//           dwarves (Emberhold's folk, a trade each; dwarves:poses, dwarves:random)
//           mermaids (tails, tops and headpieces hanging over the stage; mermaids:poses)
//   --character-gallery-views=front,34,side,back   (default front,34)
//   --character-gallery-cols=N                       (looks per row, default 5; 9 with one view)
//   --character-gallery-zoom=k, -focus=y, -pan=x   (close-ups: 1/k of the width, aimed y m above the stage)
//   --character-gallery-height=M                     (the stage's height above the ground, default 0.25)
// It prints each look's vertex count and build time (the best of --character-gallery-bench=N builds, default 3);
// HW_RIG_PROFILE=1 also prints where each build's time goes.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;

namespace Hearthwick.Characters
{
    [GameFeature("character_gallery", 901)]
    public sealed partial class CharacterGallery : Node3D, IGameFeature
    {
        GameWorld world;
        bool active;
        Vector3 camFrom, camTo;

        /// <summary>A look to line up; Water puts it in a pool with the surface that high above the stage (swim poses).</summary>
        sealed record Item(string Label, Appearance Look, Action<CharacterRig> Setup = null, float Water = 0f, float Lift = 0f);

        static Appearance Base(int i = 0)
        {
            var a = new Appearance
            {
                Name = "Model", Skin = 1, Hair = "bob", HairColor = 2, Eyes = "ovals", EyeColor = 0, Brows = "soft", Mouth = "smile", Nose = "none",
                Blush = true, Outfit = "tunic", OutfitColor = 6, OutfitColor2 = 10, PantsColor = 13, ShoeColor = 12, Hat = "none", Extra = "none",
            };
            int[] skins = { 1, 0, 2, 3, 4, 5 };
            int[] hairs = { 2, 0, 3, 1, 4, 6, 5, 7, 9 };
            int[] fabrics = { 6, 0, 4, 7, 1, 5, 8, 3, 2, 14, 12, 15 };
            a.Skin = skins[i % skins.Length];
            a.HairColor = hairs[i % hairs.Length];
            a.OutfitColor = fabrics[i % fabrics.Length];
            a.OutfitColor2 = new[] { 10, 11, 12, 2, 13 }[i % 5];
            return a;
        }

        static List<Item> Items(string filter)
        {
            string cat = filter, ids = null;
            int colon = filter.IndexOf(':');
            if (colon >= 0) { cat = filter[..colon]; ids = filter[(colon + 1)..]; }
            var want = ids?.Split('+', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
            bool Pick(string id) => want == null || want.Contains(id);
            var l = new List<Item>();
            int i = 0;
            switch (cat)
            {
                case "hair":
                    foreach (var p in CharacterParts.Hair.All) if (Pick(p.Id)) { var a = Base(i++); a.Hair = p.Id; l.Add(new Item(p.Name, a)); }
                    break;
                case "hats":
                {
                    // each hat over a different hairstyle (hats must fit over every one)
                    var hairs = new[] { "long", "ponytail", "bun", "spiky", "curly", "short", "pigtails", "bob", "braid", "wavy", "bowl", "tonsure" };
                    foreach (var p in CharacterParts.Hats.All)
                        if (Pick(p.Id)) { var a = Base(i); a.Hat = p.Id; a.Hair = hairs[i % hairs.Length]; a.HatColor = new[] { 0, 6, 4, 7, 13, 5, 8 }[i % 7]; i++; l.Add(new Item(p.Name, a)); }
                }
                    break;
                case "outfits":
                    foreach (var p in CharacterParts.Outfits.All) if (Pick(p.Id)) { var a = Base(i++); a.Outfit = p.Id; a.Hair = new[] { "short", "bob", "ponytail", "long", "bun" }[i % 5]; l.Add(new Item(p.Name, a)); }
                    break;
                case "eyes":
                    foreach (var p in CharacterParts.Eyes.All) if (Pick(p.Id)) { var a = Base(i); a.Eyes = p.Id; a.EyeColor = i % Palette.Eyes.Length; i++; l.Add(new Item(p.Name, a)); }
                    break;
                case "brows":
                    foreach (var p in CharacterParts.Brows.All) if (Pick(p.Id)) { var a = Base(i++); a.Brows = p.Id; l.Add(new Item(p.Name, a)); }
                    break;
                case "mouths":
                    foreach (var p in CharacterParts.Mouths.All) if (Pick(p.Id)) { var a = Base(i++); a.Mouth = p.Id; l.Add(new Item(p.Name, a)); }
                    break;
                case "noses":
                    foreach (var p in CharacterParts.Noses.All) if (Pick(p.Id)) { var a = Base(i++); a.Nose = p.Id; l.Add(new Item(p.Name, a)); }
                    break;
                case "extras":
                    foreach (var p in CharacterParts.Extras.All) if (Pick(p.Id)) { var a = Base(i++); a.Extra = p.Id; a.ExtraColor = new[] { 0, 6, 4, 7, 1 }[i % 5]; l.Add(new Item(p.Name, a)); }
                    break;
                case "skin":
                    for (int s = 0; s < Palette.Skin.Length; s++) { var a = Base(s); a.Skin = s; l.Add(new Item("skin " + s, a)); }
                    break;
                case "random":
                {
                    int n = 12;
                    if (ids != null && int.TryParse(ids, out int nn)) n = nn;
                    for (int k = 0; k < n; k++) { var a = Appearance.Random(new Random(1000 + k)); l.Add(new Item(a.Name, a)); }
                    break;
                }
                case "mermaids":
                {
                    // every tail, pattern, top and headpiece once round (mermaids:tails, :poses), hanging as in water
                    static void Hang(CharacterRig r) { r.SetMermaid(true); r.Grounded = false; r.Swimming = true; r.WaterLine = 9f; }
                    string[] tails = CharacterParts.Tails.Ids, pats = CharacterParts.TailPatterns.Ids, tops = CharacterParts.MerTops.Ids, heads = CharacterParts.MerHeads.Ids;
                    string[] hairs = { "long", "wavy", "bob", "ponytail", "braid", "curly", "short" };
                    if (ids == "poses")
                    {
                        foreach (var (name, setup) in new (string, Action<CharacterRig>)[]
                        {
                            ("still", r => { }), ("swim", r => r.Speed = 4.5f), ("race", r => r.Speed = 7.5f), ("up", r => { r.Speed = 4.5f; r.VerticalSpeed = 3f; }),
                            ("on the floor", r => r.TailRoom = 0f), ("leap", r => { r.Swimming = false; r.Speed = 4f; r.VerticalSpeed = 2f; }),
                        })
                        { var a = Base(i++); a.Hair = hairs[i % hairs.Length]; l.Add(new Item(name, a, r => { Hang(r); r.SwimSpeed = 4.5f; setup(r); }, Lift: name == "on the floor" ? 0f : 1f)); }
                        break;
                    }
                    for (int k = ids == "b" ? 4 : 0; k < (ids == "a" ? 4 : 8); k++)
                    {
                        var a = Base(i++);
                        a.RandomTail(new Random(40 + k));
                        a.Tail = tails[k % tails.Length]; a.TailPattern = pats[(k + k / 4) % pats.Length]; a.MerTop = tops[k % tops.Length]; a.MerHead = heads[(k + 1) % heads.Length];
                        a.Hair = hairs[k % hairs.Length];
                        l.Add(new Item($"{a.Tail} {a.TailPattern} {a.MerTop} {a.MerHead}", a, Hang, Lift: 1f));
                    }
                    break;
                }
                case "dwarves":
                {
                    // the folk of Emberhold: each trade, a man and a woman; dwarves:poses (what they do), dwarves:random
                    var dice = new Random(5);
                    if (ids == "poses")
                    {
                        void Do(string label, string trade, bool w, Action<CharacterRig> set) => l.Add(new Item(label, CharacterParts.RandomDwarf(dice, trade, w), set));
                        Do("walk", "smith", false, r => { r.Grounded = true; r.Speed = 1.4f; }); Do("run", "brewer", true, r => { r.Grounded = true; r.Speed = 5f; }); Do("cliff", "miner", false, r => r.Pose = RigPose.Cliff);
                        Do("sit", "elder", false, r => r.Pose = RigPose.Sit); Do("ride", "warden", true, r => r.Pose = RigPose.Ride); Do("carry", "baker", true, r => r.Pose = RigPose.Guitar);
                        break;
                    }
                    if (ids == "random") { for (int k = 0; k < 10; k++) { var look = CharacterParts.RandomDwarf(dice); l.Add(new Item(look.Name, look)); } break; }
                    foreach (var t in CharacterParts.TradeIds) foreach (bool w in new[] { false, true })
                    {
                        var look = CharacterParts.RandomDwarf(new Random(3), t, w);
                        if (Pick(t)) l.Add(new Item($"{t} {(w ? "f" : "m")}", look));
                    }
                    break;
                }
                case "elves":
                {
                    // the elves of the water lilies, and what they dance (elves:dance)
                    if (ids == "dance")
                    {
                        for (int k = 0; k < 10; k++)
                        {
                            float at = Hearthwick.Moonlight.Model.LilyNight.Dance + (1.3f + k * 2.75f) / 60f;
                            l.Add(new Item($"{k * 2.75f + 1.3f:0.0} s", Hearthwick.Moonlight.LilyElves.Look(k), r => { r.Pose = RigPose.Dance; r.Dance = Hearthwick.Moonlight.Model.LilyNight.At(at, 1, 6).Pose; Hearthwick.Moonlight.LilyElves.AddWings(r); }));
                        }
                        break;
                    }
                    for (int k = 0; k < 7; k++) l.Add(new Item("elf " + k, Hearthwick.Moonlight.LilyElves.Look(k), r => Hearthwick.Moonlight.LilyElves.AddWings(r)));
                    break;
                }
                case "poses":
                {
                    var poses = new (string name, string outfit, string hair, string extra, Action<CharacterRig> setup)[]
                    {
                        ("stand", "tunic", "bob", "none", r => { }), ("walk", "tunic", "short", "satchel", r => r.Speed = 2.2f),
                        ("run", "vest", "ponytail", "none", r => r.Speed = 6f), ("sprint", "farmer", "spiky", "none", r => r.Speed = 8.2f),
                        ("jump", "farmer", "bun", "none", r => { r.Grounded = false; r.VerticalSpeed = 2f; }),
                        ("walk dress", "dress", "long", "cape", r => r.Speed = 2.2f), ("run robe", "robe", "short", "none", r => r.Speed = 6f),
                        ("wave", "tunic", "pigtails", "none", r => r.Pose = RigPose.Wave), ("cheer", "apron", "braid", "none", r => r.Pose = RigPose.Cheer),
                        ("hammer", "smith", "short", "none", r => r.Pose = RigPose.Hammer), ("offer", "tunic", "bob", "none", r => r.Pose = RigPose.Offer), ("read", "robe", "long", "none", r => r.Pose = RigPose.Read), ("work", "apron", "bun", "none", r => r.Pose = RigPose.Work),
                        ("drink", "vest", "short", "none", r => r.Pose = RigPose.Drink), ("water", "dress", "bob", "none", r => r.Pose = RigPose.Water), ("reach", "tunic", "braid", "none", r => r.Pose = RigPose.Reach), ("sit", "dress", "bob", "none", r => r.Pose = RigPose.Sit),
                        ("ride", "apron", "ponytail", "cape", r => { r.Pose = RigPose.Ride; r.RideBounce = 0.5f; }), ("ride armor", "armor", "short", "none", r => r.Pose = RigPose.Ride),
                        ("tread", "tunic", "bob", "none", r => Swim(r, 0f)), ("swim", "dress", "long", "cape", r => Swim(r, 2.4f)),
                        ("crawl", "vest", "ponytail", "none", r => Swim(r, 3.8f)), ("climb out", "farmer", "short", "none", r => r.Climb = 0.3f),
                        ("flip", "tunic", "ponytail", "cape", r => { r.Grounded = false; r.VerticalSpeed = 1f; r.Flip = 0.4f; }),
                        ("cliff", "tunic", "short", "none", r => r.Pose = RigPose.Cliff), ("cliff dress", "dress", "long", "cape", r => r.Pose = RigPose.Cliff),
                        ("trance", "robe", "long", "cape", r => r.Pose = RigPose.Trance), ("trance tunic", "tunic", "bob", "none", r => r.Pose = RigPose.Trance),
                        ("touch", "tunic", "bob", "none", r => { r.Pose = RigPose.Touch; r.TouchAt = new Vector3(0.15f, 0.84f, -0.31f); r.TouchGlad = true; }),
                        ("sled", "tunic", "ponytail", "none", r => Sit(r, RigPose.Sled, 0f)), ("sled_hill", "vest", "short", "cape", r => Sit(r, RigPose.Sled, -0.4f)), ("sled_flat", "tunic", "bob", "none", r => Sit(r, RigPose.SledFlat, -0.4f)), ("sled_dress", "dress", "long", "none", r => Sit(r, RigPose.Sled, 0f)),
                        ("bow", "tunic", "ponytail", "none", r => { r.Pose = RigPose.Bow; Hearthwick.Archery.ArcherGear.Show(r); }), ("bow_draw", "vest", "short", "none", r => { r.Pose = RigPose.BowDraw; Hearthwick.Archery.ArcherGear.Show(r); }), ("bow_dress", "dress", "long", "none", r => { r.Pose = RigPose.BowDraw; Hearthwick.Archery.ArcherGear.Show(r); }),
                    };
                    static void Sit(CharacterRig r, RigPose pose, float tilt)
                    {
                        (r.Pose, r.SledTilt) = (pose, new Vector2(tilt, 0f));
                        r.AddChild(new MeshInstance3D { Mesh = Hearthwick.Sledding.SledMeshes.Sled(0).ToMesh(), Rotation = new Vector3(tilt, 0f, 0f) });
                    }
                    static void Swim(CharacterRig r, float speed) { r.Swimming = true; r.WaterLine = Player.PlayerCharacter.FloatDepth; r.Speed = speed; }
                    foreach (var p in poses)
                        if (Pick(p.name.Replace(' ', '_')))
                        {
                            var a = Base(i++);
                            a.Outfit = p.outfit; a.Hair = p.hair; a.Extra = p.extra;
                            bool swim = p.name is "tread" or "swim" or "crawl";
                            l.Add(new Item(p.name, a, p.setup, swim ? Player.PlayerCharacter.FloatDepth : 0f));
                        }
                    break;
                }
                default:
                    foreach (var c in new[] { "hair", "outfits", "hats", "random:9" }) l.AddRange(Items(c).Take(9));
                    break;
            }
            return l;
        }

        public void Init(GameWorld world)
        {
            if (!Args.Has("character-gallery")) return;
            this.world = world;
            string filter = Args.Get("character-gallery", "") ?? "";
            var items = Items(filter.Length == 0 ? "all" : filter);
            if (items.Count == 0) { GD.PrintErr($"[character_gallery] nothing matches '{filter}'"); return; }
            var views = (Args.Get("character-gallery-views", "front,34") ?? "front,34").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(v => v switch { "34" => 35f, "side" => 90f, "back" => 180f, "left34" => -35f, _ => float.TryParse(v, out float d) ? d : 0f })
                .ToArray();
            int nv = views.Length;
            int cols = Math.Max(1, (int)Args.GetFloat("character-gallery-cols", nv > 1 ? 5 : 9));
            cols = Math.Min(cols, items.Count);
            int rows = (items.Count + cols - 1) / cols;
            float dv = items.Any(it => it.Lift > 0f) ? 1.35f : 0.85f; const float gap = 0.45f, dz = 2.4f;
            float itemW = nv * dv + gap;

            var at = (Args.Get("character-gallery-at", "0,-40") ?? "0,-40").Split(',');
            var origin = new Vector2(float.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture));
            float width = cols * itemW, depth = rows * dz;
            // a stage on the north road, the village behind (--character-gallery-height lifts it clear of clutter)
            float y = world.Terrain.HeightAt(origin.X, origin.Y) + Args.GetFloat("character-gallery-height", 0.25f);
            var stage = new MeshBuilder();
            stage.RoundBox(new Vector3(0, -0.1f, depth * 0.5f - dz * 0.5f), new Vector3(width + 1.5f, 0.2f, depth + 1.5f), 0.06f, Palette.Hex("#e9dcc2"));
            var sm = stage.ToInstance("Stage");
            AddChild(sm);
            sm.GlobalPosition = new Vector3(origin.X, y, origin.Y);

            int totalV = 0, maxV = 0; double totalMs = 0, maxMs = 0;
            int bench = Math.Max(1, (int)Args.GetFloat("character-gallery-bench", 3));   // builds per look (the best time is reported)
            for (int i = 0; i < items.Count; i++)
            {
                int col = i % cols, row = i / cols;
                // the camera looks along +z, so +x is screen left: lay columns out right to left
                float cx = origin.X + (cols - 1) * itemW * 0.5f - col * itemW;
                for (int v = 0; v < nv; v++)
                {
                    var pos = new Vector3(cx + ((nv - 1) * 0.5f - v) * dv, y, origin.Y + row * dz);
                    var rig = new CharacterRig { Name = $"Rig{i}_{v}", Still = true };
                    AddChild(rig);
                    rig.Build(items[i].Look);
                    double best = rig.LastBuildMs;
                    if (v == 0)
                        for (int k = 1; k < bench; k++) { rig.Build(items[i].Look); best = Math.Min(best, rig.LastBuildMs); }
                    items[i].Setup?.Invoke(rig);
                    rig.GlobalPosition = pos + Vector3.Up * items[i].Lift;
                    rig.Rotation = new Vector3(0, Mathf.DegToRad(views[v]), 0);
                    if (v == 0)
                    {
                        totalV += rig.LastVertexCount; totalMs += best;
                        maxV = Math.Max(maxV, rig.LastVertexCount); maxMs = Math.Max(maxMs, best);
                        GD.Print($"[character_gallery] {items[i].Label}: {rig.LastVertexCount} vertices, {best:F1} ms");
                    }
                }
                if (items[i].Water > 0f)
                {
                    // a pool of water round the look's views
                    var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/water.gdshader") };
                    mat.SetShaderParameter(Names.Of("noise_tex"), ProcTex.Get("noise"));
                    var pool = new MeshInstance3D { Name = $"Pool{i}", Mesh = new PlaneMesh { Size = new Vector2(nv * dv + 0.3f, 1.8f) }, MaterialOverride = mat };
                    AddChild(pool);
                    pool.GlobalPosition = new Vector3(cx, y + items[i].Water, origin.Y + row * dz);
                }
                var label = new Label3D
                {
                    Text = items[i].Label, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.004f, OutlineSize = 10,
                    Modulate = Colors.White, OutlineModulate = new Color(0, 0, 0, 0.85f), NoDepthTest = true,
                };
                AddChild(label);
                label.GlobalPosition = new Vector3(cx, y + 0.05f, origin.Y + row * dz - 0.5f);
            }
            GD.Print($"[character_gallery] {items.Count} looks: {totalV / items.Count} vertices on average (max {maxV}), build {totalMs / items.Count:F1} ms on average (max {maxMs:F1})");

            // frame the stage from the front (-z), a little above
            float vfov = Mathf.DegToRad(60f), hfov = 2f * Mathf.Atan(Mathf.Tan(vfov * 0.5f) * 16f / 9f);
            float pitch = rows > 1 ? 0.5f : 0.1f;
            float spanW = width, spanH = 1.65f + (rows - 1) * dz * Mathf.Sin(pitch) * 1.1f;
            float dist = Mathf.Max(spanW * 0.5f / Mathf.Tan(hfov * 0.5f), spanH * 0.5f / Mathf.Tan(vfov * 0.5f)) * 1.02f + (rows - 1) * dz * 0.5f * Mathf.Cos(pitch);
            // --character-gallery-zoom=k frames 1/k of the width around --character-gallery-focus=y (metres above the stage)
            float zoom = Mathf.Max(0.2f, Args.GetFloat("character-gallery-zoom", 1f));
            dist /= zoom;
            camTo = new Vector3(origin.X + Args.GetFloat("character-gallery-pan", 0f), y + Args.GetFloat("character-gallery-focus", zoom > 1.5f ? 1.05f : 0.75f), origin.Y + (rows - 1) * dz * 0.5f);
            camFrom = camTo + new Vector3(0, Mathf.Sin(pitch) * dist, -Mathf.Cos(pitch) * dist);
            active = true;
            var timer = new Timer { WaitTime = 0.5, OneShot = true, Autostart = true };
            timer.Timeout += Apply;
            AddChild(timer);
            GameWorld.Current.AfterStart(Apply);
        }

        void Apply()
        {
            if (world?.Cam == null) return;
            world.Cam.Shot(camFrom, camTo);
        }

        double held;

        public override void _Process(double delta)
        {
            // hold the shot while the game settles, then leave the camera free (MCP camera_set, orbiting)
            if (!active || world == null || world.Mode != GameMode.Play) return;
            held += delta;
            if (held < 4.0) Apply();
        }
    }
}
