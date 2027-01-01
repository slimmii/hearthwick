// A rowboat (BoatMeshes.cs; its numbers and its stroke: Model/Rowing.cs). Moored by the water, it bobs; E gets in, and
// the rower sits on the thwart facing the stern: W pulls (the boat goes bow first), S backs water, A / D turn, Shift
// rows long and hard, Ctrl gently. Each stroke surges it on and it glides between them; shallow water stops it (it
// runs aground), and so do docks, piers and other boats (it is a body on the creatures' layer, floating). Let go of
// the oars (T, or the guitar) and it drifts: down a river with the stream, on still water slowly round about. A river
// carries it while one rows (Rowing.Current: rowing against it is a walk, with it more than a run) or lets it drift;
// with the oars still the rower holds it where it is, and so they do with a fishing line out. Nobody in it, it stays put.
//
// The hands hold the handles where the stroke has them (the rig reaches them: CharacterRig.RowGrip) and each oar runs
// from the hand through its lock, so oar and hand never part. Unridden, the oars lie in the boat.
//
// In someone else's world it is moved the way a horse is: the game whose player rows it moves it, the others put
// their copy under that player (Puppet, from their state: Net/RemotePlayer.cs), and the authority sends where the
// unridden ones lie (Net/EntitySync.cs, NetTo).
using System;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Boats.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Player;
using Hearthwick.World;
using R = Hearthwick.Boats.Model.Rowing;

namespace Hearthwick.Boats
{
    public sealed partial class Boat : CharacterBody3D, IInteractable, IHeading
    {
        public int Index;
        public string Id => "boat" + Index;
        public Mooring Home;
        public float Yaw;
        public R.Motion Motion;
        public PlayerCharacter Rider { get; private set; }
        /// <summary>The rower has let go of the oars: it drifts (Drift), the oars shipped.</summary>
        public bool Drifting;
        /// <summary>Rowing as if keys were held, until AutoUntil (the boat_row MCP tool).</summary>
        public float AutoForward, AutoSteer;
        public bool AutoFast;
        public double AutoUntil;
        /// <summary>Rowed by another player (multiplayer): placed by their game's updates (PuppetTo), no will of its own.</summary>
        public bool Puppet;

        Node3D hull;
        readonly MeshInstance3D[] oars = new MeshInstance3D[2];
        CharacterRig puppetRig;
        NetFollow net;
        Vector3 drift, stream;
        float time, wakeIn, bob, heave;
        double homeAt = -10;

        public float Speed => Motion.Speed;
        public float Heading => Yaw;
        public float MoveSpeed => (Forward * Motion.Speed + drift + stream).Length();
        /// <summary>How fast it goes through the water (the wake, the splashes): not what the stream carries.</summary>
        float ThroughWater => Mathf.Abs(Motion.Speed) + drift.Length();
        public Vector3 Forward => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        /// <summary>Lying at its mooring (as the storm or a new game leaves it).</summary>
        public bool AtHome => Home != null && new Vector2(GlobalPosition.X - Home.At.X, GlobalPosition.Z - Home.At.Z).Length() < 0.8f;

        public static double Now => Time.GetTicksMsec() / 1000.0;

