// Becoming a mermaid with the Crystal of the Sea (Diving/SeaCrystalFeature.cs: found once, kept in the bag): U, afloat or
// under water anywhere in the sea deep enough for a tail. The player whirls in the sea's colours (Player/BecomeFx.cs) and
// comes out of it with the tail of their look (Characters/CharacterParts.Mermaid.cs, chosen at the shack on the beach);
// how they swim then is Player/PlayerCharacter.Mermaid.cs. It never happens by itself; U again turns them back, and so
// does leaving the sea: the shallows, a boat, fainting. For the others it is a flag of the player's state
// (StateFlags.Mermaid) and the tail is in the look they have anyway. Nothing is saved: one wakes up on legs. Deed `mermaid`.
// A mermaid sees further and clearer under water than a diver (DayNight.SeaEyes), and she glows: Diving/MermaidGlow.cs.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Diving
{
    [GameFeature("mermaid", 337)]
    public sealed partial class MermaidFeature : Node3D, IGameFeature, IActionSource, IMcpState
    {
        public const string Action = "mermaid";
        /// <summary>Water this deep (metres, scaled by the character's height) to turn in, and the least a mermaid stays one in.</summary>
        const float TurnDepth = 1.7f, StayDepth = 1.25f;

        /// <summary>How long the eyes take to change (seconds).</summary>
        const float EyesTime = 1.4f;

        GameWorld world;
        BecomeFx fx;
        float turnT = -1f, dry;
        bool turnTo;
        static MermaidFeature current;

        public bool Turning => turnT >= 0f;

        public void Init(GameWorld w)
        {
            world = w;
            current = this;
            GameInput.Define(Action, Key.U);
            fx = new BecomeFx(this);
        }

        public override void _ExitTree() { if (current == this) current = null; }

        public void NewGame() => Legs();
        public void Load(JsonNode data) => Legs();

        /// <summary>On legs at once, without a whirl.</summary>
        void Legs()
        {
            turnT = -1f;
            world?.Player?.SetMermaid(false);
        }

        bool Mine => world.Feature<BagFeature>()?.Has(BagItems.SeaCrystal) ?? false;

        /// <summary>In the sea (not a lake or a river), by where it lies and how the land runs.</summary>
        static bool InSea(Vector3 p) => p.Z > WorldLayout.CoastZ(p.X) - 4f;

        /// <summary>The water's depth under the player in metres (0: none).</summary>
        float Bottom()
        {
            var g = world.Player.GlobalPosition;
            float water = world.Terrain.WaterAt(g.X, g.Z);
            return float.IsNaN(water) ? 0f : water - world.Terrain.HeightAt(g);
        }

        /// <summary>Why the crystal does nothing here (null: it would turn them now).</summary>
        public string Problem()
        {
            var p = world.Player;
            if (!Mine) return Loc.T("You need the Crystal of the Sea");
            if (!(p.Swimming || p.Mermaid) || p.Riding != null || p.Fainted) return Loc.T("Only while swimming in the sea");
            if (p.Mermaid) return null;
            if (!InSea(p.GlobalPosition)) return Loc.T("It only wakes up in the sea");
            if (Bottom() < TurnDepth * p.Rig.Scale.Y) return Loc.T("The water is too shallow here");
            return null;
        }

        /// <summary>Uses the crystal: into a mermaid, or back. Null when it does, or why not.</summary>
        public string Use()
        {
            if (Turning) return Loc.T("You are turning already");
            if (Problem() is string no) return no;
            Begin(!world.Player.Mermaid);
            return null;
        }

        void Begin(bool to)
        {
            turnTo = to;
            turnT = 0f;
            var (main, accent) = Colours(world.Player.Appearance);
            fx.Turn(world.Player, world.Player.Rig, main, accent);
        }

        static (Color Main, Color Accent) Colours(Appearance a) => (a.TailC.Lightened(0.15f), a.FinC.Lightened(0.3f));

        /// <summary>Another player's tail came or went, seen from here.</summary>
        public static void Puff(Node3D body, CharacterRig rig)
        {
            if (current?.fx == null || current.world?.Player == null || body.GlobalPosition.DistanceTo(current.world.Player.GlobalPosition) > 80f) return;
            var (main, accent) = Colours(rig.Appearance);
            current.fx.Burst(body, main, accent, 0.8f);
            if (rig.Diving > 0.3f) current.world.Feature<DivingFeature>()?.Fizz(body.GlobalPosition, 30);
        }

        public void Tick(double delta)
        {
            float dt = (float)delta;
            var p = world.Player;
            if (world.Mode == GameMode.Play && p.ControlsEnabled && !GameInput.Typing && GameInput.JustPressed(Action) && Mine && !Turning)
            {
                if (Problem() is string no) { if (p.Swimming) world.Toast(no); }
                else Begin(!p.Mermaid);
            }
            if (Turning)
            {
                float was = turnT;
                turnT += dt;
                if (was < BecomeFx.TurnAt && turnT >= BecomeFx.TurnAt)
                {
                    bool can = !turnTo || (p.Swimming && p.Riding == null && !p.Fainted);
                    if (can && p.Mermaid != turnTo)
                    {
                        p.SetMermaid(turnTo);
                        var (main, accent) = Colours(p.Appearance);
                        fx.Burst(p, main, accent);
                        if (p.Diving) world.Feature<DivingFeature>()?.Fizz(p.GlobalPosition, 60);
                        if (turnTo) world.Feature<JournalFeature>()?.Deed("mermaid");
                    }
                }
                if (turnT >= BecomeFx.TurnLength) turnT = -1f;
            }
            else if (p.Mermaid) Stay(dt);
            fx.Tick(dt);
            // (the sea opens up to her as she turns, and closes in again)
            world.Time.SeaEyes = Mathf.MoveToward(world.Time.SeaEyes, p.Mermaid ? 1f : 0f, dt / EyesTime);

            // (the others' tails lie along the seabed as the player's does)
            foreach (var o in SharedWorld.Others)
                if (o.Present && o.Rig != null && o.Rig.Mermaid)
                {
                    var at = o.Rig.GlobalPosition;
                    float g = world.Terrain.HeightAt(at.X, at.Z) - at.Y;
                    o.Rig.TailRoom = g > -1.8f ? Mathf.Min(g, 0.1f) : float.NaN;
                }
        }

        /// <summary>A mermaid is one only in the sea: carried off, fainting or out on dry land the legs are back at once, in the
        /// shallows with a whirl.</summary>
        void Stay(float dt)
        {
            var p = world.Player;
            if (p.Riding != null || p.Fainted || p.Seated != null || p.OnLadder != null || p.OnCliff || p.Climbing) { Legs(); return; }
            // (out of the water in a leap is no reason; standing on something is)
            dry = !p.Swimming && p.IsOnFloor() ? dry + dt : 0f;
            bool shallow = p.Swimming && Bottom() < StayDepth * p.Rig.Scale.Y;
            if (dry > 0.1f || shallow || (p.Swimming && !InSea(p.GlobalPosition))) Begin(false);
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = w.Player;
            if (!(p.Swimming || p.Mermaid) || p.Riding != null || p.Fainted || !Mine) yield break;
            if (p.Mermaid) yield return PlayerAction.Key(Action, Loc.T("Turn back"), ActionSlot.Context, 5);
            else if (Turning) yield break;
            else yield return PlayerAction.Key(Action, Loc.T("Become a mermaid"), ActionSlot.Context, 5, Problem());
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "mermaid";
        public JsonNode McpState() => new JsonObject
        {
            ["mermaid"] = world.Player.Mermaid, ["turning"] = Turning, ["has_crystal"] = Mine, ["problem"] = Problem(),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("mermaid", "Uses the Crystal of the Sea, as the U key does: into a mermaid (on, default) or back (on: false), while swimming in the " +
                "sea, waiting for the turn. Needs the crystal in the bag (bag_put sea_crystal for tests). Then as diving: input_hold move_forward swims " +
                "where the camera looks, sprint races, jump rises (at the surface: a leap), walk sinks. Answers whether the player is a mermaid, and " +
                "the tail's curl against the floor.", S.Object(("on", S.Bool("Into a mermaid (default) or back."))), async (c, a) =>
            {
                bool on = a.Bool("on", true);
                if (world.Player.Mermaid != on)
                {
                    if (Use() is string no) throw new McpToolException(no);
                    await c.Frames(2);
                    ulong end = Time.GetTicksMsec() + 8000;
                    while (Turning && Time.GetTicksMsec() < end) await c.Frames(1);
                }
                var s = (JsonObject)McpState();
                var room = world.Player.Rig.TailRoom;
                s["floor_below"] = float.IsNaN(room) ? null : Math.Round(-room, 2);
                s["speed"] = Math.Round(world.Player.Velocity.Length(), 2);
                return McpToolResult.Json(s);
            }, mutates: true);
        }
    }
}
