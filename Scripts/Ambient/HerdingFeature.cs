// Herding: put a rope on a sheep, a cow or a pig (E next to it), walk it somewhere and take the rope off again. Taken off
// inside a pen (open ground on a lot closed in by fences, gates and house walls: LotModel.Pens) the animal settles there
// and wanders about inside the fence; taken off anywhere else it grazes where you left it. An animal on a rope follows
// the path the player walked, so it comes through the gate the player came through. Fences and walls stop the animals
// the player moved (open gates let them pass), the rope slips off when the player gets too far ahead, and what was
// moved where is saved.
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
            public MeshInstance3D Rope;
            public ArrayMesh Mesh;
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
        readonly List<Vector3> trail = new();
        Animal candidate;
        LotNode lastLot;
        float adoptT;
        bool explained;

        public void Init(GameWorld w)
        {
            world = w;
            ambient = w.Feature<AmbientFeature>();
            lots = w.Feature<LotsFeature>();
            plan = WorldPlan.Get(w.HF);
            if (ambient == null) return;
            w.Interactables.Add(this);
        }

        // ---- the rope: E next to an animal

        public Vector3 InteractPoint => candidate?.GlobalPosition ?? new Vector3(0, -1e6f, 0);
        public float InteractRadius => Reach;
        public bool CanInteract(PlayerCharacter p) => candidate != null && (IsLed(candidate) || leads.Count < MaxRopes);
        public string InteractPrompt => candidate == null ? "" : IsLed(candidate) ? $"Take the rope off the {candidate.Kind}" : $"Put a rope on the {candidate.Kind}";

        public void Interact(PlayerCharacter p)
        {
            if (candidate == null) return;
            if (IsLed(candidate)) Release(candidate);
            else Attach(candidate);
        }

        public bool IsLed(Animal a) => leads.Any(l => l.A == a);
        public IEnumerable<Animal> Led => leads.Select(l => l.A);

        public bool Attach(Animal a)
        {
            if (a == null || !a.Leadable || IsLed(a) || leads.Count >= MaxRopes) return false;
            if (!originals.ContainsKey(a)) originals[a] = (a.Home, a.Radius, a.Spot);
            places.Remove(a);
            a.Walkable = _ => true;
            a.Blocked = Blocked;
            a.Spot = null;
            a.SetLed(true);
            var mesh = new ArrayMesh();
            var rope = new MeshInstance3D { Name = "Rope", Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(rope);
            leads.Add(new Lead { A = a, Rope = rope, Mesh = mesh });
            world.Toast(explained ? $"The {a.Kind} comes along." : $"The {a.Kind} comes along. Lead it into a pen and take the rope off (E) to keep it there.");
            explained = true;
            return true;
        }

        /// <summary>Takes the rope off: in a pen the animal stays there, anywhere else it grazes where it stands.</summary>
        public void Release(Animal a, bool slipped = false, bool quiet = false)
        {
            var lead = leads.FirstOrDefault(l => l.A == a);
            if (lead == null) return;
            leads.Remove(lead);
            lead.Rope.QueueFree();
            a.SetLed(false);
            bool penned = Settle(a);
            if (quiet) return;
            world.Toast(slipped ? $"The rope slipped off the {a.Kind}." : penned ? $"The {a.Kind} settles into its pen." : $"You let the {a.Kind} go. It will graze here.");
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

            // the path the player walked: the animals on a rope follow it
            if (trail.Count == 0 || trail[^1].DistanceTo(pp) > 0.25f)
            {
                if (trail.Count > 0 && trail[^1].DistanceTo(pp) > 6f) trail.Clear();   // a teleport: no path to follow
                trail.Add(pp);
                if (trail.Count > 160) trail.RemoveAt(0);
            }
            for (int i = leads.Count - 1; i >= 0; i--)
            {
                var lead = leads[i];
                var a = lead.A;
                float away = new Vector2(a.Position.X - pp.X, a.Position.Z - pp.Z).Length();
                if (away > SlipDistance || !a.Visible || a.Away) { Release(a, slipped: true); continue; }
                float behind = (player.Riding != null ? 2.8f : 1.6f) + i * 1.4f;
                a.LeadTo = away < behind * 0.8f ? a.Position : TrailPoint(behind);
                DrawRope(lead, player);
            }

            // which animal E would rope (or unrope): the nearest one in reach
            candidate = null;
            if (world.Mode == GameMode.Play && player.Riding == null)
            {
                float best = Reach;
                foreach (var a in ambient.Animals)
                {
                    if (!a.Leadable || !a.Visible || a.Away) continue;
                    float d = a.Position.DistanceTo(pp);
                    if (d < best) { best = d; candidate = a; }
                }
            }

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

        /// <summary>The spot this far back along the path the player walked.</summary>
        Vector3 TrailPoint(float behind)
        {
            float left = behind;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                float seg = trail[i].DistanceTo(trail[i - 1]);
                if (seg >= left) return trail[i].Lerp(trail[i - 1], left / Mathf.Max(seg, 1e-4f));
                left -= seg;
            }
            return trail.Count > 0 ? trail[0] : world.Player.GlobalPosition;
        }

        /// <summary>The rope from the player's hand to the animal's neck: it hangs slack when they are close and pulls
        /// straight when the player gets ahead; a loop round the neck.</summary>
        void DrawRope(Lead lead, PlayerCharacter player)
        {
            var from = player.Rig.HandPosition(1);
            var to = lead.A.NeckPoint;
            float d = from.DistanceTo(to);
            float sag = Mathf.Sqrt(Mathf.Max(RopeLength * RopeLength - d * d, 0f)) * 0.3f;
            var path = new List<Vector3>();
            const int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                var p = from.Lerp(to, t) + Vector3.Down * (sag * 4f * t * (1f - t));
                float ground = world.HF.Height(p.X, p.Z) + 0.04f;
                if (p.Y < ground && i > 0 && i < n) p.Y = ground;
                path.Add(p);
            }
            var b = new MeshBuilder();
            b.Tube(path, 0.018f, RopeC, 5);
            b.Sphere(to, 0.04f, RopeC.Darkened(0.12f), 4, 6);
            b.Sphere(from, 0.03f, RopeC.Darkened(0.12f), 4, 6);
            b.ToMesh(lead.Mesh);
        }

        // ---- new game / save / load

        void Reset()
        {
            foreach (var l in leads) { l.Rope.QueueFree(); l.A.SetLed(false); }
            leads.Clear();
            foreach (var (a, o) in originals)
            {
                a.Home = o.Home; a.Radius = o.Radius; a.Spot = o.Spot;
                a.Walkable = null; a.Blocked = null;
                MoveTo(a, o.Home, a.Yaw);
            }
            originals.Clear();
            places.Clear();
            trail.Clear();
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
            foreach (var a in places.Keys.Concat(Led).Distinct())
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
        public JsonNode McpState() => new JsonObject { ["leading"] = leads.Count, ["moved"] = places.Count, ["penned"] = places.Values.Count(p => p.Penned) };

        JsonObject Describe(Animal a)
        {
            places.TryGetValue(a, out var place);
            return new JsonObject
            {
                ["index"] = ambient.Animals.IndexOf(a), ["kind"] = a.Kind, ["position"] = McpCtx.V3(a.Position), ["state"] = a.State.ToString(),
                ["led"] = IsLed(a), ["pen"] = place != null && place.Penned ? place.LotId : null,
                ["home"] = new JsonArray(Math.Round(a.Home.X, 1), Math.Round(a.Home.Z, 1)), ["radius"] = Math.Round(a.Radius, 1),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            if (ambient == null) return;
            r.AddSync("herd_state", "Herding: the animals on a rope behind the player, the ones the player moved (in which lot's pen, or loose), " +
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
                        ["moved"] = new JsonArray(places.Keys.Select(x => (JsonNode)Describe(x)).ToArray()),
                        ["pens"] = pens, ["max_ropes"] = MaxRopes,
                    });
                });
            r.Add("animal_lead", "Puts a rope on the nearest sheep, cow or pig (kind narrows it; as pressing E next to it), or takes ropes off " +
                "(release=true: all of them, where they stand: in a pen they stay there). fetch=true first brings that animal to the player, " +
                "for testing. Led animals follow the path the player walks.", S.Object(
                    ("kind", S.Str("sheep | cow | pig | piglet")), ("fetch", S.Bool("Bring it next to the player first.")), ("release", S.Bool("Take the ropes off instead."))), async (c, a) =>
                {
                    if (a.Bool("release", false)) foreach (var x in Led.ToList()) Release(x);
                    else
                    {
                        var p = world.Player.GlobalPosition;
                        string kind = a.Str("kind");
                        var pick = ambient.Animals.Where(x => x.Leadable && !x.Away && !IsLed(x) && (kind == null || x.Kind == kind))
                            .OrderBy(x => x.Position.DistanceTo(p)).FirstOrDefault() ?? throw new McpToolException("no such animal (ambient_list)");
                        bool fetch = a.Bool("fetch", false);
                        if (!fetch && pick.Position.DistanceTo(p) > Reach) throw new McpToolException($"the nearest one is {pick.Position.DistanceTo(p):0.0} m away: walk up to it, or pass fetch=true");
                        if (fetch)
                        {
                            if (!originals.ContainsKey(pick)) originals[pick] = (pick.Home, pick.Radius, pick.Spot);
                            var q = p + world.Player.FacingDir * 1.6f;
                            MoveTo(pick, new P2(q.X, q.Z), world.Player.Facing);
                            pick.Visible = true;
                        }
                        if (!Attach(pick)) throw new McpToolException($"already leading {MaxRopes}");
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
