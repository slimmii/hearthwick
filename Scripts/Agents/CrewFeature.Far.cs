// The AI players of one's own world that is played streamed (Stream/OwnWorld.cs): the world's game runs them, on the player's own computer and with the Claude
// Code that is there, and the page is in the game that draws it, for its owner and nobody else. Between the two:
//   * the world tells the owner's game how they stand ("crew_desk", Crew/CrewDesk.cs) and what they look like ("crew_look": { name, look }), whenever
//     that changed;
//   * the owner's game asks ("crew_do": { do, ... }): book (the whole of it, with its number), look (a name's, or: see who is signed in), sign_in, cancel,
//     whisper, here (somebody is at the keys), place (an answer, below);
//   * somebody who comes is to come in beside the player. Only the owner's game knows where there is room by them: it is asked ("crew_arrive") and says ("place").
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents.Crew;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Net;
using Hearthwick.Stream;

namespace Hearthwick.Agents
{
    public sealed partial class CrewFeature
    {
        /// <summary>This game draws its player's own world: its AI players are run there.</summary>
        static bool Far => OwnWorldFeature.Instance is { Mine: true };
        FarCrew far;
        readonly Dictionary<string, Appearance> farLooks = new(StringComparer.OrdinalIgnoreCase);

        void InitFar()
        {
            if (OwnWorldFeature.Hosting) SharedWorld.On("crew_do", (who, a) => { if (OwnWorldFeature.Instance.IsOwner(who) && JsonNode.Parse(a) is JsonObject o) Do(who, o); });
            if (!PlayBody.InOwnWorld) return;
            SharedWorld.OnEvent("crew_desk", d => { if (Mine is FarCrew f && JsonNode.Parse(d) is JsonObject o) f.Hear(o); });
            SharedWorld.OnEvent("crew_look", d => { if (JsonNode.Parse(d) is JsonObject o && (string)o["name"] is { } n) farLooks[n] = Appearance.FromJson(o["look"]); });
            SharedWorld.OnEvent("crew_arrive", n =>
            {
                JsonObject at = null;
                try { at = ByThePlayer(); } catch (Exception e) { GD.PrintErr($"[crew] {e}"); }
                SharedWorld.Ask("crew_do", new JsonObject { ["do"] = "place", ["n"] = n, ["at"] = at }.ToJsonString());
            });
        }

        // ---- the game that draws

        double saidHere = -1e9;

        void StepFar()
        {
            world.Player.NoteStand();
            // (reading, building and fishing are playing too, and the world sees none of it)
            if (localAt <= saidHere || Clock - saidHere < 30) return;
            saidHere = Clock;
            SharedWorld.Ask("crew_do", "{\"do\":\"here\"}");
        }

        // ---- the world

        long taken;
        int deskFor;
        string deskSaid;
        readonly Dictionary<string, DateTime> looksSaid = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, TaskCompletionSource<JsonObject>> arriving = new();
        int arrivals;

        void Do(IAvatar who, JsonObject o)
        {
            if (seen.TryGetValue(who.NetId, out var s)) seen[who.NetId] = s with { When = Clock };
            string what = (string)o["do"], name = (string)o["name"];
            if (what == "here") return;
            if (what == "place")
            {
                if (arriving.Remove((string)o["n"] ?? "", out var t)) t.TrySetResult(o["at"]?.DeepClone() as JsonObject);
                return;
            }
            if (Own() is not { } c) return;
            switch (what)
            {
                case "book" when o["book"] is JsonObject b:
                    var now = CrewBook.Read(b);
                    c.Edit(x => x.Take(now));
                    taken = (long?)o["n"] ?? 0;
                    break;
                case "look" when name == null: _ = c.Claude.Look(); break;
                case "look" when CrewBook.CleanName(name) == name: SetLook(name, Appearance.FromJson(o["look"])); break;
                case "sign_in": c.Claude.SignIn((bool?)o["console"] ?? false); break;
                case "cancel": c.Claude.Cancel(); break;
                case "whisper" when c.Book.Seat(name) is { } seat: c.Whisper(seat.Name, (string)o["words"]); break;
            }
            TellOwner();
        }

        /// <summary>The owner's game hears how they stand, if that is not what it heard last.</summary>
        void TellOwner()
        {
            if (crew == null || OwnWorldFeature.Instance?.Owner is not { } owner) return;
            // (the game there began anew: it knows nothing yet, and has changed nothing)
            if (deskFor != owner.NetId) { deskFor = owner.NetId; deskSaid = null; looksSaid.Clear(); }
            var names = crew.Book.Seats.Select(x => x.Name).ToList();
            foreach (var n in names)
            {
                var t = File.GetLastWriteTimeUtc(AgentTools.IdentityFile(PlayersDir, n));
                if (looksSaid.TryGetValue(n, out var was) && was == t) continue;
                looksSaid[n] = t;
                SharedWorld.Tell(owner, "crew_look", new JsonObject { ["name"] = n, ["look"] = LookOf(n).ToJson() }.ToJsonString());
            }
            string desk = CrewDesk.Write(crew, taken, names.Where(Known), CrewScreen.FreeGb()).ToJsonString();
            if (desk == deskSaid) return;
            deskSaid = desk;
            SharedWorld.Tell(owner, "crew_desk", desk);
        }

        /// <summary>A place by the owner, as their game sees it. (From a thread of the gateway's; it waits no more than three seconds.)</summary>
        Task<JsonObject> ArriveFar()
        {
            var t = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
            Callable.From(() =>
            {
                if (OwnWorldFeature.Instance?.Owner is not { } owner) { t.TrySetResult(null); return; }
                string n = (++arrivals).ToString();
                arriving.Clear();   // (whoever asked before has their answer, or has stopped waiting)
                arriving[n] = t;
                SharedWorld.Tell(owner, "crew_arrive", n);
            }).CallDeferred();
            return t.Task;
        }
    }
}
