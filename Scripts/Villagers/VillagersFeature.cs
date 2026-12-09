// Villagers: a dozen neighbours in Hearthwick and a handful in every other town, each with their own look, who stroll
// between their plaza and the houses by day, chat when you press E (a speech bubble, a wave) and go home in the evening.
// They walk on their town's waypoints (WorldPlan.Waypoints; no path finding). Far from the player they stop animating.
// In a multiplayer game one game walks them (SharedWorld) and the others follow it; talking to one asks that game, and
// what they say comes back to everyone.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Villagers
{
    public sealed partial class Villager : Node3D, IInteractable, IBecomable
    {
        public Appearance Look;
        public CharacterRig Rig { get; private set; }
        public Vector3 Home;
        public Vector3 Target;
        public float Yaw;
        public bool AtHome;
        Label3D bubble, nameLabel;
        double bubbleT, waitT, talkT;
        readonly Random rnd;
        float speed;

        public Town Town;
        public List<Vector3> Waypoints;
        /// <summary>Its place in VillagersFeature.All (the same in every game: the others' copies are found by it).</summary>
        public int Index;
        IAvatar talkTo;
        public float Speed => speed;

        public Villager(Appearance look, int seed) { Look = look; rnd = new Random(seed); }
        public Villager() : this(new Appearance(), 0) { }

        /// <summary>The rig's geometry, shaped beforehand (VillagersFeature.Init does all of them at once), or null.</summary>
        public CharacterRig.RigShape Shape;

        public override void _Ready()
        {
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            Rig.Build(Look, Shape);
            Shape = null;
            bubble = new Label3D
            {
                Position = new Vector3(0, 2.15f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.0045f, FontSize = 40,
                OutlineSize = 12, Modulate = Palette.Hex("#4a2f20"), OutlineModulate = Palette.Hex("#fff8ea"), Visible = false,
                Width = 520, AutowrapMode = TextServer.AutowrapMode.WordSmart, NoDepthTest = true, RenderPriority = 5,
            };
            AddChild(bubble);
            nameLabel = new Label3D
            {
                Text = Look.Name, Position = new Vector3(0, 1.75f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f, FontSize = 32,
                OutlineSize = 8, Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 9f,
            };
            AddChild(nameLabel);
            Hearthwick.World.DoorOpeners.Add(this);
        }

        /// <summary>A new look (someone became them: Player/BecomeFeature.cs): the rig is built again.</summary>
        public void SetLook(Appearance a)
        {
            Look = a.Clone();
            if (Rig == null) return;
            Rig.Build(Look);
            nameLabel.Text = Look.Name;
        }

        // ---- becoming them (Player/BecomeFeature.cs)

        public Node3D Body => this;
        public Appearance BecomeLook => Look;
        public bool CanBecome(PlayerCharacter p) => Visible && !AtHome && p.Riding == null;
        public void Hold(IAvatar who, double seconds) { talkTo = who; talkT = Math.Max(talkT, seconds); }
        public void TakeLook(Appearance look) => GetParent<VillagersFeature>()?.Become(this, look);

        public void Say(string text, double seconds = 4)
        {
            // (text: a SpokenLine, packed; the bubble shows it in this game's language, the rest hears it in English)
            var line = SpokenLine.Unpack(text);
            bubble.Text = line.Shown;
            bubble.Visible = true;
            bubbleT = seconds;
            Events.Emit(Events.Spoke, new Speech(this, Look.Name, line.English));
            // (the game that walks them: everyone hears it)
            SharedWorld.Tell(null, "villager_say", $"{Index}\n{seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\n{text}");
        }

        // ---- a copy in someone else's world (SharedWorld.Follower): it goes where their game says

        NetFollow net;
        RigPose netPose;

        public void NetTo(Vector3 pos, float yaw, float spd, RigPose pose, bool atHome)
        {
            net.Set(pos, yaw, spd);
            netPose = pose;
            AtHome = atHome;
            // (a jump, or one that was out of sight: there now, so it is shown where it is)
            if (GlobalPosition.DistanceTo(pos) > 8f) { GlobalPosition = pos; Yaw = yaw; }
        }

        public void FollowNet(double delta)
        {
            float dt = (float)delta;
            if (bubbleT > 0) { bubbleT -= delta; if (bubbleT <= 0) bubble.Visible = false; }
            var (pos, yaw) = net.Step(GlobalPosition, Yaw, dt);
            if (net.Has) pos.Y = Mathf.Lerp(GlobalPosition.Y, net.Pos.Y, 1f - Mathf.Exp(-dt * 15f));
            GlobalPosition = pos;
            Yaw = yaw;
            speed = net.Speed;
            Rig.Rotation = new Vector3(0, Yaw, 0);
            rigYaw = Yaw;
            Rig.Speed = speed;
            Rig.Pose = netPose;
        }

        public void Step(double delta, GameWorld w)
        {
            float dt = (float)delta;
            float nearest = float.NaN;
            if (bubbleT > 0) { bubbleT -= delta; if (bubbleT <= 0) bubble.Visible = false; }
            // (where they are is kept here and written to the node once: every write moves the rig's thirty-odd nodes. Far
            // from every player, where nobody sees them and the net sends nothing of them, only now and then; whoever
            // else moves the node is followed)
            var node = GlobalPosition;
            if (node != written) pos = node;
            var p = pos;
            if (talkT > 0)
            {
                talkT -= delta;
                // face whoever they chat with
                var to = (talkTo != null && talkTo.Present ? talkTo.Ground : w.Player.GlobalPosition) - p;
                Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 8f));
                speed = 0;
                if (talkT <= 0) Rig.Pose = RigPose.Normal;
            }
            else if (waitT > 0) { waitT -= delta; speed = Mathf.MoveToward(speed, 0, dt * 6f); }
            else
            {
                var to = Target - p; to.Y = 0;
                float d = to.Length();
                if (d < 0.6f)
                {
                    speed = 0; waitT = 2 + rnd.NextDouble() * 6;
                    // (the feature picks the next waypoint from where they are: the node must say so)
                    if (p != written) { GlobalPosition = p; written = p; }
                    Arrived?.Invoke(this);
                    p = GlobalPosition;
                    written = p;
                }
                else
                {
                    float want = Mathf.Atan2(-to.X, -to.Z);
                    Yaw = Mathf.LerpAngle(Yaw, want, 1f - Mathf.Exp(-dt * 6f));
                    speed = Mathf.MoveToward(speed, 2.0f, dt * 4f);
                    var fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
                    // keep a little distance from the players instead of walking through them
                    var pp = SharedWorld.Nearest(w.Player, p, out nearest).Ground - p; pp.Y = 0;
                    if (pp.Length() < 1.0f && pp.Normalized().Dot(fwd) > 0.5f) { speed = 0; waitT = 0.6; }
                    p += fwd * speed * dt;
                }
            }
            p.Y = Mathf.Lerp(p.Y, w.Terrain.HeightAt(p) + GroundOffset(w, p), 1f - Mathf.Exp(-dt * 15f));
            pos = p;
            if (float.IsNaN(nearest)) SharedWorld.Nearest(w.Player, p, out nearest);
            if (nearest < FarFromAll || ++unwritten >= FarWrite)
            {
                unwritten = 0;
                if (p != written) { GlobalPosition = p; written = p; }
                if (Yaw != rigYaw) { Rig.Rotation = new Vector3(0, Yaw, 0); rigYaw = Yaw; }
            }
            Rig.Speed = speed;
        }

        /// <summary>Where they are (the node may lag behind this far from every player), what was last written to the
        /// node, and how many steps ago.</summary>
        Vector3 pos, written = new(float.NaN, 0, 0);
        int unwritten;
        /// <summary>Beyond this from every player (shown within 230 m, sent within NetInfo.EntityRange) the node is
        /// written every FarWrite steps.</summary>
        const float FarFromAll = 300f;
        const int FarWrite = 15;

        /// <summary>The yaw last given to the rig (Step sets it only when it changes).</summary>
        float rigYaw = float.NaN;

        static float GroundOffset(GameWorld w, Vector3 p) => 0f;

        public event Action<Villager> Arrived;

        // ---- talking

        static readonly string[] Lines =
        {
            Loc.N("Lovely weather for a stroll!"), Loc.N("Have you tried the bread at Miller's Row? Still warm in the mornings."),
            Loc.N("I heard there's an empty lot by the brook. Someone ought to build something cozy there."),
            Loc.N("My hens laid three eggs today. Three!"), Loc.N("The lake is so pretty at sunset."), Loc.N("Mind the horses at Clover Ranch, they love apples."),
            Loc.N("Hello neighbour!"), Loc.N("If you build a tavern, I'll be your first guest."), Loc.N("I'm thinking of painting my shutters blue."),
            Loc.N("The blacksmith says the forge has never burned brighter."), Loc.N("Have you seen the waterfall... I mean, the spring pond up north?"),
            Loc.N("Whistle and your horse will come running, you know."), Loc.N("Every house needs a window box full of flowers."),
            Loc.N("Good to see a new face in Hearthwick!"), Loc.N("I could watch the river all day."), Loc.N("Do you know where my cat went?"),
        };

        /// <summary>A line about their town: a template and the town's name that goes into it (null: none).</summary>
        (string, string) TownLine()
        {
            var others = WorldLayout.Towns.FindAll(t => t != Town);
            var other = others.Count > 0 ? others[rnd.Next(others.Count)] : Town;
            (string, string)[] lines =
            {
                (Loc.N("Welcome to {0}! Mind the cobbles."), Town.Name), (Loc.N("The train stops here every few minutes. I take it to {0} on market days."), other.Name),
                (Loc.N("Have you been to {0}? My cousin lives there."), other.Name), (Loc.N("There's an empty lot in {0}, if you fancy building."), Town.Name),
                Town.Port ? (Loc.N("Smell that sea air! The fishing boats come in at dawn."), null) : (Loc.N("Hearthwick? That's a lovely little village. Just a train ride away."), null),
                Town.Port ? (Loc.N("Watch the lighthouse at night, it's ever so pretty."), null) : (Loc.N("I love hearing the train whistle across the fields."), null),
                (Loc.N("Our tavern does the best stew this side of {0}."), other.Name), (Loc.N("If you follow the river, you'll reach the sea eventually."), null),
            };
            return lines[rnd.Next(lines.Length)];
        }

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up;
        public float InteractRadius => 2.3f;
        public string InteractPrompt => Loc.F("Talk to {0}", Look.Name);
        public bool CanInteract(PlayerCharacter p) => Visible && !AtHome && p.Riding == null;

        public void Interact(PlayerCharacter p)
        {
            // (another game walks them: ask it, and their words come back)
            if (!SharedWorld.Ask("talk", Index.ToString())) Talk(p);
        }

        /// <summary>Stops for a chat with this player: a wave and a line (by name now and then).</summary>
        public void Talk(IAvatar who)
        {
            if (AtHome) return;
            talkTo = who;
            talkT = 4.5;
            Rig.Pose = RigPose.Wave;
            (string template, string arg) line;
            if (Town != null && !Town.Authored && rnd.NextDouble() < 0.6) line = TownLine();
            else line = (Lines[rnd.Next(Lines.Length)], null);
            string greet = rnd.NextDouble() < 0.25 ? who.DisplayName : null;
            Say(line.arg == null ? SpokenLine.Pack(greet, line.template) : SpokenLine.Pack(greet, line.template, line.arg), 4.5);
            GetTree().CreateTimer(1.2).Timeout += () => { if (Rig.Pose == RigPose.Wave) Rig.Pose = RigPose.Normal; };
        }
    }

    [GameFeature("villagers", 210)]
    public sealed partial class VillagersFeature : Node3D, IGameFeature, IMcpState
    {
        public readonly List<Villager> All = new();
        /// <summary>The looks someone swapped for theirs (by index): saved, and set by the authority in every game.</summary>
        readonly Dictionary<int, Appearance> swapped = new();
        readonly List<Vector3> waypoints = new();
        GameWorld world;
        readonly Random rnd = new(7);

        public void Init(GameWorld w)
        {
            world = w;
            int n = 0;
            int builds0 = CharacterRig.Builds; double ms0 = CharacterRig.BuildsMs;
            var initClock = System.Diagnostics.Stopwatch.StartNew();
            // every town's waypoints and villagers' looks first, then their rigs' geometry shaped on all cores at once
            // (most of what a rig costs)
            var towns = new List<(Town Town, List<Vector3> Wps, List<LotSite> Homes, Appearance[] Looks)>();
            foreach (var town in WorldLayout.Towns)
            {
                // waypoints: around the plaza, the lots' fronts, along the streets
                var wps = new List<Vector3>();
                foreach (var p in WorldPlan.Waypoints(town)) wps.Add(w.Terrain.OnGround(p.X, p.Z));
                waypoints.AddRange(wps);
                var homes = town.Lots.Where(l => l.Template != null).ToList();
                if (homes.Count == 0 || wps.Count == 0) continue;
                var looks = new Appearance[town.Authored ? 12 : Math.Min(6, homes.Count + 1)];
                for (int i = 0; i < looks.Length; i++) looks[i] = Appearance.Random(new Random(town.Authored ? 1000 + i : town.Seed * 31 + i));
                towns.Add((town, wps, homes, looks));
            }
            var all = towns.SelectMany(t => t.Looks).ToArray();
            var shapes = new CharacterRig.RigShape[all.Length];
            CharacterRig.WarmShapes();
            System.Threading.Tasks.Parallel.For(0, all.Length, i => shapes[i] = CharacterRig.Shape(all[i]));
            double shapedMs = initClock.Elapsed.TotalMilliseconds;
            foreach (var (town, wps, homes, looks) in towns)
            {
                for (int i = 0; i < looks.Length; i++)
                {
                    var look = looks[i];
                    var v = new Villager(look, 500 + n++) { Name = "Villager_" + look.Name, Town = town, Waypoints = wps, Index = All.Count, Shape = shapes[All.Count] };
                    AddChild(v);
                    var home = town.Authored ? WorldLayout.Lots.Where(l => l.Region == "Hearthwick").ElementAt(i % 11) : homes[i % homes.Count];
                    v.Home = FrontOf(home, 1.2f);
                    var start = wps[rnd.Next(wps.Count)];
                    v.GlobalPosition = start + new Vector3((float)rnd.NextDouble() * 2, 0, (float)rnd.NextDouble() * 2);
                    v.Target = wps[rnd.Next(wps.Count)];
                    v.Arrived += OnArrived;
                    All.Add(v);
                    w.Interactables.Add(v);
                }
            }
            GD.Print($"[villagers] {All.Count} villagers in {initClock.ElapsedMilliseconds} ms (shaped in {shapedMs:F0} ms), {CharacterRig.Builds - builds0} rigs, {CharacterRig.BuildsMs - ms0:F0} ms of work " +
                     $"(meshes {RigMeshes.Made} made, {RigMeshes.Shared} shared)");
            // another player talks to one (their game asks ours), and what ours say reaches theirs
            SharedWorld.On("talk", (who, arg) => { if (int.TryParse(arg, out int i) && i >= 0 && i < All.Count) All[i].Talk(who); });
            // a villager took someone's look (they became the villager): the authority keeps it and tells everyone
            SharedWorld.On("villager_look", (who, arg) => { if (ApplyLook(arg, true)) SharedWorld.Tell(null, "villager_look", arg); });
            SharedWorld.OnEvent("villager_look", data => ApplyLook(data, true));
            SharedWorld.OnEvent("villager_say", data =>
            {
                var parts = data.Split('\n', 3);
                if (parts.Length == 3 && int.TryParse(parts[0], out int i) && i >= 0 && i < All.Count)
                    All[i].Say(parts[2], double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sec) ? sec : 4);
            });
        }

        /// <summary>Someone became this villager: it takes their old look, here and in every game.</summary>
        public void Become(Villager v, Appearance look)
        {
            string data = $"{v.Index}\n{look.ToJson().ToJsonString()}";
            ApplyLook(data, false);
            if (!SharedWorld.Ask("villager_look", data)) SharedWorld.Tell(null, "villager_look", data);
        }

        /// <summary>"index\nlook json": sets a villager's look (a puff when it changes before our eyes); false when
        /// nothing changed.</summary>
        bool ApplyLook(string data, bool poof)
        {
            var parts = data.Split('\n', 2);
            if (parts.Length != 2 || !int.TryParse(parts[0], out int i) || i < 0 || i >= All.Count) return false;
            var look = Appearance.FromJson(JsonNode.Parse(parts[1]));
            var v = All[i];
            if (v.Look.ToJson().ToJsonString() == look.ToJson().ToJsonString()) return false;
            v.SetLook(look);
            swapped[i] = look;
            if (poof) BecomeFeature.Poof(v, v.Rig);
            return true;
        }

        public JsonNode Save()
        {
            if (swapped.Count == 0) return null;
            var looks = new JsonObject();
            foreach (var (i, look) in swapped) looks[i.ToString()] = look.ToJson();
            return new JsonObject { ["looks"] = looks };
        }

        public void Load(JsonNode data)
        {
            if (data?["looks"] is not JsonObject looks) return;
            foreach (var (k, n) in looks)
                if (int.TryParse(k, out int i) && i >= 0 && i < All.Count && n != null)
                {
                    var look = Appearance.FromJson(n);
                    All[i].SetLook(look);
                    swapped[i] = look;
                }
        }

        Vector3 FrontOf(LotSite lot, float off)
        {
            var f = WorldLayout.FrontDir(lot.Turns);
            var (ex, ez) = WorldLayout.LotExtent(lot);
            float d = ((lot.Turns & 1) == 0 ? ez : ex) * 0.5f + off;
            return world.Terrain.OnGround(lot.Center.X + f.X * d, lot.Center.Z + f.Z * d);
        }

        bool Evening => world.Time.Hour >= 20.5f || world.Time.Hour < 6.5f;

        void OnArrived(Villager v)
        {
            if (Evening)
            {
                if (v.GlobalPosition.DistanceTo(v.Home) < 1.5f) { v.AtHome = true; v.Visible = false; }
                else v.Target = v.Home;
                return;
            }
            v.Target = NextWaypoint(v, v.GlobalPosition);
            if (rnd.NextDouble() < 0.15) v.Say(new[] { Loc.N("La la la~"), Loc.N("What a day!"), Loc.N("Hmm, hmm..."), Loc.N("Ah, flowers!") }[rnd.Next(4)], 2.5);
        }

        /// <summary>One of the few waypoints nearest to p (short hops along the roads, not across the houses).</summary>
        Vector3 NextWaypoint(Villager v, Vector3 p)
        {
            var wps = v.Waypoints;
            var near = wps.Where(w => w.DistanceTo(p) > 3f).OrderBy(w => w.DistanceTo(p)).Take(4).ToList();
            return near.Count == 0 ? wps[rnd.Next(wps.Count)] : near[rnd.Next(near.Count)];
        }

        public void Tick(double dt)
        {
            bool evening = Evening;
            var pp = world.Player.GlobalPosition;
            if (SharedWorld.Follower)
            {
                // another game walks them: ours follow
                foreach (var v in All)
                {
                    float d = v.GlobalPosition.DistanceTo(pp);
                    bool show = !v.AtHome && d < 230f;
                    if (v.Visible != show) v.Visible = show;
                    if (v.Rig != null) v.Rig.Animate = d < 120f;
                    if (show && v.Rig != null) v.FollowNet(dt);
                }
                return;
            }
            foreach (var v in All)
            {
                if (v.AtHome)
                {
                    if (!evening) { v.AtHome = false; v.Visible = true; v.Target = v.Waypoints[rnd.Next(v.Waypoints.Count)]; }
                    continue;
                }
                // far away: hidden, not animated (they keep walking)
                float d = v.GlobalPosition.DistanceTo(pp);
                bool near = d < 230f;
                if (v.Visible != near) v.Visible = near;
                if (v.Rig != null) v.Rig.Animate = d < 120f;
                if (evening && v.Target != v.Home && rnd.NextDouble() < dt * 0.2) v.Target = v.Home;
                // far from the player: no need to animate every frame (they keep walking)
                v.Step(dt, world);
            }
        }

        public string StateKey => "villagers";
        public JsonNode McpState() => new JsonObject
        {
            ["count"] = All.Count,
            ["out_and_about"] = All.Count(v => !v.AtHome),
            ["nearest"] = All.Where(v => !v.AtHome).OrderBy(v => v.GlobalPosition.DistanceTo(world.Player.GlobalPosition)).Select(v => v.Look.Name).FirstOrDefault(),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("villager_list", "The villagers: name, position, at home, distance to the player.", S.Object(), (c, a) =>
            {
                var arr = new JsonArray();
                foreach (var v in All)
                    arr.Add(new JsonObject { ["name"] = v.Look.Name, ["position"] = McpCtx.V3(v.GlobalPosition), ["at_home"] = v.AtHome, ["distance"] = Math.Round(v.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1) });
                return McpToolResult.Json(new JsonObject { ["villagers"] = arr });
            });
        }
    }
}
