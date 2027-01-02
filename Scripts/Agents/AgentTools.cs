// The agent's MCP tools (docs/agents.md): its senses (look, places, inbox), its legs (walk_to, face, stop), its hands
// (interact, emote) and its voice (say); joining a game as someone (agent_join, agent_leave, agent_info); and in agent
// mode the walked versions of the tools that would otherwise carry the player somewhere (Fair): they walk there like a
// person and press E on the thing.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Building;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Player;
using Hearthwick.Villagers;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    public static class AgentTools
    {
        public static readonly HashSet<string> Names = new()
        {
            "look", "places", "walk_to", "stop", "face", "climb", "interact", "say", "inbox", "emote", "agent_join", "agent_leave", "agent_another", "agent_info",
            "agent_peers", "agent_wake", "gather", "fish", "mine", "follow_player", "guide_player", "climb_to", "glide_to", "remember", "recall", "forget",
        };

        /// <summary>The tools an agent gets walked versions of (Fair).</summary>
        public static readonly HashSet<string> Walked = new()
        {
            "train_board", "cablecar_ride", "horse_mount", "seat_sit", "cliff_find", "become", "dog_tame", "animal_lead",
            "guitar_play", "fire_rest", "fish_cast", "harvest_pick", "use_object",
        };

        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
        static double R(float v, int d = 1) => Math.Round(v, d);

        // ---- words for where things are

        static readonly string[] Compass = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

        /// <summary>The compass bearing (degrees, 0 north, 90 east) from a to b.</summary>
        public static float Bearing(Vector3 a, Vector3 b) => (Mathf.RadToDeg(Mathf.Atan2(b.X - a.X, -(b.Z - a.Z))) + 360f) % 360f;
        public static string CompassName(float bearing) => Compass[(int)MathF.Round(bearing / 45f) % 8];
        /// <summary>The compass bearing a yaw faces.</summary>
        public static float YawBearing(float yaw) => (Mathf.RadToDeg(-yaw) % 360f + 360f) % 360f;

        static string Relative(float facing, Vector3 from, Vector3 to)
        {
            var d = to - from;
            float diff = Mathf.RadToDeg(Mathf.AngleDifference(facing, Mathf.Atan2(-d.X, -d.Z)));
            float a = MathF.Abs(diff);
            string side = diff > 0 ? "left" : "right";
            return a < 25 ? "ahead" : a < 70 ? "ahead-" + side : a < 115 ? side : a < 155 ? "behind-" + side : "behind";
        }

        /// <summary>Where p is from the agent: distance, compass direction, which way relative to its facing, x z.</summary>
        static JsonObject Where(Vector3 me, float facing, Vector3 p)
        {
            float d = Flat(p - me);
            var o = new JsonObject { ["dist"] = R(d) };
            if (d > 0.3f) { o["dir"] = CompassName(Bearing(me, p)); o["rel"] = Relative(facing, me, p); }
            o["at"] = new JsonArray(R(p.X), R(p.Z));
            if (MathF.Abs(p.Y - me.Y) > 2.5f) o["up"] = R(p.Y - me.Y);
            return o;
        }

        static string GroundAt(GameWorld w, float x, float z)
        {
            var p = new P2(x, z);
            if (w.Feature<Dwarves.MineFeature>() is { PlayerIn: true } mine) return mine.GroundHere;
            if (InHalls(w)) return "the stone floor of the dwarves' halls";
            float h = w.Terrain.HeightAt(x, z), water = w.Terrain.WaterAt(x, z);
            float depth = float.IsNaN(water) ? 0 : water - h;
            if (depth > 0.9f) return "deep water";
            if (depth > 0.15f) return "shallow water";
            if (WorldLayout.InMountains(p)) return WorldLayout.Snowy(p) ? "snowy mountain rock" : "mountain rock";
            if (w.HF.Steepness(x, z) > 40f) return "steep rock";
            if (WorldLayout.PlazaEdgeDist(p, out _) < 0f) return "a plaza";
            if (WorldLayout.RoadEdgeDist(p) < 0.5f) return "a road";
            if (WorldLayout.NearestLot(p, out float ld) is LotSite l && ld < 0.3f) return $"the lot {l.Id} ({l.Name})";
            return WorldLayout.Snow(x, z) > 0.5f ? "snow" : "grass";
        }

        /// <summary>Is the agent in the dwarves' halls, under the mountain (where the ground and the region say nothing)?</summary>
        static bool InHalls(GameWorld w) => w.Feature<Dwarves.HallsFeature>()?.In(w.Player.GlobalPosition) ?? false;
        static string RegionOf(GameWorld w, Vector3 p) => w.Feature<Dwarves.HallsFeature>() is { } h && h.In(p) ? $"{Dwarves.Model.HallsPlan.Name}: {h.Where(p)}" : WorldLayout.RegionAt(new P2(p.X, p.Z));

        // ---- the named places of the world

        public sealed record Place(string Kind, string Name, string Id, Vector3 At, string Note);

        static List<Place> places;

        /// <summary>The named places: those the world has from its seed, and what the valley builds together.</summary>
        public static List<Place> Places(GameWorld w)
        {
            var l = Fixed(w);
            var ours = w.Feature<Projects.ProjectsFeature>()?.Nodes;
            return ours == null || !ours.Any() ? l : l.Concat(ours.Select(n => new Place("built together", n.P.Kind.Name, n.P.Id, n.BoardStand,
                n.P.Finished ? "finished: it belongs to everybody" : $"{(int)(n.P.Share * 100)}% paid for: give coins for it at its board (project_list, project_give)"))).ToList();
        }

        static List<Place> Fixed(GameWorld w)
        {
            if (places != null) return places;
            var l = new List<Place>();
            Vector3 G(P2 p) => w.Terrain.OnGround(p.X, p.Z);
            foreach (var t in WorldLayout.Towns)
                l.Add(new Place("town", t.Name, t.Id, G(t.Center), WorldLayout.Snowy(t) ? "snowy, in the Frostlands" : null));
            foreach (var s in WorldLayout.Rail.Stations)
                l.Add(new Place("station", s.Name, s.Id, G(s.PlatformCenter), "the railway: train_board here"));
            foreach (var pk in WorldLayout.Peaks)
                l.Add(new Place("peak", pk.Name, "peak_" + pk.Index, new Vector3(pk.At.X, pk.Height, pk.At.Z), $"{pk.Height:0} m high: climbed, not walked: climb_to"));
            foreach (var s in Springs.Model.SpringWater.Get(w.HF))
                l.Add(new Place("spring", s.Name, s.Id, G(s.Stand), "a small lake high in the mountains: fill glass bottles here (spring_fill; spring_list says more): climbed, not walked: climb_to"));
            if (w.Feature<Caves.CavesFeature>()?.Layout is { } cl)
                foreach (var c in cl.Caves) l.Add(new Place("cave", c.Name, null, G(c.Outside), "its mouth in the rock"));
            if (w.Feature<CableCar.CableCarFeature>() is { Line: not null } cc)
            {
                l.Add(new Place("cable car", "cable car valley station", "cablecar_valley", cc.StationXf(0) * new Vector3(0, 0, CableCar.CableLine.HallHalfL + 2f), $"up to {cc.Line.Peak.Name}: cablecar_ride"));
                l.Add(new Place("cable car", "cable car summit station", "cablecar_summit", cc.StationXf(1) * new Vector3(0, 0, CableCar.CableLine.HallHalfL + 2f), null));
            }
            foreach (var s in WorldLayout.Sites)
            {
                string name = s.Id.Replace('_', ' ');
                if (s.Kind != null && s.Id.StartsWith(s.Kind + "_"))
                {
                    var town = WorldLayout.Towns.FirstOrDefault(t => t.Id == s.Id[(s.Kind.Length + 1)..]);
                    name = town != null ? $"{town.Name} {s.Kind.Replace('_', ' ')}" : name;
                }
                l.Add(new Place("landmark", name, s.Id, G(s.Center), null));
            }
            if (w.Feature<Shack.ShackFeature>() is { Spot: not null } sh)
                l.Add(new Place("landmark", "Nerissa's shack", "shack", G(sh.Spot.Foot), "on the beach; Nerissa knows about the sea: walk up the stairs and interact; once you have met her she buys things too (trader_list)"));
            if (w.Feature<Dwarves.DwarfHoldFeature>() is { Plan: not null } dh)
                l.Add(new Place("landmark", DwarfHold.Name, "hold", dh.Spot(0f, 0.6f), "the dwarves' castle in the north-west mountains; its gate is shut: interact knocks on it and it opens onto their city in the mountain"));
            if (w.Feature<Dwarves.HallsFeature>() is { Plan: not null } hs)
            {
                l.Add(new Place("landmark", Dwarves.Model.HallsPlan.Name, "halls", hs.At(0f, 0f, Dwarves.Model.HallsPlan.PlazaZ - 14f), "the dwarves' city in the mountain, behind Emberhold's gate (knock); its free rock can be carved into homes (plot_create with halls) and furnished; lot_list has the dwarves' homes"));
                l.Add(new Place("landmark", "the great forge", "halls_forge", hs.At(0f, 0f, 106f), "at the far end of the dwarves' city"));
                if (w.Feature<Dwarves.MineFeature>() is { } mf)
                {
                    l.Add(new Place("landmark", "the mine's overseer", "mine", mf.PlaceOf("overseer"), "Gruvar minds the lift down into the mine under the dwarves' city: gems to dig out of the rock and sell (interact talks to him; mine_state, mine_lift, mine_dig)"));
                    l.Add(new Place("landmark", "Tinna, the toolsmith", "mine_smith", mf.PlaceOf("smith"), "gives you a pickaxe (interact): nobody goes down into the mine without one"));
                    l.Add(new Place("landmark", "the mine", "mine_gallery", mf.PlaceOf("gallery"), "the galleries under the dwarves' city, by the lift"));
                    l.Add(new Place("trader", "Kaupi", "trader_provisioner", mf.PlaceOf("stall"), "the provisioner of the dwarves' city: buys what does not grow under a mountain (trader_list, trader_sell)"));
                }
            }
            if (w.Feature<Nereids.NereidsFeature>() is { Plan: not null } nh)
                l.Add(new Place("landmark", NereidPalace.Name, "nereids", nh.OverGate, "the nereids' palace under the sea in its south-east corner, round a great trident that stands out of the water on its island: row or swim there and dive (Ctrl) some 35 m down to its gate; it is shut: interact knocks on it"));
            foreach (var t in Trade.Model.TraderSpots.Get(w.HF))
                l.Add(new Place("trader", t.Trader.Name, "trader_" + t.Trader.Id, G(t.ToWorld(Trade.Model.TraderSpot.Customer)), $"{t.Trader.Trade}: buys what you find (trader_list, trader_sell)"));
            foreach (var gs in Friends.Model.Shops.Get(w.HF))
                l.Add(new Place("shop", $"{gs.Town.Name} shop", gs.Id, G(gs.ToWorld(Friends.Model.ShopSpot.Customer)), $"{gs.Name} sells gifts, herbs, glass bottles and bigger bags for coins (shop_list, shop_buy); gifts are for the friendship of villagers and residents (friend_list, gift_give), herbs for cooking at a fire (cook_state, cook)"));
            if (w.Feature<Carriages.CarriagesFeature>() is { Yard: not null } cy)
                l.Add(new Place("shop", $"{Carriages.Model.CarriageYard.Cartwright}, the cartwright", "cartwright", cy.YardFront(), "sells carriages that a horse of yours draws and that take others along (carriage_list, carriage_buy)"));
            if (w.Feature<Records.RecordsFeature>() is { Spot: not null } rf)
            {
                l.Add(new Place("landmark", $"{Records.Model.RecordKinds.Towns.Keeper}, keeper of records", "records", rf.FinishAt, "has races on a steed he lends: one to every other town, and the tour of them all and back; finishing pays coins, and whoever rode them all gets a golden horse of their own (record_list, record_start)"));
                foreach (var ring in Records.Model.TownRings.Get(w.HF))
                    l.Add(new Place("landmark", $"{ring.Town.Name} ring", "ring_" + ring.Town.Id, G(ring.At), "where the ring stands that a race goes through: only there for whoever rides one to this town, or the tour (record_start)"));
            }
            if (w.Feature<Archery.ArcheryFeature>() is { Spot: not null } af)
                l.Add(new Place("landmark", $"{Archery.Model.ArcheryKinds.Keeper}, keeper of the archery range", "archery", af.CustomerAt, "the archery range in the woods: she sells a bow and arrows (archery_buy), and a round of nine arrows against two others pays coins for every hit (archery_list, archery_start, archery_shoot)"));
            if (w.Feature<Soaring.SoaringFeature>() is { Spot: not null } sf)
                l.Add(new Place("landmark", $"{Soaring.Model.SoarKinds.Keeper}, who flies the farthest", "soaring", sf.CustomerAt, $"on the highest summit ({WorldLayout.Peaks[0].Name}), a platform over the edge: a gliding contest against her, who comes down the farthest (soar_list, soar_start, soar_fly); the metres and a purse are worth coins. Up there by cablecar_ride or climb_to"));
            if (w.Feature<Sledding.SleddingFeature>() is { Run: not null } slf)
                l.Add(new Place("landmark", $"{Sledding.Model.SledKinds.Keeper}, who keeps the sled run", "sledding", slf.CustomerAt, "at the foot of the northern mountains, where the sled run ends: races down it with everybody who comes along, and always with Ansgar and Liv (sled_list, sled_start, sled_ride); flags and a purse are worth coins. She brings you to the top"));
            foreach (var b in w.Feature<Trade.NoticeFeature>()?.Sheets ?? Array.Empty<Trade.NoticeSheet>())
                if (b.Town != null) l.Add(new Place("notice board", $"{b.Town.Name} notice board", "notices_" + b.Town.Id, b.Front, "says what a trader pays triple for today: notice_read"));
            l.Add(new Place("landmark", "the lake", "lake", G(WorldLayout.LakeCenter), "water: fish here"));
            l.Add(new Place("landmark", "Clover Ranch", "ranch", G(WorldLayout.RanchCenter), "horses"));
            return places = l;
        }

        /// <summary>A walk_to / face target by name: (where it is now, a name for it, how near is near enough).</summary>
        internal static (Func<Vector3?> At, string Name, float Within)? Resolve(GameWorld w, string q)
        {
            q = q.Trim();
            bool Is(string s) => s != null && string.Equals(s, q, StringComparison.OrdinalIgnoreCase);
            bool Has(string s) => s != null && s.Contains(q, StringComparison.OrdinalIgnoreCase);
            // players
            if (NetFeature.Instance is NetFeature net)
            {
                var rp = net.Others.FirstOrDefault(o => Is(o.PlayerName)) ?? net.Others.FirstOrDefault(o => Has(o.PlayerName));
                if (rp != null) return (() => IsLive(rp) ? rp.GlobalPosition : null, rp.PlayerName, 2.5f);
            }
            // someone or something one can walk up to (villagers, residents, horses, dogs)
            foreach (var pass in new[] { true, false })
                foreach (var it in w.Interactables)
                {
                    string n = it switch { Villager v => v.Look?.Name, Resident r => r.ResidentName, Horse h => h.Look.Name, Dog d => d.DogName, _ => null };
                    if (n != null && (pass ? Is(n) : Has(n)))
                    {
                        var node = it as Node3D;
                        return (() => node != null && GodotObject.IsInstanceValid(node) ? node.GlobalPosition : null, n, Math.Max(1.4f, it.InteractRadius * 0.6f));
                    }
                }
            // lots: in front of the lot, by its sign
            var rooms = w.Feature<Dwarves.HallsFeature>()?.Rooms.ToList();
            // (what is called just that before what has it in its name)
            bool Exact(LotSite l) => l.Project == null && (Is(l.Id) || Is(l.Name));
            if ((rooms?.FirstOrDefault(l => Is(l.Site.Id) || Is(l.Site.Name))
                 ?? (WorldLayout.Lots.Any(Exact) || Places(w).Any(x => Is(x.Name) || Is(x.Id)) ? null : rooms?.FirstOrDefault(l => Has(l.Site.Name) && q.Length > 3))) is { } home)
            {
                var fr = WorldLayout.FrontDir(home.Site.Turns);
                var at = home.InteractPoint + new Vector3(fr.X, 0f, fr.Z) * 0.9f;
                return (() => at, $"the home {home.Site.Id} ({home.Site.Name})", 1.5f);
            }
            var site = WorldLayout.Lots.FirstOrDefault(Exact) ?? (Places(w).Any(x => Is(x.Name) || Is(x.Id)) ? null : WorldLayout.Lots.FirstOrDefault(l => l.Project == null && Has(l.Name) && q.Length > 3));
            if (site != null)
            {
                var fr = WorldLayout.FrontDir(site.Turns);
                var (ex, ez) = WorldLayout.LotExtent(site);
                float off = ((site.Turns & 1) == 0 ? ez : ex) * 0.5f + 2.2f;
                var left = new P2(fr.Z, -fr.X);
                var at = w.Terrain.OnGround(site.Center.X + fr.X * off + left.X * 2.4f, site.Center.Z + fr.Z * off + left.Z * 2.4f);
                return (() => at, $"the lot {site.Id} ({site.Name})", 1.5f);
            }
            var pl = Places(w);
            var p = pl.FirstOrDefault(x => Is(x.Name) || Is(x.Id)) ?? pl.FirstOrDefault(x => Has(x.Name) || Has(x.Id));
            if (p != null) return (() => p.At, p.Name, p.Kind == "town" ? 8f : p.Kind == "cave" ? 2f : p.Kind == "built together" ? 0.8f : 3f);
            return null;
        }

        static bool IsLive(Node n) => n != null && GodotObject.IsInstanceValid(n) && n.IsInsideTree();

        static Pace PaceArg(McpArgs a) => a.Str("pace", "run") switch { "walk" => Pace.Walk, "sprint" => Pace.Sprint, _ => Pace.Run };

        public static void Register(McpRegistry r, AgentFeature f)
        {
            var w = f.World;

            r.AddSync("look", "What you see and hear around you: yourself (where, which way you face, on what ground, riding, sitting, " +
                "climbing, your breath), the time and weather, what the interact key would do right now (focus), who and what is near " +
                "(players, villagers, animals, horses, dogs, lot signs, gates, seats, campfires, things to use: with distance, compass " +
                "direction and which way from you: ahead, left, behind-right...), the nearest named places, and how many unread messages " +
                "you have (inbox).", S.Object(("radius", S.Num("How far to look, metres (default 30).", 5, 150))), (c, a) =>
                {
                    float radius = (float)a.Num("radius", 30);
                    var p = w.Player;
                    var me = f.Me;
                    float facing = p.Riding is Horse hr ? hr.Yaw : p.Facing;
                    var mine = new JsonObject
                    {
                        ["name"] = p.Appearance.Name,
                        ["position"] = McpCtx.V3(me),
                        ["facing"] = CompassName(YawBearing(facing)),
                        ["facing_bearing"] = R(YawBearing(facing), 0),
                        ["where"] = RegionOf(w, me),
                        ["ground"] = GroundAt(w, me.X, me.Z),
                        ["mode"] = w.Mode.ToString(),
                    };
                    if (p.Swimming) mine["swimming"] = true;
                    if (p.Riding is Horse h) mine["riding"] = h.Steed ? h.MayGetOff != null ? "Argent, the record keeper's steed: you are in a race (record_list; getting off ends it)" : "Argent, the record keeper's steed: your race is over, ride back to records for the next, or get off" : h.Harness != null ? $"driving a carriage behind {h.Look.Name}" : "horse " + h.Look.Name;
                    else if (p.Riding is Carriages.Carriage) mine["riding"] = "a carriage";
                    else if (p.Riding is Trains.TrainCar) mine["riding"] = "the train";
                    else if (p.Riding is CableCar.CableCabin) mine["riding"] = "the cable car";
                    if (p.Seated != null) mine["sitting"] = true;
                    if (p.OnLadder != null) mine["on_ladder"] = true;
                    if (p.OnCliff) mine["climbing"] = true;
                    if (p.OnCliff || p.Stamina < Cliffs.Stamina) mine["breath"] = $"{p.Stamina:0} of {Cliffs.Stamina:0}";
                    if (p.Fainted) mine["fainted"] = true;
                    if (w.Mode == GameMode.Build && w.Feature<LotsFeature>()?.Build.Lot is LotNode bl) mine["building_on"] = bl.Site.Id;
                    if (f.Jobs.State is { } job) mine["job"] = job;
                    if (f.Nav.Busy) mine["walking_to"] = new JsonObject { ["to"] = f.Nav.TargetName, ["remaining_m"] = R(f.Nav.Remaining, 0) };
                    else if (f.Nav.State == NavState.Failed && f.Nav.Why != null) mine["last_walk"] = f.Nav.Why;

                    float storm = WorldLayout.Storm(me.X, me.Z);
                    var time = new JsonObject
                    {
                        ["clock"] = w.Time.Clock, ["day"] = w.Time.Day,
                        ["light"] = w.Time.Night > 0.6f ? "night" : w.Time.Night > 0.15f ? (w.Time.Hour < 12 ? "dawn" : "dusk") : "day",
                    };
                    if (WorldLayout.Snow(me.X, me.Z) > 0.5f) time["snowy"] = true;
                    if (w.Feature<Skies.WeatherFeature>() is { } sky) time["weather"] = sky.Named.ToLowerInvariant();
                    if (w.Time.Night > 0.6f) time["moon"] = Moonlight.Model.Moon.Name(w.Time.MoonPhase).ToLowerInvariant();
                    if (storm > 0.05f) time["storm"] = storm > 0.6f ? "a storm throws you about: turn back" : "the wind rises: a storm ahead";

                    var near = new List<(float D, JsonObject O)>();
                    int things = 0;
                    void Add(string kind, string name, Vector3 at, Action<JsonObject> more = null)
                    {
                        float d = Flat(at - me);
                        if (d > radius) return;
                        var o = new JsonObject { ["kind"] = kind };
                        if (name != null) o["name"] = name;
                        foreach (var kv in Where(me, facing, at)) o[kv.Key] = kv.Value?.DeepClone();
                        more?.Invoke(o);
                        near.Add((d, o));
                    }
                    if (NetFeature.Instance is NetFeature net)
                        foreach (var o in net.Others)
                            if (o.HasState) Add("player", o.PlayerName, o.GlobalPosition, j =>
                            {
                                if (o.OnTrain) j["doing"] = "on the train";
                                else if (o.InCarriage) j["doing"] = "in a carriage";
                                else if (o.Rides?.Harness != null) j["doing"] = "driving a carriage";
                                else if (!string.IsNullOrEmpty(o.Latest.Horse)) j["doing"] = "riding";
                                else if (o.Building) j["doing"] = "building";
                                else if (o.Rig.Pose != RigPose.Normal) j["doing"] = o.Rig.Pose.ToString().ToLowerInvariant();
                            });
                    foreach (var it in w.Interactables)
                    {
                        string prompt;
                        try { prompt = it.InteractPrompt; } catch { continue; }
                        if (string.IsNullOrEmpty(prompt)) continue;
                        var at = it.InteractPoint;
                        if (at.Y < -500) continue;
                        // (a house is full of furniture: what is in reach of the hand, the rest use_list has)
                        if (it is Household.UseSpot us && !f.InReach(us)) { if (Flat(at - me) <= radius) things++; continue; }
                        bool usable = it.CanInteract(p);
                        // (what rides along with you and is of no use now: the horse under you, a "get off" that is not)
                        if (!usable && Flat(at - me) < 0.6f) continue;
                        var (kind, name) = it switch
                        {
                            Villager v => ("villager", (string)v.Look?.Name),
                            Resident rs => ("resident", rs.ResidentName),
                            Horse hh => ("horse", hh.Look.Name),
                            Dog dg => (dg.Tamed ? "dog (tame)" : "dog", dg.DogName),
                            LotNode ln => ("lot sign", $"{ln.Site.Id} ({ln.Site.Name}){(ln.Model.IsEmpty ? ", empty" : "")}"),
                            GateSpot => ("gate", null),
                            _ => ("thing", null),
                        };
                        Add(kind, name, at, j => { j["use"] = prompt; if (!usable) j["usable"] = false; else if (f.InReach(it)) j["in_reach"] = true; });
                    }
                    if (w.Feature<AmbientFeature>() is AmbientFeature amb)
                        foreach (var an in amb.Animals)
                            if (an.Visible) Add("animal", an.Kind, an.GlobalPosition, j => j["doing"] = an.State.ToString().ToLowerInvariant());
                    if (w.Feature<Campfire.CampfireFeature>() is Campfire.CampfireFeature cf)
                        foreach (var fire in cf.Fires)
                            Add("campfire", string.IsNullOrEmpty(fire.Owner) ? null : fire.Owner + "'s", cf.Centre(fire), j => j["state"] = fire.State(cf.Now).ToString().ToLowerInvariant());
                    near.Sort((x, y) => x.D.CompareTo(y.D));
                    var arr = new JsonArray();
                    foreach (var (_, o) in near.Take(a.Int("limit", 40))) arr.Add(o);

                    var placesNear = new JsonArray();
                    foreach (var pl in Places(w).OrderBy(x => Flat(x.At - me)).Take(4))
                    {
                        var o = new JsonObject { ["kind"] = pl.Kind, ["name"] = pl.Name };
                        foreach (var kv in Where(me, facing, pl.At)) o[kv.Key] = kv.Value?.DeepClone();
                        placesNear.Add(o);
                    }
                    var unread = f.Unread(false);
                    var res = new JsonObject
                    {
                        ["me"] = mine, ["time"] = time,
                        ["focus"] = w.Focus?.InteractPrompt,
                        ["near"] = arr,
                        ["places"] = placesNear,
                        ["unread"] = unread.Count,
                    };
                    if (things > 0) res["furniture"] = $"{things} things in the houses near you to use: use_list, use_object";
                    if (unread.Count > 0) res["latest"] = new JsonArray(unread.TakeLast(3).Select(h => (JsonNode)AgentFeature.Json(h)).ToArray());
                    return McpToolResult.Compact(res);
                });

            r.AddSync("places", "The named places of the world, nearest first: towns, railway stations, mountain peaks, caves, the cable " +
                "car's stations, landmarks (windmill, harbours, the lake...). kind narrows it (town, station, peak, cave, cable car, " +
                "landmark). walk_to takes any of these names.", S.Object(("kind", S.Str("Only this kind.")), ("limit", S.Int("How many (default 40).", 1, 400))), (c, a) =>
                {
                    var me = f.Me;
                    float facing = w.Player.Facing;
                    var kind = a.Str("kind");
                    var arr = new JsonArray();
                    foreach (var pl in Places(w).Where(x => kind == null || x.Kind == kind).OrderBy(x => Flat(x.At - me)).Take(a.Int("limit", 40)))
                    {
                        var o = new JsonObject { ["kind"] = pl.Kind, ["name"] = pl.Name };
                        if (pl.Id != null) o["id"] = pl.Id;
                        foreach (var kv in Where(me, facing, pl.At)) o[kv.Key] = kv.Value?.DeepClone();
                        if (pl.Note != null) o["note"] = pl.Note;
                        arr.Add(o);
                    }
                    return McpToolResult.Compact(new JsonObject { ["places"] = arr, ["lots"] = "lot_list has the building lots" });
                });

            r.Add("walk_to", "Walks (runs by default) to a point or a named target, finding the way round houses, fences, water and " +
                "cliffs, the way a player who knows the way would: x, z, or to (a place from places, a lot id or name, a player, " +
                "a villager, a horse, a dog: it goes after them if they move; to stay with a player, follow_player). Waits until there, or until wait_s (default 60): then it keeps " +
                "walking in the background (call walk_to with no arguments to wait again, look to see how far, stop to stop); it also " +
                "stops waiting when someone speaks to you, so you can answer (the walk goes on). " +
                "Riding a horse, it rides there (round deep water; as near as a horse gets: not into houses; pace sprint gallops). It does not climb: into the mountains and down from them it is climb_to (or glide_to).",
                S.Object(("x", S.Num("East-west, metres.")), ("z", S.Num("North-south, metres (north is -z).")),
                    ("to", S.Str("A name: place, lot, player, villager, horse, dog.")),
                    ("floor", S.Int("With x, z in a house: the floor to go to (0 the ground floor, 1 the one over it).", 0, 3)),
                    ("pace", S.Str("walk, run (default) or sprint.", "walk", "run", "sprint")),
                    ("within", S.Num("How near is near enough, metres (default 1.5).", 0.3, 50)),
                    ("wait_s", S.Num("How long to wait for it, seconds (default 60).", 0, 900))), async (c, a) =>
                {
                    if (w.Mode != GameMode.Play) throw new McpToolException($"you are in {w.Mode} mode (build_exit first)");
                    if (w.Player.Seated != null) throw new McpToolException("you are sitting: seat_stand first");
                    if (w.Player.Riding is Trains.TrainCar) throw new McpToolException("you are on the train: train_alight at a station");
                    if (w.Player.Riding is CableCar.CableCabin) throw new McpToolException("you are in the cable car: cablecar_alight at a station");
                    if (a.Has("to") || a.Has("x"))
                    {
                        (Func<Vector3?> At, string Name, float Within) t;
                        if (a.Has("to")) t = Resolve(w, a.ReqStr("to")) ?? throw new McpToolException($"don't know '{a.Str("to")}' (places, lot_list, look)");
                        else
                        {
                            float x = (float)a.ReqNum("x"), z = (float)a.ReqNum("z");
                            // (under the mountain: the floor at the walker's own height, or the highest one there)
                            var at = w.Terrain.OnGround(x, z);
                            if (a.OptInt("floor") is int up && up > 0)
                            {
                                var house = w.Feature<LotsFeature>()?.Lots.FirstOrDefault(l => !l.Asleep && WorldLayout.LotDist(new P2(x, z), l.Site) <= 0f && (!l.Rock || InHalls(w)))
                                    ?? throw new McpToolException("no house stands there");
                                at = new Vector3(x, house.GroundY + BuildingDims.FloorY(up), z);
                                if (house.LevelAt(at) != up) throw new McpToolException($"{house.Site.Name} has no floor {up} there");
                                f.Nav.Go(() => at, (float)a.Num("within", 0.8), PaceArg(a), $"floor {up} of {house.Site.Name}");
                                goto walking;
                            }
                            if (InHalls(w) && w.Feature<Dwarves.HallsFeature>().Plan is { } city)
                            {
                                float y = city.FloorAt(x, w.Player.GlobalPosition.Y, z);
                                if (!float.IsNaN(y)) at = new Vector3(x, y, z);
                            }
                            t = (() => at, $"({x:0}, {z:0})", 1.5f);
                        }
                        f.Nav.Go(t.At, (float)a.Num("within", t.Within), PaceArg(a), t.Name);
                        walking:;
                    }
                    else if (!f.Nav.Busy)
                        return McpToolResult.Compact(new JsonObject { ["state"] = f.Nav.State.ToString().ToLowerInvariant(), ["why"] = f.Nav.Why, ["at"] = McpCtx.V3(f.Me) });
                    double wait = a.Num("wait_s", 60);
                    ulong t0 = Godot.Time.GetTicksMsec();
                    var start = f.Me;
                    while (f.Nav.Busy && (Godot.Time.GetTicksMsec() - t0) / 1000.0 < wait && !f.Called) await c.Frames(1);
                    var me = f.Me;
                    var o = new JsonObject
                    {
                        ["state"] = f.Nav.State.ToString().ToLowerInvariant(),
                        ["to"] = f.Nav.TargetName,
                        ["at"] = McpCtx.V3(me),
                        ["where"] = RegionOf(w, me),
                        ["walked_m"] = R(Flat(me - start), 0),
                        ["seconds"] = R((Godot.Time.GetTicksMsec() - t0) / 1000f),
                    };
                    if (f.Nav.Busy)
                    {
                        o["remaining_m"] = R(f.Nav.Remaining, 0);
                        o["note"] = f.Called
                            ? "someone spoke to you (see chat): still walking; say to answer, walk_to with no arguments waits again, stop stops"
                            : "still walking: walk_to with no arguments waits for it, stop stops";
                    }
                    if (f.Nav.Why != null && !f.Nav.Busy) o["why"] = f.Nav.Why;
                    var heard = f.Unread(false);
                    if (heard.Count > 0) o["unread"] = heard.Count;
                    return McpToolResult.Compact(o);
                }, mutates: true, timeout: 960);

            r.Add("stop", "Stops walking (walk_to) where you are, and ends a job that goes on (gather, fish, mine, follow_player, guide_player, climb_to, glide_to).", S.Object(), async (c, a) =>
            {
                bool was = f.Nav.Busy || f.Jobs.Running;
                await f.Jobs.End("stopped");
                f.Nav.Stop("stopped");
                return McpToolResult.Compact(new JsonObject { ["stopped"] = was, ["at"] = McpCtx.V3(f.Me) });
            }, mutates: true);

            r.Add("face", "Turns to face something: x, z; or to (a name, as walk_to); or bearing (compass degrees: 0 north, 90 east, 180 " +
                "south, 270 west). Then move_forward (input_hold) goes that way.", S.Object(("x", S.Num("x")), ("z", S.Num("z")),
                    ("to", S.Str("A name.")), ("bearing", S.Num("Compass degrees.", 0, 360))), async (c, a) =>
                {
                    float yaw;
                    var me = w.Player.GlobalPosition;
                    if (a.OptNum("bearing") is double b) yaw = -Mathf.DegToRad((float)b);
                    else
                    {
                        Vector3 at;
                        if (a.Has("to")) at = (Resolve(w, a.ReqStr("to")) ?? throw new McpToolException($"don't know '{a.Str("to")}'")).At() ?? throw new McpToolException("gone");
                        else at = new Vector3((float)a.ReqNum("x"), me.Y, (float)a.ReqNum("z"));
                        var d = at - me;
                        yaw = Mathf.Atan2(-d.X, -d.Z);
                    }
                    if (f.Nav.Busy) f.Nav.Stop("turned");
                    f.Nav.Face(yaw);
                    await c.WaitUntil(() => !f.Nav.Turning, 3, "turning");
                    return McpToolResult.Compact(new JsonObject { ["facing"] = CompassName(YawBearing(w.Player.Facing)), ["bearing"] = R(YawBearing(w.Player.Facing), 0), ["focus"] = w.Focus?.InteractPrompt });
                }, mutates: true);

            r.Add("climb", "Climbs by hand (climb_to does a whole way by itself): the rock you hold on to, holding the key a climber holds: up (move_forward), down, left or right " +
                "along it, until you top out onto a ledge, your breath runs low (keep_breath, default 15 of 100: then rest on a ledge " +
                "or come down), or seconds pass (default 20). Standing at the foot of a cliff facing it (cliff_find go=true), it grabs " +
                "on first. jump leaps up a bit (input_hold jump, costs breath).", S.Object(
                    ("dir", S.Str("up (default), down, left or right.", "up", "down", "left", "right")),
                    ("seconds", S.Num("At most this long (default 20).", 0.5, 120)),
                    ("keep_breath", S.Num("Stop when breath falls to this (default 15).", 0, 100))), async (c, a) =>
                {
                    var p = w.Player;
                    if (w.Mode != GameMode.Play) throw new McpToolException($"you are in {w.Mode} mode");
                    string key = a.Str("dir", "up") switch { "down" => GameInput.Back, "left" => GameInput.Left, "right" => GameInput.Right, _ => GameInput.Forward };
                    float y0 = p.GlobalPosition.Y;
                    if (f.Nav.Busy) f.Nav.Stop("climbing");
                    if (!p.OnCliff)
                    {
                        // grab on: walk into the rock
                        Input.ActionPress(Hearthwick.Names.Of(GameInput.Forward));
                        try { await c.WaitUntil(() => p.OnCliff, 4, "a hold on the rock"); }
                        catch (McpToolException) { throw new McpToolException("there is no rock to climb in front of you (cliff_find go=true stands you at one)"); }
                        finally { Input.ActionRelease(Hearthwick.Names.Of(GameInput.Forward)); }
                    }
                    double secs = a.Num("seconds", 20), keep = a.Num("keep_breath", 15);
                    ulong t0 = Godot.Time.GetTicksMsec();
                    string why = "time is up";
                    Input.ActionPress(Hearthwick.Names.Of(key));
                    try
                    {
                        while (true)
                        {
                            await c.Frames(1);
                            if (!p.OnCliff) { why = p.GlobalPosition.Y > y0 + 0.5f ? "topped out: off the rock, on top" : "off the rock"; break; }
                            if (p.Stamina <= keep) { why = "out of breath: rest (a ledge, or let go with input_hold walk) before going on"; break; }
                            if ((Godot.Time.GetTicksMsec() - t0) / 1000.0 >= secs) break;
                        }
                    }
                    finally { Input.ActionRelease(Hearthwick.Names.Of(key)); }
                    return McpToolResult.Compact(new JsonObject
                    {
                        ["why"] = why, ["on_rock"] = p.OnCliff, ["breath"] = R(p.Stamina, 0), ["winded"] = p.Winded,
                        ["climbed_m"] = R(p.GlobalPosition.Y - y0), ["position"] = McpCtx.V3(p.GlobalPosition),
                        ["ground"] = GroundAt(w, p.GlobalPosition.X, p.GlobalPosition.Z),
                    });
                }, mutates: true, timeout: 150);

            r.Add("interact", "Presses the interact key (E), as a player does: on what is in focus (look's focus), or on a named thing " +
                "near you (target: words from its name or what it does, as look lists them: 'Bram', 'Board the train', 'gate', " +
                "'Sit'): you walk up to it and turn to it first. Talks to villagers, sits down, opens gates, mounts horses, boards the " +
                "train, rings for the cable car, tames dogs, builds on a lot (its sign). Returns what happened and what was said.",
                S.Object(("target", S.Str("What to use (optional: the thing in focus).")), ("radius", S.Num("How far to look for it (default 40 m).", 1, 150))), async (c, a) =>
                {
                    IInteractable it;
                    string q = a.Str("target");
                    if (string.IsNullOrWhiteSpace(q))
                        it = w.Focus ?? throw new McpToolException("nothing in reach to use: look lists what is near (then interact with a target)");
                    else
                    {
                        string Name(IInteractable x) => x switch { Villager v => v.Look?.Name, Resident rs => rs.ResidentName, Horse h => h.Look.Name, Dog d => d.DogName, LotNode ln => ln.Site.Id + " " + ln.Site.Name, GateSpot => "gate", _ => null };
                        bool Match(IInteractable x) => (Name(x)?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) || (x.InteractPrompt?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
                        float rad = (float)a.Num("radius", 40);
                        it = f.FindNear(x => Match(x) && x.CanInteract(w.Player), f.Me, rad) ?? f.FindNear(Match, f.Me, rad)
                             ?? throw new McpToolException($"nothing called '{q}' within {rad:0} m (look lists what is near)");
                    }
                    string prompt = it.InteractPrompt;
                    long before = f.Seq;
                    await f.Use(c, it, prompt);
                    await c.Seconds(0.6);
                    var o = new JsonObject
                    {
                        ["used"] = prompt, ["mode"] = w.Mode.ToString(),
                        ["riding"] = w.Player.Riding switch { Horse h => "horse " + h.Look.Name, Trains.TrainCar => "the train", CableCar.CableCabin => "the cable car", Carriages.Carriage => "a carriage", _ => null },
                        ["sitting"] = w.Player.Seated != null,
                        ["heard"] = new JsonArray(f.Since(before).Select(h => (JsonNode)AgentFeature.Json(h)).ToArray()),
                    };
                    return McpToolResult.Compact(o);
                }, mutates: true, timeout: 400);

            r.AddSync("say", "Says something to everyone in the game (the chat; it shows over your head too). Be kind: others may be children.",
                S.Object(("text", S.Str($"What to say (a chat line holds {ChatText.Max} characters; more goes out as several lines)."))), (c, a) =>
                {
                    var net = NetFeature.Instance;
                    if (net == null || !net.Online) throw new McpToolException("you are not in a game with others (agent_join)");
                    string text = a.ReqStr("text");
                    net.SayTool(text);
                    return McpToolResult.Compact(new JsonObject { ["said"] = text });
                }, mutates: true);

            r.AddSync("inbox", "What you heard and what happened since you last looked: chat from players, what villagers and residents " +
                "near you said, notices (a train arriving, a rope slipping off, someone joining). peek=true leaves them unread.",
                S.Object(("peek", S.Bool("Do not mark them read."))), (c, a) =>
                {
                    var l = f.Unread(!a.Bool("peek", false));
                    var res = McpToolResult.Compact(new JsonObject { ["messages"] = new JsonArray(l.Select(h => (JsonNode)AgentFeature.Json(h)).ToArray()), ["clock"] = w.Time.Clock });
                    // (the chat read here does not come along with an answer any more: what the notebook has on who spoke does so now)
                    if (AgentMode.Active) f.AttachNotes(res, l.Where(h => h.Kind != "notice").Select(h => h.From));
                    return res;
                });

            r.Add("emote", "Waves (the emote key, G). Sitting on a log of a burning fire it plays the guitar instead (guitar_play).", S.Object(), async (c, a) =>
            {
                GameInput.Send(GameInput.Emote, true);
                await c.Frames(2);
                GameInput.Send(GameInput.Emote, false);
                await c.Frames(10);
                return McpToolResult.Compact(new JsonObject { ["pose"] = w.Player.Rig.Pose.ToString() });
            }, mutates: true);

            // ---- who the agent is

            r.Add("agent_join", "Joins a multiplayer game as a player (the agent gateway's join calls this): address (host[:port]), name, " +
                "and a look: appearance (as player_appearance shows it) or look_seed; home is the folder that keeps who this player is (their " +
                "look, their journal, their notebook) between visits.", S.Object(
                    ("address", S.Str("host[:port], e.g. 127.0.0.1:7777.")), ("name", S.Str("The player's name.")),
                    ("look_seed", S.Int("A random look from this seed (default: from the name).")),
                    ("appearance", S.Any("Appearance fields (player_appearance), over the remembered or random look.")),
                    ("home", S.Str("Folder for the player's file and journal (default user://agents).")),
                    ("arrive", S.Any("Where they come into the world: { position: [x, y, z], facing, beside: whose place that is } (default: where they left it, or the plaza)."))), async (c, a) =>
                {
                    var net = NetFeature.Instance ?? throw new McpToolException("no multiplayer in this game");
                    if (net.Online) throw new McpToolException($"already in {net.ServerName} as {net.MyName} (agent_leave first)");
                    string name = CleanName(a.ReqStr("name"));
                    string home = a.Str("home") is { Length: > 0 } hd ? hd : ProjectSettings.GlobalizePath("user://agents");
                    string file = IdentityFile(home, name);
                    var look = a.OptInt("look_seed") is int ls ? Appearance.Random(new Random(ls)) : LookOf(home, name);
                    if (a.Obj("appearance") is JsonObject ap) look = look.With(ap);
                    look.Name = name;
                    f.IdentityFile = file;
                    SaveSystem.PathOverride = file;
                    f.ReadNotes();
                    w.Feature<Journal.JournalFeature>()?.Reload();
                    w.Feature<Bags.BagFeature>()?.Reload();
                    w.Feature<Friends.FriendsFeature>()?.Reload();
                    w.Player.SetAppearance(look);
                    f.SaveIdentity();
                    f.Nav.Stop("joining");
                    f.ClearInbox();
                    var arrive = a.Obj("arrive");
                    net.Join(a.ReqStr("address"), look, arrive);
                    await c.WaitUntil(() => net.Online && !Main.Instance.Busy || !net.Online && !net.Connecting, 30, "the game's world");
                    if (!net.Online) throw new McpToolException(net.Status ?? "could not join");
                    await c.Frames(10);
                    var me = f.Me;
                    var answer = new JsonObject
                    {
                        ["joined"] = net.ServerName, ["name"] = net.MyName, ["position"] = McpCtx.V3(me),
                        ["where"] = RegionOf(w, me),
                        ["players"] = new JsonArray(net.Others.Select(o => (JsonNode)o.PlayerName).ToArray()),
                        ["look"] = look.ToJson(),
                        ["next"] = "look around (look), see the world (places), walk (walk_to), say hello (say)",
                    };
                    if (arrive?["beside"] is { } by) answer["beside"] = by.DeepClone();
                    return McpToolResult.Compact(answer);
                }, mutates: true, timeout: 45);

            r.AddSync("agent_leave", "Leaves the multiplayer game (whatever this player's agent was doing is broken off).", S.Object(), (c, a) =>
            {
                var net = NetFeature.Instance;
                McpHost.BreakOff();
                f.Nav.Stop("left");
                if (net?.Online == true) net.Leave();
                return McpToolResult.Compact(new JsonObject { ["left"] = true });
            }, mutates: true).Aside = true;

            r.AddSync("agent_another", "Starts another agent's game in this same program (the agent gateway, which then waits for its MCP port): what " +
                "they would each have in memory for themselves they share.", S.Object(
                    ("port", S.Int("The MCP port it listens on.", 1024, 65535)), ("token", S.Str("The token it wants."))), (c, a) =>
                {
                    var flags = new Dictionary<string, string> { ["mcp"] = a.Int("port", 0).ToString(), ["mcp-token"] = a.Str("token") ?? "" };
                    if (Copies.Open(w.GetTree(), flags) is { } no) throw new McpToolException(no);
                    return McpToolResult.Compact(new JsonObject { ["starting"] = true });
                }, mutates: true).Aside = true;

            r.AddSync("agent_info", "This game as an agent's body: whether it is in a game, as whom, and whether it plays by the rules.", S.Object(), (c, a) =>
            {
                var net = NetFeature.Instance;
                return McpToolResult.Compact(new JsonObject
                {
                    ["ready"] = w.Ready, ["agent_mode"] = AgentMode.Active, ["fair"] = AgentMode.Fair,
                    ["online"] = net?.Online ?? false, ["connecting"] = net?.Connecting ?? false, ["status"] = net?.Status,
                    ["name"] = net?.Online == true ? net.MyName : w.Player.Appearance.Name, ["server"] = net?.ServerName,
                    ["mode"] = w.Mode.ToString(),
                    ["chat_waiting"] = f.ChatWaiting,
                });
            });

            r.AddSync("agent_peers", "The other agents playing through the same gateway (the gateway says, when one joins or leaves): " +
                "what they say in the chat ends this agent's wait only when it names this player.",
                S.Object(("names", S.Any("Their names (an array)."))), (c, a) =>
                {
                    f.Peers.Clear();
                    if (a.Node("names") is JsonArray names)
                        foreach (var n in names)
                            if (n is JsonValue v && v.TryGetValue(out string name) && !string.IsNullOrWhiteSpace(name)) f.Peers.Add(name.Trim());
                    return McpToolResult.Compact(new JsonObject { ["peers"] = new JsonArray(f.Peers.Select(p => (JsonNode)p).ToArray()) });
                });
        }

        static string CleanName(string n)
        {
            var s = new string((n ?? "").Trim().Where(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '\'' or '_').ToArray()).Trim();
            if (s.Length == 0) throw new McpToolException("give your player a name (letters)");
            return s.Length > 24 ? s[..24] : s;
        }

        /// <summary>The file that keeps who this player is (their look; their journal, bag and notebook lie next to it).</summary>
        public static string IdentityFile(string home, string name) => System.IO.Path.Combine(home, FileName(name) + ".json");

        /// <summary>The look they come with: the one they had, or one that goes with the name.</summary>
        public static Appearance LookOf(string home, string name)
        {
            string file = IdentityFile(home, name);
            try
            {
                if (System.IO.File.Exists(file) && JsonNode.Parse(System.IO.File.ReadAllText(file))?["player"]?["appearance"] is JsonNode an) return Appearance.FromJson(an);
            }
            catch (Exception e) { GD.PrintErr($"[agent] {file}: {e.Message}"); }
            var look = Appearance.Random(new Random(StableHash(name)));
            look.Name = name;
            return look;
        }

        static string FileName(string name) => new string(name.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());

        static int StableHash(string s)
        {
            unchecked { int h = 23; foreach (char ch in s.ToLowerInvariant()) h = h * 31 + ch; return h & 0x7fffffff; }
        }

        // ---- the walked versions (agent mode): the tool's own job, done the way a player does it

        public static void Fair(McpRegistry r)
        {
            var f = AgentFeature.Instance;
            if (f == null) return;
            var w = f.World;
            McpArgs Without(McpArgs a, params string[] names)
            {
                var o = (JsonObject)a.Raw.DeepClone();
                foreach (var n in names) o.Remove(n);
                return new McpArgs(o);
            }
            void Walk(string name, string note, Func<Func<McpCtx, McpArgs, Task<McpToolResult>>, McpCtx, McpArgs, Task<McpToolResult>> run)
            {
                var t = r.Find(name);
                if (t == null) return;
                var orig = t.Run;
                t.Run = (c, a) => run(orig, c, a);
                t.TimeoutSec = Math.Max(t.TimeoutSec, 600);
                t.Info.Description = (t.Info.Description ?? "") + " " + note;
            }
            Vector3 Ground(Vector3 v) => w.Terrain.OnGround(v.X, v.Z);

            Walk("train_board", "(You walk to the station first, if it is near; you wait for the train, calling it at the timetable board, and board it.)", async (orig, c, a) =>
            {
                var rail = w.Feature<Trains.RailwayFeature>() ?? throw new McpToolException("this world has no railway");
                var me = f.Me;
                var want = a.Str("station");
                var st = want != null
                    ? WorldLayout.Rail.Stations.FirstOrDefault(x => string.Equals(x.Id, want, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, want, StringComparison.OrdinalIgnoreCase))
                      ?? throw new McpToolException($"no station '{want}' (railway_info)")
                    : WorldLayout.Rail.Stations.OrderBy(x => (x.PlatformCenter - new P2(me.X, me.Z)).Length).First();
                if (w.Player.Riding is Horse) w.Feature<HorsesFeature>()?.Dismount();
                var pc = w.Terrain.OnGround(st.PlatformCenter.X, st.PlatformCenter.Z);
                await f.WalkTo(c, () => pc, 4f, st.Name + "'s platform");
                bool there() => rail.Train.State == Trains.TrainState.Dwelling && rail.Train.AtStation == st;
                if (!there() && rail.Eta(st) > 25f)
                {
                    var tt = f.FindNear(i => i.InteractPrompt.StartsWith("Wait for the train") && i.CanInteract(w.Player), pc, 40f);
                    if (tt != null) await f.Use(c, tt, "the timetable board");
                }
                await f.WaitFor(c, there, 480, "the train to come in");
                var board = f.FindNear(i => i.InteractPrompt.StartsWith("Board the train") && i.CanInteract(w.Player), f.Me, 60f)
                            ?? throw new McpToolException("the train is in, but no door is in reach");
                await f.Use(c, board, "the train");
                await c.WaitUntil(() => w.Player.Riding is Trains.TrainCar, 5, "getting on");
                return McpToolResult.Compact(new JsonObject { ["boarded"] = true, ["at"] = st.Name, ["note"] = "train_skip goes on to the next stop, train_alight gets off there" });
            });

            Walk("cablecar_ride", "(You walk into the station first, if it is near, ring for a cabin and get in.)", async (orig, c, a) =>
            {
                var cc = w.Feature<CableCar.CableCarFeature>();
                if (cc?.Line == null) throw new McpToolException("this world has no cable car");
                var me = f.Me;
                int st = a.Str("from") switch { "valley" => 0, "summit" => 1, null => cc.StationXf(0).Origin.DistanceTo(me) <= cc.StationXf(1).Origin.DistanceTo(me) ? 0 : 1, var o => throw new McpToolException($"from must be valley or summit, not '{o}'") };
                var xf = cc.StationXf(st);
                var door = xf * new Vector3(0, 0, CableCar.CableLine.HallHalfL + 2f);
                var platform = xf * new Vector3(0, 0.3f, -1.5f);
                if (Flat(platform - me) > 6f) await f.WalkTo(c, () => door, 2f, cc.StationName(st));
                await f.WalkTo(c, () => platform, 1.5f, "the platform");
                IInteractable Board() => f.FindNear(i => i.InteractPrompt.StartsWith("Ride the cable car") && i.CanInteract(w.Player), platform, 20f);
                if (Board() == null)
                {
                    var bell = f.FindNear(i => i.InteractPrompt.StartsWith("Ring for the cable car") && i.CanInteract(w.Player), platform, 20f);
                    if (bell != null) await f.Use(c, bell, "the bell");
                    await f.WaitFor(c, () => Board() != null, 400, "a cabin");
                }
                await f.Use(c, Board(), "the cabin");
                await c.WaitUntil(() => cc.Riding, 5, "getting in");
                return McpToolResult.Compact(new JsonObject { ["riding"] = cc.RidingCabin?.Index, ["from"] = cc.StationName(st), ["note"] = "cablecar_skip to the end of the ride, cablecar_alight to get out" });
            });

            Walk("horse_mount", "(You walk up to the horse first.)", async (orig, c, a) =>
            {
                if (a.Bool("dismount", false)) return await orig(c, a);
                var hf = w.Feature<HorsesFeature>() ?? throw new McpToolException("no horses");
                var h = hf.Horses.FirstOrDefault(x => x.Id == a.Str("id")) ?? hf.LastRidden ?? throw new McpToolException("which horse? (horse_list)");
                if (h.Harness != null) throw new McpToolException("it stands before a carriage: carriage_board drives that, carriage_hitch off=true lets the horse out");
                if (!hf.Carries(h)) throw new McpToolException($"{h.Look.Name} is the prize of {h.Winner}, and carries nobody else");
                if (w.Player.Riding != null) hf.Dismount();
                await f.Use(c, h, h.Look.Name);
                await c.WaitUntil(() => w.Player.Riding == h, 4, "getting on");
                return McpToolResult.Compact(new JsonObject { ["riding"] = h.Id, ["name"] = h.Look.Name, ["note"] = "walk_to steers it; horse_mount dismount=true gets off" });
            });

            Walk("seat_sit", "(You walk to the seat first.)", async (orig, c, a) =>
            {
                // (the seat itself, on whatever floor it is, also under the mountain: the ground at its x, z is another place)
                var p = w.Player;
                var from = a.OptNum("x") is double x && a.OptNum("z") is double z ? new Vector3((float)x, p.GlobalPosition.Y, (float)z) : p.GlobalPosition;
                var seat = Seats.Pick(from, p, a.Has("bed") ? a.Bool("bed", false) : null) ?? throw new McpToolException("no free seat within 30 m of there");
                if (p.Seated != seat && seat.Stand.DistanceTo(p.GlobalPosition) > 1.4f)
                {
                    if (p.Seated != null) { p.StandUp(); await c.WaitUntil(() => p.Seated == null && !p.Sitting, 5, "getting up"); }
                    // (a bed is got into from either side: the one there is a way to)
                    try { await f.WalkTo(c, () => seat.Stand, 0.8f, seat.Bed ? "the bed" : "the seat"); }
                    catch (McpToolException) when (seat.Twin != null) { await f.WalkTo(c, () => seat.Twin.Stand, 0.8f, seat.Bed ? "the bed" : "the seat"); }
                }
                a = Without(a, "teleport");
                a.Raw["x"] = seat.At.X; a.Raw["z"] = seat.At.Z;
                return await orig(c, a);
            });

            Walk("use_object", "(You walk up to it first by yourself, also up the stairs, if it is in a house near you: use_list has them all.)", async (orig, c, a) =>
            {
                var hh = w.Feature<Household.HouseholdFeature>() ?? throw new McpToolException("nothing to use in this world");
                var spot = hh.Meant(a.Str("object"), true);
                if (!hh.InReach(spot))
                {
                    if (w.Player.Seated != null) { w.Player.StandUp(); await c.WaitUntil(() => w.Player.Seated == null && !w.Player.Sitting, 5, "getting up"); }
                    if (w.Player.Riding is Horse) { w.Feature<HorsesFeature>()?.Dismount(); await c.Frames(10); }
                    await f.WalkUpTo(c, spot);
                }
                if (w.Player.Riding == null) await f.FaceTowards(c, spot.At.Origin);
                a = Without(a, "go", "page");
                a.Raw["object"] = spot.Key;
                return await orig(c, a);
            });

            Walk("cliff_find", "(go=true: you walk to the place and turn to the rock.)", async (orig, c, a) =>
            {
                var res = await orig(c, Without(a, "go"));
                if (!a.Bool("go", false) || res.IsError || res.Structured is not JsonObject o || o["found"]?.GetValue<bool>() != true) return res;
                var s = o["stand"] as JsonArray;
                var stand = new Vector3((float)s[0].GetValue<double>(), (float)s[1].GetValue<double>(), (float)s[2].GetValue<double>());
                await f.WalkTo(c, () => stand, 0.6f, "the foot of the rock");
                f.Nav.Face(Mathf.DegToRad((float)o["yaw_deg"].GetValue<double>()));
                await c.WaitUntil(() => !f.Nav.Turning, 3, "turning");
                o["position"] = McpCtx.V3(w.Player.GlobalPosition);
                o["ready"] = "facing the rock: input_hold move_forward climbs";
                return McpToolResult.Compact(o);
            });

            Walk("become", "(teleport=true: you walk up to them first.)", async (orig, c, a) =>
            {
                if (a.Bool("teleport", false) && a.Str("name") is string name)
                {
                    var who = w.Interactables.OfType<IBecomable>().Where(b => string.Equals(b.BecomeLook?.Name, name, StringComparison.OrdinalIgnoreCase) && b.CanBecome(w.Player))
                        .OrderBy(b => b.Body.GlobalPosition.DistanceTo(f.Me)).FirstOrDefault() ?? throw new McpToolException($"nobody called {name} (villager_list, resident_list)");
                    await f.WalkTo(c, () => who.Body.GlobalPosition, 1.8f, name);
                    await f.FaceTowards(c, who.Body.GlobalPosition);
                }
                return await orig(c, Without(a, "teleport"));
            });

            Walk("dog_tame", "(fetch=true: you walk up to the dog first.)", async (orig, c, a) =>
            {
                if (a.Bool("fetch", false) && w.Feature<DogsFeature>() is DogsFeature df)
                {
                    var me = f.Me;
                    var dog = a.OptInt("index") is int i && i >= 0 && i < df.Dogs.Count ? df.Dogs[i] : df.Dogs.Where(d => !d.Tamed).OrderBy(d => d.GlobalPosition.DistanceTo(me)).FirstOrDefault();
                    if (dog == null) throw new McpToolException("no wild dog about");
                    await f.WalkTo(c, () => dog.GlobalPosition, Dog.TameReach - 0.8f, "the " + dog.Kind);
                    var o = Without(a, "fetch");
                    o.Raw["index"] = dog.Index;
                    return await orig(c, o);
                }
                return await orig(c, Without(a, "fetch"));
            });

            Walk("animal_lead", "(fetch=true: you walk up to the animal first.)", async (orig, c, a) =>
            {
                if (a.Bool("fetch", false) && !a.Bool("release", false) && w.Feature<AmbientFeature>() is AmbientFeature amb)
                {
                    string kind = a.Str("kind");
                    var me = f.Me;
                    var an = amb.Animals.Where(x => x.Leadable && !x.Away && x.LedBy == null && (kind == null || x.Kind == kind)).OrderBy(x => x.Position.DistanceTo(me)).FirstOrDefault()
                             ?? throw new McpToolException("no animal to lead about");
                    await f.WalkTo(c, () => an.GlobalPosition, 2f, "the " + an.Kind);
                }
                return await orig(c, Without(a, "fetch"));
            });

            async Task SitByFire(McpCtx c)
            {
                var cf = w.Feature<Campfire.CampfireFeature>() ?? throw new McpToolException("no campfires");
                var me = f.Me;
                var fire = cf.Fires.Where(x => x.Lit(cf.Now)).OrderBy(x => Flat(cf.Centre(x) - me)).FirstOrDefault() ?? throw new McpToolException("no fire burning (fire_make lights one)");
                var at = cf.Centre(fire);
                await f.WalkTo(c, () => at, 2.2f, "the fire");
                var sit = r.Find("seat_sit") ?? throw new McpToolException("no seats");
                var res = await sit.Run(c, new McpArgs(new JsonObject { ["x"] = at.X, ["z"] = at.Z }));
                if (res.IsError) throw new McpToolException("could not sit by the fire: " + res.Content.FirstOrDefault()?["text"]);
                await c.WaitUntil(() => w.Player.Seated != null, 6, "sitting down");
            }
            Walk("guitar_play", "(sit=true: you walk to the fire and sit on a log first.)", async (orig, c, a) =>
            {
                if (a.Bool("sit", false) && a.Bool("on", true) && w.Player.Seated == null) await SitByFire(c);
                return await orig(c, Without(a, "sit"));
            });
            Walk("fire_rest", "(sit=true: you walk to the fire and sit on a log first.)", async (orig, c, a) =>
            {
                if (a.Bool("sit", false) && w.Player.Seated == null) await SitByFire(c);
                return await orig(c, Without(a, "sit"));
            });

            Walk("harvest_pick", "(You walk the last stretch to it, or dive down to a shell, if it is within 60 m. For a round of many: gather.)", async (orig, c, a) =>
            {
                if (w.Feature<Trade.HarvestFeature>() is { } h && f.Jobs.FindFor(h, a) is { } find)
                {
                    if (!h.InReach(find, 0.4f) && await f.Jobs.Reach(c, h, find) is string no) throw new McpToolException($"could not get to it: {no}");
                    a = Without(a, "item");
                    a.Raw["id"] = (double)find.Id;
                }
                return await orig(c, a);
            });

            Walk("fish_cast", "(With x, z you walk to the water's edge facing that point first.)", async (orig, c, a) =>
            {
                if (a.OptNum("x") is double x && a.OptNum("z") is double z)
                {
                    var at = new Vector3((float)x, w.Terrain.HeightAt((float)x, (float)z), (float)z);
                    if (Flat(at - f.Me) > 9f)
                    {
                        f.Nav.Go(() => at, 6f, Pace.Run, "the water", stopAtWater: true);
                        await f.WaitFor(c, () => !f.Nav.Busy, 300, "the water (you are on your way there)");
                        if (f.Nav.State == NavState.Failed) throw new McpToolException("could not walk to the water: " + f.Nav.Why);
                    }
                    await f.FaceTowards(c, at);
                }
                return await orig(c, Without(a, "x", "z"));
            });
        }
    }
}
