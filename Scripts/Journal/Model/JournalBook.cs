// The player's journal as data (engine-free): what they caught, who they befriended and what they did. An entry is one
// thing written down once (a kind of fish, a farm animal, a dog by its name, a deed) and kept up to date: how often,
// the biggest, when and where first. The deeds (achievements) are a registry: a new one is one Deeds.All.Add and one
// JournalFeature.Deed(id) where it happens, or a line in Deeds.Due when the book itself shows it was done.
// Journal/JournalFeature.cs keeps the book, Journal/JournalScreen.cs draws it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Core;
using Hearthwick.Fishing;

namespace Hearthwick.Journal
{
    public sealed class JournalEntry
    {
        /// <summary>JournalBook.Fish, Animal, Dog or Deed.</summary>
        public string Kind;
        /// <summary>Which: a fish species, an animal kind ("cow"), a dog's name, a deed's id.</summary>
        public string Id;
        /// <summary>As it is written in the book.</summary>
        public string Name;
        /// <summary>How often (fish caught of this kind).</summary>
        public int Count;
        /// <summary>The biggest so far (centimetres; 0 where size does not matter).</summary>
        public float Best;
        /// <summary>When and where first.</summary>
        public int Day;
        public float Hour;
        public string Place;
        /// <summary>What to draw, where the id does not say (a dog: "look,pup").</summary>
        public string Look;
        /// <summary>The player has seen it in the book (a new one scribbles itself in the first time).</summary>
        public bool Seen;
    }

    /// <summary>What writing something down came to: the entry, whether it is new, whether it is the biggest yet, and
    /// the size of the one just written down.</summary>
    public readonly record struct Noted(JournalEntry Entry, bool New, bool Record, float Size = 0f);

    public sealed class JournalBook
    {
        public const string Fish = "fish", Animal = "animal", Dog = "dog", Deed = "deed";
        /// <summary>The farm animals one can lead on a rope (and the horse one rides), in the book's order. Chickens and
        /// ducks cannot be caught in any way yet: their drawings are ready (Doodles.Animal), so the day they can, they
        /// are a word here and a Note where it happens.</summary>
        public static readonly string[] Animals = { "sheep", "pig", "cow", "horse" };

        public readonly List<JournalEntry> Entries = new();
        /// <summary>Goes up with every change (the screen draws again, the file is written).</summary>
        public int Revision { get; private set; }

        public JournalEntry Find(string kind, string id) =>
            Entries.FirstOrDefault(e => e.Kind == kind && string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
        public bool Has(string kind, string id) => Find(kind, id) != null;
        public IEnumerable<JournalEntry> Of(string kind) => Entries.Where(e => e.Kind == kind);
        public int Count(string kind) => Entries.Count(e => e.Kind == kind);
        public int Unseen => Entries.Count(e => !e.Seen);

        /// <summary>Writes something down: a new entry the first time, after that one more of it (count: false only makes
        /// sure it is there) and the biggest kept.</summary>
        public Noted Note(string kind, string id, string name, int day, float hour, string place, float size = 0f, string look = null, bool count = true)
        {
            var e = Find(kind, id);
            bool isNew = e == null;
            if (isNew)
            {
                e = new JournalEntry { Kind = kind, Id = id, Name = name, Day = day, Hour = hour, Place = place ?? "", Look = look };
                Entries.Add(e);
            }
            else if (!count) return new Noted(e, false, false, size);
            if (count || isNew) e.Count++;
            bool record = size > e.Best && !isNew;
            if (size > e.Best) e.Best = size;
            if (look != null) e.Look = look;
            Revision++;
            return new Noted(e, isNew, record, size);
        }

        public void MarkSeen(JournalEntry e)
        {
            if (e == null || e.Seen) return;
            e.Seen = true;
            Revision++;
        }

        public void Clear()
        {
            Entries.Clear();
            Revision++;
        }

        public JsonObject ToJson()
        {
            var arr = new JsonArray();
            foreach (var e in Entries)
            {
                var o = new JsonObject { ["kind"] = e.Kind, ["id"] = e.Id, ["name"] = e.Name, ["count"] = e.Count, ["day"] = e.Day, ["hour"] = MathF.Round(e.Hour, 2), ["place"] = e.Place, ["seen"] = e.Seen };
                if (e.Best > 0) o["best"] = e.Best;
                if (e.Look != null) o["look"] = e.Look;
                arr.Add(o);
            }
            return new JsonObject { ["version"] = 1, ["entries"] = arr };
        }

        public static JournalBook FromJson(JsonNode n)
        {
            var b = new JournalBook();
            if (n?["entries"] is not JsonArray arr) return b;
            foreach (var o in arr)
            {
                if (o is not JsonObject || (string)o["kind"] is not string kind || (string)o["id"] is not string id) continue;
                b.Entries.Add(new JournalEntry
                {
                    Kind = kind, Id = id, Name = (string)o["name"] ?? id, Count = (int?)o["count"] ?? 1, Best = (float?)o["best"] ?? 0f,
                    Day = (int?)o["day"] ?? 1, Hour = (float?)o["hour"] ?? 12f, Place = (string)o["place"] ?? "", Look = (string)o["look"], Seen = (bool?)o["seen"] ?? true,
                });
            }
            return b;
        }
    }

