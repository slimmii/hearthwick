// One carriage in the world (what it is: Model/CarriageBook.cs; how it looks: CarriageMeshes.cs; how it goes after its horse:
// Model/Towing.cs). Every game works out where it is from its own copy of the horse, so nothing of its way is sent. Whoever rides
// the horse sits on the box and drives (Horse.Harness); the others sit in it (Player.Riding is the carriage). The game of whoever
// drives also sees to it that it bumps into things (Pull): a horse may squeeze through where a carriage does not.
//
// The wheels stand on what is under them (the ground, a bridge), so it tips with the slope and leans with the road, and in a
// ford it floats rather than fills. With nobody near and its horse standing still it costs a look at the distance.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Carriages.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Carriages
{
    public sealed partial class Carriage : AnimatableBody3D, IInteractable, IHeading, IActionSource
    {
        /// <summary>It goes so deep into the water (metres of wheel) before it floats, and is drawn from so far away.</summary>
        const float Draught = 0.7f, SeenFrom = 420f;
        /// <summary>So long a horse takes to back between the shafts.</summary>
        const float BackIn = 0.8f;
        const uint Floor = Terrain.LayerWorld | Terrain.LayerBuilding, Solid = Floor | Terrain.LayerProp | Terrain.LayerHidden;

        public readonly CarriageEntry Entry;
        public CarriageKind Kind => Entry.Kind;
        readonly CarriagesFeature feature;
        readonly Towing tow;
        GameWorld W => GameWorld.Current;

        public Carriage(CarriagesFeature f, CarriageEntry e)
        {
            feature = f; Entry = e;
            tow = new Towing(e.Kind);
            Name = "Carriage_" + e.Number;
            SyncToPhysics = false;
            CollisionLayer = Terrain.LayerCreature;
            CollisionMask = 0;
        }

        // ---- what it is made of

        CarriageMeshes.Set parts;
        readonly MeshInstance3D shell = Part("Shell"), axle = Part("Fore"), stand = Part("Prop");
        readonly MeshInstance3D[] wheels = new MeshInstance3D[4], reins = new MeshInstance3D[2];
        readonly Node3D fore = new() { Name = "ForeCarriage" };
        OmniLight3D[] lamps;
        static readonly Baked rein = new(CarriageMeshes.Rein), props = new(CarriageMeshes.Props);

        static MeshInstance3D Part(string name) => new() { Name = name, VisibilityRangeEnd = SeenFrom };

        public override void _Ready()
        {
            parts = CarriageMeshes.Of(Kind, Entry.Paint);
            AddChild(shell);
            AddChild(fore);
            fore.AddChild(axle); fore.AddChild(stand);
            for (int i = 0; i < (Kind.TwoWheels ? 2 : 4); i++) { wheels[i] = Part("Wheel" + i); (i < 2 ? this : fore).AddChild(wheels[i]); }
            for (int i = 0; i < 2; i++) { reins[i] = Part("Rein" + i); reins[i].TopLevel = true; reins[i].Visible = false; reins[i].VisibilityRangeEnd = 60f; AddChild(reins[i]); }
            var size = new Vector3(Kind.Half * 2f, 0.9f, Kind.Back - Kind.Front);
            AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0, 0.85f, (Kind.Back + Kind.Front) * 0.5f) });
            lamps = new OmniLight3D[Kind.Lamps.Length];
            for (int i = 0; i < lamps.Length; i++)
                AddChild(lamps[i] = new OmniLight3D
                {
                    Position = new Vector3(Kind.Lamps[i].X, Kind.Lamps[i].Y, Kind.Lamps[i].Z), LightColor = Palette.Hex("#ffd59a"), LightEnergy = 0.9f, OmniRange = 7f,
                    ShadowEnabled = false, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 20f,
                });
            rein.Start(); props.Start();
            Settle();
        }

        bool dressed;
        /// <summary>Its meshes, once they are built: a part a frame.</summary>
        void Dress()
        {
            if (dressed) return;
            bool Put(MeshInstance3D m, Baked b) { if (m == null || b == null || m.Mesh != null) return false; if (b.Built) m.Mesh = b.Mesh; return true; }
            if (Put(shell, parts.Body) || Put(axle, parts.Fore) || Put(stand, props)) return;
            for (int i = 0; i < 4; i++) if (Put(wheels[i], i < 2 ? parts.WheelR : parts.WheelF)) return;
            if (Put(reins[0], rein) || Put(reins[1], rein)) return;
            dressed = true;
        }

        // ---- where it is

        /// <summary>The horse between its shafts (null: none, or it is not there yet).</summary>
        public Horse Horse { get; private set; }
        /// <summary>The horse is backing in: whoever moves it leaves it to that.</summary>
        public bool Backing => backT < BackIn;
        float backT = BackIn, waitT;
        Vector3 backFrom; float backYaw;

        public float Yaw => tow.Yaw;
        public float Heading => tow.Yaw;
        public float MoveSpeed => Horse?.MoveSpeed ?? 0f;
        float rearY, frontY, tilt, lean;

        /// <summary>Where its horse is to stand, and the way it looks there.</summary>
        public Vector3 Stand { get { var p = tow.Stand; return new Vector3(p.X, W.Terrain.HeightAt(p.X, p.Z), p.Z); } }

        static P2 Flat(Vector3 v) => new(v.X, v.Z);

        /// <summary>Put where the book says.</summary>
        public void Settle()
        {
            tow.Put(new P2(Entry.X, Entry.Z), Entry.Yaw);
            rearY = frontY = Entry.Y;
            fresh = true;
            Lay(0f);
        }

        /// <summary>The book as it is here (before it is saved, or told).</summary>
        public void Note() { Entry.X = tow.Rear.X; Entry.Z = tow.Rear.Z; Entry.Y = rearY; Entry.Yaw = tow.Yaw; }

        /// <summary>The book has changed: another horse, or none, or it was taken somewhere.</summary>
        public void Changed(bool now)
        {
            if (Entry.Horse != Horse?.Id) Unhitch();
            if (Entry.Horse == null)
            {
                float off = (new P2(Entry.X, Entry.Z) - tow.Rear).Length;
                if (now || off > 1.5f) Settle();
                else if (off > 0.05f) { tow.Put(new P2(Entry.X, Entry.Z), Entry.Yaw); awake = 0.5f; }
            }
            else if (now) { Settle(); Hitch(true); }
            awake = 1f;
        }

        void Unhitch()
        {
            if (Horse == null) return;
            if (IsInstanceValid(Horse) && Horse.Harness == this) Horse.Harness = null;
            Horse = null;
            backT = BackIn;
        }

        /// <summary>Finds its horse (they may come into the world after it) and has it back in.</summary>
        void Hitch(bool now)
        {
            Horse h = null;
            foreach (var x in feature.Horses) if (x.Id == Entry.Horse) { h = x; break; }
            if (h == null) return;
            Horse = h;
            h.Harness = this;
            backFrom = h.GlobalPosition; backYaw = h.Yaw;
            backT = now || (backFrom - Stand).Length() > 9f ? BackIn : 0f;
            waitT = 0f;
            // (it stands where the book says it does, or with its horse: a saved game has them together already)
            if (now && (h.GlobalPosition - Stand).Length() > 1f) tow.Behind(Flat(h.GlobalPosition), h.Yaw);
            fresh |= now;
            if (h.Rider is { } p) feature.OnBox(p, this);
        }

        /// <summary>The horse goes between the shafts (in the game that moves it).</summary>
        public void BackHorse(Horse h, float dt)
        {
            backT += dt;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, backT / BackIn));
            h.StandAt(backFrom.Lerp(Stand, t), Mathf.LerpAngle(backYaw, tow.Yaw, t), backFrom.DistanceTo(Stand) / BackIn * (t < 1f ? 1f : 0f));
        }

        // ---- in the game of whoever drives: does it get through?

        BoxShape3D probe;
        PhysicsShapeQueryParameters3D ask;
        bool stuck;
        float pushed, squeeze;

        /// <summary>The horse has gone a step (from there to where it is now): the carriage after it. Where that does not go, the horse
        /// turns without going on, or goes on without turning, or stands. One that has pushed on for a while gets through.</summary>
        public void Pull(Horse h, Vector3 from, float fromYaw, float dt)
        {
            var was = tow.Now;
            var to = h.GlobalPosition; float yaw = h.Yaw;
            tow.Step(Flat(to), yaw);
            squeeze -= dt;
            bool hit = Bumps(h);
            if (!hit || stuck || squeeze > 0f || from.DistanceSquaredTo(to) + Mathf.Abs(yaw - fromYaw) < 1e-8f) { stuck = hit; pushed = Mathf.Max(0f, pushed - dt); return; }
            if ((pushed += 2f * dt) > 3f) { squeeze = 1f; pushed = 0f; return; }
            for (int k = 0; k < 3; k++)
            {
                tow.Back(was);
                var p = k == 0 ? new Vector3(to.X, to.Y, to.Z) : new Vector3(from.X, to.Y, from.Z);
                float y = k == 1 ? yaw : fromYaw;
                h.StandAt(p, y, k == 0 ? null : 0f);
                if (k == 2) return;
                tow.Step(Flat(p), y);
                if (!Bumps(h)) return;
            }
        }

        bool Bumps(Horse h)
        {
            if (feature.InTheWay(this, h)) return true;
            if (ask == null)
            {
                probe = new BoxShape3D { Size = new Vector3(Kind.Half * 2f - 0.16f, 0.8f, Kind.Back - Kind.Front - 0.1f) };
                ask = new PhysicsShapeQueryParameters3D { Shape = probe, CollisionMask = Solid, Exclude = new Godot.Collections.Array<Rid> { W.Terrain.Body.GetRid() } };
            }
            var basis = new Basis(Vector3.Up, tow.Yaw) * new Basis(Vector3.Right, tilt) * new Basis(Vector3.Back, lean);
            ask.Transform = new Transform3D(basis, new Vector3(tow.Rear.X, rearY, tow.Rear.Z) + basis * new Vector3(0, 1f, (Kind.Back + Kind.Front) * 0.5f));
            using var hits = (Godot.Collections.Array)GetWorld3D().DirectSpaceState.IntersectShape(ask, 1);
            return hits.Count > 0;
        }

        /// <summary>The middle of its body, on the ground.</summary>
        public P2 Middle { get { float m = (Kind.Back + Kind.Front) * 0.5f; return new P2(tow.Rear.X + MathF.Sin(tow.Yaw) * m, tow.Rear.Z + MathF.Cos(tow.Yaw) * m); } }

        /// <summary>Whether something that long and that wide there (its middle, half its sizes) stands in this carriage.</summary>
        public bool Holds(P2 at, float yaw, float half, float halfLong)
        {
            var d = Middle - at;
            if (d.Length > 9f) return false;
            // (two boxes stay clear of each other if they do along one of their sides)
            return !(Apart(d, yaw, yaw, half, halfLong) || Apart(d, yaw + MathF.PI / 2f, yaw, half, halfLong) || Apart(d, tow.Yaw, yaw, half, halfLong) || Apart(d, tow.Yaw + MathF.PI / 2f, yaw, half, halfLong));
        }

        bool Apart(P2 d, float along, float yaw, float half, float halfLong)
        {
            float Reach(float y, float l, float w) => l * MathF.Abs(MathF.Cos(y - along)) + w * MathF.Abs(MathF.Sin(y - along));
            return MathF.Abs(d.X * MathF.Sin(along) + d.Z * MathF.Cos(along)) > Reach(yaw, halfLong, half) + Reach(tow.Yaw, (Kind.Back - Kind.Front) * 0.5f - 0.1f, Kind.Half - 0.08f);
        }

        // ---- every frame

        bool fresh = true;
        float awake = 1f, lookIn;
        P2 lastFront, lastRear; float lastYaw, lastHorseY;

        /// <summary>A frame: after its horse, onto the ground (CarriagesFeature steps them all once everybody has moved).</summary>
        public void Step(float dt)
        {
            Dress();
            if (Horse != null && !IsInstanceValid(Horse)) Horse = null;
            if (Entry.Horse != null && Horse == null && (waitT -= dt) <= 0f) { waitT = 0.5f; Hitch(false); }
            if (Horse != null)
            {
                var at = Flat(Horse.GlobalPosition);
                if (Backing) { if (Horse.Elsewhere) { backT += dt * 0.5f; if ((at - tow.Stand).Length < 0.4f) backT = BackIn; } }
                // (whoever drives has stepped it with the horse: Pull)
                else if (Horse.Rider == null) tow.Step(at, Horse.Yaw);
                bool still = (tow.Front - lastFront).Length < 1e-4f && (tow.Rear - lastRear).Length < 1e-4f && MathF.Abs(tow.Yaw - lastYaw) < 1e-4f && MathF.Abs(Horse.GlobalPosition.Y - lastHorseY) < 1e-3f;
                lastFront = tow.Front; lastRear = tow.Rear; lastYaw = tow.Yaw; lastHorseY = Horse.GlobalPosition.Y;
                awake = still ? awake - dt : 0.7f;
            }
            else awake -= dt;
            if (awake > 0f) Lay(dt);
            if ((lookIn -= dt) <= 0f)
            {
                lookIn = 0.5f;
                bool lit = W.Time.Night > 0.3f;
                foreach (var l in lamps) l.Visible = lit;
                stand.Visible = Horse == null;
            }
            Reins(dt);
        }

        /// <summary>The ground has changed under it.</summary>
        public void Wake() { fresh = true; awake = Mathf.Max(awake, 0.5f); }

        /// <summary>What a wheel stands on there: a bridge, the ground, or the water it floats on.</summary>
        float Under(float x, float z, float about, bool near)
        {
            float y = near && Rays.Hit(GetWorld3D().DirectSpaceState, new Vector3(x, about + 1.3f, z), new Vector3(x, about - 3f, z), Floor, out var hit) ? hit.Y : W.Terrain.HeightAt(x, z);
            float water = W.Terrain.WaterAt(x, z);
            return float.IsNaN(water) ? y : Math.Max(y, water - Draught);
        }

        void Lay(float dt)
        {
            if (!IsInsideTree() || W == null) return;
            var cam = W.Cam?.Camera;
            bool near = cam == null || cam.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 160f * 160f;
            float speed = Mathf.Abs(MoveSpeed), go = fresh ? float.MaxValue : (0.6f + 1.1f * speed) * dt;
            (float Mid, float Lean) Axle(P2 at, float yaw, float track, float about)
            {
                var r = new P2(MathF.Cos(yaw), -MathF.Sin(yaw)) * track;
                float a = Under(at.X - r.X, at.Z - r.Z, about, near), b = Under(at.X + r.X, at.Z + r.Z, about, near);
                return ((a + b) * 0.5f, MathF.Atan2(b - a, 2f * track));
            }
            if (fresh) rearY = frontY = Math.Max(W.Terrain.HeightAt(tow.Rear.X, tow.Rear.Z), Horse?.GlobalPosition.Y - 1f ?? Entry.Y - 0.5f);
            var (ry, rl) = Axle(tow.Rear, tow.Yaw, Kind.TrackR, rearY);
            rearY = Mathf.MoveToward(rearY, ry, go);
            float want, side = rl, horseY = Horse != null ? Horse.GlobalPosition.Y : float.NaN;
            if (Kind.TwoWheels) want = float.IsNaN(horseY) ? MathF.Atan2(W.Terrain.HeightAt(Stand.X, Stand.Z) - rearY, CarriageKind.Reach) : MathF.Atan2(horseY - rearY, CarriageKind.Reach);
            else
            {
                var (fy, fl) = Axle(tow.Front, tow.ForeYaw, Kind.TrackF, frontY);
                frontY = Mathf.MoveToward(frontY, fy, go);
                want = MathF.Atan2(frontY - rearY, Kind.Base);
                side = (rl + fl) * 0.5f;
            }
            float ease = fresh ? 1f : 1f - Mathf.Exp(-12f * dt);
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(want, -0.6f, 0.6f), ease);
            lean = Mathf.Lerp(lean, Mathf.Clamp(side, -0.35f, 0.35f), ease);
            fresh = false;
            // (it rocks a little on its springs as it goes)
            float go01 = Mathf.Min(1f, speed / 6f), way = tow.RearL;
            float rock = 0.007f * go01 * Mathf.Sin(way * 1.9f), roll = 0.009f * go01 * Mathf.Sin(way * 1.3f + 1f);
            var basis = new Basis(Vector3.Up, tow.Yaw) * new Basis(Vector3.Right, tilt + rock) * new Basis(Vector3.Back, lean + roll);
            GlobalTransform = new Transform3D(basis, new Vector3(tow.Rear.X, rearY, tow.Rear.Z));
            var head = GlobalTransform * new Vector3(0, 0, -Kind.Base);
            float pull = Kind.TwoWheels ? tilt + rock : float.IsNaN(horseY) ? tilt : Mathf.Clamp(MathF.Atan2(horseY - frontY, CarriageKind.Reach), tilt - 0.2f, tilt + 0.2f);
            fore.GlobalTransform = new Transform3D(new Basis(Vector3.Up, tow.ForeYaw) * new Basis(Vector3.Right, pull) * new Basis(Vector3.Back, lean + roll), head);
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null) continue;
                bool f = i >= 2; int s = (i & 1) == 0 ? -1 : 1;
                float gone = f ? s < 0 ? tow.FrontL : tow.FrontR : s < 0 ? tow.RearL : tow.RearR;
                var at = CarriageMeshes.WheelAt(Kind, f, s, Mathf.PosMod(gone / (f ? Kind.WheelF : Kind.WheelR), Mathf.Tau));
                if (f) at.Origin.Z = 0f;
                wheels[i].Transform = at;
            }
        }

        // ---- who sits in it

        public int SeatCount => Kind.Seats.Length;

        /// <summary>A seat in the world: its top where the hips are, turned the way one looks.</summary>
        public Transform3D SeatAt(int i)
        {
            var s = Kind.Seats[Math.Clamp(i, 0, SeatCount - 1)];
            return GlobalTransform * new Transform3D(new Basis(Vector3.Up, s.Yaw), new Vector3(s.X, s.Y, s.Z));
        }

        /// <summary>Puts somebody on a seat: their node's place and their rig's turn. The driver has the reins, but with a guitar.</summary>
        public void Sit(Node3D who, CharacterRig rig, int i, bool guitar)
        {
            var at = SeatAt(i);
            who.GlobalPosition = at.Origin - at.Basis.Y * rig.SitDrop;
            rig.Rotation = at.Basis.GetEuler();
            rig.Position = Vector3.Zero;
            rig.SitReach = Kind.Seats[Math.Clamp(i, 0, SeatCount - 1)].Reach;
            rig.Saddle = null;
            rig.Speed = 0f;
            rig.Grounded = true;
            bool drives = i == 0 && Horse != null;
            rig.Pose = guitar ? RigPose.Guitar : drives ? RigPose.Row : RigPose.Sit;
            rig.RowLean = 0.05f;
            if (!drives) { rig.RowGripL = rig.RowGripR = null; return; }
            // (the hand on the side it turns to comes back, the other gives)
            float pull = Mathf.Clamp(Mathf.AngleDifference(tow.Yaw, tow.ForeYaw) * 0.12f, -0.06f, 0.06f);
            rig.RowGripL = new Vector3(-0.1f, 0.62f, -0.3f + pull); rig.RowGripR = new Vector3(0.1f, 0.62f, -0.3f - pull);
            if (!guitar) hands = rig;
        }

        CharacterRig hands;
        bool held;

        /// <summary>The reins, from the driver's hands to the horse's back (they lie over the dashboard while nobody holds them).</summary>
        void Reins(float dt)
        {
            bool show = Horse != null && !Backing && reins[0].Mesh != null;
            if (show != held) { held = show; foreach (var r in reins) r.Visible = show; }
        }

        /// <summary>Once everybody sits.</summary>
        public void LayReins()
        {
            if (!held) { hands = null; return; }
            var seat = Kind.Seats[0];
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                var from = hands != null && IsInstanceValid(hands) ? hands.HandPosition(s) : GlobalTransform * new Vector3(s * 0.12f, seat.Y - 0.12f, seat.Z - 0.72f);
                var to = Horse.ReinRing(s);
                var d = to - from;
                float l = d.Length();
                if (l > 0.1f) reins[i].GlobalTransform = new Transform3D(Basis.LookingAt(d / l, Vector3.Up) * Basis.FromScale(new Vector3(1f, 1f, l)), from);
            }
            hands = null;
        }

        static readonly CapsuleShape3D body = new() { Radius = 0.28f, Height = 1.2f };

        /// <summary>Where one gets off from a seat: beside it, on its own side first; where there is room to stand and no wall in between.</summary>
        public Vector3 Beside(int seat)
        {
            var space = GetWorld3D().DirectSpaceState;
            var s = Kind.Seats[Math.Clamp(seat, 0, SeatCount - 1)];
            int own = s.X < 0f ? -1 : 1;
            var from = SeatAt(seat).Origin + Vector3.Up * 0.3f;
            foreach (var (x, z) in new[] { (own * (Kind.Half + 0.6f), s.Z), (-own * (Kind.Half + 0.6f), s.Z), (own * (Kind.Half + 0.6f), 0f), (-own * (Kind.Half + 0.6f), 0f), (0f, Kind.Back + 0.6f) })
            {
                var spot = GlobalTransform * new Vector3(x, 0, z);
                spot.Y = Under(spot.X, spot.Z, GlobalPosition.Y, true) + 0.08f;
                if (Rays.Hit(space, from, spot + Vector3.Up * 1.1f, HorseWay.Solid, out _)) continue;
                using var q = new PhysicsShapeQueryParameters3D { Shape = body, CollisionMask = HorseWay.Solid, Transform = new Transform3D(Basis.Identity, spot + Vector3.Up * 0.95f) };
                using var hits = (Godot.Collections.Array)space.IntersectShape(q, 1);
                if (hits.Count == 0) return spot;
            }
            return from + Vector3.Up * 0.3f;
        }

        // ---- the keys

        /// <summary>The nearest point of it to the player, along its middle.</summary>
        public Vector3 InteractPoint
        {
            get
            {
                var p = W.Player.GlobalPosition;
                var local = GlobalTransform.AffineInverse() * p;
                return GlobalTransform * new Vector3(0, 0.9f, Mathf.Clamp(local.Z, Kind.Front + 0.4f, Kind.Back - 0.4f));
            }
        }
        public float InteractRadius => Kind.Half + 1.5f;
        public Vector3 MarkerPoint => GlobalTransform * new Vector3(0, 2.25f, (Kind.Front + Kind.Back) * 0.5f);
        /// <summary>What it is called: whose it is.</summary>
        public string Called => Entry.Owner == feature.Me ? Loc.F("Your {0}", Loc.T(Kind.Name).ToLowerInvariant()) : Loc.F("{0} of {1}", Loc.T(Kind.Name), Entry.OwnerName);
        public string InteractTitle => Called;
        public string InteractPrompt => W.Player.Riding is Horse h ? Loc.F("Hitch {0} to {1}", h.Look.Name, Loc.T(Kind.The)) : feature.MayDrive(this) ? Loc.F("Drive {0}", Loc.T(Kind.The)) : Loc.F("Get into {0}", Loc.T(Kind.The));
        public string InteractVerb => W.Player.Riding is Horse ? Loc.T("Hitch up") : feature.MayDrive(this) ? Loc.T("Drive") : Loc.T("Get in");
        public bool WhileRiding => W.Player.Riding is Horse { Harness: null };
        public bool CanInteract(PlayerCharacter p) => p.Riding is Horse h ? feature.HitchProblem(this, h) == null : p.Riding == null && p.Seated == null && !p.Swimming && (feature.MayDrive(this) || feature.FreeSeat(this) >= 0);
        public void Interact(PlayerCharacter p)
        {
            if (p.Riding is Horse h) feature.Hitch(this, h);
            else if (feature.MayDrive(this)) feature.Drive(this);
            else feature.GetIn(this);
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w) => feature.ActionsBy(this);

        public override void _ExitTree() { if (Horse != null && IsInstanceValid(Horse) && Horse.Harness == this) Horse.Harness = null; }
    }
}