        public override void _Ready()
        {
            CollisionLayer = Terrain.LayerCreature;
            CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerProp | Terrain.LayerHidden | Terrain.LayerCreature;
            MotionMode = MotionModeEnum.Floating;
            WallMinSlideAngle = 0f;
            SafeMargin = 0.03f;
            // the hull with room for the rower over it (it does not go under a dock's deck or a pier)
            AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(R.Beam, 1.4f, R.HalfLen * 2f) }, Position = new Vector3(0, 0.46f, 0) });
            hull = new Node3D { Name = "Hull", Position = new Vector3(0, -R.Draft, 0) };
            AddChild(hull);
            var mi = BoatMeshes.Hull(Index).ToInstance("HullMesh");
            mi.VisibilityRangeEnd = 260f;
            hull.AddChild(mi);
            var oar = BoatMeshes.Oar(Index).ToMesh();
            for (int i = 0; i < 2; i++)
            {
                oars[i] = new MeshInstance3D { Name = i == 0 ? "OarPort" : "OarStarboard", Mesh = oar, VisibilityRangeEnd = 200f };
                AddChild(oars[i]);
            }
            DoorOpeners.Add(this);
            // (after the rigs: the oars follow the hands where the rigs put them this frame)
            ProcessPriority = 20;
            time = Index * 1.7f;
        }

        /// <summary>Puts it on the water at a place and yaw, still.</summary>
        public void Place(Vector3 at, float yaw)
        {
            Yaw = yaw;
            Rotation = new Vector3(0, Yaw, 0);
            GlobalPosition = at;
            Velocity = Vector3.Zero;
            Motion = default; drift = Vector3.Zero; stream = Vector3.Zero; Drifting = false;
            net.Has = false;
        }

        /// <summary>Back to its mooring (the storm took it, or the authority was asked to bring it).</summary>
        public void GoHome()
        {
            if (Home == null) return;
            Puppet = false; puppetRig = null;
            homeAt = Now;
            Place(new Vector3(Home.At.X, Home.Water, Home.At.Z), Home.Yaw);
        }

        // ---- interaction

        public Vector3 InteractPoint => GlobalPosition + Vector3.Up * 0.3f;
        public float InteractRadius => 2.9f;
        public string InteractPrompt => Loc.T("Get in the boat");
        public string InteractTitle => Loc.T("Rowboat");
        public string InteractVerb => Loc.T("Get in");
        public bool CanInteract(PlayerCharacter p) => Rider == null && p.Riding == null && !Puppet && !p.Fainted;
        public void Interact(PlayerCharacter p) => GameWorld.Current.Feature<BoatsFeature>()?.Board(this);

        public void SetRider(PlayerCharacter p)
        {
            if (Rider != null && Rider != p) Unhand(Rider.Rig);
            Rider = p;
            Motion = default; Drifting = false; drift = Vector3.Zero;
            // (what the authority last said about it is old now: it stays where the rower left it until it says more)
            net.Has = false;
        }

        static void Unhand(CharacterRig rig)
        {
            if (rig == null || !IsInstanceValid(rig)) return;
            rig.RowGripL = null; rig.RowGripR = null; rig.RowLean = 0f;
        }

        // ---- in someone else's world

        /// <summary>Unridden, in a game that follows: where the authority says it is.</summary>
        public void NetTo(Vector3 pos, float yaw, float speed) => net.Set(pos, yaw, speed);

        /// <summary>Another player rows it: under them, as their state has them (their seat and facing), at their effort.</summary>
        public void PuppetTo(Vector3 riderAt, float riderFacing, float speed, float effort, CharacterRig rig)
        {
            // (just sent home: their old state still has them in it for a moment)
            if (Now - homeAt < 2.5) return;
            Puppet = true; puppetRig = rig;
            Yaw = riderFacing - Mathf.Pi;
            Rotation = new Vector3(0, Yaw, 0);
            var seat = new Basis(Vector3.Up, Yaw) * new Vector3(0, R.SeatY - R.Draft + bob, R.SeatZ);
            GlobalPosition = riderAt + Vector3.Up * rig.SitDrop - seat;
            Velocity = Vector3.Zero;
            Motion.Speed = speed; Motion.Effort = effort; Motion.Turn = 0f;
        }

        public void Unpuppet()
        {
            if (puppetRig != null) Unhand(puppetRig);
            Puppet = false; puppetRig = null;
            net.Has = false;
        }

        // ---- going

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            time += dt;
            // bobbing on the water (less with somebody in it)
            float amp = Rider != null || Puppet ? 0.015f : 0.035f;
            // and riding the swell (World/Waves.cs: the waves the water shader draws), pitching and rolling with its slope
            var gp = GlobalPosition;
            var swell = Waves.At(gp.X, gp.Z, Terrain.WaveClock);
            var fw = Forward;
            float pitch = Mathf.Atan(swell.Dx * fw.X + swell.Dz * fw.Z) * 0.7f, roll = Mathf.Atan(swell.Dx * fw.Z - swell.Dz * fw.X) * 0.7f;
            bob = Mathf.Sin(time * 1.3f) * amp + swell.H;
            hull.Position = new Vector3(0, -R.Draft + bob, 0);
            heave = Mathf.Lerp(heave, Motion.Effort != 0f ? R.Push(Motion.Phase) * Mathf.Abs(Motion.Effort) : 0f, 1f - Mathf.Exp(-dt * 6f));
            hull.Rotation = new Vector3(Mathf.Sin(time * 0.9f + Index) * amp + heave * 0.02f + pitch, 0, Mathf.Sin(time * 1.1f + 1f + Index) * amp * 1.3f - Motion.Turn * 0.03f + roll);
            if (Puppet) return;
            if (SharedWorld.Follower && Rider == null) { FollowNet(dt); return; }

            var w = GameWorld.Current;
            float fwd = 0f, steer = 0f; bool fast = false, slow = false;
            if (Rider != null && w != null && w.Mode == GameMode.Play && !GameInput.Typing && Rider.ControlsEnabled && !Rider.Fainted)
            {
                fwd = Input.GetActionStrength(Names.Of(GameInput.Forward)) - Input.GetActionStrength(Names.Of(GameInput.Back));
                steer = Input.GetActionStrength(Names.Of(GameInput.Right)) - Input.GetActionStrength(Names.Of(GameInput.Left));
                fast = Input.IsActionPressed(Names.Of(GameInput.Sprint));
                slow = Input.IsActionPressed(Names.Of(GameInput.Walk));
                // (an MCP tool rowing for a while: boat_row)
                if (Now < AutoUntil) { fwd = AutoForward; steer = AutoSteer; fast = AutoFast; slow = false; }
                // taking the oars again ends the drift (and the tune)
                if (Drifting && (Mathf.Abs(fwd) > 0.1f || Mathf.Abs(steer) > 0.1f)) { Drifting = false; Rider.Strumming = false; }
            }
            R.Step(ref Motion, fwd, steer, fast, slow, Rider?.Hindered ?? 0f, dt, Rider?.Fed(Cooking.Model.Boost.Arms) ?? 0f);
            Yaw += Motion.Turn * dt;
            if (Drifting) Drift(w, dt);
            else drift = drift.Lerp(Vector3.Zero, 1f - Mathf.Exp(-dt * 0.8f));
            Rotation = new Vector3(0, Yaw, 0);
            // the river's current: only while someone rows or lets it drift. With the oars still (resting, fishing) the
            // rower holds it where it is, and a boat left alone is tied up or pulled in. Let go, it glides to a stop.
            var want = Vector3.Zero;
            bool rowing = Mathf.Abs(fwd) > 0.1f || Mathf.Abs(steer) > 0.1f || Mathf.Abs(Motion.Effort) > 0.05f;
            if (Rider != null && Rider.Rig.Hold == RigHold.None && (Drifting || rowing))
            {
                var (cx, cz) = R.Current(GlobalPosition.X, GlobalPosition.Z);
                want = new Vector3(cx, 0, cz);
            }
            stream = stream.Lerp(want, 1f - Mathf.Exp(-dt * (want == Vector3.Zero ? 0.6f : 1.2f)));

            var before = GlobalPosition;
            var v = Forward * Motion.Speed + drift + stream;
            // running aground: shallow water ahead (at the bow, and either side of it) stops it with a bump
            if (w != null && v.LengthSquared() > 1e-4f)
            {
                var dir = v.Normalized();
                var side = new Vector3(-dir.Z, 0, dir.X);
                float reach = Mathf.Abs(dir.Dot(Forward)) * (R.HalfLen + 0.35f) + Mathf.Abs(dir.Dot(new Vector3(-Forward.Z, 0, Forward.X))) * (R.Beam * 0.5f + 0.3f);
                bool stuck = false;
                foreach (float s in new[] { 0f, -0.35f, 0.35f })
                    if (!Floats(w, before + dir * reach + side * s, before.Y)) { stuck = true; break; }
                if (stuck)
                {
                    if (dir.Dot(Forward * Mathf.Sign(Motion.Speed == 0 ? 1 : Motion.Speed)) > 0.3f) Motion.Speed = -Motion.Speed * 0.15f;
                    drift = -drift * 0.3f;
                    // (the stream does not push it up the bank: what of it goes on into the shallows is lost)
                    if (stream.Dot(dir) > 0f) stream -= dir * stream.Dot(dir);
                    v = Forward * Motion.Speed + drift + stream;
                    if (Drifting) Yaw += dt * 0.6f;        // (adrift, it swings round off the bank)
                }
            }
            Velocity = v;
            MoveAndSlide();
            if (GetSlideCollisionCount() > 0) { float k = 1f - Mathf.Min(1f, dt * 3f); Motion.Speed *= k; drift *= k; stream *= k; }
            var p = GlobalPosition;
            if (w != null)
            {
                // on the water's surface; never pushed up onto the bank
                float water = w.Terrain.WaterAt(p.X, p.Z);
                if (float.IsNaN(water) || water - w.Terrain.HeightAt(p) < R.Draft + 0.05f) { p = before; Motion.Speed = 0f; drift = Vector3.Zero; stream = Vector3.Zero; }
                else p.Y = water;
                // (the world's edge: no boat leaves it either)
                const float m = WorldLayout.EdgeMargin;
                p.X = Math.Clamp(p.X, -WorldLayout.HalfSize + m, WorldLayout.HalfSize - m);
                p.Z = Math.Clamp(p.Z, WorldLayout.MinZ + m, WorldLayout.MaxZ - m);
                GlobalPosition = p;
                Wake(w, dt);
            }
            Seat();
        }

        /// <summary>Could the hull float at q (deep enough, on the same water: not over a weir)?</summary>
        static bool Floats(GameWorld w, Vector3 q, float level)
        {
            float water = w.Terrain.WaterAt(q.X, q.Z);
            return !float.IsNaN(water) && water - w.Terrain.HeightAt(q) >= R.MinDepth && Mathf.Abs(water - level) < 0.45f;
        }

        /// <summary>Adrift: on a river the stream carries it (stream) and it turns to lie along it; on still water a breath
        /// of wind takes it slowly round about.</summary>
        void Drift(GameWorld w, float dt)
        {
            var (cx, cz) = R.Current(GlobalPosition.X, GlobalPosition.Z);
            var want = Vector3.Zero;
            if (cx * cx + cz * cz > 0.04f)
            {
                // lying along the stream, bow or stern first, whichever is nearer
                float yawTo = Mathf.Atan2(-cx, -cz);
                if (Mathf.Abs(Mathf.AngleDifference(Yaw, yawTo)) > Mathf.Pi * 0.5f) yawTo += Mathf.Pi;
                Yaw = Mathf.LerpAngle(Yaw, yawTo, 1f - Mathf.Exp(-dt * 0.2f));
            }
            else
            {
                float a = time * 0.013f + Index * 2.1f + Mathf.Sin(time * 0.05f) * 1.5f;
                want = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.16f;
                Yaw += Mathf.Sin(time * 0.07f + Index) * 0.04f * dt;
            }
            drift = drift.Lerp(want, 1f - Mathf.Exp(-dt * 0.3f));
        }

        void FollowNet(float dt)
        {
            var (pos, yaw) = net.Step(GlobalPosition, Yaw, dt);
            GlobalPosition = pos;
            Yaw = yaw;
            Motion.Speed = net.Speed;
            Rotation = new Vector3(0, Yaw, 0);
            Velocity = Vector3.Zero;
        }

        /// <summary>The rower on the thwart, facing the stern.</summary>
        void Seat()
        {
            if (Rider == null) return;
            var seat = GlobalTransform * new Vector3(0, R.SeatY - R.Draft + bob, R.SeatZ);
            Rider.GlobalPosition = seat + Vector3.Down * Rider.Rig.SitDrop;
            Rider.Facing = Yaw + Mathf.Pi;
            Rider.Rig.Rotation = new Vector3(0, Rider.Facing, 0);
            Rider.Rig.RideBounce = Drifting ? 0f : Mathf.Clamp(Mathf.Abs(Motion.Effort), 0f, 1f);
            Rider.Rig.Speed = 0f;
            Rider.Rig.SitReach = 0.14f;
            Rider.Rig.Pose = Rider.Strumming ? RigPose.Guitar : RigPose.Row;
        }

        /// <summary>Rings off the bow as it goes, and where the blades bite.</summary>
        void Wake(GameWorld w, float dt)
        {
            var fx = w.Feature<WaterFx>();
            if (fx == null) return;
            float sp = ThroughWater;
            wakeIn -= dt;
            if (sp > 0.35f && wakeIn <= 0f)
            {
                wakeIn = Mathf.Lerp(0.5f, 0.18f, Mathf.Clamp(sp / R.Fast, 0f, 1f));
                var bow = GlobalTransform * new Vector3(0, 0, -R.HalfLen * Mathf.Sign(Motion.Speed == 0 ? 1 : Motion.Speed));
                fx.Ripple(new Vector3(bow.X, GlobalPosition.Y, bow.Z), 0.1f, 0.5f + sp * 0.25f, 1.4f, 0.35f + 0.1f * sp);
            }
        }

        // ---- the oars

        float lastPhase;

        public override void _Process(double delta)
        {
            float dt = (float)Math.Min(delta, 0.05);
            CharacterRig rig = Rider?.Rig ?? (Puppet && puppetRig != null && IsInstanceValid(puppetRig) ? puppetRig : null);
            if (Puppet) R.Advance(ref Motion, dt);
            if (rig == null && Art.PlainMeshes.Unseen) { lastPhase = Motion.Phase; return; }
            bool rowing = rig != null && rig.Pose == RigPose.Row && rig.Hold == RigHold.None && !Drifting;
            var hx = hull.GlobalTransform;
            // a stroke's catch: the blades go in with a splash
            if (rowing && Mathf.Abs(Motion.Effort) > 0.3f && Motion.Phase < lastPhase && GameWorld.Current?.Feature<WaterFx>() is WaterFx fx)
                foreach (int s in new[] { -1, 1 })
                {
                    var (sw, dip, _) = R.Stroke(0.02f, Motion.Effort);
                    var d = R.OarDir(s, sw, dip);
                    var tip = hx * new Vector3(s * R.LockX + d.X * (R.Oar - R.Inboard), R.LockY + d.Y * (R.Oar - R.Inboard), R.LockZ + d.Z * (R.Oar - R.Inboard));
                    fx.Ripple(new Vector3(tip.X, GlobalPosition.Y, tip.Z), 0.05f, 0.45f, 1.1f, 0.45f);
                }
            lastPhase = Motion.Phase;
            float pull = 0f;
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                if (rig == null || Drifting || (rig.Pose != RigPose.Row && rig.Pose != RigPose.Guitar))
                {
                    // nobody rowing: the oars lie in the boat, along it
                    var handle = new Vector3(side * 0.3f, 0.42f, 1.05f);
                    var tipAt = new Vector3(side * 0.2f, 0.5f, 1.05f - R.Oar);
                    oars[i].GlobalTransform = OarXf(hx * handle, (hx.Basis * (tipAt - handle)).Normalized(), 1f);
                    continue;
                }
                float sweep, dipA, feather;
                if (rowing) (sweep, dipA, feather) = R.Stroke(Motion.Phase, Motion.Effort);
                else (sweep, dipA, feather) = (-0.85f, R.DipRest * 0.6f, 1f);   // (trailing alongside: fishing)
                var h = R.Handle(side, sweep, dipA);
                var handleW = hx * new Vector3(h.X, h.Y, h.Z);
                var lockW = hx * new Vector3(side * R.LockX, R.LockY, R.LockZ);
                if (rowing)
                {
                    // the hands go to the handles; the oar runs from the hand (where it really is) through the lock
                    var local = rig.GlobalTransform.AffineInverse() * handleW;
                    if (side < 0) rig.RowGripL = local; else rig.RowGripR = local;
                    var hand = rig.HandPosition(side);
                    if (hand.DistanceTo(handleW) < 0.12f) handleW = hand;
                    float u = Motion.Phase;
                    pull = u < 0.5f ? Mathf.SmoothStep(0f, 1f, u / 0.5f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.5f);
                }
                oars[i].GlobalTransform = OarXf(handleW, (lockW - handleW).Normalized(), feather);
            }
            if (rig != null)
            {
                if (!rowing) { rig.RowGripL = null; rig.RowGripR = null; }
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Abs(Motion.Effort) / 0.4f);
                float lean = rowing ? Mathf.Lerp(-0.32f, 0.16f, pull) * w + 0.04f * (1f - w) : Drifting ? 0.22f : 0.04f;
                rig.RowLean = Mathf.Lerp(rig.RowLean, lean, 1f - Mathf.Exp(-dt * 10f));
            }
        }

        /// <summary>An oar with its handle at `handle` running along `dir`, its blade upright (feather 0) or flat (1).</summary>
        static Transform3D OarXf(Vector3 handle, Vector3 dir, float feather)
        {
            var x = dir;
            var y = x.Cross(Vector3.Up);
            if (y.LengthSquared() < 1e-6f) y = Vector3.Forward;
            y = y.Normalized();
            var z = x.Cross(y);
            var basis = new Basis(x, y, z);
            basis = new Basis(x, feather * Mathf.Pi * 0.5f) * basis;
            return new Transform3D(basis, handle);
        }

        public JsonObject ToJson() => new()
        {
            ["pos"] = new JsonArray(GlobalPosition.X, GlobalPosition.Y, GlobalPosition.Z), ["yaw"] = Yaw,
        };
    }
}
