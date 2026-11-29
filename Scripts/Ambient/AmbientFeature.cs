// Ambient life: the animals of the farms and ponds (Animals.cs: chickens, ducks with ducklings, sheep, cows, living in
// the yards the world plan set out) and the small flying things (Flyers.cs: butterflies by day, fireflies at night,
// bees at the hives, flocks of birds and little ground birds that fly up when you come close). Only what is near the
// player is animated; the rest waits, hidden. Chickens go to roost at night.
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
    public sealed partial class AmbientFeature : Node3D, IGameFeature
    {
        GameWorld world;
        WorldPlan plan;
        Flyers flyers;
        public readonly List<Animal> Animals = new();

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
            flyers = new Flyers(this, w, plan);
            GD.Print($"[ambient] {Animals.Count} animals in {plan.Yards.Count} yards");
        }

        Animal Spawn(Animal a, PlanYard y, int seed)
        {
            a.Name = $"{a.GetType().Name}_{Animals.Count}";
            AddChild(a);
            a.Setup(world, plan, y.Center, y.Radius, seed);
            Animals.Add(a);
            return a;
        }

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            var player = world.Player.Riding?.GlobalPosition ?? world.Player.GlobalPosition;
            bool night = world.Time.Night > 0.6f;
            foreach (var a in Animals)
            {
                float d = new Vector2(a.Position.X - player.X, a.Position.Z - player.Z).Length();
                bool show = d < a.ShowRange && !(night && a is Chicken);
                if (a.Visible != show) a.Visible = show;
                if (show) a.Step(dt, player);
            }
            flyers.Tick(dt, player);
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("ambient_list", "The ambient animals (chickens, ducks, sheep, cows): kind, position, state and distance to the player, nearest first " +
                "(limit, default 12), and how many of each there are.", S.Object(("limit", S.Int("How many to list.", 1, 200))), (c, a) =>
                {
                    var p = world.Player.GlobalPosition;
                    var counts = new JsonObject();
                    foreach (var an in Animals) { string k = an.GetType().Name; counts[k] = ((int?)counts[k] ?? 0) + 1; }
                    var sorted = new List<Animal>(Animals);
                    sorted.Sort((x, y) => x.Position.DistanceTo(p).CompareTo(y.Position.DistanceTo(p)));
                    var arr = new JsonArray();
                    int limit = a.Int("limit", 12);
                    foreach (var an in sorted)
                    {
                        if (arr.Count >= limit) break;
                        arr.Add(new JsonObject { ["kind"] = an.GetType().Name, ["position"] = McpCtx.V3(an.Position), ["state"] = an.State.ToString(), ["distance"] = Math.Round(an.Position.DistanceTo(p), 1) });
                    }
                    return McpToolResult.Json(new JsonObject { ["counts"] = counts, ["nearest"] = arr });
                });
        }
    }
}
