// What an AI agent has heard said to it, whether it knows of it yet and whether it has answered (engine-free; AgentFeature.cs, docs/agents.md,
// Hearing the chat). The chat goes along with a tool's answer, but that the game handed it over does not mean the agent has read it:
//  - it may have been said while the agent was thinking, so the next thing it does was chosen without knowing of it;
//  - an agent often does several things in one go, and reads none of their answers before the last of them is done.
// So nothing that takes long goes on (Called) while there is a line for it that it cannot have read, or one it has read and passed over.
// Who spoke to it and got no answer is brought up once more (Owed).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Hearthwick.Agents.Model
{
    public sealed class Hearing
    {
        /// <summary>Seconds: what an agent does this soon after the last answer was settled on before it read that answer (a model takes longer
        /// than that to begin, and a client sends the calls of one go right after each other).</summary>
        public const double OneGo = 0.4;
        /// <summary>Seconds after which a line no longer waits for an answer: talk has moved on.</summary>
        public const double Stale = 150;

        /// <summary>To whom a line is said.</summary>
        public enum To { Me, Everyone, SomebodyElse }

        public sealed class Line
        {
            public long Seq;
            public double At;
            public string From, Text;
            /// <summary>It is for this agent alone to answer: it names it, or there is no other agent who could.</summary>
            public bool Mine;
            public bool BroughtUp;
        }

        readonly List<Line> owed = new();
        long called, last, shown, read;
        double lastAnswer = double.NegativeInfinity;

        /// <summary>To whom a line is said, by the names in it.</summary>
        public static To Whom(string text, string me, IEnumerable<string> others)
        {
            bool Names(string n) => !string.IsNullOrWhiteSpace(n) && Regex.IsMatch(text ?? "", $@"(?<!\w){Regex.Escape(n)}(?!\w)", RegexOptions.IgnoreCase);
            return Names(me) ? To.Me : others.Any(Names) ? To.SomebodyElse : To.Everyone;
        }

        /// <summary>A line was heard (seq goes up). calls: it is for this agent, and ends what it waits for; asks: somebody waits for an answer.</summary>
        public void Heard(long seq, double now, string from, string text, bool calls, bool asks = false, bool mine = false)
        {
            last = seq;
            if (calls) called = seq;
            if (asks) owed.Add(new Line { Seq = seq, At = now, From = from, Text = text, Mine = mine });
        }

        /// <summary>The agent said something: whoever it had read has their answer.</summary>
        public void Spoke(long seq) { last = seq; owed.RemoveAll(l => l.Seq <= read); }

        /// <summary>Another agent said something: what was said to everybody is answered.</summary>
        public void OtherAnswered() => owed.RemoveAll(l => !l.Mine);

        /// <summary>A tool begins that was asked for at this time.</summary>
        public void Begins(double asked)
        {
            if (asked - lastAnswer > OneGo) read = shown;
        }

        /// <summary>A tool's answer goes out with all that was heard so far. The lines to bring up again: read a step ago, and passed over.</summary>
        public List<Line> Answers(double now)
        {
            var l = Passed(now).ToList();
            foreach (var x in l) x.BroughtUp = true;
            shown = last;
            lastAnswer = now;
            return l;
        }

        IEnumerable<Line> Passed(double now) => Owed(now).Where(l => !l.BroughtUp && l.Seq <= read);

        /// <summary>The lines nobody has answered yet.</summary>
        public IEnumerable<Line> Owed(double now) => owed.Where(l => now - l.At < Stale);

        /// <summary>The agent has to hear or answer somebody now: whatever takes long ends, and goes on after that.</summary>
        public bool Called(double now) => called > read || Passed(now).Any(l => l.Mine);

        /// <summary>The last line that went out with an answer.</summary>
        public long Shown => shown;

        /// <summary>Lines it was shown at the end of its turn, and did not answer (asked between turns).</summary>
        public int LeftUnanswered(double now) => Owed(now).Count(l => l.Mine && !l.BroughtUp && l.Seq <= shown);

        /// <summary>All there is has been read (the inbox), or is of no more matter (somebody else's body).</summary>
        public void Clear(long seq) { owed.Clear(); called = last = shown = read = seq; }
        public void ShownAll() => shown = last;
    }
}
