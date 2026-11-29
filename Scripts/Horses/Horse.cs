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
        readonly Random rnd = new();
        public PlayerCharacter Rider { get; private set; }

        public float Heading => Yaw;
        public float MoveSpeed => Mathf.Abs(speed);
        public float Speed => speed;

        public override void _Ready()
        {
            CollisionLayer = Terrain.LayerCreature;
            CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden;
            AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.42f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0) });
            // wider than a doorway (BuildingDims.DoorW) so horses stay out of houses
            AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.15f, 0.7f, 1.9f) }, Position = new Vector3(0, 1.15f, -0.05f) });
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
            var coat = Look.CoatC;
            var light = coat.Lightened(0.25f);
            var dark = coat.Darkened(0.35f);
            var mane = Look.ManeC;
            var white = Palette.White;
            var rr = new Random(Look.Name.GetHashCode());

            body = new Node3D { Name = "Body", Position = new Vector3(0, 1.05f, 0) };
            rig.AddChild(body);
            var bb = new MeshBuilder();
            bb.RoundBox(new Vector3(0, 0, 0), new Vector3(0.78f, 0.74f, 1.55f), 0.32f, coat, 4);
            bb.Ellipsoid(new Vector3(0, -0.08f, -0.55f), new Vector3(0.36f, 0.36f, 0.32f), coat, 8, 12);   // chest
            bb.Ellipsoid(new Vector3(0, 0.02f, 0.55f), new Vector3(0.4f, 0.37f, 0.34f), coat, 8, 12);      // rump
            if (Look.Pattern == "pinto")
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3((float)(rr.NextDouble() - 0.5) * 0.7f, (float)(rr.NextDouble() - 0.3) * 0.5f, (float)(rr.NextDouble() - 0.5) * 1.3f);
                    p.X = Mathf.Sign(p.X == 0 ? 1 : p.X) * 0.37f;
                    bb.Ellipsoid(p, new Vector3(0.06f, 0.18f + (float)rr.NextDouble() * 0.1f, 0.24f), white, 6, 10);
                }
            if (Look.Pattern == "dapple")
                for (int i = 0; i < 18; i++)
                {
                    var p = new Vector3((rr.NextDouble() < 0.5 ? -1 : 1) * 0.385f, (float)(rr.NextDouble() - 0.4) * 0.5f, (float)(rr.NextDouble() - 0.5) * 1.3f);
                    bb.Ellipsoid(p, new Vector3(0.02f, 0.06f, 0.06f), light, 4, 6);
                }
            if (Look.Tack)
            {
                var sc = Look.SaddleC;
                bb.RoundBox(new Vector3(0, 0.37f, -0.08f), new Vector3(0.86f, 0.05f, 0.7f), 0.03f, sc);                         // blanket
                bb.RoundBox(new Vector3(0, 0.44f, -0.08f), new Vector3(0.5f, 0.12f, 0.5f), 0.06f, Palette.WoodDark);            // saddle
                bb.RoundBox(new Vector3(0, 0.5f, -0.3f), new Vector3(0.3f, 0.12f, 0.1f), 0.04f, Palette.WoodDark);              // pommel
                bb.RoundBox(new Vector3(0, 0.5f, 0.15f), new Vector3(0.44f, 0.1f, 0.08f), 0.04f, Palette.WoodDark);            // cantle
                foreach (float s in new[] { -1f, 1f })
                {
                    bb.Beam(new Vector3(s * 0.42f, 0.38f, -0.08f), new Vector3(s * 0.45f, -0.1f, -0.08f), 0.04f, 0.015f, Palette.WoodDark);
                    bb.RoundBox(new Vector3(s * 0.46f, -0.14f, -0.08f), new Vector3(0.05f, 0.08f, 0.12f), 0.02f, Palette.Iron);
                }
            }
            body.AddChild(bb.ToInstance("BodyMesh"));

            // neck and head
            neck = new Node3D { Name = "Neck", Position = new Vector3(0, 0.2f, -0.62f) };
            body.AddChild(neck);
            var nb = new MeshBuilder();
            nb.Capsule(new Vector3(0, 0, 0), new Vector3(0, 0.55f, -0.32f), 0.23f, coat, 12);
            // mane along the top of the neck
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                var p = new Vector3(0, 0.12f + t * 0.55f, 0.12f - t * 0.36f);
                nb.Ellipsoid(p, new Vector3(0.07f, 0.13f, 0.1f), mane, 6, 8);
            }
            neck.AddChild(nb.ToInstance("NeckMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.62f, -0.36f), Rotation = new Vector3(-0.5f, 0, 0) };
            neck.AddChild(head);
            var hb = new MeshBuilder();
            hb.RoundBox(new Vector3(0, 0.02f, -0.18f), new Vector3(0.36f, 0.36f, 0.5f), 0.15f, coat, 4);
            hb.RoundBox(new Vector3(0, -0.05f, -0.44f), new Vector3(0.3f, 0.26f, 0.26f), 0.12f, Look.Pattern == "blaze" ? white : light, 3);
            if (Look.Pattern == "blaze") hb.RoundBox(new Vector3(0, 0.1f, -0.42f), new Vector3(0.08f, 0.3f, 0.06f), 0.03f, white);
            foreach (float s in new[] { -1f, 1f })
            {
                hb.Ellipsoid(new Vector3(s * 0.07f, -0.04f, -0.575f), new Vector3(0.03f, 0.022f, 0.01f), Palette.Ink, 4, 8);                 // nostrils
                hb.Ellipsoid(new Vector3(s * 0.182f, 0.08f, -0.2f), new Vector3(0.012f, 0.055f, 0.042f), Palette.Ink, 6, 8);                  // eyes
                hb.Sphere(new Vector3(s * 0.19f, 0.1f, -0.215f), 0.013f, white, 3, 6);
                hb.Cylinder(new Vector3(s * 0.1f, 0.18f, -0.02f), new Vector3(s * 0.13f, 0.36f, 0.0f), 0.065f, 0.0f, coat, 8);                // ears
                hb.Cylinder(new Vector3(s * 0.1f, 0.19f, -0.035f), new Vector3(s * 0.125f, 0.32f, -0.02f), 0.035f, 0.0f, Palette.Hex("#f3b2b2"), 6);
            }
            hb.Ellipsoid(new Vector3(0, 0.2f, -0.12f), new Vector3(0.08f, 0.07f, 0.12f), mane, 6, 8);   // forelock
            if (Look.Tack)
            {
                hb.Box(new Vector3(0, -0.02f, -0.38f), new Vector3(0.32f, 0.04f, 0.04f), Palette.WoodDark);
                hb.Box(new Vector3(0, 0.08f, -0.06f), new Vector3(0.38f, 0.04f, 0.04f), Palette.WoodDark);
            }
            head.AddChild(hb.ToInstance("HeadMesh"));

            // tail
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.25f, 0.82f) };
            body.AddChild(tail);
            var tb = new MeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                tb.Ellipsoid(new Vector3(0, -t * 0.55f, 0.1f + t * 0.12f), new Vector3(0.09f + t * 0.03f, 0.14f, 0.09f + t * 0.03f), mane, 6, 8);
            }
            tail.AddChild(tb.ToInstance("TailMesh"));

            // legs: LF, RF, LH, RH
            var hips = new[] { new Vector3(-0.22f, -0.18f, -0.5f), new Vector3(0.22f, -0.18f, -0.5f), new Vector3(-0.22f, -0.18f, 0.5f), new Vector3(0.22f, -0.18f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                bool sock = Look.Pattern == "socks" || (Look.Pattern == "pinto" && i % 2 == 0);
                upper[i] = new Node3D { Name = "Leg" + i, Position = hips[i] };
                body.AddChild(upper[i]);
                var ub = new MeshBuilder();
                ub.Capsule(Vector3.Zero, new Vector3(0, -0.4f, 0), 0.12f, coat, 10);
                upper[i].AddChild(ub.ToInstance("Upper"));
                lower[i] = new Node3D { Name = "Lower", Position = new Vector3(0, -0.42f, 0) };
                upper[i].AddChild(lower[i]);
                var lb = new MeshBuilder();
                lb.Capsule(Vector3.Zero, new Vector3(0, -0.3f, 0), 0.085f, sock ? white : coat, 10);
                lb.Cylinder(new Vector3(0, -0.33f, 0), new Vector3(0, -0.45f, 0), 0.11f, 0.12f, dark.Darkened(0.3f), 10);
                lower[i].AddChild(lb.ToInstance("LowerMesh"));
            }
        }

        // ---- interaction

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * 1f;
        public float InteractRadius => 2.6f;
        public string InteractPrompt => $"Ride {Look.Name}";
        public bool CanInteract(PlayerCharacter p) => Rider == null && p.Riding == null;
        public void Interact(PlayerCharacter p) => GameWorld.Current.Feature<HorsesFeature>()?.Mount(this);

        public void SetRider(PlayerCharacter p)
        {
            Rider = p;
            State = p != null ? HorseState.Ridden : HorseState.Idle;
            stateTime = 0;
        }

        public void CallTo(Vector3 where)
        {
            if (Rider != null) return;
            State = HorseState.Follow;
            target = where;
            stateTime = 0;
        }

        // ---- movement

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            stateTime += dt;
            float want = 0f, turn = 0f;
            var w = GameWorld.Current;
            switch (State)
            {
                case HorseState.Ridden:
                {
                    bool ctl = w != null && w.Mode == GameMode.Play;
                    float fwd = ctl ? Input.GetActionStrength(GameInput.Forward) - Input.GetActionStrength(GameInput.Back) : 0f;
                    float steer = ctl ? Input.GetActionStrength(GameInput.Right) - Input.GetActionStrength(GameInput.Left) : 0f;
                    if (fwd > 0.1f) want = ctl && Input.IsActionPressed(GameInput.Sprint) ? GallopSpeed : ctl && Input.IsActionPressed(GameInput.Walk) ? WalkSpeed : CanterSpeed;
                    else if (fwd < -0.1f) want = speed > 0.5f ? 0f : -1.6f;
                    float rate = Mathf.Lerp(2.4f, 1.4f, Mathf.Clamp(Mathf.Abs(speed) / GallopSpeed, 0f, 1f));
                    turn = -steer * rate * (Mathf.Abs(speed) > 0.3f || fwd != 0 ? 1f : 0.7f);
                    if (ctl && Input.IsActionJustPressed(GameInput.Jump) && IsOnFloor()) Velocity = new Vector3(Velocity.X, 6.8f, Velocity.Z);
                    break;
                }
                case HorseState.Follow:
                {
                    var to = target - GlobalPosition; to.Y = 0;
                    float d = to.Length();
                    if (d < 3.2f || stateTime > 60f) { State = HorseState.Idle; stateTime = 0; break; }
                    want = d > 30f ? CanterSpeed : d > 8f ? TrotSpeed : WalkSpeed;
                    turn = SteerToward(to, dt);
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
            float accel = want > speed ? (State == HorseState.Ridden ? 8f : 3f) : 8f;
            speed = Mathf.MoveToward(speed, want, accel * dt);
            Yaw += turn * dt;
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
                if (!float.IsNaN(wa) && wa - w.Terrain.HeightAt(ahead) > 1.3f) { v.X = 0; v.Z = 0; speed = 0; }
            }
            Velocity = v;
            MoveAndSlide();
            if (w != null)
            {
                float g = w.Terrain.HeightAt(GlobalPosition);
                if (GlobalPosition.Y < g - 2f) GlobalPosition = new Vector3(GlobalPosition.X, g + 0.3f, GlobalPosition.Z);
            }
            if (rig != null) rig.Rotation = new Vector3(0, Yaw, 0);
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

        float SteerToward(Vector3 to, float dt)
        {
            float want = Mathf.Atan2(-to.X, -to.Z);
            float diff = Mathf.Wrap(want - Yaw, -Mathf.Pi, Mathf.Pi);
            return Mathf.Clamp(diff * 2.5f, -2.2f, 2.2f);
        }

        float BodyBob;

        public override void _Process(double delta)
        {
            if (rig == null) return;
            float dt = (float)Math.Min(delta, 0.05);
            time += dt;
            float s = Mathf.Abs(speed);
            float freq = 0.75f + s * 0.11f;
            phase = (phase + dt * freq * Math.Sign(speed == 0 ? 1 : speed)) % 1f;
            if (phase < 0) phase += 1f;
            float k = 1f - Mathf.Exp(-dt * 12f);
            // gait offsets per leg (LF, RF, LH, RH) and swing size
            float[] off;
            float amp, knee;
            if (s < 0.2f) { off = new[] { 0f, 0f, 0f, 0f }; amp = 0; knee = 0; }
            else if (s < 3.6f) { off = new[] { 0.25f, 0.75f, 0f, 0.5f }; amp = 0.32f; knee = 0.5f; }
            else if (s < 7.5f) { off = new[] { 0f, 0.5f, 0.5f, 0f }; amp = 0.45f; knee = 0.8f; }
            else { off = new[] { 0.5f, 0.6f, 0f, 0.1f }; amp = 0.62f; knee = 1.0f; }
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Tau * (phase + off[i]);
                float swing = Mathf.Sin(a) * amp;
                float bend = Mathf.Max(0f, Mathf.Cos(a)) * knee * (i < 2 ? -1f : 1f);
                upper[i].Rotation = upper[i].Rotation.Lerp(new Vector3(swing, 0, 0), k);
                lower[i].Rotation = lower[i].Rotation.Lerp(new Vector3(bend, 0, 0), k);
            }
            bool grazing = State == HorseState.Graze && s < 0.2f;
            float gallop = Mathf.Clamp((s - 7f) / 5f, 0f, 1f);
            float bob = s > 0.2f ? Mathf.Abs(Mathf.Sin(Mathf.Tau * phase * (s < 7.5f ? 2f : 1f))) * (0.03f + gallop * 0.06f) : Mathf.Sin(time * 1.6f) * 0.008f;
            BodyBob = bob;
            body.Position = body.Position.Lerp(new Vector3(0, 1.05f + bob, 0), k);
            float pitch = gallop * Mathf.Sin(Mathf.Tau * phase) * 0.08f;
            body.Rotation = body.Rotation.Lerp(new Vector3(pitch, 0, 0), k);
            // rotation about +x lifts things toward +z (back): negative values bend the neck forward / down
            float neckDown = grazing ? 1.2f : s > 0.2f ? 0.08f + Mathf.Sin(Mathf.Tau * phase * 2f) * 0.06f + gallop * 0.3f : Mathf.Sin(time * 0.7f) * 0.05f;
            neck.Rotation = neck.Rotation.Lerp(new Vector3(-neckDown, 0, 0), 1f - Mathf.Exp(-dt * 4f));
            float headDown = grazing ? 0.15f : 0.5f + Mathf.Sin(time * 0.9f) * 0.04f;
            head.Rotation = head.Rotation.Lerp(new Vector3(-headDown, 0, 0), 1f - Mathf.Exp(-dt * 4f));
            tail.Rotation = new Vector3(-(0.15f + gallop * 0.7f), Mathf.Sin(time * 2.3f) * 0.25f, Mathf.Sin(time * 1.7f) * 0.1f);
        }

        public JsonObject ToJson() => new()
        {
            ["id"] = Id, ["look"] = Look.ToJson(), ["pos"] = new JsonArray(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z), ["yaw"] = Yaw,
            ["home"] = new JsonArray(Home.X, Home.Y, Home.Z), ["radius"] = HomeRadius, ["owned"] = Owned,
        };
    }
}
