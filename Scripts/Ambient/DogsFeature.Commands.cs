// What a person tells their own dogs, and how a pack of them keeps out of each other's way.
//
// Stay: V facing one's own dog tells it to stay (Dog.Staying): it keeps its place, sits, after a while lies down, and
// waits there (through a train ride, a reload: it is saved) until its person faces it and presses V again, or calls it
// from the pause menu's card (DogNameCard), from anywhere: then it comes running, or turns up behind them when they are
// far off. Let go: the card's "Let go..." (twice, to be sure) gives the dog back to the wild: no collar, no name tag,
// it keeps the name it was given and roams with a pack of its own round where it was let go (Dog.freed; saved so, with
// where it roams, and its name told to newcomers), greeting people like any wild dog, until someone tames it again
// (and it is then whoever tames it's). Only its person tells it either; the game that thinks for the dogs does it (a
// follower asks "dog_stay": index|1 or 0, "dog_release": index), and the copies hear it in the dog's record
// (Dog.FlagStay, FlagTamed).
//
// Spread: while its person stands still with two or more of their dogs at their heels, each dog sits at its own place
// in an arc round their front and sides (Dog.arc), an even step apart, so one can turn to any of them (to pet it or give
// it a treat) and no two sit on each other. The arc is laid out once they have stood still a moment and kept until they
// walk on, step a little way off or turn right round, so turning a little does not set the pack moving; a dog keeps the
// side of the arc it came from.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature
    {
        public const string StayAction = "dog_stay";
        /// <summary>The arc round a person standing still: from this many degrees on their left round to as many on their
        /// right, this far off (and a little farther with more dogs, so they stay a good step apart).</summary>
        const float ArcSpan = 115f, ArcRadius = 1.25f, ArcGrow = 0.1f;

        void InitCommands()
        {
            GameInput.Define(StayAction, Godot.Key.V);
            SharedWorld.On("dog_stay", (who, arg) =>
            {
                var parts = arg.Split('|');
                if (parts.Length == 2) Stay(DogAt(parts[0]), who, parts[1] == "1");
            });
            SharedWorld.On("dog_release", (who, arg) => Release(DogAt(arg), who));
        }

        // ---- telling a dog

        /// <summary>One's own tame dog V would tell to stay (or call along) now (null: none).</summary>
        public Dog StayFocus => world?.Focus is Dog d && Mine(d) && d.Visible && world.Mode == GameMode.Play && world.Player.ControlsEnabled ? d : null;

        /// <summary>Every frame (Tick): V on one's own dog.</summary>
        void Commands()
        {
            if (GameInput.JustPressed(StayAction) && StayFocus is Dog d) AskStay(d, !d.Staying);
        }

        /// <summary>This game's player tells their dog to stay (or calls it along).</summary>
        public void AskStay(Dog d, bool stay)
        {
            if (d == null || !Mine(d)) return;
            // (a little wave of the hand to it)
            var p = world.Player;
            if (p.Seated == null && p.Riding == null && !p.Swimming && p.Rig.Pose == RigPose.Normal)
            {
                p.Rig.Pose = RigPose.Wave;
                GetTree().CreateTimer(0.7).Timeout += () => { if (p.Rig.Pose == RigPose.Wave) p.Rig.Pose = RigPose.Normal; };
            }
            if (!SharedWorld.Ask("dog_stay", $"{d.Index}|{(stay ? 1 : 0)}")) Stay(d, Me, stay);
        }

        /// <summary>This game's player lets their dog go, back into the wild.</summary>
        public void AskRelease(Dog d)
        {
            if (d == null || !Mine(d)) return;
            if (!SharedWorld.Ask("dog_release", d.Index.ToString())) Release(d, Me);
        }

        /// <summary>A dog is told to stay, or called along (the game that thinks for the dogs does this; only its person may).</summary>
        public void Stay(Dog d, IAvatar who, bool stay)
        {
            if (d == null || who == null || SharedWorld.Follower || !d.Tamed) return;
            if (d.OwnerName != who.DisplayName) { SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is {1}'s {2}: it listens only to them."), d.DogName, d.OwnerName, NetToast.Word(d.Kind))); return; }
            if (d.Staying == stay) return;
            d.Staying = stay;
            d.restT = 0f;
            d.Goal = null; d.Way.Clear();
            d.arc = null;
            if (stay) d.Pose = DogPose.Sit;
            else { d.gladT = 4f; d.joinCool = 0f; }
            SharedWorld.Tell(who, "toast", NetToast.Pack(stay ? Loc.N("{0} stays here.") : Loc.N("{0} comes along again."), d.DogName));
        }

        /// <summary>A tame dog goes back to the wild (the game that thinks for the dogs does this; only its person may).</summary>
        public void Release(Dog d, IAvatar who)
        {
            if (d == null || who == null || SharedWorld.Follower || !d.Tamed) return;
            if (d.OwnerName != who.DisplayName) { SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is {1}'s {2}: only they can let it go."), d.DogName, d.OwnerName, NetToast.Word(d.Kind))); return; }
            string name = d.DogName;
            var pos = d.GlobalPosition;
            d.SetOwner(null, null);
            d.freed = true;
            // a pack of its own, on the ground where it stands; it keeps its distance from its old person for a while
            d.Leader = null;
            d.Home = d.Origin = new Vector3(pos.X, 0, pos.Z);
            d.Range = 16f + R(10f);
            d.roamT = 60f + R(90f);
            d.wild = WIdle; d.wildT = 0.5f + R(1f); d.greetCool = 25f;
            d.Goal = null; d.Way.Clear(); d.Push = Vector3.Zero;
            d.noWay = false; d.lostT = d.farT = d.petT = d.treatT = d.restT = d.gladT = 0f;
            d.petBy = null; d.treatBy = null; d.Munching = false;
            d.Pose = DogPose.Stand; d.Happy = false; d.Face = null;
            SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} trots off into the wild. Look after yourself, {0}!"), name));
        }

        // ---- the arc round a person standing still

        /// <summary>Their standing still (Walked, for each player): the arc's place and facing, kept until they walk on,
        /// step a little way off or turn right round.</summary>
        static void Rested(Trace t, IAvatar who, Vector3 p, bool inside, float dt)
        {
            if (inside || who.Mounted || t.Speed > 0.4f) { t.StillT = 0f; t.RestAt = null; return; }
            t.StillT += dt;
            if (t.StillT < 0.5f) return;
            var f = who.FacingDir; f.Y = 0f;
            if (f.LengthSquared() < 1e-4f) return;
            f = f.Normalized();
            if (t.RestAt is Vector3 ra && Flat(p - ra) < 1f && f.Dot(t.RestDir) > 0.4f) return;
            t.RestAt = p; t.RestDir = f; t.RestId++;
        }

        readonly Dictionary<IAvatar, List<Dog>> followers = new();

        /// <summary>Each physics step: which place in the arc each person's dogs sit at (laid out again when the arc moved
        /// or the pack changed).</summary>
        void Spread()
        {
            foreach (var l in followers.Values) l.Clear();
            foreach (var d in Dogs)
            {
                if (!d.Tamed || d.Staying || d.Person == null || d.Waiting || d.treatT > 0f) { d.arc = null; continue; }
                if (!followers.TryGetValue(d.Person, out var l)) followers[d.Person] = l = new List<Dog>();
                l.Add(d);
            }
            foreach (var (who, pack) in followers)
            {
                var t = Track(who);
                if (pack.Count < 2 || t.RestAt is not Vector3 at)
                {
                    foreach (var d in pack) d.arc = null;
                    t.ArcId = -1;
                    continue;
                }
                if (t.ArcId == t.RestId && t.ArcCount == pack.Count && pack.All(d => d.arc != null)) continue;
                t.ArcId = t.RestId; t.ArcCount = pack.Count;
                var dir = t.RestDir;
                // (each keeps the side it is on: the one most to the left takes the leftmost place, and so on)
                float Side(Dog d)
                {
                    var v = d.GlobalPosition - at; v.Y = 0f;
                    return v.LengthSquared() < 1e-4f ? 0f : Mathf.Atan2(dir.Cross(v).Y, dir.Dot(v));
                }
                var order = pack.OrderBy(Side).ToList();
                int n = order.Count;
                float r = ArcRadius + ArcGrow * n, span = Mathf.DegToRad(ArcSpan);
                for (int i = 0; i < n; i++)
                {
                    float a = -span + 2f * span * (i + 0.5f) / n;
                    order[i].arc = ArcSpot(at, dir, a, r);
                }
            }
        }

        /// <summary>A place in the arc a dog may sit at (near the ideal one when that is in water, a wall, a fence...).</summary>
        Vector3? ArcSpot(Vector3 at, Vector3 dir, float angle, float r)
        {
            foreach (var (da, dr) in new[] { (0f, 0f), (0f, 0.45f), (0.18f, 0f), (-0.18f, 0f), (0f, -0.3f), (0.3f, 0.45f), (-0.3f, 0.45f) })
                if (Stand(at + dir.Rotated(Vector3.Up, angle + da) * (r + dr), out var q)) return q;
            return null;
        }

        // ---- MCP

        void RegisterCommandTools(McpRegistry r)
        {
            r.Add("dog_stay", "Tells one of the player's own dogs to stay where it is, or calls it along again (as V facing it, or the pause menu's dog card, " +
                "which works from anywhere): the nearest of theirs, or the one with this index. stay: true / false (default: the other of what it does now). " +
                "A dog that stays sits (and later lies) where it was told and is saved so; called along, it comes running, or turns up behind the player when far off.",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest of the player's.")), ("stay", S.Bool("Stay (true) or come along (false)."))),
                async (c, a) =>
                {
                    var pick = MyDog(a);
                    bool stay = a.Has("stay") ? a.Bool("stay", true) : !pick.Staying;
                    AskStay(pick, stay);
                    await c.WaitUntil(() => pick.Staying == stay, 5, "the dog to hear it");
                    return McpToolResult.Json(Describe(pick));
                }, mutates: true);
            r.Add("dog_release", "Lets one of the player's own dogs go, back into the wild (as the pause menu's dog card: Let go...): the one with this index, or " +
                "the nearest of theirs. It loses its collar, roams with a pack of its own from where it is and can be tamed again by anyone.",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest of the player's."))), async (c, a) =>
                {
                    var pick = MyDog(a);
                    CloseCard(pick);
                    AskRelease(pick);
                    await c.WaitUntil(() => !pick.Tamed, 5, "the dog to be let go");
                    return McpToolResult.Json(Describe(pick));
                }, mutates: true);
        }

        Dog MyDog(McpArgs a)
        {
            var p = Me.Ground;
            Dog pick = a.OptInt("index") is int i
                ? (i >= 0 && i < Dogs.Count ? Dogs[i] : throw new McpToolException("no such dog (dog_list)"))
                : MyDogs.OrderBy(x => Flat(x.GlobalPosition - p)).FirstOrDefault() ?? throw new McpToolException("the player has no dog: tame one first (dog_tame)");
            if (!Mine(pick)) throw new McpToolException(pick.Tamed ? $"{pick.DogName} is {pick.OwnerName}'s {pick.Kind}" : $"the {pick.Kind} is wild");
            return pick;
        }
    }
}
