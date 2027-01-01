// Herding: put a rope on a sheep, a cow or a pig (E next to it), walk it somewhere and take the rope off again. Taken off
// inside a pen (open ground on a lot closed in by fences, gates and house walls: LotModel.Pens) the animal settles there
// and wanders about inside the fence; taken off anywhere else it grazes where you left it. An animal on a rope follows
// the path the player walked, so it comes through the gate the player came through. Fences and walls stop the animals
// the player moved (open gates let them pass), the rope slips off when the player gets too far ahead, and what was
// moved where is saved.
//
// In a multiplayer game the game that simulates the animals (SharedWorld) does all of this, for every player: another
// player's E asks it to put the rope on (or take it off), their animals follow the path they walk, and it tells them
// what happened. The other games only draw the ropes, from whoever leads the animal (Animal.LedBy) to its neck.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    [GameFeature("herding", 240)]
    public sealed partial class HerdingFeature : Node3D, IGameFeature, IInteractable, IMcpState
    {
        /// <summary>How many animals the player can lead at once.</summary>
        public const int MaxRopes = 3;
        const float RopeLength = 3.2f, SlipDistance = 15f, Reach = 3.2f, Margin = 0.3f, FreeRadius = 5f;
        static readonly Color RopeC = Palette.Hex("#c9a66b");

        sealed class Lead
        {
            public Animal A;
            public IAvatar By;
        }

        sealed class Rope
        {
            public BoneMesh Node;
            public readonly Vector3[] Path = new Vector3[Links + 1];
        }

        /// <summary>Where the player left an animal: in a pen (the lot and one of the pen's tiles) or loose.</summary>
        sealed class Place
        {
            public string LotId;
            public (int X, int Z) Tile;
            public LotNode Lot;
            public int Revision = -1;
            public HashSet<(int X, int Z)> Walk;
            public bool Penned => LotId != null;
        }

        GameWorld world;
        AmbientFeature ambient;
        LotsFeature lots;
        WorldPlan plan;
        readonly List<Lead> leads = new();
        readonly Dictionary<Animal, Place> places = new();
        readonly Dictionary<Animal, (P2 Home, float Radius, P2? Spot)> originals = new();
        readonly Dictionary<Animal, Rope> ropes = new();
        /// <summary>The path each player walked (the animals they lead follow it).</summary>
        readonly Dictionary<IAvatar, List<Vector3>> trails = new();
        Animal candidate;
        LotNode lastLot;
        float adoptT;
        readonly HashSet<int> explained = new();
        bool wasFollower;
        int mine;

        IAvatar Me => world.Player;

        public void Init(GameWorld w)
        {
            world = w;
            ambient = w.Feature<AmbientFeature>();
            lots = w.Feature<LotsFeature>();
            plan = WorldPlan.Get(w.HF);
            if (ambient == null) return;
            w.Interactables.Add(this);
            // what other players ask of the game that runs the animals
            SharedWorld.On("lead", (who, arg) => { if (AnimalAt(arg) is Animal a) Attach(a, who); });
            SharedWorld.On("lead_fetch", (who, arg) =>
            {
                if (AnimalAt(arg) is not Animal a || a.LedBy != null) return;
                Fetch(a, who);
                Attach(a, who);
            });
            SharedWorld.On("unlead", (who, arg) => { if (AnimalAt(arg) is Animal a && a.LedBy == who) Release(a); });
            SharedWorld.On("unlead_all", (who, _) => { foreach (var l in leads.Where(l => l.By == who).ToList()) Release(l.A); });
            SharedWorld.OnEvent("toast", t => world.Toast(NetToast.Show(t)));
        }

        Animal AnimalAt(string index) => int.TryParse(index, out int i) && i >= 0 && i < ambient.Animals.Count ? ambient.Animals[i] : null;

        // ---- the rope: E next to an animal

        public Vector3 InteractPoint => candidate?.GlobalPosition ?? new Vector3(0, -1e6f, 0);
        public float InteractRadius => Reach;
        public bool CanInteract(PlayerCharacter p) => candidate != null && (candidate.LedBy == Me || mine < MaxRopes);
        public string InteractPrompt => candidate == null ? "" : candidate.LedBy == Me ? Loc.F("Take the rope off {0}", Loc.T(The(candidate.Kind))) : Loc.F("Put a rope on {0}", Loc.T(The(candidate.Kind)));
        public string InteractTitle => candidate == null ? null : Called(candidate.Kind);
        public string InteractVerb => candidate?.LedBy == Me ? Loc.T("Take the rope off") : Loc.T("Put a rope on");

        static string Called(string kind) => kind switch
        {
            "sheep" => Loc.T("Sheep"), "cow" => Loc.T("Cow"), "pig" => Loc.T("Pig"), "piglet" => Loc.T("Piglet"), _ => null,
        };

        /// <summary>"the sheep": an animal that can be led, in a sentence (translated where it is shown).</summary>
        static string The(string kind) => kind switch
        {
            "sheep" => Loc.N("the sheep"), "cow" => Loc.N("the cow"), "pig" => Loc.N("the pig"), "piglet" => Loc.N("the piglet"),
            _ => "the " + kind,
        };

        public void Interact(PlayerCharacter p)
        {
            if (candidate == null) return;
            string i = ambient.Animals.IndexOf(candidate).ToString();
            if (candidate.LedBy == Me) { if (!SharedWorld.Ask("unlead", i)) Release(candidate); }
            else if (!SharedWorld.Ask("lead", i)) Attach(candidate, Me);
        }

        public bool IsLed(Animal a) => a.LedBy != null;
        /// <summary>The animals the local player leads.</summary>
        public IEnumerable<Animal> Led => ambient.Animals.Where(a => a.LedBy == Me);

        /// <summary>Puts a rope on: it follows this player (the game that runs the animals does this).</summary>
        public bool Attach(Animal a, IAvatar by, bool quiet = false)
        {
            if (a == null || by == null || !a.Leadable || a.Hopper != null || leads.Count(l => l.By == by) >= MaxRopes) return false;
            if (a.LedBy != null)
            {
                if (a.LedBy != by) SharedWorld.Tell(by, "toast", $"{a.LedBy.DisplayName} is leading that {a.Kind}.");
                return false;
            }
            if (!originals.ContainsKey(a)) originals[a] = (a.Home, a.Radius, a.Spot);
            places.Remove(a);
            a.Walkable = _ => true;
            a.Blocked = Blocked;
            a.Spot = null;
            a.SetLed(true);
            a.LedBy = by;
            leads.Add(new Lead { A = a, By = by });
            if (!quiet) SharedWorld.Tell(by, "toast", NetToast.Pack(explained.Add(by.NetId) ? Loc.N("{0} comes along. Lead it into a pen and take the rope off (E) to keep it there.") : Loc.N("{0} comes along."), NetToast.Word(The(a.Kind))));
            return true;
        }

        /// <summary>Takes the rope off: in a pen the animal stays there, anywhere else it grazes where it stands.</summary>
        public void Release(Animal a, bool slipped = false, bool quiet = false)
        {
            var lead = leads.FirstOrDefault(l => l.A == a);
            if (lead == null) return;
            leads.Remove(lead);
            a.SetLed(false);
            a.LedBy = null;
            bool penned = Settle(a);
            if (quiet || !lead.By.Present) return;
            SharedWorld.Tell(lead.By, "toast", NetToast.Pack(slipped ? Loc.N("The rope slipped off {0}.") : penned ? Loc.N("{0} settles into its pen.") : Loc.N("You let {0} go. It will graze here."), NetToast.Word(The(a.Kind))));
        }

        /// <summary>Brings an animal next to a player (testing).</summary>
        void Fetch(Animal a, IAvatar who)
        {
            if (!originals.ContainsKey(a)) originals[a] = (a.Home, a.Radius, a.Spot);
            var q = who.Ground + who.FacingDir * 1.6f;
            MoveTo(a, new P2(q.X, q.Z), Mathf.Atan2(-who.FacingDir.X, -who.FacingDir.Z));
            a.Visible = true;
        }

        /// <summary>Makes where it stands the animal's home: the pen round it, or else a patch of open ground. True: a pen.</summary>
        bool Settle(Animal a)
        {
            var pos = new P2(a.Position.X, a.Position.Z);
            var place = new Place();
            var lot = LotNear(pos);
            if (lot != null)
            {
                var t = lot.TileAt(new Vector3(pos.X, lot.GroundY, pos.Z));
                if (lot.Model.PenAt(t.X, t.Z) != null) { place.LotId = lot.Site.Id; place.Tile = t; }
            }
            places[a] = place;
            a.Blocked = Blocked;
            if (place.Penned && Resolve(a, place)) return true;
            place.LotId = null;
            a.Home = pos;
            a.Radius = FreeRadius;
            a.Walkable = p => FreeOk(a, p);
            return false;
        }

        /// <summary>Looks the animal's pen up again (the lot was rebuilt): its tiles, its middle and its size. False: the pen
        /// is gone.</summary>
        bool Resolve(Animal a, Place place)
        {
            var lot = lots?.Find(place.LotId);
            var pen = lot?.Model.PenAt(place.Tile.X, place.Tile.Z);
            if (pen == null) return false;
            place.Lot = lot;
            place.Revision = lot.Revision;
            place.Walk = pen.Tiles.Where(t => !lot.Model.SolidPropAt(t.X, t.Z)).ToHashSet();
            const float T = BuildingDims.Tile;
            var mid = Vector3.Zero;
            foreach (var t in pen.Tiles) mid += new Vector3((t.X + 0.5f) * T, 0, (t.Z + 0.5f) * T);
            mid /= pen.Tiles.Count;
            float far = 0;
            foreach (var t in pen.Tiles) far = Mathf.Max(far, new Vector3((t.X + 0.5f) * T, 0, (t.Z + 0.5f) * T).DistanceTo(mid));
            var home = lot.LocalToWorld(mid);
            a.Home = new P2(home.X, home.Z);
            a.Radius = far + T * 0.7f;
            a.Walkable = p => InPen(place, p);
            return true;
        }

        static bool InPen(Place place, P2 p)
        {
            var lot = place.Lot;
            if (lot == null || !IsInstanceValid(lot)) return false;
            var l = lot.WorldToLocal(new Vector3(p.X, lot.GroundY, p.Z));
            const float T = BuildingDims.Tile;
            foreach (var (dx, dz) in new[] { (-Margin, -Margin), (Margin, -Margin), (-Margin, Margin), (Margin, Margin) })
                if (!place.Walk.Contains(((int)Mathf.Floor((l.X + dx) / T), (int)Mathf.Floor((l.Z + dz) / T)))) return false;
            return true;
        }

        /// <summary>Loose again: dry, fairly level ground near where it was let go, not in a house and not on something.</summary>
        bool FreeOk(Animal a, P2 p)
        {
            if ((p - a.Home).Length > a.Radius) return false;
            if (!float.IsNaN(world.HF.WaterAt(p.X, p.Z)) || world.HF.Slope(p.X, p.Z) > 0.3f) return false;
            if (plan.OnProp(p.X, p.Z, 0.25f)) return false;
            var lot = LotNear(p);
            if (lot == null) return true;
            var t = lot.TileAt(new Vector3(p.X, lot.GroundY, p.Z));
            return lot.Model.RoomAt(0, t.X, t.Z) == 0 && !lot.Model.SolidPropAt(t.X, t.Z);
        }

        /// <summary>The lot under a point (or within half a metre of it).</summary>
        LotNode LotNear(P2 p)
        {
            if (lots == null) return null;
            if (lastLot != null && IsInstanceValid(lastLot) && OnLot(lastLot, p)) return lastLot;
            foreach (var lot in lots.Lots)
                if (OnLot(lot, p)) return lastLot = lot;
            return null;
        }

        static bool OnLot(LotNode lot, P2 p)
        {
            const float T = BuildingDims.Tile, m = 0.5f;
            var s = lot.Site;
            float reach = (s.Width + s.Depth) * T;
            if (Mathf.Abs(p.X - s.Center.X) > reach || Mathf.Abs(p.Z - s.Center.Z) > reach) return false;
            var l = lot.WorldToLocal(new Vector3(p.X, lot.GroundY, p.Z));
            return l.X > -m && l.Z > -m && l.X < s.Width * T + m && l.Z < s.Depth * T + m;
        }

        /// <summary>Does a fence, a shut gate or a wall stop this step?</summary>
        bool Blocked(P2 from, P2 to)
        {
            var step = to - from;
            if (step.Length < 1e-5f) return false;
            var ahead = to + step.Normalized * Margin;
            var lot = LotNear(ahead) ?? LotNear(from);
            if (lot == null) return false;
            var a = lot.TileAt(new Vector3(from.X, lot.GroundY, from.Z));
            var b = lot.TileAt(new Vector3(ahead.X, lot.GroundY, ahead.Z));
            if (a == b) return false;
            var m = lot.Model;
            if (a.X != b.X && m.Barrier(new Edge(0, Math.Max(a.X, b.X), a.Z, true))) return true;
            if (a.Z != b.Z && m.Barrier(new Edge(0, b.X, Math.Max(a.Z, b.Z), false))) return true;
            return false;
        }

        // ---- every frame

        public void Tick(double delta)
        {
            if (ambient == null) return;
            float dt = (float)delta;
            var player = world.Player;
            var pp = player.Riding?.GlobalPosition ?? player.GlobalPosition;
            bool follower = SharedWorld.Follower;
            if (wasFollower && !follower) Adopt();
            wasFollower = follower;

            if (!follower)
            {
                // the path each player walked: the animals on their rope follow it
                Walked(Me);
                foreach (var o in SharedWorld.Others) if (leads.Any(l => l.By == o)) Walked(o);
                foreach (var gone in trails.Keys.Where(k => !k.Present).ToList()) trails.Remove(gone);
                var count = new Dictionary<IAvatar, int>();
                foreach (var lead in leads.ToList())
                {
                    var a = lead.A;
                    if (!lead.By.Present) { Release(a, quiet: true); continue; }
                    var at = lead.By.Ground;
                    float away = new Vector2(a.Position.X - at.X, a.Position.Z - at.Z).Length();
                    if (away > SlipDistance || a.Away) { Release(a, slipped: true); continue; }
                    count.TryGetValue(lead.By, out int i);
                    count[lead.By] = i + 1;
                    float behind = (lead.By.Mounted ? 2.8f : 1.6f) + i * 1.4f;
                    a.LeadTo = away < behind * 0.8f ? a.Position : TrailPoint(lead.By, behind);
                }
            }
            DrawRopes();

            // which animal E would rope (or unrope): the nearest one in reach (not one someone else leads)
            candidate = null;
            mine = 0;
            foreach (var a in ambient.Animals) if (a.LedBy == Me) mine++;
            if (world.Mode == GameMode.Play && player.Riding == null)
            {
                float best = Reach;
                foreach (var a in ambient.Animals)
                {
                    if (!a.Leadable || !a.Visible || a.Away || a.Hopper != null || (a.LedBy != null && a.LedBy != Me)) continue;
                    float d = a.Position.DistanceTo(pp);
                    if (d < best) { best = d; candidate = a; }
                }
            }
            if (follower) return;

            // pens that were rebuilt, and loose animals that find a fence built round them
            adoptT -= dt;
            if (adoptT > 0) return;
            adoptT = 0.5f;
            foreach (var (a, place) in places.ToList())
            {
                if (IsLed(a)) continue;
                if (place.Penned)
                {
                    if (place.Lot != null && IsInstanceValid(place.Lot) && place.Lot.Revision == place.Revision) continue;
                    if (Resolve(a, place)) continue;
                    Settle(a);   // the pen is gone: loose where it stands (or in the pen that is round it now)
                    continue;
                }
                var at = new P2(a.Position.X, a.Position.Z);
                if (LotNear(at) is LotNode lot && lot.Model.Fences.Count > 0)
                {
                    var t = lot.TileAt(new Vector3(at.X, lot.GroundY, at.Z));
                    if (lot.Model.PenAt(t.X, t.Z) != null) Settle(a);
                }
            }
        }

        void Walked(IAvatar who)
        {
            if (!trails.TryGetValue(who, out var trail)) trails[who] = trail = new List<Vector3>();
            var pp = who.Ground;
            if (trail.Count == 0 || trail[^1].DistanceTo(pp) > 0.25f)
            {
                if (trail.Count > 0 && trail[^1].DistanceTo(pp) > 6f) trail.Clear();   // a teleport: no path to follow
                trail.Add(pp);
                if (trail.Count > 160) trail.RemoveAt(0);
            }
        }

        /// <summary>Another game ran the animals until now (it left): this one takes over. The ropes it had are ours to
        /// run now, and an animal that was moved somewhere (into a pen, or far from its yard) stays there.</summary>
        void Adopt()
        {
            leads.Clear();
            foreach (var a in ambient.Animals)
            {
                if (!a.Leadable) continue;
                var by = a.LedBy;
                a.LedBy = null;
                if (by != null && by.Present) { Attach(a, by, quiet: true); continue; }
                if (a.State == AnimalState.Led) a.SetLed(false);
                if (places.ContainsKey(a)) continue;
                var at = new P2(a.Position.X, a.Position.Z);
                bool penned = false;
                if (LotNear(at) is LotNode lot)
                {
                    var t = lot.TileAt(new Vector3(at.X, lot.GroundY, at.Z));
                    penned = lot.Model.PenAt(t.X, t.Z) != null;
                }
                if (penned || (at - a.Home).Length > a.Radius * 1.3f)
                {
                    if (!originals.ContainsKey(a)) originals[a] = (a.Home, a.Radius, a.Spot);
                    a.Spot = null;
                    Settle(a);
                }
            }
        }

        /// <summary>The spot this far back along the path a player walked.</summary>
        Vector3 TrailPoint(IAvatar who, float behind)
        {
            if (!trails.TryGetValue(who, out var trail) || trail.Count == 0) return who.Ground;
            float left = behind;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                float seg = trail[i].DistanceTo(trail[i - 1]);
                if (seg >= left) return trail[i].Lerp(trail[i - 1], left / Mathf.Max(seg, 1e-4f));
                left -= seg;
            }
            return trail[0];
        }

        /// <summary>A rope for every animal someone leads (in every game: the copies know who leads them too).</summary>
        void DrawRopes()
        {
            foreach (var a in ambient.Animals)
            {
                bool want = a.LedBy != null && a.LedBy.Present && a.Visible;
                ropes.TryGetValue(a, out var rope);
                if (!want)
                {
                    if (rope != null) { rope.Node.QueueFree(); ropes.Remove(a); }
                    continue;
                }
                if (rope == null)
                {
                    rope = new Rope { Node = NewRope() };
                    AddChild(rope.Node);
                    ropes[a] = rope;
                }
                DrawRope(rope, a, a.LedBy);
            }
        }

        /// <summary>The rope from the player's hand to the animal's neck: it hangs slack when they are close and pulls
        /// straight when the player gets ahead; a loop round the neck.</summary>
        void DrawRope(Rope rope, Animal a, IAvatar by)
        {
            var from = by.Rig.HandPosition(1);
            var to = a.NeckPoint;
            float d = from.DistanceTo(to);
            float sag = Mathf.Sqrt(Mathf.Max(RopeLength * RopeLength - d * d, 0f)) * 0.3f;
            var path = rope.Path;
            for (int i = 0; i <= Links; i++)
            {
                float t = i / (float)Links;
                var p = from.Lerp(to, t) + Vector3.Down * (sag * 4f * t * (1f - t));
                float ground = world.HF.Height(p.X, p.Z) + 0.04f;
                if (p.Y < ground && i > 0 && i < Links) p.Y = ground;
                path[i] = p;
            }
            var mid = (from + to) * 0.5f;
            rope.Node.Position = mid;
            for (int i = 0; i <= Links; i++)
            {
                var t = (path[Math.Min(i + 1, Links)] - path[Math.Max(i - 1, 0)]).Normalized();
                if (t == Vector3.Zero) t = Vector3.Back;
                var x = (Mathf.Abs(t.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(t).Normalized();
                rope.Node.Place(i, new Transform3D(new Basis(x, t.Cross(x), t), path[i] - mid));
            }
        }

        const int Links = 10;
        const float Link = 0.3f;
        static ArrayMesh ropeMesh;

        /// <summary>A rope lying straight, a bone to each of its rings: it is made once, and bent by placing those (a mesh made anew
        /// every frame is two new buffers on the card every frame).</summary>
        static BoneMesh NewRope()
        {
            var rest = new Vector3[Links + 1];
            for (int i = 0; i <= Links; i++) rest[i] = new Vector3(0f, 0f, i * Link);
            if (ropeMesh == null)
            {
                var b = new MeshBuilder();
                b.Tube(rest, 0.018f, RopeC, 5);
                b.Sphere(rest[Links], 0.04f, RopeC.Darkened(0.12f), 4, 6);
                b.Sphere(rest[0], 0.03f, RopeC.Darkened(0.12f), 4, 6);
                b.Skin(p => MeshBuilder.Bones.One(Mathf.Clamp(Mathf.RoundToInt(p.Z / Link), 0, Links)));
                // (into a mesh of ours: so it gets no simpler versions, which would take a straight rope's rings for needless)
                ropeMesh = b.ToMesh(new ArrayMesh());
            }
            const float far = SlipDistance * 0.5f + 1f;
            return new BoneMesh { Name = "Rope", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }.Setup(ropeMesh, rest, new Aabb(-far, -far, -far, 2f * far, 2f * far, 2f * far));
        }

        // ---- new game / save / load

        void Reset()
        {
            foreach (var l in leads) l.A.SetLed(false);
            leads.Clear();
            foreach (var a in ambient.Animals) a.LedBy = null;
            foreach (var r in ropes.Values) r.Node.QueueFree();
            ropes.Clear();
            foreach (var (a, o) in originals)
            {
                a.Home = o.Home; a.Radius = o.Radius; a.Spot = o.Spot;
                a.Walkable = null; a.Blocked = null;
                MoveTo(a, o.Home, a.Yaw);
            }
            originals.Clear();
            places.Clear();
            trails.Clear();
            candidate = null;
        }

        void MoveTo(Animal a, P2 p, float yaw)
        {
            a.Position = new Vector3(p.X, world.HF.Height(p.X, p.Z), p.Z);
            a.Yaw = yaw;
            a.SetLed(false);
        }

        public void NewGame() { if (ambient != null) Reset(); }

        public JsonNode Save()
        {
            if (ambient == null) return null;
            var arr = new JsonArray();
            foreach (var a in places.Keys.Concat(leads.Select(l => l.A)).Distinct())
            {
                places.TryGetValue(a, out var place);
                var o = new JsonObject
                {
                    ["i"] = ambient.Animals.IndexOf(a), ["kind"] = a.GetType().Name,
                    ["pos"] = new JsonArray(Math.Round(a.Position.X, 2), Math.Round(a.Position.Z, 2)), ["yaw"] = Math.Round(a.Yaw, 2),
                };
                // (one still on the rope is saved as let go where it stands)
                if (place != null && place.Penned && !IsLed(a)) { o["lot"] = place.LotId; o["tile"] = new JsonArray(place.Tile.X, place.Tile.Z); }
                arr.Add(o);
            }
            return new JsonObject { ["moved"] = arr };
        }

        public void Load(JsonNode data)
        {
            if (ambient == null) return;
            Reset();
            if (data?["moved"] is not JsonArray arr) return;
            foreach (var n in arr)
            {
                int i = (int?)n["i"] ?? -1;
                if (i < 0 || i >= ambient.Animals.Count) continue;
                var a = ambient.Animals[i];
                if (!a.Leadable || a.GetType().Name != (string)n["kind"] || n["pos"] is not JsonArray pos || pos.Count != 2) continue;
                originals[a] = (a.Home, a.Radius, a.Spot);
                a.Spot = null;
                MoveTo(a, new P2((float)pos[0], (float)pos[1]), (float?)n["yaw"] ?? 0f);
                Settle(a);
            }
        }

        // ---- MCP

        public string StateKey => "herding";
        public JsonNode McpState() => new JsonObject { ["leading"] = mine, ["moved"] = places.Count, ["penned"] = places.Values.Count(p => p.Penned) };

        JsonObject Describe(Animal a)
        {
            places.TryGetValue(a, out var place);
            return new JsonObject
            {
                ["index"] = ambient.Animals.IndexOf(a), ["kind"] = a.Kind, ["position"] = McpCtx.V3(a.Position), ["state"] = a.State.ToString(),
                ["led"] = IsLed(a), ["led_by"] = a.LedBy?.DisplayName, ["lead_to"] = a.LedBy != null ? McpCtx.V3(a.LeadTo) : null, ["speed"] = Math.Round(a.Speed, 2), ["pen"] = place != null && place.Penned ? place.LotId : null,
                ["home"] = new JsonArray(Math.Round(a.Home.X, 1), Math.Round(a.Home.Z, 1)), ["radius"] = Math.Round(a.Radius, 1),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            if (ambient == null) return;
            r.AddSync("herd_state", "Herding: the animals on a rope behind the player (on_ropes: behind anyone, in a multiplayer game), the ones the player moved (in which lot's pen, or loose), " +
                "and the pens of every lot that has fences (tiles, gates and whether they are open).", S.Object(), (c, a) =>
                {
                    var pens = new JsonArray();
                    foreach (var lot in lots?.Lots ?? new List<LotNode>())
                        foreach (var pen in lot.Model.Pens())
                            pens.Add(new JsonObject
                            {
                                ["lot"] = lot.Site.Id, ["tiles"] = pen.Tiles.Count,
                                ["gates"] = new JsonArray(pen.Gates.Select(g => (JsonNode)new JsonObject { ["edge"] = g.ToString(), ["open"] = lot.Model.Fences[g].Open }).ToArray()),
                                ["animals"] = places.Count(p => p.Value.Penned && p.Value.Lot == lot && pen.Tiles.Contains(p.Value.Tile)),
                            });
                    return McpToolResult.Json(new JsonObject
                    {
                        ["leading"] = new JsonArray(Led.Select(x => (JsonNode)Describe(x)).ToArray()),
                        ["on_ropes"] = new JsonArray(ambient.Animals.Where(x => x.LedBy != null).Select(x => (JsonNode)Describe(x)).ToArray()),
                        ["moved"] = new JsonArray(places.Keys.Select(x => (JsonNode)Describe(x)).ToArray()),
                        ["pens"] = pens, ["max_ropes"] = MaxRopes,
                    });
                });
            r.Add("animal_lead", "Puts a rope on the nearest sheep, cow or pig (kind narrows it; as pressing E next to it), or takes ropes off " +
                "(release=true: all of them, where they stand: in a pen they stay there). fetch=true first brings that animal to the player, " +
                "for testing. Led animals follow the path the player walks.", S.Object(
                    ("kind", S.Str("sheep | cow | pig | piglet")), ("fetch", S.Bool("Bring it next to the player first.")), ("release", S.Bool("Take the ropes off instead."))), async (c, a) =>
                {
                    if (a.Bool("release", false))
                    {
                        if (SharedWorld.Ask("unlead_all")) await c.WaitUntil(() => mine == 0, 5, "the ropes to come off (another game runs the animals)");
                        else foreach (var x in leads.Where(l => l.By == Me).Select(l => l.A).ToList()) Release(x);
                    }
                    else
                    {
                        var p = world.Player.GlobalPosition;
                        string kind = a.Str("kind");
                        var pick = ambient.Animals.Where(x => x.Leadable && !x.Away && !IsLed(x) && (kind == null || x.Kind == kind))
                            .OrderBy(x => x.Position.DistanceTo(p)).FirstOrDefault() ?? throw new McpToolException("no such animal (ambient_list)");
                        bool fetch = a.Bool("fetch", false);
                        if (!fetch && pick.Position.DistanceTo(p) > Reach) throw new McpToolException($"the nearest one is {pick.Position.DistanceTo(p):0.0} m away: walk up to it, or pass fetch=true");
                        if (mine >= MaxRopes) throw new McpToolException($"already leading {MaxRopes}");
                        if (SharedWorld.Ask(fetch ? "lead_fetch" : "lead", ambient.Animals.IndexOf(pick).ToString()))
                            await c.WaitUntil(() => pick.LedBy == Me, 5, "the rope (another game runs the animals)");
                        else
                        {
                            if (fetch) Fetch(pick, Me);
                            if (!Attach(pick, Me)) throw new McpToolException($"already leading {MaxRopes}");
                        }
                    }
                    await c.Frames(3);
                    return McpToolResult.Json(new JsonObject
                    {
                        ["leading"] = new JsonArray(Led.Select(x => (JsonNode)Describe(x)).ToArray()),
                        ["moved"] = new JsonArray(places.Keys.Select(x => (JsonNode)Describe(x)).ToArray()),
                    });
                }, mutates: true);
        }
    }
}
