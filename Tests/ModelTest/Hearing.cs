// What an AI agent has heard and not answered (Scripts/Agents/Model/Hearing.cs): said while it thinks, said in the middle of several things
// done in one go, passed over, answered by somebody else.
using System.Linq;
using Hearthwick.Agents.Model;

static partial class Program
{
    static void HearingChecks()
    {
        string[] others = { "Yarrow", "Fern", "Jan Piet" };
        Check(Hearing.Whom("teasel, kom eens", "Teasel", others) == Hearing.To.Me && Hearing.Whom("kom eens", "Teasel", others) == Hearing.To.Everyone
              && Hearing.Whom("Yarrow kom eens", "Teasel", others) == Hearing.To.SomebodyElse && Hearing.Whom("Yarrow en Teasel!", "Teasel", others) == Hearing.To.Me
              && Hearing.Whom("the ferns are green", "Teasel", others) == Hearing.To.Everyone && Hearing.Whom("jan piet?", "Teasel", others) == Hearing.To.SomebodyElse, "to whom a line is said");

        // a step that waits: something said while it runs ends it, and it goes on once that was read
        var h = new Hearing();
        h.Begins(0); h.Heard(1, 5, "Fern", "hoi", calls: true, asks: true, mine: true);
        Check(h.Called(5), "a wait ends when somebody speaks");
        Check(h.Answers(5).Count == 0 && h.Shown == 1, "and the line goes along");
        // the second call of the same go: the agent has not read it yet
        h.Begins(5.02);
        Check(h.Called(5.02), "what is done in the same go does not hold the answer up");
        h.Answers(5.1);
        // it has read it, and answers
        h.Begins(8); h.Spoke(2);
        Check(!h.Called(8) && h.Answers(8).Count == 0 && h.LeftUnanswered(8) == 0, "answered: nothing waits any more");
        h.Begins(8.1);
        Check(!h.Called(8.1), "and the next walk is waited for");
        h.Answers(20);

        // said while it thinks: the next step was chosen without knowing of it
        h.Heard(3, 22, "Fern", "kom mee", calls: true, asks: true, mine: true);
        h.Begins(24);
        Check(h.Called(24), "said between two steps: the next one does not wait first");
        h.Answers(24);
        Check(h.LeftUnanswered(24) == 1, "a turn that ends on it leaves it unanswered");
        // read, and passed over: once more, and then no more
        h.Begins(27);
        Check(h.Called(27), "read and passed over: it is not kept waiting through another walk");
        Check(h.Answers(27).Single().Text == "kom mee", "it is brought up again");
        h.Begins(30);
        Check(!h.Called(30) && h.Answers(31).Count == 0 && h.LeftUnanswered(31) == 0, "but only once");

        // something said in one go with what it has not read yet is no answer to it
        h.Clear(10);
        h.Begins(40); h.Heard(11, 41, "Fern", "waar ben je?", calls: true, asks: true, mine: true); h.Answers(41);
        h.Begins(41.01); h.Spoke(12); h.Answers(41.01);
        Check(h.Owed(42).Count() == 1, "a line of its own from before it read that is no answer");

        // said to everybody: whoever answers first does
        h.Clear(20);
        h.Begins(50); h.Heard(21, 51, "Fern", "wie gaat er mee?", calls: true, asks: true); h.Answers(51);
        h.Begins(54);
        Check(!h.Called(54), "said to all of them: it does not break off what it does for it again");
        h.OtherAnswered();
        Check(h.Answers(55).Count == 0, "another one answered");
        h.Heard(22, 60, "Fern", "Teasel?", calls: true, asks: true, mine: true);
        h.OtherAnswered();
        Check(h.Owed(61).Count() == 1 && !h.Owed(60 + Hearing.Stale + 1).Any(), "but not for one who was named; and talk moves on");
    }
}
