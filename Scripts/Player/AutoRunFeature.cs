// Going on by oneself: a key (` , the one left of the 1) and the player runs on without the forward key held, or rides on. On a road
// they follow it (Model/RoadNet.cs, RoadRoute.cs): round its bends, over its bridges, round the well on a plaza and on into the road
// that goes on at its end; off the roads they go the way the forward key would take them. Left and right steer as ever; just before a
// place where another road goes off to that side, one press takes it (the bar says which). Sprint, pressed once, goes faster till it is
// pressed again. It ends with the key, with forward or back pressed anew, at the end of the road, up against something, and with
// whatever else one begins (a page, a seat, a ladder, getting on or off a horse).
//
// Nothing of it is sent or saved: it only stands in for the keys. The player asks it on foot and afloat (PlayerCharacter.cs), a
// horse for its rider (Horses/Horse.cs).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Player.Model;
using Hearthwick.World;

namespace Hearthwick.Player
{
    [GameFeature("auto_run", 315)]
    public sealed partial class AutoRunFeature : Node, IGameFeature, IActionSource, IMcpState
    {
        public const string Action = "auto_run";

        /// <summary>They go on by themselves now.</summary>
        public bool On { get; private set; }
        /// <summary>At a sprint (a gallop).</summary>
        public bool Fast { get; private set; }

        GameWorld world;
        RoadNet net;
        RoadRoute way;
        /// <summary>What they were on when it began: another horse, or none, ends it.</summary>
        Node3D mount;
        bool forwardWas, backWas, sprintWas;
        /// <summary>The side key that took a turning steers nothing until it is let go (-1 left, 1 right).</summary>
        int spent;
        int sideWas;
        /// <summary>Just begun, or just steered by hand: they mean the road they are on, also when they do not look quite along it.</summary>
        bool meant;
        float lookIn;           // s till the next look for a road
        // getting on: where they were a moment ago, and for how long they have got nowhere; then they try it a little aside
        Vector3 markAt; float markT, stuckT, aside, asideT;

        const float Mark = 0.5f, GaveUp = 4f, AsideBy = 1.3f, AsideFor = 2.5f;

        public void Init(GameWorld w)
        {
            world = w;
            GameInput.Define(Action, Key.Quoteleft);
            net = new RoadNet(w.Terrain.HF);
            w.Player.Auto = this;
        }

        public void NewGame() => Stop();
        public void Load(JsonNode data) => Stop();

        // ---- on and off

        /// <summary>Why they cannot go on by themselves now (null: they can).</summary>
        bool Able(PlayerCharacter p) =>
            world.Mode == GameMode.Play && p.ControlsEnabled && !p.Fainted && p.Spirit == null && p.Riding is null or Horse
            && p.Seated == null && p.OnLadder == null && !p.OnCliff && !p.Climbing && !p.Gliding && p.Carried == null;

        public void Begin()
        {
            var p = world.Player;
            if (!Able(p)) return;
            On = true; way = null; meant = true; lookIn = 0f; spent = 0; sideWas = 0;
            mount = p.Riding;
            Fast = Down(GameInput.Sprint);
            forwardWas = Down(GameInput.Forward); backWas = Down(GameInput.Back); sprintWas = Fast;
            markAt = p.Here; markT = stuckT = aside = asideT = 0f;
        }

        public void Stop() { On = false; way = null; Fast = false; }

        static bool Down(string action) => !GameInput.Typing && Input.IsActionPressed(Names.Of(action));

        public void Tick(double dt)
        {
            if (GameInput.JustPressed(Action)) { if (On) Stop(); else Begin(); }
            if (!On) return;
            var p = world.Player;
            if (!Able(p) || p.Riding != mount) { Stop(); return; }
            // forward pressed anew takes over, back stops; held since before it began neither says anything
            bool forward = Down(GameInput.Forward), back = Down(GameInput.Back), sprint = Down(GameInput.Sprint);
            if (forward && !forwardWas || back && !backWas) { Stop(); return; }
            if (sprint && !sprintWas) Fast = !Fast;
            forwardWas = forward; backWas = back; sprintWas = sprint;
        }

        // ---- the way

        /// <summary>One step of going along: where to head on the road, or null where there is none to follow (or they steer by hand:
        /// `side`, the left and right keys, is then theirs).</summary>
        Vector3? Along(Vector3 at, float yaw, float speed, bool horse, ref float side, float dt)
        {
            int press = side > 0.4f ? 1 : side < -0.4f ? -1 : 0;
            if (press != spent) spent = 0;
            var here = new P2(at.X, at.Z);
            if (way != null && !way.Follow(here)) way = null;
            // a press just before a turning takes it
            if (press != 0 && press != sideWas && way != null && Turning(press, horse, speed) is { } fork)
            {
                way.Take(fork, press);
                spent = press;
            }
            sideWas = press;
            if (spent != 0) side = 0f;
            if (Mathf.Abs(side) > 0.1f) { way = null; meant = true; lookIn = 0f; return null; }
            if (way == null && (lookIn -= dt) <= 0f)
            {
                lookIn = 0.2f;
                way = RoadRoute.From(net, here, new P2(-Mathf.Sin(yaw), -Mathf.Cos(yaw)), meant ? RoadRoute.FaceIt : RoadRoute.DriftOnto);
                meant = false;
            }
            if (way == null) return null;
            if (way.Left < (horse ? 3f : 1.5f)) { Stop(); return null; }
            var to = way.Target(AutoPace.Look(horse, speed), aside);
            return new Vector3(to.X, at.Y, to.Z);
        }

