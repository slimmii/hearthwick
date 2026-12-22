// Hopping into an animal: walk up to one (a chicken, a duck, a sheep, a cow, a pig, a goat, a polar bear, a dog, a
// horse: anything an IHopSource hands over) and press B, as one does in front of a villager to become them. It is not
// a swap: the player's spirit leaves the body as a wisp of sparkles and flies over into the animal (the camera with it,
// HopFx), and the body stays where it stood, in a trance (RigPose.Trance, motes of light drifting up round it), until
// the player comes back (B again: the wisp flies home).
//
// Meanwhile the player is the animal, and an animal's life is a simple one: it moves (HopBody: as its kind does, from
// Model/Critter.cs: a goat climbs and leaps, a bird flutters down, a duck swims, a horse gallops), it calls out (E:
// "Moo!"), puts its head down (G, held: grazes, pecks, roots, sniffs), lies down (T; a dog sits first) and that is all:
// no building, no bag, no fishing, nothing to use. Only the animal's keys are heard (GameInput.Only) and shown
// (PlayerActions.Collect asks this feature alone). The other animals take it for what it is: a fellow sheep is nothing
// to run from, a dog sends the sheep running (more so when it barks), a bear everything (IAvatar.Fright).
//
// In every game the animal goes where its hopper's game says: the local player's here, another player's from their
// state (Protocol StateFlags.Hopping: the animal's id and where it is, Net/RemotePlayer.cs), the way a ridden horse goes.
// Nothing is saved: a game saved meanwhile has the player standing where the body stood.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Hopping.Model;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Player;
using Hearthwick.World;
using A = Hearthwick.Core.PlayerAction;
using S = Hearthwick.Mcp.McpSchema;
using Slot = Hearthwick.Core.ActionSlot;

namespace Hearthwick.Hopping
{
    [GameFeature("hopping", 345)]
    public sealed partial class HopFeature : Node3D, IGameFeature, IMcpState, IActionSource
    {
        /// <summary>How near an animal has to be (over its own size) for B to hop into it.</summary>
        public const float Reach = 2.4f;
        /// <summary>How long the spirit takes to fly over (each way).</summary>
        public const float FlyTime = 0.95f;
        /// <summary>A dog sits this long before it lies down.</summary>
        const float SitToLie = 4f;
        /// <summary>A call out is shown this long.</summary>
        public const float CallTime = 1.6f;

        enum Phase { None, Out, Away, Back }

        GameWorld world;
        HopFx fx;
        Phase phase;
        float t;
        IHoppable it;
        Critter critter;
        HopBody body;
        Eye eye;
        HopAct act;
        float actT, callT = -1f, camWas;
        byte calls, line;
        bool grazeHeld;
        /// <summary>Grazing until it moves (hop_act graze: no key held).</summary>
        bool grazeKept;
        readonly Random rnd = new();
        static readonly HashSet<string> keys = new()
        {
            GameInput.Cancel, GameInput.Map, GameInput.ToggleHud, GameInput.Screenshot, GameInput.CamLeft, GameInput.CamRight,
            GameInput.CamZoomIn, GameInput.CamZoomOut, Journal.JournalFeature.Action,
        };

        /// <summary>The animal B would hop into now (null: none in reach, or the player is busy).</summary>
        public IHoppable Focus { get; private set; }
        /// <summary>How well Focus is placed (lower is better: BecomeFeature weighs a villager against it).</summary>
        public float FocusScore { get; private set; } = float.MaxValue;
        /// <summary>In an animal (or on the way into or out of one).</summary>
        public bool Hopping => phase != Phase.None;
        /// <summary>The animal the player is in, or null.</summary>
        public IHoppable Animal => it;
        public Critter Critter => critter;
        public HopBody Body => body;

