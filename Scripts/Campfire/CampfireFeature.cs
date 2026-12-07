// Campfires: K lights a small campfire on the ground in front of the player (a ring of stones, a teepee of logs, and a
// log to sit on to either side of it). It throws a warm, flickering glow round it (an omni light: faint by day, the
// brightest thing about at night), crackles with sparks and puts up a thread of smoke. Sit on one of its logs (E, the
// seats of World/Seats.cs) to rest: T then lets the time pass (until morning at night, a couple of hours by day) while
// the fire is tended, so it is still burning when the light comes back. Tame dogs come to their person's fire when they
// rest by it and sit round it facing the flames (DogsFeature asks RestingBy / PetSpot), and lie down after a while.
//
// A fire burns for six hours of the clock, the last of them low, glows as embers for a while, then lies there as cold
// ash for half a day and is gone (Model/Campfires.cs: all of it from when it was lit, on the shared clock). K by a fire
// puts it out (stamps it to ash) or lights it again. Each player has up to Campfires.PerPlayer fires: lighting another
// lets their oldest go out.
//
// Multiplayer: the fires are the living world's (SharedWorld): the authority keeps the list, a follower asks it to light
// (fire_make), put out or light again (fire_toggle) and rest (fire_rest: the clock moves on for everyone), and it tells
// everyone the whole list whenever it changes, and a newcomer as soon as they are there (event "fires"). What a fire looks
// like now everyone works out from the clock, so nothing else is sent. The fires are saved with the world.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Campfire.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Campfire
{
    [GameFeature("campfire", 330)]
    public sealed partial class CampfireFeature : Node3D, IGameFeature, IMcpState
    {
        public const string Action = "campfire";
        /// <summary>How far in front of the player a fire is lit, how near one its key puts it out or lights it again, and
        /// how near one someone counts as resting by it (for their dogs).</summary>
        public const float LightAhead = 1.6f, ToggleReach = 2.4f, RestReach = 2.7f;
        const float ShowRange = 260f, FxRange = 50f, ShadowRange = 28f;
        const int MaxSparks = 160, MaxSmoke = 90;
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;

        GameWorld world;
        Heightfield hf;
        WorldPlan plan;
        DogsFeature dogs;
        readonly List<Fire> fires = new();
        readonly Dictionary<int, FireNode> nodes = new();
        readonly HashSet<int> known = new();
        int nextId = 1;
        bool explained;
        readonly Random rnd = new();
        float pruneT, time;

        IAvatar Me => world.Player;
        public IReadOnlyList<Fire> Fires => fires;
        /// <summary>The shared clock, in game minutes.</summary>
        public double Now => Campfires.Minutes(world.Time.Day, world.Time.Hour);
        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        public void Init(GameWorld w)
        {
            world = w;
            hf = w.HF;
            plan = WorldPlan.Get(hf);
            dogs = w.Feature<DogsFeature>();
            Name = "Campfires";
            GameInput.Define(Action, Key.K);
            BuildFx();
            BuildFade();
            SharedWorld.On("fire_make", (who, arg) => { if (ParseMake(arg, out var x, out var z, out var yaw)) Make(who, x, z, yaw); });
            SharedWorld.On("fire_toggle", (who, arg) => { if (int.TryParse(arg, out int id)) Toggle(who, id); });
            SharedWorld.On("fire_rest", (who, arg) => { if (int.TryParse(arg, out int id)) Rest(who, id); });
            SharedWorld.OnEvent("fires", data => Apply(Campfires.Unpack(data)));
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                foreach (var f in fires) if (ch.Contains(f.X, f.Z)) Rebuild(f);
            });
        }

        // ---- where a fire may be lit

        bool PlayerFree(PlayerCharacter p) =>
            world.Mode == GameMode.Play && p.ControlsEnabled && !p.Fainted && p.Riding == null && !p.Swimming && p.OnLadder == null && !p.Climbing
            && !p.OnCliff && p.Seated == null && (p.IsOnFloor() || Mathf.Abs(p.Velocity.Y) < 0.01f);

        /// <summary>Why no fire can be lit at (x, z), or null: it can. The logs lie to either side of the way `yaw` faces.</summary>
        public string Problem(float x, float z, float yaw)
        {
            if (!WorldLayout.Inside(x, z, 8f) || WorldLayout.Storm(x, z) > 0.15f) return "The wind would blow it out here.";
            var at = new P2(x, z);
            var c = new Vector3(x, hf.Height(x, z), z);
            var probe = new Fire { X = x, Z = z, Yaw = yaw };
            var spots = new List<Vector3> { c };
            for (int i = 0; i < 2; i++) spots.Add(LogSpot(probe, i));
            foreach (var s in spots)
            {
                // (the heightfield's water, and the duck pond, which is not)
                float water = hf.WaterAt(s.X, s.Z);
                if ((!float.IsNaN(water) && water > hf.Height(s.X, s.Z) - 0.05f) || Fishing.FishSchool.Depth(hf, s.X, s.Z) > 0f) return "Not in the water.";
                if (Mathf.Abs(hf.Height(s.X, s.Z) - c.Y) > 0.25f) return "The ground is too uneven here.";
            }
            if (hf.Slope(x, z) > 0.1f) return "The ground is too steep here.";
            if (dogs?.NoDogs(c) == true || dogs?.Indoors(c) == true) return "Not indoors!";
            foreach (var l in WorldLayout.LotsAt(at))
                if (WorldLayout.LotDist(at, l) < 0.8f) return "Not on somebody's plot.";
            if (WorldPlan.RailBlocks(at, 1f)) return "Not by the railway.";
            if (WorldLayout.FieldAt(at, 2f) != null) return "Not in the crops.";
            if (WorldLayout.SiteAt(at, 0f) is SceneSite site && site.Id != "camp") return "Not here: find a spot out in the open.";
            if (plan.OnProp(x, z, 0.9f)) return "Something stands in the way.";
            foreach (var f in fires)
                if (f.State(Now) != FireState.Gone && new Vector2(f.X - x, f.Z - z).Length() < Campfires.Spacing) return "There is a fire right here already.";
            // bare ground under it (not a dock, a bridge, a floor), and nothing standing where the fire and its logs go
            var space = GetWorld3D().DirectSpaceState;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(c + Vector3.Up * 2f, c + Vector3.Down * 1f, Solid));
            if (hit.Count == 0 || Mathf.Abs(hit["position"].AsVector3().Y - c.Y) > 0.2f) return "Only on bare ground.";
            foreach (var s in spots)
            {
                var q = new PhysicsShapeQueryParameters3D
                {
                    Shape = new SphereShape3D { Radius = 0.42f }, Transform = new Transform3D(Basis.Identity, s + Vector3.Up * 0.75f), CollisionMask = Solid,
                };
                if (space.IntersectShape(q, 1).Count > 0) return "Something stands in the way.";
            }
            return null;
        }

        /// <summary>Where the player would light one (in front of them), and why not, if not.</summary>
        public string ProblemHere(out float x, out float z, out float yaw)
        {
            var p = world.Player;
            var at = p.GlobalPosition + p.FacingDir * LightAhead;
            x = at.X; z = at.Z; yaw = p.Facing;
            if (!PlayerFree(p)) return "Stand somewhere first.";
            return Problem(x, z, yaw);
        }

        // ---- the key

        /// <summary>The fire within reach of a point (the nearest, any state but gone), or null.</summary>
        public Fire Near(Vector3 p, float r)
        {
            Fire best = null; float bd = r;
            double now = Now;
            foreach (var f in fires)
            {
                if (f.State(now) == FireState.Gone) continue;
                float d = new Vector2(f.X - p.X, f.Z - p.Z).Length();
                if (d < bd && Mathf.Abs(Centre(f).Y - p.Y) < 2f) { bd = d; best = f; }
            }
            return best;
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            time += dt;
            var p = world.Player;
            if (world.Mode == GameMode.Play && !GameInput.Typing)
            {
                if (Input.IsActionJustPressed(Action)) Press(p);
                if (Input.IsActionJustPressed(GameInput.Skip) && SeatFire(p) is Fire rf && rf.Lit(Now) && fadeT < 0f)
                {
                    if (SharedWorld.MaySkipTime) StartRest(rf);
                    else world.Toast(SharedWorld.NoSkip);
                }
            }
            Fade(dt);
            if (!SharedWorld.Follower)
            {
                // a newcomer hears what is burning where
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "fires", Campfires.Pack(fires));
                known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
                // what has gone is gone
                pruneT -= dt;
                if (pruneT <= 0f)
                {
                    pruneT = 2f;
                    double now = Now;
                    if (fires.RemoveAll(f => f.State(now) == FireState.Gone) > 0) { Sync(); Broadcast(); }
                }
            }
            if (SeatFire(p) is Fire sat && sat.Lit(Now)) world.Feature<Journal.JournalFeature>()?.Deed("campfire");
            Draw(dt);
        }

        void Press(PlayerCharacter p)
        {
            if (!PlayerFree(p)) return;
            if (Near(p.GlobalPosition, ToggleReach) is Fire f)
            {
                if (!SharedWorld.Ask("fire_toggle", f.Id.ToString(CultureInfo.InvariantCulture))) Toggle(Me, f.Id);
                return;
            }
            var why = ProblemHere(out float x, out float z, out float yaw);
            if (why != null) { world.Toast(why); return; }
            if (!SharedWorld.Ask("fire_make", FormattableString.Invariant($"{x:0.###} {z:0.###} {yaw:0.###}"))) Make(Me, x, z, yaw);
            if (!explained)
            {
                explained = true;
                world.Toast("A campfire! Sit on a log by it (E) to rest, and T lets the time pass. Your dogs come and sit by the fire with you.");
            }
        }

        static bool ParseMake(string arg, out float x, out float z, out float yaw)
        {
            x = z = yaw = 0f;
            var t = (arg ?? "").Split(' ');
            var ci = CultureInfo.InvariantCulture;
            return t.Length >= 3 && float.TryParse(t[0], NumberStyles.Float, ci, out x) && float.TryParse(t[1], NumberStyles.Float, ci, out z)
                && float.TryParse(t[2], NumberStyles.Float, ci, out yaw);
        }

        // ---- what the game that keeps the fires does (alone: this one)

        /// <summary>Lights a new fire for someone (their oldest goes out when they have too many).</summary>
        public Fire Make(IAvatar who, float x, float z, float yaw)
        {
            if (SharedWorld.Follower || who == null) return null;
            double now = Now;
            foreach (var f in fires)
                if (f.State(now) != FireState.Gone && new Vector2(f.X - x, f.Z - z).Length() < Campfires.Spacing) return null;   // (someone was quicker)
            var mine = fires.Where(f => f.Owner == who.DisplayName).OrderBy(f => f.LitAt).ToList();
            while (mine.Count >= Campfires.PerPlayer) { fires.Remove(mine[0]); mine.RemoveAt(0); }
            while (fires.Count >= Campfires.MaxFires) fires.RemoveAt(0);
            var fire = new Fire { Id = nextId++, X = x, Z = z, Yaw = yaw, Owner = who.DisplayName ?? "", LitAt = now };
            fires.Add(fire);
            Sync();
            Broadcast();
            return fire;
        }

        /// <summary>K by a fire: a burning one is stamped out (to ash), a dead one lit again.</summary>
        public void Toggle(IAvatar who, int id)
        {
            if (SharedWorld.Follower) return;
            var f = fires.Find(x => x.Id == id);
            if (f == null) return;
            double now = Now;
            if (f.Lit(now)) f.LitAt = now - Campfires.Burn - Campfires.Embers;
            else f.LitAt = now;
            Sync();
            Broadcast();
        }

        /// <summary>Rests by a fire: the clock moves on (until morning at night, a couple of hours by day) and the fire is
        /// tended meanwhile, so it burns on.</summary>
        public void Rest(IAvatar who, int id)
        {
            if (SharedWorld.Follower) return;
            var f = fires.Find(x => x.Id == id);
            if (f == null || !f.Lit(Now)) return;
            var t = world.Time;
            if (t.Frozen) { SharedWorld.Tell(who, "toast", "The clock is stopped: no time passes."); return; }
            if (!SharedWorld.MaySkipTime) { SharedWorld.Tell(who, "toast", SharedWorld.NoSkip); return; }
            float hours = RestHours(t.Hour);
            // (stoked for the new hour first, and the others told: a clock that jumped before the fire did would show it
            // burnt out for a moment)
            double age = Math.Min(f.Age(Now), 20.0);
            f.LitAt = Now + hours * 60.0 - age;
            Sync();
            Broadcast();
            float h = t.Hour + hours;
            while (h >= 24f) { h -= 24f; t.Day++; }
            t.SetHour(h);
        }

        public static bool RestNight(float hour) => hour >= 19.5f || hour < 5.5f;
        /// <summary>How long a rest lasts from this hour: until half past six at night, two hours by day.</summary>
        public static float RestHours(float hour) => RestNight(hour) ? ((6.5f - hour) % 24f + 24f) % 24f : 2f;

        void Broadcast() => SharedWorld.Tell(null, "fires", Campfires.Pack(fires));

        /// <summary>The list as the game that keeps the fires has it now.</summary>
        void Apply(List<Fire> list)
        {
            fires.Clear();
            fires.AddRange(list);
            nextId = Math.Max(nextId, fires.Count > 0 ? fires.Max(f => f.Id) + 1 : 1);
            Sync();
        }

        // ---- the fires in the world: one node each

        sealed class FireNode
        {
            public Fire Fire;
            public Node3D Root;
            public MeshInstance3D Logs, Burnt, Embers, Flames;
            public OmniLight3D Light;
            public ShaderMaterial EmberMat;
            public StaticBody3D Body;
            public float Phase, SparkAcc, SmokeAcc;
            public (float X, float Z, float Yaw, double Lit) Was;
        }

        static ShaderMaterial flameMat;
        static ShaderMaterial FlameMat => flameMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/flame.gdshader") };

        public Vector3 Centre(Fire f) => new(f.X, hf.Height(f.X, f.Z), f.Z);

        /// <summary>Where log i (0, 1) lies, on the ground.</summary>
        public Vector3 LogSpot(Fire f, int i)
        {
            float a = Campfires.LogAngle(f, i);
            float x = f.X + Mathf.Cos(a) * Campfires.LogDist, z = f.Z + Mathf.Sin(a) * Campfires.LogDist;
            return new Vector3(x, hf.Height(x, z), z);
        }

        /// <summary>Where the slot'th pet of someone resting by this fire sits, on the ground.</summary>
        public Vector3 PetSpot(Fire f, int slot)
        {
            float a = Campfires.PetAngle(f, slot);
            float r = Campfires.PetDist + (slot >= 2 ? 0.15f : 0f);
            float x = f.X + Mathf.Cos(a) * r, z = f.Z + Mathf.Sin(a) * r;
            return new Vector3(x, hf.Height(x, z), z);
        }

        /// <summary>The lit fire someone standing (or sitting) here rests by, or null.</summary>
        public Fire RestingBy(Vector3 ground)
        {
            var f = Near(ground, RestReach);
            return f != null && f.Lit(Now) ? f : null;
        }

        /// <summary>The fire whose log the player sits on, or null.</summary>
        public Fire SeatFire(PlayerCharacter p) =>
            p.Seated?.Owner is FireNode n && nodes.TryGetValue(n.Fire.Id, out var cur) && cur == n ? n.Fire : null;

        /// <summary>Makes a node for every fire, drops the ones that went, and rebuilds the ones that moved.</summary>
        void Sync()
        {
            var ids = new HashSet<int>(fires.Select(f => f.Id));
            foreach (var id in nodes.Keys.Where(k => !ids.Contains(k)).ToList()) Drop(id);
            foreach (var f in fires)
            {
                if (nodes.TryGetValue(f.Id, out var n))
                {
                    n.Fire = f;
                    if (n.Was.X == f.X && n.Was.Z == f.Z && n.Was.Yaw == f.Yaw) continue;
                    Drop(f.Id);
                }
                nodes[f.Id] = Create(f);
            }
        }

        void Rebuild(Fire f)
        {
            Drop(f.Id);
            nodes[f.Id] = Create(f);
        }

        void Drop(int id)
        {
            if (!nodes.Remove(id, out var n)) return;
            Seats.RemoveOf(n);
            n.Root.QueueFree();
        }

        FireNode Create(Fire f)
        {
            var c = Centre(f);
            var n = new FireNode { Fire = f, Phase = (f.Id * 0.618f) % 1f * 50f, Was = (f.X, f.Z, f.Yaw, f.LitAt) };
            n.Root = new Node3D { Name = "Fire_" + f.Id, Position = c };
            AddChild(n.Root);
            MeshInstance3D Part(Mesh m, string name, bool shadow, Material over = null)
            {
                var mi = new MeshInstance3D
                {
                    Name = name, Mesh = m, MaterialOverride = over, VisibilityRangeEnd = ShowRange,
                    CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                };
                n.Root.AddChild(mi);
                return mi;
            }
            Part(CampfireMeshes.Stones, "Stones", true);
            n.Logs = Part(CampfireMeshes.Logs, "Logs", true);
            n.Burnt = Part(CampfireMeshes.Burnt, "Burnt", true);
            n.EmberMat = (ShaderMaterial)Mat.Toon.Duplicate();
            n.EmberMat.SetShaderParameter("rim", 0f);
            n.Embers = Part(CampfireMeshes.Embers, "Embers", false, n.EmberMat);
            n.Flames = Part(CampfireMeshes.Flames, "Flames", false, FlameMat);
            n.Light = new OmniLight3D
            {
                Name = "Glow", Position = new Vector3(0, 0.85f, 0), LightColor = new Color(1f, 0.6f, 0.28f), OmniRange = 9f, OmniAttenuation = 1.2f,
                ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 30f, LightEnergy = 0f,
            };
            n.Root.AddChild(n.Light);

            // what one bumps into: the ring of stones (nobody walks into the fire) and the logs
            n.Body = new StaticBody3D { Name = "Body", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            n.Root.AddChild(n.Body);
            n.Body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.56f, Height = 0.5f }, Position = new Vector3(0, 0.25f, 0) });
            bool snowy = WorldLayout.Snow(f.X, f.Z) > 0.5f;
            var body = Building.Model.Seating.Body("camp_log") ?? (0.95f, 0.36f, 0.36f);
            for (int i = 0; i < 2; i++)
            {
                var at = LogSpot(f, i);
                var toFire = c - at; toFire.Y = 0;
                // the sitter faces the fire: the log's -Z toward it
                float yaw = Mathf.Atan2(-toFire.X, -toFire.Z);
                var xf = new Transform3D(new Basis(Vector3.Up, yaw), at);
                var log = new MeshInstance3D { Name = "Log" + i, Mesh = CampfireMeshes.SeatLog(snowy), VisibilityRangeEnd = ShowRange };
                n.Root.AddChild(log);
                log.GlobalTransform = xf;
                var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(body.W, body.H, body.D) } };
                n.Body.AddChild(shape);
                shape.GlobalTransform = new Transform3D(xf.Basis, at + Vector3.Up * (body.H * 0.5f));
                Seats.AddProp(n, "camp_log", -1, xf, () => nodes.ContainsKey(f.Id) && f.State(Now) != FireState.Gone, p => hf.Height(p.X, p.Z), f.Id);
            }
            Show(n, 0f);
            return n;
        }

        // ---- every frame: flames, glow, sparks and smoke

        void Draw(float dt)
        {
            double now = Now;
            var eye = world.Player.GlobalPosition;
            // (the nearest burning fire throws shadows)
            FireNode shadowed = null; float sd = ShadowRange;
            foreach (var n in nodes.Values)
            {
                float d = Flat(n.Root.GlobalPosition - eye);
                bool show = d < ShowRange;
                if (n.Root.Visible != show) n.Root.Visible = show;
                if (!show) continue;
                Show(n, dt);
                if (n.Light.Visible && d < sd && n.Fire.Flame(now) > 0.1f) { sd = d; shadowed = n; }
                if (d < FxRange) Emit(n, dt, now);
            }
            foreach (var n in nodes.Values)
            {
                bool on = n == shadowed;
                if (n.Light.ShadowEnabled != on) n.Light.ShadowEnabled = on;
            }
            StepFx(dt);
        }

        void Show(FireNode n, float dt)
        {
            var f = n.Fire;
            double now = Now;
            var state = f.State(now);
            float flame = f.Flame(now), glow = f.Glow(now);
            float t = time + n.Phase;
            float flicker = 1f + 0.12f * Mathf.Sin(t * 13.1f) + 0.08f * Mathf.Sin(t * 23.7f + 1.3f) + 0.06f * Mathf.Sin(t * 7.3f + 0.4f);
            bool low = state != FireState.Burning || flame < 0.4f;
            n.Logs.Visible = !low;
            n.Burnt.Visible = low;
            n.Flames.Visible = flame > 0.02f;
            if (n.Flames.Visible) n.Flames.Scale = new Vector3(0.55f + 0.45f * flame, flame * (0.95f + 0.05f * flicker), 0.55f + 0.45f * flame);
            n.Embers.Visible = glow > 0.01f;
            n.EmberMat.SetShaderParameter("emission", new Color(1f, 0.38f, 0.1f) * (0.4f + 1.6f * glow * flicker));
            float night = world.Time.Night;
            n.Light.Visible = glow > 0.01f;
            n.Light.LightEnergy = glow * flicker * Mathf.Lerp(0.9f, 2.6f, night);
            n.Light.OmniRange = Mathf.Lerp(4f, 9.5f, glow);
            n.Light.Position = new Vector3(0.03f * Mathf.Sin(t * 5.1f), 0.85f + 0.04f * Mathf.Sin(t * 9.3f), 0.03f * Mathf.Cos(t * 4.3f));
        }

        // sparks rising from the flames, smoke from the fire and the embers (pooled, one MultiMesh each)
        sealed class Mote { public Vector3 P, V; public float T, Life, Size; public bool Alive; }
        readonly Mote[] sparks = new Mote[MaxSparks], smoke = new Mote[MaxSmoke];
        Swarm sparkSwarm, smokeSwarm;

        void BuildFx()
        {
            for (int i = 0; i < MaxSparks; i++) sparks[i] = new Mote();
            for (int i = 0; i < MaxSmoke; i++) smoke[i] = new Mote();
            var sb = new MeshBuilder();
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.45f, 0, 0), new(0, 0, 0.45f), new(-0.45f, 0, 0), new(0, 0, -0.45f) };
            for (int i = 0; i < 4; i++) { sb.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); sb.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 };
            sparkSwarm = new Swarm("FireSparks", sb.ToMesh(), mat, MaxSparks);
            var pb = new MeshBuilder();
            pb.Lump(Vector3.Zero, 1f, Colors.White, 5, 1, 0.12f);
            // (see-through wisps, not lumps: unshaded and faded by the instance colour's alpha, dimmed at night)
            var smokeMat = new ShaderMaterial { Shader = mat.Shader, RenderPriority = 1 };
            smokeMat.SetShaderParameter("glow", 1.0f);
            smokeSwarm = new Swarm("FireSmoke", pb.ToMesh(), smokeMat, MaxSmoke);
            AddChild(sparkSwarm.Node);
            AddChild(smokeSwarm.Node);
            for (int i = 0; i < MaxSparks; i++) sparkSwarm.Hide(i);
            for (int i = 0; i < MaxSmoke; i++) smokeSwarm.Hide(i);
            sparkSwarm.Commit();
            smokeSwarm.Commit();
        }

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static Mote Free(Mote[] pool)
        {
            foreach (var m in pool) if (!m.Alive) return m;
            return null;
        }

        void Emit(FireNode n, float dt, double now)
        {
            var f = n.Fire;
            float flame = f.Flame(now), glow = f.Glow(now);
            var c = n.Root.GlobalPosition;
            n.SparkAcc += dt * 9f * flame;
            while (n.SparkAcc >= 1f)
            {
                n.SparkAcc -= 1f;
                if (Free(sparks) is not Mote m) break;
                m.Alive = true; m.T = 0f; m.Life = R(0.6f, 1.5f); m.Size = R(0.012f, 0.024f);
                m.P = c + new Vector3(R(-0.15f, 0.15f), R(0.2f, 0.5f) * Mathf.Max(flame, 0.4f), R(-0.15f, 0.15f));
                m.V = new Vector3(R(-0.3f, 0.3f), R(1.2f, 2.4f), R(-0.3f, 0.3f));
            }
            float smokeRate = f.State(now) == FireState.Embers ? 2.4f : 1.6f * (glow > 0.01f ? 1f : 0f);
            n.SmokeAcc += dt * smokeRate;
            while (n.SmokeAcc >= 1f)
            {
                n.SmokeAcc -= 1f;
                if (Free(smoke) is not Mote m) break;
                m.Alive = true; m.T = 0f; m.Life = R(3f, 4.5f); m.Size = R(0.05f, 0.085f);
                m.P = c + new Vector3(R(-0.08f, 0.08f), 0.55f + 0.5f * flame, R(-0.08f, 0.08f));
                m.V = new Vector3(R(-0.08f, 0.08f), R(0.45f, 0.7f), R(-0.08f, 0.08f));
            }
        }

        void StepFx(float dt)
        {
            var wind = world.Time.Wind * 0.06f;
            var cam = GetViewport()?.GetCamera3D();
            var basis = cam != null ? cam.GlobalBasis.Orthonormalized() : Basis.Identity;
            Color hot = Palette.Hex("#ffd45a"), warm = Palette.Hex("#ff7a2a");
            for (int i = 0; i < MaxSparks; i++)
            {
                var m = sparks[i];
                if (!m.Alive) { sparkSwarm.Hide(i); continue; }
                m.T += dt;
                if (m.T >= m.Life) { m.Alive = false; sparkSwarm.Hide(i); continue; }
                float k = m.T / m.Life;
                m.V += new Vector3(Mathf.Sin(m.T * 9f + i) * 1.6f + wind.X, -0.4f, Mathf.Cos(m.T * 7f + i) * 1.6f + wind.Y) * dt;
                m.P += m.V * dt;
                var up = m.V.Normalized();
                var side = up.Cross(basis.Z).Normalized();
                if (side.LengthSquared() < 1e-4f) side = basis.X;
                float s = m.Size * (1f - k * 0.6f);
                var b = new Basis(side * s, up * s * 2.6f, side.Cross(up).Normalized() * s);
                var col = hot.Lerp(warm, k); col.A = 1f - Mathf.SmoothStep(0.6f, 1f, k);
                sparkSwarm.Set(i, new Transform3D(b, m.P), col, default);
            }
            Color grey = Palette.Hex("#a9a39b"), pale = Palette.Hex("#d6d1ca");
            for (int i = 0; i < MaxSmoke; i++)
            {
                var m = smoke[i];
                if (!m.Alive) { smokeSwarm.Hide(i); continue; }
                m.T += dt;
                if (m.T >= m.Life) { m.Alive = false; smokeSwarm.Hide(i); continue; }
                float k = m.T / m.Life;
                m.V += new Vector3(wind.X, 0, wind.Y) * dt * 3f;
                m.P += m.V * dt;
                // it puffs up, spreads and thins away to nothing
                float s = m.Size * Mathf.Sin(Mathf.Min(k * 4f, 1f) * Mathf.Pi * 0.5f) * (0.6f + k * 2.4f) * (1f - Mathf.SmoothStep(0.55f, 1f, k));
                var col = grey.Lerp(pale, k).Darkened(world.Time.Night * 0.6f);
                col.A = 0.42f * (1f - k * 0.7f);
                smokeSwarm.Set(i, new Transform3D(new Basis(Vector3.Up, i * 1.3f + m.T * 0.4f).Scaled(Vector3.One * Mathf.Max(s, 0.001f)), m.P), col, default);
            }
            sparkSwarm.Commit();
            smokeSwarm.Commit();
        }

        // ---- resting: a fade to night (or day) and back, the clock moved on in the dark

        CanvasLayer fadeLayer;
        ColorRect fadeRect;
        float fadeT = -1f;
        int restFire = -1;
        bool restSent;
        const float FadeOut = 0.8f, FadeHold = 0.5f, FadeIn = 1.1f;

        void BuildFade()
        {
            fadeLayer = new CanvasLayer { Name = "RestFade", Layer = 50 };
            fadeRect = new ColorRect { Color = new Color(0.04f, 0.03f, 0.05f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            fadeRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            fadeLayer.AddChild(fadeRect);
            AddChild(fadeLayer);
        }

        void StartRest(Fire f)
        {
            fadeT = 0f; restFire = f.Id; restSent = false;
            fadeRect.Visible = true;
        }

        void Fade(float dt)
        {
            if (fadeT < 0f) return;
            fadeT += dt;
            float a = fadeT < FadeOut ? fadeT / FadeOut : fadeT < FadeOut + FadeHold ? 1f : 1f - (fadeT - FadeOut - FadeHold) / FadeIn;
            fadeRect.Color = new Color(fadeRect.Color, Mathf.Clamp(a, 0f, 1f));
            if (!restSent && fadeT >= FadeOut)
            {
                restSent = true;
                if (!SharedWorld.Ask("fire_rest", restFire.ToString(CultureInfo.InvariantCulture))) Rest(Me, restFire);
            }
            if (fadeT >= FadeOut + FadeHold + FadeIn) { fadeT = -1f; fadeRect.Visible = false; }
        }

        /// <summary>MCP: teleports the player onto a free log of the nearest burning fire and waits till they sit.</summary>
        public async System.Threading.Tasks.Task SitByFire(McpCtx c)
        {
            var p = world.Player;
            var f = fires.Where(x => x.Lit(Now)).OrderBy(x => Flat(Centre(x) - p.GlobalPosition)).FirstOrDefault() ?? throw new McpToolException("no fire burning");
            var seat = Seats.Near(Centre(f), Campfires.LogDist + 0.5f).FirstOrDefault(s => s.Owner is FireNode fn && fn.Fire == f && s.FreeFor(p))
                ?? throw new McpToolException("both logs are taken");
            if (p.Seated != null) p.StandUp(now: true);
            p.Teleport(seat.Stand, seat.Yaw);
            p.SitOn(seat);
            await c.WaitUntil(() => p.Sitting, 5, "the player to sit down");
        }

        // ---- the HUD's lines

        /// <summary>What the campfire keys do here now (shown with the interaction prompt).</summary>
        public IEnumerable<string> PromptLines()
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play) yield break;
            if (SeatFire(p) is Fire sf)
            {
                if (sf.Lit(Now) && fadeT < 0f)
                    yield return $"[{GameInput.KeyName(GameInput.Skip)}]  {(RestNight(world.Time.Hour) ? "Rest until morning" : "Rest a couple of hours")}";
                if (sf.Lit(Now) || p.Strumming)
                    yield return $"[{GameInput.KeyName(GameInput.Emote)}]  {(p.Strumming ? "Put the guitar away" : "Play the guitar")}";
                yield break;
            }
            if (!PlayerFree(p) || Near(p.GlobalPosition, ToggleReach) is not Fire f) yield break;
            yield return $"[{GameInput.KeyName(Action)}]  {(f.Lit(Now) ? "Put out the fire" : "Light the fire again")}";
        }

        // ---- new game / save / load

        void Clear()
        {
            foreach (var id in nodes.Keys.ToList()) Drop(id);
            fires.Clear();
            nextId = 1;
        }

        public void NewGame() => Clear();

        public JsonNode Save()
        {
            var arr = new JsonArray();
            foreach (var f in fires)
                arr.Add(new JsonObject
                {
                    ["id"] = f.Id, ["x"] = Math.Round(f.X, 3), ["z"] = Math.Round(f.Z, 3), ["yaw"] = Math.Round(f.Yaw, 3), ["lit"] = Math.Round(f.LitAt, 2), ["owner"] = f.Owner,
                });
            return new JsonObject { ["fires"] = arr, ["next"] = nextId };
        }

        public void Load(JsonNode data)
        {
            Clear();
            if (data?["fires"] is JsonArray arr)
                foreach (var n in arr)
                {
                    if (n == null) continue;
                    fires.Add(new Fire
                    {
                        Id = (int?)n["id"] ?? nextId++, X = (float?)n["x"] ?? 0f, Z = (float?)n["z"] ?? 0f, Yaw = (float?)n["yaw"] ?? 0f,
                        LitAt = (double?)n["lit"] ?? 0.0, Owner = (string)n["owner"] ?? "",
                    });
                }
            nextId = Math.Max((int?)data?["next"] ?? 1, fires.Count > 0 ? fires.Max(f => f.Id) + 1 : 1);
            Sync();
        }

        // ---- MCP

        public string StateKey => "campfire";
        public JsonNode McpState()
        {
            var p = world.Player;
            var near = Near(p.GlobalPosition, ToggleReach);
            return new JsonObject
            {
                ["fires"] = fires.Count, ["lit"] = fires.Count(f => f.Lit(Now)), ["near"] = near?.Id, ["resting_at"] = SeatFire(p)?.Id,
            };
        }

        JsonObject Describe(Fire f)
        {
            double now = Now;
            var c = Centre(f);
            var o = new JsonObject
            {
                ["id"] = f.Id, ["owner"] = f.Owner, ["position"] = McpCtx.V3(c), ["yaw"] = Math.Round(f.Yaw, 2), ["state"] = f.State(now).ToString(),
                ["flame"] = Math.Round(f.Flame(now), 2), ["glow"] = Math.Round(f.Glow(now), 2), ["age_minutes"] = Math.Round(f.Age(now), 1),
                ["distance"] = Math.Round(Flat(c - world.Player.GlobalPosition), 1),
                ["logs"] = new JsonArray(McpCtx.V3(LogSpot(f, 0)), McpCtx.V3(LogSpot(f, 1))),
            };
            if (nodes.TryGetValue(f.Id, out var n))
            {
                o["light_energy"] = Math.Round(n.Light.LightEnergy, 2);
                o["light_shadows"] = n.Light.ShadowEnabled;
            }
            var pets = new JsonArray();
            if (dogs != null)
                foreach (var d in dogs.Dogs)
                    if (d.Tamed && Flat(d.GlobalPosition - c) < Campfires.PetDist + 0.8f) pets.Add(new JsonObject { ["name"] = d.DogName, ["pose"] = d.Pose.ToString() });
            o["pets_by_it"] = pets;
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("fire_list", "The campfires, nearest first: id, whose, where, state (Burning, Embers, Ash), how big the flames are and how " +
                "bright the glow (0..1), how old in game minutes, where its two logs to sit on lie, and which tame dogs sit by it. Also whether " +
                "the player could light one where they stand (can_light / why_not), the fire within reach of K (near) and the fire the player " +
                "rests by (resting_at: sitting on one of its logs).",
                S.Object(("limit", S.Int("How many to list (default 8).", 1, 64))), (c, a) =>
                {
                    var p = world.Player.GlobalPosition;
                    var arr = new JsonArray();
                    foreach (var f in fires.OrderBy(f => Flat(Centre(f) - p)).Take(a.Int("limit", 8))) arr.Add(Describe(f));
                    var why = ProblemHere(out _, out _, out _);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["count"] = fires.Count, ["fires"] = arr, ["can_light"] = why == null, ["why_not"] = why,
                        ["near"] = Near(world.Player.GlobalPosition, ToggleReach)?.Id, ["resting_at"] = SeatFire(world.Player)?.Id,
                        ["hour"] = Math.Round(world.Time.Hour, 2), ["day"] = world.Time.Day,
                    });
                });
            r.Add("fire_make", "Lights a campfire, as K: in front of the player (or at x, z, the logs to either side of the way yaw faces). " +
                "Fails with the reason when it cannot be lit there (water, too steep, indoors, on a plot, something in the way, another fire too near).",
                S.Object(("x", S.Num("where (default: in front of the player)")), ("z", S.Num("where")), ("yaw", S.Num("radians, the way the one lighting it faces (default the player's)"))),
                async (c, a) =>
                {
                    float x, z, yaw;
                    string why;
                    if (a.Has("x") && a.Has("z"))
                    {
                        x = (float)a.Num("x", 0); z = (float)a.Num("z", 0); yaw = (float)a.Num("yaw", world.Player.Facing);
                        why = Problem(x, z, yaw);
                    }
                    else why = ProblemHere(out x, out z, out yaw);
                    if (why != null) throw new McpToolException(why);
                    int before = fires.Count == 0 ? 0 : fires.Max(f => f.Id);
                    if (SharedWorld.Ask("fire_make", FormattableString.Invariant($"{x:0.###} {z:0.###} {yaw:0.###}")))
                        await c.WaitUntil(() => fires.Any(f => f.Id > before), 5, "the fire to be lit (another game keeps the fires)");
                    else if (Make(Me, x, z, yaw) == null) throw new McpToolException("there is a fire there already");
                    await c.Frames(2);
                    return McpToolResult.Json(Describe(fires.OrderByDescending(f => f.Id).First()));
                }, mutates: true);
            r.Add("fire_toggle", "Puts out a burning fire (to cold ash) or lights a dead one again, as K by it: the one with this id, or the one in reach.",
                S.Object(("id", S.Int("Which fire (fire_list)."))), async (c, a) =>
                {
                    var f = a.OptInt("id") is int id ? fires.Find(x => x.Id == id) ?? throw new McpToolException("no such fire (fire_list)")
                        : Near(world.Player.GlobalPosition, ToggleReach) ?? throw new McpToolException("no fire within reach");
                    bool was = f.Lit(Now);
                    if (SharedWorld.Ask("fire_toggle", f.Id.ToString(CultureInfo.InvariantCulture)))
                        await c.WaitUntil(() => fires.Find(x => x.Id == f.Id) is Fire g && g.Lit(Now) != was, 5, "the fire to change");
                    else Toggle(Me, f.Id);
                    await c.Frames(2);
                    return McpToolResult.Json(Describe(fires.Find(x => x.Id == f.Id) ?? f));
                }, mutates: true);
            r.Add("fire_rest", "Rests by a campfire, as T on one of its logs: the clock moves on (until 06:30 at night, two hours by day) and the " +
                "fire is tended meanwhile. The player must sit on one of its logs, or pass sit=true to sit them on the nearest free one first.",
                S.Object(("sit", S.Bool("First sit the player down on a log of the nearest fire (teleporting them there)."))), async (c, a) =>
                {
                    var p = world.Player;
                    if (SeatFire(p) == null && a.Bool("sit", false)) await SitByFire(c);
                    var fire = SeatFire(p) ?? throw new McpToolException("not sitting by a fire (sit=true sits down first)");
                    if (!fire.Lit(Now)) throw new McpToolException("the fire is out (fire_toggle lights it again)");
                    if (!SharedWorld.MaySkipTime) throw new McpToolException("others are playing: time can only be skipped alone");
                    float from = world.Time.Hour;
                    StartRest(fire);
                    await c.WaitUntil(() => fadeT < 0f, 8, "the rest to end");
                    // (the list may have been replaced meanwhile: the fire as it is now)
                    var now = fires.Find(x => x.Id == fire.Id) ?? fire;
                    return McpToolResult.Json(new JsonObject { ["from_hour"] = Math.Round(from, 2), ["hour"] = Math.Round(world.Time.Hour, 2), ["day"] = world.Time.Day, ["fire"] = Describe(now) });
                }, mutates: true);
        }
    }
}
