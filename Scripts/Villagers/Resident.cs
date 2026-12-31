// A villager who lives in a house the player built: one of its lot's Residents (Building/Model/LotModel.Residents.cs),
// walked by ResidentsFeature. By day they potter about indoors (from room to room, up and down the stairs, out into the
// garden), sit on the chairs and benches for a while and now and then go out for a stroll through the town, along the
// villagers' waypoints. In the evening they head home, and at bedtime they go to bed: lying in a bed of the house when
// there is one for them (beds are shared out in the order the residents moved in, two to a double bed), else staying
// indoors. They wake in the morning. Each has their own bedtime, waking time and liking for going out.
//
// Indoors they follow paths over the house (Building/Model/HomeNav.cs); out of the lot they walk straight from waypoint
// to waypoint like the town's villagers. In a multiplayer game the authority's game walks them (Sim) and the others'
// copies follow it (FollowNet), like the villagers.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.World;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Villagers
{
    public enum ResidentAct : byte { Idle, Walk, Use, Stroll }

    public sealed partial class Resident : Node3D, IInteractable, IBecomable, Friends.IBefriendable
    {
        public LotNode Lot;
        public long Uid;
        /// <summary>Who it is in every game (lot and uid): EntitySync finds the copies by it.</summary>
        public int Key;
        public Appearance Look;
        public string LookText;
        public CharacterRig Rig { get; private set; }
        public float Yaw, Speed;
        /// <summary>Out of the lot (strolling through the town).</summary>
        public bool Away;
        public ResidentAct Act;
        public NavSpot Spot;
        public string Doing = "arriving";

        readonly Random rnd;
        /// <summary>Hours: when they go to bed, get up, want to be home by; how much they like to stay in (0..1).</summary>
        public readonly float BedTime, WakeTime, HomeBy, Homebody;
        ResidentsFeature f;
        SpeechBubble bubble;
        Label3D nameLabel, zzz;
        double bubbleT, talkT, timer;
        IAvatar talkTo;

        const float WalkIn = 1.35f, WalkOut = 1.9f;
        /// <summary>How far the rig tips back to lie in bed (a little short of flat: the head rests on the pillow).</summary>
        const float LieTilt = Mathf.Pi * 0.5f - 0.18f;

        public Resident(int key)
        {
            Key = key;
            rnd = new Random(key * 7919 + 13);
            BedTime = 21.2f + (float)rnd.NextDouble() * 1.6f;
            WakeTime = 6.2f + (float)rnd.NextDouble() * 1.4f;
            HomeBy = 18.8f + (float)rnd.NextDouble() * 1.4f;
            Homebody = (float)rnd.NextDouble();
        }
        public Resident() : this(0) { }

        public string ResidentName => Look?.Name ?? "Villager";

        public override void _Ready()
        {
            DoorOpeners.Add(this);
            // (in the dwarves' halls: not before somebody comes there, Resident.Halls.cs)
            if (Waits = Rock) { Visible = false; Position = Lot.CenterWorld; }
            else MakeBody(null);
        }

        void MakeBody(Dictionary<string, MeshBuilder> parts)
        {
            Rig = new CharacterRig { Name = "Rig" };
            AddChild(Rig);
            if (parts != null) Rig.Build(Look, parts); else Rig.Build(Look);
            bubble = new SpeechBubble { Position = new Vector3(0, 1.93f, 0) };
            AddChild(bubble);
            nameLabel = new Label3D
            {
                Text = ResidentName, Position = new Vector3(0, 1.75f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.004f, FontSize = 32,
                OutlineSize = 8, Modulate = Colors.White, OutlineModulate = new Color(0.2f, 0.12f, 0.06f, 0.9f), VisibilityRangeEnd = 9f,
            };
            AddChild(nameLabel);
            zzz = new Label3D
            {
                Text = "z Z z", Position = new Vector3(0, 1.3f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.005f, FontSize = 36,
                OutlineSize = 10, Modulate = Palette.Hex("#6a7fc4"), OutlineModulate = Palette.Hex("#f4f1ff"), Visible = false, VisibilityRangeEnd = 30f,
            };
            AddChild(zzz);
            LabelUp();
        }

        /// <summary>The name and the words over their head (a dwarf's is lower down).</summary>
        void LabelUp()
        {
            float low = Look.Dwarf ? 0.32f : 0f;
            nameLabel.Position = new Vector3(0, 1.75f - low, 0);
            bubble.Position = new Vector3(0, 1.93f - low, 0);
        }

        /// <summary>A new look (or name): the rig is built again.</summary>
        public void SetLook(Appearance a, string text)
        {
            bool same = a.SameFigure(Look);
            Look = a;
            LookText = text;
            if (Rig == null) return;
            nameLabel.Text = ResidentName;
            LabelUp();
            if (same) return;
            // (a game that is being loaded shows no whirl, neither when they are ready)
            bool quiet = BecomeFeature.Quiet;
            Rig.Dress(a, () => { if (!quiet) BecomeFeature.Poof(this, Rig); });
        }

        /// <summary>The floor they are on (0 out of the house).</summary>
        public int Level
        {
            get
            {
                if (Away || !IsInstanceValid(Lot)) return 0;
                float y = Lot.WorldToLocal(GlobalPosition).Y;
                return Math.Clamp(Mathf.RoundToInt((y - Foundation) / StoryH), 0, LotModel.MaxLevels - 1);
            }
        }

        public bool Sleeping => Rig?.Pose == RigPose.Sleep;

        public void Say(string text, double seconds = 4)
        {
            if (Rig == null) return;
            // (text: a SpokenLine, packed; the bubble shows it in this game's language, the rest hears it in English)
            var line = SpokenLine.Unpack(text);
            bubble.Say(ResidentName, line.Shown);
            bubbleT = Math.Max(seconds, SpeechBubble.ReadTime(line.Shown));
            Events.Emit(Events.Spoke, new Speech(this, ResidentName, line.English) { Shown = line.Shown, ToYou = Conversation.With(this) });
            SharedWorld.Tell(null, "resident_say", $"{Key}\n{seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}\n{text}");
        }

        void TickLabels(double delta)
        {
            if (bubbleT > 0) { bubbleT -= delta; if (bubbleT <= 0) bubble.Hush(); }
            bool asleep = Sleeping;
            if (zzz.Visible != asleep) zzz.Visible = asleep;
            if (asleep) zzz.Position = new Vector3(0, 1.2f + 0.08f * Mathf.Sin((float)Time.GetTicksMsec() * 0.0021f), 0);
        }

        // ---- a copy in someone else's world: it goes where the authority's game says

        NetFollow net;
        RigPose netPose;

        public void NetTo(Vector3 pos, float yaw, float spd, RigPose pose)
        {
            net.Set(pos, yaw, spd);
            netPose = pose;
            if (Rig == null) return;
            if (GlobalPosition.DistanceTo(pos) > 6f) { GlobalPosition = pos; Yaw = yaw; }
        }

        public void FollowNet(double delta)
        {
            float dt = (float)delta;
            TickLabels(delta);
            var (p, yaw) = net.Step(GlobalPosition, Yaw, dt, 6f);
            if (net.Has) p.Y = Mathf.Lerp(GlobalPosition.Y, net.Pos.Y, 1f - Mathf.Exp(-dt * 15f));
            GlobalPosition = p;
            Yaw = yaw;
            Speed = net.Speed;
            Rig.Pose = netPose;
            Rig.Rotation = new Vector3(netPose == RigPose.Sleep ? LieTilt : 0f, Yaw, 0);
            Rig.Speed = Speed;
            // (sitting in the authority's game: on the same seat here, so nobody else sits on them)
            if (netPose == RigPose.Sit)
            {
                var seat = Seats.Of(this);
                if (seat == null || seat.Removed || seat.RigAt(Rig).DistanceSquaredTo(GlobalPosition) > 0.09f)
                {
                    seat = Seats.Under(GlobalPosition, Yaw, Rig);
                    if (seat != null) Seats.Claim(seat, this); else Seats.Release(this);
                }
                if (seat != null) Rig.SitReach = seat.Reach;
            }
            // (in bed in the authority's game: in the same bed here)
            else if (netPose == RigPose.Sleep && Seats.BedUnder(GlobalPosition) is Seat bed) { if (Seats.Of(this) != bed) Seats.Claim(bed, this); }
            else Seats.Release(this);
        }

        // ---- the authority's simulation

        enum Goal { None, Spot, Out }
        Goal goal;
        List<NavPoint> path;
        int pathI;
        Vector3 legFrom;
        bool onLadder;
        const float LadderSpeed = 1.2f;
        double pauseT, blockedT;
        // using a spot: blending onto it (1) or off it again (back toward 0); a seat is first stepped up to (stepIn)
        float useBlend;
        bool leaving, stepIn;
        const float SitHop = 0.1f;
        Vector3 useFrom;
        float useYawFrom;
        // strolling out of the lot
        Vector3 strollTo;
        bool homeward, strollWaiting;
        int hops;
        int lastNight = -1;
        /// <summary>Not out again before this (in hours since the game began: a while at home after each outing).</summary>
        double outAgain;

        HomeNav Nav => f.NavOf(Lot);
        float Hour => f.Hour;
        bool Night(float h) => h >= BedTime || h < WakeTime;
        bool Evening(float h) => h >= HomeBy || Night(h);
        float LotYaw => Lot.GlobalRotation.Y;
        Vector3 W(NavPoint p) => Lot.LocalToWorld(new Vector3(p.X, p.Y, p.Z));
        Vector3 Local => Lot.WorldToLocal(GlobalPosition);

        int NodeHere()
        {
            var l = Local;
            return Nav.Nearest(l.X, l.Y, l.Z);
        }

        /// <summary>Puts them somewhere sensible in the house right away: in bed at night if they have one, else on a
        /// floor tile (a newcomer stands in the street in front of the house and walks in).</summary>
        public void Place(ResidentsFeature feature, bool newcomer)
        {
            f = feature;
            if (Rig == null) { Newcomer = newcomer; return; }
            var nav = Nav;
            Seats.Release(this);
            onLadder = false; useBlend = 0f; leaving = false; stepIn = false;
            Away = false; Act = ResidentAct.Idle; goal = GoalNone(); timer = 0.5 + rnd.NextDouble();
            Rig.Pose = RigPose.Normal;
            int n = -1;
            if (newcomer) n = nav.Street[nav.Street.Count / 2];
            else if (PlaceOut()) return;
            else
            {
                var fromStreet = nav.Search(nav.Street[nav.Street.Count / 2]);
                if (Night(Hour) && f.BedFor(this) is NavSpot bed && bed.ApproachIn(fromStreet) is int via && via >= 0 && ClaimBed(bed))
                {
                    GlobalPosition = W(new NavPoint(bed.X, bed.Y, bed.Z, bed.Level));
                    Spot = bed; Act = ResidentAct.Use; useBlend = 1f; leaving = false;
                    useFrom = W(nav.Pos(via)); useYawFrom = bed.Yaw + LotYaw; Yaw = useYawFrom;
                    Rig.Pose = RigPose.Sleep; Doing = "sleeping";
                    Rig.Rotation = new Vector3(LieTilt, Yaw, 0);
                    lastNight = f.Day;
                    return;
                }
                var inside = ReachableOf(fromStreet, NavKind.Room);
                if (inside.Count == 0) inside = nav.Nodes(NavKind.Yard).ToList();
                n = inside.Count > 0 ? inside[rnd.Next(inside.Count)] : nav.Street[nav.Street.Count / 2];
            }
            GlobalPosition = W(nav.Pos(n));
            Yaw = LotYaw + (float)rnd.NextDouble() * Mathf.Tau;
            Doing = newcomer ? "moving in" : "pottering";
            Rig.Rotation = new Vector3(0, Yaw, 0);
            if (newcomer) timer = 0.3;
        }

        Goal GoalNone() { Spot = null; return Goal.None; }

        /// <summary>The house changed (built on, furniture moved): the way they were going may be gone.</summary>
        public void HomeChanged()
        {
            if (f == null || Rig == null || Away || SharedWorld.Follower || !IsInstanceValid(Lot)) return;
            var nav = Nav;
            if (Spot != null)
            {
                var same = (Spot.Bed ? nav.Beds : nav.Seats).FirstOrDefault(s => s.Key == Spot.Key && s.Level == Spot.Level
                    && Mathf.IsEqualApprox(s.X, Spot.X) && Mathf.IsEqualApprox(s.Z, Spot.Z));
                bool still = same != null && (!Spot.Bed || f.BedFor(this)?.Key == same.Key);
                if (still && Act == ResidentAct.Use) { Spot = same; return; }
                if (Act == ResidentAct.Use) StandUp(true);
            }
            if (Act == ResidentAct.Walk) { Act = ResidentAct.Idle; timer = 0.1; goal = GoalNone(); }
            // (a new bed, a chair: worth a look straight away)
            else if (Act == ResidentAct.Idle) timer = Math.Min(timer, 0.5 + rnd.NextDouble());
            // (a wall or a cupboard where they stood: onto the nearest floor)
            int n = NodeHere();
            if (n < 0 || Act == ResidentAct.Use) return;
            var np = W(nav.Pos(n));
            var off = np - GlobalPosition;
            if (new Vector2(off.X, off.Z).Length() > 0.8f || Mathf.Abs(off.Y) > 0.6f) GlobalPosition = np;
        }

        List<int> ReachableOf((float[] Cost, int[] From) s, NavKind k)
        {
            var nav = Nav;
            var list = new List<int>();
            for (int i = 0; i < s.Cost.Length; i++) if (s.Cost[i] < float.MaxValue && nav.Kind(i) == k) list.Add(i);
            return list;
        }

        public void Sim(double delta, ResidentsFeature feature)
        {
            f = feature;
            float dt = (float)delta;
            TickLabels(delta);
            // (this game has just taken over walking them: whoever lay or sat in another game's copy gets up)
            if (Act != ResidentAct.Use && Rig.Pose is RigPose.Sleep or RigPose.Sit) Rig.Pose = RigPose.Normal;
            if ((Act != ResidentAct.Use || Spot == null) && Seats.Of(this) != null) Seats.Release(this);
            // (the walk was called off halfway up a ladder)
            if (Act != ResidentAct.Walk && (onLadder || Rig.Pose == RigPose.Ladder)) { onLadder = false; Rig.Pose = RigPose.Normal; }
            if (talkT > 0 && Act != ResidentAct.Use)
            {
                talkT -= delta;
                var to = (talkTo != null && talkTo.Present ? talkTo.Ground : GlobalPosition) - GlobalPosition;
                if (to.LengthSquared() > 0.01f) Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 8f));
                Speed = 0;
                if (talkT <= 0 && Rig.Pose == RigPose.Wave) Rig.Pose = RigPose.Normal;
            }
            else switch (Act)
            {
                case ResidentAct.Idle:
                    Speed = Mathf.MoveToward(Speed, 0, dt * 6f);
                    timer -= delta;
                    if (timer <= 0) Decide();
                    break;
                case ResidentAct.Walk: StepPath(dt); break;
                case ResidentAct.Use: StepUse(dt); break;
                case ResidentAct.Stroll: StepStroll(dt); break;
            }
            Rig.Rotation = new Vector3(Act == ResidentAct.Use && Spot != null && Spot.Bed ? LieTilt * Smooth(useBlend) : 0f, Yaw, 0);
            Rig.Speed = Speed;
        }

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

        // -- what next

        void Decide()
        {
            var nav = Nav;
            float h = Hour;
            int at = NodeHere();
            var search = nav.Search(at);
            var indoor = ReachableOf(search, NavKind.Room);
            goal = GoalNone();

            if (Night(h))
            {
                var bed = f.BedFor(this);
                if (bed != null && Seats.Taken(Lot, bed.Key, except: this))
                {
                    // (somebody else lies in it: a player)
                    if (lastNight != f.Day && rnd.NextDouble() < 0.5) Say(rnd.Next(2) == 0 ? Loc.N("Somebody's sleeping in my bed!") : Loc.N("Oh! My bed is taken..."), 3.5);
                    lastNight = f.Day;
                    Idle(12 + rnd.NextDouble() * 20, "waiting for their bed");
                    return;
                }
                if (bed != null && bed.ApproachIn(search) is int via && via >= 0)
                {
                    if (lastNight != f.Day && rnd.NextDouble() < 0.35) Say(rnd.Next(3) switch { 0 => Loc.N("*yawn* Time for bed..."), 1 => Loc.N("Off to bed with me!"), _ => Loc.N("Goodnight!") }, 3);
                    GoTo(search, via, Goal.Spot, bed, "going to bed");
                    return;
                }
                if (bed == null && lastNight != f.Day)
                {
                    lastNight = f.Day;
                    Say(indoor.Count > 0 ? Loc.N("No bed for me in this house... I'll curl up in a corner.") : Loc.N("I can't get into my house! Where am I to sleep?"), 4.5);
                }
                // no bed: indoors, keeping still mostly
                if (indoor.Count > 0 && (!nav.Indoors(at) || rnd.NextDouble() < 0.3)) { GoTo(search, Pick(indoor, at), Goal.None, null, "pacing about at night"); return; }
                Idle(15 + rnd.NextDouble() * 25, "awake at night");
                return;
            }
            lastNight = -1;

            double r = rnd.NextDouble();
            bool evening = Evening(h);
            float outChance = (Rock ? 0.6f : 0.22f) * (1.25f - Homebody);
            if (!evening && h >= WakeTime + 0.75f && h < HomeBy - 1.2f && f.Clock >= outAgain && r < outChance && nav.Street.Count > 0)
            {
                // the nearest way out to the street
                int best = -1; float bc = float.MaxValue;
                foreach (var s in nav.Street) if (search.Cost[s] < bc) { bc = search.Cost[s]; best = s; }
                if (best >= 0)
                {
                    if (rnd.NextDouble() < 0.3) Say(rnd.Next(3) switch { 0 => Loc.N("I think I'll go for a walk."), 1 => Loc.N("Off to see the neighbours!"), _ => Rock ? Loc.N("Let's see what they're up to at the forge.") : Loc.N("Such a lovely day to be out!") }, 3);
                    GoTo(search, best, Goal.Out, null, "heading out");
                    return;
                }
            }
            if (r < 0.55 && f.FreeSeat(this, search) is NavSpot seat)
            {
                GoTo(search, seat.ApproachIn(search), Goal.Spot, seat, "going to sit down");
                return;
            }
            // wander: mostly indoors, now and then into the garden (not in the evening)
            var yard = ReachableOf(search, NavKind.Yard);
            var pool = (!evening && yard.Count > 0 && rnd.NextDouble() < 0.18) || indoor.Count == 0 ? yard : indoor;
            if (pool.Count == 0) pool = ReachableOf(search, NavKind.Street);
            if (pool.Count == 0) { Idle(3, "standing about"); return; }
            GoTo(search, Pick(pool, at), Goal.None, null, pool == yard ? "in the garden" : "pottering about");
        }

        int Pick(List<int> pool, int at)
        {
            var nav = Nav;
            var here = nav.Pos(Math.Max(at, 0));
            var far = pool.Where(n => { var p = nav.Pos(n); return MathF.Abs(p.X - here.X) + MathF.Abs(p.Z - here.Z) > 1.6f || p.Level != here.Level; }).ToList();
            var from = far.Count > 0 ? far : pool;
            return from[rnd.Next(from.Count)];
        }

        void Idle(double seconds, string what)
        {
            Act = ResidentAct.Idle;
            timer = seconds;
            Doing = what;
        }

        void GoTo((float[] Cost, int[] From) search, int node, Goal g, NavSpot spot, string what)
        {
            var nodes = HomeNav.PathTo(search, node);
            if (nodes == null || nodes.Count == 0) { Idle(2, "standing about"); return; }
            path = Nav.Points(nodes);
            pathI = 0;
            legFrom = GlobalPosition;
            goal = g;
            Spot = spot;
            Act = ResidentAct.Walk;
            Doing = what;
        }

        // -- walking a path through the house

        void StepPath(float dt)
        {
            if (pauseT > 0) { pauseT -= dt; Speed = Mathf.MoveToward(Speed, 0, dt * 8f); return; }
            var target = path[pathI];
            var tw = W(target);
            var to = tw - GlobalPosition; to.Y = 0;
            float d = to.Length();
            // a ladder: the next point is (all but) straight above or below
            if (onLadder || (d < 0.5f && Mathf.Abs(tw.Y - GlobalPosition.Y) > 1f)) { StepLadder(dt, tw); return; }
            if (d < 0.08f)
            {
                GlobalPosition = tw;
                pathI++;
                legFrom = GlobalPosition;
                if (pathI >= path.Count) { Arrive(); return; }
                target = path[pathI];
                tw = W(target);
                to = tw - GlobalPosition; to.Y = 0;
                d = to.Length();
                if (d < 1e-4f) return;
            }
            var dir = to / d;
            Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-dir.X, -dir.Z), 1f - Mathf.Exp(-dt * 9f));
            // slow for the turns (the stairs, doors), keep a little distance from the players
            bool outside = path[pathI].Y < Foundation * 0.5f;
            float want = (outside ? WalkOut : WalkIn) * Mathf.Clamp(0.45f + 0.55f * new Vector2(-Mathf.Sin(Yaw), -Mathf.Cos(Yaw)).Dot(new Vector2(dir.X, dir.Z)), 0.3f, 1f);
            Speed = Mathf.MoveToward(Speed, want, dt * 4f);
            if (Blocked(dir, 0.9f)) return;
            float step = Mathf.Min(Speed * dt, d);
            var p = GlobalPosition + dir * step;
            // height: along the leg from where it began (the stairs climb evenly)
            var leg = tw - legFrom; leg.Y = 0;
            float len = leg.Length();
            float k = len < 1e-3f ? 1f : Mathf.Clamp(1f - (d - step) / len, 0f, 1f);
            p.Y = Mathf.Lerp(legFrom.Y, tw.Y, k);
            GlobalPosition = p;
        }

        /// <summary>Up or down a ladder to the path's next point, hand over hand, facing it.</summary>
        void StepLadder(float dt, Vector3 to)
        {
            if (!onLadder) { onLadder = true; legFrom = GlobalPosition; }
            Speed = 0;
            Rig.Pose = RigPose.Ladder;
            var here = GlobalPosition;
            foreach (var l in Ladders.All)
                if (ReferenceEquals(l.Owner, Lot) && (l.Foot.DistanceSquaredTo(legFrom) < 0.09f || l.Top.DistanceSquaredTo(legFrom) < 0.09f))
                {
                    Yaw = Mathf.LerpAngle(Yaw, l.Yaw, 1f - Mathf.Exp(-dt * 10f));
                    break;
                }
            float rise = to.Y - here.Y, y = here.Y + Mathf.Sign(rise) * Mathf.Min(LadderSpeed * dt, Mathf.Abs(rise));
            float k = Mathf.Abs(to.Y - legFrom.Y) < 1e-3f ? 1f : Mathf.Clamp((y - legFrom.Y) / (to.Y - legFrom.Y), 0f, 1f);
            GlobalPosition = new Vector3(Mathf.Lerp(legFrom.X, to.X, k), y, Mathf.Lerp(legFrom.Z, to.Z, k));
            if (Mathf.Abs(to.Y - y) > 1e-3f) return;
            // off the ladder: the walk carries on from here
            onLadder = false;
            Rig.Pose = RigPose.Normal;
            GlobalPosition = to;
            pathI++;
            legFrom = to;
            if (pathI >= path.Count) Arrive();
        }

        /// <summary>A player in the way: wait a moment (then squeeze past: someone standing in the doorway must not keep them
        /// out for ever).</summary>
        bool Blocked(Vector3 dir, float r)
        {
            var near = SharedWorld.Nearest(GameWorld.Current.Player, GlobalPosition, out float pd);
            var pp = near.Ground - GlobalPosition;
            bool inWay = pd < r && Mathf.Abs(pp.Y) < 1.5f && new Vector3(pp.X, 0, pp.Z).Normalized().Dot(dir) > 0.5f;
            if (!inWay) { blockedT = Math.Max(0, blockedT - 0.05); return false; }
            if (blockedT > 1.8) return false;
            blockedT += 0.5;
            pauseT = 0.5;
            if (blockedT > 1.8 && rnd.NextDouble() < 0.5) Say(rnd.Next(2) == 0 ? Loc.N("Excuse me!") : Loc.N("Pardon me, coming through!"), 2);
            return true;
        }

        void Arrive()
        {
            Speed = 0;
            switch (goal)
            {
                case Goal.Spot when Spot != null && (Spot.Bed ? f.BedFor(this)?.Key == Spot.Key && ClaimBed(Spot) : f.SeatFree(this, Spot) && Seats.Claim(Seats.Find(Lot, Spot.Key), this)):
                    Act = ResidentAct.Use;
                    useBlend = 0f; leaving = false;
                    useFrom = GlobalPosition; useYawFrom = Yaw;
                    // a seat: up to it first, then turn round and sit down (StepUse); a bed: straight in
                    stepIn = !Spot.Bed;
                    if (Spot.Bed) Rig.Pose = RigPose.Sleep;
                    else Rig.SitReach = Spot.Reach;
                    Doing = Spot.Bed ? "sleeping" : "sitting";
                    timer = 25 + rnd.NextDouble() * 50;
                    if (Spot.Bed) lastNight = f.Day;
                    break;
                case Goal.Out:
                    LeaveLot();
                    break;
                default:
                    goal = GoalNone();
                    Idle(Night(Hour) ? 10 + rnd.NextDouble() * 20 : 3 + rnd.NextDouble() * 9, Doing == "in the garden" ? "in the garden" : "pottering about");
                    if (rnd.NextDouble() < 0.06 && !Night(Hour)) Say(new[] { Loc.N("Hmm, hmm, hmm~"), Loc.N("Now where did I put that..."), Loc.N("Home sweet home."), Loc.N("La la la~") }[rnd.Next(4)], 2.5);
                    break;
            }
        }

        // -- in bed or on a seat

        void StepUse(float dt)
        {
            Speed = 0;
            if (Spot == null) { StandUp(true); return; }
            if (!Spot.Bed)
            {
                // (the lot was rebuilt: the same seat again)
                var seat = Seats.Of(this);
                if (seat == null || seat.Removed) Seats.Claim(Seats.Find(Lot, Spot.Key), this);
                Rig.SitReach = Spot.Reach;
                if (stepIn)
                {
                    // the step from the tile walked to up to the seat, where one stands to sit down
                    var st = W(new NavPoint(Spot.StandX, Spot.Floor, Spot.StandZ, Spot.Level));
                    var to = st - GlobalPosition; to.Y = 0;
                    float d = to.Length();
                    if (d > 0.04f)
                    {
                        var dir = to / d;
                        Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-dir.X, -dir.Z), 1f - Mathf.Exp(-dt * 10f));
                        Speed = WalkIn * 0.8f;
                        var p = GlobalPosition + dir * Mathf.Min(Speed * dt, d);
                        p.Y = Mathf.Lerp(GlobalPosition.Y, st.Y, 1f - Mathf.Exp(-dt * 12f));
                        GlobalPosition = p;
                        return;
                    }
                    stepIn = false;
                    GlobalPosition = useFrom = st;
                    useYawFrom = Yaw;
                    Speed = 0;
                }
            }
            // a bed: the feet on the mattress; a seat: the rig's origin below it, so the thighs rest on it whatever their size
            var spotW = W(new NavPoint(Spot.X, Spot.Y, Spot.Z, Spot.Level));
            if (!Spot.Bed) spotW -= Vector3.Up * Rig.SitDrop;
            float yawTo = Spot.Yaw + LotYaw;
            useBlend = Mathf.MoveToward(useBlend, leaving ? 0f : 1f, dt * (Spot.Bed ? 1.3f : 2f));
            float k = Smooth(useBlend);
            if (Spot.Bed)
            {
                GlobalPosition = useFrom.Lerp(spotW, k);
                Yaw = Mathf.LerpAngle(useYawFrom, yawTo, Mathf.Min(1f, k * 1.6f));
            }
            else
            {
                // turn round first, then a little hop back up onto the seat (it is higher than their hips)
                float move = Smooth((useBlend - 0.25f) / 0.75f);
                GlobalPosition = useFrom.Lerp(spotW, move) + Vector3.Up * (Mathf.Sin(Mathf.Pi * move) * SitHop);
                Yaw = Mathf.LerpAngle(useYawFrom, yawTo, Mathf.Min(1f, useBlend * 2.5f));
                Rig.Pose = useBlend > 0.3f ? RigPose.Sit : RigPose.Normal;
            }
            if (leaving)
            {
                if (useBlend < (Spot.Bed ? 0.45f : 0.3f)) Rig.Pose = RigPose.Normal;
                if (useBlend <= 0f) { Spot = null; goal = Goal.None; Rig.Pose = RigPose.Normal; Seats.Release(this); Idle(0.6 + rnd.NextDouble() * 1.5, "getting up"); }
                return;
            }
            if (Spot.Bed)
            {
                // (the lot was rebuilt: the same bed again, so no player lies down on them)
                if (Seats.Of(this) is not Seat held || held.Removed) ClaimBed(Spot);
                if (!Night(Hour)) { StandUp(false); if (rnd.NextDouble() < 0.4) Say(rnd.Next(3) switch { 0 => Loc.N("*yawn* Good morning!"), 1 => Loc.N("What a lovely sleep."), _ => Loc.N("Morning already?") }, 3); }
                return;
            }
            timer -= dt;
            if (timer <= 0 || Night(Hour)) StandUp(false);
        }

        /// <summary>Takes their bed's place in World/Seats.cs, so no player lies down on them (false: someone lies there).
        /// A bed with no place there (nowhere to stand beside it) is theirs alone.</summary>
        bool ClaimBed(NavSpot bed) => Seats.Find(Lot, bed.Key) is not Seat s || Seats.Claim(s, this);

        /// <summary>Gets out of bed or up from the seat (now: straight onto the floor beside it).</summary>
        void StandUp(bool now)
        {
            if (Spot == null || now || stepIn)
            {
                if (Spot != null && IsInstanceValid(Lot)) { int n = NodeHere(); if (n >= 0) GlobalPosition = W(Nav.Pos(n)); }
                Seats.Release(this);
                Spot = null; goal = Goal.None; useBlend = 0f; leaving = false; stepIn = false;
                Rig.Pose = RigPose.Normal;
                Act = ResidentAct.Idle; timer = 0.5;
                return;
            }
            leaving = true;
            Doing = "getting up";
        }

        // -- out and about

        void LeaveLot()
        {
            Away = true;
            homeward = false;
            hops = 3 + rnd.Next(5);
            if (Rock) { hops = 8 + rnd.Next(16); stop = stopWas = -1; legs.Clear(); }
            Act = ResidentAct.Stroll;
            Doing = "out for a stroll";
            NextHop();
        }

        Vector3 HomeFront => W(Nav.Pos(Nav.Street[Nav.Street.Count / 2]));

        void NextHop()
        {
            strollWaiting = false;
            if (Rock) { NextLeg(); return; }
            if (!homeward && (hops <= 0 || Evening(Hour))) { homeward = true; Doing = "heading home"; }
            var wps = f.TownWaypoints(Lot);
            var here = GlobalPosition;
            var front = HomeFront;
            if (homeward)
            {
                strollTo = front;
                if (wps != null && wps.Count > 0)
                {
                    // along the waypoints, each hop one that gets closer to home, and the last bit straight to the door
                    float dh = Flat(here, front);
                    var near = wps.Where(w => Flat(w, here) > 3f).OrderBy(w => Flat(w, here)).Take(4).ToList();
                    var closer = near.Where(w => Flat(w, front) < dh - 4f).OrderBy(w => Flat(w, front)).FirstOrDefault();
                    if (closer != default && dh > 12f) strollTo = closer;
                }
                // (a town's wall between: by its gate)
                strollTo = VillagersFeature.Round(here, strollTo);
                return;
            }
            hops--;
            if (wps != null && wps.Count > 0)
            {
                var near = wps.Where(w => Flat(w, here) > 3f).OrderBy(w => Flat(w, here)).Take(4).ToList();
                strollTo = VillagersFeature.Round(here, near.Count > 0 ? near[rnd.Next(near.Count)] : wps[rnd.Next(wps.Count)]);
            }
            else
            {
                // (a house out in the country: up and down the way in front of it)
                var fwd = Lot.GlobalTransform.Basis * new Vector3(0, 0, -1);
                var side = Lot.GlobalTransform.Basis * new Vector3(1, 0, 0);
                strollTo = front + side * (float)(rnd.NextDouble() * 24 - 12) + fwd * (float)(1.5 + rnd.NextDouble() * 3.5);
            }
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

        void StepStroll(float dt)
        {
            if (!homeward && Evening(Hour)) { if (!Rock) { homeward = true; Doing = "heading home"; } NextHop(); }
            var to = strollTo - GlobalPosition; to.Y = 0;
            float d = to.Length();
            if (strollWaiting || d < 0.5f)
            {
                if (!(Rock && passing && legs.Count + hops > 0)) Speed = Mathf.MoveToward(Speed, 0, dt * 6f);
                if (!strollWaiting)
                {
                    // home: in through the garden
                    if (homeward && Flat(GlobalPosition, HomeFront) < 0.8f)
                    {
                        Away = false;
                        goal = GoalNone();
                        outAgain = f.Clock + (Rock ? 0.4 : 1.5) + rnd.NextDouble() * (Rock ? 1.2 : 2.5);
                        if (rnd.NextDouble() < 0.25) Say(rnd.Next(2) == 0 ? Loc.N("Home sweet home!") : Loc.N("Back home again."), 2.5);
                        Idle(0.2, "coming home");
                        return;
                    }
                    strollWaiting = true;
                    timer = Rock && passing ? 0 : homeward ? 0.3 : 2 + rnd.NextDouble() * 5;
                }
                timer -= dt;
                if (timer <= 0) NextHop();
            }
            else if (pauseT > 0) { pauseT -= dt; Speed = Mathf.MoveToward(Speed, 0, dt * 8f); }
            else
            {
                var dir = to / d;
                Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-dir.X, -dir.Z), 1f - Mathf.Exp(-dt * 6f));
                Speed = Mathf.MoveToward(Speed, WalkOut, dt * 4f);
                if (Blocked(dir, 1f)) return;
                GlobalPosition += dir * Mathf.Min(Speed * dt, d);
            }
            var p = GlobalPosition;
            p.Y = Mathf.Lerp(p.Y, Ground(p), 1f - Mathf.Exp(-dt * 15f));
            GlobalPosition = p;
        }

        // ---- becoming them (Player/BecomeFeature.cs): their new look is kept in their lot, like a look given in build mode

        public Node3D Body => this;
        public Appearance BecomeLook => Look;
        public bool CanBecome(PlayerCharacter p) => Visible && !Sleeping && p.Riding == null && IsInstanceValid(Lot)
            && GameWorld.Current?.Feature<LotsFeature>()?.BusyWith?.Invoke(Lot) == null;
        public void Hold(IAvatar who, double seconds) { talkTo = who; talkT = Math.Max(talkT, seconds); }
        public void TakeLook(Appearance look) => GetParent<ResidentsFeature>()?.Become(this, look);

        // ---- making friends (Friends/FriendsFeature.cs): by their lot and uid, not how they look

        public string FriendId => IsInstanceValid(Lot) ? $"r{Lot.Site.Id}:{Uid}" : null;
        public string FriendName => ResidentName;
        public int TasteSeed => Key;
        public Bags.Area FriendHome
        {
            get
            {
                var p = new P2(GlobalPosition.X, GlobalPosition.Z);
                if (Rock) return Bags.Area.Mountains;
                if (WorldLayout.Snowy(p)) return Bags.Area.Snow;
                var town = WorldLayout.Towns.OrderBy(t => (t.Center - p).Length).FirstOrDefault();
                return town is { Port: true } && (town.Center - p).Length < town.Radius + 40f ? Bags.Area.Sea : Bags.Area.Farm;
            }
        }
        public bool CanTakeGift => Visible && !Sleeping && IsInstanceValid(Lot);
        public bool Speaking => bubbleT > 0;

        // ---- talking

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up;
        public float InteractRadius => 2.0f;
        public string InteractPrompt => Loc.F("Talk to {0}", ResidentName);
        public string InteractTitle => ResidentName;
        public string InteractVerb => Loc.T("Talk");
        public bool CanInteract(PlayerCharacter p) => Visible && !Sleeping && p.Riding == null;

        public void Interact(PlayerCharacter p)
        {
            Conversation.Start(this);
            if (!SharedWorld.Ask("resident_talk", Key.ToString())) Talk(p);
        }

        /// <summary>A chat with a player: a wave (unless sitting down) and a line about their home.</summary>
        public void Talk(IAvatar who)
        {
            if (Sleeping || f == null || Rig == null) return;
            talkTo = who;
            if (Act != ResidentAct.Use)
            {
                talkT = 4.5;
                Rig.Pose = RigPose.Wave;
                GetTree().CreateTimer(1.4).Timeout += () => { if (Rig.Pose == RigPose.Wave) Rig.Pose = RigPose.Normal; };
            }
            string home = Lot.Site.Name;
            // (each a template and what goes into it: SpokenLine, so every game shows it in its own language)
            var lines = new List<(string, string)>
            {
                (Loc.N("Welcome to {0}! Make yourself at home."), home), (Loc.N("I do love this little house."), null), (Loc.N("Mind the floor, I've just swept it."), null),
                (Loc.N("Do come round for tea some time!"), null), (Loc.N("It's so cosy in here when the fire's going."), null),
            };
            if (Rock) lines = SaidInHalls();
            var props = Lot.Model.Props.Select(pr => PropInfos.Get(pr.Id)).Where(pi => pi != null && pi.Place != PropPlace.Outdoor && !pi.Stairs).ToList();
            if (props.Count > 0) lines.Add((Loc.N("Isn't my {0} lovely?"), SpokenLine.Thing + props[rnd.Next(props.Count)].Name));
            if (f.BedFor(this) == null) lines.AddRange(new[] { (Loc.N("There's no bed for me here... could you build me one?"), (string)null), (Loc.N("I'd sleep so much better with a bed of my own."), null) });
            if (Act == ResidentAct.Use) lines.AddRange(new[] { (Loc.N("Just having a little sit down."), (string)null), (Loc.N("Ooh, my feet needed this."), null) });
            if (Away && Rock) lines = SaidInHalls();
            else if (Away) lines = new List<(string, string)> { (Loc.N("Just out for a stroll. {0} is my home, you know!"), home), (Loc.N("I'll be home before dark!"), null), (Loc.N("Lovely day for a walk!"), null) };
            else if (Evening(Hour)) lines.Add((Loc.N("It's getting late. Nearly time for bed!"), null));
            var (template, arg) = lines[rnd.Next(lines.Count)];
            string greet = rnd.NextDouble() < 0.25 ? who.DisplayName : null;
            Say(arg == null ? SpokenLine.Pack(greet, template) : SpokenLine.Pack(greet, template, arg), 4.5);
        }
    }
}
