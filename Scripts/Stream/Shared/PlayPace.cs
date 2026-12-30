// How much picture the line takes, worked out by itself (PlayScreen asks for it): a line that cannot carry what was chosen has the pictures
// lie waiting, so they come later and later. Then a lighter one is asked for, and after a good while something finer again, as far as what
// was chosen; each time that turns out too much the next try waits longer.
using System;

namespace Hearthwick.Stream
{
    public sealed class PlayPace
    {
        /// <summary>Pictures this much late (ms) lie waiting somewhere; the least there is asked for (kbit/s).</summary>
        public const double Late = 300;
        public const int Least = 2500;

        double lateSince = double.NaN, fineSince = double.NaN, wait = 12, raisedAt = double.NegativeInfinity;
        int wished;

        public int Kbps { get; private set; }

        /// <summary>Every now and then: the time (s), how long they lie waiting on the line (ms: PlayConnection.Waiting), what was chosen and what comes in (kbit/s). True: Kbps is another now.</summary>
        public bool Step(double now, double age, int chosen, double coming)
        {
            if (wished != chosen) { wished = Kbps = chosen; wait = 12; lateSince = fineSince = double.NaN; return false; }
            if (double.IsNaN(age)) return false;
            if (age > Late)
            {
                fineSince = double.NaN;
                if (double.IsNaN(lateSince)) lateSince = now;
                if (now - lateSince < 1 || Kbps <= Least) return false;
                if (now - raisedAt < 20) wait = Math.Min(wait * 2, 100);
                Kbps = Math.Clamp((int)(coming * 0.75), Math.Max(Least, Kbps / 4), Math.Max(Least, (int)(Kbps * 0.7)));   // (what comes in is what the line carries)
                lateSince = now + 2;   // (what lay waiting has to come first)
                return true;
            }
            lateSince = double.NaN;
            if (Kbps >= wished) return false;
            if (double.IsNaN(fineSince)) fineSince = now;
            if (now - fineSince < wait) return false;
            Kbps = Math.Min(wished, (int)(Kbps * 1.5));
            fineSince = double.NaN;
            raisedAt = now;
            return true;
        }
    }
}
