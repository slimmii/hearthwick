// What lies about to be picked up and sold (where: Model/Harvest.cs, from the seed and the day): ripe (red) cabbages and
// pumpkins between the rows of the fields, windfalls in the old orchard, oysters on the seabed near the harbour. They
// glint, bubbles rise from the oysters. E takes one into the bag. At six in the morning there are new ones,
// somewhere else.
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
        const int Glints = 240, Stars = 3, Bubbles = 160, PerOyster = 6;

        sealed class Node
        {
            public Find Find;
            public Node3D Root, Upper;
            public Pickup Pickup;
            public float Gape = TradeMeshes.OysterShut, Surface;
        }

        GameWorld world;
        WorldPlan plan;
        HarvestDay day = new();
        List<Find> finds = new();
        readonly Dictionary<int, Node> nodes = new();
        readonly HashSet<int> known = new();
        /// <summary>Asked for and not heard of yet: the find, what it is, since when.</summary>
        readonly Dictionary<int, (string Item, float At)> asked = new();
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
            });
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
            finds = day.Day == int.MinValue ? new List<Find>() : Harvest.Make(world.HF, day.Day, Orchard.Planted, (x, z) => plan.OnProp(x, z, 0.35f));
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
        static bool Covered(Find f) => WorldLayout.NearLot(f.At, f.Kind == FindKind.Oyster ? 0.5f : 0.2f);

        // ---------------------------------------------------------------- taking

        /// <summary>The player takes one. Null, or why not (English).</summary>
        public string Take(Find f)
        {
            if (!There(f)) return Loc.N("Someone was quicker.");
            if (world.Feature<BagFeature>() is not BagFeature bag) return Loc.N("You have no bag.");
            if (asked.ContainsKey(f.Id)) return null;
            if (bag.Bag.Room(f.Item) - asked.Values.Count(a => a.Item == f.Item) <= 0) return Loc.N("No more room in your bag for this: {0}");
            if (SharedWorld.Follower) asked[f.Id] = (f.Item, clock);
            if (!SharedWorld.Ask("harvest_take", FormattableString.Invariant($"{day.Day} {f.Id}"))) Grant(world.Player, day.Day, f.Id);
            return null;
        }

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

        /// <summary>The ripe ones stand out between the others of their row.</summary>
        static float Big(Find f) => f.Item switch { BagItems.Cabbage => 1.45f, BagItems.Pumpkin => 1.5f, BagItems.Apple => 1.25f, _ => 1.1f };
        /// <summary>How high it stands.</summary>
        static float High(Find f) => f.Item switch { BagItems.Cabbage => 0.5f, BagItems.Pumpkin => 0.72f, BagItems.Apple => 0.22f, _ => 0.36f } * f.Scale;

        static Mesh MeshOf(Find f) => f.Item == BagItems.Cabbage ? TradeMeshes.GrowingCabbage : TradeMeshes.GrowingPumpkin;

        Node Build(Find f)
        {
            var n = new Node { Find = f, Root = new Node3D { Name = f.Item + f.Id } };
            AddChild(n.Root);
            n.Pickup = new Pickup
            {
                Name = "Pickup", Item = f.Item, Take = () => Press(f), Reach = f.Kind == FindKind.Oyster ? 2.4f : 1.9f, Height = f.Kind == FindKind.Oyster ? 2f : 1.5f,
                Prompt = f.Kind switch { FindKind.Oyster => Loc.N("Open the oyster"), FindKind.Windfall => Loc.N("Pick up the apple"), _ => f.Item == BagItems.Cabbage ? Loc.N("Pick the red cabbage") : Loc.N("Pick the pumpkin") },
            };
            if (f.Kind == FindKind.Oyster)
            {
                n.Root.AddChild(new MeshInstance3D { Mesh = TradeMeshes.OysterLower, VisibilityRangeEnd = 80f });
                n.Upper = new Node3D { Transform = TradeMeshes.OysterHinge };
                n.Upper.AddChild(new MeshInstance3D { Mesh = TradeMeshes.OysterUpper, VisibilityRangeEnd = 80f });
                n.Root.AddChild(n.Upper);
                n.Pickup.Position = TradeMeshes.OysterHeart;
                n.Pickup.Model = f.Item == BagItems.Pearl ? TradeMeshes.NewPearl() : TradeMeshes.NewNacre();
                // (whoever looks closely sees which of them has a pearl: it lies in the gap)
                n.Pickup.Model.Position = Vector3.Down * 0.045f;
                n.Gape = day.Taken.Contains(f.Id) ? TradeMeshes.OysterOpen : TradeMeshes.OysterShut;
            }
            else
            {
                n.Pickup.Model = f.Kind == FindKind.Windfall ? TradeMeshes.NewApple() : new Node3D();
                if (f.Kind == FindKind.Crop) n.Pickup.Model.AddChild(new MeshInstance3D { Mesh = MeshOf(f) });
            }
            n.Pickup.AddChild(n.Pickup.Model);
            n.Root.AddChild(n.Pickup);
            world.Interactables.Add(n.Pickup);
            Lay(n);
            return n;
        }

        /// <summary>Puts it on the ground as it lies now.</summary>
        void Lay(Node n)
        {
            var f = n.Find;
            float y = world.HF.Height(f.At.X, f.At.Z), water = world.HF.WaterAt(f.At.X, f.At.Z);
            n.Root.Transform = new Transform3D(new Basis(Vector3.Up, f.Yaw).Scaled(Vector3.One * f.Scale * Big(f)), new Vector3(f.At.X, y - 0.01f, f.At.Z));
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
                    // (an empty oyster stays to be seen, whatever else was taken does not)
                    bool show = d < (nodes.ContainsKey(f.Id) ? Drop : Near) && f.Players <= day.Players && (!day.Taken.Contains(f.Id) || f.Kind == FindKind.Oyster) && !Covered(f);
                    if (show && !nodes.ContainsKey(f.Id)) nodes[f.Id] = Build(f);
                    else if (!show && nodes.TryGetValue(f.Id, out var n) && !n.Pickup.Flying) { Remove(n); nodes.Remove(f.Id); }
                }
            }
            foreach (var n in nodes.Values)
            {
                n.Pickup.Here = day.There(n.Find);
                if (n.Upper == null) continue;
                bool open = day.Taken.Contains(n.Find.Id);
                n.Gape = Mathf.MoveToward(n.Gape, open ? TradeMeshes.OysterOpen : TradeMeshes.OysterShut + 0.04f * Mathf.Sin(clock * 0.8f + n.Find.Id), dt * 4f);
                n.Upper.Basis = TradeMeshes.OysterHinge.Basis * new Basis(Vector3.Right, n.Gape);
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

        /// <summary>A few stars twinkle over each find; bubbles wobble up from the oysters and pop on the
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
                    var p = at + new Vector3(Mathf.Cos(a) * r, High(n.Find) + 0.1f + 0.28f * H(seed, 8) + 0.1f * f, Mathf.Sin(a) * r);
                    float s = (0.055f + 0.03f * H(seed, 9)) * flash * size;
                    glints.Set(g++, new Transform3D(new Basis(Vector3.Up, clock * 1.6f + id + k).Scaled(new Vector3(s, s * 1.7f, s)), p), new Color(n.Upper != null ? cool : warm, flash), default);
                }
                if (n.Upper == null) continue;
                float top = n.Surface + 0.02f, from = at.Y + 0.25f;
                for (int k = 0; k < PerOyster && b < Bubbles; k++)
                {
                    float rise = (top - from) / 0.9f, life = rise + 0.5f, t = clock / life + (k + H(id, 3)) / PerOyster;
                    int seed = id * 17 + k + (int)t * 5;
                    float f = (t - (int)t) * life, y = Mathf.Min(top, from + f * 0.9f), pop = Mathf.Clamp((f - rise) / 0.5f, 0f, 1f);
                    float a = Mathf.Tau * H(seed, 4), r = 0.05f + 0.1f * (y - from) * H(seed, 5);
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
            float y = world.HF.Height(f.At.X, f.At.Z), water = world.HF.WaterAt(f.At.X, f.At.Z);
            var o = new JsonObject
            {
                ["id"] = f.Id, ["item"] = f.Kind == FindKind.Oyster && Agents.AgentMode.Fair ? "oyster" : f.Item, ["kind"] = f.Kind.ToString().ToLowerInvariant(), ["where"] = f.Group, ["x"] = Math.Round(f.At.X, 1), ["z"] = Math.Round(f.At.Z, 1),
                ["distance"] = Math.Round(new Vector2(f.At.X - me.X, f.At.Z - me.Z).Length(), 1),
            };
            if (f.Kind == FindKind.Oyster) o["depth"] = Math.Round(water - y, 1);
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("harvest_list", "What lies about today to be picked up and sold to traders, nearest first: red cabbages and orange pumpkins in the fields (the green ones are not ripe), apples in the old orchard, " +
                "oysters on the seabed near the harbour (dive for them: mother-of-pearl, some with a pearl). It is shared by all players; at six in the morning there is new. " +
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
                "go: puts the player next to it first (an oyster: under water beside it).", S.Object(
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
                    var y = world.HF.Height(f.At.X, f.At.Z);
                    var off = new Vector3(0.75f, f.Kind == FindKind.Oyster ? 0.5f : 0.1f, 0.75f);
                    var at = f.Kind == FindKind.Oyster ? new Vector3(f.At.X, y, f.At.Z) + off : c.W.Terrain.OnGround(f.At.X + off.X, f.At.Z + off.Z) + Vector3.Up * 0.1f;
                    float yaw = Mathf.Atan2(off.X, off.Z);
                    p.Teleport(at, yaw);
                    if (f.Kind == FindKind.Oyster) p.Rest();
                    c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.35f; c.W.Cam.Snap();
                    lookT = 0f;
                    await c.Frames(4);
                    // (down where one was put: a moment of the dive key, or one floats up)
                    if (f.Kind == FindKind.Oyster) { GameInput.Hold(GameInput.Walk, 0.1); await c.Frames(3); }
                }
                var d = p.GlobalPosition - new Vector3(f.At.X, world.HF.Height(f.At.X, f.At.Z), f.At.Z);
                if (new Vector2(d.X, d.Z).Length() > 2.8f || Mathf.Abs(d.Y) > 2.4f) throw new McpToolException($"it is {d.Length():0.0} m away: get within 2 m of it first");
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
