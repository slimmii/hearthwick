// A horse (HorseLook decides its coat; how it moves is Horse.Motion.cs, its gaits Ambient/Model/Gait.cs), wandering and grazing around its home when
// nobody rides it, trotting to the player when whistled for, and ridden: W / S speed up and slow down, A / D steer,
// Shift gallops, Space jumps, and it goes on by itself, along a road (Player/AutoRunFeature.cs). Faces -Z at yaw 0 like everything else.
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Ambient;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses.Model;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed class HorseLook
    {
        public string Name = "Clover";
        public int Coat;        // HorseLook.Coats index
        public int Mane;        // HorseLook.Manes index
        public string Pattern = "socks";   // solid | socks | blaze | pinto | dapple; NoblePattern, PrizePattern
        public int Saddle = 0;  // Palette.Fabric index
        public bool Tack = true;

        public static readonly Color[] Coats =
        {
            Palette.Hex("#8a5a3b"), Palette.Hex("#b9733f"), Palette.Hex("#5a3a28"), Palette.Hex("#e8d7b8"), Palette.Hex("#3a3236"),
            Palette.Hex("#a9a6a2"), Palette.Hex("#d9a35a"), Palette.Hex("#f4f0e6"),
        };
        public static readonly Color[] Manes =
        {
            Palette.Hex("#2b211d"), Palette.Hex("#5b3a26"), Palette.Hex("#f4e3b0"), Palette.Hex("#fbf7ee"), Palette.Hex("#8a8d96"), Palette.Hex("#c4473a"),
        };
        public static readonly string[] Patterns = { "solid", "socks", "blaze", "pinto", "dapple" };
        /// <summary>The record keeper's steed (Ambient/AnimalMeshes.Noble.cs): no horse one meets in a meadow looks so.</summary>
        public const string NoblePattern = "noble";
        /// <summary>The prize of whoever rode every race (the same file; HorsesFeature.Prize.cs).</summary>
        public const string PrizePattern = "prize";
        public bool Prize => Pattern == PrizePattern;
        /// <summary>Either: a long mane, gilt hooves, its own tack.</summary>
        public bool Noble => Pattern == NoblePattern || Prize;

        public JsonObject ToJson() => new() { ["name"] = Name, ["coat"] = Coat, ["mane"] = Mane, ["pattern"] = Pattern, ["saddle"] = Saddle, ["tack"] = Tack };
        public static HorseLook FromJson(JsonNode n) => n is not JsonObject o ? new HorseLook() : new HorseLook
        {
            Name = (string)o["name"] ?? "Horse", Coat = (int?)o["coat"] ?? 0, Mane = (int?)o["mane"] ?? 0, Pattern = (string)o["pattern"] ?? "solid",
            Saddle = (int?)o["saddle"] ?? 0, Tack = (bool?)o["tack"] ?? true,
        };

        static readonly string[] Names = { "Clover", "Biscuit", "Thistle", "Maple", "Pepper", "Juniper", "Hazel", "Duke", "Buttercup", "Nutmeg", "Willow", "Sage", "Barley", "Comet" };

        public static HorseLook Random(Random r) => new()
        {
            Name = Names[r.Next(Names.Length)], Coat = r.Next(Coats.Length), Mane = r.Next(Manes.Length),
            Pattern = Patterns[r.Next(Patterns.Length)], Saddle = r.Next(Palette.Fabric.Length), Tack = r.NextDouble() < 0.5,
        };

        public Color CoatC => Prize ? Palette.Hex("#d99a3e") : Noble ? Palette.Hex("#f3eee6") : Coats[((Coat % Coats.Length) + Coats.Length) % Coats.Length];
        public Color ManeC => Prize ? Palette.Hex("#f7ecd0") : Noble ? Palette.Hex("#dfe0e8") : Manes[((Mane % Manes.Length) + Manes.Length) % Manes.Length];
        public Color SaddleC => Prize ? Palette.Hex("#a3263a") : Noble ? Palette.Hex("#2f4fa8") : Palette.Fabric[((Saddle % Palette.Fabric.Length) + Palette.Fabric.Length) % Palette.Fabric.Length];
    }

    public enum HorseState { Idle, Graze, Wander, Follow, Ridden }

    public sealed partial class Horse : CharacterBody3D, IInteractable, IHeading
    {
        public string Id;
        public HorseLook Look { get; private set; } = new();
        public Vector3 Home;
        public float HomeRadius = 25f;
        public float Yaw;
        public HorseState State = HorseState.Idle;
        public bool Owned;

        public const float WalkSpeed = 2.2f, TrotSpeed = 5.2f, CanterSpeed = 9.5f, GallopSpeed = 14f;
        public const float SeatHeight = 1.42f;

        // ---- the noble steed a record is ridden on (Records/)

        /// <summary>The record keeper's, lent for one ride: nobody's own, in no list of horses and no save. Every game moves its own, but for one
        /// that another player rides.</summary>
        public bool Steed;
        /// <summary>Held by the bridle: it stands, or comes to a stand, whatever its rider does.</summary>
        public bool Held;
        /// <summary>Asked before its rider gets off by the key: false: not yet.</summary>
        public Func<bool> MayGetOff;
        /// <summary>How fast this one canters and gallops.</summary>
        public float Canter => Steed ? 12f : Look.Prize ? 11f : CanterSpeed;
        public float Gallop => Steed ? 18f : Look.Prize ? 16f : GallopSpeed;

        /// <summary>A prize (HorsesFeature.Prize.cs): whose it is (their bag's key) and what they were called when they won it; null: an
        /// ordinary horse, that carries anybody.</summary>
        public string PrizeOf, Winner;

        Node3D rig;
        float speed, held = 1f, stateTime, time;
        Vector3 target;
        HorseWay way;
        CollisionShape3D box;
        readonly Random rnd = new();
        public PlayerCharacter Rider { get; private set; }

        /// <summary>Ridden by another player (multiplayer): placed by their game's updates (PuppetTo), no will of its own.</summary>
        public bool Puppet;

        // ---- before a carriage (Carriages/Carriage.cs)

        /// <summary>The carriage behind it: it goes no faster and turns no quicker than that allows, does not jump and does not stroll off; whoever
        /// rides it sits on the box.</summary>
        public Carriages.Carriage Harness;
        /// <summary>Another game moves it.</summary>
        public bool Elsewhere => Puppet || SharedWorld.Follower && Rider == null && !Steed;

        /// <summary>Stands there (the shafts say so); on: how fast it goes meanwhile, null leaves that.</summary>
        public void StandAt(Vector3 p, float yaw, float? on)
        {
            GlobalPosition = p;
            Yaw = yaw;
            if (on is float v) { speed = v; held = 1f; }
            Face();
        }

        /// <summary>The ring on its back a carriage's rein runs through, on that side.</summary>
        public Vector3 ReinRing(int side) => rig.GlobalTransform * V(frame.Now(HorseFrame.Loin, new System.Numerics.Vector3(side * 0.13f, 1.52f, -0.34f)));

        public void PuppetTo(Vector3 pos, float yaw, float spd)
        {
            GlobalPosition = pos;
            Yaw = yaw;
            speed = spd; held = 1f;
            Velocity = Vector3.Zero;
            State = HorseState.Idle;
            stateTime = 0;
            Face();
        }

        // ---- in someone else's world (SharedWorld.Follower): the authority's game moves it, this copy follows

        NetFollow net;
        HorseState netState;

        public void NetTo(Vector3 pos, float yaw, float spd, HorseState st)
        {
            net.Set(pos, yaw, spd);
            netState = st;
        }

        void FollowNet(float dt)
        {
            var (pos, yaw) = net.Step(GlobalPosition, Yaw, dt);
            GlobalPosition = pos;
            Yaw = yaw;
            speed = net.Speed; held = 1f;
            State = netState == HorseState.Ridden ? HorseState.Idle : netState;
            Velocity = Vector3.Zero;
            Face();
        }

        public float Heading => Yaw;
        public float MoveSpeed => Mathf.Abs(Speed);
        /// <summary>How fast it gets on: against a hedge or a wall it stands, however hard it is ridden at it.</summary>
        public float Speed => speed * held;

        public override void _Ready()
        {
            CollisionLayer = Terrain.LayerCreature;
            CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;
            AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.42f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0) });
            // wider than a doorway (BuildingDims.DoorW) so horses stay out of houses
            // (turned with the horse, Face: a box fixed to the world's axes made a horse heading east 1.9 m wide)
            AddChild(box = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.15f, 0.7f, 1.9f) } });
            Face();
            FloorMaxAngle = Mathf.DegToRad(46f);
            FloorSnapLength = 0.5f;
            ProcessPriority = -1;   // (before the rider's rig, which goes along with its back: Horse.Motion.cs)
            DoorOpeners.Add(this);
            BuildRig();
        }

        public void SetLook(HorseLook look)
        {
            Look = look;
            if (IsInsideTree()) BuildRig();
        }

        // ---- interaction

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * 1f;
        public float InteractRadius => 2.6f;
        public string InteractPrompt => Loc.F("Ride {0}", Look.Name);
        public string InteractTitle => Look.Name;
        public string InteractVerb => Loc.T("Ride");
        public bool CanInteract(PlayerCharacter p) => !Steed && Harness == null && Rider == null && p.Riding == null && !Puppet;
        public void Interact(PlayerCharacter p) => GameWorld.Current.Feature<HorsesFeature>()?.Climb(this);

        public void SetRider(PlayerCharacter p)
        {
            Rider = p;
            State = p != null ? HorseState.Ridden : HorseState.Idle;
            stateTime = 0;
            // (what the authority last said about it is old now: it stays where the rider left it until it says more)
            net.Has = false;
        }

        /// <summary>Left here by a rider: it grazes about this spot (a ranch horse keeps to its paddock's size).</summary>
        public void Settle()
        {
            Home = GlobalPosition;
            HomeRadius = Id.StartsWith("ranch") ? HomeRadius : 5f;
        }

        public void CallTo(Vector3 where)
        {
            if (Rider != null) return;
            State = HorseState.Follow;
            target = where;
            stateTime = 0;
            way = new HorseWay(GameWorld.Current, GlobalPosition, where, 3.2f);
        }

        void Face()
        {
            if (rig != null) rig.Rotation = new Vector3(slope, Yaw, 0);
            var turned = new Basis(Vector3.Up, Yaw);
            if (box != null) box.Transform = new Transform3D(turned, turned * new Vector3(0, 1.15f, -0.05f));
        }

        // ---- movement

        public override void _PhysicsProcess(double delta)
        {
            if (Puppet) return;
            float dt = (float)delta;
            if (SharedWorld.Follower && Rider == null && !Steed) { FollowNet(dt); return; }
            if (Harness is { Backing: true }) { Harness.BackHorse(this, dt); return; }
            var from = GlobalPosition; float fromYaw = Yaw;
            stateTime += dt;
            float want = 0f, turn = 0f;
            var w = GameWorld.Current;
            switch (State)
            {
                case HorseState.Ridden:
                {
                    bool ctl = w != null && w.Mode == GameMode.Play && !GameInput.Typing;
                    float fwd = ctl ? Input.GetActionStrength(Names.Of(GameInput.Forward)) - Input.GetActionStrength(Names.Of(GameInput.Back)) : 0f;
                    float steer = ctl ? Input.GetActionStrength(Names.Of(GameInput.Right)) - Input.GetActionStrength(Names.Of(GameInput.Left)) : 0f;
                    if (fwd > 0.1f) want = ctl && Input.IsActionPressed(Names.Of(GameInput.Sprint)) ? Gallop : ctl && Input.IsActionPressed(Names.Of(GameInput.Walk)) ? WalkSpeed : Canter;
                    else if (fwd < -0.1f) want = speed > 0.5f ? 0f : -1.6f;
                    // (fed and watered: Household/)
                    if (want > WalkSpeed && !Steed && Rider is { Fodder: > 0 }) want *= 1f + Household.Model.Uses.FodderGain;
                    float rate = Mathf.Lerp(2.4f, 1.4f, Mathf.Clamp(Mathf.Abs(speed) / Gallop, 0f, 1f));
                    // riding on by itself, also while the rider types (Player/AutoRunFeature.cs)
                    float? rein = null;
                    if (Rider?.Auto is { On: true } auto && w != null && w.Mode == GameMode.Play)
                    {
                        (want, rein) = auto.Ride(this, steer, ctl && Input.IsActionPressed(Names.Of(GameInput.Walk)), dt);
                        fwd = 1f;
                    }
                    turn = rein ?? -steer * rate * (Mathf.Abs(speed) > 0.3f || fwd != 0 ? 1f : 0.7f);
                    if (Held) want = turn = 0f;
                    if (ctl && !Held && Harness == null && GameInput.JustPressed(GameInput.Jump) && IsOnFloor()) Velocity = new Vector3(Velocity.X, 6.8f, Velocity.Z);
                    break;
                }
                case HorseState.Follow:
                {
                    var to = target - GlobalPosition; to.Y = 0;
                    float d = to.Length();
                    way ??= new HorseWay(w, GlobalPosition, target, 3.2f);
                    var next = d < 3.2f || stateTime > 90f ? null : way.Next(GlobalPosition, dt, wanted > 0.5f);
                    if (d < 3.2f || stateTime > 90f || way.State is HorseWay.Phase.Arrived or HorseWay.Phase.Failed) { State = HorseState.Idle; stateTime = 0; way = null; break; }
                    // (no point to head for this moment, planning: turn toward the caller meanwhile)
                    var dir = next is Vector3 n ? n - GlobalPosition : to; dir.Y = 0;
                    turn = SteerToward(dir, dt);
                    if (next == null) break;
                    want = d > 30f ? CanterSpeed : d > 8f ? TrotSpeed : WalkSpeed;
                    // slow down to turn: for a point off to the side, and before a sharp corner
                    float off = Mathf.Abs(Mathf.AngleDifference(Yaw, Mathf.Atan2(-dir.X, -dir.Z)));
                    if (off > 1.2f) want = Math.Min(want, 1f);
                    else if (off > 0.5f) want = Math.Min(want, WalkSpeed);
                    else if (off > 0.25f) want = Math.Min(want, TrotSpeed);
                    if (way.ToNext < Math.Max(3f, speed * 1.2f))
                        want = Math.Min(want, way.Bend > 1.0f ? WalkSpeed : way.Bend > 0.5f ? TrotSpeed : want);
                    if (way.Hop && Harness == null && IsOnFloor()) Velocity = new Vector3(Velocity.X, 6.8f, Velocity.Z);
                    break;
                }
                case HorseState.Wander:
                {
                    var to = target - GlobalPosition; to.Y = 0;
                    if (to.Length() < 1.5f || stateTime > 25f || GetSlideCollisionCount() > 0 && stateTime > 2f) { State = rnd.NextDouble() < 0.6 ? HorseState.Graze : HorseState.Idle; stateTime = 0; break; }
                    want = WalkSpeed;
                    turn = SteerToward(to, dt);
                    break;
                }
                case HorseState.Idle:
                case HorseState.Graze:
                    if (stateTime > 4f + rnd.NextDouble() * 6f)
                    {
                        if (Owned && Home == Vector3.Zero || Harness != null) { State = HorseState.Idle; stateTime = 0; break; }
                        float a = (float)(rnd.NextDouble() * Mathf.Tau), r = (float)Math.Sqrt(rnd.NextDouble()) * HomeRadius;
                        target = Home + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                        State = rnd.NextDouble() < 0.7 ? HorseState.Wander : HorseState.Graze;
                        stateTime = 0;
                    }
                    break;
            }
            if (State != HorseState.Follow) way = null;
            // a carriage behind it: at a trot, or as fast as that goes, and round no corner quicker than it follows
            if (Harness != null)
            {
                want = Mathf.Clamp(want, -1.2f, want > CanterSpeed + 0.1f ? Harness.Kind.Fast : Harness.Kind.Cruise);
                float most = Carriages.Model.Towing.Turn(speed);
                turn = Mathf.Clamp(turn, -most, most);
            }
            // wading: the deeper the water at its hooves, the slower, down to a walk with the water at its chest
            float wading = WaterHere(w);
            if (wading > 0.35f) want = Math.Sign(want) * Math.Min(Math.Abs(want), Mathf.Lerp(CanterSpeed, WalkSpeed, Mathf.Clamp((wading - 0.35f) / 0.8f, 0f, 1f)));
            wanted = want;
            // (up the sled run no hoof holds: it gets nowhere there, and turns)
            if (w != null && Sledding.Model.SledRun.Slips(GlobalPosition.X, GlobalPosition.Z))
            {
                float s = want >= 0f ? 1f : -1f, rise = w.HF.Height(GlobalPosition.X - Mathf.Sin(Yaw) * 2f * s, GlobalPosition.Z - Mathf.Cos(Yaw) * 2f * s) - w.HF.Height(GlobalPosition.X, GlobalPosition.Z);
                if (rise > 0.06f) { want = 0f; speed = Mathf.MoveToward(speed, 0f, 20f * dt); }
            }
            float accel = want > speed ? (State == HorseState.Ridden ? Steed ? 10f : 8f : 3f) : Held ? 13f : 8f;
            speed = Mathf.MoveToward(speed, want, accel * dt);
            Yaw += turn * dt;
            var forward = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
            var v = Velocity;
            v.X = forward.X * speed; v.Z = forward.Z * speed;
            if (IsOnFloor()) v.Y = Math.Max(v.Y, -1f);
            v.Y -= 18f * dt;
            // horses keep out of deep water (the lake, the sea): a river they ford (Model/Wading.cs)
            if (w != null)
            {
                var ahead = GlobalPosition + forward * 2.5f * Math.Sign(speed == 0 ? 1 : speed);
                float wa = w.Terrain.WaterAt(ahead.X, ahead.Z);
                // (nor do they go in at the dwarves' gate)
                if (Caves.Caverns.InHalls(ahead.X, ahead.Y + 0.5f, ahead.Z, 0f)) { v.X = 0; v.Z = 0; speed = 0; }
                if (!float.IsNaN(wa) && wa - w.Terrain.HeightAt(ahead) > Wading.Limit(ahead.X, ahead.Z) + Wading.Spare && !DeckAt(ahead, wa)) { v.X = 0; v.Z = 0; speed = 0; }
            }
            Velocity = v;
            MoveAndSlide();
            // (up against something it does not gallop on the spot; it keeps enough of a run to jump over it)
            float on = IsOnWall() && IsOnFloor() && Mathf.Abs(speed) > 0.3f ? Mathf.Clamp(Velocity.Dot(forward) / speed, 0f, 1f) : 1f;
            held = Mathf.MoveToward(held, on, 8f * dt);
            if (held < 0.5f) speed = Mathf.MoveToward(speed, Mathf.Clamp(speed, -TrotSpeed, TrotSpeed), 30f * dt);
            if (w != null)
            {
                float g = w.Terrain.HeightAt(GlobalPosition);
                if (GlobalPosition.Y < g - 2f) GlobalPosition = new Vector3(GlobalPosition.X, g + 0.3f, GlobalPosition.Z);
                // (the world's edge: no horse leaves it either)
                const float m = WorldLayout.EdgeMargin;
                var q = GlobalPosition;
                float ex = Math.Clamp(q.X, -WorldLayout.HalfSize + m, WorldLayout.HalfSize - m), ez = Math.Clamp(q.Z, WorldLayout.MinZ + m, WorldLayout.MaxZ - m);
                if (ex != q.X || ez != q.Z) { GlobalPosition = new Vector3(ex, q.Y, ez); speed = 0f; }
            }
            if (Harness != null && Rider != null) Harness.Pull(this, from, fromYaw, dt);
            Face();
            // the rider sits in the saddle (or on the box of the carriage behind it: CarriagesFeature.cs)
            if (Rider != null && Harness == null)
            {
                var seat = GlobalPosition + Vector3.Up * (SeatHeight - Rider.Rig.SeatHeight) + forward * 0.08f;
                Rider.GlobalPosition = seat;
                Rider.Facing = Yaw;
                Rider.Rig.Rotation = new Vector3(0, Yaw, 0);
                Rider.Rig.RideBounce = Mathf.Clamp(MoveSpeed / Gallop, 0f, 1f);
            }
        }

        float wanted;

        /// <summary>How deep the water is at its hooves (0 out of the water, or on a bridge over it).</summary>
        float WaterHere(GameWorld w)
        {
            if (w == null) return 0f;
            var p = GlobalPosition;
            float water = w.Terrain.WaterAt(p.X, p.Z);
            return float.IsNaN(water) ? 0f : Math.Max(0f, water - p.Y);
        }

        /// <summary>Something to stand on over the water there (a bridge, a jetty)?</summary>
        bool DeckAt(Vector3 at, float water)
        {
            var from = new Vector3(at.X, Math.Max(GlobalPosition.Y, water) + 1.5f, at.Z);
            return Rays.Hit(GetWorld3D().DirectSpaceState, from, new Vector3(at.X, water - 0.3f, at.Z), HorseWay.Solid, out _);
        }

        float SteerToward(Vector3 to, float dt)
        {
            float want = Mathf.Atan2(-to.X, -to.Z);
            float diff = Mathf.Wrap(want - Yaw, -Mathf.Pi, Mathf.Pi);
            return Mathf.Clamp(diff * 2.5f, -2.2f, 2.2f);
        }

        float ringIn;
        bool ringFore;

        /// <summary>In the water: rings round its legs, by turns the forelegs' and the hind legs', a slow pulse while it
        /// stands, and spray where it trots through the shallows (Player/WaterFx draws them). From where it is and how fast
        /// it goes, so every game shows them for every horse near its camera, ridden by anyone.</summary>
        void Splash(float dt, float s)
        {
            ringIn -= dt;
            if (ringIn > 0f) return;
            ringIn = 0.5f;
            var w = GameWorld.Current;
            var cam = GetViewport()?.GetCamera3D();
            if (w == null || cam == null || cam.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 70f * 70f) return;
            var p = GlobalPosition;
            float water = w.Terrain.WaterAt(p.X, p.Z);
            float deep = float.IsNaN(water) ? 0f : water - p.Y;
            if (deep < 0.08f || deep > 2.5f) return;
            var fx = w.Feature<WaterFx>();
            if (fx == null) return;
            var fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
            var at = new Vector3(p.X, water, p.Z);
            // (deeper in, the barrel breaks the water: bigger rings)
            float big = Mathf.Clamp(deep, 0f, 1.4f) * 0.4f;
            if (s < 0.4f) { fx.Ripple(at, 0.4f, 1.3f + big, 1.9f, 0.35f); ringIn = 1.5f; return; }
            ringFore = !ringFore;
            var legs = at + fwd * (ringFore ? 0.62f : -0.55f);
            fx.Ripple(legs, 0.25f, 0.9f + big + 0.08f * s, 1.1f, 0.5f);
            ringIn = Mathf.Lerp(0.42f, 0.16f, Mathf.Clamp(s / 7f, 0f, 1f));
            if (s > 2.5f && deep < 1f) fx.Flick(legs + fwd.Cross(Vector3.Up) * (rnd.NextDouble() < 0.5 ? 0.25f : -0.25f), 2 + (s > 6f ? 2 : 0), 0.5f + s * 0.05f);
        }

        public JsonObject ToJson()
        {
            var o = Plain();
            if (PrizeOf != null) { o["prize"] = PrizeOf; o["winner"] = Winner; }
            return o;
        }

        JsonObject Plain() => new()
        {
            ["id"] = Id, ["look"] = Look.ToJson(), ["pos"] = new JsonArray(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z), ["yaw"] = Yaw,
            ["home"] = new JsonArray(Home.X, Home.Y, Home.Z), ["radius"] = HomeRadius, ["owned"] = Owned,
        };
    }
}
