// The people who live in the houses the player builds: for every resident in a lot's model (build mode's Residents
// tool, Building/BuildPanel.cs) a Resident walks about that house (Villagers/Resident.cs). The lots are the truth:
// whenever one changes (an edit, an undo, another player's edit, a save loaded) its residents are made to match, and
// the way round the house (Building/Model/HomeNav.cs) is worked out again. Beds are shared out here: the residents in
// the order they moved in, one place each in the house's beds (two in a double bed).
//
// Multiplayer: like the villagers, one game walks them (SharedWorld) and the others' copies follow
// (EntityKind.Resident, Net/EntitySync.cs); talking to one asks that game, and what they say comes back to everyone.
//
// The dwarves in the halls under the mountain are residents too (ResidentsFeature.Halls.cs, Resident.Halls.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Villagers
{
    [GameFeature("residents", 220)]
    public sealed partial class ResidentsFeature : Node3D, IGameFeature, IMcpState
    {
        public readonly List<Resident> All = new();
        readonly Dictionary<int, Resident> byKey = new();
        readonly Dictionary<LotNode, HomeNav> navs = new();
        readonly Dictionary<Town, List<Vector3>> townWps = new();
        GameWorld world;
        bool needSync;

        public float Hour => world.Time.Hour;
        /// <summary>Which night it is (a night runs past midnight into the next day).</summary>
        public int NightId => world.Time.Hour >= 12f ? world.Time.Day : world.Time.Day - 1;
        public int Day => NightId;
        /// <summary>Hours since the game began.</summary>
        public double Clock => world.Time.Day * 24.0 + world.Time.Hour;

        public Resident ByKey(int key) => byKey.TryGetValue(key, out var r) ? r : null;

        public void Init(GameWorld w)
        {
            world = w;
            Events.On(Events.LotChanged, o => { if (o is LotNode lot) Sync(lot); });
            // (its seats and beds are others now)
            Events.On(Events.LotBuilt, o => { foreach (var r in All) if (r.Lot == o) r.HomeChanged(); });
            Events.On(Events.PlotRemoved, o => { if (o is LotSite site) foreach (var r in All.Where(r => r.Lot == null || !IsInstanceValid(r.Lot) || r.Lot.Site == site).ToList()) Remove(r); });
            SharedWorld.On("resident_talk", (who, arg) => { if (int.TryParse(arg, out int k)) ByKey(k)?.Talk(who); });
            SharedWorld.OnEvent("resident_say", data =>
            {
                var parts = data.Split('\n', 3);
                if (parts.Length == 3 && int.TryParse(parts[0], out int k) && ByKey(k) is Resident r)
                    r.Say(parts[2], double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sec) ? sec : 4);
            });
        }

        // (the lots and plots are all loaded by the first frame)
        public void NewGame() => needSync = true;
        public void Load(JsonNode data) => needSync = true;

        LotsFeature Lots => world.Feature<LotsFeature>();

        void SyncAll()
        {
            foreach (var r in All.Where(r => r.Lot == null || !IsInstanceValid(r.Lot)).ToList()) Remove(r);
            if (Lots == null) return;
            foreach (var lot in Lots.Lots) Sync(lot, startup: true);
        }

        /// <summary>Who lives on a lot in every game: its id and the resident's uid (lots are known by id everywhere).</summary>
        public static int KeyOf(string lotId, long uid)
        {
            uint h = 2166136261;
            foreach (char c in lotId) { h ^= c; h *= 16777619; }
            return (int)((h & 0x7FFFFF) << 8) | (int)(uid & 0xFF);
        }

        /// <summary>How a lot's resident looks (one with no look of its own: one made up from who they are), with their name.</summary>
        public static Appearance LookOf(string lotId, Building.Model.Resident m)
        {
            var look = m.Look != null ? Appearance.FromJson(m.Look) : Appearance.Random(new Random(KeyOf(lotId, m.Uid)));
            look.Name = m.Name;
            return look;
        }

        /// <summary>Makes a lot's residents match its model.</summary>
        void Sync(LotNode lot, bool startup = false)
        {
            navs.Remove(lot);
            var want = lot.Model.Residents;
            var here = All.Where(r => r.Lot == lot).ToList();
            foreach (var r in here.Where(r => !want.Any(m => m.Uid == r.Uid))) Remove(r);
            foreach (var m in want)
            {
                var look = LookOf(lot.Site.Id, m);
                string text = look.ToJson().ToJsonString();
                var r = here.FirstOrDefault(x => x.Uid == m.Uid);
                if (r != null)
                {
                    // (a new look before our eyes: build mode's, or someone became them)
                    if (r.LookText != text) r.SetLook(look, text);
                    continue;
                }
                int key = KeyOf(lot.Site.Id, m.Uid);
                if (byKey.ContainsKey(key)) continue;
                r = new Resident(key) { Name = $"Resident_{lot.Site.Id}_{m.Uid}", Lot = lot, Uid = m.Uid, Look = look, LookText = text };
                AddChild(r);
                All.Add(r);
                byKey[key] = r;
                world.Interactables.Add(r);
                // (moving in while the game runs: they arrive at the front and walk in)
                r.Place(this, newcomer: !startup && !SharedWorld.Follower);
            }
            foreach (var r in All.Where(r => r.Lot == lot)) r.HomeChanged();
        }

        void Remove(Resident r)
        {
            Seats.Release(r);
            All.Remove(r);
            byKey.Remove(r.Key);
            world.Interactables.Remove(r);
            r.QueueFree();
        }

        /// <summary>Someone became this resident: they take that player's old look and name, in their lot (so it is
        /// saved and sent on like any change to the lot, but is no build step to undo).</summary>
        public void Become(Resident r, Appearance look)
        {
            var lot = r.Lot;
            if (!IsInstanceValid(lot)) return;
            lot.Model.SetResidentLook(r.Uid, look.ToJson());
            lot.Model.RenameResident(r.Uid, look.Name);
            // (the undo steps kept for this lot no longer fit it)
            if (world.Mode != GameMode.Build) Lots?.Build.Forget(lot.Site.Id);
            Events.Emit(Events.LotChanged, lot);
        }

        // ---- what the residents ask

        public HomeNav NavOf(LotNode lot)
        {
            if (!navs.TryGetValue(lot, out var nav)) navs[lot] = nav = HomeNav.Build(lot.Model);
            return nav;
        }

        /// <summary>The town a lot is in: its villagers' waypoints, on the ground (null out in the country).</summary>
        public List<Vector3> TownWaypoints(LotNode lot)
        {
            var town = WorldLayout.TownAt(lot.Site.Center);
            if (town == null) return null;
            if (!townWps.TryGetValue(town, out var list))
                townWps[town] = list = WorldPlan.Waypoints(town).Select(p => world.Terrain.OnGround(p.X, p.Z)).ToList();
            return list;
        }

        IEnumerable<Resident> Housemates(Resident r) => All.Where(o => o.Lot == r.Lot);

        /// <summary>The bed place this resident sleeps in (null: none left for them).</summary>
        public NavSpot BedFor(Resident r)
        {
            var beds = NavOf(r.Lot).Beds;
            if (beds.Count == 0) return null;
            int i = Housemates(r).OrderBy(o => o.Uid).ToList().IndexOf(r);
            return i >= 0 && i < beds.Count ? beds[i] : null;
        }

        /// <summary>Nobody else in the house is on that seat or on the way to it, and no player (or anyone else) sits on it
        /// (World/Seats.cs).</summary>
        public bool SeatFree(Resident r, NavSpot seat) =>
            !Housemates(r).Any(o => o != r && o.Spot != null && o.Spot.Key == seat.Key) && !Seats.Taken(r.Lot, seat.Key, except: r);

        /// <summary>A seat nobody is using or walking to, that can be reached (null: none).</summary>
        public NavSpot FreeSeat(Resident r, (float[] Cost, int[] From) search)
        {
            var free = NavOf(r.Lot).Seats.Where(s => s.ApproachIn(search) >= 0 && SeatFree(r, s)).ToList();
            return free.Count == 0 ? null : free[(int)(GD.Randi() % (uint)free.Count)];
        }

        // ---- every frame

        public void Tick(double dt)
        {
            if (needSync) { needSync = false; SyncAll(); }
            var pp = world.Player.Here;   // (where the player's eyes are: in an animal they hopped into, Hopping/)
            var halls = world.Feature<HallsFeature>();
            StepHalls(halls);
            foreach (var r in All)
            {
                if (r.Rig == null || !IsInstanceValid(r.Lot)) continue;
                float d = new Vector2(r.GlobalPosition.X - pp.X, r.GlobalPosition.Z - pp.Z).Length();
                bool rock = r.Lot.Rock;
                bool show = rock ? halls is { Shown: true } && (r.Away ? !halls.TakenAway(r.GlobalPosition) : !r.Lot.Ghosted && r.Lot.LevelShown(r.Level)) : d < 200f && r.Lot.LevelShown(r.Level);
                if (r.Visible != show) r.Visible = show;
                r.Rig.Animate = d < 100f;
                if (SharedWorld.Follower) { if (show) r.FollowNet(dt); }
                else if (!rock || halls is { AnyoneIn: true }) r.Sim(dt, this);
            }
        }

        // ---- MCP

        public string StateKey => "residents";
        public JsonNode McpState() => new JsonObject
        {
            ["count"] = All.Count,
            ["away"] = All.Count(r => r.Away),
            ["sleeping"] = All.Count(r => r.Sleeping),
        };

        JsonObject Info(Resident r) => new()
        {
            ["name"] = r.ResidentName, ["uid"] = r.Uid, ["lot"] = r.Lot.Site.Id, ["key"] = r.Key, ["doing"] = r.Doing, ["act"] = r.Act.ToString(),
            ["away"] = r.Away, ["level"] = r.Level, ["pose"] = r.Rig?.Pose.ToString(), ["position"] = McpCtx.V3(r.GlobalPosition),
            ["has_bed"] = BedFor(r) != null, ["visible"] = r.Visible,
            ["hours"] = new JsonObject { ["bed"] = Math.Round(r.BedTime, 2), ["wake"] = Math.Round(r.WakeTime, 2), ["home_by"] = Math.Round(r.HomeBy, 2) },
            ["distance"] = Math.Round(r.GlobalPosition.DistanceTo(world.Player.GlobalPosition), 1),
        };

        LotNode LotArg(McpArgs a)
        {
            string id = a.Str("lot") ?? Lots?.Build.Lot?.Site.Id ?? throw new McpToolException("missing 'lot' (lot_list)");
            return Lots?.Find(id) ?? throw new McpToolException($"unknown lot '{id}' (lot_list)");
        }

        /// <summary>An edit of a lot's residents with an undo step, sent on like any build edit.</summary>
        void Edit(LotNode lot, Func<LotModel, bool> op)
        {
            var before = lot.Model.ToJson();
            if (!op(lot.Model)) { lot.Model = LotModel.FromJson(before); throw new McpToolException("nothing changed"); }
            Lots.Build.PushUndo(lot, before);
            Events.Emit(Events.LotChanged, lot);
        }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("resident_list", "The people living in the player's houses (lot omitted: every lot): name, uid, what they are doing, " +
                "away from home, floor, pose, whether they have a bed, their bedtime / waking hours.", S.Object(("lot", S.Str("Lot id."))), (c, a) =>
            {
                string lot = a.Str("lot");
                var arr = new JsonArray();
                foreach (var r in All.Where(r => IsInstanceValid(r.Lot) && (lot == null || r.Lot.Site.Id == lot))) arr.Add(Info(r));
                return McpToolResult.Json(new JsonObject { ["residents"] = arr });
            });

            reg.AddSync("resident_nav", "Debug: a text map of where a lot's residents can walk, seen from a resident (uid) or from the street.",
                S.Object(("lot", S.Str("Lot id.")), ("uid", S.Int("A resident's uid (omit: from the street)."))), (c, a) =>
            {
                var lot = LotArg(a);
                var nav = NavOf(lot);
                int from = nav.Street[nav.Street.Count / 2];
                if (a.OptInt("uid") is int u && All.FirstOrDefault(r => r.Lot == lot && r.Uid == u) is Resident res)
                {
                    var l = lot.WorldToLocal(res.GlobalPosition);
                    from = nav.Nearest(l.X, l.Y, l.Z);
                }
                return McpToolResult.Text(nav.Describe(from));
            });

            reg.AddSync("resident_add", "A new resident for a lot's house (a random look; name optional; at most " + LotModel.MaxResidents + "). " +
                "They arrive at the front and walk in.", S.Object(("lot", S.Str("Lot id.")), ("name", S.Str("Their name.")), ("seed", S.Int("Look seed."))), (c, a) =>
            {
                var lot = LotArg(a);
                if (lot.Sea) throw new McpToolException("nobody can live under water (the lot lies on the seabed)");
                if (lot.Model.Residents.Count >= LotModel.MaxResidents) throw new McpToolException($"the house is full ({LotModel.MaxResidents} residents)");
                var look = Roll(lot, new Random(a.OptInt("seed") ?? (int)GD.Randi()));
                if (a.Str("name") is string n && n.Length > 0) look.Name = n;
                Resident added = null;
                long uid = 0;
                Edit(lot, m => { var res = m.AddResident(look.Name, look.ToJson()); uid = res?.Uid ?? 0; return res != null; });
                added = All.FirstOrDefault(r => r.Lot == lot && r.Uid == uid);
                return McpToolResult.Json(added != null ? Info(added) : new JsonObject { ["uid"] = uid });
            }, mutates: true);

            reg.AddSync("resident_edit", "Changes a resident (uid from resident_list): a new name, and / or their look as build mode's Customize does " +
                "(set: any appearance fields, as player_appearance takes them, e.g. {\"hair\": \"braid\", \"hat\": \"straw\"}; random=true rolls a " +
                "whole new look, seed optional). One build step. ui=true opens the character creator on them instead (the lot must be open in " +
                "build mode). Returns the resident with their look.",
                S.Object(("lot", S.Str("Lot id.")), ("uid", S.Int("Their uid.")), ("name", S.Str("A new name.")), ("set", S.Any("Appearance fields to change (object).")),
                    ("random", S.Bool("Roll a whole new look.")), ("seed", S.Int("Seed for random.")), ("ui", S.Bool("Open the character creator on them."))), (c, a) =>
            {
                var lot = LotArg(a);
                long uid = a.ReqInt("uid");
                var m = lot.Model.ResidentById(uid) ?? throw new McpToolException($"nobody with uid {uid} lives on {lot.Site.Id} (resident_list)");
                if (a.Bool("ui", false))
                {
                    var b = Lots.Build;
                    if (world.Mode != GameMode.Build || b.Lot != lot) throw new McpToolException($"open {lot.Site.Id} in build mode first (build_enter)");
                    b.Dress(uid);
                    return McpToolResult.Json(new JsonObject { ["dressing"] = m.Name, ["look"] = LookOf(lot.Site.Id, m).ToJson() });
                }
                var look = LookOf(lot.Site.Id, m);
                string name = a.Str("name") is string n && n.Trim().Length > 0 ? n.Trim() : m.Name;
                if (name.Length > 20) name = name[..20].TrimEnd();
                if (a.Bool("random", false)) look = look.Another(new Random(a.OptInt("seed") ?? (int)GD.Randi()));
                if (a.Obj("set") is JsonObject set) look = look.With(set);
                look.Name = name;
                var json = look.ToJson();
                Edit(lot, mm => mm.SetResidentLook(uid, json) | mm.RenameResident(uid, name));
                var r = All.FirstOrDefault(x => x.Lot == lot && x.Uid == uid);
                var o = r != null ? Info(r) : new JsonObject { ["uid"] = uid, ["name"] = name };
                o["look"] = LookOf(lot.Site.Id, lot.Model.ResidentById(uid)).ToJson();
                return McpToolResult.Json(o);
            }, mutates: true);

            reg.AddSync("resident_remove", "A resident moves out of a lot (uid from resident_list).", S.Object(("lot", S.Str("Lot id.")), ("uid", S.Int("Their uid."))), (c, a) =>
            {
                var lot = LotArg(a);
                long uid = a.ReqInt("uid");
                Edit(lot, m => m.RemoveResident(uid));
                return McpToolResult.Json(new JsonObject { ["removed"] = uid });
            }, mutates: true);
        }
    }
}
