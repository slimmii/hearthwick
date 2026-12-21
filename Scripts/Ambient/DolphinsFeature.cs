// Petting the dolphins of the sea (Dolphin.cs): E next to one, in the water, on a low quay over it or from a rowboat. It rises up out
// of the water nodding and chattering while hearts rise from it, then leaps for joy; the first one petted goes in the
// journal (the animal "dolphin", and with it the deed "dolphin_friend").
//
// The dolphins are ambient animals, run by the game that simulates the living world (SharedWorld): another player's E
// asks it ("dolphin_pet": the animal's index), it makes the dolphin happy and tells every game ("dolphin_love"), which
// shows the hearts. What it does after follows from its state, which is sent as the other animals' is. Nothing is saved.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Boats;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    [GameFeature("dolphins", 245)]
    public sealed partial class DolphinsFeature : Node3D, IGameFeature, IInteractable
    {
        /// <summary>How near (on the water) and how far above it one can reach down to a dolphin to pet it.</summary>
        public const float Reach = 2.6f, ReachUp = 2.6f;

        GameWorld world;
        AmbientFeature ambient;
        Hearts hearts;
        Dolphin candidate;

        IAvatar Me => world.Player;

        public void Init(GameWorld w)
        {
            world = w;
            ambient = w.Feature<AmbientFeature>();
            if (ambient == null) return;
            AddChild(hearts = new Hearts { Name = "Hearts" });
            w.Interactables.Add(this);
            SharedWorld.On("dolphin_pet", (who, arg) => Pet(At(arg), who));
            SharedWorld.OnEvent("dolphin_love", arg => Love(At(arg)));
        }

        Dolphin At(string index) => int.TryParse(index, out int i) && i >= 0 && i < ambient.Animals.Count ? ambient.Animals[i] as Dolphin : null;

        string Index(Dolphin d) => ambient.Animals.IndexOf(d).ToString();

        /// <summary>Can someone at p reach down to this dolphin?</summary>
        static bool InReach(Dolphin d, Vector3 p, float slack = 0f)
        {
            float flat = new Vector2(d.Position.X - p.X, d.Position.Z - p.Z).Length();
            return flat < Reach + slack && p.Y - d.Position.Y < ReachUp + slack && d.Position.Y - p.Y < 1.5f + slack;
        }

        // ---- E next to one

        public Vector3 InteractPoint => candidate?.Position ?? new Vector3(0, -1e6f, 0);
        public float InteractRadius => Reach + 0.5f;
        public string InteractPrompt => candidate == null ? "" : candidate.Calf ? Loc.T("Pet the dolphin calf") : Loc.T("Pet the dolphin");
        public string InteractTitle => candidate == null ? null : candidate.Calf ? Loc.T("Dolphin calf") : Loc.T("Dolphin");
        public string InteractVerb => Loc.T("Pet");
        public bool CanInteract(PlayerCharacter p) => candidate != null;
        /// <summary>From a rowboat too: one reaches over the side.</summary>
        public bool WhileRiding => world.Player.Riding is Boat;
        public Vector3 MarkerPoint => InteractPoint + Vector3.Up * 0.8f;

        public void Interact(PlayerCharacter p)
        {
            if (candidate == null) return;
            var d = candidate;
            if (!SharedWorld.Ask("dolphin_pet", Index(d))) Pet(d, Me);
            Noted(d);
        }

        /// <summary>The local player petted one: into the journal.</summary>
        void Noted(Dolphin d)
        {
            if (world.Feature<JournalFeature>() is not JournalFeature j) return;
            j.Note(JournalBook.Animal, "dolphin", JournalBook.AnimalName("dolphin"));
            j.Deed("dolphin_friend");
        }

        /// <summary>A pat for a dolphin (the game that runs the animals does this): it rises up happy, then leaps.</summary>
        public void Pet(Dolphin d, IAvatar who)
        {
            if (d == null || who == null || SharedWorld.Follower || d.State is AnimalState.Leap or AnimalState.Rear) return;
            if (!InReach(d, who.Ground, 2.5f)) return;   // (it swam off meanwhile)
            d.Petted();
            Love(d);
            SharedWorld.Tell(null, "dolphin_love", Index(d));
        }

        void Love(Dolphin d)
        {
            if (d == null || !d.Visible) return;
            hearts.Rise(d, 0.75f * d.Scale.Y, 3);
        }

        public void Tick(double delta)
        {
            if (ambient == null) return;
            float dt = Mathf.Min((float)delta, 0.1f);
            hearts.Step(dt);
            // which dolphin E would pet: the nearest one in reach that is not in the air
            candidate = null;
            var p = world.Player;
            if (world.Mode != GameMode.Play || (p.Riding != null && p.Riding is not Boat)) return;
            var at = p.GlobalPosition;
            float best = float.MaxValue;
            foreach (var a in ambient.Animals)
            {
                if (a is not Dolphin d || !d.Visible || d.State == AnimalState.Leap || !InReach(d, at)) continue;
                float dd = new Vector2(d.Position.X - at.X, d.Position.Z - at.Z).Length();
                if (dd < best) { best = dd; candidate = d; }
            }
        }

        // ---- MCP

        JsonObject Describe(Dolphin d)
        {
            var p = world.Player.GlobalPosition;
            var o = new JsonObject
            {
                ["index"] = ambient.Animals.IndexOf(d),
                ["kind"] = d.Kind,
                ["position"] = McpCtx.V3(d.Position),
                ["state"] = d.State.ToString(),
                ["distance"] = Math.Round(new Vector2(d.Position.X - p.X, d.Position.Z - p.Z).Length(), 1),
                ["pod"] = McpCtx.V3(new Vector3(d.Home.X, d.Position.Y, d.Home.Z)),
            };
            if (d.Visiting) o["visiting"] = true;
            if (InReach(d, p)) o["in_reach"] = true;
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("dolphin_list", "The dolphins of the sea off the coast, nearest first (limit, default 8): index, kind (dolphin | dolphin calf), position, " +
                "state (Idle, Walk, Rear: petted and happy, Leap: out of the water), whether one is visiting the player (they come up to someone in the " +
                "water nearby) and whether it is in reach to pet (E); and the pods: where each lives, how many, how far off. Swim out to a pod, or stand on " +
                "a low quay over deep water, and wait: one comes over to look.",
                S.Object(("limit", S.Int("How many dolphins to list.", 1, 100))), (c, a) =>
                {
                    if (ambient == null) throw new McpToolException("no ambient life in this game");
                    var p = world.Player.GlobalPosition;
                    var all = ambient.Animals.OfType<Dolphin>().OrderBy(d => d.Position.DistanceSquaredTo(p)).ToList();
                    var arr = new JsonArray();
                    foreach (var d in all.Take(a.Int("limit", 8))) arr.Add(Describe(d));
                    var pods = new JsonArray();
                    foreach (var pod in Sea.Pods(world.HF).OrderBy(q => (q.At - new P2(p.X, p.Z)).Length))
                        pods.Add(new JsonObject
                        {
                            ["at"] = new JsonArray(Math.Round(pod.At.X, 1), Math.Round(pod.At.Z, 1)),
                            ["dolphins"] = pod.Count, ["calves"] = pod.Calves,
                            ["distance"] = Math.Round((pod.At - new P2(p.X, p.Z)).Length, 0),
                            ["off_the_coast"] = Math.Round(-WorldLayout.CoastDist(pod.At.X, pod.At.Z), 0),
                        });
                    return McpToolResult.Json(new JsonObject { ["count"] = all.Count, ["nearest"] = arr, ["pods"] = pods, ["petting"] = candidate != null ? Describe(candidate) : null });
                });
            r.Add("dolphin_pet", "Pets a dolphin (as pressing E next to it): the nearest one in reach, or the one with this index (dolphin_list). It rises " +
                "up out of the water nodding and chattering, hearts rise from it, and it leaps for joy; the first one goes in the journal (deed " +
                "dolphin_friend). go=true (testing) first puts the player in the water right beside it.",
                S.Object(("index", S.Int("Which dolphin (dolphin_list). Default: the nearest one.")), ("go", S.Bool("Swim right up to it first (a teleport)."))),
                async (c, a) =>
                {
                    if (ambient == null) throw new McpToolException("no ambient life in this game");
                    var p = world.Player.GlobalPosition;
                    Dolphin pick = a.OptInt("index") is int i
                        ? (i >= 0 && i < ambient.Animals.Count && ambient.Animals[i] is Dolphin di ? di : throw new McpToolException("no such dolphin (dolphin_list)"))
                        : ambient.Animals.OfType<Dolphin>().OrderBy(d => d.Position.DistanceSquaredTo(p)).FirstOrDefault() ?? throw new McpToolException("there are no dolphins");
                    if (a.Bool("go", false))
                    {
                        // in the water beside it, facing it (it may swim on: try a few times)
                        for (int k = 0; k < 4 && !InReach(pick, world.Player.GlobalPosition); k++)
                        {
                            var side = pick.Forward().Cross(Vector3.Up).Normalized();
                            var spot = pick.Position + side * 1.5f;
                            float water = world.HF.WaterAt(spot.X, spot.Z);
                            if (float.IsNaN(water)) water = pick.Position.Y;
                            world.Player.Teleport(new Vector3(spot.X, water - 1.1f, spot.Z), Mathf.Atan2(side.X, side.Z));
                            await c.Frames(2);
                        }
                    }
                    var at = world.Player.GlobalPosition;
                    float dist = new Vector2(pick.Position.X - at.X, pick.Position.Z - at.Z).Length();
                    if (!InReach(pick, at, 0.8f)) throw new McpToolException($"the {pick.Kind} is {dist:0.0} m away: swim up to it (or pass go=true)");
                    if (pick.State == AnimalState.Leap) throw new McpToolException($"the {pick.Kind} is in the air: wait for it to come down");
                    if (!SharedWorld.Ask("dolphin_pet", Index(pick))) Pet(pick, Me);
                    Noted(pick);
                    await c.Frames(3);
                    var o = Describe(pick);
                    o["hearts"] = hearts.Count;
                    return McpToolResult.Json(o);
                }, mutates: true);
        }
    }
}
