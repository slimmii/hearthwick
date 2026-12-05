// The train: a locomotive, its tender and three open carriages running round the railway loop. It speeds up out of a
// station, slows for the tighter curves, brakes to a stop with its middle at the next platform, waits there a little and
// goes on. The wheels turn with the distance, the chimney puffs smoke (more when it works hard), the lamps glow at night,
// and a walking player standing on the track is nudged aside. Cars are placed from the distance along the loop: each
// rests on two points of the track (so it follows curves and slopes).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Trains
{
    public enum TrainState { Running, Dwelling }

    /// <summary>One car of the train (the player rides in a carriage: Player.Riding is the car).</summary>
    public sealed partial class TrainCar : Node3D, IHeading, IRideHelp
    {
        public Train Train;
        public int Index;
        /// <summary>Distance from the front of the train to this car's middle.</summary>
        public float Offset;
        public TrainMeshes.Vehicle V;
        public bool Passenger;
        public readonly List<(Node3D Node, float R)> Axles = new();
        /// <summary>The follow camera drifts to here: behind and off to the platform side, low, so you see yourself on
        /// the bench through the open side of the carriage.</summary>
        public float Heading => Rotation.Y + 0.85f;
        public float MoveSpeed => Train.Speed;
        public string RideHelp => Train.State == TrainState.Dwelling && Train.AtStation != null
            ? $"Stopped at {Train.AtStation.Name}    E get off    Right-drag camera    F1 help"
            : $"Next stop: {Train.NextStop?.Name}    E get off at a stop    T skip to the stop    Right-drag camera";

        /// <summary>A seat's transform in the world: (row, side) -> where the hips go (on the bench, back against its
        /// backrest), facing forward.</summary>
        public Transform3D Seat(int row, int side) =>
            GlobalTransform * new Transform3D(Basis.Identity, new Vector3(TrainMeshes.SeatSide[side], TrainMeshes.SeatY, TrainMeshes.SeatRows[row] + TrainMeshes.SeatHipZ));
    }

    public sealed partial class Train : Node3D
    {
        /// <summary>Where the front of the locomotive is, along the railway (metres).</summary>
        public float S;
        public float Speed;
        public TrainState State = TrainState.Dwelling;
        public double Dwell;
        public StationSite NextStop, AtStation;
        public readonly List<TrainCar> Cars = new();
        public float Length { get; private set; }
        public const float Cruise = 14f, Accel = 0.75f, Decel = 0.95f, DwellTime = 24f;
        public event Action<StationSite> Arrived, Departed;

        Railway rail;
        Heightfield hf;
        float[] curveLimit;
        float wheelTurn;
        // smoke
        sealed class Puff { public MeshInstance3D Node; public Vector3 Pos, Vel; public float Age, Life, Size; }
        readonly List<Puff> puffs = new();
        float puffT;
        OmniLight3D headLamp;
        readonly List<OmniLight3D> carLamps = new();
        readonly Random rnd = new(11);

        public void Setup(Heightfield heights)
        {
            rail = WorldLayout.Rail;
            hf = heights;
            Name = "Train";
            // a speed limit per railway point from how tight the curve is there
            int m = rail.Points.Count;
            curveLimit = new float[m];
            int k = Math.Max(2, (int)(10f / rail.StepLen));
            for (int i = 0; i < m; i++)
            {
                var a = rail.Points[(i - k + m) % m]; var b = rail.Points[i]; var c = rail.Points[(i + k) % m];
                float ab = (b - a).Length, bc = (c - b).Length, ca = (a - c).Length;
                float area2 = MathF.Abs((b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X));
                float r = area2 < 1e-3f ? 1e5f : ab * bc * ca / (2 * area2);
                curveLimit[i] = Math.Clamp(MathF.Sqrt(1.6f * r), 6f, Cruise);
            }
            // the cars: locomotive, tender, three carriages, a coupling gap between them
            var vehicles = new List<(TrainMeshes.Vehicle V, bool Passenger)> { (TrainMeshes.Locomotive(), false), (TrainMeshes.Tender(), false) };
            for (int i = 0; i < 3; i++) vehicles.Add((TrainMeshes.Carriage(i), true));
            var axleMeshes = new Dictionary<(float, bool), Mesh>();
            float off = 0;
            for (int i = 0; i < vehicles.Count; i++)
            {
                var (v, pass) = vehicles[i];
                var car = new TrainCar { Train = this, Index = i, V = v, Passenger = pass, Offset = off + v.Length * 0.5f, Name = pass ? $"Carriage{i - 1}" : i == 0 ? "Locomotive" : "Tender" };
                off += v.Length + 0.55f;
                AddChild(car);
                car.AddChild(new MeshInstance3D { Mesh = v.Body, Name = "Body" });
                foreach (var (z, r) in v.Axles)
                {
                    bool driving = i == 0 && r > 0.5f;
                    if (!axleMeshes.TryGetValue((r, driving), out var am)) axleMeshes[(r, driving)] = am = TrainMeshes.Axle(r, driving);
                    var axle = new Node3D { Position = new Vector3(0, r, z) };
                    axle.AddChild(new MeshInstance3D { Mesh = am });
                    car.AddChild(axle);
                    car.Axles.Add((axle, r));
                }
                // something to bump into (moved with the car; not on the camera's layers)
                var body = new AnimatableBody3D { SyncToPhysics = false, CollisionLayer = Terrain.LayerProp, CollisionMask = 0, Name = "Body" };
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.2f, 2.5f, v.Length - 0.2f) }, Position = new Vector3(0, 1.65f, 0) });
                car.AddChild(body);
                if (pass)
                    foreach (float lz in new[] { -1.7f, 1.7f })
                    {
                        var l = new OmniLight3D { Position = new Vector3(0, 2.4f, lz), LightColor = new Color(1f, 0.78f, 0.5f), LightEnergy = 1.1f, OmniRange = 4.5f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 80f, DistanceFadeLength = 20f };
                        car.AddChild(l);
                        carLamps.Add(l);
                    }
                if (i == 0)
                {
                    headLamp = new OmniLight3D { Position = v.Lamp + new Vector3(0, 0, -0.6f), LightColor = new Color(1f, 0.85f, 0.6f), LightEnergy = 2.2f, OmniRange = 12f, Visible = false, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 160f, DistanceFadeLength = 30f };
                    car.AddChild(headLamp);
                }
                Cars.Add(car);
            }
            Length = off - 0.55f;
            // the smoke puffs (a pool, drawn in the world: the train leaves them behind)
            var puffMesh = new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 10, Rings = 6 };
            var puffMat = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.95f, 0.95f), Roughness = 1f, ShadingMode = BaseMaterial3D.ShadingModeEnum.PerVertex };
            for (int i = 0; i < 36; i++)
            {
                var n = new MeshInstance3D { Mesh = puffMesh, MaterialOverride = puffMat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true };
                AddChild(n);
                puffs.Add(new Puff { Node = n });
            }
        }

        // ------------------------------------------------------------------ where things are

        /// <summary>The top of the rails at a distance along the loop.</summary>
        public Vector3 TrackPoint(float s)
        {
            var p = rail.At(s);
            return new Vector3(p.X, hf.RailAt(s), p.Z);
        }

        /// <summary>Where the front of the train stands when stopped at a station (its middle at the platform's middle).</summary>
        public float StopAt(StationSite st) => rail.Wrap(st.Along + Length * 0.5f);

        /// <summary>How far ahead (along the loop) the stop at a station is.</summary>
        public float DistanceTo(StationSite st) => rail.Wrap(StopAt(st) - S);

        StationSite NextAfter(float s, float minAhead = 1f)
        {
            StationSite best = null; float bd = float.MaxValue;
            foreach (var st in rail.Stations)
            {
                float d = rail.Wrap(StopAt(st) - s);
                if (d < minAhead) d += rail.Length;
                if (d < bd) { bd = d; best = st; }
            }
            return best;
        }

        public TrainCar Carriage(int i) => Cars[2 + Math.Clamp(i, 0, Cars.Count - 3)];

        // ------------------------------------------------------------------ moving

        /// <summary>Runs the train for dt seconds.</summary>
        public void Advance(float dt)
        {
            if (rail == null || rail.Length <= 0) return;
            NextStop ??= NextAfter(S);
            if (State == TrainState.Dwelling)
            {
                Speed = 0;
                Dwell -= dt;
                if (Dwell <= 0)
                {
                    var from = AtStation;
                    State = TrainState.Running;
                    AtStation = null;
                    NextStop = NextAfter(S);
                    Departed?.Invoke(from);
                }
                return;
            }
            float dist = DistanceTo(NextStop);
            // the speed it may go: the cruise, the curves under and just ahead of the train, braking for the stop
            float target = Cruise;
            int m = curveLimit.Length;
            float look = Speed * Speed / (2f * Decel) + 10f;
            for (float s = -Length; s <= look; s += 4f) target = MathF.Min(target, curveLimit[(int)(rail.Wrap(S + s) / rail.StepLen) % m] + MathF.Max(0f, s) * 0.08f);
            target = MathF.Min(target, MathF.Sqrt(2f * Decel * MathF.Max(0f, dist - 0.2f)) + 0.3f);
            Speed = Mathf.MoveToward(Speed, target, (target > Speed ? Accel : Decel * 1.8f) * dt);
            float step = MathF.Min(Speed * dt, dist);
            S = rail.Wrap(S + step);
            wheelTurn += step;
            if (dist - step < 0.05f)
            {
                S = StopAt(NextStop);
                Speed = 0;
                State = TrainState.Dwelling;
                Dwell = DwellTime;
                AtStation = NextStop;
                Arrived?.Invoke(AtStation);
            }
        }

        // ------------------------------------------------------------------ a copy of someone else's train

        float correction;

        /// <summary>In someone else's world (SharedWorld.Follower): their train's state. Stopping and leaving a station
        /// fire Arrived and Departed here as they would for our own train; small differences in where it is are eased
        /// away (Coast), big ones (a skip) jump.</summary>
        public void Follow(float s, float speed, TrainState state, double dwell, StationSite at, StationSite next)
        {
            if (rail == null || rail.Length <= 0) return;
            var was = State;
            var wasAt = AtStation;
            float d = rail.Wrap(s - S);
            if (d > rail.Length * 0.5f) d -= rail.Length;
            Speed = speed;
            Dwell = dwell;
            NextStop = next;
            correction = d;
            if (state == TrainState.Dwelling)
            {
                if (was != TrainState.Dwelling || wasAt != at)
                {
                    S = s; correction = 0;
                    State = TrainState.Dwelling;
                    AtStation = at;
                    if (at != null) Arrived?.Invoke(at);
                }
            }
            else if (was == TrainState.Dwelling)
            {
                State = TrainState.Running;
                AtStation = null;
                Departed?.Invoke(wasAt);
            }
            if (MathF.Abs(correction) > 30f) { S = s; correction = 0; }
        }

        /// <summary>Runs our copy on between two updates: on at its speed (never past its stop), the difference to the last
        /// update eased away.</summary>
        public void Coast(float dt)
        {
            if (rail == null || rail.Length <= 0) return;
            float step = 0;
            if (State == TrainState.Dwelling) { Speed = 0; Dwell = Math.Max(0, Dwell - dt); }
            else
            {
                step = Speed * dt;
                if (NextStop != null) step = MathF.Min(step, DistanceTo(NextStop));
            }
            float c = correction * MathF.Min(1f, dt * 4f);
            correction -= c;
            S = rail.Wrap(S + step + c);
            wheelTurn += MathF.Abs(step + c);
        }

        /// <summary>Puts the train just short of a station, coming in (the "wait for the train" skip).</summary>
        public void Approach(StationSite st, float metres = 230f)
        {
            S = rail.Wrap(StopAt(st) - metres);
            Speed = 9f;
            State = TrainState.Running;
            AtStation = null;
            NextStop = st;
        }

        /// <summary>Puts the train at a station, stopped (a new game starts with it waiting at Hearthwick).</summary>
        public void StopAtStation(StationSite st, double dwell)
        {
            S = StopAt(st);
            Speed = 0;
            State = TrainState.Dwelling;
            Dwell = dwell;
            AtStation = st;
            NextStop = st;
        }

        // ------------------------------------------------------------------ every frame

        public void Place(float dt, GameWorld w)
        {
            foreach (var car in Cars)
            {
                float c = S - car.Offset, half = car.V.Length * 0.3f;
                var pf = TrackPoint(c + half); var pr = TrackPoint(c - half);
                var fwd = (pf - pr).Normalized();
                car.GlobalTransform = new Transform3D(Basis.LookingAt(fwd, Vector3.Up), (pf + pr) * 0.5f);
                foreach (var (axle, r) in car.Axles) axle.Rotation = new Vector3(-wheelTurn / r, 0, 0);
            }
            Smoke(dt, w);
            bool night = w.Time.Night > 0.35f;
            if (headLamp.Visible != night) { headLamp.Visible = night; foreach (var l in carLamps) l.Visible = night; }
            NudgePlayer(w);
        }

        void Smoke(float dt, GameWorld w)
        {
            var loco = Cars[0];
            puffT -= dt;
            float interval = State == TrainState.Dwelling ? 0.7f : Mathf.Lerp(0.32f, 0.08f, Mathf.Clamp(Speed / Cruise, 0f, 1f));
            if (puffT <= 0)
            {
                puffT = interval;
                foreach (var p in puffs)
                {
                    if (p.Node.Visible) continue;
                    p.Pos = loco.GlobalTransform * loco.V.Chimney;
                    p.Vel = new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.6f, 2.4f + (float)rnd.NextDouble() * 1.2f, ((float)rnd.NextDouble() - 0.5f) * 0.6f);
                    p.Age = 0; p.Life = 2.2f + (float)rnd.NextDouble() * 1.4f; p.Size = 0.5f + (float)rnd.NextDouble() * 0.35f;
                    p.Node.Visible = true;
                    break;
                }
            }
            var wind = new Vector3(w.Time.Wind.X, 0, w.Time.Wind.Y) * 0.15f;
            foreach (var p in puffs)
            {
                if (!p.Node.Visible) continue;
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f) { p.Node.Visible = false; continue; }
                p.Vel = p.Vel.Lerp(wind + Vector3.Up * 0.8f, 1f - Mathf.Exp(-dt * 1.2f));
                p.Pos += p.Vel * dt;
                float size = p.Size * (0.6f + 2.4f * Mathf.Sqrt(t)) * (t > 0.75f ? 1f - (t - 0.75f) / 0.25f : 1f);
                p.Node.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * Mathf.Max(0.01f, size)), p.Pos);
            }
        }

        /// <summary>Somebody on the track (walking, or on a horse) is moved aside instead of ending up inside a car.</summary>
        void NudgePlayer(GameWorld w)
        {
            var p = w.Player;
            if (p.Riding is TrainCar) return;
            Node3D who = p.Riding ?? p;
            var pos = who.GlobalPosition;
            foreach (var car in Cars)
            {
                var local = car.GlobalTransform.AffineInverse() * pos;
                float hx = 1.45f, hz = car.V.Length * 0.5f + 0.35f;
                if (MathF.Abs(local.X) > hx || MathF.Abs(local.Z) > hz || local.Y < -1f || local.Y > 3.3f) continue;
                local.X = MathF.Sign(local.X == 0 ? 1 : local.X) * (hx + 0.25f);
                var out_ = car.GlobalTransform * local;
                out_.Y = MathF.Max(w.Terrain.HeightAt(out_), out_.Y);
                if (who == p) p.Teleport(out_);
                else who.GlobalPosition = out_;
                return;
            }
        }
    }
}
