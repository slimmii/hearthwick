// A dog's name: the world gives every dog one (from the seed), and whoever tames it may give it another. Right after
// taming, the tamer's game asks what it is to be called (DogNameCard); the pause menu asks again for one's own dogs
// (and there the card also tells the dog to stay or come, and lets it go: DogsFeature.Commands.cs).
// Only its person renames it, and the game that thinks for the dogs does it: a follower asks ("dog_name": index|name),
// and the new name goes to every game (event "dog_name"), to a newcomer as soon as they are there, and into the save
// with the tame dogs. One's own dog keeps its page in the journal under its new name.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.UI;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature
    {
        public const int MaxName = 20;
        DogNameCard card;
        /// <summary>Players (net ids) told the names given since the world began.</summary>
        readonly HashSet<int> toldNames = new();
        /// <summary>Dogs tamed by a tool (MCP) that names them itself: no card for them.</summary>
        readonly HashSet<int> noOffer = new();
        /// <summary>A dog just tamed whose copy here does not know yet that it is ours (the news can come before the
        /// dog's own update): asked about as soon as it does, for a few seconds.</summary>
        int pendingOffer = -1;
        float pendingT;

        /// <summary>The dog whose naming card is open in this game (the journal waits for its name).</summary>
        public Dog Naming => card != null && card.IsOpen ? card.Dog : null;

        /// <summary>A name as a dog may have it: trimmed, on one line, no '|', at most MaxName letters.</summary>
        public static string CleanName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var b = new StringBuilder();
            foreach (char c in s.Trim())
                if (!char.IsControl(c) && c != '|') b.Append(c);
            var t = b.ToString().Trim();
            return t.Length > MaxName ? t[..MaxName].TrimEnd() : t;
        }

        void InitNames()
        {
            SharedWorld.On("dog_name", (who, arg) =>
            {
                int bar = arg.IndexOf('|');
                if (bar > 0) Rename(DogAt(arg[..bar]), who, arg[(bar + 1)..]);
            });
            SharedWorld.OnEvent("dog_name", data =>
            {
                int bar = data.IndexOf('|');
                if (bar > 0 && DogAt(data[..bar]) is Dog d) Named(d, data[(bar + 1)..]);
            });
            SharedWorld.OnEvent("dog_tamed", arg => { if (DogAt(arg) is Dog d) OfferName(d, true); });
        }

        /// <summary>Whether a tame dog is this game's player's.</summary>
        public bool Mine(Dog d) => d != null && d.Tamed && (ReferenceEquals(d.Person, Me) || d.OwnerName == Me.DisplayName);

        /// <summary>This game's player's dogs.</summary>
        public IEnumerable<Dog> MyDogs => Dogs.Where(Mine);

        /// <summary>Whether the player has a dog (MyDogs.Any() without an iterator: asked every frame).</summary>
        public bool AnyMine { get { foreach (var d in Dogs) if (Mine(d)) return true; return false; } }

        /// <summary>Asks the player what their dog is to be called (just tamed, or from the pause menu).</summary>
        public void OfferName(Dog d, bool justTamed)
        {
            if (noOffer.Remove(d.Index) && justTamed) return;
            if (Agents.AgentMode.Active || SharedWorld.LocalAbsent || UiRoot.Instance == null) return;
            if (!Mine(d))
            {
                if (justTamed && SharedWorld.Follower) { pendingOffer = d.Index; pendingT = 4f; }
                return;
            }
            if (pendingOffer == d.Index) pendingOffer = -1;
            if (card == null)
            {
                card = new DogNameCard { Name = "DogNameCard" };
                UiRoot.Instance.AddScreen(card);
            }
            if (card.IsOpen) card.Finish(null);
            string heading = justTamed ? Loc.F("{0} the {1} is yours! What will you call it?", d.DogName, Loc.T(d.Kind))
                : d.Staying ? Loc.F("{0} is staying where you told it. Call it, rename it, or let it go?", d.DogName) : Loc.F("What will you call {0}?", d.DogName);
            card.Open(d, heading, name => AskName(d, name), justTamed ? null : () => AskStay(d, !d.Staying), justTamed ? null : () => AskRelease(d));
        }

        /// <summary>This game's player gives their dog a new name (null or blank: it keeps its name).</summary>
        public void AskName(Dog d, string name)
        {
            if (name == null || !Mine(d)) return;
            name = CleanName(name);
            if (name.Length == 0 || name == d.DogName) return;
            if (!SharedWorld.Ask("dog_name", $"{d.Index}|{name}")) Rename(d, Me, name);
        }

        /// <summary>Gives a tame dog a new name, if it is who asks' (the game that thinks for the dogs does this).</summary>
        public void Rename(Dog d, IAvatar who, string name)
        {
            if (d == null || who == null || SharedWorld.Follower || !d.Tamed) return;
            if (d.OwnerName != who.DisplayName) { SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is {1}'s {2}: only they can rename it."), d.DogName, d.OwnerName, NetToast.Word(d.Kind))); return; }
            name = CleanName(name);
            if (name.Length == 0 || name == d.DogName) return;
            string old = d.DogName;
            Named(d, name);
            SharedWorld.Tell(null, "dog_name", $"{d.Index}|{name}");
            SharedWorld.Tell(who, "toast", NetToast.Pack(Loc.N("{0} is called {1} now."), old, name));
        }

        /// <summary>The name a dog goes by now (in every game): its tag, and its page in its person's journal.</summary>
        void Named(Dog d, string name)
        {
            name = CleanName(name);
            if (name.Length == 0 || name == d.DogName) return;
            string old = d.DogName;
            d.SetLook(d.Look, d.Pup, name, d.Size);
            if (Mine(d)) world.Feature<Journal.JournalFeature>()?.RenameDog(old, name);
        }

        /// <summary>Every frame: a newcomer hears the names given (the world they loaded may be a minute old), and the card
        /// goes away when its dog is no longer this player's or they left play.</summary>
        void TickNames(float dt)
        {
            if (pendingOffer >= 0 && pendingOffer < Dogs.Count)
            {
                pendingT -= dt;
                var pd = Dogs[pendingOffer];
                if (Mine(pd)) OfferName(pd, true);
                else if (pendingT <= 0f) pendingOffer = -1;
            }
            if (!SharedWorld.Follower)
            {
                foreach (var o in SharedWorld.Others)
                {
                    if (!toldNames.Add(o.NetId)) continue;
                    foreach (var d in Dogs)
                        if ((d.Tamed || d.freed) && d.DogName != d.born.Name) SharedWorld.Tell(o, "dog_name", $"{d.Index}|{d.DogName}");
                }
                toldNames.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            }
            if (card != null && card.IsOpen && (!Mine(card.Dog) || world.Mode != GameMode.Play)) card.Finish(null);
        }

        void RegisterNameTools(McpRegistry r)
        {
            r.Add("dog_name", "Renames one of the player's own tame dogs (as the card after taming, or the pause menu's Rename): the nearest " +
                "of theirs, or the one with this index (dog_list). ask=true opens the naming card instead, as a player sees it (then name=... " +
                "fills it in and confirms it). Returns the dog.",
                S.Object(("index", S.Int("Which dog (dog_list). Default: the nearest of the player's.")), ("name", S.Str("Its new name.")),
                    ("ask", S.Bool("Open the naming card (as after taming)."))), async (c, a) =>
                {
                    var p = Me.Ground;
                    Dog pick = a.OptInt("index") is int i
                        ? (i >= 0 && i < Dogs.Count ? Dogs[i] : throw new McpToolException("no such dog (dog_list)"))
                        : MyDogs.OrderBy(x => Flat(x.GlobalPosition - p)).FirstOrDefault() ?? throw new McpToolException("the player has no dog: tame one first (dog_tame)");
                    if (!Mine(pick)) throw new McpToolException(pick.Tamed ? $"{pick.DogName} is {pick.OwnerName}'s {pick.Kind}" : $"the {pick.Kind} is wild: tame it first (dog_tame)");
                    if (a.Bool("ask", false))
                    {
                        OfferName(pick, false);
                        await c.Frames(2);
                        var o = Describe(pick);
                        o["card_open"] = Naming == pick;
                        return McpToolResult.Json(o);
                    }
                    string name = CleanName(a.Str("name"));
                    if (name.Length == 0) throw new McpToolException("give it a name (name), or ask=true to open the card");
                    if (Naming == pick) card.Finish(name);
                    else if (!SharedWorld.Ask("dog_name", $"{pick.Index}|{name}")) Rename(pick, Me, name);
                    if (SharedWorld.Follower) await c.WaitUntil(() => pick.DogName == name, 5, "the new name (another game thinks for the dogs)");
                    await c.Frames(2);
                    return McpToolResult.Json(Describe(pick));
                }, mutates: true);
        }

        /// <summary>The tool tames this dog itself: name it as asked (or leave it), no card.</summary>
        void QuietTame(Dog d) => noOffer.Add(d.Index);

        /// <summary>A tame dog's card, if open for it, closes (the tool did what the card would).</summary>
        void CloseCard(Dog d)
        {
            if (Naming == d) card.Finish(null);
        }
    }
}
