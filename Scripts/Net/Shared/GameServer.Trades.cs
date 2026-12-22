// Trades between two players (PlayerTrade/: a trade window, as in an MMO). The server keeps each trade, so both games see
// the same one and the swap happens in both or in neither. A player opens one with another near them (TradeOpen); each
// side says what it puts in (TradeOffer: the server passes the text on and never reads it, what is in a bag being each
// game's own) and agrees to the trade as it stands (TradeAgree, with the version it saw). Any change to either side
// takes both agreements back; once both agree to the same version, both hear it (TradeDone) and each game swaps its own
// half. Closing the window, walking apart or leaving the game ends it without a trade (TradeClosed, with why).
// Every trade has a number of its own, and what a game says names it: a word about a trade that has ended (still on its
// way when it closed) never counts toward the next one.
using System.Collections.Generic;

namespace Hearthwick.Net
{
    public sealed partial class GameServer
    {
        sealed class TradeSession
        {
            public int Id;
            public Player A, B;
            public string OfferA = "", OfferB = "";
            public bool AgreeA, AgreeB;
            /// <summary>Goes up with every change to either side (an agreement names the one it agrees to).</summary>
            public int Version = 1;
            public Player Other(Player p) => p == A ? B : A;
        }

        /// <summary>The open trades, under both players' ids.</summary>
        readonly Dictionary<int, TradeSession> trades = new();
        int tradeNext = 1;
        double tradeAcc;

        /// <summary>Why a trade ended, as the games know it (anything else reads as closed).</summary>
        static readonly HashSet<string> tradeEnds = new() { "closed", "busy", "far", "left", "gone" };

        /// <summary>How many trades are open now (tests).</summary>
        public int TradeCount => trades.Count / 2;

        /// <summary>Are two players within r of each other (on the ground)? One who has not said where they are yet is.</summary>
        static bool Near(Player a, Player b, float r)
        {
            if (!a.HasState || !b.HasState) return true;
            float dx = a.State.X - b.State.X, dz = a.State.Z - b.State.Z;
            return dx * dx + dz * dz <= r * r;
        }

        /// <summary>This player's trade, if it is the one named.</summary>
        TradeSession TradeOf(Player p, int id) => trades.TryGetValue(p.Conn.Id, out var t) && t.Id == id ? t : null;

        void TradeOpen(Player p, int with)
        {
            if (p.Hidden) return;
            if (trades.TryGetValue(p.Conn.Id, out var had))
            {
                // (asked again with the window open: they hear how it stands)
                if (had.Other(p).Conn.Id == with) { SendTrade(had, p); return; }
                EndTrade(had, p, "closed");
            }
            if (!players.TryGetValue(with, out var o) || !o.Joined || o.Hidden || o == p) { TradeClosedTo(p, 0, with, "gone"); return; }
            if (trades.ContainsKey(with)) { TradeClosedTo(p, 0, with, "busy"); return; }
            if (!Near(p, o, NetInfo.TradeReach)) { TradeClosedTo(p, 0, with, "far"); return; }
            var t = new TradeSession { Id = tradeNext++, A = p, B = o };
            trades[p.Conn.Id] = trades[with] = t;
            Log($"{p.Name} opened a trade with {o.Name}");
            SendTrade(t);
        }

        void TradeOffer(Player p, int id, string offer)
        {
            if (TradeOf(p, id) is not TradeSession t) return;
            offer ??= "";
            if (offer.Length > NetInfo.OfferMax) { SendTrade(t, p); return; }
            if (offer == (p == t.A ? t.OfferA : t.OfferB)) return;
            if (p == t.A) t.OfferA = offer; else t.OfferB = offer;
            t.Version++;
            t.AgreeA = t.AgreeB = false;
            SendTrade(t);
        }

        void TradeAgree(Player p, int id, int version, bool yes)
        {
            if (TradeOf(p, id) is not TradeSession t) return;
            // (it changed since they looked: they agreed to something that is no longer there)
            if (version != t.Version) { SendTrade(t, p); return; }
            if (p == t.A) t.AgreeA = yes; else t.AgreeB = yes;
            if (!(t.AgreeA && t.AgreeB)) { SendTrade(t); return; }
            trades.Remove(t.A.Conn.Id);
            trades.Remove(t.B.Conn.Id);
            Log($"{t.A.Name} and {t.B.Name} traded");
            t.A.Conn.Send(w.Begin(Msg.TradeDone).Int(t.Id).Int(t.B.Conn.Id).Str(t.OfferA).Str(t.OfferB).Bytes(), true);
            t.B.Conn.Send(w.Begin(Msg.TradeDone).Int(t.Id).Int(t.A.Conn.Id).Str(t.OfferB).Str(t.OfferA).Bytes(), true);
        }

        void TradeClose(Player p, int id, string why)
        {
            if (TradeOf(p, id) is TradeSession t) EndTrade(t, p, why);
        }

        /// <summary>Ends a trade without a swap: by (who ended it) is not told; nobody: both are.</summary>
        void EndTrade(TradeSession t, Player by, string why)
        {
            trades.Remove(t.A.Conn.Id);
            trades.Remove(t.B.Conn.Id);
            if (!tradeEnds.Contains(why ?? "")) why = "closed";
            if (by != t.A) TradeClosedTo(t.A, t.Id, t.B.Conn.Id, why);
            if (by != t.B) TradeClosedTo(t.B, t.Id, t.A.Conn.Id, why);
        }

        void TradeClosedTo(Player p, int id, int with, string why) => p.Conn.Send(w.Begin(Msg.TradeClosed).Int(id).Int(with).Str(why).Bytes(), true);

        /// <summary>How a trade stands, to both sides (or to one), each with their own offer first.</summary>
        void SendTrade(TradeSession t, Player only = null)
        {
            if (only == null || only == t.A)
                t.A.Conn.Send(w.Begin(Msg.TradeState).Int(t.Id).Int(t.B.Conn.Id).Int(t.Version).Str(t.OfferA).Str(t.OfferB).Bool(t.AgreeA).Bool(t.AgreeB).Bytes(), true);
            if (only == null || only == t.B)
                t.B.Conn.Send(w.Begin(Msg.TradeState).Int(t.Id).Int(t.A.Conn.Id).Int(t.Version).Str(t.OfferB).Str(t.OfferA).Bool(t.AgreeB).Bool(t.AgreeA).Bytes(), true);
        }

        /// <summary>Twice a second: a trade whose two sides walked (or were carried) apart ends.</summary>
        void StepTrades(double dt)
        {
            if (trades.Count == 0 || (tradeAcc += dt) < 0.5) return;
            tradeAcc = 0;
            var apart = new List<TradeSession>();
            foreach (var (id, t) in trades)
                if (id == t.A.Conn.Id && !Near(t.A, t.B, NetInfo.TradeKeep)) apart.Add(t);
            foreach (var t in apart) EndTrade(t, null, "far");
        }
    }
}