    /// <summary>Something worth writing down that one did (an achievement).</summary>
    public sealed class Deed : IHasId
    {
        public string Id { get; init; }
        public string Name { get; init; }
        /// <summary>What it took, in the journal's words.</summary>
        public string How = "";
        /// <summary>The little drawing next to it (Journal/Doodles.cs).</summary>
        public string Doodle = "star";
    }

    public static class Deeds
    {
        public static readonly Registry<Deed> All = new();

        static Deeds()
        {
            All.Add(new Deed { Id = "first_catch", Name = "First catch", How = "Caught a fish, and let it go again.", Doodle = "hook" });
            All.Add(new Deed { Id = "angler", Name = "Angler", How = "Five kinds of fish in this book.", Doodle = "fish" });
            All.Add(new Deed { Id = "whopper", Name = "A whopper", How = "Caught one that was big for its kind.", Doodle = "bigfish" });
            All.Add(new Deed { Id = "night_fisher", Name = "Night fishing", How = "Caught a fish by moonlight.", Doodle = "moon" });
            All.Add(new Deed { Id = "frost_fisher", Name = "Cold fingers", How = "Caught a fish up in the snowy north.", Doodle = "snowflake" });
            All.Add(new Deed { Id = "every_fish", Name = "Every fish there is", How = "All the fish of the valley, written down.", Doodle = "crown" });
            All.Add(new Deed { Id = "dog_friend", Name = "A friend for life", How = "Made friends with a wild dog.", Doodle = "paw" });
            All.Add(new Deed { Id = "herder", Name = "Herder", How = "Led a farm animal on a rope.", Doodle = "rope" });
            All.Add(new Deed { Id = "barnyard", Name = "The whole barnyard", How = "Led every kind of farm animal.", Doodle = "barn" });
            All.Add(new Deed { Id = "rider", Name = "In the saddle", How = "Rode a horse.", Doodle = "horseshoe" });
            All.Add(new Deed { Id = "passenger", Name = "All aboard", How = "Took the train.", Doodle = "train" });
            All.Add(new Deed { Id = "builder", Name = "Builder", How = "Picked up the builder's tools.", Doodle = "hammer" });
            All.Add(new Deed { Id = "swimmer", Name = "A dip", How = "Went for a swim.", Doodle = "waves" });
            All.Add(new Deed { Id = "traveller", Name = "Traveller", How = "Set foot in every town.", Doodle = "signpost" });
            All.Add(new Deed { Id = "northern_lights", Name = "Northern lights", How = "Watched the sky dance.", Doodle = "aurora" });
        }

        /// <summary>The deeds the book itself shows were done and that are not written down yet.</summary>
        public static List<string> Due(JournalBook b)
        {
            var due = new List<string>();
            void If(string id, bool done) { if (done && !b.Has(JournalBook.Deed, id)) due.Add(id); }
            var fish = b.Of(JournalBook.Fish).ToList();
            If("first_catch", fish.Count > 0);
            If("angler", fish.Count >= 5);
            If("every_fish", FishKinds.All.All.All(s => b.Has(JournalBook.Fish, s.Id)));
            If("whopper", fish.Any(e => FishKinds.All.Get(e.Id) is FishSpecies s && s.Whopper(e.Best)));
            If("dog_friend", b.Count(JournalBook.Dog) > 0);
            If("herder", b.Of(JournalBook.Animal).Any(e => e.Id != "horse"));
            If("barnyard", JournalBook.Animals.Where(a => a != "horse").All(a => b.Has(JournalBook.Animal, a)));
            If("rider", b.Has(JournalBook.Animal, "horse"));
            return due;
        }
    }
}
