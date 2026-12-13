// Nerissa's shack on the beach (where: Model/ShackSpot.cs, from the seed; its meshes: ShackMeshes.cs) and Nerissa, who
// keeps it. The first time someone talks to her she tells them where to look for the Crystal of the Sea (which way along
// the beach, and how far), and the place is marked on their map until they have it. With the crystal in the bag she says
// how to use it, and her mirror shows them as a mermaid: the creator's tail tabs (UI/CreatorPanel.cs, OpenTail). Why she
// knows all this, she never quite says. Whoever has been a mermaid hears from her where the sunken places are
// (SeaLife/SeaRuinsFeature.cs), one at a time, the next when that one is found.
//
// She is the same in every game and only talks to the player of this one, so nothing is sent; nothing is saved either:
// having met her is the deed `nerissa` in the player's journal, and the tail is part of their look.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Diving;
using Hearthwick.Diving.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.SeaLife.Model;
using Hearthwick.Shack.Model;
using Hearthwick.UI;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Shack
{
    /// <summary>Nerissa: a character with a name over her head and a speech bubble, who turns to whoever is near.</summary>
    public sealed partial class Nerissa : Node3D, IInteractable
    {
        public const string HerName = "Nerissa";
        public ShackFeature Shack;
        public CharacterRig Rig { get; private set; }
        /// <summary>The way she looks with nobody about (out to sea).</summary>
        public float Rest;
        Label3D bubble;
        float yaw, waveT, bubbleT;
        public bool Speaking => bubbleT > 0f;
        public string Saying => Speaking ? bubble.Text : null;

        /// <summary>Hair and clothes in the sea's colours, and bare feet that are never quite dry.</summary>
        public static Appearance Look() => new()
        {
            Name = HerName, Skin = 2, Hair = "wavy", HairColor = 9, Eyes = "ovals", EyeColor = 1, Brows = "soft", Mouth = "smile", Nose = "none", Blush = true,
            Outfit = "dress", OutfitColor = 5, OutfitColor2 = 10, PantsColor = 10, ShoeColor = 10, Hat = "none", Extra = "necklace", ExtraColor = 11, Height = 1.02f, Build = 0.95f,
            Tail = "veil", TailPattern = "fade", TailColor = 0, TailColor2 = 5, FinColor = 1, MerTop = "shells", MerTopColor = 14, MerHead = "pearls", MerHeadColor = 14,
        };

        public override void _Ready()
        {
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            Rig.Build(Look());
            yaw = Rest;
            Rig.Rotation = new Vector3(0, yaw, 0);
            bubble = new Label3D
            {
                Position = new Vector3(0, 2.3f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40, OutlineSize = 14,
                Modulate = Palette.Hex("#4a2f20"), OutlineModulate = Palette.Hex("#fff8ea"), Visible = false, Width = 720,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, VerticalAlignment = VerticalAlignment.Bottom, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            AddChild(new Label3D
            {
                Text = HerName, Position = new Vector3(0, 1.78f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f, FontSize = 32,
                OutlineSize = 8, Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 9f,
            });
        }

        /// <summary>Says a line (its English template and what goes into it) for as long as it takes to read.</summary>
        public void Say(string template, params string[] args)
        {
            var line = SpokenLine.Unpack(SpokenLine.Pack(null, template, args));
            bubble.Text = line.Shown;
            bubble.Visible = true;
            bubbleT = Mathf.Clamp(1.8f + line.Shown.Length * 0.062f, 3.5f, 16f);
            Events.Emit(Events.Spoke, new Speech(this, HerName, line.English));
        }

        public void Hush() { bubbleT = 0f; if (bubble != null) bubble.Visible = false; }

        public void Wave() { Rig.Pose = RigPose.Wave; waveT = 1.4f; }

        public void Step(float dt, GameWorld w)
        {
            if (bubbleT > 0f && (bubbleT -= dt) <= 0f) bubble.Visible = false;
            if (waveT > 0f && (waveT -= dt) <= 0f) Rig.Pose = RigPose.Normal;
            // (whoever is talking to her first, else whoever is nearest)
            Vector3 at = Speaking ? w.Player.GlobalPosition : SharedWorld.Nearest(w.Player, GlobalPosition, out _).Ground;
            var to = at - GlobalPosition;
            to.Y = 0f;
            float want = to.Length() < (Speaking ? 14f : 7f) && to.Length() > 0.2f ? Mathf.Atan2(-to.X, -to.Z) : Rest;
            yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-dt * 4f));
            Rig.Rotation = new Vector3(0, yaw, 0);
        }

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up;
        public float InteractRadius => 2.5f;
        public string InteractPrompt => Loc.F("Talk to {0}", HerName);
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 1.85f;
        public bool CanInteract(PlayerCharacter p) => p.Riding == null;
        public void Interact(PlayerCharacter p) => Shack.Talk();
    }

    /// <summary>Her mirror: with the crystal, one sees oneself with a tail in it.</summary>
    public sealed partial class SeaMirror : Node3D, IInteractable
    {
        public ShackFeature Shack;
        public Vector3 InteractPoint => GlobalPosition;
        public float InteractRadius => 1.9f;
        public string InteractPrompt => Shack.HasCrystal ? Loc.T("Choose your tail in the mirror") : Loc.T("Look in the mirror");
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 0.5f;
        public void Interact(PlayerCharacter p) => Shack.Look();
    }

    [GameFeature("shack", 338)]
    public sealed partial class ShackFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        /// <summary>Where Nerissa stands, in the shack's frame: on the porch, out of the way of the door.</summary>
        static readonly Vector3 HerSpot = new(-1.2f, ShackSpot.Deck, -2.55f);
        const float Sight = 230f;

        GameWorld world;
        OmniLight3D lantern;
        Nerissa her;
        SeaMirror mirror;
        bool called, explained;
        int chat, idle;

        public ShackSpot Spot { get; private set; }
        public bool HasCrystal => world.Feature<BagFeature>()?.Has(BagItems.SeaCrystal) ?? false;
        bool Wrote(string deed) => world.Feature<JournalFeature>()?.Book.Has(JournalBook.Deed, deed) ?? false;
        /// <summary>Has she told this player where to look?</summary>
        public bool Met => Wrote("nerissa");

        Vector3 At(float x, float y, float z) { var p = Spot.ToWorld(x, z); return new Vector3(p.X, Spot.Ground + y, p.Z); }

        public void Init(GameWorld w)
        {
            world = w;
            Spot = ShackSpot.Get(w.HF);
            if (Spot == null) { GD.PrintErr("[shack] no place for the shack on this coast"); return; }
            var xf = new Transform3D(new Basis(Vector3.Up, Spot.Yaw), new Vector3(Spot.At.X, Spot.Ground, Spot.At.Z));
            AddChild(new MeshInstance3D { Name = "Hut", Mesh = ShackMeshes.Build(Spot.Steps), Transform = xf, VisibilityRangeEnd = 700f });
            Shapes(xf);
            lantern = new OmniLight3D
            {
                Position = xf * (ShackMeshes.LanternAt + new Vector3(-0.15f, 0f, 0.1f)), LightColor = Palette.Hex("#ffd59a"), LightEnergy = 1.5f, OmniRange = 7.5f, Visible = false,
                ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 90f, DistanceFadeLength = 25f,
            };
            AddChild(lantern);
            her = new Nerissa { Name = "Nerissa", Shack = this, Rest = Spot.Yaw, Position = xf * HerSpot };
            AddChild(her);
            w.Interactables.Add(her);
            mirror = new SeaMirror { Name = "Mirror", Shack = this, Position = xf * ShackMeshes.MirrorAt };
            AddChild(mirror);
            w.Interactables.Add(mirror);
        }

        /// <summary>What one walks on and bumps into: the deck, a ramp under the stairs, the three walls, the hull, the posts,
        /// the furniture and Nerissa.</summary>
        void Shapes(Transform3D xf)
        {
            var shapes = new StaticShapes(GetWorld3D());
            const float w = ShackSpot.W, d = ShackSpot.D, porch = ShackSpot.Porch, deck = ShackSpot.Deck, wall = ShackSpot.Wall;
            void Box(Vector3 c, Vector3 size, Basis? turn = null) => shapes.Box(xf * new Transform3D(turn ?? Basis.Identity, c), size);
            void Post(float x, float y, float z, float r, float h) { var p = xf * new Vector3(x, y, z); shapes.Cylinder(p.X, p.Y, p.Z, r, h); }
            float z0 = -d / 2 - porch, z1 = d / 2;
            Box(new(0, deck - 0.6f, (z0 + z1) / 2), new(w + 0.1f, 1.2f, z1 - z0));
            // (the ramp goes on into the sand)
            float run = ShackSpot.StepRun * (Spot.Steps + 3), rise = ShackSpot.StepRise * (Spot.Steps + 3), len = Mathf.Sqrt(run * run + rise * rise), tip = Mathf.Atan2(rise, run);
            var slope = new Basis(Vector3.Right, -tip);
            Box(new Vector3(0, deck - rise / 2, z0 - run / 2) - slope.Y * 0.15f, new(1.6f, 0.3f, len), slope);
            Box(new(0, deck + wall / 2, z1), new(w + 0.1f, wall, 0.14f));
            foreach (int s in new[] { -1, 1 })
            {
                Box(new(s * w / 2, deck + wall / 2, 0), new(0.14f, wall, d));
                Post(s * (w / 2 - 0.02f), deck, z0 + 0.2f, 0.12f, wall);
            }
            // the hull, in three steps up to its keel
            float hz = -porch / 2 + 0.1f;
            Box(new(0, deck + wall + 0.35f, hz - 2.45f), new(5.6f, 0.5f, 0.5f));
            Box(new(0, deck + wall + 0.35f, hz + 2.45f), new(5.6f, 0.5f, 0.5f));
            foreach (int s in new[] { -1, 1 }) Box(new(0, deck + wall + 0.9f, hz + s * 1.55f), new(6.2f, 0.5f, 1.4f));
            Box(new(0, deck + wall + 1.3f, hz), new(6.8f, 0.3f, 1.8f));
            Box(new(0, deck + 0.4f, z1 - 0.32f), new(1.5f, 0.8f, 0.5f));                       // the dresser
            Post(ShackMeshes.TubAt.X, deck, ShackMeshes.TubAt.Z, ShackMeshes.TubR, ShackMeshes.TubH);
            Box(new(ShackMeshes.TubAt.X + ShackMeshes.TubR + 0.22f, deck + 0.18f, ShackMeshes.TubAt.Z + 0.3f), new(0.36f, 0.36f, 0.32f));
            Box(new(w / 2 - 0.2f, deck + 1.2f, 0.55f), new(0.28f, 0.7f, 1.2f));                // the shelves
            Vector3 a = new(-w / 2 + 0.1f, 0, 0.1f), c = new(-0.95f, 0, z1 - 0.1f);             // the hammock
            Box((a + c) / 2 + Vector3.Up * (deck + 0.85f), new(0.7f, 0.5f, (c - a).Length()), new Basis(Vector3.Up, Mathf.Atan2(c.X - a.X, c.Z - a.Z)));
            Post(HerSpot.X, HerSpot.Y, HerSpot.Z, 0.28f, 1.5f);
        }

        public void NewGame() { called = explained = false; chat = idle = 0; her?.Hush(); }
        public void Load(JsonNode data) => NewGame();

        public void Tick(double delta)
        {
            if (Spot == null) return;
            float dt = (float)delta;
            var p = world.Player;
            float far = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition.DistanceTo(her.GlobalPosition) : 0f;
            bool show = far < Sight;
            if (her.Visible != show) her.Visible = show;
            her.Rig.Animate = far < 100f;
            lantern.Visible = show && world.Time.Night > 0.3f;
            if (!show) return;
            her.Step(dt, world);
            // someone new comes walking up the beach
            if (!called && world.Mode == GameMode.Play && !Met && !SharedWorld.LocalAbsent && p.GlobalPosition.DistanceTo(her.GlobalPosition) < 11f)
            {
                called = true;
                her.Wave();
                her.Say(Loc.N("Yoo-hoo! You there, with the dry feet! Come up here a moment."));
            }
        }

        // ---------------------------------------------------------------- what she says

        /// <summary>Where the crystal is, from her stairs: which way along the beach, and about how far.</summary>
        (string Template, string Far) Hint()
        {
            var c = CrystalSpot.Get(world.HF);
            if (c == null) return (Loc.N("The sea has something for you, I'm sure of it. I just can't tell you where."), null);
            float dx = c.Beach.X - Spot.Foot.X, far = (c.Beach - Spot.Foot).Length;
            string template = far < 40f ? Loc.N("The sea has plans for you, I can tell. She keeps a crystal right off this beach, about {0} metres out. Where the water twinkles, dive. One good breath will do.")
                : dx < 0f ? Loc.N("The sea has plans for you, I can tell. She keeps a crystal down there: follow the beach west for about {0} metres. Where the water twinkles, dive. One good breath will do.")
                : Loc.N("The sea has plans for you, I can tell. She keeps a crystal down there: follow the beach east for about {0} metres. Where the water twinkles, dive. One good breath will do.");
            float metres = far < 40f ? (c.At - c.Beach).Length : far;
            return (template, (Math.Max(1, (int)MathF.Round(metres / 10f)) * 10).ToString());
        }

        static readonly string[] Waiting =
        {
            Loc.N("It's best seen at night. Or from a boat. Boats are fine things, as long as they stay the right way up."),
            Loc.N("Kick hard, go straight down, and don't stop to look at the fish. They love being looked at, they'll keep you for hours."),
            Loc.N("Me, fetch it? Oh no. It has to be found by someone with legs. Those are the rules. I didn't make them, my grandmother did."),
        };

        static readonly string[] Friendly =
        {
            Loc.N("The tub? Oh, just... for my feet. They get so dry up here."),
            Loc.N("I've lived by the sea all my life. By it, in it. You know how people say that."),
            Loc.N("If you swim out to the big drop, give my regards to the dolphins. They know who I am."),
            Loc.N("There's a town's worth of old stones down there. My mother says the windows were lovely."),
            Loc.N("Salt is so good for the scales. Scalp! I said scalp."),
            Loc.N("You can turn back whenever you like. Most people do. I did, for the sunsets."),
        };

        public void Talk()
        {
            if (Spot == null) return;
            if (!HasCrystal)
            {
                if (!Met)
                {
                    world.Feature<JournalFeature>()?.Deed("nerissa");
                    world.Toast(Loc.T("Marked on your map: where Nerissa saw the sea twinkle"));
                    chat = 0;
                }
                // (the hint comes first, and again every other time)
                if (chat % 2 == 0) { var (t, far) = Hint(); if (far != null) her.Say(t, far); else her.Say(t); }
                else her.Say(Waiting[chat / 2 % Waiting.Length]);
                chat++;
                return;
            }
            if (!explained && !Wrote("mermaid"))
            {
                explained = true;
                if (!Met) world.Feature<JournalFeature>()?.Deed("nerissa");
                her.Wave();
                her.Say(Loc.N("You found her! Listen. Swim out until your feet don't touch the bottom, and press {0}. Once more to turn back. And do look in my mirror first: you'll want to choose your tail."), GameInput.KeyName(MermaidFeature.Action));
                chat = 0;
                return;
            }
            // (where to go next comes first, and again every other time)
            if (Wrote("mermaid") && world.Feature<SeaRuinsFeature>() is SeaRuinsFeature ruins && ruins.ToTell(Spot.Foot) is SeaPlace lies && (ruins.Tell(lies) is bool news && news || chat % 2 == 0))
            {
                if (news) world.Toast(Loc.T("Marked on your map: where Nerissa says something lies"));
                her.Say(Tale(lies), Tens(MathF.Abs(lies.At.X - Spot.Foot.X)), Tens(MathF.Max(0f, lies.At.Z - WorldLayout.CoastZ(lies.At.X))));
                chat = 1;
                return;
            }
            chat++;
            her.Say(Friendly[idle++ % Friendly.Length]);
        }

        static string Tens(float metres) => (Math.Max(1, (int)MathF.Round(metres / 10f)) * 10).ToString();

        /// <summary>What she says about a sunken place: {0} metres along the beach, {1} out to sea.</summary>
        string Tale(SeaPlace p)
        {
            bool west = p.At.X < Spot.Foot.X;
            return p.Kind switch
            {
                SeaPlaceKind.Wreck => west ? Loc.N("Have you been to the Marigold? A pretty little ship, she only wanted a rest. {0} metres west along the beach, then {1} straight out. Mind the mast.")
                    : Loc.N("Have you been to the Marigold? A pretty little ship, she only wanted a rest. {0} metres east along the beach, then {1} straight out. Mind the mast."),
                SeaPlaceKind.DeepWreck => west ? Loc.N("The Grey Heron broke in two, poor thing, and her captain never came back for his chest. {0} metres west, then {1} out. She lies deep.")
                    : Loc.N("The Grey Heron broke in two, poor thing, and her captain never came back for his chest. {0} metres east, then {1} out. She lies deep."),
                SeaPlaceKind.Town => west ? Loc.N("Underholm! {0} metres west and {1} out, and then down. If you get lost, wait for the chapel's bell and follow it. I learned to swim there. To walk. I said walk.")
                    : Loc.N("Underholm! {0} metres east and {1} out, and then down. If you get lost, wait for the chapel's bell and follow it. I learned to swim there. To walk. I said walk."),
                SeaPlaceKind.Lighthouse => west ? Loc.N("There's a lighthouse that forgot to stay above the water. {0} metres west, {1} out. Go in at the door and swim up the stairs, it's quicker than climbing them.")
                    : Loc.N("There's a lighthouse that forgot to stay above the water. {0} metres east, {1} out. Go in at the door and swim up the stairs, it's quicker than climbing them."),
                _ => west ? Loc.N("Now the best one. {0} metres west and {1} out the sea floor drops away. Go all the way down into the dark, until it isn't dark any more.")
                    : Loc.N("Now the best one. {0} metres east and {1} out the sea floor drops away. Go all the way down into the dark, until it isn't dark any more."),
            };
        }

        /// <summary>Into the mirror: the tail, with the crystal in the bag. Null when it opens, or why not.</summary>
        public string Look()
        {
            if (Spot == null) return "there is no shack in this world";
            if (!HasCrystal)
            {
                her.Say(Loc.N("That one only shows what the sea sees. Bring me something of hers first, and look again."));
                return "only with the Crystal of the Sea";
            }
            if (AgentMode.Active || UiRoot.Instance?.Creator is not CreatorPanel creator)
            {
                // (the creator is for the eye)
                her.Say("Tell me what you want to look like: player_appearance with tail, tail_pattern, tail_color, tail_color2, fin_color, mer_top, mer_head.");
                return null;
            }
            her.Hush();
            world.SetMode(GameMode.Creator);
            creator.OpenTail(world.Player.Appearance, look =>
            {
                var p = world.Player;
                bool changed = look.Differences(p.Appearance) > 0;
                if (changed) p.SetAppearance(look);
                world.SetMode(GameMode.Play);
                SaveSystem.Save(world);
                if (changed) her.Say(Loc.N("Oh, that suits you! The tide will be jealous."));
            }, () => world.SetMode(GameMode.Play));
            return null;
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Spot == null || !Met) yield break;
            yield return new MapMark(new Vector3(Spot.At.X, Spot.Ground, Spot.At.Z), Loc.T("Nerissa's shack"), "shack", MapSign.House);
            if (!HasCrystal && CrystalSpot.Get(w.HF) is CrystalSpot c)
                yield return new MapMark(new Vector3(c.Beach.X, 0f, c.Beach.Z), null, "crystal_hint", MapSign.Twinkle);
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "shack";
        public JsonNode McpState() => Spot == null ? null : new JsonObject
        {
            ["at"] = new JsonArray(Math.Round(Spot.At.X, 1), Math.Round(Spot.At.Z, 1)), ["distance"] = Math.Round(world.Player.GlobalPosition.DistanceTo(her.GlobalPosition), 1),
            ["met"] = Met, ["has_crystal"] = HasCrystal, ["saying"] = her.Saying,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("shack", "Nerissa's shack on the beach (for tests): where it is, whether the player has met her, what she is saying. go: 'beach' stands the " +
                "player at the foot of the stairs, 'porch' in front of Nerissa, 'mirror' inside before the mirror, facing it. talk: talks to her, as the " +
                "interact key does. mirror: looks into it (with the crystal in the bag the creator opens on the tail: see ui_list, ui_click).", S.Object(
                    ("go", S.Str("where to put the player", "beach", "porch", "mirror")), ("talk", S.Bool("Talk to Nerissa.")), ("mirror", S.Bool("Look into the mirror."))), async (c, a) =>
                {
                    if (Spot == null) return McpToolResult.Json(new JsonObject { ["found"] = false });
                    var p = c.W.Player;
                    string go = a.Str("go", ""), problem = null;
                    if (go != "")
                    {
                        var at = go == "porch" ? At(HerSpot.X + 1.35f, ShackSpot.Deck + 0.1f, HerSpot.Z - 0.2f) : go == "mirror" ? At(0f, ShackSpot.Deck + 0.1f, 0.75f)
                            : c.W.Terrain.OnGround(Spot.Foot.X, Spot.Foot.Z) + Vector3.Up * 0.1f;
                        float yaw = go == "porch" ? Spot.Yaw + Mathf.Pi / 2f : Spot.Yaw + Mathf.Pi;
                        p.Teleport(at, yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.25f; c.W.Cam.Snap();
                        await c.Frames(6);
                    }
                    if (a.Bool("talk", false)) { Talk(); await c.Frames(2); }
                    if (a.Bool("mirror", false)) { problem = Look(); await c.Frames(4); }
                    var s = (JsonObject)McpState();
                    s["found"] = true; s["yaw_deg"] = Math.Round(Mathf.RadToDeg(Spot.Yaw)); s["steps"] = Spot.Steps; s["ground"] = Math.Round(Spot.Ground, 2);
                    s["foot"] = new JsonArray(Math.Round(Spot.Foot.X, 1), Math.Round(Spot.Foot.Z, 1));
                    s["position"] = McpCtx.V3(p.GlobalPosition); s["in_mirror"] = world.Mode == GameMode.Creator;
                    if (problem != null) s["problem"] = problem;
                    return McpToolResult.Json(s);
                }, mutates: true);
        }
    }
}
