// The living world in a multiplayer game: the train, the horses, the farm animals and the villagers are simulated by one
// game, the authority (the host's; on a dedicated server whoever has been there longest), and every other game shows
// copies of them (Follower) that follow what the authority sends (Net/EntitySync.cs). What a follower's player does to
// them (skip the train, put a rope on a sheep, talk to a villager) is asked of the authority (Ask), which does it for
// them (On) and may tell them something back (Tell). Alone, a game is its own authority and none of this does anything.
//
// The features use this, never the net code: they check Follower, register what may be asked, and look at the players
// (Everyone, the local player and the others the authority simulates for).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Player;

namespace Hearthwick.Core
{
    /// <summary>A player as the living world sees them: the local one or another player's copy.</summary>
    public interface IAvatar
    {
        /// <summary>Their id in the multiplayer game (0 when not in one).</summary>
        int NetId { get; }
        string DisplayName { get; }
        /// <summary>Where they are: their horse when riding.</summary>
        Vector3 Ground { get; }
        Vector3 FacingDir { get; }
        bool Mounted { get; }
        CharacterRig Rig { get; }
        /// <summary>Still in the game (a player who left is gone).</summary>
        bool Present { get; }
    }

    public static class SharedWorld
    {
        /// <summary>Another game simulates the living world: this one shows copies and asks for what it wants done.</summary>
        public static bool Follower;
        /// <summary>Our id in the multiplayer game (0: not in one).</summary>
        public static int MyId;
        /// <summary>The other players (the ones we have heard from).</summary>
        public static readonly List<IAvatar> Others = new();
        /// <summary>The local player is not really in the world (a dedicated host: Net/DedicatedFeature.cs): only the
        /// others count as players here.</summary>
        public static bool LocalAbsent;

        /// <summary>Set by the net feature: sends a request to the authority (verb, arg).</summary>
        public static Action<string, string> SendRequest;
        /// <summary>Set by the net feature: sends a note from the authority (to: a player id or 0 for everyone; verb, data).</summary>
        public static Action<int, string, string> SendEvent;

        static readonly Dictionary<string, Action<IAvatar, string>> requests = new();
        static readonly Dictionary<string, Action<string>> events = new();

        /// <summary>The local player and the others.</summary>
        public static Players Everyone(PlayerCharacter me) => new(me);

        /// <summary>The local player (unless absent) and the others. A struct with its own enumerator: asked every frame by
        /// several features, and a foreach over it makes no garbage (LINQ over it still works).</summary>
        public readonly struct Players : IEnumerable<IAvatar>
        {
            readonly PlayerCharacter me;
            public Players(PlayerCharacter me) { this.me = me; }
            public Enumerator GetEnumerator() => new(me);
            IEnumerator<IAvatar> IEnumerable<IAvatar>.GetEnumerator() => GetEnumerator();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : IEnumerator<IAvatar>
            {
                readonly PlayerCharacter me;
                int i;   // -2 before the start, -1 the local player, then the others
                public Enumerator(PlayerCharacter me) { this.me = me; i = -2; Current = null; }
                public IAvatar Current { get; private set; }
                object System.Collections.IEnumerator.Current => Current;
                public bool MoveNext()
                {
                    if (i == -2) { i = -1; if (!LocalAbsent) { Current = me; return true; } }
                    if (++i < Others.Count) { Current = Others[i]; return true; }
                    i = Others.Count; Current = null;
                    return false;
                }
                public void Reset() { i = -2; Current = null; }
                public void Dispose() { }
            }
        }

        /// <summary>How many players are in the game: the local one (not a hidden dedicated host) and the others.</summary>
        public static int PlayerCount
        {
            get
            {
                int n = LocalAbsent ? 0 : 1;
                foreach (var o in Others) if (o.Present) n++;
                return n;
            }
        }

        /// <summary>Time may be skipped (the train or the cable car skipped or called) only by a player alone in the game:
        /// the clock is everyone's. (Sleeping the night away is agreed on by everyone instead: Player/SleepFeature.cs.) Asked where the key is pressed and again by the authority
        /// that would move the clock.</summary>
        public static bool MaySkipTime => PlayerCount <= 1;
        public static readonly string NoSkip = Loc.N("Others are playing too: time can only be skipped when you play alone.");

