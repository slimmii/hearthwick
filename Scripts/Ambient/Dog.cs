// A dog: the animal itself (what it does is decided in DogsFeature.cs). Its shapes are AnimalMeshes.Dog (sketched in
// tools/blender_sketch/animals.py), put together here and animated procedurally: it ambles, trots and bounds along,
// sits, lies down, sniffs the ground, looks at who is near, wags its tail, paddles through water and leaps over what
// stands in its way. It is a small physics body (as the horses are), so it walks over bridges and docks and round the
// trees and the carts; nothing bumps into it, so it is never in anyone's way. It never sets foot in a room
// (DogsFeature.NoDogs). In a game that follows another one (SharedWorld.Follower) it is a copy that goes where that
// game says.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Ambient
{
    public enum DogPose : byte { Stand, Sit, Lie, Sniff }

    public sealed partial class Dog : CharacterBody3D, IInteractable
    {
        public const float WalkSpeed = 1.6f, TrotSpeed = 4.4f, RunSpeed = 9.5f, SprintSpeed = 15f, SwimSpeed = 3.8f;
        /// <summary>How far in front of a wild dog E tames it, and how near one pets a tame one.</summary>
        public const float TameReach = 2.8f, PetReach = 1.6f;
        const float BodyY = 0.35f, SitPitch = 0.6f, Gravity = 18f, FloatDepth = 0.4f, TurnRate = 7f, LeapSpeed = 4.5f;
        const uint Solid = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;
        static readonly float[] LeapHeights = { 0.7f, 1.05f, 1.5f };
        static readonly Vector3 HeadAt = new(0, 0.07f, -0.21f), TailAt = new(0, 0.1f, 0.26f);
        static readonly Vector3[] Hips = { new(-0.1f, -0.05f, -0.19f), new(0.1f, -0.05f, -0.19f), new(-0.1f, -0.05f, 0.19f), new(0.1f, -0.05f, 0.19f) };

        public static readonly string[] Names =
        {
            "Biscuit", "Bramble", "Pepper", "Scruff", "Mossy", "Acorn", "Barley", "Bandit", "Fennel", "Rusty", "Pickle", "Nettle", "Patch", "Sorrel",
            "Truffle", "Badger", "Cricket", "Dusty", "Fig", "Rowan", "Oats", "Pebble", "Quill", "Tansy", "Bracken", "Conker", "Dumpling", "Gravy",
            "Shadow", "Socks", "Wren", "Tumble", "Burdock", "Crumpet", "Mudge", "Flint", "Bilberry", "Scamp", "Toffee", "Otter",
            "Clover", "Hazel", "Marrow", "Nutmeg", "Pippin", "Rascal", "Sprout", "Thistle", "Waffle", "Bumble", "Chestnut", "Dandy", "Ember", "Fidget",
            "Gorse", "Hopper", "Juniper", "Kipper", "Larkin", "Muffin", "Nibbles", "Parsnip", "Ragwort", "Smudge", "Tatters", "Whisker", "Bodger", "Cobble",
        };
        public static readonly string[] SnowNames = { "Frost", "Flurry", "Snowdrop", "Icicle", "Blizzard", "Rime", "Sleet", "Tundra", "Aurora", "Pine" };

        // ---- who it is: the same in every game (all of it comes from the world's seed)

        /// <summary>Its place in DogsFeature.Dogs (the copies in other games are found by it).</summary>
        public int Index;
        public int Look;
        public bool Pup;
        public string DogName = "Dog";
        public float Size = 1f;
        public string Kind => Pup ? Loc.N("puppy") : Loc.N("dog");

        /// <summary>Wild: the pack it runs with (its leader; null: it leads), where the pack roams now and where it started.</summary>
        public Dog Leader;
        public Vector3 Home, Origin;
        public float Range = 20f;

        /// <summary>Tamed: whose it is (by name: it stays theirs when they leave the game), and that player while they are
        /// here.</summary>
        public string OwnerName { get; private set; }
        public IAvatar Person { get; private set; }
        public bool Tamed => OwnerName != null;

        // ---- what it is doing: set by the feature (the game that thinks for it), heard by the copies

        public float Yaw;
        public DogPose Pose;
        /// <summary>Where it walks to, how fast at most, how near is there, and how fast that spot itself moves (a spot
        /// behind someone walking: it keeps pace instead of slowing down to arrive).</summary>
        public Vector3? Goal;
        public float Pace = WalkSpeed, Arrive = 0.35f, GoalSpeed;
        /// <summary>Corners of a way round something, walked before the goal.</summary>
        public readonly List<Vector3> Way = new();
        /// <summary>Standing: which way it turns, and what its head looks at.</summary>
        public float? Face;
        public Vector3? Watch;
        /// <summary>Wagging hard.</summary>
        public bool Happy;
        /// <summary>Leaps over fences and low things in its way (on its way to its person).</summary>
        public bool MayLeap;
        /// <summary>Waiting outside for its person, who is indoors.</summary>
        public bool Waiting;
        /// <summary>The game that thinks for it steps it (near a player, or with its person).</summary>
        public bool Awake;
        /// <summary>Chewing a treat it was given (DogsFeature.Treats.cs).</summary>
        public bool Munching;
        /// <summary>Told to stay (DogsFeature.Commands.cs): it keeps its place until its person calls it along again.</summary>
        public bool Staying;

        public bool Swimming { get; private set; }
        public bool Airborne { get; private set; }
        public float Speed => speed;
        /// <summary>How long it has wanted to go somewhere and got nowhere.</summary>
        public float StuckT { get; private set; }

        /// <summary>Steps aside (m/s): off its person's feet, away from the next dog.</summary>
        public Vector3 Push;

        // (the feature's notes on this dog)
        internal int wild, slot;
        internal float wildT, greetCool, roamT, wayCool, joinCool, lostT, farT, petT, restT, gladT, treatT;
        internal bool noWay, met;
        internal Vector3 wayTo;
        /// <summary>Its place in the arc round its person while they stand still with more dogs (null: at their heels).</summary>
        internal Vector3? arc;
        /// <summary>Let go by its person (DogsFeature.Commands.cs): a wild dog again, but it keeps the name it was given and
        /// roams where it was let go, and is saved so.</summary>
        internal bool freed;
        internal IAvatar petBy, treatBy;
        /// <summary>As it was born: a new game puts it back.</summary>
        internal (int Look, bool Pup, string Name, float Size, Vector3 At, float Yaw, Dog Leader) born;

        Node3D rig, body, head, tail;
        readonly Node3D[] legs = new Node3D[4];
        MeshInstance3D collar;
        Label3D tag;
        float speed, leapT, phase, time, wagPhase, sitK, lieK, sniffK, swimK, airK, wagK, lookYaw, tiltK, lastY, climb, munchK, snapT;
        static readonly Dictionary<int, (Mesh Body, Mesh Head, Mesh Leg, Mesh Tail, Mesh Collar)> looks = new();
        readonly List<MeshInstance3D> casters = new();
        bool shadows = true;

        public Vector3 Forward => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

        public void Setup(int index, int look, bool pup, string name, float size)
        {
            Index = index;
            Name = $"Dog_{index}";
            CollisionLayer = 0;
            CollisionMask = Solid;
            FloorMaxAngle = Mathf.DegToRad(50f);
            FloorSnapLength = 0.3f;
            SetLook(look, pup, name, size);
        }

        /// <summary>Its coat, size and name (a save may know it as another dog than this world gave it).</summary>
        public void SetLook(int look, bool pup, string name, float size)
        {
            if (rig != null && look == Look && pup == Pup && Mathf.IsEqualApprox(size, Size)) { DogName = name; if (tag != null) tag.Text = name; return; }
            Look = look; Pup = pup; DogName = name; Size = size;
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            casters.Clear();
            float r = 0.24f * size;
            AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = r }, Position = new Vector3(0, r, 0) });
            if (!looks.TryGetValue(look, out var m)) looks[look] = m = AnimalMeshes.Dog(look);
            rig = new Node3D { Name = "Rig", Scale = Vector3.One * size };
            AddChild(rig);
            body = new Node3D { Name = "Body", Position = new Vector3(0, BodyY, 0) };
            rig.AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh", true));
            // the head node is the base of the neck, inside the chest: the neck swings from there
            head = new Node3D { Name = "Head", Position = HeadAt };
            body.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh", true));
            collar = Part(m.Collar, "Collar", false);
            collar.Visible = Tamed;
            head.AddChild(collar);
            tail = new Node3D { Name = "Tail", Position = TailAt };
            body.AddChild(tail);
            tail.AddChild(Part(m.Tail, "TailMesh", false));
            for (int i = 0; i < 4; i++)
            {
                legs[i] = new Node3D { Name = "Leg" + i, Position = Hips[i] };
                body.AddChild(legs[i]);
                legs[i].AddChild(Part(m.Leg, "LegMesh", false));   // short: the body's shadow covers them
            }
            tag = new Label3D
            {
                Text = name, Position = new Vector3(0, 0.95f * size + 0.12f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f,
                FontSize = 28, OutlineSize = 8, Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 8f,
                Visible = Tamed,
            };
            AddChild(tag);
            shadows = true;
        }

        MeshInstance3D Part(Mesh m, string name, bool shadow)
        {
            var mi = new MeshInstance3D { Mesh = m, Name = name, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            if (shadow) casters.Add(mi);
            return mi;
        }

        /// <summary>Casts shadows only near the player (as the farm animals).</summary>
        public void SetShadows(bool on)
        {
            if (on == shadows) return;
            shadows = on;
            foreach (var m in casters) m.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }

        /// <summary>Whose dog it is now (name null: nobody's, a wild dog again). A tame dog wears a collar and shows its name.</summary>
        public void SetOwner(string name, IAvatar who)
        {
            OwnerName = name;
            Person = name == null ? null : who;
            if (collar != null) collar.Visible = Tamed;
            if (tag != null) tag.Visible = Tamed;
            if (!Tamed) { Waiting = false; Staying = false; arc = null; }
        }

        /// <summary>Puts it somewhere, standing still.</summary>
        public void Place(Vector3 p, float yaw)
        {
            GlobalPosition = p;
            Yaw = yaw;
            Velocity = Vector3.Zero;
            speed = 0f; leapT = 0f; StuckT = 0f;
            Goal = null; Way.Clear(); Push = Vector3.Zero;
            Swimming = false; Airborne = false;
            lastY = p.Y; climb = 0f;
            net.Has = false;
            if (rig != null) rig.Rotation = new Vector3(0, Yaw, 0);
        }

        /// <summary>Stops where it is (nobody near: it waits, unstepped, until someone comes).</summary>
        public void Halt()
        {
            Velocity = Vector3.Zero;
            speed = 0f; leapT = 0f; StuckT = 0f;
            Goal = null; Way.Clear(); Push = Vector3.Zero;
            Watch = null; Face = null; Happy = false; Munching = false;
            Airborne = false;
            Awake = false;
        }

        // ---- E: tame a wild one, pet a tame one

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * (0.4f * Size);
        public float InteractRadius => Tamed ? PetReach : TameReach;

        public string InteractPrompt
        {
            get
            {
                if (!Tamed) return Pup ? Loc.T("Tame the puppy") : Loc.T("Tame the dog");
                var me = GameWorld.Current?.Player;
                return Person != null && ReferenceEquals(Person, me) ? Loc.F("Pet {0}", DogName) : Loc.F("Pet {0} ({1}'s {2})", DogName, OwnerName, Loc.T(Kind));
            }
        }

        public string InteractTitle => !Tamed ? Pup ? Loc.T("Wild puppy") : Loc.T("Wild dog")
            : Person != null && ReferenceEquals(Person, GameWorld.Current?.Player) ? DogName : Loc.F("{0} ({1}'s {2})", DogName, OwnerName, Loc.T(Kind));
        public string InteractVerb => Tamed ? Loc.T("Pet") : Loc.T("Tame");

        public bool CanInteract(PlayerCharacter p)
        {
            if (!Visible || Hopper != null) return false;
            if (!Tamed) return true;
            // a dog at one's heels is always in reach: it is only petted when one turns to it
            var to = GlobalPosition - p.GlobalPosition; to.Y = 0;
            return to.LengthSquared() < 0.04f || p.FacingDir.Dot(to.Normalized()) > 0.45f;
        }

        public void Interact(PlayerCharacter p) => GameWorld.Current?.Feature<DogsFeature>()?.Use(this);

        // ---- a treat (DogsFeature.Treats.cs)

        public const float SnapTime = 0.3f;

        /// <summary>Where its mouth is, under the tip of its muzzle (where a treat goes in).</summary>
        public Vector3 Mouth => head != null ? head.GlobalTransform * new Vector3(0, 0.13f, -0.44f) : GlobalPosition + Vector3.Up * (0.45f * Size);

        /// <summary>The head darts at a treat (in every game: its own animation).</summary>
        public void Snap() => snapT = SnapTime;

        // ---- a copy of a dog in someone else's world: it goes where their game says

        NetFollow net;
        DogPose netPose;
        byte netFlags;
        public const byte FlagSwim = 1, FlagAir = 2, FlagHappy = 4, FlagTamed = 8, FlagWaiting = 16, FlagMunch = 32, FlagStay = 64;

        public byte NetFlags => (byte)((Swimming ? FlagSwim : 0) | (Airborne ? FlagAir : 0) | (Happy ? FlagHappy : 0) | (Tamed ? FlagTamed : 0) | (Waiting ? FlagWaiting : 0) | (Munching ? FlagMunch : 0) | (Staying ? FlagStay : 0));

        public void NetTo(Vector3 pos, float yaw, float spd, DogPose pose, byte flags)
        {
            net.Set(pos, yaw, spd);
            netPose = pose;
            netFlags = flags;
            // (a jump, or one that was out of sight: there now)
            if (GlobalPosition.DistanceTo(pos) > 6f) { GlobalPosition = pos; Yaw = yaw; lastY = pos.Y; }
        }

        /// <summary>The copy's step: toward the last update.</summary>
        public void FollowNet(float dt)
        {
            if (!net.Has) return;
            var (pos, yaw) = net.Step(GlobalPosition, Yaw, dt, 6f);
            GlobalPosition = pos;
            Yaw = yaw;
            speed = net.Speed;
            Pose = netPose;
            Swimming = (netFlags & FlagSwim) != 0;
            Airborne = (netFlags & FlagAir) != 0;
            Happy = (netFlags & FlagHappy) != 0;
            Waiting = (netFlags & FlagWaiting) != 0;
            Munching = (netFlags & FlagMunch) != 0;
            Staying = (netFlags & FlagStay) != 0;
            Velocity = Vector3.Zero;
        }

        // ---- moving (the game that thinks for it: a physics step)

        public void Step(float dt, DogsFeature f)
        {
            var w = GameWorld.Current;
            if (w == null) return;
            var pos = GlobalPosition;
            bool leaping = leapT > 0f;
            float want = 0f;
            // where to: the next corner of a way round, else the goal
            while (Way.Count > 0 && Flat(Way[0] - pos) < 0.45f) Way.RemoveAt(0);
            Vector3? to = Way.Count > 0 ? Way[0] : Goal;
            if (to is Vector3 g && !leaping)
            {
                var d = new Vector2(g.X - pos.X, g.Z - pos.Z);
                float dl = d.Length();
                // (a spot that moves, behind someone walking: it keeps their pace a step behind it instead of arriving)
                bool corner = Way.Count > 0, paced = !corner && GoalSpeed > 0.3f;
                if (corner || paced || dl > Arrive)
                {
                    float diff = dl > 0.12f ? Mathf.AngleDifference(Yaw, Mathf.Atan2(-d.X, -d.Y)) : 0f;
                    Yaw += Mathf.Clamp(diff, -TurnRate * dt, TurnRate * dt);
                    float coming = corner ? Pace : paced ? Mathf.Max(0f, GoalSpeed + (dl - 0.4f) * 3f) : Mathf.Max(WalkSpeed, dl * 3.2f);
                    // (it slows down to turn)
                    want = Mathf.Min(Pace, coming) * Mathf.Clamp(1.25f - Mathf.Abs(diff) / 1.4f, 0.12f, 1f);
                    Pose = DogPose.Stand;   // up it gets
                }
            }
            else if (!leaping && Face is float fy) Yaw = Mathf.LerpAngle(Yaw, fy, 1f - Mathf.Exp(-dt * 7f));
            if (Swimming) want = Mathf.Min(want, SwimSpeed);
            if (leaping) want = Mathf.Max(speed, LeapSpeed);
            speed = Mathf.MoveToward(speed, want, (want > speed ? 16f : 24f) * dt);

            var fwd = Forward;
            // never into a room (out of one that was built round it, it may)
            if (speed > 0.01f && f.NoDogs(pos + fwd * (0.4f * Size + speed * dt)) && !f.NoDogs(pos)) speed = 0f;
            // (nor is it nudged into one)
            var push = Push;
            if (push.LengthSquared() > 1e-4f && f.NoDogs(pos + push.Normalized() * (0.4f * Size)) && !f.NoDogs(pos)) push = Vector3.Zero;
            var v = Velocity;
            v.X = fwd.X * speed + push.X; v.Z = fwd.Z * speed + push.Z;

            // water deeper than its legs: it swims (afloat at the surface on a damped spring, as the player is)
            float water = w.HF.WaterAt(pos.X, pos.Z);
            float deep = float.IsNaN(water) ? 0f : water - w.HF.Height(pos.X, pos.Z);
            Swimming = !float.IsNaN(water) && (Swimming ? deep > 0.42f * Size && pos.Y < water - 0.12f * Size : deep > 0.55f * Size && pos.Y < water - 0.3f * Size);
            if (Swimming)
            {
                v.Y += ((water - FloatDepth * Size - pos.Y) * 28f - v.Y * 7f) * dt;
                leapT = 0f;
            }
            else
            {
                if (leapT > 0f)
                {
                    leapT += dt;
                    if (IsOnFloor() && leapT > 0.2f) leapT = 0f;   // down again
                }
                else if (IsOnFloor())
                {
                    v.Y = Mathf.Max(v.Y, -1f);
                    if (MayLeap && want > 1f && StuckT > 0.18f) TryLeap(f, pos, fwd, ref v);
                }
                v.Y -= Gravity * dt;
            }
            FloorSnapLength = Swimming || leapT > 0f ? 0f : 0.3f;
            Velocity = v;
            MoveAndSlide();

            var now = GlobalPosition;
            float ground = w.HF.Height(now.X, now.Z);
            // never under the world
            if (now.Y < ground - 1.2f) { now.Y = ground + 0.1f; GlobalPosition = now; Velocity = Vector3.Zero; }
            float made = Flat(now - pos) / Mathf.Max(dt, 1e-4f);
            StuckT = want > 0.8f && leapT <= 0f && made < Mathf.Max(0.2f, speed * 0.3f) ? StuckT + dt : 0f;
            Airborne = leapT > 0f || (!Swimming && !IsOnFloor() && now.Y > ground + 0.6f);
        }

        /// <summary>Something low stands in the way (a fence, a crate, a wall up to its person's chest): over it goes, if
        /// there is air above it and somewhere that is not a room behind it.</summary>
        bool TryLeap(DogsFeature f, Vector3 pos, Vector3 fwd, ref Vector3 v)
        {
            var space = GetWorld3D().DirectSpaceState;
            bool Open(float h, float len)
            {
                var from = pos + Vector3.Up * h;
                return space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + fwd * len, Solid)).Count == 0;
            }
            if (Open(0.28f * Size, 0.8f)) return false;
            if (f.NoDogs(pos + fwd * 1.7f)) return false;
            foreach (float h in LeapHeights)
            {
                if (!Open(h, 1.5f)) continue;
                v.Y = Mathf.Sqrt(2f * Gravity * (h + 0.12f));
                speed = Mathf.Max(speed, LeapSpeed);
                v.X = fwd.X * speed; v.Z = fwd.Z * speed;
                leapT = 0.001f;
                StuckT = 0f;
                return true;
            }
            return false;
        }

        // ---- the animation (every frame it is in sight, in every game)

        public void Animate(float dt)
        {
            if (rig == null) return;
            time += dt;
            float s = Mathf.Abs(speed);
            bool still = s < 0.15f;
            // how fast it rises or falls (a copy's too)
            float y = GlobalPosition.Y;
            climb = Mathf.Lerp(climb, (y - lastY) / Mathf.Max(dt, 1e-4f), 1f - Mathf.Exp(-dt * 12f));
            lastY = y;

            static float To(float cur, bool on, float rate, float dt) => Mathf.MoveToward(cur, on ? 1f : 0f, dt * rate);
            sitK = To(sitK, Pose == DogPose.Sit && still && !Swimming, 3.5f, dt);
            lieK = To(lieK, Pose == DogPose.Lie && still && !Swimming, 2.4f, dt);
            sniffK = To(sniffK, Pose == DogPose.Sniff && still, 4f, dt);
            swimK = To(swimK, Swimming, 4f, dt);
            airK = To(airK, Airborne, 9f, dt);
            wagK = Mathf.Lerp(wagK, Happy ? 1f : 0f, 1f - Mathf.Exp(-dt * 5f));
            munchK = To(munchK, Munching, 5f, dt);
            snapT = Mathf.Max(0f, snapT - dt);

            // the legs: a trot's diagonal pairs, and from a run on the front pair, then the hind pair (bounding along)
            phase += dt * (1.5f + s * 0.34f) / Mathf.Sqrt(Size);
            float a = phase * Mathf.Tau;
            float run = Mathf.SmoothStep(5.5f, 7.5f, s);
            float amp = still ? 0f : Mathf.Min(0.28f + s * 0.09f, 0.85f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2, left = i % 2 == 0;
                float trot = Mathf.Sin(a + (front == left ? 0f : Mathf.Pi));
                float bound = Mathf.Sin(a + (front ? 0f : 2.2f) + (left ? 0f : 0.35f));
                float x = Mathf.Lerp(trot, bound, run) * amp;
                // sitting, the forelegs stay upright under the lifted chest and the hind legs lie forward; lying down they
                // all stretch out in front; in the water they paddle; in the air they reach out front and back
                x = Mathf.Lerp(x, front ? -SitPitch : 0.78f, sitK);
                x = Mathf.Lerp(x, front ? 1.35f : 1.25f, lieK);
                x = Mathf.Lerp(x, Mathf.Sin(time * 9f + (front == left ? 0f : Mathf.Pi)) * 0.55f, swimK);
                x = Mathf.Lerp(x, front ? 0.75f : -0.7f, airK);
                legs[i].Rotation = new Vector3(x, 0, 0);
            }

            // the body: bobs with the steps, rocks when it bounds, tips up on its haunches to sit, down on its belly to lie
            float bob = still ? Mathf.Sin(time * 2.2f) * 0.004f : Mathf.Abs(Mathf.Sin(a)) * (0.012f + run * 0.035f);
            float by = Mathf.Lerp(Mathf.Lerp(BodyY + bob, 0.25f, sitK), 0.165f + Mathf.Sin(time * 1.6f) * 0.004f, lieK);
            float pitch = still ? 0f : run * Mathf.Sin(a + 0.6f) * 0.13f;
            pitch = Mathf.Lerp(Mathf.Lerp(pitch, SitPitch, sitK), 0f, lieK) + swimK * 0.14f - sniffK * 0.1f;
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(climb * 0.07f, -0.5f, 0.5f), airK);   // nose up going up, down coming down
            body.Position = new Vector3(0, by, 0);
            body.Rotation = new Vector3(pitch, 0, still ? 0f : Mathf.Sin(a) * 0.04f * (1f - run));

            // the head: level when it sits, down to sniff, low when it lies; it looks at who is near, and tilts when happy
            float look = 0f;
            if (Watch is Vector3 la && still)
            {
                var d = la - GlobalPosition;
                if (Flat(d) > 0.2f) look = Mathf.Clamp(Mathf.AngleDifference(Yaw, Mathf.Atan2(-d.X, -d.Z)), -1.1f, 1.1f);
            }
            lookYaw = Mathf.Lerp(lookYaw, look, 1f - Mathf.Exp(-dt * 6f));
            tiltK = Mathf.Lerp(tiltK, Happy && sitK > 0.6f ? 1f : 0f, 1f - Mathf.Exp(-dt * 3f));
            float hx = -sitK * (SitPitch - 0.1f) - sniffK * 0.95f - lieK * 0.3f + swimK * 0.3f
                       + (still ? Mathf.Sin(time * 0.9f) * 0.03f : Mathf.Sin(a * 2f) * 0.035f) + sniffK * Mathf.Sin(time * 7f) * 0.06f;
            // chewing a treat: the nose up a little, the jaw going (the whole head bobs with it)
            hx += munchK * (0.12f + Mathf.Abs(Mathf.Sin(time * 13f)) * 0.09f);
            head.Rotation = new Vector3(hx, lookYaw * (1f - sniffK) * (1f - munchK * 0.7f) + sniffK * Mathf.Sin(time * 2.3f) * 0.25f,
                tiltK * Mathf.Sin(time * 0.8f) * 0.28f * (1f - munchK));
            // snapping up a treat: the head darts forward and back
            float dart = snapT > 0f ? Mathf.Sin((1f - snapT / SnapTime) * Mathf.Pi) : 0f;
            head.Position = HeadAt + new Vector3(0, 0.02f, -0.07f) * dart;

            // the tail: wags a little always, hard when it is happy; streams out behind at a run, lies flat when it rests
            wagPhase += dt * Mathf.Lerp(still ? 3f : 7f, 17f, wagK);
            float wag = Mathf.Sin(wagPhase) * Mathf.Lerp(still ? 0.1f : 0.2f, 0.75f, wagK) * (1f - lieK * 0.5f);
            tail.Rotation = new Vector3(0.05f + Mathf.Clamp(s / RunSpeed, 0f, 1f) * 0.5f + lieK * 0.7f - wagK * 0.2f, wag, wag * 0.7f);
            rig.Rotation = new Vector3(0, Yaw, 0);
        }

        /// <summary>For the galleries: settle into a pose (mid stride when walking) and hold it.</summary>
        internal void Hold(DogPose pose, float walking = 0f, bool happy = false)
        {
            Pose = pose; speed = walking; Happy = happy; phase = 0.18f;
            for (int i = 0; i < 120; i++) Animate(0.05f);
            if (walking > 0f) { phase = 0.18f; Animate(0f); }
        }
    }
}
