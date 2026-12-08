// Dogs: packs of wild dogs roam the whole world (one to three together, huskies in the snowy north, a puppy now and
// then; where they are and what they look like comes from the world's seed, so every game has the same dogs). They are
// friendly: a wild dog trots up to whoever comes near, sits down and wags. E tames it. A tame dog wears a collar, shows
// its name and follows its person everywhere, along the path they walk: it runs to keep up, swims, leaps over fences
// and low things, finds a way round what it cannot cross (DogsFeature.Ways.cs) and turns up behind them again after a
// train ride. It never goes into a building (a room of a house, the windmill): when its person goes indoors it sits
// down outside the door they went in and waits, and it comes along again when they come out, by whichever door. E on a
// tame dog pets it, and X gives it a treat (DogsFeature.Treats.cs). Whose dog it is goes by the player's name, so it is
// still theirs after they left and came back; until then it waits where they left it. Tame dogs are saved.
//
// In a multiplayer game the game that simulates the living world (SharedWorld) thinks for the dogs, for every player:
// another player's E asks it to tame or pet, and their dog follows the path they walk. The other games show copies
// (EntityKind.Dog, Net/EntitySync.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    [GameFeature("dogs", 235)]
    public sealed partial class DogsFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>Dogs are drawn within this many metres of the player, cast shadows nearer still, and are stepped when
        /// any player is this near (a tame dog whose person is in the game: always).</summary>
        const float ShowRange = 120f, ShadowRange = 40f, WakeRange = 110f;
        const int WIdle = 0, WWalk = 1, WGreet = 2;

        GameWorld world;
        Heightfield hf;
        WorldPlan plan;
        LotsFeature lots;
        WorldDecor decor;
        public readonly List<Dog> Dogs = new();
        /// <summary>(What a dog does next is not part of the world: whichever game thinks for it rolls its own dice.)</summary>
        readonly Random rnd = new();
        readonly Dictionary<IAvatar, int> slots = new();
        readonly HashSet<int> explained = new();
        bool wasFollower;
        int packs;

        IAvatar Me => world.Player;
        Campfire.CampfireFeature fires;
        Campfire.CampfireFeature Fires => fires ??= world?.Feature<Campfire.CampfireFeature>();
        float R(float max) => (float)rnd.NextDouble() * max;
        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
        static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(-(to.X - from.X), -(to.Z - from.Z));

        public void Init(GameWorld w)
        {
            world = w;
            hf = w.HF;
            plan = WorldPlan.Get(hf);
            lots = w.Feature<LotsFeature>();
            decor = w.Feature<WorldDecor>();
            Spawn();
            // what other players ask of the game that thinks for the dogs, and what it tells them
            SharedWorld.On("dog_tame", (who, arg) => Tame(DogAt(arg), who));
            SharedWorld.On("dog_fetch", (who, arg) => { if (DogAt(arg) is Dog d && !d.Tamed) { Fetch(d, who); Tame(d, who); } });
            SharedWorld.On("dog_pet", (who, arg) => Pet(DogAt(arg), who));
            SharedWorld.OnEvent("dog_love", arg => Love(DogAt(arg)));
            SharedWorld.OnEvent("toast", t => world.Toast(NetToast.Show(t)));
            InitNames();
            InitTreats();
            InitCommands();
            // a plot's pad came or went under a dog: it stands on the new ground
            Events.On(Events.GroundChanged, o =>
            {
                if (o is not GroundChange ch) return;
                foreach (var d in Dogs)
                {
                    var p = d.GlobalPosition;
                    if (d.Swimming || !ch.Contains(p.X, p.Z)) continue;
                    d.GlobalPosition = new Vector3(p.X, hf.Height(p.X, p.Z) + 0.03f, p.Z);
                }
            });
            GD.Print($"[dogs] {Dogs.Count} dogs in {packs} packs");
        }

        Dog DogAt(string index) => int.TryParse(index, out int i) && i >= 0 && i < Dogs.Count ? Dogs[i] : null;

        // ---- the dogs of this world: from its seed, the same in every game

        void Spawn()
        {
            int seed = WorldGen.Seed;
            var used = new HashSet<string>();
            // a pack in most squares of the map...
            const float Square = 210f;
            float half = WorldLayout.HalfSize - 70f;
            int n = Mathf.CeilToInt(half * 2f / Square);
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    var r = new Random(unchecked(seed * 7919 + ix * 131 + iz * 17389 + 5));
                    if (r.NextDouble() > 0.62) continue;
                    for (int t = 0; t < 14; t++)
                    {
                        var p = new P2(-half + (ix + (float)r.NextDouble()) * Square, -half + (iz + (float)r.NextDouble()) * Square);
                        if (!Wild(p, 1.5f, true)) continue;
                        Pack(p, r, used);
                        break;
                    }
                }
            // ...and one at the edge of every town
            for (int ti = 0; ti < WorldLayout.Towns.Count; ti++)
            {
                var town = WorldLayout.Towns[ti];
                var r = new Random(unchecked(seed * 31 + ti * 977 + 11));
                for (int t = 0; t < 40; t++)
                {
                    float a = (float)r.NextDouble() * Mathf.Tau, dist = 38f + (float)r.NextDouble() * 50f;
                    var p = new P2(town.Center.X + Mathf.Cos(a) * dist, town.Center.Z + Mathf.Sin(a) * dist);
                    if (!Wild(p, 1.5f, true)) continue;
                    Pack(p, r, used);
                    break;
                }
            }
        }

        void Pack(P2 at, Random r, HashSet<string> used)
        {
            bool snowy = WorldLayout.Snowy(at);
            int count = 1 + (r.NextDouble() < 0.6 ? 1 : 0) + (r.NextDouble() < 0.3 ? 1 : 0);
            int Coat() => snowy && r.NextDouble() < 0.7 ? AnimalMeshes.DogHusky : r.Next(AnimalMeshes.DogLooks);
            int look = Coat();
            float range = 16f + (float)r.NextDouble() * 10f;
            Dog leader = null;
            for (int i = 0; i < count; i++)
            {
                bool pup = i > 0 && r.NextDouble() < 0.3;
                int lk = i == 0 || pup || r.NextDouble() < 0.4 ? look : Coat();
                float size = pup ? 0.6f + (float)r.NextDouble() * 0.06f : 0.86f + (float)r.NextDouble() * 0.26f;
                var p = at;
                for (int t = 0; t < 8 && i > 0; t++)
                {
                    float a = (float)r.NextDouble() * Mathf.Tau, rr = 1.2f + (float)r.NextDouble() * 3f;
                    var q = new P2(at.X + Mathf.Cos(a) * rr, at.Z + Mathf.Sin(a) * rr);
                    if (Wild(q, 0.4f, true)) { p = q; break; }
                }
                var pool = lk == AnimalMeshes.DogHusky ? Dog.SnowNames : Dog.Names;
                int ni = r.Next(pool.Length);
                for (int t = 0; t < pool.Length && used.Contains(pool[ni]); t++) ni = (ni + 1) % pool.Length;
                used.Add(pool[ni]);

                var d = new Dog();
                AddChild(d);
                d.Setup(Dogs.Count, lk, pup, pool[ni], size);
                var pos = new Vector3(p.X, hf.Height(p.X, p.Z), p.Z);
                float yaw = (float)r.NextDouble() * Mathf.Tau;
                d.born = (lk, pup, pool[ni], size, pos, yaw, leader);
                d.Origin = d.Home = new Vector3(at.X, 0, at.Z);
                d.Range = range;
                d.Leader = leader;
                d.Place(pos, yaw);
                d.roamT = 40f + R(100f);
                d.wildT = R(5f);
                leader ??= d;
                Dogs.Add(d);
                world.Interactables.Add(d);
            }
            packs++;
        }

        bool Dry(float x, float z) => float.IsNaN(hf.WaterAt(x, z)) && hf.Height(x, z) > hf.LakeLevel + 0.25f;

        /// <summary>Somewhere a wild dog lives and strolls: dry, fairly level open ground in the valley, not on a lot, a
        /// field, the railway, the horses' paddock or a set piece, and not on something. (spawning: only what the seed gives, so
        /// every game puts the same dogs in the same places.)</summary>
        bool Wild(P2 p, float clear, bool spawning)
        {
            float edge = WorldLayout.HalfSize - 70f;
            if (Mathf.Abs(p.X) > edge || Mathf.Abs(p.Z) > edge) return false;
            // (not up in the mountains, where a dog cannot follow anyone down, and not in the storm at the world's end)
            if (WorldLayout.Into(p.X, p.Z) > -2f || WorldLayout.Storm(p.X, p.Z) > 0.3f) return false;
            if (!Dry(p.X, p.Z) || hf.Slope(p.X, p.Z) > 0.25f) return false;
            if (clear > 0.6f && !(Dry(p.X + clear, p.Z) && Dry(p.X - clear, p.Z) && Dry(p.X, p.Z + clear) && Dry(p.X, p.Z - clear))) return false;
            foreach (var l in WorldLayout.LotsAt(p))
                if (!(spawning && l.Custom) && WorldLayout.LotDist(p, l) < 3f) return false;
            if (WorldPlan.RailBlocks(p, 1f)) return false;
            if (WorldLayout.FieldAt(p, 1f) != null || WorldLayout.SiteAt(p, 1.5f) != null) return false;
            if ((p - WorldLayout.RanchCenter).Length < WorldLayout.RanchRadius + 3f) return false;
            if (plan.OnProp(p.X, p.Z, 0.5f)) return false;
            return spawning || !NoDogs(new Vector3(p.X, hf.Height(p.X, p.Z), p.Z));
        }

        // ---- every physics step: the game that thinks for the dogs

        public override void _PhysicsProcess(double delta)
        {
            if (world == null || !world.Ready || SharedWorld.Follower) return;
            float dt = Mathf.Min((float)delta, 0.05f);
            Walked(dt);
            Spread();
            slots.Clear();
            foreach (var d in Dogs)
            {
                var near = SharedWorld.Nearest(world.Player, d.GlobalPosition, out float nd);
                if (d.Tamed) FindPerson(d);
                if (d.Person == null && nd > WakeRange)
                {
                    if (d.Awake) d.Halt();
                    continue;
                }
                d.Awake = true;
                if (!d.Tamed) ThinkWild(d, dt, near, nd);
                else
                {
                    if (d.Person != null && !d.Staying) { slots.TryGetValue(d.Person, out int s); d.slot = s; slots[d.Person] = s + 1; }
                    ThinkTame(d, dt, near, nd);
                }
                d.Step(dt, this);
            }
        }

        /// <summary>Whose dog it is, as a player in the game: it goes by their name (they may have left and come back, or
        /// the game was loaded).</summary>
        void FindPerson(Dog d)
        {
            var o = d.Person;
            if (o != null && o.Present)
            {
                if (o.DisplayName != d.OwnerName) d.SetOwner(o.DisplayName, o);   // (they changed their name)
                return;
            }
            foreach (var a in SharedWorld.Everyone(world.Player))
            {
                if (!a.Present || a.DisplayName != d.OwnerName) continue;
                d.SetOwner(d.OwnerName, a);
                d.gladT = 6f;
                d.restT = 0f;
                return;
            }
            if (o != null) d.SetOwner(d.OwnerName, null);
        }

        // ---- a wild dog: strolls about with its pack, and comes to say hello

        void ThinkWild(Dog d, float dt, IAvatar near, float nd)
        {
            var pos = d.GlobalPosition;
            d.MayLeap = false;
            d.Waiting = false;
            d.Push = Vector3.Zero;
            d.greetCool -= dt;
            d.wildT -= dt;
            if (d.Leader == null)
            {
                // the pack moves on now and then
                d.roamT -= dt;
                if (d.roamT <= 0f) { d.roamT = 120f + R(180f); MoveOn(d); }
            }
            else d.Home = d.Leader.Home;

            // someone comes near: it trots up, sits down in front of them and wags, for as long as they stay with it (it
            // does not come along when they walk on: that takes taming)
            if (d.wild != WGreet && d.greetCool <= 0f && nd < 9f && !near.Mounted) { d.wild = WGreet; d.wildT = 16f; d.petBy = near; d.met = false; }
            if (d.wild == WGreet)
            {
                var who = d.petBy;
                float gd = who != null && who.Present ? Flat(who.Ground - pos) : float.MaxValue;
                if (gd < 4.5f) d.wildT = Mathf.Max(d.wildT, 5f);
                if (gd > (d.met ? 7f : 14f) || d.wildT <= 0f)
                {
                    d.wild = WIdle; d.wildT = 1f + R(2f); d.greetCool = 12f;
                    d.Goal = null; d.Pose = DogPose.Stand; d.Happy = false; d.petBy = null;
                }
                else
                {
                    d.Happy = true;
                    d.Watch = who.Ground;
                    if (!d.met && gd > (d.Goal != null ? 1.9f : 2.6f))
                    {
                        var from = pos - who.Ground; from.Y = 0f;
                        d.Goal = who.Ground + from.Normalized() * 1.6f;
                        d.Pace = Dog.TrotSpeed; d.Arrive = 0.3f; d.GoalSpeed = 0f;
                    }
                    else
                    {
                        d.met = true;
                        d.Goal = null;
                        d.Face = YawTo(pos, who.Ground);
                        d.Pose = gd < 3.4f ? DogPose.Sit : DogPose.Stand;
                    }
                    return;
                }
            }

            d.Happy = false;
            d.Face = null;
            d.Watch = nd < 12f && d.Pose is DogPose.Stand or DogPose.Sit ? near.Ground : null;
            if (d.wild == WWalk)
            {
                if (d.Goal is Vector3 g && Flat(g - pos) > 0.55f && d.wildT > 0f && d.StuckT < 1f) return;
                // there (or near enough): it stands about, sniffs, sits or lies down for a while (at night it mostly sleeps)
                d.Goal = null;
                d.wild = WIdle;
                bool night = world.Time.Night > 0.6f;
                double r = rnd.NextDouble();
                d.Pose = r < (night ? 0.65 : 0.12) ? DogPose.Lie : r < (night ? 0.8 : 0.36) ? DogPose.Sit : r < (night ? 0.9 : 0.68) ? DogPose.Sniff : DogPose.Stand;
                d.wildT = d.Pose == DogPose.Lie ? 15f + R(night ? 80f : 25f) : d.Pose == DogPose.Sniff ? 2f + R(3f) : d.Pose == DogPose.Sit ? 5f + R(10f) : 3f + R(6f);
                return;
            }
            if (d.wildT > 0f) return;

            // off to another spot: a short stroll on the pack's ground (by the leader of its pack), or back to it when the
            // pack has moved on (at a trot when that is far)
            var centre = d.Home;
            float range = d.Range;
            if (d.Leader != null) { centre = d.Leader.GlobalPosition; range = 6f; }
            bool astray = Flat(centre - pos) > range;
            for (int t = 0; t < 6; t++)
            {
                float a = R(Mathf.Tau), rr = astray ? range * 0.7f * Mathf.Sqrt(R(1f)) : 3f + R(8f);
                var from = astray ? centre : pos;
                var p = new P2(from.X + Mathf.Cos(a) * rr, from.Z + Mathf.Sin(a) * rr);
                if (!astray && new Vector2(p.X - centre.X, p.Z - centre.Z).Length() > range) continue;
                if (!Wild(p, 0.4f, false)) continue;
                var to = new Vector3(p.X, pos.Y, p.Z);
                float far = Flat(to - pos);
                d.Goal = to;
                d.Pace = far > 16f || rnd.NextDouble() < 0.1 ? Dog.TrotSpeed : Dog.WalkSpeed;
                d.Arrive = 0.4f; d.GoalSpeed = 0f;
                d.Pose = DogPose.Stand;
                d.wild = WWalk;
                d.wildT = far / d.Pace + 8f;
                return;
            }
            d.wildT = 2f;
        }

        /// <summary>The pack's ground shifts a little way: over the hours it roams the country round where it started.</summary>
        void MoveOn(Dog leader)
        {
            for (int t = 0; t < 10; t++)
            {
                float a = R(Mathf.Tau), rr = 35f + R(45f);
                var p = new P2(leader.Home.X + Mathf.Cos(a) * rr, leader.Home.Z + Mathf.Sin(a) * rr);
                if (Flat(new Vector3(p.X, 0, p.Z) - leader.Origin) > 170f || !Wild(p, 1.5f, false)) continue;
                leader.Home = new Vector3(p.X, 0, p.Z);
                return;
            }
        }

        // ---- a tame dog: at its person's heels, or waiting for them

        void ThinkTame(Dog d, float dt, IAvatar near, float nd)
        {
            var pos = d.GlobalPosition;
            var o = d.Person;
            d.MayLeap = true;
            d.gladT = Mathf.Max(0f, d.gladT - dt);
            d.wayCool -= dt;
            d.joinCool -= dt;

            // given a treat: it comes up to the hand, sits and munches (DogsFeature.Treats.cs)
            if (ThinkTreat(d, dt, pos)) return;

            // being petted: it sits and wags (until they walk off)
            if (d.petT > 0f && d.petBy != null && d.petBy.Present && Flat(d.petBy.Ground - pos) < 3.5f)
            {
                d.petT -= dt;
                d.Goal = null; d.Way.Clear(); d.Push = Vector3.Zero;
                d.Pose = DogPose.Sit;
                d.Happy = true;
                d.Face = YawTo(pos, d.petBy.Ground);
                d.Watch = d.petBy.Ground;
                return;
            }
            d.petT = 0f;

            // told to stay: it keeps its place, sits and after a while lies down, until its person calls it along
            if (d.Staying)
            {
                d.Goal = null; d.Way.Clear(); d.Push = Vector3.Zero;
                d.Waiting = false; d.Face = null; d.arc = null;
                d.lostT = d.farT = 0f; d.noWay = false;
                d.restT += dt;
                d.Pose = d.Swimming ? DogPose.Stand : d.restT > 40f ? DogPose.Lie : DogPose.Sit;
                // (it perks up and wags when its person comes by)
                bool by = o != null && Flat(o.Ground - pos) < 6f;
                d.Watch = by ? o.Ground : nd < 10f ? near.Ground : null;
                d.Happy = by && o.Ground.DistanceTo(pos) < 3f;
                return;
            }

            if (o == null)
            {
                // its person is not in the game: it waits where they left it
                d.Goal = null; d.Way.Clear(); d.Push = Vector3.Zero;
                d.Waiting = false; d.Happy = false; d.Face = null;
                d.restT += dt;
                d.Pose = d.restT > 30f ? DogPose.Lie : DogPose.Sit;
                d.Watch = nd < 10f ? near.Ground : null;
                return;
            }

            var tr = Track(o);
            var op = o.Ground;
            float dist = Flat(op - pos);
            d.Push = Aside(d, pos, op);

            // left far behind (a train ride, a teleport, a loaded game), or no way to them at all: it turns up behind them
            d.farT = dist > 40f && tr.Speed < 4f ? d.farT + dt : 0f;
            d.lostT = d.noWay || d.StuckT > 0.3f ? d.lostT + dt : Mathf.Max(0f, d.lostT - dt * 3f);
            if (d.joinCool <= 0f && (dist > 160f || d.farT > 1.2f || (d.lostT > 6f && dist > 9f)))
            {
                d.joinCool = 2f;
                if (Rejoin(d, o, tr)) return;
            }

            if (tr.Inside)
            {
                // its person is indoors: it sits down outside the door they went in, and watches it
                d.Waiting = true;
                d.Happy = false;
                var door = tr.Trail.Count > 0 ? tr.Trail[^1] : op;
                var spot = Back(tr, 0.9f + d.slot * 0.75f) ?? pos;
                float sd = Flat(spot - pos);
                if (sd > (d.Goal != null ? 0.35f : 0.9f)) Go(d, pos, spot, Mathf.Clamp(sd * 1.8f, Dog.WalkSpeed, Dog.RunSpeed), 0f, dt);
                else
                {
                    d.Goal = null; d.Way.Clear();
                    d.restT += dt;
                    d.Face = YawTo(pos, door);
                    d.Watch = door;
                    d.Pose = d.restT > 40f ? DogPose.Lie : DogPose.Sit;
                }
                return;
            }
            if (d.Waiting) { d.Waiting = false; d.gladT = 4f; d.restT = 0f; }   // out they come: off it goes again
            bool moving = tr.Speed > 0.5f;

            // they rest by a campfire (sitting on its log, or standing by it): it comes and sits by the fire too, at its own
            // place round it, facing the flames, glancing up at them now and then; after a while it lies down
            if (!moving && !o.Mounted && Fires?.RestingBy(op) is Campfire.Model.Fire fire)
            {
                var spot = Fires.PetSpot(fire, d.slot);
                var centre = Fires.Centre(fire);
                float sd = Flat(spot - pos);
                d.Push = Vector3.Zero;
                if (sd > (d.Goal != null ? 0.3f : 0.75f)) Go(d, pos, spot, Mathf.Clamp(sd * 1.8f, Dog.WalkSpeed, Dog.TrotSpeed), 0f, dt);
                else
                {
                    if (d.Goal != null) d.restT = 0f;
                    d.Goal = null; d.Way.Clear();
                    d.restT += dt;
                    d.Face = YawTo(pos, centre);
                    // (while their person plays the guitar they look at them more, and are glad of it)
                    bool tune = o.Rig?.Pose == Characters.RigPose.Guitar;
                    d.Watch = (tune ? (int)(d.restT / 4f) % 3 != 1 : (int)(d.restT / 5f) % 3 == 1) ? op : centre;
                    d.Pose = d.restT > 30f ? DogPose.Lie : DogPose.Sit;
                }
                d.Happy = d.gladT > 0f || (d.restT > 0f && d.restT < 4f) || (o.Rig?.Pose == Characters.RigPose.Guitar && d.restT % 9f < 2.5f);
                return;
            }

            // at their heels: the spot a little way back along the path they walked; or, while they stand still with more
            // dogs, its own place in the arc round them (DogsFeature.Commands.cs)
            var heel = Back(tr, (o.Mounted ? 2.8f : 1.4f) + d.slot * 0.8f) ?? op;
            bool inArc = !moving && d.arc != null;
            if (inArc) heel = d.arc.Value;
            float hd = Flat(heel - pos);
            if (moving || hd > (d.Goal != null ? 0.35f : inArc ? 0.45f : 1.1f))
            {
                float pace = dist > 14f ? Dog.SprintSpeed : Mathf.Clamp(tr.Speed * 1.2f + hd * 1.8f, Dog.WalkSpeed, Dog.RunSpeed);
                Go(d, pos, heel, pace, moving ? tr.Speed : 0f, dt);
                d.restT = 0f;
            }
            else
            {
                // they stand still: it sits down by them, and lies down when it takes long
                d.Goal = null; d.Way.Clear();
                d.restT += dt;
                d.Face = dist > 0.5f ? YawTo(pos, op) : null;
                d.Watch = op;
                d.Pose = d.Swimming ? DogPose.Stand : d.restT > 50f ? DogPose.Lie : d.restT > 2.2f ? DogPose.Sit : DogPose.Stand;
            }
            d.Happy = d.gladT > 0f || (!moving && dist < 4f && d.restT < 5f);
        }

        /// <summary>Sends a dog to a spot. When something is in its way it finds a way round; when there is none it sits
        /// down, looks at where it wants to be and tries again in a moment.</summary>
        void Go(Dog d, Vector3 pos, Vector3 spot, float pace, float goalSpeed, float dt)
        {
            if (d.noWay)
            {
                if (d.wayCool > 0f && Flat(spot - d.wayTo) < 3f)
                {
                    d.Goal = null;
                    d.Pose = DogPose.Sit;
                    d.Face = YawTo(pos, spot);
                    d.Watch = spot;
                    return;
                }
                d.noWay = false;
            }
            d.Goal = spot; d.Pace = pace; d.Arrive = 0.3f; d.GoalSpeed = goalSpeed;
            if (d.Way.Count > 0 && Flat(spot - d.wayTo) > 4f) d.Way.Clear();   // (they went elsewhere meanwhile)
            if (d.StuckT > 0.6f && d.wayCool <= 0f)
            {
                d.Way.Clear();
                d.wayTo = spot;
                if (FindWay(d, spot)) d.wayCool = 1f;
                else { d.noWay = true; d.wayCool = 3.5f; }
            }
        }

        /// <summary>A step aside: off its person's feet, and apart from their other dogs.</summary>
        Vector3 Aside(Dog d, Vector3 pos, Vector3 owner)
        {
            var push = Vector3.Zero;
            void Away(Vector3 q, float r)
            {
                var v = pos - q; v.Y = 0f;
                float l = v.Length();
                if (l < r) push += (l > 1e-3f ? v / l : d.Forward) * ((r - l) * 5f);
            }
            Away(owner, 0.6f);
            foreach (var other in Dogs)
                if (other != d && other.Person == d.Person && other.Awake) Away(other.GlobalPosition, 0.5f);
            return push.LimitLength(2f);
        }

        // ---- E

        /// <summary>The local player pressed E on a dog.</summary>
        public void Use(Dog d)
        {
            string i = d.Index.ToString();
            if (!d.Tamed) { if (!SharedWorld.Ask("dog_tame", i)) Tame(d, Me); }
            else if (!SharedWorld.Ask("dog_pet", i)) Pet(d, Me);
        }

        /// <summary>Makes a wild dog this player's (the game that thinks for the dogs does this).</summary>
        public void Tame(Dog d, IAvatar who)
        {
            if (d == null || who == null || SharedWorld.Follower) return;
            if (d.Tamed)
            {
                if (d.OwnerName != who.DisplayName) SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is {1}'s {2}."), d.DogName, d.OwnerName, NetToast.Word(d.Kind)));
                return;
            }
            if (Flat(d.GlobalPosition - who.Ground) > Dog.TameReach + 3f) return;   // (it walked off meanwhile)
            // the rest of its pack goes on without it
            Dog next = d.Leader;
            foreach (var m in Dogs)
            {
                if (m.Leader != d) continue;
                if (next == null) { next = m; m.Leader = null; m.Home = d.Home; m.Origin = d.Origin; m.roamT = 30f + R(60f); }
                else m.Leader = next;
            }
            d.Leader = null;
            d.SetOwner(who.DisplayName, who);
            d.freed = false;
            d.wild = WIdle;
            d.Goal = null; d.Way.Clear();
            d.noWay = false; d.lostT = d.farT = d.restT = 0f;
            d.petT = 2.4f; d.petBy = who; d.gladT = 8f;
            d.Pose = DogPose.Sit;
            Love(d);
            SharedWorld.Tell(null, "dog_love", d.Index.ToString());
            SharedWorld.Tell(who, "toast", NetToast.Pack(explained.Add(who.NetId)
                ? Loc.N("{0} the {1} is yours now. It follows you everywhere, and waits outside when you go indoors.")
                : Loc.N("{0} the {1} is yours now."), d.DogName, NetToast.Word(d.Kind)));
            // (their game asks what it is to be called)
            SharedWorld.Tell(who, "dog_tamed", d.Index.ToString());
        }

        /// <summary>A pat for a tame dog (anyone's): it sits, wags and loves it.</summary>
        public void Pet(Dog d, IAvatar who)
        {
            if (d == null || who == null || SharedWorld.Follower || !d.Tamed) return;
            if (Flat(d.GlobalPosition - who.Ground) > Dog.PetReach + 3f) return;
            d.petT = 2.6f;
            d.petBy = who;
            Love(d);
            SharedWorld.Tell(null, "dog_love", d.Index.ToString());
        }

        /// <summary>Brings a dog right in front of a player (testing).</summary>
        void Fetch(Dog d, IAvatar who)
        {
            var at = who.Ground;
            for (int i = 0; i < 16; i++)
            {
                float a = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 0.4f;
                var p = at + who.FacingDir.Rotated(Vector3.Up, a) * 1.5f;
                if (!Stand(p, out var q)) continue;
                d.Place(q, YawTo(q, at));
                return;
            }
            d.Place(at + who.FacingDir * 1.5f, YawTo(at + who.FacingDir * 1.5f, at));
        }

        // ---- hearts: a dog that was tamed or petted

        sealed class Heart
        {
            public MeshInstance3D Node;
            public Dog On;
            public float T, Side;
        }

        readonly List<Heart> hearts = new();
        static Mesh heartMesh;

        /// <summary>Hearts rise from a dog, three for a pat, a burst for a treat (in every game: the others are told).</summary>
        void Love(Dog d, int n = 3)
        {
            if (d == null || !d.Visible) return;
            float gap = n > 3 ? 0.13f : 0.17f, every = n > 3 ? 0.11f : 0.24f;
            for (int i = 0; i < n; i++)
            {
                var node = new MeshInstance3D { Mesh = HeartMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
                AddChild(node);
                // (a burst comes out of the middle first, then the sides, by turns)
                int o = n > 3 ? (i % 2 == 0 ? i / 2 : -(i + 1) / 2) : i - 1;
                hearts.Add(new Heart { Node = node, On = d, T = -i * every, Side = o * gap });
            }
        }

        void Hearts(float dt)
        {
            if (hearts.Count == 0) return;
            var cam = GetViewport()?.GetCamera3D();
            var basis = cam != null ? cam.GlobalBasis.Orthonormalized() : Basis.Identity;
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                var h = hearts[i];
                h.T += dt;
                float k = h.T / 1.4f;
                if (k >= 1f || !IsInstanceValid(h.On)) { h.Node.QueueFree(); hearts.RemoveAt(i); continue; }
                if (h.T < 0f) continue;
                // it pops up, rises with a little sway and shrinks away (always facing the camera)
                float size = Mathf.Sin(Mathf.Min(k * 5f, 1f) * Mathf.Pi * 0.5f) * (1f - Mathf.SmoothStep(0.65f, 1f, k));
                var at = h.On.GlobalPosition + Vector3.Up * (0.72f * h.On.Size + k * 0.75f) + basis.X * (h.Side + Mathf.Sin(h.T * 5f + h.Side * 9f) * 0.04f);
                h.Node.GlobalTransform = new Transform3D(basis.Scaled(Vector3.One * Mathf.Max(size, 0.01f)), at);
                h.Node.Visible = true;
            }
        }

        /// <summary>A plump little heart, flat towards the camera (+Z).</summary>
        static Mesh HeartMesh()
        {
            if (heartMesh != null) return heartMesh;
            var b = new MeshBuilder();
            var c = Palette.Hex("#f25f84");
            const int n = 30;
            const float s = 0.0068f, th = 0.035f;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.Tau;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts[i] = new Vector2(x, y + 2.5f) * s;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var face = new Vector3(0, 0, side);
                int mid = b.Vert(new Vector3(0, 0, side * th), face, c, default);   // (puffed: the middle stands out)
                int first = -1, prev = -1;
                for (int i = 0; i < n; i++)
                {
                    var rim = new Vector3(pts[i].X, pts[i].Y, 0);
                    int v = b.Vert(rim + face * (th * 0.4f), (rim.Normalized() * 0.7f + face).Normalized(), c, default);
                    if (first < 0) first = v; else b.Tri(mid, prev, v);
                    prev = v;
                }
                b.Tri(mid, prev, first);
            }
            var dark = c.Darkened(0.12f);
            for (int i = 0; i < n; i++)
            {
                var p0 = pts[i]; var p1 = pts[(i + 1) % n];
                var e = p1 - p0;
                // (the outline runs clockwise seen from the front: outwards is to the left of it)
                b.Quad(new Vector3(p0.X, p0.Y, th * 0.4f), new Vector3(p1.X, p1.Y, th * 0.4f), new Vector3(p1.X, p1.Y, -th * 0.4f), new Vector3(p0.X, p0.Y, -th * 0.4f),
                    dark, new Vector3(-e.Y, e.X, 0).Normalized());
            }
            return heartMesh = b.ToMesh();
        }

        // ---- every frame, in every game: what is in sight is drawn and animated

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.1f);
            bool follower = SharedWorld.Follower;
            if (wasFollower && !follower) Adopt();
            wasFollower = follower;
            TickNames(dt);
            var eye = Me.Ground;
            foreach (var d in Dogs)
            {
                var p = d.GlobalPosition;
                float dist = Flat(p - eye);
                bool show = dist < ShowRange;
                if (d.Visible != show) d.Visible = show;
                if (!show) continue;
                if (follower)
                {
                    // another game thinks for it: ours follows
                    d.FollowNet(dt);
                    var near = SharedWorld.Nearest(world.Player, p, out float nd);
                    d.Watch = d.Person != null && d.Person.Present && !d.Waiting ? d.Person.Ground : nd < 12f ? near.Ground : null;
                }
                d.SetShadows(dist < ShadowRange);
                d.Animate(dt);
            }
            Hearts(dt);
            Feeds(dt);
            Commands();
        }

        /// <summary>A copy's update from the game that thinks for the dogs (Net/EntitySync.cs).</summary>
        public void NetDog(Dog d, Vector3 pos, float yaw, float speed, DogPose pose, byte flags, int owner)
        {
            d.NetTo(pos, yaw, speed, pose, flags);
            var who = SharedWorld.ById(world.Player, owner);
            if ((flags & Dog.FlagTamed) == 0) { if (d.Tamed) d.SetOwner(null, null); }
            else if (who != null) { if (d.Person != who || d.OwnerName != who.DisplayName) d.SetOwner(who.DisplayName, who); }
            else if (!d.Tamed) d.SetOwner("someone", null);
            else if (d.Person != null) d.SetOwner(d.OwnerName, null);
        }

        /// <summary>Another game thought for the dogs until now (it left): this one takes over, from where they stand.</summary>
        void Adopt()
        {
            tracks.Clear();
            foreach (var d in Dogs)
            {
                d.Place(d.GlobalPosition, d.Yaw);
                d.Halt();
                d.wild = WIdle; d.wildT = R(3f);
                d.noWay = false; d.lostT = d.farT = d.petT = d.treatT = 0f;
                d.Munching = false;
            }
        }

        // ---- new game / save / load

        void Reset()
        {
            if (card != null && card.IsOpen) card.Finish(null);
            foreach (var h in hearts) h.Node.QueueFree();
            hearts.Clear();
            ResetTreats();
            tracks.Clear();
            foreach (var d in Dogs)
            {
                var b = d.born;
                d.SetOwner(null, null);
                d.SetLook(b.Look, b.Pup, b.Name, b.Size);
                d.Leader = b.Leader;
                d.Home = d.Origin;
                d.Place(b.At, b.Yaw);
                d.Halt();
                d.Pose = DogPose.Stand;
                d.Waiting = false; d.Staying = false; d.arc = null; d.freed = false;
                d.wild = WIdle; d.wildT = R(5f); d.greetCool = 0f; d.roamT = 40f + R(100f);
                d.noWay = false; d.lostT = d.farT = d.petT = d.restT = d.gladT = d.wayCool = d.joinCool = 0f;
                d.petBy = null;
            }
        }

        public void NewGame() => Reset();

        public JsonNode Save()
        {
            var arr = new JsonArray();
            var free = new JsonArray();
            foreach (var d in Dogs)
            {
                var p = d.GlobalPosition;
                if (!d.Tamed)
                {
                    // a dog someone let go: where it roams now and what it was called
                    if (d.freed)
                        free.Add(new JsonObject
                        {
                            ["i"] = d.Index, ["name"] = d.DogName, ["look"] = d.Look, ["pup"] = d.Pup, ["size"] = Math.Round(d.Size, 3),
                            ["pos"] = new JsonArray(Math.Round(p.X, 2), Math.Round(p.Y, 2), Math.Round(p.Z, 2)), ["yaw"] = Math.Round(d.Yaw, 2),
                            ["home"] = new JsonArray(Math.Round(d.Home.X, 2), Math.Round(d.Home.Z, 2)),
                            ["origin"] = new JsonArray(Math.Round(d.Origin.X, 2), Math.Round(d.Origin.Z, 2)),
                        });
                    continue;
                }
                arr.Add(new JsonObject
                {
                    ["i"] = d.Index, ["name"] = d.DogName, ["look"] = d.Look, ["pup"] = d.Pup, ["size"] = Math.Round(d.Size, 3), ["owner"] = d.OwnerName,
                    ["pos"] = new JsonArray(Math.Round(p.X, 2), Math.Round(p.Y, 2), Math.Round(p.Z, 2)), ["yaw"] = Math.Round(d.Yaw, 2),
                    ["stay"] = d.Staying,
                });
            }
            return new JsonObject { ["tamed"] = arr, ["released"] = free };
        }

        public void Load(JsonNode data)
        {
            Reset();
            if (data?["released"] is JsonArray free)
                foreach (var n in free)
                {
                    int i = (int?)n["i"] ?? -1;
                    if (i < 0 || i >= Dogs.Count || n["pos"] is not JsonArray pos || pos.Count != 3) continue;
                    var d = Dogs[i];
                    d.SetLook((int?)n["look"] ?? d.Look, (bool?)n["pup"] ?? d.Pup, (string)n["name"] ?? d.DogName, (float?)n["size"] ?? d.Size);
                    // (a pack of its own: the others it was born with go on without it)
                    foreach (var m in Dogs) if (m.Leader == d) m.Leader = null;
                    d.Leader = null;
                    var p = new Vector3((float)pos[0], (float)pos[1], (float)pos[2]);
                    p.Y = Mathf.Max(p.Y, hf.Height(p.X, p.Z));
                    d.Origin = n["origin"] is JsonArray o && o.Count == 2 ? new Vector3((float)o[0], 0, (float)o[1]) : new Vector3(p.X, 0, p.Z);
                    d.Home = n["home"] is JsonArray h && h.Count == 2 ? new Vector3((float)h[0], 0, (float)h[1]) : d.Origin;
                    d.Place(p, (float?)n["yaw"] ?? 0f);
                    d.freed = true;
                }
            if (data?["tamed"] is not JsonArray arr) return;
            foreach (var n in arr)
            {
                int i = (int?)n["i"] ?? -1;
                if (i < 0 || i >= Dogs.Count || n["pos"] is not JsonArray pos || pos.Count != 3 || (string)n["owner"] is not string owner) continue;
                var d = Dogs[i];
                // (it stays the dog it was, whatever this world would have made of it)
                d.SetLook((int?)n["look"] ?? d.Look, (bool?)n["pup"] ?? d.Pup, (string)n["name"] ?? d.DogName, (float?)n["size"] ?? d.Size);
                foreach (var m in Dogs) if (m.Leader == d) m.Leader = null;
                d.Leader = null;
                d.SetOwner(owner, null);
                var p = new Vector3((float)pos[0], (float)pos[1], (float)pos[2]);
                p.Y = Mathf.Max(p.Y, hf.Height(p.X, p.Z));
                d.Place(p, (float?)n["yaw"] ?? 0f);
                d.Pose = DogPose.Sit;
                d.Staying = (bool?)n["stay"] ?? false;
            }
        }

        // ---- MCP

        public string StateKey => "dogs";
        public JsonNode McpState() => new JsonObject
        {
            ["count"] = Dogs.Count, ["tamed"] = Dogs.Count(d => d.Tamed), ["mine"] = Dogs.Count(d => ReferenceEquals(d.Person, Me)),
        };

        JsonObject Describe(Dog d)
        {
            var p = d.GlobalPosition;
            var o = new JsonObject
            {
                ["index"] = d.Index, ["name"] = d.DogName, ["kind"] = d.Kind, ["look"] = d.Look, ["position"] = McpCtx.V3(p), ["yaw"] = Math.Round(d.Yaw, 2),
                ["pose"] = d.Pose.ToString(), ["speed"] = Math.Round(d.Speed, 2), ["tamed"] = d.Tamed, ["distance"] = Math.Round(Flat(p - Me.Ground), 1),
                ["in_a_room"] = NoDogs(p),
            };
            if (d.Tamed) { o["owner"] = d.OwnerName; o["owner_here"] = d.Person != null; o["waiting_outside"] = d.Waiting; o["staying"] = d.Staying; }
            if (d.arc is Vector3 arcAt) o["arc_spot"] = McpCtx.V3(arcAt);
            else { o["doing"] = d.wild == WGreet ? "greeting" : d.wild == WWalk ? "walking" : "idle"; o["pack"] = (d.Leader ?? d).Index; if (d.freed) o["released"] = true; }
            if (d.Munching) o["munching"] = true;
            if (d.Swimming) o["swimming"] = true;
            if (d.Airborne) o["leaping"] = true;
            if (d.Way.Count > 0) o["way_round"] = d.Way.Count;
            if (d.noWay) o["no_way"] = true;
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("dog_list", "The dogs, nearest first (limit, default 8; tamed=true: only the tame ones): index, name, kind (dog | puppy), look, position, pose " +
                "(Stand, Sit, Lie, Sniff), speed, whether it is tame and whose it is, whether it waits outside for its person (waiting_outside), and for a " +
                "wild one what it does (idle, walking, greeting) and its pack. Also how many dogs there are and whether the player is indoors " +
                "(in a room of a house or in the windmill: where dogs do not go).",
                S.Object(("limit", S.Int("How many to list.", 1, 200)), ("tamed", S.Bool("Only the tame dogs."))), (c, a) =>
                {
                    var p = Me.Ground;
                    bool tamed = a.Bool("tamed", false);
                    var arr = new JsonArray();
                    foreach (var d in Dogs.Where(x => !tamed || x.Tamed).OrderBy(x => Flat(x.GlobalPosition - p)).Take(a.Int("limit", 8))) arr.Add(Describe(d));
                    return McpToolResult.Json(new JsonObject
                    {
                        ["count"] = Dogs.Count, ["packs"] = packs, ["tamed"] = Dogs.Count(d => d.Tamed), ["player_indoors"] = Indoors(world.Player.GlobalPosition),
                        ["nearest"] = arr,
                    });
                });
            r.Add("dog_tame", "Tames a wild dog (as pressing E in front of it): the nearest one, or the one with this index (dog_list). It must be within " +
                "reach, or pass fetch=true to bring it next to the player first (testing). A tame dog follows the player everywhere and waits outside " +
                "the buildings they go into. A player is then asked what to call it; this tool skips that card: pass name to rename it at once (or dog_name later).",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest wild one.")), ("fetch", S.Bool("Bring it next to the player first.")),
                    ("name", S.Str("What to call it (default: the name it has)."))),
                async (c, a) =>
                {
                    var p = Me.Ground;
                    Dog pick = a.OptInt("index") is int i
                        ? (i >= 0 && i < Dogs.Count ? Dogs[i] : throw new McpToolException("no such dog (dog_list)"))
                        : Dogs.Where(x => !x.Tamed).OrderBy(x => Flat(x.GlobalPosition - p)).FirstOrDefault() ?? throw new McpToolException("no wild dogs left");
                    if (pick.Tamed) throw new McpToolException($"{pick.DogName} is {pick.OwnerName}'s {pick.Kind} already");
                    bool fetch = a.Bool("fetch", false);
                    float dist = Flat(pick.GlobalPosition - p);
                    if (!fetch && dist > Dog.TameReach) throw new McpToolException($"the {pick.Kind} is {dist:0.0} m away: walk up to it, or pass fetch=true");
                    QuietTame(pick);
                    if (SharedWorld.Ask(fetch ? "dog_fetch" : "dog_tame", pick.Index.ToString()))
                        await c.WaitUntil(() => pick.Tamed, 5, "the dog to be tamed (another game thinks for the dogs)");
                    else
                    {
                        if (fetch) Fetch(pick, Me);
                        Tame(pick, Me);
                    }
                    await c.Frames(3);
                    CloseCard(pick);
                    if (!pick.Tamed) noOffer.Remove(pick.Index);
                    else if (CleanName(a.Str("name")) is { Length: > 0 } nm && nm != pick.DogName)
                    {
                        if (!SharedWorld.Ask("dog_name", $"{pick.Index}|{nm}")) Rename(pick, Me, nm);
                        else await c.WaitUntil(() => pick.DogName == nm, 5, "the new name (another game thinks for the dogs)");
                    }
                    return McpToolResult.Json(Describe(pick));
                }, mutates: true);
            RegisterNameTools(r);
            RegisterTreatTools(r);
            RegisterCommandTools(r);
            r.Add("dog_pet", "Pets a tame dog (as pressing E facing it): the nearest tame one within reach, or the one with this index.",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest tame one."))), async (c, a) =>
                {
                    var p = Me.Ground;
                    Dog pick = a.OptInt("index") is int i
                        ? (i >= 0 && i < Dogs.Count ? Dogs[i] : throw new McpToolException("no such dog (dog_list)"))
                        : Dogs.Where(x => x.Tamed).OrderBy(x => Flat(x.GlobalPosition - p)).FirstOrDefault() ?? throw new McpToolException("no tame dogs");
                    if (!pick.Tamed) throw new McpToolException($"the {pick.Kind} is wild: tame it first (dog_tame)");
                    float dist = Flat(pick.GlobalPosition - p);
                    if (dist > Dog.PetReach + 1.5f) throw new McpToolException($"{pick.DogName} is {dist:0.0} m away: walk up to it");
                    if (!SharedWorld.Ask("dog_pet", pick.Index.ToString())) Pet(pick, Me);
                    await c.Frames(3);
                    return McpToolResult.Json(Describe(pick));
                }, mutates: true);
        }
    }

    /// <summary>A toast the game that runs the animals sends a player (the "toast" event), in English, translated by the
    /// game that shows it: Pack gives the template and its arguments apart (an argument made with Word is a word to
    /// translate too: "puppy", "the sheep"), Show fills them in in the language there. Plain
    /// text (another feature's toast) is translated as it is.</summary>
    public static class NetToast
    {
        const char Sep = '\u001f', Tr = '\u0002';

        /// <summary>A word in a toast's arguments that is translated where it is shown (marked with Loc.N where written).</summary>
        public static string Word(string english) => Tr + english;

        public static string Pack(string template, params object[] args) =>
            args.Length == 0 ? template : template + Sep + string.Join(Sep, args.Select(a => (a?.ToString() ?? "").Replace(Sep, ' ')));

        public static string Show(string data)
        {
            if (string.IsNullOrEmpty(data)) return data;
            var p = data.Split(Sep);
            if (p.Length == 1) return Loc.T(data);
            string t = Loc.T(p[0]);
            var args = new object[p.Length - 1];
            for (int i = 0; i < args.Length; i++)
            {
                string a = p[i + 1];
                if (a.Length == 0 || a[0] != Tr) { args[i] = a; continue; }
                a = Loc.T(a[1..]);
                // (a word that opens the sentence: "The sheep comes along.")
                if (t.StartsWith("{" + i + "}") && a.Length > 0) a = char.ToUpperInvariant(a[0]) + a[1..];
                args[i] = a;
            }
            return Loc.F(p[0], args);
        }
    }
}
