// What lies about to be picked up and sold (where: Model/Harvest.cs, from the seed and the day): ripe (red) cabbages and
// pumpkins, beans and lavender between the rows of the fields, windfalls in the old orchard, honey by the hives, berries
// on the bushes (which stand there for good, Harvest.Places, drawn here as well), chanterelles in the woods, cockles on the
// beach, oysters on the seabed near the harbour, black pearls in the great clams of the deep, crystals in the caves,
// edelweiss on the heights. They glint, bubbles rise from the shells. E takes one into the bag. At six in the morning
// there are new ones, somewhere else. A great clam shuts itself when somebody without a tail comes near.
//
// They are everyone's: the game that keeps the shared world (SharedWorld's authority) knows what was taken (HarvestDay),
// and saves it with the world. A follower asks for a thing (`harvest_take`: the day and its number); the first to ask gets
// it and everyone hears who took what (`harvest_took`), whoever comes too late hears that (`harvest_gone`), and a
// newcomer, or everyone on a new day or when there are more players, gets the whole day (`harvest`). An opened oyster stays
// open till morning; anything else is gone.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Trade.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Trade
{
    [GameFeature("harvest", 342)]
    public sealed partial class HarvestFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>They are made this near the camera, and dropped a little farther off; nothing glints beyond Glint.</summary>
        const float Near = 95f, Drop = 110f, Glint = 80f;
        const int Glints = 300, Stars = 3, Bubbles = 260, PerOyster = 6, PerClam = 14;
        /// <summary>A great clam shuts when somebody who is no mermaid is this near.</summary>
        const float ClamShy = 6f;

        sealed class Node
        {
            public Find Find;
            public Node3D Root, Upper;
            public Pickup Pickup;
            public Transform3D Hinge;
            public float Gape, Surface;
        }

        /// <summary>How a kind of find looks and is taken: how much bigger than its mesh (the ripe ones stand out between the
        /// others of their row), how high it stands, from how far off and above it is taken, what the interact key says.</summary>
        sealed record Way(float Big, float High, float Reach, float Height, string Prompt, Func<Node3D> Model);

        static Node3D Of(Mesh m) { var n = new Node3D(); n.AddChild(new MeshInstance3D { Mesh = m }); return n; }

        static readonly Dictionary<string, Way> ways = new()
        {
            [BagItems.Cabbage] = new(1.45f, 0.5f, 1.9f, 1.5f, Loc.N("Pick the red cabbage"), () => Of(TradeMeshes.GrowingCabbage)),
            [BagItems.Pumpkin] = new(1.5f, 0.72f, 1.9f, 1.5f, Loc.N("Pick the pumpkin"), () => Of(TradeMeshes.GrowingPumpkin)),
            [BagItems.Apple] = new(1.25f, 0.22f, 1.9f, 1.5f, Loc.N("Pick up the apple"), TradeMeshes.NewApple),
            [BagItems.Nacre] = new(1.1f, 0.36f, 2.4f, 2f, Loc.N("Open the oyster"), TradeMeshes.NewNacre),
            [BagItems.Pearl] = new(1.1f, 0.36f, 2.4f, 2f, Loc.N("Open the oyster"), TradeMeshes.NewPearl),
            [BagItems.Beans] = new(1.08f, 2.1f, 1.9f, 1.5f, Loc.N("Pick the beans"), () => Of(TradeMeshes.WildBeans)),
            [BagItems.Lavender] = new(1.2f, 0.85f, 1.9f, 1.5f, Loc.N("Pick the lavender"), () => Of(TradeMeshes.WildLavender)),
            [BagItems.Honey] = new(1.4f, 0.5f, 1.9f, 1.5f, Loc.N("Take the honey"), TradeMeshes.NewHoney),
            [BagItems.Blackberry] = new(1f, 0.2f, 1.9f, 2f, Loc.N("Pick the blackberries"), () => Of(TradeMeshes.BlackberrySpray)),
            [BagItems.Winterberry] = new(1f, 0.3f, 1.9f, 2f, Loc.N("Pick the winterberries"), () => Of(TradeMeshes.WinterberrySpray)),
            [BagItems.Mushroom] = new(1.5f, 0.36f, 1.9f, 1.5f, Loc.N("Pick the chanterelles"), TradeMeshes.NewMushrooms),
            [BagItems.Cockle] = new(1.5f, 0.22f, 1.9f, 1.5f, Loc.N("Pick up the cockle"), TradeMeshes.NewCockle),
            [BagItems.BlackPearl] = new(2.1f, 1.15f, 3.2f, 2.8f, Loc.N("Open the great clam"), TradeMeshes.NewBlackPearl),
            [BagItems.GlowCrystal] = new(1.5f, 0.5f, 2f, 1.8f, Loc.N("Take the glow crystal"), TradeMeshes.NewGlowCrystal),
            [BagItems.Edelweiss] = new(1.5f, 0.6f, 2f, 1.8f, Loc.N("Pick the edelweiss"), () => Of(TradeMeshes.WildEdelweiss)),
        };
        static Way WayOf(Find f) => ways[f.Item];

        GameWorld world;
        WorldPlan plan;
        HarvestDay day = new();
        List<Find> finds = new();
        readonly Dictionary<int, Node> nodes = new();
        readonly HashSet<int> known = new();
        /// <summary>Asked for and not heard of yet: the find, what it is, since when.</summary>
        readonly Dictionary<int, (string Item, float At)> asked = new();
        readonly Instancer bushes = new();
        Swarm glints, bubbles;
        float clock, lookT;

        public IReadOnlyList<Find> Finds => finds;
        public HarvestDay Today => day;
        public bool There(Find f) => day.There(f) && !Covered(f);
        int Clock => Market.Day(world.Time.Day, world.Time.Hour);

        public void Init(GameWorld w)
        {
            world = w;
            plan = WorldPlan.Get(w.HF);
            Name = "Harvest";
            SharedWorld.On("harvest_take", (who, arg) => { if (Two(arg, out int d, out int id)) Grant(who, d, id); });
            SharedWorld.OnEvent("harvest", data => { if (HarvestDay.Unpack(data) is HarvestDay d) Apply(d); });
            SharedWorld.OnEvent("harvest_took", data =>
            {
                var t = data.Split(' ');
                if (t.Length == 3 && Two(data, out int d, out int id) && int.TryParse(t[2], out int who) && d == day.Day) Took(id, SharedWorld.ById(world.Player, who));
            });
            SharedWorld.OnEvent("harvest_gone", data => { if (int.TryParse(data, out int id) && asked.Remove(id)) world.Toast(Loc.T("Someone was quicker.")); });
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                foreach (var n in nodes.Values) if (ch.Contains(n.Find.At.X, n.Find.At.Z)) Lay(n);
                bushes.Adjust(ch, BushRoom);
            });
            InstKind bramble = new() { Id = "bramble", Mesh = TradeMeshes.BrambleBush, VisibleTo = 260f }, holly = new() { Id = "winterberry", Mesh = TradeMeshes.WinterberryBush, VisibleTo = 220f };
            foreach (var b in Harvest.Places(w.HF).Bushes) bushes.Add(b.Item == BagItems.Winterberry ? holly : bramble, Instancer.Stand(b.At.X, w.HF.Height(b.At.X, b.At.Z) - 0.04f, b.At.Z, b.Yaw, b.Scale));
            bushes.Build(this, "Bush_");
            BuildFx();
        }

        static bool Two(string s, out int a, out int b)
        {
            a = b = 0;
            var t = (s ?? "").Split(' ');
            return t.Length >= 2 && int.TryParse(t[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out a) && int.TryParse(t[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
        }

        public void NewGame() => Apply(new HarvestDay());
        public JsonNode Save() => day.Day == int.MinValue ? null : new JsonObject { ["v"] = 1, ["day"] = day.Pack() };
        public void Load(JsonNode data) => Apply(HarvestDay.Unpack((string)data?["day"]) ?? new HarvestDay());

        // ---------------------------------------------------------------- the day

        void Apply(HarvestDay d)
        {
            bool other = d.Day != day.Day || finds.Count == 0;
            day = d;
            if (!other) return;
            foreach (var n in nodes.Values) Remove(n);
            nodes.Clear();
            asked.Clear();
            finds = day.Day == int.MinValue ? new List<Find>() : Harvest.Make(world.HF, day.Day, Orchard.Planted, (x, z) => plan.OnProp(x, z, 0.35f), plan.Props.Where(p => p.Id == "beehive").Select(p => new P2(p.X, p.Z)).ToList());
            lookT = 0f;
        }

        /// <summary>The game that keeps the shared world: a new day, more players, a newcomer.</summary>
        void Keep()
        {
            int now = Clock, players = Math.Clamp(SharedWorld.PlayerCount, 1, Harvest.MaxPlayers);
            bool tell = false;
            if (now != day.Day)
            {
                var d = new HarvestDay();
                d.Begin(now, players);
                Apply(d);
                tell = true;
            }
            else if (players > day.Players) { day.Players = players; tell = true; }
            foreach (var o in SharedWorld.Others) if (known.Add(o.NetId)) tell = true;
            known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            if (tell) SharedWorld.Tell(null, "harvest", day.Pack());
        }

        /// <summary>Somebody built over it.</summary>
        static bool Covered(Find f) => float.IsNaN(f.Floor) && (f.Kind == FindKind.Berry ? WorldLayout.NearLot(Bush.Of(f), BushRoom) : WorldLayout.NearLot(f.At, IsShell(f) ? 0.5f : 0.2f));
        const float BushRoom = 1f;
        /// <summary>It lies on the seabed and opens.</summary>
        static bool IsShell(Find f) => f.Kind is FindKind.Oyster or FindKind.Clam;

        /// <summary>What it lies on: the ground, a cave's floor, as high up its bush as it hangs.</summary>
        float FootOf(Find f)
        {
            if (!float.IsNaN(f.Floor)) return f.Floor;
            var at = f.Kind == FindKind.Berry ? Bush.Of(f) : f.At;
            return world.HF.Height(at.X, at.Z) + f.Up;
        }

        // ---------------------------------------------------------------- taking

        /// <summary>The player takes one. Null, or why not (English).</summary>
        public string Take(Find f)
        {
            if (!There(f)) return Loc.N("Someone was quicker.");
            if (world.Feature<BagFeature>() is not BagFeature bag) return Loc.N("You have no bag.");
            if (f.Kind == FindKind.Clam && !world.Player.Mermaid) return Loc.N("It won't budge. Perhaps for somebody with a tail...");
            if (asked.ContainsKey(f.Id)) return null;
            if (bag.Bag.Room(f.Item) - asked.Values.Count(a => a.Item == f.Item) <= 0) return Loc.N("No more room in your bag for this: {0}");
            if (SharedWorld.Follower) asked[f.Id] = (f.Item, clock);
            if (!SharedWorld.Ask("harvest_take", FormattableString.Invariant($"{day.Day} {f.Id}"))) Grant(world.Player, day.Day, f.Id);
            return null;
        }

        // ---- for who goes and gets one (Agents/AgentJobs.Gather.cs)

        public bool InSea(Find f) => IsShell(f);
        /// <summary>Where it lies: the ground or the seabed under it.</summary>
        public Vector3 LiesAt(Find f) => new(f.At.X, FootOf(f) - f.Up, f.At.Z);
        /// <summary>Where one goes to take it: up to it, but for berries in front of them, clear of their bush.</summary>
        public Vector3 GoTo(Find f) => LiesAt(f) + (f.Kind == FindKind.Berry ? new Vector3(-Mathf.Sin(f.Yaw), 0f, -Mathf.Cos(f.Yaw)) * 0.95f : Vector3.Zero);
        /// <summary>Near enough to take it (slack: that much farther off than the key reaches)?</summary>
        public bool InReach(Find f, float slack = 0f)
        {
            var d = world.Player.GlobalPosition - LiesAt(f);
            return new Vector2(d.X, d.Z).Length() <= WayOf(f).Reach + slack && Mathf.Abs(d.Y) <= 2.4f;
        }
        /// <summary>Asked for, and no answer yet.</summary>
        public bool Pending(Find f) => asked.ContainsKey(f.Id);
        /// <summary>What there is to find (their items' ids).</summary>
        public static IEnumerable<string> Kinds => ways.Keys;

        void Press(Find f)
        {
            if (Take(f) is string why) world.Toast(Loc.F(why, Loc.T(BagItems.All.Get(f.Item).Name)));
        }

        /// <summary>The game that keeps the shared world gives a thing to whoever asked first.</summary>
        void Grant(IAvatar who, int onDay, int id)
        {
            if (SharedWorld.Follower || who == null) return;
            if (onDay != day.Day || id < 0 || id >= finds.Count || !There(finds[id]))
            {
                if (who is not PlayerCharacter) SharedWorld.Tell(who, "harvest_gone", id.ToString(CultureInfo.InvariantCulture));
                return;
            }
            SharedWorld.Tell(null, "harvest_took", FormattableString.Invariant($"{day.Day} {id} {who.NetId}"));
            Took(id, who);
        }

        void Took(int id, IAvatar who)
        {
            if (id < 0 || id >= finds.Count) return;
            day.Taken.Add(id);
            asked.Remove(id);
            var f = finds[id];
            if (nodes.TryGetValue(id, out var n) && who != null) n.Pickup.Fly(who);
            if (who is PlayerCharacter) world.Feature<BagFeature>()?.Put(f.Item);
        }

        // ---------------------------------------------------------------- in the world

        Node Build(Find f)
        {
            var way = WayOf(f);
            var n = new Node { Find = f, Root = new Node3D { Name = f.Item + f.Id } };
            AddChild(n.Root);
            n.Pickup = new Pickup { Name = "Pickup", Item = f.Item, Take = () => Press(f), Reach = way.Reach, Height = way.Height, Prompt = way.Prompt, Model = way.Model() };
            if (IsShell(f))
            {
                bool clam = f.Kind == FindKind.Clam;
                n.Root.AddChild(new MeshInstance3D { Mesh = clam ? TradeMeshes.ClamLower : TradeMeshes.OysterLower, VisibilityRangeEnd = 80f });
                n.Hinge = clam ? TradeMeshes.ClamHinge : TradeMeshes.OysterHinge;
                n.Upper = new Node3D { Transform = n.Hinge };
                n.Upper.AddChild(new MeshInstance3D { Mesh = clam ? TradeMeshes.ClamUpper : TradeMeshes.OysterUpper, VisibilityRangeEnd = 80f });
                n.Root.AddChild(n.Upper);
                n.Pickup.Position = clam ? TradeMeshes.ClamHeart : TradeMeshes.OysterHeart;
                // (whoever looks closely sees which of them has a pearl: it lies in the gap)
                n.Pickup.Model.Position = Vector3.Down * (clam ? 0.085f : 0.045f);
                n.Gape = GapeOf(n);
            }
            // (a crystal lights its corner of the cave, a black pearl its shell and the sand before it, so it is seen from afar)
            if (f.Kind is FindKind.Crystal or FindKind.Clam)
            {
                bool pearl = f.Kind == FindKind.Clam;
                n.Pickup.Model.AddChild(new OmniLight3D
                {
                    Position = pearl ? new Vector3(0f, 0.12f, -0.3f) : Vector3.Up * 0.35f, LightColor = Palette.Hex(pearl ? "#c79bff" : "#ffb84a"), LightEnergy = pearl ? 2.4f : 1.3f,
                    OmniRange = pearl ? 5f : 4.5f, OmniAttenuation = 1.3f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 35f, DistanceFadeLength = 12f,
                });
            }
            n.Pickup.AddChild(n.Pickup.Model);
            n.Root.AddChild(n.Pickup);
            world.Interactables.Add(n.Pickup);
            Lay(n);
            return n;
        }

        /// <summary>How far a shell stands open: a taken one wide till morning, an oyster a crack, a clam so its pearl shows, unless
        /// somebody with legs is about.</summary>
        float GapeOf(Node n)
        {
            bool open = day.Taken.Contains(n.Find.Id);
            if (n.Find.Kind != FindKind.Clam) return open ? TradeMeshes.OysterOpen : TradeMeshes.OysterShut + 0.04f * Mathf.Sin(clock * 0.8f + n.Find.Id);
            if (open) return TradeMeshes.ClamOpen;
            var who = SharedWorld.Nearest(world.Player, n.Root.Position, out float far);
            return far < ClamShy && who?.Rig is { Mermaid: false } ? TradeMeshes.ClamShut : TradeMeshes.ClamGape + 0.05f * Mathf.Sin(clock * 0.6f + n.Find.Id);
        }

        /// <summary>Puts it on the ground as it lies now.</summary>
        void Lay(Node n)
        {
            var f = n.Find;
            float y = FootOf(f), water = world.HF.WaterAt(f.At.X, f.At.Z);
            n.Root.Transform = new Transform3D(new Basis(Vector3.Up, f.Yaw).Scaled(Vector3.One * f.Scale * WayOf(f).Big), new Vector3(f.At.X, y - 0.01f, f.At.Z));
            n.Surface = float.IsNaN(water) ? y : water;
        }

        void Remove(Node n)
        {
            world.Interactables.Remove(n.Pickup);
            n.Root.QueueFree();
        }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            clock += dt;
            if (!SharedWorld.Follower) Keep();
            else if (known.Count > 0) known.Clear();
            // (an answer that never came: whoever kept the world is gone)
            foreach (var (id, a) in asked.ToList()) if (clock - a.At > 6f) asked.Remove(id);

            var eye = world.Cam?.Camera is Camera3D cam ? cam.GlobalPosition : world.Player.GlobalPosition;
            lookT -= dt;
            if (lookT <= 0f)
            {
                lookT = 0.4f;
                var me = world.Player.GlobalPosition;
                foreach (var f in finds)
                {
                    float d = Mathf.Min(new Vector2(f.At.X - eye.X, f.At.Z - eye.Z).Length(), new Vector2(f.At.X - me.X, f.At.Z - me.Z).Length());
                    // (an empty shell stays to be seen, whatever else was taken does not)
                    bool show = d < (nodes.ContainsKey(f.Id) ? Drop : Near) && f.Players <= day.Players && (!day.Taken.Contains(f.Id) || IsShell(f)) && !Covered(f);
                    if (show && !nodes.ContainsKey(f.Id)) nodes[f.Id] = Build(f);
                    else if (!show && nodes.TryGetValue(f.Id, out var n) && !n.Pickup.Flying) { Remove(n); nodes.Remove(f.Id); }
                }
            }
            foreach (var n in nodes.Values)
            {
                n.Pickup.Here = day.There(n.Find);
                if (n.Upper == null) continue;
                n.Gape = Mathf.MoveToward(n.Gape, GapeOf(n), dt * (n.Find.Kind == FindKind.Clam ? 2f : 4f));
                n.Upper.Basis = n.Hinge.Basis * new Basis(Vector3.Right, n.Gape);
                // (a piece of shell is bigger than the oyster it is cut from: not to be seen before it comes out)
                if (n.Find.Item == BagItems.Nacre && !n.Pickup.Flying) n.Pickup.Model.Scale = Vector3.One * 0.01f;
            }
            Fx(eye);
        }

        // ---------------------------------------------------------------- glints and bubbles

        void BuildFx()
        {
            var b = new MeshBuilder();
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.3f, 0, 0), new(0, 0, 0.3f), new(-0.3f, 0, 0), new(0, 0, -0.3f) };
            for (int i = 0; i < 4; i++) { b.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); b.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 };
            glints = new Swarm("Glints", b.ToMesh(), mat, Glints);
            var s = new MeshBuilder();
            s.Sphere(Vector3.Zero, 1f, Colors.White, 6, 14);
            bubbles = new Swarm("Bubbles", s.ToMesh(), mat, Bubbles);
            AddChild(glints.Node);
            AddChild(bubbles.Node);
        }

        static float H(int i, int k) => Faceted.H(i, 7300 + k);

        /// <summary>A few stars twinkle over each find; bubbles wobble up from the oysters and the clams and pop on the
        /// surface, where a swimmer (or someone in a boat) sees them. All a function of the clock.</summary>
        void Fx(Vector3 eye)
        {
            int g = 0, b = 0;
            Color warm = Palette.Hex("#fff3c4"), cool = Palette.Hex("#dff6ff");
            foreach (var n in nodes.Values)
            {
                if (!n.Pickup.Here || n.Pickup.Flying) continue;
                var at = n.Root.Position;
                float far = at.DistanceTo(eye);
                if (far > Glint) continue;
                int id = n.Find.Id;
                float size = Mathf.Clamp(far / 9f, 1f, 4f);
                for (int k = 0; k < Stars && g < Glints; k++)
                {
                    // (one star or another is always lit: from the path one sees which to go for)
                    float period = 1.5f + 0.7f * H(id * 3 + k, 0), t = clock / period + H(id * 3 + k, 1);
                    int life = (int)t, seed = (id * 3 + k) * 31 + life;
                    float f = t - life, flash = Mathf.Sin(Mathf.Pi * f), a = Mathf.Tau * H(seed, 2), r = 0.1f + 0.22f * H(seed, 7);
                    var p = at + new Vector3(Mathf.Cos(a) * r, WayOf(n.Find).High * n.Find.Scale + 0.1f + 0.28f * H(seed, 8) + 0.1f * f, Mathf.Sin(a) * r);
                    float s = (0.055f + 0.03f * H(seed, 9)) * flash * size;
                    glints.Set(g++, new Transform3D(new Basis(Vector3.Up, clock * 1.6f + id + k).Scaled(new Vector3(s, s * 1.7f, s)), p), new Color(n.Upper != null ? cool : warm, flash), default);
                }
                if (n.Upper == null) continue;
                float top = n.Surface + 0.02f, from = at.Y + 0.25f;
                int many = n.Find.Kind == FindKind.Clam ? PerClam : PerOyster;
                for (int k = 0; k < many && b < Bubbles; k++)
                {
                    float rise = (top - from) / 0.9f, life = rise + 0.5f, t = clock / life + (k + H(id, 3)) / many;
                    int seed = id * 17 + k + (int)t * 5;
                    float f = (t - (int)t) * life, y = Mathf.Min(top, from + f * 0.9f), pop = Mathf.Clamp((f - rise) / 0.5f, 0f, 1f);
                    float a = Mathf.Tau * H(seed, 4), r = 0.05f + 0.1f * Mathf.Min(y - from, 9f) * H(seed, 5);
                    var p = new Vector3(at.X + Mathf.Cos(a + f) * r, y, at.Z + Mathf.Sin(a + f) * r);
                    // (popped: a ring of foam that spreads and fades)
                    float big = (0.018f + 0.02f * H(seed, 6)) * Mathf.Clamp(size, 1f, 3.6f);
                    var scale = pop > 0f ? new Vector3(big * (1f + 3.5f * pop), 0.004f, big * (1f + 3.5f * pop)) : Vector3.One * big;
                    bubbles.Set(b++, new Transform3D(Basis.FromScale(scale), p), new Color(cool, pop > 0f ? 0.75f * (1f - pop) : 0.55f * Mathf.Min(1f, f * 2f)), default);
                }
            }
            while (g < Glints) glints.Hide(g++);
            while (b < Bubbles) bubbles.Hide(b++);
            glints.Commit();
            bubbles.Commit();
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "harvest";
        public JsonNode McpState() => new JsonObject
        {
            ["day"] = day.Day, ["players"] = day.Players, ["there"] = finds.Count(There), ["taken"] = day.Taken.Count,
        };

        JsonObject Row(Find f, Vector3 me)
        {
            float y = FootOf(f), water = world.HF.WaterAt(f.At.X, f.At.Z);
            var o = new JsonObject
            {
                ["id"] = f.Id, ["item"] = f.Kind == FindKind.Oyster && Agents.AgentMode.Fair ? "oyster" : f.Item, ["kind"] = f.Kind.ToString().ToLowerInvariant(), ["where"] = f.Group, ["x"] = Math.Round(f.At.X, 1), ["z"] = Math.Round(f.At.Z, 1),
                ["distance"] = Math.Round(new Vector2(f.At.X - me.X, f.At.Z - me.Z).Length(), 1),
            };
            if (IsShell(f)) o["depth"] = Math.Round(water - y, 1);
            if (f.Kind is FindKind.Crystal or FindKind.Flower) o["y"] = Math.Round(y, 1);
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("harvest_list", "What lies about today to be picked up and sold to traders, nearest first: red cabbages, orange pumpkins, beans and lavender in the fields (the green ones are not ripe), apples in the old orchard, honey by the hives, " +
                "blackberries and mushrooms in the woods, cockles on the beach, oysters on the seabed near the harbour (dive for them: mother-of-pearl, some with a pearl), black pearls in the great clams of the deep (only a mermaid opens " +
                "one), winterberries in the snow, glow crystals in the caves, edelweiss on the summits and high ledges. It is shared by all players; at six in the morning there is new. " +
                "Pick things up with harvest_pick or the interact key.", S.Object(
                    ("item", S.Str("Only this: an item's id, or 'oyster'.")), ("limit", S.Num("How many to list (default 12).", 1, 200))), (c, a) =>
            {
                var me = c.W.Player.GlobalPosition;
                string item = a.Str("item");
                var there = finds.Where(There).ToList();
                var list = there.Where(f => item == null || (item == "oyster" ? f.Kind == FindKind.Oyster : f.Item == item && !(f.Kind == FindKind.Oyster && Agents.AgentMode.Fair)))
                    .OrderBy(f => (f.At - new P2(me.X, me.Z)).Length);
                var o = (JsonObject)McpState();
                o["fields"] = new JsonArray(WorldLayout.Fields.Where(Harvest.Bears).Select(f => (JsonNode)f.Id).ToArray());
                o["finds"] = new JsonArray(list.Take((int)a.Num("limit", 12)).Select(f => (JsonNode)Row(f, me)).ToArray());
                return McpToolResult.Json(o);
            });

            r.Add("harvest_pick", "Picks up one of the day's finds within reach (the nearest, or id from harvest_list), as the interact key does: it goes into the bag. " +
                "A great clam opens only for a mermaid. go: puts the player next to it first (a shell: under water beside it).", S.Object(
                    ("id", S.Num("Which one (harvest_list).")), ("item", S.Str("The nearest of this item.")), ("go", S.Bool("Go there first (for tests).")), ("take", S.Bool("Take it (default), or only stand there."))), async (c, a) =>
            {
                var p = c.W.Player;
                var me = new P2(p.GlobalPosition.X, p.GlobalPosition.Z);
                string item = a.Str("item");
                var f = a.Has("id") ? finds.FirstOrDefault(x => x.Id == (int)a.Num("id", -1))
                    : finds.Where(x => There(x) && (item == null || x.Item == item)).OrderBy(x => (x.At - me).Length).FirstOrDefault();
                if (f == null) throw new McpToolException("there is no such thing today (harvest_list)");
                if (!There(f)) throw new McpToolException("that one is taken");
                if (a.Bool("go", false))
                {
                    float y = FootOf(f);
                    bool shell = IsShell(f), cave = !float.IsNaN(f.Floor);
                    var off = new Vector3(0.75f, shell ? 0.5f : 0.1f, 0.75f) * (f.Kind == FindKind.Clam ? 2f : 1f);
                    // (berries: in front of them, away from the bush; a crystal: where the cave has a floor)
                    if (f.Kind == FindKind.Berry) off = new Vector3(-Mathf.Sin(f.Yaw), 0.1f, -Mathf.Cos(f.Yaw)) * 0.95f;
                    for (int k = 0; cave && k < 8; k++)
                    {
                        var d8 = Vector3.Forward.Rotated(Vector3.Up, k * Mathf.Pi / 4f) * 1.1f;
                        if (Caves.CaveLayout.Get(world.HF).At(f.At.X, y + 1f, f.At.Z) is not { } c8 || c8.FloorAt(f.At.X + d8.X, f.At.Z + d8.Z, y) is not (float fy and > -1e6f) || Mathf.Abs(fy - y) > 0.5f) continue;
                        off = d8 with { Y = fy - y + 0.1f };
                        break;
                    }
                    var at = shell || cave ? new Vector3(f.At.X, y, f.At.Z) + off : c.W.Terrain.OnGround(f.At.X + off.X, f.At.Z + off.Z) + Vector3.Up * 0.1f;
                    float yaw = Mathf.Atan2(off.X, off.Z);
                    p.Teleport(at, yaw);
                    if (shell) p.DiveNow();
                    c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.35f; c.W.Cam.Snap();
                    lookT = 0f;
                    await c.Frames(4);
                }
                var d = p.GlobalPosition - LiesAt(f);
                if (!InReach(f, 0.4f)) throw new McpToolException($"it is {d.Length():0.0} m away: get within 2 m of it first");
                string why = null;
                int had = world.Feature<BagFeature>()?.Bag.Count(f.Item) ?? 0, has = had;
                if (a.Bool("take", true))
                {
                    why = Take(f);
                    for (int i = 0; i < 90 && why == null && asked.ContainsKey(f.Id); i++) await c.Frames(1);
                    has = world.Feature<BagFeature>()?.Bag.Count(f.Item) ?? 0;
                    if (why == null && has <= had) why = "someone was quicker";
                }
                var o = new JsonObject { ["picked"] = has > had, ["item"] = f.Item, ["in_bag"] = has };
                if (why != null) o["problem"] = string.Format(CultureInfo.InvariantCulture, why, BagItems.All.Get(f.Item).Name);
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