        /// <summary>The player nearest to a point (flat distance), and how far.</summary>
        public static IAvatar Nearest(PlayerCharacter me, Vector3 p, out float dist)
        {
            IAvatar best = me;
            var g = ((IAvatar)me).Ground;
            dist = LocalAbsent ? float.MaxValue : new Vector2(g.X - p.X, g.Z - p.Z).Length();
            foreach (var o in Others)
            {
                var q = o.Ground;
                float d = new Vector2(q.X - p.X, q.Z - p.Z).Length();
                if (d < dist) { dist = d; best = o; }
            }
            return best;
        }

        /// <summary>Is anyone within r of p (flat)?</summary>
        public static bool AnyoneNear(PlayerCharacter me, Vector3 p, float r)
        {
            Nearest(me, p, out float d);
            return d < r;
        }

        /// <summary>A player by their id (ours: the local player), or null.</summary>
        public static IAvatar ById(PlayerCharacter me, int id)
        {
            if (id == 0) return null;
            if (id == MyId) return me;
            foreach (var o in Others) if (o.NetId == id) return o;
            return null;
        }

        // ---- requests: a follower asks, the authority does it

        /// <summary>The authority does this when a follower asks (who asked, the argument).</summary>
        public static void On(string verb, Action<IAvatar, string> handler) => requests[verb] = handler;

        /// <summary>As a follower: asks the authority to do this, and true. Otherwise false: do it yourself.</summary>
        public static bool Ask(string verb, string arg = "")
        {
            if (!Follower) return false;
            SendRequest?.Invoke(verb, arg ?? "");
            return true;
        }

        /// <summary>The net feature hands the authority a request.</summary>
        public static void Handle(IAvatar who, string verb, string arg)
        {
            if (Follower || who == null || !requests.TryGetValue(verb, out var h)) return;
            try { h(who, arg); }
            catch (Exception e) { GD.PrintErr($"[shared] {verb} {arg}: {e.Message}"); }
        }

        // ---- events: the authority tells the followers

        /// <summary>A follower does this when the authority tells it (the data).</summary>
        public static void OnEvent(string verb, Action<string> handler) => events[verb] = handler;

        /// <summary>As the authority: tells one player (null: every follower). The local player is told here and now.</summary>
        public static void Tell(IAvatar to, string verb, string data)
        {
            if (Follower) return;
            if (to == null) { SendEvent?.Invoke(0, verb, data); return; }
            if (to is PlayerCharacter || to.NetId == MyId) { HandleEvent(verb, data); return; }
            SendEvent?.Invoke(to.NetId, verb, data);
        }

        public static void HandleEvent(string verb, string data)
        {
            if (!events.TryGetValue(verb, out var h)) return;
            try { h(data); }
            catch (Exception e) { GD.PrintErr($"[shared] event {verb}: {e.Message}"); }
        }

        /// <summary>Out of the multiplayer game: this game is its own authority again.</summary>
        public static void Reset()
        {
            Follower = false;
            MyId = 0;
            Others.Clear();
            SendRequest = null;
            SendEvent = null;
        }
    }

    /// <summary>A copy that follows another game's updates: eases toward the last state, carried forward by its speed for
    /// a moment (updates come about ten times a second), and snaps after a big jump.</summary>
    public struct NetFollow
    {
        public Vector3 Pos;
        public float Yaw, Speed;
        public bool Has;
        double t;

        public void Set(Vector3 pos, float yaw, float speed)
        {
            Pos = pos; Yaw = yaw; Speed = speed; Has = true;
            t = Time.GetTicksMsec() / 1000.0;
        }

        /// <summary>Where the copy should be now, from where it is: (position, yaw).</summary>
        public (Vector3, float) Step(Vector3 cur, float curYaw, float dt, float snap = 8f)
        {
            if (!Has) return (cur, curYaw);
            float age = (float)Math.Min(Time.GetTicksMsec() / 1000.0 - t, 0.25);
            var fwd = new Vector3(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
            var want = Pos + fwd * (Speed * age);
            if (cur.DistanceTo(want) > snap) return (want, Yaw);
            float k = 1f - Mathf.Exp(-dt * 10f);
            return (cur.Lerp(want, k), Mathf.LerpAngle(curYaw, Yaw, k));
        }
    }
}
