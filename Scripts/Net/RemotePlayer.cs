// Another player in a multiplayer game: their character (the same rig as ours, in their look), a name over their head,
// what they say in a bubble, and the horse they ride. Their game sends where they are about 20 times a second
// (Net/Shared/Protocol.cs PlayerState); this draws them a little in the past (Delay) and blends between two updates, so
// they move smoothly whatever the network does. Big jumps (a teleport, boarding the train) snap. On the train they sit in
// their seat of our copy of the train (which follows the authority's), so they ride along without lagging behind it.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Trains;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Net
{
    public sealed partial class RemotePlayer : Node3D, IAvatar
    {
        public int Id;
        public string PlayerName { get; private set; }
        public Appearance Look { get; private set; }
        public CharacterRig Rig { get; private set; }
        public PlayerState Latest { get; private set; }
        public bool HasState => samples.Count > 0;
        /// <summary>In build or plot mode (standing by a lot).</summary>
        public bool Building => (Latest.Flags & StateFlags.Building) != 0;
        /// <summary>On the train or in the cable car (the same flag has whoever sits in a carriage: InCarriage).</summary>
        public bool OnTrain => (Latest.Flags & StateFlags.OnTrain) != 0 && !Carriages.CarriagesFeature.IsNetCar(Latest.TrainCar);
        /// <summary>In a carriage behind its driver: Carriages/CarriagesFeature.cs puts them in it (Latest.TrainCar says in which, TrainSeat where).</summary>
        public bool InCarriage => (Latest.Flags & StateFlags.OnTrain) != 0 && Carriages.CarriagesFeature.IsNetCar(Latest.TrainCar);
        /// <summary>The horse they ride (with a carriage behind it they sit on its box), or null.</summary>
        public Horse Rides => horse != null && IsInstanceValid(horse) ? horse : null;

        // (as the living world sees them: Core/SharedWorld.cs)
        public int NetId => Id;
        public string DisplayName => PlayerName;
        public Vector3 Ground => hop != null && IsInstanceValid(hop.HopNode) ? hop.HopNode.GlobalPosition
            : horse != null && IsInstanceValid(horse) ? horse.GlobalPosition : boat != null && IsInstanceValid(boat) ? boat.GlobalPosition : GlobalPosition;
        /// <summary>In an animal (Hopping/): what it is to the farm animals (a dog sends the sheep running).</summary>
        public float Fright => hop != null && hopKind != null ? hopKind.Fright * (hopCallT >= 0f && hopCallT < Hopping.HopFeature.CallTime ? 2f : 1f) : 1f;
        /// <summary>Where they are for the living world near them: their body, and the animal they are in.</summary>
        public IEnumerable<Vector3> Places
        {
            get
            {
                yield return GlobalPosition;
                if (hop != null && IsInstanceValid(hop.HopNode)) yield return hop.HopNode.GlobalPosition;
            }
        }
        public Vector3 FacingDir { get { float y = Rig.Rotation.Y; return new Vector3(-Mathf.Sin(y), 0, -Mathf.Cos(y)); } }
        public bool Mounted => (Latest.Flags & (StateFlags.OnHorse | StateFlags.OnTrain)) != 0;
        public bool Present => IsInstanceValid(this) && !IsQueuedForDeletion();

        /// <summary>How far in the past others are drawn (seconds): two or three updates, so there is always one to blend to.</summary>
        const double Delay = 0.11;
        const float SnapDistance = 25f;

        readonly struct Sample
        {
            public readonly double T;
            public readonly PlayerState S;
            public Sample(double t, PlayerState s) { T = t; S = s; }
        }

        readonly List<Sample> samples = new();
        Label3D tag;
        SpeechBubble bubble;
        double bubbleT;
        bool flipping; float flipT = -1f;   // their front flip, played here
        Horse horse;
        Boats.Boat boat;
        /// <summary>The animal they are in (Hopping/), its kind, its last call heard, how long since it called.</summary>
        Hopping.IHoppable hop;
        Hopping.Model.Critter hopKind;
        byte hopCalls;
        float hopCallT = -1f;

        public void Setup(int id, string name, Appearance look)
        {
            Id = id;
            PlayerName = name;
            Name = $"Remote_{id}";
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            tag = new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f, FontSize = 34, OutlineSize = 9,
                Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 70f,
                NoDepthTest = false, RenderPriority = 4,
            };
            AddChild(tag);
            bubble = new SpeechBubble();
            AddChild(bubble);
            SetLook(look);
            // doors open for other players too
            DoorOpeners.Add(this);
            Visible = false;
            // after the world's features (the train moves first, then they sit in it)
            ProcessPriority = 10;
        }

        public void SetLook(Appearance look)
        {
            // (a whole new look, not a tweak in the creator: they became someone, and whirl in a puff)
            bool poof = Look != null && Look.Differences(look) >= 5;
            bool first = Look == null;
            Look = look;
            if (first) { Rig.Build(look); Tags(); }
            else Rig.Dress(look, () =>
            {
                if (poof && Visible) global::Hearthwick.Player.BecomeFeature.Poof(this, Rig);
                Tags();
            });
        }

        void Tags()
        {
            tag.Text = PlayerName;
            float h = 1.95f * Rig.Scale.Y;
            tag.Position = new Vector3(0, h, 0);
            bubble.Position = new Vector3(0, h + 0.17f, 0);
        }

        /// <summary>What they say, over their head, for as long as reading it takes.</summary>
        public void Say(string text)
        {
            bubble.Say(PlayerName, text);
            bubbleT = SpeechBubble.ReadTime(text);
        }

        static double Now => Time.GetTicksMsec() / 1000.0;

        public void Push(PlayerState s)
        {
            double t = Now;
            if (samples.Count > 0)
            {
                var last = samples[^1];
                // after a pause (standing still sends little) start from where they stood just before this update, not
                // from the last update long ago
                if (t - last.T > 0.2) samples.Add(new Sample(t - 1.0 / NetInfo.StateRate, last.S));
            }
            samples.Add(new Sample(t, s));
            while (samples.Count > 24) samples.RemoveAt(0);
            Latest = s;
            if (!Visible) { Visible = true; Place(s, s, 0f); }
        }

        public override void _Process(double delta)
        {
            if (bubbleT > 0) { bubbleT -= delta; if (bubbleT <= 0) bubble.Hush(); }
            if (samples.Count == 0) return;
            double rt = Now - Delay;
            // drop what is too old to be needed (keep one before the render time)
            while (samples.Count > 2 && samples[1].T <= rt) samples.RemoveAt(0);
            var a = samples[0];
            var b = samples.Count > 1 ? samples[1] : a;
            float t = b.T > a.T ? (float)Mathf.Clamp((rt - a.T) / (b.T - a.T), 0, 1) : 1f;
            if (rt >= b.T) { a = b; t = 0f; }
            Place(a.S, b.S, t);
            if (OnTrain) Seat(Latest);
            else if (InCarriage || Rides?.Harness != null) Seats.Release(this);
            else OnSeat();
            Line(Latest);
        }

        /// <summary>Their fishing line, as their state has it (Fishing/FishingFeature.cs draws the rod, the float and the fish).</summary>
        void Line(in PlayerState s)
        {
            if (Fishing.FishingFeature.Current is not Fishing.FishingFeature f) return;
            bool on = (s.Flags & StateFlags.Fishing) != 0;
            f.Remote(Id, Rig, on ? new Fishing.AnglerState
            {
                Phase = (Fishing.FishPhase)s.FishPhase, FloatX = s.FloatX, FloatZ = s.FloatZ, FishCode = s.FishCode,
                Species = Fishing.FishKinds.ByIndex(s.FishKind), Cm = s.FishCm,
            } : default);
        }

        /// <summary>Sitting (not on the train): on the seat here that would put them where they are, claimed so nobody else
        /// sits on it, the legs as the seat has them (World/Seats.cs).</summary>
        void OnSeat()
        {
            if (Rig.Pose == RigPose.Sleep)
            {
                // (lying: in the bed here whose mattress their feet are on, if any: the body is lowered under the feet by
                // the lift, PlayerCharacter.Sit.cs)
                var feet = GlobalPosition + Rig.Position;
                var bed = Seats.Of(this);
                if (bed == null || bed.Removed || !bed.Bed || bed.At.DistanceSquaredTo(feet) > 0.16f) bed = Seats.BedUnder(feet);
                if (bed != null) Seats.Claim(bed, this); else Seats.Release(this);
                return;
            }
            if (Rig.Pose is not (RigPose.Sit or RigPose.Guitar)) { Seats.Release(this); return; }
            var seat = Seats.Of(this);
            if (seat == null || seat.Removed || seat.RigAt(Rig).DistanceSquaredTo(GlobalPosition) > 0.09f)
            {
                seat = Seats.Under(GlobalPosition, Rig.Rotation.Y, Rig);
                if (seat != null) Seats.Claim(seat, this); else Seats.Release(this);
            }
            // (in a mine cart: the legs along its floor)
            Rig.SitReach = seat?.Reach ?? (Dwarves.MineFeature.InCart(GlobalPosition) ? Dwarves.MineFeature.CartReach : 0.11f);
        }

        /// <summary>On the train: in their seat of our copy of it (driving: standing in the cab, or at a cabin's controls).</summary>
        void Seat(in PlayerState s)
        {
            Transform3D seat;
            bool cable = s.TrainCar >= CableCar.CableCarFeature.NetCar;
            bool stand = cable ? s.TrainSeat >= CableCar.CableCarFeature.DriverUp : s.TrainCar == 0;
            if (cable)
            {
                if (GameWorld.Current?.Feature<CableCar.CableCarFeature>()?.SeatTransform(s.TrainCar - CableCar.CableCarFeature.NetCar, s.TrainSeat) is not Transform3D cs) return;
                seat = cs;
            }
            else
            {
                var rail = GameWorld.Current?.Feature<RailwayFeature>();
                if (rail?.SeatTransform(s.TrainCar, s.TrainSeat) is not Transform3D ts) return;
                seat = ts;
            }
            GlobalPosition = stand ? seat.Origin : seat.Origin + Vector3.Down * Rig.SitDrop;
            Rig.SitReach = cable ? CableCar.CableCarMeshes.BenchReach : TrainMeshes.SeatReach;
            Seats.Release(this);
            var yaw = seat.Basis.GetEuler().Y;
            Rig.Rotation = new Vector3(0, yaw, 0);
            Rig.Pose = stand ? RigPose.Normal : RigPose.Sit;
            Rig.Speed = 0;
            Rig.Grounded = true;
        }

        void Place(in PlayerState a, in PlayerState b, float t)
        {
            var pa = new Vector3(a.X, a.Y, a.Z);
            var pb = new Vector3(b.X, b.Y, b.Z);
            var pos = pa.DistanceTo(pb) > SnapDistance ? pb : pa.Lerp(pb, t);
            float facing = Mathf.LerpAngle(a.Facing, b.Facing, t);
            // (in the mine's lift they stand on the floor of our copy of it)
            if (Dwarves.MineFeature.FloorOfLift(pos) is float lift) pos.Y = lift;
            GlobalPosition = pos;
            var s = t < 0.5f ? a : b;
            // (on rock they lean in against it: Player/PlayerCharacter.Cliff.cs; thrown down by the storm they lie on
            // their back, tipped the other way and lifted so the back rests on the ground: PlayerCharacter.Faint.cs)
            float lean = Mathf.Lerp(a.Lean, b.Lean, t);
            bool lying = (RigPose)s.Pose == RigPose.Sleep;
            Rig.Rotation = new Vector3(lying ? lean : -lean, facing, 0);
            Rig.Position = lying ? new Vector3(0, Player.PlayerCharacter.LieLift * Rig.Scale.Y * lean / Player.PlayerCharacter.LieTilt, 0) : Vector3.Zero;
            // (they used the Crystal of the Sea: the tail comes, or goes, in a puff, Diving/MermaidFeature.cs)
            bool mermaid = (s.Flags & StateFlags.Mermaid) != 0;
            if (mermaid != Rig.Mermaid)
            {
                Rig.SetMermaid(mermaid);
                if (Visible) Diving.MermaidFeature.Puff(this, Rig);
            }
            Rig.Speed = Mathf.Lerp(a.Speed, b.Speed, t);
            Rig.VerticalSpeed = s.VerticalSpeed;
            Rig.Grounded = (s.Flags & StateFlags.Grounded) != 0;
            Rig.Swimming = (s.Flags & StateFlags.Swimming) != 0;
            Rig.WaterLine = s.WaterLine;
            Rig.Climb = s.Climb > 0 ? Mathf.Max(s.Climb, 1e-3f) : 0f;
            // a front flip plays here from when they started it (hurried up when theirs is already over)
            bool flip = (s.Flags & StateFlags.Flipping) != 0;
            if (flip && !flipping) flipT = 0f;
            flipping = flip;
            if (flipT >= 0f)
            {
                flipT += (float)GetProcessDeltaTime() / Hearthwick.Player.PlayerCharacter.FlipTime * (flip ? 1f : 2.5f);
                if (flipT >= 1f) flipT = -1f;
            }
            Rig.Flip = flipT >= 0f ? Mathf.Max(flipT, 1e-3f) : 0f;
            Rig.Pose = (RigPose)s.Pose;
            Rig.RideBounce = s.RideBounce;
            Ride(s, pos, facing, Mathf.Lerp(a.HorseSpeed, b.HorseSpeed, t));
            Hop(a, b, t);
        }

        /// <summary>In an animal: our copy of it goes where theirs is, doing what it does (and its own will again when
        /// they come back to their body).</summary>
        void Hop(in PlayerState a, in PlayerState b, float t)
        {
            var s = t < 0.5f ? a : b;
            Hopping.IHoppable want = null;
            var hf = GameWorld.Current?.Feature<Hopping.HopFeature>();
            if ((s.Flags & StateFlags.Hopping) != 0 && !string.IsNullOrEmpty(s.Hop) && hf != null)
            {
                want = hop != null && hop.HopId == s.Hop ? hop : hf.Find(s.Hop);
                // (someone else is in it here: ours, or another player's)
                if (want != null && want != hop && want.Hopper != null) want = null;
            }
            if (want != hop) ReleaseHop();
            hop = want;
            if (hop == null) return;
            if (hop.Hopper != this) { hop.Hopper = this; hopKind = Hopping.Model.Critter.Of(hop.HopKind)?.Scaled(hop.HopScale); hopCalls = s.HopCalls; }
            float dt = (float)GetProcessDeltaTime();
            if (hopCallT >= 0f) { hopCallT += dt; if (hopCallT > Hopping.HopFeature.CallTime * 1.5f) hopCallT = -1f; }
            if (s.HopCalls != hopCalls)
            {
                hopCalls = s.HopCalls;
                hopCallT = 0f;
                hf.Said(hop, hopKind, s.HopLine);
            }
            bool bothIn = (a.Flags & b.Flags & StateFlags.Hopping) != 0 && a.Hop == b.Hop;
            var pa = new Vector3(a.HopX, a.HopY, a.HopZ);
            var pb = new Vector3(b.HopX, b.HopY, b.HopZ);
            var at = !bothIn || pa.DistanceTo(pb) > SnapDistance ? new Vector3(s.HopX, s.HopY, s.HopZ) : pa.Lerp(pb, t);
            float yaw = bothIn ? Mathf.LerpAngle(a.HopYaw, b.HopYaw, t) : s.HopYaw;
            hop.HopTo(new Hopping.HopMove
            {
                At = at, Yaw = yaw, Speed = bothIn ? Mathf.Lerp(a.HopSpeed, b.HopSpeed, t) : s.HopSpeed, Climb = s.HopClimb,
                Act = (Hopping.HopAct)s.HopAct, Grounded = (s.HopBits & 1) != 0, Swimming = (s.HopBits & 2) != 0, Flutter = (s.HopBits & 4) != 0,
                Calling = hopCallT,
            }, dt);
        }

        public void ReleaseHop()
        {
            if (hop != null && IsInstanceValid(hop.HopNode) && hop.Hopper == this) hop.HopEnd();
            hop = null;
            hopKind = null;
            hopCallT = -1f;
        }

        /// <summary>On a horse: our copy of that horse goes where theirs is, under them (and back to grazing when they get off).</summary>
        void Ride(in PlayerState s, Vector3 pos, float facing, float speed)
        {
            // (in a rowboat: the same flag, the boat's id for the horse's, Boats/Boat.cs)
            Boats.Boat wantBoat = null;
            if ((s.Flags & StateFlags.OnHorse) != 0 && s.Horse != null && s.Horse.StartsWith("boat"))
            {
                if (boat != null && boat.Id == s.Horse) wantBoat = boat;
                else if (GameWorld.Current?.Feature<Boats.BoatsFeature>() is Boats.BoatsFeature bf)
                    foreach (var b in bf.Boats) if (b.Id == s.Horse) { wantBoat = b; break; }
                if (wantBoat != null && (wantBoat.Rider != null || (wantBoat.Puppet && wantBoat != boat))) wantBoat = null;
            }
            if (wantBoat != boat) ReleaseBoat();
            boat = wantBoat;
            if (boat != null) { boat.PuppetTo(pos, facing, speed, speed < -0.05f ? -s.RideBounce : s.RideBounce, Rig); if (horse != null) ReleaseHorse(); return; }
            if (horse != null && !IsInstanceValid(horse)) horse = null;
            Horse want = null;
            if ((s.Flags & StateFlags.OnHorse) != 0 && !string.IsNullOrEmpty(s.Horse))
            {
                if (horse != null && horse.Id == s.Horse) want = horse;
                else
                {
                    var hf = GameWorld.Current?.Feature<HorsesFeature>();
                    // (the record keeper's steed: every rider has one of their own, which this game puts there, Records/)
                    if (Records.RecordsFeature.IsSteed(s.Horse)) want = GameWorld.Current?.Feature<Records.RecordsFeature>()?.SteedOf(s.Horse, pos);
                    else if (hf != null) foreach (var h in hf.Horses) if (h.Id == s.Horse) { want = h; break; }
                }
                // (we ride it ourselves: leave it to us)
                if (want != null && (want.Rider != null || (want.Puppet && want != horse))) want = null;
            }
            if (want != horse) ReleaseHorse();
            horse = want;
            if (horse == null) return;
            horse.Puppet = true;
            horse.PuppetRider = Rig;
            var fwd = new Vector3(-Mathf.Sin(facing), 0, -Mathf.Cos(facing));
            horse.PuppetTo(pos - Vector3.Up * (Horse.SeatHeight - Rig.SeatHeight) - fwd * 0.08f, facing, speed);
        }

        public void ReleaseHorse()
        {
            if (horse != null && IsInstanceValid(horse))
            {
                horse.Puppet = false;
                horse.PuppetRider = null;
                // (the game that simulates it: it grazes where they got off)
                if (horse.Steed) GameWorld.Current?.Feature<Records.RecordsFeature>()?.LetGo(horse);
                else if (!SharedWorld.Follower) horse.Settle();
            }
            horse = null;
        }

        /// <summary>Out of the boat: it stays where they left it (the authority sends it on from there).</summary>
        public void ReleaseBoat()
        {
            if (boat != null && IsInstanceValid(boat)) boat.Unpuppet();
            boat = null;
        }

        public override void _ExitTree() { ReleaseHorse(); ReleaseBoat(); ReleaseHop(); Seats.Release(this); }
    }
}
