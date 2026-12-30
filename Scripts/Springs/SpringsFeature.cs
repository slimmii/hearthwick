// Bottling water where the rivers rise (where: Model/SpringWater.cs). A glass bottle from any town shop (BagItems.GlassBottle), a climb to one
// of the small lakes high up in the mountains, and R at the water: one crouches down (RigPose.Offer), holds the bottle under till it is full,
// and has a bottle of spring water for it. R held goes on with the next one; walking off costs nothing, the bottle is only used up once it is
// full. While the northern lights stand over a spring the stars twinkle on its water, and what one bottles then is star-touched: worth
// more, and stronger in a pan (Cooking/Model/Recipes.cs).
// What is in the bag is each player's own; that somebody crouches by a spring with a bottle the others see from the pose, and whether the
// stars are on the water follows from the shared clock: nothing of it is sent or saved.
// MCP: spring_list, spring_fill, game_state.springs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Fishing;
using Hearthwick.Household.Model;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.Springs.Model;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Springs
{
    [GameFeature("springs", 354)]
    public sealed partial class SpringsFeature : Node3D, IGameFeature, IActionSource, IMcpState
    {
        const string Action = GameInput.Rotate;
        /// <summary>How long a bottle takes, and from when till when it is under water (seconds).</summary>
        public const float FillTime = 2.8f, DipAt = 0.6f, FullAt = 2.1f;
        /// <summary>How far from the water's edge one crouches (metres).</summary>
        const float Edge = 0.05f;
        /// <summary>The stars on a spring's water: how many, and from how far they are seen.</summary>
        const int Glints = 60;
        const float Sight = 260f;

        GameWorld world;
        Spring near;
        float lookT, clock;
        // the bottle one is at: where, how long already, and what is going into it
        Spring at;
        float t;
        bool touched, sounded;
        int filled;

        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public bool Busy => at != null;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Springs";
            if (DisplayServer.GetName() == "headless") return;
            BuildGlints();
            AddChild(voice = new AudioStreamPlayer3D { UnitSize = 4f, MaxDistance = 30f });
            world.AfterStart(() =>
            {
                foreach (var id in new[] { BagItems.GlassBottle, BagItems.SpringWater, BagItems.StarWater }) _ = SpringMeshes.Of(id);
                SeaSound.Get(ref gurgle, HomeSounds.RenderPour); SeaSound.Get(ref chime, HomeSounds.RenderFound);
            });
        }

        public void NewGame() { Stop(); near = null; }
        public void Load(JsonNode data) => NewGame();

        // ---------------------------------------------------------------- may one?

        /// <summary>Do the stars touch this spring's water now? (Northern lights held up by hand count too: --aurora, sky_debug.)</summary>
        public bool Touched(Spring s) => world.Time.AuroraForce >= 0f ? world.Time.AuroraForce * world.Time.Night > SpringWater.Lit : SpringWater.Touched(s, world.Time.Day, world.Time.Hour);

        /// <summary>What a bottle filled at this spring now becomes.</summary>
        string Fills(Spring s) => Touched(s) ? BagItems.StarWater : BagItems.SpringWater;

        /// <summary>Is one on one's feet, with nothing else in hand?</summary>
        bool Free()
        {
            var p = world.Player;
            return world.Mode == GameMode.Play && !p.Fainted && p.Spirit == null && p.Riding == null && !p.Swimming && !p.Diving && p.Seated == null && p.OnLadder == null
                && !p.Climbing && !p.OnCliff && !p.Gliding && !p.InBed && !p.HandsFull && FishingFeature.Current?.NetState is not { Phase: not FishPhase.None };
        }

        /// <summary>Why no bottle can be filled with this (English, Loc.N), or null.</summary>
        string Lacking(string water)
        {
            if (Bag == null || !Bag.Has(BagItems.GlassBottle)) return Loc.N("no glass bottle: every town shop sells them");
            return Bag.Room(water) <= 0 ? Loc.N("There's no more room for that in your bag") : null;
        }

        /// <summary>Holds a bottle under: null, or why not (English, Loc.N).</summary>
        public string Fill()
        {
            var s = SpringHere();
            if (s == null) return Loc.N("There is no spring here");
            if (Busy || !Free() || !world.Player.IsOnFloor() || world.Player.Rig.Pose != RigPose.Normal) return Loc.N("Not now");
            bool stars = Touched(s);
            if (Lacking(stars ? BagItems.StarWater : BagItems.SpringWater) is string why) return why;
            at = s; t = 0f; touched = stars; sounded = false;
            world.Player.Rig.Pose = RigPose.Offer;
            return null;
        }

        Spring SpringHere() { var p = world.Player.GlobalPosition; return SpringWater.Near(world.HF, p.X, p.Y, p.Z); }

        void Stop()
        {
            if (at != null && world?.Player?.Rig is { Pose: RigPose.Offer } rig) rig.Pose = RigPose.Normal;
            at = null; t = 0f;
        }

        /// <summary>It is full: the empty one goes out of the bag, the water into it.</summary>
        void Done()
        {
            string water = touched ? BagItems.StarWater : BagItems.SpringWater;
            Stop();
            if (Lacking(water) is string why) { world.Toast(Loc.T(why)); return; }
            Bag.Take(BagItems.GlassBottle);
            world.Feature<BagFeature>().Put(water);
            filled++;
            if (touched) Sound(ref chime, HomeSounds.RenderFound, world.Player.GlobalPosition + Vector3.Up, 0.5f);
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed("spring_water");
            if (touched) j?.Deed("star_water");
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.25f);
            clock += dt;
            var p = world.Player;
            if (p == null) return;
            if ((lookT -= dt) <= 0f) { lookT = 0.2f; near = world.Mode == GameMode.Play ? SpringHere() : null; }
            if (at != null) Step(p, dt);
            else if (near != null && Free())
            {
                if (GameInput.JustPressed(Action)) { if (Fill() is string why) world.Toast(Loc.T(why)); again = true; }
                // (held on: the next bottle, till there are no more of them)
                else if (again && Holding) { if (p.Rig.Pose == RigPose.Normal && Lacking(Fills(near)) == null) Fill(); }
                else again = false;
            }
            Bottles(dt);
            Shine();
        }

        bool again;
        static bool Holding => !GameInput.Typing && GameInput.Only == null && Input.IsActionPressed(Names.Of(Action));

        void Step(PlayerCharacter p, float dt)
        {
            t += dt;
            // (walked off, jumped, swept away: nothing is lost by it)
            if (!Free() || p.Rig.Pose != RigPose.Offer || !p.IsOnFloor() && t > 0.4f || new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.8f) { Stop(); return; }
            // down to the water's edge, looking at it
            var here = new P2(p.GlobalPosition.X, p.GlobalPosition.Z);
            var to = new Vector3(at.At.X - here.X, 0f, at.At.Z - here.Z).Normalized();
            p.Facing = Mathf.LerpAngle(p.Facing, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 10f));
            float off = at.FromWater(here) - Edge;
            if (Mathf.Abs(off) > 0.05f && t < 1.4f) p.MoveAndCollide(to * Mathf.Clamp(off, -1.8f * dt, 1.8f * dt));
            if (!sounded && t > DipAt) { sounded = true; Sound(ref gurgle, HomeSounds.RenderPour, p.GlobalPosition, 0.6f); }
            if (t > FillTime) Done();
        }

        // ---------------------------------------------------------------- the bottle in the hand, for whoever crouches by a spring

        sealed class Held { public MeshInstance3D Node; public float T, RingT; }
        readonly Dictionary<IAvatar, Held> held = new();

        void Bottles(float dt)
        {
            if (glints == null) return;
            Bottle(world.Player, dt);
            foreach (var o in SharedWorld.Others) Bottle(o, dt);
            List<IAvatar> gone = null;
            foreach (var who in held.Keys) if (!ReferenceEquals(who, world.Player) && !SharedWorld.Others.Contains(who)) (gone ??= new()).Add(who);
            if (gone != null) foreach (var who in gone) { held[who].Node.QueueFree(); held.Remove(who); }
        }

        void Bottle(IAvatar who, float dt)
        {
            bool mine = ReferenceEquals(who, world.Player);
            var rig = who.Present ? who.Rig : null;
            Spring s = null;
            if (rig != null && IsInstanceValid(rig) && rig.IsInsideTree() && rig.Pose == RigPose.Offer)
            {
                var g = who.Ground;
                s = mine ? at : SpringWater.Near(world.HF, g.X, g.Y, g.Z);
            }
            held.TryGetValue(who, out var h);
            if (s == null) { if (h != null) { h.Node.Visible = false; h.T = 0f; } return; }
            if (h == null) { AddChild((h = new Held { Node = new MeshInstance3D { Name = "Bottle" } }).Node); held[who] = h; }
            h.T = mine ? t : h.T + dt;
            bool full = h.T > FullAt;
            var mesh = SpringMeshes.Of(!full ? BagItems.GlassBottle : (mine ? touched : Touched(s)) ? BagItems.StarWater : BagItems.SpringWater);
            if (h.Node.Mesh != mesh) h.Node.Mesh = mesh;
            // held round its middle; under water on its side, its mouth away from one, and upright again
            float dip = Mathf.SmoothStep(DipAt - 0.3f, DipAt, h.T) * (1f - Mathf.SmoothStep(FullAt - 0.35f, FullAt, h.T)), size = Mathf.Max(0.5f, rig.Scale.Y) * 0.95f;
            var turn = new Basis(Vector3.Up, rig.GlobalRotation.Y) * new Basis(Vector3.Right, -1.25f * dip);
            var hand = rig.HandPosition(1);
            hand.Y -= dip * Mathf.Clamp(hand.Y - s.Level - 0.02f, 0f, 0.25f);
            h.Node.GlobalTransform = new Transform3D(turn * Basis.FromScale(Vector3.One * size), hand - turn.Y * 0.12f * size);
            h.Node.Visible = true;
            if (dip > 0.6f && (h.RingT -= dt) <= 0f)
            {
                h.RingT = 0.4f;
                var on = hand + who.FacingDir * 0.15f;
                if (s.FromWater(new P2(on.X, on.Z)) < 0.1f) world.Feature<WaterFx>()?.Ripple(new Vector3(on.X, s.Level, on.Z), 0.05f, 0.5f, 1.1f, 0.5f);
            }
        }

        // ---------------------------------------------------------------- the stars on the water

        Swarm glints;
        bool shining;

        void BuildGlints()
        {
            var b = new MeshBuilder();
            Vector3 tip = new(0, 1f, 0), tail = new(0, -1f, 0);
            Vector3[] ring = { new(0.3f, 0, 0), new(0, 0, 0.3f), new(-0.3f, 0, 0), new(0, 0, -0.3f) };
            for (int i = 0; i < 4; i++) { b.Triangle(tip, ring[i], ring[(i + 1) % 4], Colors.White); b.Triangle(tail, ring[(i + 1) % 4], ring[i], Colors.White); }
            glints = new Swarm("Stars", b.ToMesh(), new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sparkle.gdshader"), RenderPriority = 2 }, Glints);
            AddChild(glints.Node);
            glints.Node.Visible = false;
        }

        /// <summary>The spring nearest to the camera, when the stars are on it: they twinkle just over its water and drift up a little, larger from
        /// afar, so one sees from below that it is worth the climb.</summary>
        void Shine()
        {
            if (glints == null || world.Cam?.Camera is not Camera3D cam) return;
            Spring s = null;
            if (world.Time.Night > 0.3f)
            {
                float least = Sight;
                foreach (var x in SpringWater.Get(world.HF)) { float d = cam.GlobalPosition.DistanceTo(new Vector3(x.At.X, x.Level, x.At.Z)); if (d < least) { least = d; s = x; } }
            }
            bool on = s != null && Touched(s) && Hearthwick.World.Sight.Sees(new Vector3(s.At.X, s.Level, s.At.Z), 14f, 4f);
            if (on != shining) glints.Node.Visible = shining = on;
            if (!on) return;
            float size = Mathf.Clamp(cam.GlobalPosition.DistanceTo(new Vector3(s.At.X, s.Level, s.At.Z)) / 16f, 1f, 5f);
            for (int i = 0; i < Glints; i++)
            {
                float period = 2.2f + 1.6f * H(i, 0), n = clock / period + H(i, 1);
                int seed = i * 31 + (int)n;
                float f = n - (int)n, flash = Mathf.Sin(Mathf.Pi * f), a = Mathf.Tau * H(seed, 2);
                var way = new P2(Mathf.Cos(a), Mathf.Sin(a));
                float r = s.Shore(s.At + way) * 0.85f * Mathf.Sqrt(H(seed, 3));
                var c = H(seed, 4) < 0.4f ? star : SpringMeshes.Lights[seed & 1];
                float big = (0.09f + 0.07f * H(seed, 5)) * flash * size;
                glints.Set(i, new Transform3D(new Basis(Vector3.Up, clock + i).Scaled(new Vector3(big, big * 1.7f, big)), new Vector3(s.At.X + way.X * r, s.Level + 0.08f + (0.1f + 0.7f * H(seed, 6)) * f, s.At.Z + way.Z * r)),
                    new Color(c, flash), default);
            }
            glints.Commit();
        }
        static readonly Color star = Palette.Hex("#fff3c4");
        static float H(int i, int k) => Faceted.H(i, 9100 + k);

        AudioStreamPlayer3D voice;
        static Task<AudioStreamWav> gurgle, chime;
        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, Vector3 from, float loud)
        {
            if (voice == null || SeaSound.Get(ref what, render) is not { } made) return;
            voice.Stream = made; voice.GlobalPosition = from; voice.VolumeDb = Mathf.LinearToDb(loud);
            voice.Play();
        }

        // ---------------------------------------------------------------- the keys

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (at != null) { yield return PlayerAction.Note(Loc.T(touched ? "The stars go into the bottle with the water" : "The bottle fills up")); yield break; }
            if (near == null || !Free()) yield break;
            bool stars = Touched(near);
            yield return PlayerAction.Key(Action, Loc.T(stars ? "Fill a bottle with star-touched water" : "Fill a bottle with spring water"), ActionSlot.Context, 6,
                Lacking(stars ? BagItems.StarWater : BagItems.SpringWater) is string why ? Loc.T(why) : null) with { Icon = "bottle" };
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "springs";
        public JsonNode McpState() => new JsonObject
        {
            ["at"] = near?.Name, ["star_touched"] = near != null && Touched(near), ["filling"] = Busy,
            ["glass_bottles"] = Bag?.Count(BagItems.GlassBottle) ?? 0, ["spring_water"] = Bag?.Count(BagItems.SpringWater) ?? 0, ["star_water"] = Bag?.Count(BagItems.StarWater) ?? 0,
        };

        JsonObject Listed()
        {
            var p = world.Player.GlobalPosition;
            var o = (JsonObject)McpState();
            o["northern_lights_now"] = SpringWater.Get(world.HF).Any(Touched);
            o["springs"] = new JsonArray(SpringWater.Get(world.HF).OrderBy(s => (new Vector3(s.At.X, s.Level, s.At.Z) - p).LengthSquared()).Select(s => (JsonNode)new JsonObject
            {
                ["id"] = s.Id, ["name"] = s.Name, ["x"] = Math.Round(s.Stand.X, 1), ["z"] = Math.Round(s.Stand.Z, 1), ["height"] = Math.Round(s.Level),
                ["distance"] = Math.Round(new Vector3(s.Stand.X, s.Level, s.Stand.Z).DistanceTo(p), 1), ["star_touched"] = Touched(s),
            }).ToArray());
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("spring_list", "The springs the rivers rise from, small lakes high up in the mountains, nearest first: where one stands to fill a bottle (x, z, height), and whether the stars touch the water now, which they do " +
                "only while the northern lights are in the sky, on some nights. Buy glass bottles in any town shop (shop_buy glass_bottle), climb up (climb_to with a spring's name) and fill them with spring_fill. " +
                "Spring water sells well down in the valley (trader_list) and makes any dish a star stronger (cook with water); star-touched water does both even better.",
                S.Object(), (c, a) => McpToolResult.Json(Listed()));

            r.Add("spring_fill", "Fills glass bottles from the bag at the spring one stands by (the R key), a few seconds each: spring_water, or star_water while the northern lights stand over it. count: how many (default 1). " +
                "go: puts the player at the nearest spring first, or the one named in spring (for tests).", S.Object(
                ("count", S.Num("How many bottles (default 1).", 1, 48)), ("go", S.Bool("Go to a spring first.")), ("spring", S.Str("Which one (with go): its id or name."))), async (c, a) =>
            {
                if (a.Bool("go", false))
                {
                    Stop();
                    var all = SpringWater.Get(world.HF);
                    var pp = new P2(world.Player.GlobalPosition.X, world.Player.GlobalPosition.Z);
                    var s = a.Str("spring") is string q ? all.FirstOrDefault(x => x.Id == q || x.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) : all.OrderBy(x => (x.At - pp).Length).FirstOrDefault();
                    if (s == null) throw new McpToolException("no such spring (spring_list)");
                    float yaw = Mathf.Atan2(-(s.At.X - s.Stand.X), -(s.At.Z - s.Stand.Z));
                    world.Player.Teleport(new Vector3(s.Stand.X, world.HF.Height(s.Stand.X, s.Stand.Z) + 0.1f, s.Stand.Z), yaw);
                    world.Cam.Yaw = yaw; world.Cam.Snap();
                    await c.WaitUntil(() => world.Player.IsOnFloor(), 5f, "the ground");
                    await c.Seconds(0.3f);
                    if (!a.Has("count")) return McpToolResult.Json(Listed());
                }
                int want = (int)a.Num("count", 1), was = filled;
                string stop = null;
                for (int i = 0; i < want; i++)
                {
                    if (Fill() is string why) { stop = why; break; }
                    int before = filled;
                    await c.WaitUntil(() => !Busy, FillTime + 10f, "the bottle");
                    if (filled == before) { stop = "it was put down before it was full"; break; }
                    // (up again, before the next)
                    await c.Frames(2);
                }
                if (filled == was && stop != null) throw new McpToolException(stop);
                var o = (JsonObject)McpState();
                o["filled"] = filled - was;
                if (stop != null) o["stopped"] = stop;
                return McpToolResult.Json(o);
            }, mutates: true);
        }
    }
}
