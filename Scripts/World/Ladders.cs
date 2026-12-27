// Ladders: what can be climbed hand over hand. Whoever has a ladder standing in the world (a lot's "ladder" props:
// Building/LotNode.cs; the windmill: WorldDecor.Windmill.cs) registers it here with where the climber's feet are at its
// foot and at its top, which way the climber faces and where they step off. The player walks into one to get on
// (Player/PlayerCharacter.Ladder.cs); residents climb the ones in their house along their paths (Villagers/Resident.cs).
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.World
{
    public sealed class Ladder
    {
        /// <summary>Whose ladder it is (Ladders.RemoveOf takes them all away again).</summary>
        public object Owner;
        public string Name = "ladder";
        /// <summary>Where the climber's feet are at the bottom and at the top (world).</summary>
        public Vector3 Foot, Top;
        /// <summary>The climber's facing: toward the ladder (a yaw of y faces (-sin y, 0, -cos y)).</summary>
        public float Yaw;
        /// <summary>Where one stands after stepping off the top.</summary>
        public Vector3 Exit;
        /// <summary>Coming from above: how near the hatch (half the side of a square round Top, along the ladder's own axes)
        /// one gets on.</summary>
        public float TopReach = 0.8f;
        /// <summary>From how far round its foot one gets on.</summary>
        public float FootReach = 0.6f;
        /// <summary>Can it be climbed right now? (Null: always.)</summary>
        public Func<bool> Usable;

        public float Height => Top.Y - Foot.Y;
        public Vector3 Facing => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
        /// <summary>Where the feet are, s metres up the ladder.</summary>
        public Vector3 At(float s) => Foot.Lerp(Top, Mathf.Clamp(s / Mathf.Max(Height, 0.01f), 0f, 1f));
    }

    public static class Ladders
    {
        static readonly List<Ladder> all = new();
        public static IReadOnlyList<Ladder> All => all;

        public static void Add(Ladder l) => all.Add(l);
        public static void RemoveOf(object owner) => all.RemoveAll(l => ReferenceEquals(l.Owner, owner));

        /// <summary>The ladder to get on from p: at its foot when pushing toward it (wish, the way the player wants to go), or
        /// by its hatch when heading for the hole, or falling into it. FromTop tells which.</summary>
        public static Ladder Grab(Vector3 p, Vector3 wish, bool falling, out bool fromTop)
        {
            fromTop = false;
            bool pushing = wish.LengthSquared() >= 0.04f;
            if (!pushing && !falling) return null;
            var dir = pushing ? wish.Normalized() : Vector3.Zero;
            foreach (var l in all)
            {
                if (l.Usable != null && !l.Usable()) continue;
                // at the foot: standing by it, walking into it
                var d = l.Foot - p;
                if (pushing && Mathf.Abs(d.Y) < 0.6f && new Vector2(d.X, d.Z).Length() < l.FootReach && dir.Dot(l.Facing) > 0.5f) return l;
                // by the hatch: at the floor above (or just stepped off its edge), heading for the hole
                d = l.Top - p;
                if (d.Y > 0.9f || d.Y < -0.5f) continue;
                var f = l.Facing; var side = new Vector3(f.Z, 0, -f.X);
                if (Mathf.Abs(d.Dot(f)) > l.TopReach || Mathf.Abs(d.Dot(side)) > l.TopReach) continue;
                var flat = new Vector3(d.X, 0, d.Z);
                if (falling || flat.LengthSquared() < 0.01f || (pushing && dir.Dot(flat.Normalized()) > 0.3f)) { fromTop = true; return l; }
            }
            return null;
        }
    }

    [GameFeature("ladders", 310)]
    public sealed class LaddersFeature : IGameFeature
    {
        public void Init(GameWorld world) { }

        public void RegisterMcp(McpRegistry reg)
        {
            reg.AddSync("ladder_list", "The ladders that can be climbed (a lot's ladder props, the windmill's): foot, top, where one steps off, " +
                "the yaw one climbs facing. Walk into a ladder's foot to climb it (input_hold move_forward with the camera behind the " +
                "player), or toward its hatch from above to climb down. on_ladder / ladder_height tell where the player is on one.",
                S.Object(), (c, a) =>
            {
                var arr = new JsonArray();
                foreach (var l in Ladders.All)
                    arr.Add(new JsonObject
                    {
                        ["name"] = l.Name, ["foot"] = McpCtx.V3(l.Foot), ["top"] = McpCtx.V3(l.Top), ["exit"] = McpCtx.V3(l.Exit),
                        ["yaw_deg"] = Math.Round(Mathf.RadToDeg(l.Yaw), 1), ["usable"] = l.Usable == null || l.Usable(),
                    });
                var p = c.W.Player;
                return McpToolResult.Json(new JsonObject
                {
                    ["ladders"] = arr, ["on_ladder"] = p.OnLadder?.Name, ["ladder_height"] = p.OnLadder != null ? Math.Round(p.LadderHeight, 2) : null,
                });
            });
        }
    }
}
