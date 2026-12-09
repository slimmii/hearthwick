// A horse: a chunky toy horse built from rounded shapes (HorseLook decides its coat), animated procedurally with real
// gaits (walk: four beats, trot: diagonal pairs, gallop: a rolling beat), wandering and grazing around its home when
// nobody rides it, trotting to the player when whistled for, and ridden: W / S speed up and slow down, A / D steer,
// Shift gallops, Space jumps. Faces -Z at yaw 0 like everything else.
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed class HorseLook
    {
        public string Name = "Clover";
        public int Coat;        // HorseLook.Coats index
        public int Mane;        // HorseLook.Manes index
        public string Pattern = "socks";   // solid | socks | blaze | pinto | dapple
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

        public Color CoatC => Coats[((Coat % Coats.Length) + Coats.Length) % Coats.Length];
        public Color ManeC => Manes[((Mane % Manes.Length) + Manes.Length) % Manes.Length];
        public Color SaddleC => Palette.Fabric[((Saddle % Palette.Fabric.Length) + Palette.Fabric.Length) % Palette.Fabric.Length];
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

        Node3D rig, body, neck, head, tail;
        readonly Node3D[] upper = new Node3D[4], lower = new Node3D[4];   // LF, RF, LH, RH
        float speed, phase, stateTime, time;
        Vector3 target;
        HorseWay way;
        CollisionShape3D box;
        readonly Random rnd = new();
        public PlayerCharacter Rider { get; private set; }

        /// <summary>Ridden by another player (multiplayer): placed by their game's updates (PuppetTo), no will of its own.</summary>
        public bool Puppet;

        public void PuppetTo(Vector3 pos, float yaw, float spd)
        {
            GlobalPosition = pos;
            Yaw = yaw;
            speed = spd;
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
            speed = net.Speed;
            State = netState == HorseState.Ridden ? HorseState.Idle : netState;
            Velocity = Vector3.Zero;
            Face();
        }

        public float Heading => Yaw;
        public float MoveSpeed => Mathf.Abs(speed);
        public float Speed => speed;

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
            AddToGroup("door_openers");
            BuildRig();
        }

        public void SetLook(HorseLook look)
        {
            Look = look;
            if (IsInsideTree()) BuildRig();
        }

        void BuildRig()
        {
            rig?.QueueFree();
            rig = new Node3D { Name = "Rig" };
            AddChild(rig);
            facedYaw = float.NaN;
            posed = false;
            var coat = Look.CoatC;
            var light = coat.Lightened(0.25f);
            var dark = coat.Darkened(0.35f);
            var mane = Look.ManeC;
            var white = Palette.White;
            var hoof = dark.Darkened(0.3f);
            var rr = new Random(Look.Name.GetHashCode());
            static Vector3 P(float x, float y, float z) => new(x, y, z);

            // the body: a barrel swept from chest to rump (a deep chest, a slight dip behind the withers, a round croup),
            // paler under the belly
            body = new Node3D { Name = "Body", Position = new Vector3(0, 1.05f, 0) };
            rig.AddChild(body);
            var bb = MeshBuilder.Sculpt();
            bb.Sweep(new[] { P(0, 0.0f, -0.6f), P(0, -0.02f, -0.36f), P(0, -0.035f, -0.08f), P(0, -0.02f, 0.22f), P(0, 0.02f, 0.5f), P(0, 0.0f, 0.68f) },
                new[] { 0.3f, 0.375f, 0.39f, 0.385f, 0.4f, 0.33f }, new[] { 0.34f, 0.4f, 0.385f, 0.375f, 0.4f, 0.33f }, coat, 16, null, 2.3f, true,
                (i, j) => j >= 10 && j <= 14 ? coat.Lightened(0.1f) : coat);
            if (Look.Pattern == "pinto")
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3((float)(rr.NextDouble() - 0.5) * 0.7f, (float)(rr.NextDouble() - 0.3) * 0.4f, (float)(rr.NextDouble() - 0.5) * 1.1f);
                    p.X = Mathf.Sign(p.X == 0 ? 1 : p.X) * 0.345f;
                    bb.Ellipsoid(p, new Vector3(0.06f, 0.18f + (float)rr.NextDouble() * 0.1f, 0.24f), white, 6, 10);
                }
            if (Look.Pattern == "dapple")
                for (int i = 0; i < 18; i++)
                {
                    var p = new Vector3((rr.NextDouble() < 0.5 ? -1 : 1) * 0.375f, (float)(rr.NextDouble() - 0.5) * 0.3f, (float)(rr.NextDouble() - 0.5) * 1.1f);
                    bb.Ellipsoid(p, new Vector3(0.02f, 0.06f, 0.06f), light, 4, 6);
                }
            if (Look.Tack)
            {
                var sc = Look.SaddleC;
                var leather = Palette.WoodDark;
                bb.RoundBox(new Vector3(0, 0.36f, -0.08f), new Vector3(0.8f, 0.07f, 0.74f), 0.035f, sc);                         // blanket
                foreach (float s in new[] { -1f, 1f })
                    bb.RoundBox(new Vector3(s * 0.385f, 0.24f, -0.08f), new Vector3(0.05f, 0.3f, 0.74f), 0.025f, sc, 2);       // its flaps down the sides
                bb.RoundBox(new Vector3(0, 0.44f, -0.08f), new Vector3(0.5f, 0.12f, 0.52f), 0.06f, leather);                    // saddle
                bb.RoundBox(new Vector3(0, 0.51f, -0.31f), new Vector3(0.3f, 0.14f, 0.11f), 0.05f, leather);                    // pommel
                bb.RoundBox(new Vector3(0, 0.51f, 0.16f), new Vector3(0.46f, 0.13f, 0.1f), 0.05f, leather.Lightened(0.06f));    // cantle
                foreach (float s in new[] { -1f, 1f })
                {
                    bb.Beam(new Vector3(s * 0.415f, 0.38f, -0.08f), new Vector3(s * 0.44f, -0.08f, -0.08f), 0.05f, 0.02f, leather);
                    bb.RoundBox(new Vector3(s * 0.45f, -0.14f, -0.08f), new Vector3(0.06f, 0.1f, 0.14f), 0.025f, Palette.Iron);
                }
            }
            body.AddChild(bb.ToInstance("BodyMesh"));

            // the neck: thick at the shoulder, arching up to the poll; the mane a ridge of overlapping locks down its crest
            neck = new Node3D { Name = "Neck", Position = new Vector3(0, 0.2f, -0.62f) };
            body.AddChild(neck);
            var nb = MeshBuilder.Sculpt();
            nb.Sweep(new[] { P(0, -0.12f, 0.12f), P(0, 0.12f, -0.02f), P(0, 0.38f, -0.2f), P(0, 0.6f, -0.34f) },
                new[] { 0.25f, 0.23f, 0.185f, 0.16f }, new[] { 0.33f, 0.28f, 0.215f, 0.18f }, coat, 14, null, 2.2f);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                var a = new Vector3(0, 0.02f + t * 0.66f, 0.2f - t * 0.44f);
                nb.Sweep(new[] { a + P(0, 0.07f, 0.03f), a + P(0.02f * (i % 2 * 2 - 1), 0f, 0.1f), a + P(0.05f * (i % 2 * 2 - 1), -0.13f, 0.11f) },
                    new[] { 0.06f, 0.085f, 0.03f }, new[] { 0.07f, 0.09f, 0.03f }, i % 2 == 0 ? mane : mane.Lightened(0.06f), 8);
            }
            neck.AddChild(nb.ToInstance("NeckMesh"));

            // the head: a broad forehead and round cheeks tapering to a soft, paler muzzle; big eyes, leaf ears, a forelock
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.62f, -0.36f), Rotation = new Vector3(-0.5f, 0, 0) };
            neck.AddChild(head);
            var hb = MeshBuilder.Sculpt();
            var muzzle = Look.Pattern == "blaze" ? white : light;
            hb.Sweep(new[] { P(0, 0.04f, 0.04f), P(0, 0.05f, -0.12f), P(0, 0.01f, -0.3f), P(0, -0.035f, -0.43f), P(0, -0.04f, -0.52f) },
                new[] { 0.17f, 0.2f, 0.165f, 0.15f, 0.155f }, new[] { 0.18f, 0.215f, 0.17f, 0.14f, 0.135f }, coat, 14, null, 2.4f, true,
                (i, j) => i >= 3 ? muzzle : coat);
            foreach (float s in new[] { -1f, 1f })
                hb.Ellipsoid(new Vector3(s * 0.1f, -0.05f, -0.07f), new Vector3(0.115f, 0.15f, 0.15f), coat, 7, 10);                             // cheeks
            if (Look.Pattern == "blaze") hb.Beam(new Vector3(0, 0.245f, -0.08f), new Vector3(0, 0.1f, -0.42f), 0.085f, 0.05f, white);
            foreach (float s in new[] { -1f, 1f })
            {
                hb.Ellipsoid(new Vector3(s * 0.07f, 0.0f, -0.652f), new Vector3(0.03f, 0.024f, 0.014f), Palette.Ink, 4, 8);                      // nostrils
                hb.Ellipsoid(new Vector3(s * 0.178f, 0.085f, -0.2f), new Vector3(0.02f, 0.068f, 0.056f), Palette.Ink, 6, 10);                    // eyes
                hb.Sphere(new Vector3(s * 0.193f, 0.11f, -0.222f), 0.018f, white, 4, 6);
                // ears: a rounded leaf with a pink inside, turned a little outward
                using (hb.PushXf(new Transform3D(new Basis(Vector3.Back, -s * 0.35f) * new Basis(Vector3.Right, 0.15f), new Vector3(s * 0.105f, 0.2f, 0.0f))))
                {
                    hb.Ellipsoid(new Vector3(0, 0.1f, 0), new Vector3(0.062f, 0.13f, 0.04f), coat, 6, 8);
                    hb.Ellipsoid(new Vector3(0, 0.1f, -0.022f), new Vector3(0.036f, 0.095f, 0.025f), Palette.Hex("#f3b2b2"), 5, 8);
                }
            }
            hb.Sweep(new[] { P(0, 0.2f, 0.05f), P(0, 0.25f, -0.08f), P(0.02f, 0.2f, -0.2f), P(0.03f, 0.13f, -0.25f) },
                new[] { 0.07f, 0.1f, 0.08f, 0.025f }, new[] { 0.05f, 0.06f, 0.05f, 0.02f }, mane, 8);                                           // forelock
            if (Look.Tack)
            {
                hb.RoundBox(new Vector3(0, -0.02f, -0.39f), new Vector3(0.345f, 0.31f, 0.045f), 0.02f, Palette.WoodDark, 1);                     // noseband
                hb.RoundBox(new Vector3(0, 0.04f, -0.13f), new Vector3(0.43f, 0.045f, 0.045f), 0.015f, Palette.WoodDark, 1);                     // browband
                foreach (float s in new[] { -1f, 1f })
                {
                    hb.Beam(new Vector3(s * 0.175f, -0.02f, -0.39f), new Vector3(s * 0.21f, 0.04f, -0.13f), 0.02f, 0.04f, Palette.WoodDark);     // cheek straps
                    hb.Sphere(new Vector3(s * 0.178f, -0.06f, -0.39f), 0.03f, Palette.Gold, 4, 8);                                               // bit rings
                }
            }
            head.AddChild(hb.ToInstance("HeadMesh"));

            // the tail: a full plume from the dock, swelling and then tapering to a point
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.25f, 0.82f) };
            body.AddChild(tail);
            var tb = MeshBuilder.Sculpt();
            tb.Sweep(new[] { P(0, 0.02f, -0.12f), P(0, 0.0f, 0.1f), P(0, -0.2f, 0.24f), P(0, -0.5f, 0.27f), P(0, -0.76f, 0.22f), P(0, -0.9f, 0.16f) },
                new[] { 0.06f, 0.1f, 0.14f, 0.15f, 0.11f, 0f }, new[] { 0.06f, 0.09f, 0.12f, 0.13f, 0.1f, 0f }, mane, 10);
            tb.Sweep(new[] { P(0.06f, -0.1f, 0.2f), P(0.09f, -0.4f, 0.26f), P(0.07f, -0.68f, 0.24f) }, new[] { 0.05f, 0.07f, 0f }, new[] { 0.05f, 0.07f, 0f }, mane.Lightened(0.06f), 8);
            tail.AddChild(tb.ToInstance("TailMesh"));

            // legs: LF, RF, LH, RH: a muscled forearm / thigh (fuller behind) narrowing to the knee, a slim cannon widening
            // at the fetlock, a broad dark hoof
            var hips = new[] { new Vector3(-0.22f, -0.18f, -0.5f), new Vector3(0.22f, -0.18f, -0.5f), new Vector3(-0.22f, -0.18f, 0.5f), new Vector3(0.22f, -0.18f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                bool sock = Look.Pattern == "socks" || (Look.Pattern == "pinto" && i % 2 == 0);
                bool hind = i >= 2;
                float m = hind ? 1.15f : 1f;
                upper[i] = new Node3D { Name = "Leg" + i, Position = hips[i] };
                body.AddChild(upper[i]);
                var ub = MeshBuilder.Sculpt();
                ub.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.16f), new Vector2(0.13f * m, 0.12f), new Vector2(0.165f * m, 0.0f), new Vector2(0.155f * m, -0.14f),
                    new Vector2(0.12f, -0.3f), new Vector2(0.105f, -0.4f), new Vector2(0.11f, -0.45f), new Vector2(0f, -0.47f) }, coat, 12, hind ? 1.25f : 1.1f);
                upper[i].AddChild(ub.ToInstance("Upper"));
                lower[i] = new Node3D { Name = "Lower", Position = new Vector3(0, -0.42f, 0) };
                upper[i].AddChild(lower[i]);
                var lb = MeshBuilder.Sculpt();
                var shin = sock ? white : coat;
                lb.Lathe(Vector3.Zero, new[] { new Vector2(0f, 0.05f), new Vector2(0.1f, 0.03f), new Vector2(0.105f, -0.03f), new Vector2(0.085f, -0.14f), new Vector2(0.085f, -0.24f),
                    new Vector2(0.11f, -0.31f), new Vector2(0.105f, -0.35f) }, shin, 12);
                lb.Lathe(Vector3.Zero, new[] { new Vector2(0.1f, -0.33f), new Vector2(0.125f, -0.345f), new Vector2(0.145f, -0.44f), new Vector2(0.14f, -0.455f), new Vector2(0f, -0.455f) }, hoof, 12);
                lower[i].AddChild(lb.ToInstance("LowerMesh"));
            }
        }

        // ---- interaction

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * 1f;
        public float InteractRadius => 2.6f;
        public string InteractPrompt => Loc.F("Ride {0}", Look.Name);
        public bool CanInteract(PlayerCharacter p) => Rider == null && p.Riding == null && !Puppet;
        public void Interact(PlayerCharacter p) => GameWorld.Current.Feature<HorsesFeature>()?.Mount(this);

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

        /// <summary>The yaw the rig and the box were last turned to (NaN: not yet; Face does nothing while it holds).</summary>
        float facedYaw = float.NaN;

        void Face()
        {
            if (Yaw == facedYaw) return;
            facedYaw = rig != null && box != null ? Yaw : float.NaN;
            if (rig != null) rig.Rotation = new Vector3(0, Yaw, 0);
            var turned = new Basis(Vector3.Up, Yaw);
            if (box != null) box.Transform = new Transform3D(turned, turned * new Vector3(0, 1.15f, -0.05f));
        }

        // ---- movement

        public override void _PhysicsProcess(double delta)
        {
            if (Puppet) return;
            float dt = (float)delta;
            if (SharedWorld.Follower && Rider == null) { FollowNet(dt); return; }
            stateTime += dt;
            float want = 0f, turn = 0f;
            var w = GameWorld.Current;
            switch (State)
            {
                case HorseState.Ridden:
                {
                    bool ctl = w != null && w.Mode == GameMode.Play && !GameInput.Typing;
                    float fwd = ctl ? Input.GetActionStrength(GameInput.Forward) - Input.GetActionStrength(GameInput.Back) : 0f;
                    float steer = ctl ? Input.GetActionStrength(GameInput.Right) - Input.GetActionStrength(GameInput.Left) : 0f;
                    if (fwd > 0.1f) want = ctl && Input.IsActionPressed(GameInput.Sprint) ? GallopSpeed : ctl && Input.IsActionPressed(GameInput.Walk) ? WalkSpeed : CanterSpeed;
                    else if (fwd < -0.1f) want = speed > 0.5f ? 0f : -1.6f;
                    float rate = Mathf.Lerp(2.4f, 1.4f, Mathf.Clamp(Mathf.Abs(speed) / GallopSpeed, 0f, 1f));
                    turn = -steer * rate * (Mathf.Abs(speed) > 0.3f || fwd != 0 ? 1f : 0.7f);
                    if (ctl && GameInput.JustPressed(GameInput.Jump) && IsOnFloor()) Velocity = new Vector3(Velocity.X, 6.8f, Velocity.Z);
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
                    if (way.Hop && IsOnFloor()) Velocity = new Vector3(Velocity.X, 6.8f, Velocity.Z);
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
                        if (Owned && Home == Vector3.Zero) { State = HorseState.Idle; stateTime = 0; break; }
                        float a = (float)(rnd.NextDouble() * Mathf.Tau), r = (float)Math.Sqrt(rnd.NextDouble()) * HomeRadius;
                        target = Home + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                        State = rnd.NextDouble() < 0.7 ? HorseState.Wander : HorseState.Graze;
                        stateTime = 0;
                    }
                    break;
            }
            if (State != HorseState.Follow) way = null;
            wanted = want;
            float accel = want > speed ? (State == HorseState.Ridden ? 8f : 3f) : 8f;
            speed = Mathf.MoveToward(speed, want, accel * dt);
            Yaw += turn * dt;
            // standing still on the floor where it was left: moving and sliding would leave it there, so it is done only
            // now and then (the ground may change under it), and at once when something has moved it
            if (Rider == null && want == 0f && speed == 0f && turn == 0f && State is HorseState.Idle or HorseState.Graze
                && restFrames < RestCheck && GlobalPosition == restAt)
            {
                restFrames++;
                return;
            }
            var forward = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
            var v = Velocity;
            v.X = forward.X * speed; v.Z = forward.Z * speed;
            if (IsOnFloor()) v.Y = Math.Max(v.Y, -1f);
            v.Y -= 18f * dt;
            // horses avoid deep water and the lake
            if (w != null)
            {
                var ahead = GlobalPosition + forward * 2.5f * Math.Sign(speed == 0 ? 1 : speed);
                float wa = w.Terrain.WaterAt(ahead.X, ahead.Z);
                if (!float.IsNaN(wa) && wa - w.Terrain.HeightAt(ahead) > 1.3f && !DeckAt(ahead, wa)) { v.X = 0; v.Z = 0; speed = 0; }
            }
            // far from every player and out of sight, walking on the floor, it moves and slides every few physics frames,
            // the whole way of those frames at once (the shape is swept, so it bumps into the same things)
            bool away = Rider == null && State != HorseState.Follow && IsOnFloor() && v.Y <= 0f && AwayFromAll();
            if (away || pendingN > 0)
            {
                pending += v;
                if (++pendingN < Batch && away) { Velocity = v; return; }
                v = pending;
            }
            int frames = Math.Max(pendingN, 1);
            pending = Vector3.Zero; pendingN = 0;
            Velocity = v;
            MoveAndSlide();
            if (frames > 1) Velocity /= frames;
            if (w != null)
            {
                float g = w.Terrain.HeightAt(GlobalPosition);
                if (GlobalPosition.Y < g - 2f) GlobalPosition = new Vector3(GlobalPosition.X, g + 0.3f, GlobalPosition.Z);
                // (the world's edge: no horse leaves it either)
                const float m = WorldLayout.EdgeMargin;
                var q = GlobalPosition;
                float ex = Math.Clamp(q.X, -WorldLayout.HalfSize + m, WorldLayout.HalfSize - m), ez = Math.Clamp(q.Z, WorldLayout.MinZ + m, WorldLayout.HalfSize - m);
                if (ex != q.X || ez != q.Z) { GlobalPosition = new Vector3(ex, q.Y, ez); speed = 0f; }
            }
            Face();
            restAt = IsOnFloor() ? GlobalPosition : new Vector3(float.NaN, 0, 0);
            restFrames = 0;
            // the rider sits in the saddle
            if (Rider != null)
            {
                var seat = GlobalPosition + Vector3.Up * (SeatHeight - Rider.Rig.SeatHeight + BodyBob) + forward * 0.08f;
                Rider.GlobalPosition = seat;
                Rider.Facing = Yaw;
                Rider.Rig.Rotation = new Vector3(0, Yaw, 0);
                Rider.Rig.RideBounce = Mathf.Clamp(Mathf.Abs(speed) / GallopSpeed, 0f, 1f);
            }
        }

        float wanted;
        /// <summary>Where it stood on the floor after it last moved (NaN: not on the floor), and how many physics frames it
        /// has stood there since without moving and sliding (RestCheck at most).</summary>
        Vector3 restAt = new(float.NaN, 0, 0);
        int restFrames;
        const int RestCheck = 120;
        /// <summary>The velocities of the physics frames not yet moved (far from everyone), and how many.</summary>
        Vector3 pending;
        int pendingN;
        const int Batch = 3;
        const float AwayRange = 100f;

        bool AwayFromAll()
        {
            var w = GameWorld.Current;
            if (w?.Player == null) return false;
            SharedWorld.Nearest(w.Player, GlobalPosition, out float d);
            return d > AwayRange && !CharacterRig.InSight(this, GlobalPosition, 2.2f, 2.2f);
        }

        // (a plot stamped into the ground, or taken away, under a horse at rest: it moves and slides at once)
        Action<object> onGround;
        public override void _EnterTree() => Events.On(Events.GroundChanged, onGround ??= _ => restAt = new Vector3(float.NaN, 0, 0));
        public override void _ExitTree() { if (onGround != null) Events.Off(Events.GroundChanged, onGround); }

        /// <summary>Something to stand on over the water there (a bridge, a jetty)?</summary>
        bool DeckAt(Vector3 at, float water)
        {
            var from = new Vector3(at.X, Math.Max(GlobalPosition.Y, water) + 1.5f, at.Z);
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, new Vector3(at.X, water - 0.3f, at.Z), HorseWay.Solid));
            return hit.Count > 0;
        }

        float SteerToward(Vector3 to, float dt)
        {
            float want = Mathf.Atan2(-to.X, -to.Z);
            float diff = Mathf.Wrap(want - Yaw, -Mathf.Pi, Mathf.Pi);
            return Mathf.Clamp(diff * 2.5f, -2.2f, 2.2f);
        }

        float BodyBob;
        /// <summary>Whether the legs, neck and tail were posed last frame (false: unseen, the next pose goes straight there).</summary>
        bool posed;
        static readonly float[] GaitStill = { 0f, 0f, 0f, 0f }, GaitWalk = { 0.25f, 0.75f, 0f, 0.5f }, GaitTrot = { 0f, 0.5f, 0.5f, 0f }, GaitGallop = { 0.5f, 0.6f, 0f, 0.1f };

        public override void _Process(double delta)
        {
            if (rig == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;
            float s = Mathf.Abs(speed);
            float freq = 0.75f + s * 0.11f;
            phase = (phase + dt * freq * Math.Sign(speed == 0 ? 1 : speed)) % 1f;
            if (phase < 0) phase += 1f;
            bool grazing = State == HorseState.Graze && s < 0.2f;
            float gallop = Mathf.Clamp((s - 7f) / 5f, 0f, 1f);
            float bob = s > 0.2f ? Mathf.Abs(Mathf.Sin(Mathf.Tau * phase * (s < 7.5f ? 2f : 1f))) * (0.03f + gallop * 0.06f) : Mathf.Sin(time * 1.6f) * 0.008f;
            BodyBob = bob;
            // (the rest only poses the legs, neck and tail: a horse nobody sees skips it, and goes straight to the pose
            // when it comes into view)
            if (!CharacterRig.InSight(this, GlobalPosition, 2.2f, 2.2f)) { posed = false; return; }
            float k = posed ? 1f - Mathf.Exp(-dt * 12f) : 1f, k4 = posed ? 1f - Mathf.Exp(-dt * 4f) : 1f;
            posed = true;
            // gait offsets per leg (LF, RF, LH, RH) and swing size
            float[] off;
            float amp, knee;
            if (s < 0.2f) { off = GaitStill; amp = 0; knee = 0; }
            else if (s < 3.6f) { off = GaitWalk; amp = 0.32f; knee = 0.5f; }
            else if (s < 7.5f) { off = GaitTrot; amp = 0.45f; knee = 0.8f; }
            else { off = GaitGallop; amp = 0.62f; knee = 1.0f; }
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Tau * (phase + off[i]);
                float swing = Mathf.Sin(a) * amp;
                float bend = Mathf.Max(0f, Mathf.Cos(a)) * knee * (i < 2 ? -1f : 1f);
                upper[i].Rotation = upper[i].Rotation.Lerp(new Vector3(swing, 0, 0), k);
                lower[i].Rotation = lower[i].Rotation.Lerp(new Vector3(bend, 0, 0), k);
            }
            body.Position = body.Position.Lerp(new Vector3(0, 1.05f + bob, 0), k);
            float pitch = gallop * Mathf.Sin(Mathf.Tau * phase) * 0.08f;
            body.Rotation = body.Rotation.Lerp(new Vector3(pitch, 0, 0), k);
            // rotation about +x lifts things toward +z (back): negative values bend the neck forward / down
            float neckDown = grazing ? 1.2f : s > 0.2f ? 0.08f + Mathf.Sin(Mathf.Tau * phase * 2f) * 0.06f + gallop * 0.3f : Mathf.Sin(time * 0.7f) * 0.05f;
            neck.Rotation = neck.Rotation.Lerp(new Vector3(-neckDown, 0, 0), k4);
            float headDown = grazing ? 0.15f : 0.5f + Mathf.Sin(time * 0.9f) * 0.04f;
            head.Rotation = head.Rotation.Lerp(new Vector3(-headDown, 0, 0), k4);
            tail.Rotation = new Vector3(-(0.15f + gallop * 0.7f), Mathf.Sin(time * 2.3f) * 0.25f, Mathf.Sin(time * 1.7f) * 0.1f);
        }

        public JsonObject ToJson() => new()
        {
            ["id"] = Id, ["look"] = Look.ToJson(), ["pos"] = new JsonArray(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z), ["yaw"] = Yaw,
            ["home"] = new JsonArray(Home.X, Home.Y, Home.Z), ["radius"] = HomeRadius, ["owned"] = Owned,
        };
    }
}