        /// <summary>The turning a press of left or right takes now: some three seconds off at most.</summary>
        RoadRoute.Fork Turning(int side, bool horse, float speed) => way?.Next(side, Mathf.Clamp(speed * 3f, 15f, 40f));

        /// <summary>Whether they get on: a little aside if not, now on the right, now on the left; after a while they give up.</summary>
        void Watch(Vector3 at, float dt)
        {
            if ((asideT -= dt) <= 0f && stuckT <= 0f) aside = 0f;
            if ((markT += dt) < Mark) return;
            markT = 0f;
            bool on = new Vector2(at.X - markAt.X, at.Z - markAt.Z).Length() > 0.3f;
            markAt = at;
            if (on) { stuckT = 0f; return; }
            stuckT += Mark;
            if (stuckT >= GaveUp) { Stop(); return; }
            if (stuckT >= Mark * 2f) { aside = aside > 0f ? -AsideBy : AsideBy; asideT = AsideFor; }
        }

        /// <summary>On foot or afloat: the way they want to go (level, at most 1 long). `keys` are the keys held (x to the right, y back).</summary>
        public Vector3 Walk(PlayerCharacter p, Vector2 keys, float dt)
        {
            Watch(p.GlobalPosition, dt);
            float side = keys.X;
            var cam = world.Cam;
            // (under water they swim where they look)
            if (On && !p.Swimming && Along(p.GlobalPosition, p.Facing, p.MoveSpeed, false, ref side, dt) is Vector3 to)
            {
                var d = to - p.GlobalPosition; d.Y = 0f;
                if (d.LengthSquared() > 1e-4f) return d.Normalized();
            }
            return On ? (cam.Forward + cam.Right * side).LimitLength(1f) : Vector3.Zero;
        }

        /// <summary>On horseback: how fast it is to go (m/s) and how it is to turn (rad/s, positive to the left; null: as `side`, the
        /// rider's left and right keys, has it).</summary>
        public (float Want, float? Turn) Ride(Horse h, float side, bool slow, float dt)
        {
            Watch(h.GlobalPosition, dt);
            if (!On) return (0f, null);
            float top = slow ? Horse.WalkSpeed : Fast ? Horse.GallopSpeed : Horse.CanterSpeed, keys = side;
            if (Along(h.GlobalPosition, h.Yaw, h.MoveSpeed, true, ref side, dt) is not Vector3 to)
                return (On ? top : 0f, side == keys ? null : 0f);
            var d = to - h.GlobalPosition;
            float diff = Mathf.AngleDifference(h.Yaw, Mathf.Atan2(-d.X, -d.Z));
            return (AutoPace.Horse(way, top, diff), AutoPace.Rein(diff, h.MoveSpeed / Horse.GallopSpeed));
        }

        // ---- what the player is told

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = w.Player;
            if (!Able(p)) yield break;
            bool rides = p.Riding != null;
            if (!On)
            {
                if (rides) yield return PlayerAction.Key(Action, Loc.T("Ride on by itself"), ActionSlot.Move, 4);
                else yield return PlayerAction.Key(Action, Loc.T("Run on by yourself"), ActionSlot.Global, -6, more: true);
                yield break;
            }
            if (Offer(-1) is string left) yield return PlayerAction.Key(GameInput.Left, Loc.F("Left: {0}", left), ActionSlot.Context, 1);
            if (Offer(1) is string right) yield return PlayerAction.Key(GameInput.Right, Loc.F("Right: {0}", right), ActionSlot.Context, 2);
            yield return PlayerAction.Key(Action, rides ? Loc.T("Rein in") : Loc.T("Stop running"), ActionSlot.Context, 45);
            yield return PlayerAction.Key(GameInput.Sprint, Fast ? Loc.T("Slower") : Loc.T("Faster"), ActionSlot.Context, 46);
            if (way != null) yield return PlayerAction.Note(Loc.F("Along {0}", way.Road.Name));
        }

        /// <summary>The road a press of left (-1) or right (1) takes now, by name (null: none).</summary>
        string Offer(int side) =>
            Turning(side, mount != null, mount is Horse h ? h.MoveSpeed : world.Player.MoveSpeed) is { } f && RoadRoute.Choice(f, side) is { } to ? way.Name(to) : null;

        public string StateKey => "auto_run";
        public JsonNode McpState()
        {
            return new JsonObject { ["on"] = On, ["fast"] = Fast, ["road"] = way?.Road.Name, ["left"] = Offer(-1), ["right"] = Offer(1) };
        }
    }
}
