// The AI agents' notebook (Scripts/Agents/Model/Notebook.cs): writing, the one plan, what goes when it is full, looking
// things up by words, what comes along with a name, the first page, the file.
using System;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Agents.Model;

static partial class Program
{
    static void NotebookChecks()
    {
        var b = new Notebook();
        Note W(string kind, string about, string text, int day = 5, double hour = 9, int? id = null) => b.Write(kind, about, text, day, hour, id, out _);
        string Why(Action a) { try { a(); return null; } catch (ArgumentException e) { return e.Message; } }

        var plan = W("plan", null, "Row to Crowcross for  spruce\nhoney");
        Check(plan.Text == "Row to Crowcross for spruce honey" && plan.About == null, "a note is one line");
        var plan2 = W("plan", null, "Sell the honey to Oda", 5, 11);
        Check(plan2 == plan && b.Notes.Count(n => n.Kind == "plan") == 1 && plan.Text.StartsWith("Sell"), "there is one plan, a new one takes its place");
        var owe = W("promise", "Bram", "Bring Bram three pieces of amber", 4, 14.5);
        var likes = W("person", "Bram", "Likes fishing at night, keeps goats", 2);
        var ble = W("person", "Bramble", "A dog, not a person", 5);
        var both = W("fact", "Bram and Yarrow", "They race up Mount Emberly every morning", 3);
        var oysters = W("place", "oyster bed", "Twelve oysters off the beach east of the harbour, 6 m down", 5, 10);
        var again = W("place", "Oyster bed", "twelve oysters off the beach, east of the harbour; 6 m down", 6, 8);
        Check(again == oysters && oysters.Day == 6 && b.Notes.Count == 6, $"the same thing said again is the same note ({b.Notes.Count})");
        var fixedOne = W(null, null, "Likes fishing at night, keeps sheep", 6, 9, likes.Id);
        Check(fixedOne == likes && likes.Kind == "person" && likes.About == "Bram" && likes.Text.EndsWith("sheep"), "a note written over keeps its kind and whom it is about");
        Check(Why(() => W("person", "x", "")) != null && Why(() => W("secret", null, "x")).Contains("plan, promise") && Why(() => W("fact", null, new string('x', Notebook.MaxText + 1))).Contains("300")
            && Why(() => W("fact", null, "x", id: 999)).Contains("999") && b.Notes.Count == 6, "what cannot be noted says why and changes nothing");

        // whom a name brings up
        Check(b.On("bram").SequenceEqual(new[] { owe, likes, both }), "a name brings its promises first, then the newest; not Bramble's: " + string.Join(" | ", b.On("bram").Select(n => n.Text)));
        Check(b.On("Bramble").Single() == ble && b.On("").Count == 0 && b.On(null).Count == 0 && b.On("Teasel").Count == 0, "and nobody else's");

        // looking up
        Check(b.Find("oyster", null, 5, out int f1).First() == oysters && f1 == 1, "a word finds its plural");
        Check(b.Find("where are the oysters", null, 5, out _).First() == oysters, "the little words do not lead it astray");
        Check(b.Find("what does Bram like", null, 5, out _).First() == likes, "whom and what together come first: " + b.Find("what does Bram like", null, 5, out _).First().Text);
        Check(b.Find("dragon", null, 5, out int f2).Count == 0 && f2 == 0, "nothing for what is not there");
        Check(b.Find(null, "person", 1, out int f3).Single() == likes && f3 == 2, "without words the newest, of one kind, and how many there are");
        W("place", "Café Zoë", "Warm soup");
        Check(b.Find("cafe zoe", null, 5, out _).Single().Text == "Warm soup", "accents do not matter");

        Check(Notebook.Say(owe, 6) == $"[{owe.Id}] promise, Bram (2 days ago, 14:30): Bring Bram three pieces of amber", "how a note reads: " + Notebook.Say(owe, 6));
        Check(Notebook.Say(plan, 5).Contains("plan (today, 11:00)") && Notebook.Say(plan, 6).Contains("(yesterday,"), "today and yesterday");

        // the file
        var back = Notebook.FromJson(JsonNode.Parse(b.ToJson().ToJsonString()));
        Check(back.Notes.Select(n => Notebook.Say(n, 6)).SequenceEqual(b.Notes.Select(n => Notebook.Say(n, 6))), "a notebook comes through its file whole");
        int last = b.Notes.Max(n => n.Id);
        Check(b.Forget(last) != null && b.Forget(last) == null && b.Get(last) == null, "crossed out is gone");
        Check(Notebook.FromJson(JsonNode.Parse(b.ToJson().ToJsonString())).Write("fact", null, "new", 6, 1, null, out _).Id == last + 1, "a number is never given twice");

        // full: the plan and the promises stay, and what was looked up lately
        var full = new Notebook();
        Note First = full.Write("plan", null, "the plan", 1, 1, null, out _), Second = full.Write("promise", "Ivy", "a promise", 1, 1, null, out _);
        for (int i = 0; full.Notes.Count < Notebook.Max; i++) full.Write("fact", null, $"thing number{i}", 1, 2, null, out _);
        full.Find("number0", null, 1, out _);
        full.Write("fact", null, "one too many", 2, 1, null, out var torn);
        Check(full.Notes.Count == Notebook.Max && torn?.Text == "thing number1", $"a full book loses the note longest not needed ({torn?.Text})");
        for (int i = 0; i < 400; i++) full.Write("fact", null, $"later thing {i}", 3, 1, null, out _);
        Check(full.Get(First.Id) != null && full.Get(Second.Id) != null && full.Notes.Count == Notebook.Max, "never the plan or, while there is anything else, a promise");
        for (int i = 0; i < 300; i++) full.Write("promise", "Ivy", $"promise {i}", 4, i / 60.0, null, out _);
        var page = full.Page();
        Check(full.Notes.Count == Notebook.Max && full.Get(First.Id) != null && page[0] == First && page.Count(n => n.Kind == "promise") == Notebook.PagePromises
            && page.Count <= 1 + Notebook.PagePromises + Notebook.PageNotes, $"the first page: the plan, promises, a few more ({page.Count})");
        Check(new Notebook().Page().Count == 0, "an empty book has an empty page");
    }
}