        /// <summary>The camera's pivot while away: it flies with the spirit, then follows the animal.</summary>
        sealed partial class Eye : Node3D, IHeading
        {
            public HopBody Body;
            public float Heading => Body != null && IsInstanceValid(Body) ? Body.Heading : 0f;
            public float MoveSpeed => Body != null && IsInstanceValid(Body) ? Body.MoveSpeed : 0f;
        }

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Hopping";
            fx = new HopFx(this);
            eye = new Eye { Name = "HopEye", TopLevel = true };
            AddChild(eye);
            Events.On(Events.ModeChanged, m => { if (Hopping && m is GameMode mode && mode != GameMode.Play) Snap(); });
        }

        public void NewGame() { Snap(); fx.Clear(); }
        public void Load(JsonNode data) { Snap(); fx.Clear(); }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

        /// <summary>Every animal there is to hop into (free: now; most of the hundreds there are stand hidden, far away).</summary>
        public IEnumerable<IHoppable> All(bool free = false)
        {
            foreach (var f in world.Features)
                if (f is IHopSource src)
                    foreach (var h in src.Hoppables)
                        if ((!free || h.HopFree) && Critter.Of(h.HopKind) != null) yield return h; // (a kind with no numbers yet, a dolphin: not one)
        }

        /// <summary>The animal of this id (IHoppable.HopId), or null.</summary>
        public IHoppable Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var h in All()) if (h.HopId == id) return h;
            return null;
        }

        /// <summary>What keeps the player from hopping now (null: nothing).</summary>
        public string Problem(PlayerCharacter p)
        {
            if (world.Mode != GameMode.Play || !p.ControlsEnabled || p.Fainted) return Loc.T("Not now.");
            if (p.Riding != null) return Loc.T("Get off first.");
            if (p.Swimming || p.OnLadder != null || p.Climbing || p.OnCliff || p.Gliding || p.Seated != null) return Loc.T("Stand on your own two feet first.");
            if (!p.IsOnFloor() && Mathf.Abs(p.Velocity.Y) > 0.01f) return Loc.T("Stand on your own two feet first.");
            if (p.HandsFull) return Loc.T("Put down what you carry first.");
            if (world.Feature<Ambient.HerdingFeature>()?.Led.Any() == true) return Loc.T("Take the ropes off your animals first.");
            if (world.Feature<BecomeFeature>()?.Swapping == true) return Loc.T("Not now.");
            return null;
        }

        /// <summary>The animal in reach the player faces most (and how well placed), or null.</summary>
        (IHoppable, float) Nearest(PlayerCharacter p, float reach)
        {
            var pp = p.GlobalPosition;
            IHoppable best = null;
            float bestScore = float.MaxValue;
            foreach (var h in All(free: true))
            {
                if (Critter.Of(h.HopKind) is not Critter c) continue;
                var q = h.HopNode.GlobalPosition;
                float d = Flat(q, pp) - c.Radius * h.HopScale;
                if (d > reach || Mathf.Abs(q.Y - pp.Y) > 2.2f) continue;
                var to = new Vector3(q.X - pp.X, 0, q.Z - pp.Z);
                float score = d - (to.LengthSquared() > 1e-4f ? to.Normalized().Dot(p.FacingDir) : 1f) * 0.8f;
                if (score < bestScore) { bestScore = score; best = h; }
            }
            // (asked last: there seldom is one in reach)
            return best != null && Problem(p) == null ? (best, bestScore) : (null, float.MaxValue);
        }

        // ---- every frame

        public void Tick(double delta)
        {
            float dt = (float)delta;
            var p = world.Player;
            fx.Tick(dt);
            Auras(p);
            if (!Hopping)
            {
                (Focus, FocusScore) = Nearest(p, Reach);
                // (a villager or a resident in front of the player takes B, if they are the better placed: BecomeFeature)
                var become = world.Feature<BecomeFeature>();
                if (Focus != null && become?.Focus != null && become.FocusScore <= FocusScore) Focus = null;
                if (Focus != null && GameInput.JustPressed(BecomeFeature.Action)) Start(Focus);
                return;
            }
            Focus = null;
            FocusScore = float.MaxValue;
            if (it == null || !IsInstanceValid(it.HopNode) || body == null || !IsInstanceValid(body)) { Snap(); return; }
            Place(dt);
            t += dt;
            switch (phase)
            {
                case Phase.Out:
                {
                    float u = Mathf.Clamp(t / FlyTime, 0f, 1f);
                    eye.GlobalPosition = HopFx.Arc(Chest(p), body.GlobalPosition + Vector3.Up * critter.Eye, u);
                    world.Cam.Distance = Mathf.Lerp(camWas, critter.Camera, Smooth(u));
                    if (t >= FlyTime) Arrive();
                    break;
                }
                case Phase.Away:
                    eye.GlobalPosition = body.GlobalPosition + Vector3.Up * critter.Eye;
                    Keys(dt);
                    // where the player would faint, the storm throws them back into their body instead
                    if (WorldLayout.Lost(body.GlobalPosition.X, body.GlobalPosition.Z))
                    {
                        world.Toast(Loc.T("The storm tears you out of the animal: you are back in your own body."));
                        Back();
                    }
                    break;
                case Phase.Back:
                {
                    float u = Mathf.Clamp(t / FlyTime, 0f, 1f);
                    eye.GlobalPosition = HopFx.Arc(body.GlobalPosition + Vector3.Up * critter.Eye, Chest(p), u);
                    world.Cam.Distance = Mathf.Lerp(critter.Camera, camWas, Smooth(u));
                    if (t >= FlyTime) Finish();
                    break;
                }
            }
            if (Hopping)
            {
                // (whatever else set the camera or the pose meanwhile: ours while away)
                if (world.Mode == GameMode.Play && world.Cam.Target != eye) { world.Cam.Target = eye; world.Cam.TargetHeight = 0f; }
                p.Rig.Pose = RigPose.Trance;
                p.ControlsEnabled = false;
                // how much the farm animals mind it: more while it calls out (a dog's bark sends the sheep running)
                p.Fright = critter.Fright * (callT >= 0f && callT < CallTime ? 2f : 1f);
            }
        }

        static float Smooth(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        static Vector3 Chest(PlayerCharacter p) => p.GlobalPosition + Vector3.Up * (0.95f * p.Rig.Scale.Y);

        /// <summary>The bodies standing in a trance glow: ours, and other players' (their state says so).</summary>
        void Auras(PlayerCharacter p)
        {
            if (Hopping) fx.Aura(p, 1.9f * p.Rig.Scale.Y);
            foreach (var o in SharedWorld.Others)
                if (o is RemotePlayer r && r.Visible && r.Rig?.Pose == RigPose.Trance) fx.Aura(r, 1.9f * r.Rig.Scale.Y);
        }

        public override void _PhysicsProcess(double delta)
        {
            if (body == null || !IsInstanceValid(body) || phase == Phase.None) return;
            float dt = (float)delta;
            bool keysOn = phase == Phase.Away && world.Mode == GameMode.Play && !GameInput.Typing;
            var input = keysOn ? Input.GetVector(Names.Of(GameInput.Left), Names.Of(GameInput.Right), Names.Of(GameInput.Forward), Names.Of(GameInput.Back)) : Vector2.Zero;
            var cam = world.Cam;
            var wish = input == Vector2.Zero ? Vector3.Zero : cam.Forward * -input.Y + cam.Right * input.X;
            if (wish.LengthSquared() > 1f) wish = wish.Normalized();
            bool jump = keysOn && GameInput.JustPressedAnyway(GameInput.Jump);
            bool held = keysOn && Input.IsActionPressed(Names.Of(GameInput.Jump));
            bool sprint = keysOn && Input.IsActionPressed(Names.Of(GameInput.Sprint));
            bool slow = keysOn && Input.IsActionPressed(Names.Of(GameInput.Walk));
            // getting up: moving or jumping ends lying down, sitting, grazing
            if (wish.LengthSquared() > 0.09f || jump) grazeKept = false;
            if (act != HopAct.None && (wish.LengthSquared() > 0.09f || jump) && !(act == HopAct.Graze && grazeHeld && wish.LengthSquared() <= 0.09f))
            { act = HopAct.None; actT = 0f; }
            bool still = act != HopAct.None;
            body.Step(dt, wish, jump, held, sprint, slow, still);
            if (body.Fluttering) flutterT += dt; else if (body.Grounded) flutterT = 0f;
            if (flutterT > 1.6f) world.Feature<Journal.JournalFeature>()?.Deed("flutter");
        }

        float flutterT;

        /// <summary>The animal where the body is, doing what it does.</summary>
        void Place(float dt)
        {
            if (callT >= 0f) callT += dt;
            if (callT > CallTime * 1.5f) callT = -1f;
            actT += dt;
            if (act == HopAct.Sit && actT > SitToLie) act = HopAct.Rest;
            it.HopTo(Move(), dt);
        }

        HopMove Move() => new()
        {
            At = body.GlobalPosition, Yaw = body.Yaw, Speed = body.Speed, Climb = body.Velocity.Y, Act = act,
            Grounded = body.Grounded, Swimming = body.Swimming, Flutter = body.Fluttering, Calling = callT,
        };

        /// <summary>The animal's keys: E calls out, G (held) puts its head down, T lies down (sits), B goes home.</summary>
        void Keys(float dt)
        {
            if (world.Mode != GameMode.Play || GameInput.Typing) return;
            if (GameInput.JustPressedAnyway(BecomeFeature.Action)) { Back(); return; }
            if (GameInput.JustPressedAnyway(GameInput.Interact)) Call();
            if (Input.IsActionPressed(Names.Of(GameInput.Emote)) || body.Speed > 0.6f || !body.Grounded) grazeKept = false;
            grazeHeld = (Input.IsActionPressed(Names.Of(GameInput.Emote)) || grazeKept) && body.Grounded;
            if (grazeHeld && act != HopAct.Graze && body.Speed < 0.6f) { act = HopAct.Graze; actT = 0f; }
            else if (!grazeHeld && act == HopAct.Graze) { act = HopAct.None; actT = 0f; }
            if (GameInput.JustPressedAnyway(GameInput.Skip) && (critter.Rests || critter.Sits))
            {
                if (act is HopAct.Rest or HopAct.Sit) act = HopAct.None;
                else if (body.Grounded && !body.Swimming) act = critter.Sits ? HopAct.Sit : HopAct.Rest;
                actT = 0f;
            }
        }

        /// <summary>The animal calls out (E): a word over its head, its head up (a bear rears, a horse neighs).</summary>
        public void Call()
        {
            if (phase != Phase.Away || critter.Calls.Length == 0) return;
            line = (byte)rnd.Next(critter.Calls.Length);
            calls++;
            callT = 0f;
            if (act is HopAct.Rest or HopAct.Sit or HopAct.Graze) act = HopAct.None;
            Said(it, critter, line);
            // as a dog, the sheep running from the bark
            if (critter.Id == "dog" && world.Feature<Ambient.AmbientFeature>() is Ambient.AmbientFeature amb)
                GetTree().CreateTimer(1.2).Timeout += () =>
                {
                    if (body == null || !IsInstanceValid(body)) return;
                    var at = body.GlobalPosition;
                    if (amb.Animals.Count(a => a is Ambient.Sheep && a.State == Ambient.AnimalState.Flee && Flat(a.Position, at) < 14f) >= 2)
                        world.Feature<Journal.JournalFeature>()?.Deed("sheepdog");
                };
        }

        /// <summary>An animal called out (ours or another player's): its word rises over its head, and it is heard.</summary>
        public void Said(IHoppable who, Critter c, int index)
        {
            if (who == null || c == null || c.Calls.Length == 0 || !IsInstanceValid(who.HopNode)) return;
            string word = c.Calls[Math.Clamp(index, 0, c.Calls.Length - 1)];
            var at = who.HopNode.GlobalPosition + Vector3.Up * (c.Height + 0.25f);
            if (Flat(at, world.Player.Here) < 60f) fx.Word(at, Loc.T(word), Palette.Hex("#4a2f20"), Mathf.Clamp(c.Camera / 5.5f, 0.5f, 1.3f));
            Events.Emit(Events.Spoke, new Speech(who.HopNode, Loc.T(who.HopName), word));
        }

        // ---- in and out

        /// <summary>Hops into an animal in reach: the spirit flies over, the body stays in a trance.</summary>
        public bool Start(IHoppable target)
        {
            var p = world.Player;
            if (Hopping || target == null || !target.HopFree || Problem(p) != null || Critter.Of(target.HopKind) is not Critter kind) return false;
            it = target;
            critter = kind.Scaled(target.HopScale);
            it.Hopper = p;
            var at = it.HopNode.GlobalPosition;
            body = new HopBody();
            AddChild(body);
            body.Setup(critter, at + Vector3.Up * 0.05f, YawOf(it), InRoom);
            if (it.HopNode is CollisionObject3D co) body.AddCollisionExceptionWith(co);
            eye.Body = body;
            act = HopAct.None; actT = 0f; callT = -1f; flutterT = 0f; grazeHeld = grazeKept = false;
            phase = Phase.Out;
            t = 0f;
            // the body: still, eyes shut, swaying; nothing but the animal's keys from now on
            p.ControlsEnabled = false;
            p.Velocity = Vector3.Zero;
            p.Spirit = body;
            p.Fright = critter.Fright;
            p.Rig.Pose = RigPose.Trance;
            GameInput.Only = keys;
            // face it, and off the spirit goes
            var to = at - p.GlobalPosition;
            if (to.LengthSquared() > 0.01f) { p.Facing = Mathf.Atan2(-to.X, -to.Z); p.Rig.Rotation = new Vector3(0, p.Facing, 0); }
            camWas = world.Cam.Distance;
            eye.GlobalPosition = Chest(p);
            world.Cam.Target = eye;
            world.Cam.TargetHeight = 0f;
            var look = p.Appearance;
            fx.Fly(p, 0.95f * p.Rig.Scale.Y, it.HopNode, critter.Eye, FlyTime, look.OutfitC, look.Outfit2C);
            return true;
        }

        static float YawOf(IHoppable h) => h switch
        {
            Ambient.Animal a => a.Yaw,
            Ambient.Dog d => d.Yaw,
            Horses.Horse ho => ho.Yaw,
            _ => h.HopNode.GlobalRotation.Y,
        };

        /// <summary>The spirit is in: the animal is the player's to move.</summary>
        void Arrive()
        {
            phase = Phase.Away;
            t = 0f;
            world.Toast(Loc.F("You are {0} now. Your body waits in a trance where you left it: {1} brings you back.", Loc.T(it.HopName), GameInput.KeyName(BecomeFeature.Action)));
            world.Feature<Journal.JournalFeature>()?.Deed("hop");
        }

        /// <summary>Back to the body: the spirit flies home (B).</summary>
        public void Back()
        {
            if (phase != Phase.Away && phase != Phase.Out) return;
            t = phase == Phase.Out ? Mathf.Max(0f, FlyTime - t) : 0f;
            phase = Phase.Back;
            act = HopAct.None;
            var look = world.Player.Appearance;
            fx.Fly(it.HopNode, critter.Eye, world.Player, 0.95f * world.Player.Rig.Scale.Y, FlyTime, look.OutfitC, look.Outfit2C);
        }

        /// <summary>Home in the body: the animal goes its own way again, the player theirs.</summary>
        void Finish()
        {
            var p = world.Player;
            Release();
            world.Cam.Target = p;
            world.Cam.TargetHeight = 1.25f;
            world.Cam.Distance = camWas > 0f ? camWas : 6.5f;
            world.Cam.Yaw = p.Facing;
            fx.Puff(Chest(p), p.Appearance.OutfitC, p.Appearance.Outfit2C, 0.8f);
        }

        /// <summary>At once back in the body (a new game, a load, the mode changed, the animal is gone).</summary>
        public void Snap()
        {
            if (!Hopping) return;
            Release();
            var p = world.Player;
            if (world.Mode == GameMode.Play)
            {
                world.Cam.Target = p;
                world.Cam.TargetHeight = 1.25f;
                world.Cam.Distance = camWas > 0f ? camWas : 6.5f;
                world.Cam.Snap();
            }
        }

        void Release()
        {
            var p = world.Player;
            if (it != null && IsInstanceValid(it.HopNode)) it.HopEnd();
            it = null;
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            body = null;
            eye.Body = null;
            phase = Phase.None;
            act = HopAct.None; callT = -1f;
            p.Spirit = null;
            p.Fright = 1f;
            if (p.Rig.Pose == RigPose.Trance) p.Rig.Pose = RigPose.Normal;
            p.ControlsEnabled = world.Mode == GameMode.Play;
            GameInput.Only = null;
        }

        /// <summary>No animal goes indoors (a room of a lot, the windmill, the cable car's stations).</summary>
        bool InRoom(Vector3 p) => world.Feature<Ambient.DogsFeature>()?.InRoom(p) == true;

        // ---- over the net (Net/NetFeature.cs, Net/RemotePlayer.cs)

        /// <summary>Our state goes with the animal we are in: its id and where it is.</summary>
        public void Write(ref PlayerState s)
        {
            if (!Hopping || it == null || body == null) return;
            s.Flags |= StateFlags.Hopping;
            s.Hop = it.HopId;
            var m = Move();
            s.HopX = m.At.X; s.HopY = m.At.Y; s.HopZ = m.At.Z; s.HopYaw = Mathf.Wrap(m.Yaw, -Mathf.Pi, Mathf.Pi); s.HopSpeed = m.Speed; s.HopClimb = m.Climb;
            s.HopAct = (byte)m.Act;
            s.HopBits = (byte)((m.Grounded ? 1 : 0) | (m.Swimming ? 2 : 0) | (m.Flutter ? 4 : 0) | (phase == Phase.Away ? 8 : 0));
            s.HopCalls = calls;
            s.HopLine = line;
        }

        // ---- the HUD's keys (Core/PlayerActions.cs): in an animal, these are all the player has

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (!Hopping)
            {
                if (Focus != null) yield return A.Key(BecomeFeature.Action, Loc.F("Become {0}", Loc.T(Focus.HopName)), Slot.Focus, 21) with { Short = Loc.T("Become"), About = Loc.T(Focus.HopName) };
                yield break;
            }
            yield return A.Note(Loc.F("You are {0}", Loc.T(it?.HopName ?? "")));
            if (phase != Phase.Away) yield break;
            yield return A.Key(BecomeFeature.Action, Loc.T("Back to your body"), Slot.Context, 0);
            if (critter.Calls.Length > 0) yield return A.Key(GameInput.Interact, Loc.F("Call out ({0})", Loc.T(critter.Calls[0])), Slot.Context, 1);
            if (!body.Swimming) yield return A.Key(GameInput.Emote, Loc.T(critter.Graze) + " " + Loc.T("(hold)"), Slot.Context, 2);
            if (critter.Rests || critter.Sits)
                yield return A.Key(GameInput.Skip, act is HopAct.Rest or HopAct.Sit ? Loc.T("Get up") : critter.Sits ? Loc.T("Sit") : Loc.T("Lie down"), Slot.Context, 3);
            yield return new A(new[] { GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right }, body.Swimming ? Loc.T("Swim") : Loc.T("Move"), Slot.Move, 0);
            yield return A.Key(GameInput.Sprint, critter.Id == "horse" ? Loc.T("Gallop") : Loc.T("Run"), Slot.Move, 1);
            yield return A.Key(GameInput.Walk, Loc.T("Walk"), Slot.Move, 2, more: true);
            yield return A.Key(GameInput.Jump, critter.Flutter > 0f ? Loc.T("Jump, hold: flutter") : Loc.T("Jump"), Slot.Move, 3);
            yield return A.Key("=" + Loc.T("Right-drag"), Loc.T("Camera"), Slot.Global, 90, more: true);
            yield return A.Page(GameInput.Cancel, Loc.T("Menu"), "menu", 99);
        }

        // ---- MCP

        public string StateKey => "hop";
        public JsonNode McpState()
        {
            var o = new JsonObject { ["hopping"] = Hopping, ["phase"] = phase.ToString(), ["in_reach"] = Focus?.HopName };
            if (it != null && body != null && IsInstanceValid(body))
            {
                o["animal"] = it.HopId;
                o["kind"] = critter.Id;
                o["name"] = it.HopName;
                o["position"] = McpCtx.V3(body.GlobalPosition);
                o["yaw"] = Math.Round(body.Yaw, 3);
                o["speed"] = Math.Round(body.Speed, 2);
                o["grounded"] = body.Grounded;
                o["swimming"] = body.Swimming;
                o["fluttering"] = body.Fluttering;
                o["act"] = act.ToString();
                o["calling"] = callT >= 0f && callT < CallTime;
                o["body_at"] = McpCtx.V3(world.Player.GlobalPosition);
                o["storm"] = Math.Round(body.Storm, 2);
            }
            return o;
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("hop_list", "The animals near the player one can hop into (as B does in front of one): id, kind, name, where, how far, " +
                "whether it is free (nobody in it, not on a rope, not ridden). Nearest first.",
                S.Object(("limit", S.Int("How many (default 12).", 1, 200)), ("kind", S.Str("Only this kind: chicken, duck, sheep, cow, pig, goat, bear, dog, horse."))), (c, a) =>
                {
                    var me = world.Player.Here;
                    string kind = a.Str("kind");
                    var arr = new JsonArray();
                    foreach (var h in All().Where(h => IsInstanceValid(h.HopNode) && (kind == null || h.HopKind == kind))
                                 .OrderBy(h => Flat(h.HopNode.GlobalPosition, me)).Take(a.Int("limit", 12)))
                        arr.Add(new JsonObject
                        {
                            ["id"] = h.HopId, ["kind"] = h.HopKind, ["name"] = h.HopName, ["position"] = McpCtx.V3(h.HopNode.GlobalPosition),
                            ["distance"] = Math.Round(Flat(h.HopNode.GlobalPosition, me), 1), ["free"] = h.HopFree, ["scale"] = Math.Round(h.HopScale, 2),
                        });
                    return McpToolResult.Json(new JsonObject { ["animals"] = arr, ["hopping"] = Hopping });
                });

            r.Add("hop", "Hop into an animal (as B does in front of one): the player's spirit flies over (about " + FlyTime + " s) and the " +
                "player plays the animal: input_hold move_* walks it (sprint runs, walk slows), jump jumps (held: a bird flutters), " +
                "hop_act calls out, grazes, lies down; the body stays in a trance where it stood. id: which (hop_list; omit: the one in " +
                "reach, or the nearest of kind). teleport: stand in front of it first.",
                S.Object(("id", S.Str("Its id (hop_list).")), ("kind", S.Str("The nearest free one of this kind (chicken, duck, sheep, cow, pig, goat, bear, dog, horse).")),
                    ("teleport", S.Bool("Stand in front of it first (wherever it is)."))), async (c, a) =>
                {
                    var p = world.Player;
                    bool tp = a.OptBool("teleport") == true;
                    if (Hopping) throw new McpToolException("already in an animal (hop_back first)");
                    IHoppable h;
                    string id = a.Str("id"), kind = a.Str("kind");
                    if (id != null) h = Find(id) ?? throw new McpToolException($"no animal '{id}'");
                    else if (kind != null)
                        // (far ones are hidden until someone is near: with teleport, any that nobody is in)
                        h = All().Where(x => x.HopKind == kind && (x.HopFree || tp && x.Hopper == null)).OrderBy(x => Flat(x.HopNode.GlobalPosition, p.GlobalPosition)).FirstOrDefault()
                            ?? throw new McpToolException($"no free {kind} anywhere");
                    else h = Focus ?? Nearest(p, Reach).Item1 ?? throw new McpToolException("no animal in reach (pass id or kind, and teleport)");
                    float Dist() => Flat(h.HopNode.GlobalPosition, p.GlobalPosition) - (Critter.Of(h.HopKind)?.Radius ?? 0f) * h.HopScale;
                    // (it may wander off while the player lands, or its copy catch up with the authority's: again then)
                    for (int i = 0; tp && i < 3 && (i == 0 || Dist() > Reach); i++)
                    {
                        var q = h.HopNode.GlobalPosition;
                        float yaw = YawOf(h);
                        float off = (Critter.Of(h.HopKind)?.Radius ?? 0.3f) * h.HopScale + 1.3f;
                        var front = q + new Vector3(-Mathf.Sin(yaw), 0, -Mathf.Cos(yaw)) * off;
                        p.Teleport(world.Terrain.OnGround(front.X, front.Z) + Vector3.Up * 0.05f, Mathf.Atan2(-(q.X - front.X), -(q.Z - front.Z)));
                        await c.Seconds(i == 0 ? 0.5 : 0.2); // (the animals near the new place show up; the player lands)
                    }
                    if (Problem(p) is string why) throw new McpToolException(why + " (the player is busy: riding, swimming, climbing, carrying, leading, in a menu or in the air)");
                    float dist = Dist();
                    if (dist > Reach + 0.6f) throw new McpToolException($"{h.HopName} is {dist:0.0} m away (teleport: true)");
                    if (!h.HopFree) throw new McpToolException($"{h.HopName} is not free (someone is in it, or it is on a rope or ridden)");
                    if (!Start(h)) throw new McpToolException($"can't hop into {h.HopName} now");
                    return McpToolResult.Json(new JsonObject { ["animal"] = h.HopId, ["kind"] = h.HopKind, ["name"] = h.HopName, ["arrives_in_s"] = FlyTime });
                }, mutates: true);

            r.AddSync("hop_act", "In an animal: call out (as E), put the head down to graze / peck / root / sniff (as G held; on: false ends it), " +
                "lie down or sit (as T; a dog sits first, then lies down; on: false gets up).",
                S.Object(("act", S.Str("What to do.", "call", "graze", "rest")), ("on", S.Bool("Start (default) or stop grazing / resting."))), (c, a) =>
                {
                    if (phase != Phase.Away) throw new McpToolException(Hopping ? "still on the way (wait a moment)" : "not in an animal (hop first)");
                    bool on = a.Bool("on", true);
                    switch (a.Str("act", "call"))
                    {
                        case "call": Call(); break;
                        case "graze":
                            if (on && !body.Grounded) throw new McpToolException("not on the ground");
                            act = on ? HopAct.Graze : HopAct.None; actT = 0f; grazeHeld = grazeKept = on;
                            break;
                        case "rest":
                            if (!critter.Rests && !critter.Sits) throw new McpToolException($"a {critter.Id} does not lie down here");
                            if (on && (!body.Grounded || body.Swimming)) throw new McpToolException("not on firm ground");
                            act = on ? (critter.Sits ? HopAct.Sit : HopAct.Rest) : HopAct.None; actT = 0f;
                            break;
                        default: throw new McpToolException("act: call, graze or rest");
                    }
                    return McpToolResult.Json(McpState());
                }, mutates: true);

            r.AddSync("hop_back", "Out of the animal, back into the player's body (as B does in one): the spirit flies home (about " + FlyTime +
                " s). now: at once, without the flight.",
                S.Object(("now", S.Bool("At once."))), (c, a) =>
                {
                    if (!Hopping) throw new McpToolException("not in an animal");
                    if (a.OptBool("now") == true) Snap(); else Back();
                    return McpToolResult.Json(new JsonObject { ["back_in_s"] = a.OptBool("now") == true ? 0 : FlyTime });
                }, mutates: true);
        }
    }
}
