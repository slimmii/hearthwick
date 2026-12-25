// The rails and the cart. In whatever is dug the rails lay themselves (Model/MinePlan.Rails.cs: where they lie follows from the blocks that are
// gone, so every game lays the same), a piece dropping into place as the tunnel grows. A cart rolls along after everybody down there; T hops
// in and it takes one back to the lift, and from there back to where one was digging.
//
// Nothing of it is sent: whose cart stands where each game works out from where they are, and who sits (RigPose.Sit) down here sits in one.
// The rider is carried (PlayerCharacter.Carried), as in the lift.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.SeaLife;
using Hearthwick.World;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class MineFeature
    {
        // ---------------------------------------------------------------- the track

        sealed class Piece { public MeshInstance3D Node; public float Age; public Vector3 At; }
        readonly Dictionary<MineRail, Piece> track = new();
        /// <summary>The same few shapes everywhere: by the sides they join, at a block's own middle.</summary>
        readonly Dictionary<(int, int), Mesh> pieceMeshes = new();
        readonly List<Piece> dropping = new();
        int trackAt = -1;
        bool laidAnew = true;
        static Task<AudioStreamWav> railSound, cartSound;

        void StepTrack(float dt)
        {
            if (trackAt != plan.Revision)
            {
                trackAt = plan.Revision;
                var now = new HashSet<MineRail>(plan.Rails);
                foreach (var gone in track.Keys.Where(r => !now.Contains(r)).ToList()) { dropping.Remove(track[gone]); track[gone].Node.QueueFree(); track.Remove(gone); }
                bool rang = false;
                foreach (var r in now)
                {
                    if (track.ContainsKey(r)) continue;
                    var (i, j, k) = MP.Cell(r.Cell);
                    var at = new Vector3(MP.X0 + (i + 0.5f) * MP.B, MP.Y0 + j * MP.B + 0.003f * (1 + (r.Home + 2 * r.Out + 7) % 5), MP.Z0 + (k + 0.5f) * MP.B);
                    var n = new MeshInstance3D { Name = $"Rail{r.Cell}_{r.Home}_{r.Out}{(r.Joins ? "j" : "")}", Mesh = MeshOf(r, at), Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 60f };
                    below.AddChild(n);
                    var p = track[r] = new Piece { Node = n, At = at, Age = 1f };
                    if (laidAnew || !PlayerIn || at.DistanceTo(Local(world.Player.GlobalPosition)) > 20f) continue;
                    p.Age = 0f; dropping.Add(p); n.Visible = false;
                    if (!rang) { rang = true; Sound(ref railSound, MineSounds.RenderRail, city * at, 0.95f + 0.1f * GD.Randf(), 0.4f); }
                }
                laidAnew = false;
            }
            for (int q = dropping.Count - 1; q >= 0; q--)
            {
                var p = dropping[q];
                p.Age += dt / 0.32f;
                float t = Mathf.Clamp(p.Age, 0f, 1f), s = 0.6f + 0.4f * t;
                p.Node.Visible = true;
                p.Node.Transform = new Transform3D(Basis.Identity.Scaled(new Vector3(s, 1f, s)), p.At + Vector3.Up * (0.55f * (1f - t * t) + 0.05f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(t * 4f - 3f, 0f, 1f))));
                if (t >= 1f) { p.Node.Transform = new Transform3D(Basis.Identity, p.At); dropping.RemoveAt(q); }
            }
        }

        Mesh MeshOf(MineRail r, Vector3 at)
        {
            // (what lies in the galleries goes by where that is)
            if (!r.Joins && pieceMeshes.TryGetValue((r.Home, r.Out), out var made)) return made;
            var b = HoldMeshes.City();
            using (b.PushXf(-at with { Y = -(MP.Y0 + MP.Cell(r.Cell).J * MP.B) }))
            {
                HoldMeshes.Rails(b, MP.Track(r));
                if (!r.Joins && r.Out < 0)
                {
                    float yaw = r.Home switch { 0 => -90f, 1 => 90f, 2 => 180f, _ => 0f };
                    using (b.PushXf(new Vector3(at.X, MP.Y0 + MP.Cell(r.Cell).J * MP.B, at.Z), yaw)) HoldMeshes.Bumper(b);
                }
            }
            var mesh = b.ToMesh();
            if (!r.Joins) pieceMeshes[(r.Home, r.Out)] = mesh;
            return mesh;
        }

        // ---------------------------------------------------------------- the carts

        /// <summary>How far one's cart lets one get ahead before it rolls after them, and how near it then comes.</summary>
        const float Leash = 7f, Behind = 2.4f, CartRoom = 2f;
        /// <summary>How far the floor of the cart runs on in front of who sits in it.</summary>
        internal const float CartReach = 0.5f;

        sealed class Cart
        {
            public Node3D Node, Front, Rear;
            public AudioStreamPlayer3D Rumble;
            public Vector3 At, Way = Vector3.Forward, Looked = new(0f, 1e6f, 0f);
            public MineWay Route;
            public float Along, Speed, Look;
            public bool Here, Seen, Ridden;
            public int Order;
        }
        readonly Dictionary<IAvatar, Cart> carts = new();
        Mesh cartMesh, axleMesh;

        /// <summary>Sits somebody at a point of the world in a cart (there are no other seats down there)?</summary>
        public static bool InCart(Vector3 at) => current is { } m && m.plan != null && m.Holds(at);

        static Vector3 P((float X, float Y, float Z) p) => new(p.X, p.Y, p.Z);
        MineWay HomeFrom(Vector3 p) => plan.Home(p.X, p.Y, p.Z);

        void StepCarts(float dt)
        {
            foreach (var c in carts.Values) c.Seen = false;
            if (below.Visible && Built)
                foreach (var who in SharedWorld.Everyone(world.Player))
                {
                    var p = Local(who.Ground);
                    if (who.Rig == null || p.Y > -1.2f || !MP.Holds(p.X, p.Y, p.Z, 0.5f)) continue;
                    if (!carts.TryGetValue(who, out var c)) carts[who] = c = new Cart();
                    c.Seen = true;
                    bool local = who is Player.PlayerCharacter;
                    c.Order = local ? -1 : who.NetId;
                    if (c.Ridden = local ? ride != null && rideIn <= 0f : who.Rig.Pose == RigPose.Sit)
                    {
                        // (under whoever rides in it; how steep: by the ramp it is on)
                        var way = Local(who.Ground + who.FacingDir) - p;
                        var seat = new Vector3(0f, HoldMeshes.CartSeat.Y - who.Rig.SitDrop, 0f);
                        c.Way = local ? rideWay : Slope(p, way);
                        c.Speed = local ? rideSpeed : c.Here ? Mathf.Min(c.At.DistanceTo(p - seat) / Mathf.Max(dt, 1e-3f), 9f) : 0f;
                        c.At = local ? P(ride.At(rideS)) : p - seat;
                        c.Here = true; c.Route = null; c.Looked = new(0f, 1e6f, 0f);
                    }
                    else Follow(c, p, dt);
                }
            foreach (var c in carts.Values) if (c.Seen) Draw(c, dt);
            List<IAvatar> left = null;
            foreach (var (who, c) in carts) if (!c.Seen) (left ??= new()).Add(who);
            if (left != null) foreach (var w in left) { carts[w].Node?.QueueFree(); carts.Remove(w); }
        }

        static Vector3 Slope(Vector3 p, Vector3 way)
        {
            way.Y = 0f;
            way = way.Normalized();
            if (Mathf.Abs(p.X - MP.RampX) < 0.7f) way.Y = MP.RampAt(p.Z + way.Z * 0.5f) - MP.RampAt(p.Z - way.Z * 0.5f);
            return way.Normalized();
        }

        /// <summary>The cart of somebody on foot: it waits where it is, and rolls after them once they are well ahead.</summary>
        void Follow(Cart c, Vector3 p, float dt)
        {
            if (c.Route == null && (c.Look -= dt) <= 0f && (p.DistanceTo(c.Looked) > 1f || !c.Here))
            {
                c.Look = 0.4f;
                float off = c.Here ? c.At.DistanceTo(p) : 1e6f;
                if (off > Leash && HomeFrom(p) is { } home)
                {
                    c.Looked = p;
                    // (behind the carts of whoever else digs here, if there is room)
                    float s = Math.Min(Behind, home.Length);
                    for (float q = Behind; q < Math.Min(home.Length, Behind + 4f * CartRoom); q += CartRoom)
                        if (!carts.Values.Any(o => o != c && o.Here && o.Seen && (o.Route is { } r ? P(r.At(r.Length)) : o.At).DistanceTo(P(home.At(q))) < CartRoom - 0.1f)) { s = q; break; }
                    if (off < 40f && HomeFrom(c.At) is { } mine)
                    {
                        // (the way from there on, as if it were its own way home)
                        var rest = new MineWay();
                        for (float q = s; q < home.Length + 0.2f; q += 0.2f) { var (x, y, z) = home.At(q); rest.Add(x, y, z); }
                        c.Route = MineWay.Between(mine, rest); c.Along = 0f; c.Speed = 0f;
                    }
                    else { c.At = P(home.At(s)); c.Way = (P(home.At(s - 0.3f)) - P(home.At(s + 0.3f))).Normalized(); c.Speed = 0f; c.Here = c.Way.LengthSquared() > 0.5f; if (!c.Here) { c.Way = Vector3.Forward; c.Here = true; } }
                }
            }
            if (c.Route == null) { c.Speed = Mathf.MoveToward(c.Speed, 0f, dt * 6f); return; }
            float left = c.Route.Length - c.Along;
            c.Speed = Mathf.MoveToward(c.Speed, Mathf.Min(6.5f, Mathf.Sqrt(2f * 3f * left) + 0.15f), dt * 5f);
            c.Along += c.Speed * dt;
            c.At = P(c.Route.At(c.Along));
            var to = P(c.Route.At(c.Along + 0.4f)) - P(c.Route.At(c.Along - 0.4f));
            // (it goes either way round: no cart turns on the spot)
            if (to.LengthSquared() > 1e-4f) { to = to.Normalized(); c.Way = to.Dot(c.Way) < 0f ? -to : to; }
            if (left < 0.05f) { c.Route = null; c.Look = 0f; }
        }

        void Draw(Cart c, float dt)
        {
            if (c.Node == null)
            {
                if (cartMesh == null)
                {
                    var b = HoldMeshes.City(); HoldMeshes.RideCart(b); cartMesh = b.ToMesh();
                    b = HoldMeshes.City(); HoldMeshes.CartWheels(b); axleMesh = b.ToMesh();
                }
                MeshInstance3D Part(Mesh m, Vector3 at) => new() { Mesh = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                c.Node = new Node3D { Name = "Cart" };
                c.Node.AddChild(Part(cartMesh, Vector3.Zero));
                c.Node.AddChild(c.Front = Part(axleMesh, new Vector3(0f, 0.18f + HoldMeshes.CartWheel, -HoldMeshes.CartAxle)));
                c.Node.AddChild(c.Rear = Part(axleMesh, new Vector3(0f, 0.18f + HoldMeshes.CartWheel, HoldMeshes.CartAxle)));
                c.Node.AddChild(new OmniLight3D { Position = new Vector3(-0.2f, 0.95f, -1.9f), LightColor = Palette.Hex("#ffc27a"), LightEnergy = 0.5f, OmniRange = 4.5f, ShadowEnabled = false, LightSpecular = 0.3f, DistanceFadeEnabled = true, DistanceFadeBegin = 25f, DistanceFadeLength = 8f });
                c.Node.AddChild(c.Rumble = new AudioStreamPlayer3D { UnitSize = 5f, MaxDistance = 50f });
                below.AddChild(c.Node);
            }
            // (two at one spot, by the lift say, are one to look at)
            c.Node.Visible = c.Here && (c.Ridden || !carts.Values.Any(o => o != c && o.Here && o.Seen && (o.Ridden || o.Order < c.Order) && o.At.DistanceTo(c.At) < CartRoom - 0.3f));
            if (!c.Here) return;
            c.Node.Transform = CartAt(c.At, c.Way);
            float turn = c.Speed * dt / HoldMeshes.CartWheel;
            c.Front.RotateX(-turn); c.Rear.RotateX(-turn);
            bool rolls = c.Speed > 0.4f;
            if (SeaSound.Get(ref cartSound, MineSounds.RenderCart) is { } made && rolls != c.Rumble.Playing)
            {
                if (rolls) { c.Rumble.Stream ??= SeaSound.Looped(made); c.Rumble.Play(); } else c.Rumble.Stop();
            }
            if (rolls) { float k = Mathf.Clamp(c.Speed / RideSpeed, 0f, 1f); c.Rumble.VolumeDb = Mathf.LinearToDb(0.12f + 0.5f * k); c.Rumble.PitchScale = 0.75f + 0.4f * k; }
        }

        /// <summary>A cart at a point of the rails, looking along a way (the city's frame).</summary>
        static Transform3D CartAt(Vector3 at, Vector3 way)
        {
            var back = -way.Normalized();
            var side = Vector3.Up.Cross(back).Normalized();
            return new Transform3D(new Basis(side, back.Cross(side), back), at);
        }

        // ---------------------------------------------------------------- riding

        const float RideSpeed = 8.5f;
        MineWay ride;
        bool rideBack;
        float rideS, rideSpeed, rideIn;
        Vector3 rideWay = Vector3.Forward, rideFrom;
        /// <summary>Where one got into the cart (to ride back to), in which rock.</summary>
        Vector3 digAt;
        int digDay = -1;

        public string CartState => ride == null ? null : rideBack ? "to the dig" : "to the lift";

        bool MayRide => PlayerIn && Solid && ride == null && world.Mode == GameMode.Play && world.Player is { Fainted: false, ControlsEnabled: true, Carried: null, Riding: null, Spirit: null, HandsFull: false };
        bool Away(Vector3 here) => here.Z > MP.Z0 + 2f;
        bool HasDig => digDay == plan.Epoch;

        IEnumerable<PlayerAction> CartActions(GameWorld w)
        {
            if (ride != null) { yield return PlayerAction.Key(GameInput.Jump, Loc.T("Hop out of the cart"), ActionSlot.Context, 5) with { Short = Loc.T("Hop out") }; yield break; }
            if (!PlayerIn || w.Player.Carried != null) yield break;
            if (Away(Local(w.Player.GlobalPosition))) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Ride the cart back to the lift"), ActionSlot.Context, 40) with { Short = Loc.T("Cart to the lift") };
            else if (HasDig) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Ride the cart back to where you were digging"), ActionSlot.Context, 40) with { Short = Loc.T("Cart to your dig") };
        }

        void StepRails(float dt, Vector3 here)
        {
            if (ride == null) { if (GameInput.JustPressed(GameInput.Skip) && MayRide) HopIn(here); }
            else StepRide(dt);
            if (unseen) return;
            if (below.Visible || laidAnew) StepTrack(dt);
            StepCarts(dt);
        }

        void HopIn(Vector3 here)
        {
            bool back = !Away(here);
            if (back && !HasDig) return;
            var way = HomeFrom(back ? digAt : here);
            // (on a ledge, say: nobody is ever stuck)
            if (way == null) { if (!back) { Stand(1); world.Toast(Loc.T("No rails here to ride on. The dwarves haul you back to the lift.")); } return; }
            if (back) way = way.Back();
            else
            {
                digAt = here; digDay = plan.Epoch;
                // (into it where it stands, if that is at hand)
                if (carts.TryGetValue(world.Player, out var c) && c.Here && c.Route == null && c.At.DistanceTo(here) < 4f && HomeFrom(c.At) is { Length: > 3f } from && from.Length <= way.Length + 1f) way = from;
            }
            ride = way; rideBack = back; rideS = 0f; rideSpeed = 0f; rideIn = 0.45f; rideFrom = here;
            rideWay = (P(ride.At(0.4f)) - P(ride.At(0f))).Normalized();
            world.Player.Carried = _ => city * Seat();
            StepRide(0f);
        }

        /// <summary>Where the rider is (the city's frame): on the cushion, or on the way there in a hop.</summary>
        Vector3 Seat()
        {
            var at = CartAt(P(ride.At(rideS)), rideWay) * HoldMeshes.CartSeat + Vector3.Down * world.Player.Rig.SitDrop;
            if (rideIn <= 0f) return at;
            float t = 1f - rideIn / 0.45f;
            return rideFrom.Lerp(at, t) + Vector3.Up * (0.75f * Mathf.Sin(Mathf.Pi * t));
        }

        void StepRide(float dt)
        {
            var p = world.Player;
            if (p.Fainted || p.Riding != null || !PlayerIn && dt > 0f) { HopOut(); return; }
            if (rideIn > 0f) rideIn -= dt;
            else
            {
                float left = ride.Length - rideS;
                // (slower up a ramp, and into a bend)
                float steep = P(ride.At(rideS + 1f)).Y - P(ride.At(rideS)).Y, most = steep > 0.1f ? 5f : RideSpeed;
                Vector3 a = P(ride.At(rideS + 0.8f)) - P(ride.At(rideS)), b = P(ride.At(rideS + 2.2f)) - P(ride.At(rideS + 1.4f));
                if (a.LengthSquared() > 0.01f && b.LengthSquared() > 0.01f) most = Mathf.Min(most, Mathf.Lerp(3.2f, RideSpeed, Mathf.Clamp(a.Normalized().Dot(b.Normalized()) * 2f - 1f, 0f, 1f)));
                most = Mathf.Min(most, Mathf.Sqrt(2f * 4f * left) + 0.2f);
                rideSpeed = Mathf.MoveToward(rideSpeed, most, dt * (most < rideSpeed ? 9f : 4f));
                rideS += rideSpeed * dt;
                if (rideS >= ride.Length - 0.03f || GameInput.JustPressed(GameInput.Jump)) { HopOut(); return; }
            }
            var to = P(ride.At(rideS + 0.33f)) - P(ride.At(Mathf.Max(0f, rideS - 0.33f)));
            if (to.LengthSquared() > 1e-4f) rideWay = to.Normalized();
            var look = city.Basis * rideWay;
            float yaw = Mathf.Atan2(-look.X, -look.Z);
            p.GlobalPosition = city * Seat();
            p.Facing = rideIn > 0f ? Mathf.LerpAngle(p.Facing, yaw, 1f - Mathf.Exp(-dt * 12f)) : yaw;
            p.Rig.Rotation = new Vector3(0f, p.Facing, 0f);
            p.Rig.Pose = rideIn > 0.2f ? RigPose.Normal : RigPose.Sit;
            p.Rig.SitReach = CartReach;
            // (the view swings round behind it, unless one looks about)
            if (Clock - mouseAt > 1.5) world.Cam.Yaw = Mathf.LerpAngle(world.Cam.Yaw, yaw, 1f - Mathf.Exp(-dt * 2.2f));
        }

        /// <summary>Out of the cart, onto the floor beside it.</summary>
        void HopOut()
        {
            if (ride == null) return;
            var p = world.Player;
            var at = P(ride.At(rideS));
            ride = null;
            p.Carried = null;
            p.Velocity = Vector3.Zero;
            if (p.Rig.Pose == RigPose.Sit) p.Rig.Pose = RigPose.Normal;
            p.Rig.SitReach = 0.11f;
            if (PlayerIn && !p.Fainted) p.GlobalPosition = city * (at + Vector3.Up * 0.2f);
        }
    }
}
