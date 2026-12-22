// A horse: a chunky toy horse built from rounded shapes (HorseLook decides its coat), animated procedurally with real
// gaits (walk: four beats, trot: diagonal pairs, gallop: a rolling beat), wandering and grazing around its home when
// nobody rides it, trotting to the player when whistled for, and ridden: W / S speed up and slow down, A / D steer,
// Shift gallops, Space jumps. Faces -Z at yaw 0 like everything else.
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

        /// <summary>The nodes that move and what hangs on them (Ambient/AnimalMeshes.Horse.cs has the shapes).</summary>
        void BuildRig()
        {
            rig?.QueueFree();
            rig = new Node3D { Name = "Rig" };
            AddChild(rig);
            var m = AnimalMeshes.Horse(Look);
            static MeshInstance3D Part(Mesh mesh, string name) => new() { Mesh = mesh, Name = name, CastShadow = GeometryInstance3D.ShadowCastingSetting.On };
            body = new Node3D { Name = "Body", Position = new Vector3(0, 1.05f, 0) };
            rig.AddChild(body);
            body.AddChild(Part(m.Body, "BodyMesh"));
            neck = new Node3D { Name = "Neck", Position = new Vector3(0, 0.2f, -0.62f) };
            body.AddChild(neck);
            neck.AddChild(Part(m.Neck, "NeckMesh"));
            head = new Node3D { Name = "Head", Position = new Vector3(0, 0.62f, -0.36f), Rotation = new Vector3(-0.5f, 0, 0) };
            neck.AddChild(head);
            head.AddChild(Part(m.Head, "HeadMesh"));
            tail = new Node3D { Name = "Tail", Position = new Vector3(0, 0.25f, 0.82f) };
            body.AddChild(tail);
            tail.AddChild(Part(m.Tail, "TailMesh"));
            // legs: LF, RF, LH, RH
            var hips = new[] { new Vector3(-0.22f, -0.18f, -0.5f), new Vector3(0.22f, -0.18f, -0.5f), new Vector3(-0.22f, -0.18f, 0.5f), new Vector3(0.22f, -0.18f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                upper[i] = new Node3D { Name = "Leg" + i, Position = hips[i] };
                body.AddChild(upper[i]);
                upper[i].AddChild(Part(i < 2 ? m.Fore : m.Thigh, "Upper"));
                lower[i] = new Node3D { Name = "Lower", Position = new Vector3(0, -0.42f, 0) };
                upper[i].AddChild(lower[i]);
                lower[i].AddChild(Part(i % 2 == 0 ? m.LeftShin : m.RightShin, "LowerMesh"));
            }
        }

        // ---- interaction

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * 1f;
        public float InteractRadius => 2.6f;
        public string InteractPrompt => Loc.F("Ride {0}", Look.Name);
        public string InteractTitle => Look.Name;
        public string InteractVerb => Loc.T("Ride");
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

        void Face()
        {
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
            // wading: the deeper the water at its hooves, the slower, down to a walk with the water at its chest
            float wading = WaterHere(w);
            if (wading > 0.35f) want = Math.Sign(want) * Math.Min(Math.Abs(want), Mathf.Lerp(CanterSpeed, WalkSpeed, Mathf.Clamp((wading - 0.35f) / 0.8f, 0f, 1f)));
            wanted = want;
            float accel = want > speed ? (State == HorseState.Ridden ? 8f : 3f) : 8f;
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
                if (!float.IsNaN(wa) && wa - w.Terrain.HeightAt(ahead) > Wading.Limit(ahead.X, ahead.Z) + Wading.Spare && !DeckAt(ahead, wa)) { v.X = 0; v.Z = 0; speed = 0; }
            }
            Velocity = v;
            MoveAndSlide();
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
            Face();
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
            float pitch = gallop * Mathf.Sin(Mathf.Tau * phase) * 0.08f + hopToss * 0.32f;
            body.Rotation = body.Rotation.Lerp(new Vector3(pitch, 0, 0), k);
            // rotation about +x lifts things toward +z (back): negative values bend the neck forward / down
            float neckDown = grazing ? 1.2f : s > 0.2f ? 0.08f + Mathf.Sin(Mathf.Tau * phase * 2f) * 0.06f + gallop * 0.3f : Mathf.Sin(time * 0.7f) * 0.05f;
            // (a neigh, with a player in it: Horse.Hop.cs)
            neckDown -= hopToss * (0.45f + Mathf.Sin(time * 14f) * 0.08f);
            neck.Rotation = neck.Rotation.Lerp(new Vector3(-neckDown, 0, 0), 1f - Mathf.Exp(-dt * 4f));
            float headDown = grazing ? 0.15f : 0.5f + Mathf.Sin(time * 0.9f) * 0.04f;
            head.Rotation = head.Rotation.Lerp(new Vector3(-headDown, 0, 0), 1f - Mathf.Exp(-dt * 4f));
            tail.Rotation = new Vector3(-(0.15f + gallop * 0.7f), Mathf.Sin(time * 2.3f) * 0.25f, Mathf.Sin(time * 1.7f) * 0.1f);
            Splash(dt, s);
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

        public JsonObject ToJson() => new()
        {
            ["id"] = Id, ["look"] = Look.ToJson(), ["pos"] = new JsonArray(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z), ["yaw"] = Yaw,
            ["home"] = new JsonArray(Home.X, Home.Y, Home.Z), ["radius"] = HomeRadius, ["owned"] = Owned,
        };
    }
}
