// Becoming someone else: walk up to a villager or a resident and press B, and you swap bodies. Their look (and name)
// becomes yours, yours becomes theirs, and they carry on with their day in your old shoes, so you can find yourself again
// and swap back. It shows: both of you whirl round in a tornado of sparkles, streams of streaks swirl across from each
// to the other and the looks change hands in a puff of cloud (Player/BecomeFx.cs).
//
// Who can be become is anything in the world's interactables that is IBecomable (Villager, Resident). The swap is kept
// like any other change of theirs: a villager's new look by the villagers feature (saved, and in a multiplayer game set
// by the authority and told to everyone), a resident's in its lot (LotModel.Residents, saved and sent with the lot).
// The player's own look goes out as always (Events.AppearanceChanged); the others see that player whirl in a puff
// (RemotePlayer.SetLook -> Poof).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Player
{
    /// <summary>Someone the player can become (BecomeFeature): a villager, a resident.</summary>
    public interface IBecomable
    {
        Node3D Body { get; }
        CharacterRig Rig { get; }
        Appearance BecomeLook { get; }
        bool CanBecome(PlayerCharacter p);
        /// <summary>Stops a moment for the swap, facing whoever becomes them.</summary>
        void Hold(IAvatar who, double seconds);
        /// <summary>The swap: they take this look (the one the player had) for good: kept and shared like their own.</summary>
        void TakeLook(Appearance look);
        void Say(string text, double seconds = 4);
    }

    [GameFeature("become", 340)]
    public sealed partial class BecomeFeature : Node3D, IGameFeature, IMcpState, IActionSource
    {
        public const string Action = "become";
        const float Reach = 2.6f;

        GameWorld world;
        BecomeFx fx;
        IBecomable target;
        Appearance mine, theirs;
        float t = -1f;
        bool swapped;
        readonly Random rnd = new();
        /// <summary>Looks changing because of our own swap: no extra poof for them.</summary>
        static bool quiet;
        public static bool Quiet => quiet;

        /// <summary>Who B would become now (null: nobody in reach).</summary>
        public IBecomable Focus { get; private set; }
        /// <summary>How well Focus is placed (lower is better: an animal in reach, Hopping/HopFeature.cs, is weighed
        /// against it, and B goes to the better placed of the two).</summary>
        public float FocusScore { get; private set; } = float.MaxValue;

        /// <summary>The HUD's line (Core/PlayerActions.cs): who B would make you.</summary>
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Focus?.BecomeLook is Appearance look) yield return PlayerAction.Key(Action, Loc.F("Become {0}", look.Name), ActionSlot.Focus, 20) with { Short = Loc.T("Become"), About = look.Name };
        }
        public bool Swapping => t >= 0f;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Become";
            fx = new BecomeFx(this);
            GameInput.Define(Action, Key.B);
        }

        /// <summary>Someone's look changed before our eyes (not by our swap): they whirl in a puff of cloud.</summary>
        public static void Poof(Node3D body, CharacterRig rig)
        {
            if (quiet || body == null || rig == null) return;
            var f = GameWorld.Current?.Feature<BecomeFeature>();
            var p = GameWorld.Current?.Player;
            if (f?.fx == null || p == null || !IsInstanceValid(body) || body.GlobalPosition.DistanceTo(p.GlobalPosition) > 80f) return;
            f.fx.Poof(body, rig);
        }

        bool PlayerFree(PlayerCharacter p) =>
            world.Mode == GameMode.Play && p.ControlsEnabled && p.Riding == null && !p.Swimming && p.OnLadder == null && !p.Climbing && !p.OnCliff
            && (p.IsOnFloor() || Mathf.Abs(p.Velocity.Y) < 0.01f);

        public void Tick(double delta)
        {
            float dt = (float)delta;
            fx.Tick(dt);
            if (Swapping) Step(dt);
            float score = float.MaxValue;
            Focus = Swapping ? null : Nearest(world.Player, Reach, out score);
            FocusScore = Focus != null ? score : float.MaxValue;
            if (Focus != null && world.Feature<Hopping.HopFeature>() is Hopping.HopFeature hop && hop.Focus != null && hop.FocusScore < FocusScore) Focus = null;
            if (Focus != null && GameInput.JustPressed(Action)) Start(Focus);
        }

        /// <summary>The one in reach the player faces most (null: nobody, or the player is busy).</summary>
        IBecomable Nearest(PlayerCharacter p, float reach) => Nearest(p, reach, out _);

        IBecomable Nearest(PlayerCharacter p, float reach, out float bestScore)
        {
            bestScore = float.MaxValue;
            if (!PlayerFree(p)) return null;
            var pp = p.GlobalPosition;
            IBecomable best = null;
            foreach (var it in world.Interactables)
            {
                if (it is not IBecomable b || b.Body == null || !IsInstanceValid(b.Body)) continue;
                var q = b.Body.GlobalPosition;
                float d = new Vector2(q.X - pp.X, q.Z - pp.Z).Length();
                if (d > reach || Mathf.Abs(q.Y - pp.Y) > 2f) continue;
                var to = new Vector3(q.X - pp.X, 0, q.Z - pp.Z).Normalized();
                float score = d - to.Dot(p.FacingDir) * 0.8f;
                if (score < bestScore && b.CanBecome(p)) { bestScore = score; best = b; }
            }
            return best;
        }

        /// <summary>Starts the swap with someone in reach.</summary>
        public bool Start(IBecomable who)
        {
            var p = world.Player;
            if (Swapping || who == null || !PlayerFree(p) || !who.CanBecome(p)) return false;
            target = who;
            mine = p.Appearance.Clone();
            theirs = who.BecomeLook.Clone();
            t = 0f;
            swapped = false;
            // face each other, hold still
            p.ControlsEnabled = false;
            var to = who.Body.GlobalPosition - p.GlobalPosition;
            if (to.LengthSquared() > 0.01f) p.Facing = Mathf.Atan2(-to.X, -to.Z);
            who.Hold(p, BecomeFx.Length + 0.4);
            fx.Swap(p, p.Rig, who.Body, who.Rig);
            return true;
        }

        void Step(float dt)
        {
            t += dt;
            var p = world.Player;
            bool gone = target == null || !IsInstanceValid(target.Body);
            if (!swapped && (gone || t >= BecomeFx.SwapAt))
            {
                swapped = true;
                if (!gone) Swap(p);
            }
            if (t >= BecomeFx.Length || gone)
            {
                t = -1f;
                target = null;
                if (world.Mode == GameMode.Play) p.ControlsEnabled = true;
            }
        }

        // (said in English: the words go over the net and to the agents; the speech bubble translates them where it shows them)
        static readonly string[] Lines =
        {
            Loc.N("Whoa... who am I now?"), Loc.N("Ooh, that tickles!"), Loc.N("I feel like a whole new person!"), Loc.N("Wait. Are you me? Am I you?"),
            Loc.N("My shoes feel different..."), Loc.N("Well, that was refreshing!"), Loc.N("Hmm, I could get used to this."), Loc.N("Did the world just spin?"),
        };

        void Swap(PlayerCharacter p)
        {
            quiet = true;
            try
            {
                p.SetAppearance(theirs);
                target.TakeLook(mine);
            }
            catch (Exception e) { GD.PrintErr($"[become] {e}"); }
            finally { quiet = false; }
            fx.Burst(p, theirs);
            fx.Burst(target.Body, mine);
            var who = target;
            GetTree().CreateTimer(0.5).Timeout += () =>
            {
                if (!IsInstanceValid(who.Body)) return;
                Conversation.Start(who.Body);
                who.Say(Lines[rnd.Next(Lines.Length)], 3.5);
            };
            world.Toast(Loc.F("You are {0} now. {1} goes on in your place.", theirs.Name, mine.Name));
        }

        // ---- MCP

        public string StateKey => "become";
        public JsonNode McpState() => new JsonObject
        {
            ["swapping"] = Swapping,
            ["in_reach"] = Focus?.BecomeLook?.Name,
            ["me"] = world.Player.Appearance.Name,
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("become", "Swap bodies with a villager or a resident (as B does in front of one): the player takes their look and " +
                "name, they take the player's, with the whirl and sparkles (about " + BecomeFx.Length + " s; the looks change at " + BecomeFx.SwapAt +
                " s). name: who (the nearest of that name; omit: the one in reach). teleport: stand in front of them first.",
                S.Object(("name", S.Str("Their name (villager_list / resident_list).")), ("teleport", S.Bool("Stand in front of them first (wherever they are)."))), (c, a) =>
            {
                var p = world.Player;
                IBecomable who;
                string name = a.Str("name");
                if (string.IsNullOrWhiteSpace(name)) who = Focus ?? Nearest(p, Reach) ?? throw new McpToolException("nobody in reach (pass name and teleport)");
                else
                {
                    who = world.Interactables.OfType<IBecomable>()
                        .Where(b => b.Body != null && IsInstanceValid(b.Body) && string.Equals(b.BecomeLook?.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
                        .OrderBy(b => b.Body.GlobalPosition.DistanceTo(p.GlobalPosition)).FirstOrDefault()
                        ?? throw new McpToolException($"nobody called '{name}'");
                    if (a.OptBool("teleport") == true)
                    {
                        var q = who.Body.GlobalPosition;
                        float yaw = who.Rig?.Rotation.Y ?? 0f;
                        var front = q + new Vector3(-Mathf.Sin(yaw), 0, -Mathf.Cos(yaw)) * 1.3f;
                        bool inHalls = Dwarves.Model.HallsPlan.Get(world.HF)?.Holds(q.X, q.Y + 0.3f, q.Z, 0f) == true;   // (under the mountain)
                        p.Teleport((inHalls ? new Vector3(front.X, q.Y, front.Z) : world.Terrain.OnGround(front.X, front.Z)) + Vector3.Up * 0.05f, Mathf.Atan2(-(q.X - front.X), -(q.Z - front.Z)));
                        who.Hold(p, 2.0);
                    }
                }
                if (!PlayerFree(p)) throw new McpToolException("the player is busy (riding, swimming, climbing, in the air or in a menu)");
                var dist = new Vector2(who.Body.GlobalPosition.X - p.GlobalPosition.X, who.Body.GlobalPosition.Z - p.GlobalPosition.Z).Length();
                if (dist > Reach + 0.5f) throw new McpToolException($"{who.BecomeLook.Name} is {dist:0.0} m away (teleport: true)");
                string was = p.Appearance.Name, becoming = who.BecomeLook.Name;
                if (!Start(who)) throw new McpToolException($"can't become {becoming} now");
                return McpToolResult.Json(new JsonObject { ["was"] = was, ["becoming"] = becoming, ["swap_in_s"] = BecomeFx.SwapAt, ["done_in_s"] = BecomeFx.Length });
            }, mutates: true);
        }
    }
}
