// Ambient life: the animals of the farms and ponds (Animals.cs: chickens, ducks with ducklings, sheep, cows, pigs with
// their piglets, living in the yards the world plan set out; the mountain goats on their ledges; the polar bears in the
// dens of the caves, PolarBear.cs; the pods of dolphins off the coast, Dolphin.cs) and the small flying things (Flyers.cs: butterflies by day,
// fireflies at night, bees at the hives, flocks of birds and little ground birds that fly up when you come close). Only
// what is near the player is animated; the rest waits, hidden. What is out of sight or far off takes fewer, longer steps
// (Animal.Patience). Chickens go to roost at night; a player's new plot moves
// the animals standing on it aside.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    [GameFeature("ambient", 230)]
    public sealed partial class AmbientFeature : Node3D, IGameFeature, Hopping.IHopSource
    {
        public IEnumerable<Hopping.IHoppable> Hoppables => Animals;

        GameWorld world;
        WorldPlan plan;
        Flyers flyers;
        public readonly List<Animal> Animals = new();
        /// <summary>Animals cast shadows within this many metres of the player.</summary>
        const float ShadowRange = 40f;
        /// <summary>Where the other players are this frame, and how much the animals shy from them (asked once, not for every animal).</summary>
        readonly List<(Vector3 At, float Fright)> others = new();

        public void Init(GameWorld w)
        {
            world = w;
            plan = WorldPlan.Get(w.HF);
            var rnd = new Random(WorldGen.Seed + 909);
            foreach (var y in plan.Yards)
            {
                switch (y.Kind)
                {
                    case "chickens":
                        for (int i = 0; i < y.Count; i++) Spawn(new Chicken(), y, rnd.Next());
                        break;
                    case "sheep":
                        for (int i = 0; i < y.Count; i++) Spawn(new Sheep(), y, rnd.Next());
                        break;
                    case "cows":
                        for (int i = 0; i < y.Count; i++) Spawn(new Cow(), y, rnd.Next());
                        break;
                    case "pigs":
                        {
                            // a sow (two in a bigger pen) and her piglets, of her breed
                            int look = rnd.Next(Pig.Looks), adults = y.Count >= 5 ? 2 : 1;
                            var sow = Spawn(new Pig { Look = look, Spot = y.Spot }, y, rnd.Next());
                            for (int i = 1; i < adults; i++) Spawn(new Pig { Spot = y.Spot }, y, rnd.Next());
                            for (int i = adults; i < y.Count; i++) Spawn(new Pig { Look = look, Piglet = true, Leader = sow, Spot = y.Spot }, y, rnd.Next());
                            break;
                        }
                    case "goats":
                        {
                            // grown goats, and from three on a kid (two in a big herd) that follows the first of them
                            int kids = y.Count >= 5 ? 2 : y.Count >= 3 ? 1 : 0;
                            Animal nanny = null;
                            for (int i = 0; i < y.Count; i++)
                            {
                                var g = Spawn(new Goat { Kid = i >= y.Count - kids, Leader = i >= y.Count - kids ? nanny : null }, y, rnd.Next());
                                nanny ??= g;
                            }
                            break;
                        }
                    case "pondducks":
                        {
                            var mother = Spawn(new Duck { PondLevel = WorldDecor.PondLevel(w.HF) }, y, rnd.Next());
                            Animal lead = mother;
                            for (int i = 0; i < 2; i++)
                            {
                                var d = new Duck { Duckling = true, PondLevel = mother.PondLevel };
                                Spawn(d, y, rnd.Next());
                                d.Leader = lead; d.State = AnimalState.Follow;
                                lead = d;
                            }
                            for (int i = 0; i < y.Count - 3; i++) Spawn(new Duck { PondLevel = mother.PondLevel }, y, rnd.Next());
                            break;
                        }
                    case "ducks":
                        {
                            // a mother with a row of ducklings, the rest grown ducks
                            if (float.IsNaN(w.HF.WaterAt(y.Center.X, y.Center.Z))) break;
                            var mother = Spawn(new Duck(), y, rnd.Next());
                            Animal lead = mother;
                            int kids = Math.Min(4, Math.Max(2, y.Count - 2));
                            for (int i = 0; i < kids; i++)
                            {
                                var d = new Duck { Duckling = true };
                                Spawn(d, y, rnd.Next());
                                d.Leader = lead; d.State = AnimalState.Follow;
                                d.Position = lead.Position + new Vector3(0.3f, 0, 0.5f);
                                lead = d;
                            }
                            for (int i = 0; i < y.Count - kids - 1; i++) Spawn(new Duck(), y, rnd.Next());
                            break;
                        }
                }
            }
            // the polar bears, in the dens of the caves: the grown ones, and their cubs after the first of them
            if (w.Terrain.Caves is Caves.CaveLayout caves)
                foreach (var c in caves.Caves)
                {
                    PolarBear mother = null;
                    for (int i = 0; i < c.Bears + c.Cubs; i++)
                    {
                        bool cub = i >= c.Bears;
                        var bear = new PolarBear { Cave = c, Cub = cub, Leader = cub ? mother : null };
                        bear.Name = $"PolarBear_{Animals.Count}";
                        bear.Index = Animals.Count;
                        AddChild(bear);
                        var den = c.Rooms[c.Den];
                        bear.Setup(w, plan, den.At, den.Radius * 0.6f, rnd.Next());
                        bear.Settle(cub ? i - c.Bears : i);
                        Animals.Add(bear);
                        mother ??= bear;
                    }
                }
            // the dolphins, in pods off the coast: the grown ones (the first leads), then a calf beside the leader
            foreach (var pod in Sea.Pods(w.HF))
            {
                var group = new DolphinPod();
                for (int i = 0; i < pod.Count + pod.Calves; i++)
                {
                    bool calf = i >= pod.Count;
                    var d = new Dolphin { Pod = group, Calf = calf, Slot = calf ? 0 : i };
                    d.Name = $"Dolphin_{Animals.Count}";
                    AddChild(d);
                    d.Setup(w, plan, pod.At, pod.Radius, rnd.Next());
                    group.Members.Add(d);
                    Animals.Add(d);
                }
            }
            flyers = new Flyers(this, w, plan);
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                foreach (var a in Animals) if (a.Away || ch.Contains(a.Position.X, a.Position.Z)) a.Regrounded();
            });
            GD.Print($"[ambient] {Animals.Count} animals in {plan.Yards.Count} yards");
        }

        Animal Spawn(Animal a, PlanYard y, int seed)
        {
            a.Name = $"{a.GetType().Name}_{Animals.Count}";
            a.Index = Animals.Count;
            AddChild(a);
            a.Setup(world, plan, y.Center, y.Radius, seed);
            Animals.Add(a);
            return a;
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            // (where the player's eyes are: in an animal they hopped into, Hopping/)
            var player = world.Player.Here;
            bool night = world.Time.Night > 0.6f, follower = SharedWorld.Follower;
            float myFright = ((IAvatar)world.Player).Fright;
            others.Clear();
            foreach (var o in SharedWorld.Others) others.Add((o.Ground, o.Fright));
            foreach (var a in Animals)
            {
                var at = a.Position;
                float d = new Vector2(at.X - player.X, at.Z - player.Z).Length();
                // (a chicken someone is in stays up at night)
                bool asleep = ((night && a is Chicken) || a.Away) && a.Hopper == null;
                bool show = d < a.ShowRange && !asleep;
                if (a.Visible != show) a.Visible = show;
                // someone is in it: their game moves it (Hopping/HopFeature.cs, Net/RemotePlayer.cs)
                if (a.Hopper != null) { if (show) a.SetShadows(d < ShadowRange); continue; }
                if (follower)
                {
                    // someone else's game runs it: ours follows
                    if (!show) continue;
                    a.SetShadows(d < ShadowRange);
                    a.Waited += dt;
                    if (a.Waited + dt < a.Patience(at)) continue;
                    a.FollowNet(a.Waited);
                    a.Waited = 0f;
                    continue;
                }
                // ours runs it: near any player (the others' too), shying from the nearest one (as much as what they are
                // frightens it: a person, a dog, a bear, a fellow sheep)
                var near = player;
                float fright = myFright, nearest = SharedWorld.LocalAbsent ? float.MaxValue : d, theirs = float.MaxValue;
                foreach (var o in others)
                {
                    float od = new Vector2(o.At.X - at.X, o.At.Z - at.Z).Length();
                    theirs = Mathf.Min(theirs, od);
                    if (od < nearest) { nearest = od; near = o.At; fright = o.Fright; }
                }
                if (asleep || nearest >= a.ShowRange) { a.Stray(); continue; }
                if (show) a.SetShadows(d < ShadowRange);
                // (one another player sees too: every frame, their copy follows it)
                a.Waited += dt;
                if (a.Waited + dt < a.Patience(at) && theirs >= a.ShowRange) continue;
                a.Step(a.Waited, near, fright);
                a.Waited = 0f;
            }
            if (!Sight.Blind) flyers.Tick(dt, player);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("ambient_list", "The ambient animals (chickens, ducks, sheep, cows, pigs, goats, polar bears, dolphins): kind, position, state (Idle, Walk, Graze, " +
                "Flee, Follow, Rest, Rear, Leap) and distance to the player, nearest first (limit, default 12); how many of each there are, and the " +
                "yards they live in by kind (chickens, ducks, sheep, cows, pigs...).", S.Object(("limit", S.Int("How many to list.", 1, 200))), (c, a) =>
                {
                    var p = world.Player.GlobalPosition;
                    var counts = new JsonObject();
                    foreach (var an in Animals) { string k = an.GetType().Name; counts[k] = ((int?)counts[k] ?? 0) + 1; }
                    var yards = new JsonObject();
                    foreach (var y in plan.Yards) yards[y.Kind] = ((int?)yards[y.Kind] ?? 0) + 1;
                    var sorted = new List<Animal>(Animals);
                    sorted.Sort((x, y) => x.Position.DistanceTo(p).CompareTo(y.Position.DistanceTo(p)));
                    var arr = new JsonArray();
                    int limit = a.Int("limit", 12);
                    foreach (var an in sorted)
                    {
                        if (arr.Count >= limit) break;
                        var o = new JsonObject { ["kind"] = an.GetType().Name, ["position"] = McpCtx.V3(an.Position), ["state"] = an.State.ToString(), ["distance"] = Math.Round(an.Position.DistanceTo(p), 1) };
                        if (an is Pig pig && pig.Piglet) o["piglet"] = true;
                        if (an is PolarBear bear) { o["cave"] = bear.Cave.Name; if (bear.Cub) o["cub"] = true; }
                        if (an is Dolphin dol) { if (dol.Calf) o["calf"] = true; if (dol.Visiting) o["visiting"] = true; }
                        if (an.Away) o["away"] = true;
                        arr.Add(o);
                    }
                    return McpToolResult.Json(new JsonObject { ["counts"] = counts, ["yards"] = yards, ["nearest"] = arr });
                });
        }
    }
}
