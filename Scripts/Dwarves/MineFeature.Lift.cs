// The mine's lift: a cage on chains, down a shaft from the yard to the station. The lever in the cage (E) sends it to the other end, a
// bell at either end calls it. Every game runs it by itself from the word that it goes (`mine_lift`), by the same clockwork
// (MinePlan.Ease over RunTime), so nothing is sent on the way: whoever stands in the cage as it leaves is carried (PlayerCharacter.
// Carried), other players' copies stand on the floor of ours. Gates come down before the shaft while the cage is away.
// Seen from outside while one rides: the shaft's walls face inward, so the camera looks through the near one.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Art;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Player;
using Hearthwick.SeaLife;
using Hearthwick.World;
using MP = Hearthwick.Dwarves.Model.MinePlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class MineFeature
    {
        /// <summary>The gates close before the cage moves off.</summary>
        const float Shut = 0.7f;
        /// <summary>Which end it stands at (0 up, 1 down), where it is going, how long since it was sent.</summary>
        int liftAt, liftTo;
        float liftT;
        public bool Running => liftAt != liftTo;
        public string LiftState => Running ? liftTo == 1 ? "going down" : "going up" : liftAt == 0 ? "up" : "down";
        /// <summary>The cage's floor (the city's frame).</summary>
        float CageY
        {
            get
            {
                float k = !Running ? 0f : MP.Ease((liftT - Shut) / MP.RunTime);
                return Mathf.Lerp(liftAt == 0 ? 0.02f : MP.StationY + 0.02f, liftTo == 0 ? 0.02f : MP.StationY + 0.02f, k);
            }
        }

        Node3D cage, wheels, lever, chains;
        readonly Node3D[] gates = new Node3D[2];
        readonly CollisionShape3D[] bars = new CollisionShape3D[2];
        readonly float[] raised = { 1f, 1f };
        StaticBody3D cageBody;
        Node3D cut;
        bool riding;
        AudioStreamPlayer3D rumble, ding;
        static Task<AudioStreamWav> liftSound, bellSound;

        /// <summary>In the cage as it stands or hangs now?</summary>
        bool InCage(Vector3 p) => Mathf.Abs(p.X - MP.LiftX) < HoldMeshes.CageHalf + 0.05f && Mathf.Abs(p.Z - MP.LiftZ) < HoldMeshes.CageHalf + 0.05f && Mathf.Abs(p.Y - CageY) < 1.6f;

        /// <summary>The height of the cage's floor under somebody in the lift on its way (Net/RemotePlayer.cs), else null.</summary>
        public static float? FloorOfLift(Vector3 at)
        {
            if (current is not { Running: true } m) return null;
            var p = m.Local(at);
            if (p.Y > 2f || !m.Between(p)) return null;
            p.Y = m.CageY;
            return (m.city * p).Y;
        }
        bool Between(Vector3 p) => Mathf.Abs(p.X - MP.LiftX) < HoldMeshes.CageHalf && Mathf.Abs(p.Z - MP.LiftZ) < HoldMeshes.CageHalf;

        void BuildLift()
        {
            var turned = new Basis(Vector3.Up, Mathf.Pi);
            Node3D Of(Action<MeshBuilder> shape, Node3D to, Transform3D at, string name)
            {
                var n = new Node3D { Name = name, Transform = at };
                if (!unseen)
                {
                    var m = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                    n.AddChild(m);
                    ahead.Add(new() { Shape = shape, To = mesh => m.Mesh = mesh });
                }
                to.AddChild(n);
                return n;
            }
            cage = Of(HoldMeshes.Cage, yard, new Transform3D(turned, new Vector3(MP.LiftX, 0f, MP.LiftZ)), "Cage");
            lever = Of(HoldMeshes.LeverArm, cage, new Transform3D(Basis.Identity, HoldMeshes.CageLever), "Lever");
            chains = Of(HoldMeshes.Chains, yard, new Transform3D(Basis.Identity, new Vector3(MP.LiftX, 0f, MP.LiftZ)), "Chains");
            wheels = Of(HoldMeshes.LiftWheels, yard, new Transform3D(turned, new Vector3(MP.LiftX, HoldMeshes.WindY, MP.LiftZ)), "Wheels");
            cut = Of(HoldMeshes.Cut, yard, Transform3D.Identity, "Cut"); cut.Visible = false;
            if (!unseen) cage.AddChild(new OmniLight3D { Position = new Vector3(0f, 2.2f, 0f), LightColor = Palette.Hex("#ffc27a"), LightEnergy = 1.5f, OmniRange = 7f, ShadowEnabled = false, LightSpecular = 0.4f });
            cageBody = new StaticBody3D { Name = "CageBody", CollisionLayer = Terrain.LayerProp, CollisionMask = 0 };
            // (its faces are made with the shaft's: MakeSolid)
            cageBody.AddChild(cageShape = new CollisionShape3D { Transform = new Transform3D(turned, Vector3.Zero) });
            AddChild(cageBody);
            for (int end = 0; end < 2; end++)
            {
                float y = end == 0 ? 0f : MP.StationY, z = MP.LiftZ + MP.ShaftHalf + 0.23f;
                gates[end] = Of(HoldMeshes.ShaftGate, yard, new Transform3D(turned, new Vector3(MP.LiftX, y, z)), "Gate" + end);
                var body = new StaticBody3D { Name = "Bars" + end, CollisionLayer = Terrain.LayerProp, CollisionMask = 0, Transform = city * new Transform3D(Basis.Identity, new Vector3(MP.LiftX, y + 1.4f, z)) };
                body.AddChild(bars[end] = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f * MP.ShaftHalf, 2.8f, 0.2f) }, Disabled = true });
                AddChild(body);
                var foot = new Vector3(MP.LiftX - MP.ShaftHalf - 1.15f, y + 0.02f, z + 1.35f);
                Of(HoldMeshes.CallBell, yard, new Transform3D(turned, foot), "Bell" + end);
                var post = new StaticBody3D { Name = "Post" + end, CollisionLayer = Terrain.LayerProp, CollisionMask = 0, Transform = city * new Transform3D(Basis.Identity, foot + Vector3.Up * 0.5f) };
                post.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.2f, Height = 1f } });
                AddChild(post);
                world.Interactables.Add(new Bell(this, end, city * (foot + Vector3.Up)));
            }
            world.Interactables.Add(new Handle(this));
            if (!unseen)
            {
                AudioStreamPlayer3D Player(string name) => new() { Name = name, UnitSize = 7f, MaxDistance = 90f, Position = new Vector3(0f, 1.5f, 0f) };
                cage.AddChild(rumble = Player("Rumble")); yard.AddChild(ding = Player("Ding"));
            }
            if (!unseen)
            {
                ahead.Add(new() { Shape = HoldMeshes.RideCart, To = m => cartMesh ??= m });
                ahead.Add(new() { Shape = b => HoldMeshes.CartWheels(b), To = m => axleMesh ??= m });
                ahead.Add(new() { Shape = b => HoldMeshes.Pickaxe(b), To = m => pickMesh ??= m });
            }
            PlaceLift(0f);
        }

        // ---- on its way

        /// <summary>Somebody pulls the lever or rings the bell: the lift goes to an end. Null, or why not (English).</summary>
        public string Call(int to)
        {
            if (Running) return Loc.N("The lift is on its way.");
            if (liftAt == to) return Loc.N("The lift is here already.");
            if (!Solid) return Loc.N("The winch is still being oiled. A moment.");
            if (!SharedWorld.Ask("mine_lift", to == 1 ? "1" : "0")) Send(to);
            return null;
        }

        /// <summary>The game that keeps the shared world lets it go.</summary>
        void Send(int to)
        {
            if (SharedWorld.Follower || Running || liftAt == to) return;
            SharedWorld.Tell(null, "mine_lift", to + " 0");
            Run(to);
        }

        void Run(int to)
        {
            if (Running) PutLift(liftTo, liftTo, 0f);
            if (liftAt == to) return;
            liftTo = to; liftT = 0f;
            bool local = !SharedWorld.LocalAbsent && world.Player.Riding == null && !world.Player.Fainted && InCage(Local(world.Player.GlobalPosition));
            if (local) Board(true);
        }

        /// <summary>It is there and there, so long under way.</summary>
        void PutLift(int at, int to, float gone)
        {
            Board(false);
            liftAt = Math.Clamp(at, 0, 1); liftTo = Math.Clamp(to, 0, 1); liftT = gone;
            if (cage != null) PlaceLift(0f);
        }

        void Board(bool on)
        {
            if (riding == on) return;
            riding = on;
            halls.Riding = on;
            world.Player.Carried = on ? Stood : null;
            // (nobody's feet are on it on the way, and the camera sees through it)
            if (shaftBody != null) foreach (var p in parts) if (p.Body != null) p.Body.CollisionLayer = on ? Terrain.LayerHidden : Terrain.LayerWorld;
        }

        /// <summary>Where a rider would walk to, put on the cage's floor between its sides.</summary>
        Vector3 Stood(Vector3 at)
        {
            const float r = HoldMeshes.CageHalf - 0.36f;
            var p = Local(at);
            return city * new Vector3(Mathf.Clamp(p.X, MP.LiftX - r, MP.LiftX + r), CageY, Mathf.Clamp(p.Z, MP.LiftZ - r, MP.LiftZ + r));
        }

        void StepLift(float dt)
        {
            if (Running)
            {
                liftT += dt;
                if (liftT >= Shut + MP.RunTime)
                {
                    liftAt = liftTo; liftT = 0f;
                    if (riding) { world.Player.GlobalPosition = Stood(world.Player.GlobalPosition) + Vector3.Up * 0.02f; Board(false); if (liftAt == 1) Arrived(); }
                }
                else if (riding)
                {
                    if (world.Player.Fainted || world.Player.Riding != null) Board(false);
                    else world.Player.GlobalPosition = Stood(world.Player.GlobalPosition);
                }
            }
            if (cage != null) PlaceLift(dt);
            if (cut == null) return;
            // (the camera follows from out in the rock: what is there is a cut through the mountain, behind the shaft)
            var eye = Local(world.Cam?.Camera?.GlobalPosition ?? Vector3.Zero) - new Vector3(MP.LiftX, 0f, MP.LiftZ);
            eye.Y = 0f;
            bool outside = riding && eye.LengthSquared() > 1f;
            if (cut.Visible != outside) cut.Visible = outside;
            if (!outside) return;
            eye = eye.Normalized();
            float far = MP.ShaftHalf * (Mathf.Abs(eye.X) + Mathf.Abs(eye.Z)) + 0.55f;
            cut.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-eye.X, -eye.Z)), new Vector3(MP.LiftX, 0f, MP.LiftZ) - eye * far);
        }

        void PlaceLift(float dt)
        {
            float y = CageY;
            cage.Position = new Vector3(MP.LiftX, y, MP.LiftZ);
            chains.Position = new Vector3(MP.LiftX, y + 3.3f, MP.LiftZ);
            chains.Scale = new Vector3(1f, Mathf.Max(0.1f, HoldMeshes.WindY - y - 3.3f), 1f);
            wheels.Rotation = new Vector3(y / HoldMeshes.WindR, Mathf.Pi, 0f);
            float pull = Running ? liftTo == 1 ? 0.55f : -0.55f : liftAt == 1 ? 0.55f : -0.55f;
            lever.Rotation = new Vector3(dt <= 0f ? pull : Mathf.MoveToward(lever.Rotation.X, pull, dt * 4f), 0f, 0f);
            // (what one bumps into of it is there while it stands)
            uint layer = Running ? 0u : Terrain.LayerProp;
            if (cageBody.CollisionLayer != layer) cageBody.CollisionLayer = layer;
            if (!Running) cageBody.Transform = city * new Transform3D(Basis.Identity, cage.Position);
            for (int end = 0; end < 2; end++)
            {
                bool open = !Running && liftAt == end;
                raised[end] = dt <= 0f ? open ? 1f : 0f : Mathf.MoveToward(raised[end], open ? 1f : 0f, dt / Shut);
                gates[end].Position = gates[end].Position with { Y = (end == 0 ? 0f : MP.StationY) + Mathf.SmoothStep(0f, 1f, raised[end]) * (end == 0 ? 2.45f : 2.9f) };
                bool off = open || riding;
                if (bars[end].Disabled != off) bars[end].Disabled = off;
            }
            if (rumble == null) return;
            bool on = Running && liftT > Shut * 0.6f && halls.PlayerIn;
            if (on && !rumble.Playing && SeaSound.Get(ref liftSound, MineSounds.RenderLift) is { } made) { rumble.Stream ??= SeaSound.Looped(made); rumble.Play(); }
            else if (!on && rumble.Playing) rumble.Stop();
            if (on) rumble.VolumeDb = Mathf.LinearToDb(0.25f + 0.55f * Mathf.Sin(Mathf.Pi * Mathf.Clamp((liftT - Shut) / MP.RunTime, 0f, 1f)));
            if (halls.PlayerIn) SeaSound.Get(ref bellSound, MineSounds.RenderBell);
        }

        /// <summary>The bell, from there (the city's frame).</summary>
        void Chime(Vector3 from)
        {
            if (ding == null || SeaSound.Get(ref bellSound, MineSounds.RenderBell) is not { } made) return;
            ding.Stream = made;
            ding.Position = from;
            ding.Play();
        }

        void Ring(int end)
        {
            Chime(new Vector3(MP.LiftX, (end == 0 ? 0f : MP.StationY) + 1.5f, MP.LiftZ + 3f));
            if (Call(end == 0 ? 0 : 1) is string why) world.Toast(Loc.T(why));
        }

        /// <summary>The post with a bell at either end.</summary>
        sealed class Bell : IInteractable
        {
            readonly MineFeature mine; readonly int end; readonly Vector3 at;
            public Bell(MineFeature m, int e, Vector3 p) { mine = m; end = e; at = p; }
            public Vector3 InteractPoint => at;
            public float InteractRadius => 1.9f;
            public string InteractPrompt => Loc.T("Ring for the lift");
            public string InteractTitle => Loc.T("The lift");
            public string InteractVerb => Loc.T("Ring for it");
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !mine.Running && mine.liftAt != end;
            public void Interact(PlayerCharacter p) => mine.Ring(end);
        }

        /// <summary>The lever in the cage.</summary>
        sealed class Handle : IInteractable
        {
            readonly MineFeature mine;
            public Handle(MineFeature m) => mine = m;
            Vector3 P => mine.cage.GlobalTransform * HoldMeshes.CageLever;
            public Vector3 InteractPoint => P;
            public float InteractRadius => 3.2f;
            public Vector3 MarkerPoint => P + Vector3.Up * 0.9f;
            public string InteractPrompt => mine.liftAt == 0 ? Loc.T("Take the lift down into the mine") : Loc.T("Take the lift up to the city");
            public string InteractTitle => Loc.T("The lift");
            public string InteractVerb => mine.liftAt == 0 ? Loc.T("Go down") : Loc.T("Go up");
            public bool CanInteract(PlayerCharacter p) => p.Riding == null && !mine.Running && mine.InCage(mine.Local(p.GlobalPosition));
            public void Interact(PlayerCharacter p) => mine.Pull();
        }

        /// <summary>The player pulls the lever. Nobody goes down without a pickaxe.</summary>
        string Pull()
        {
            if (liftAt == 0 && !HasPick) { Refuse(); return "Gruvar lets nobody down without a pickaxe: Tinna, the toolsmith, makes them, at the forge beside the lift"; }
            string why = liftAt == 0 && Closing ? Loc.N("The mountain is closing. Give it a moment, then go down.") : Call(1 - liftAt);
            if (why == null) return null;
            world.Toast(Loc.T(why));
            return why;
        }
    }
}
