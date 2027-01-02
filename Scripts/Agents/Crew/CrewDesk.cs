// The AI players as their page sees them (CrewScreen.cs), wherever they are run (engine-free): in this game (Crew), or in the player's own world that
// runs on their own computer while the game they see is drawn elsewhere (docs/streaming.md). Then that world's game runs them, with the Claude Code of the
// player's computer, and tells how they stand (CrewDesk.Write); here is a copy of it, which asks for what is done on the page (FarCrew). Nothing of whose
// Claude it is goes along but what the page shows: signed in or not, and by what plan.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Hearthwick.Agents.Crew
{
    public interface ICrewClaude
    {
        ClaudeState State { get; }
        string Plan { get; }
        bool PayPerUse { get; }
        string Trouble { get; }
        Task Look();
        void SignIn(bool console = false);
        void Cancel();
    }

    public interface ICrew
    {
        ICrewClaude Claude { get; }
        CrewBook Book { get; }
        int Revision { get; }
        void Edit(Action<CrewBook> change);
        List<CrewStand> Stands();
        bool Elsewhere { get; }
        string File { get; }
        string FileTrouble { get; }
        double? Used { get; }
        double Spent { get; }
        void Whisper(string name, string words);
    }

    public static class CrewDesk
    {
        /// <summary>How they all stand. taken: the last change of the book that came from the page (FarCrew counts them); known: who has been in the
        /// valley; freeGb: the memory their computer has left.</summary>
        public static JsonObject Write(ICrew c, long taken, IEnumerable<string> known, double freeGb) => new()
        {
            ["taken"] = taken, ["revision"] = c.Revision, ["book"] = c.Book.ToJson(), ["elsewhere"] = c.Elsewhere, ["file"] = c.File, ["file_trouble"] = c.FileTrouble,
            ["used"] = c.Used is { } u ? Math.Round(u, 3) : null, ["spent"] = Math.Round(c.Spent, 3), ["free_gb"] = Math.Round(freeGb * 2) / 2,
            ["known"] = new JsonArray(known.Select(n => (JsonNode)n).ToArray()),
            ["claude"] = new JsonObject { ["state"] = c.Claude.State.ToString(), ["plan"] = c.Claude.Plan, ["trouble"] = c.Claude.Trouble },
            ["stands"] = new JsonArray(c.Stands().Select(s => (JsonNode)new JsonObject
            {
                // (by the clock on the wall where the player is: the page may be made on a computer that has another)
                ["name"] = s.Seat.Name, ["mood"] = s.Mood.ToString(), ["until"] = s.Until?.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), ["why"] = s.Why, ["said"] = s.Said,
                ["steps"] = s.Steps, ["cost"] = Math.Round(s.Cost, 3), ["read"] = s.Read, ["written"] = s.Written,
            }).ToArray()),
        };
    }

    /// <summary>The AI players of the player's own world, seen from the game that draws it. ask: hands a request to that world ({ do, ... }).</summary>
    public sealed class FarCrew : ICrew, ICrewClaude
    {
        readonly Action<JsonObject> ask;
        CrewBook book = new();
        List<CrewStand> stands = new();
        HashSet<string> known = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>The number of the last change made here, and till when a book from before it is passed over.</summary>
        long asked;
        DateTime until;
        int theirs = -1;
        bool heard;

        public FarCrew(Action<JsonObject> ask) => this.ask = ask;

        void Ask(string what, params (string Key, JsonNode Value)[] with)
        {
            var o = new JsonObject { ["do"] = what };
            foreach (var (k, v) in with) o[k] = v;
            ask(o);
        }

        /// <summary>What the world tells of them (CrewDesk.Write).</summary>
        public void Hear(JsonObject o)
        {
            // (a book from before the last change that was made here would take it back for a moment)
            if ((((long?)o["taken"] ?? 0) >= asked || DateTime.UtcNow > until) && o["book"] is JsonObject b && ((int?)o["revision"] ?? 0) is var r && r != theirs) { book = CrewBook.Read(b); theirs = r; heard = true; Revision++; }
            Elsewhere = (bool?)o["elsewhere"] ?? false;
            File = (string)o["file"]; FileTrouble = (string)o["file_trouble"];
            Used = (double?)o["used"]; Spent = (double?)o["spent"] ?? 0; FreeGb = (double?)o["free_gb"] ?? -1;
            known = (o["known"] as JsonArray ?? new()).Select(n => (string)n).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (o["claude"] is JsonObject c)
            {
                State = Enum.TryParse<ClaudeState>((string)c["state"], out var s) ? s : ClaudeState.Looking;
                Plan = (string)c["plan"]; Trouble = (string)c["trouble"];
            }
            stands = (o["stands"] as JsonArray ?? new()).OfType<JsonObject>().Select(x => new CrewStand(new CrewSeat { Name = (string)x["name"] },
                Enum.TryParse<CrewMood>((string)x["mood"], out var m) ? m : CrewMood.Home, DateTime.TryParse((string)x["until"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null,
                (string)x["why"], (string)x["said"], (int?)x["steps"] ?? 0, (double?)x["cost"] ?? 0, (long?)x["read"] ?? 0, (long?)x["written"] ?? 0)).ToList();
        }

        public ICrewClaude Claude => this;
        public CrewBook Book => book.Clone();
        public int Revision { get; private set; }
        public bool Elsewhere { get; private set; }
        public string File { get; private set; }
        public string FileTrouble { get; private set; }
        public double? Used { get; private set; }
        public double Spent { get; private set; }
        /// <summary>What the computer they run on has left of its memory (GB; -1: not known).</summary>
        public double FreeGb { get; private set; } = -1;
        public bool Known(string name) => known.Contains(name);

        public void Edit(Action<CrewBook> change)
        {
            // (not known yet who there is: this would be all of them)
            if (!heard) return;
            change(book);
            Revision++;
            // (the world's own, after this, is taken whatever its number)
            theirs = -1;
            // (by the clock, so that a game that begins anew never counts from behind)
            asked = Math.Max(asked + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            until = DateTime.UtcNow.AddSeconds(5);
            Ask("book", ("n", asked), ("book", book.ToJson()));
        }

        // (who is on the list is the book's, which a change here is in at once; how they stand is what was last heard)
        public List<CrewStand> Stands() => book.Seats.Select(s => stands.FirstOrDefault(x => string.Equals(x.Seat.Name, s.Name, StringComparison.OrdinalIgnoreCase)) is { } x
            ? x with { Seat = s.Clone() } : new CrewStand(s.Clone(), CrewMood.Home, null, null, null, 0, 0, 0, 0)).ToList();

        public void Whisper(string name, string words) { if (!string.IsNullOrWhiteSpace(words)) Ask("whisper", ("name", name), ("words", words)); }

        // ---- their Claude

        public ClaudeState State { get; private set; } = ClaudeState.Looking;
        public string Plan { get; private set; }
        public bool PayPerUse => State == ClaudeState.SignedIn && Plan == null;
        public string Trouble { get; private set; }
        /// <summary>The page is opened, or somebody wants it looked at again.</summary>
        public Task Look() { Ask("look"); return Task.CompletedTask; }
        public void SignIn(bool console = false) => Ask("sign_in", ("console", console));
        public void Cancel() => Ask("cancel");
    }
}
