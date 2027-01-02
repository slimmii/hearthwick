// Who the AI players of a game are and how they are to play (engine-free): the file crew.json in the crew's folder. In a game one hosts
// the page writes it (CrewScreen.cs); at a dedicated server whoever runs it does (tools/agents.py, or an editor: Crew reads it again
// when it changes).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hearthwick.Agents.Crew
{
    /// <summary>One AI player.</summary>
    public sealed class CrewSeat
    {
        public string Name, Persona = "", Model = CrewBook.DefaultModel;
        /// <summary>They are to play now (as soon as somebody is there to play with).</summary>
        public bool On;
        /// <summary>Something that happened to them, which they never forget.</summary>
        public string Told = "";
        /// <summary>What this one speaks, where that is not what the others do (as CrewBook.Language).</summary>
        public string Language = "";
        /// <summary>They stop by themselves then (Unix time; null: never).</summary>
        public double? Until;
        public CrewSeat Clone() => (CrewSeat)MemberwiseClone();
    }

    public sealed class CrewBook
    {
        public const string DefaultModel = "sonnet";
        /// <summary>A fresh conversation is some 50,000 tokens long already (the game's tools).</summary>
        public const int LeastContext = 60000;
        public const int MaxName = 24, MaxPersona = 600, MaxLanguage = 40, LeastSay = 20;
        public static int CleanSay(int max) => max <= 0 ? 0 : Math.Clamp(max, LeastSay, Net.ChatText.Max);

        public List<CrewSeat> Seats = new();
        /// <summary>Who plays comes by themselves the next time too (a game one hosts; a server's always do).</summary>
        public bool Auto;
        /// <summary>A break once this much of a window of the Claude plan is used (all of what uses it, not only the crew).</summary>
        public double Cap = 0.8;
        /// <summary>A break once they have cost this much since the game started, in dollars, where Claude is paid by use.</summary>
        public double Budget = 5;
        /// <summary>Something they are all told.</summary>
        public string Brief = "";
        /// <summary>Who knows that they are AIs and wants them never to drop the role.</summary>
        public List<string> Knows = new();
        /// <summary>What they speak with people (in English words: "Dutch"; empty: as the game they are in, CrewOptions.Language).</summary>
        public string Language = "";
        /// <summary>The most characters they say in one line of the chat (0: as much as a line holds).</summary>
        public int SayMax;
        /// <summary>Seconds between two turns; the tokens past which a conversation starts afresh.</summary>
        public double Pause = 20;
        public int Context = 100000;

        public CrewSeat Seat(string name) => Seats.FirstOrDefault(s => string.Equals(s.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>What one of them speaks: their own, else what they all do, else what the game does ("": nobody said).</summary>
        public string SpokenBy(CrewSeat who, string game) =>
            !string.IsNullOrWhiteSpace(who.Language) ? who.Language.Trim() : !string.IsNullOrWhiteSpace(Language) ? Language.Trim() : game?.Trim() ?? "";

        /// <summary>A name as the game takes it (letters, digits, a space, - and '), or null.</summary>
        public static string CleanName(string name)
        {
            var s = new string((name ?? "").Trim().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'').ToArray()).Trim();
            if (s.Length > MaxName) s = s[..MaxName].Trim();
            return s.Length == 0 ? null : s;
        }

        /// <summary>The name as part of a file's name (AgentTools.cs makes the same of it).</summary>
        public static string FileName(string name) => new(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

        public CrewBook Clone()
        {
            var b = (CrewBook)MemberwiseClone();
            b.Seats = Seats.Select(s => s.Clone()).ToList();
            b.Knows = Knows.ToList();
            return b;
        }

        /// <summary>Becomes what another one is.</summary>
        public void Take(CrewBook o)
        {
            o = o.Clone();
            (Seats, Auto, Cap, Budget, Brief, Knows, Language, SayMax, Pause, Context) = (o.Seats, o.Auto, o.Cap, o.Budget, o.Brief, o.Knows, o.Language, o.SayMax, o.Pause, o.Context);
        }

        public static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        public static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public JsonObject ToJson() => new()
        {
            ["version"] = 1, ["auto"] = Auto, ["cap"] = Cap, ["budget"] = Budget, ["brief"] = Brief, ["language"] = Language, ["say_max"] = SayMax,
            ["knows"] = new JsonArray(Knows.Select(k => (JsonNode)k).ToArray()), ["pause"] = Pause, ["context"] = Context,
            ["players"] = new JsonArray(Seats.Select(s => (JsonNode)new JsonObject
            {
                ["name"] = s.Name, ["persona"] = s.Persona, ["model"] = s.Model, ["on"] = s.On, ["told"] = s.Told, ["language"] = s.Language, ["until"] = s.Until,
            }).ToArray()),
        };

        public static CrewBook Read(JsonObject o)
        {
            var b = new CrewBook
            {
                Auto = (bool?)o["auto"] ?? false, Cap = Math.Clamp((double?)o["cap"] ?? 0.8, 0.05, 1), Budget = Math.Max(0, (double?)o["budget"] ?? 5),
                Brief = (string)o["brief"] ?? "", Language = (string)o["language"] ?? "", SayMax = CleanSay((int?)o["say_max"] ?? 0),
                Knows = (o["knows"] as JsonArray ?? new JsonArray()).Select(k => ((string)k)?.Trim()).Where(k => !string.IsNullOrEmpty(k)).ToList(),
                Pause = Math.Clamp((double?)o["pause"] ?? 20, 0, 3600), Context = Math.Max(LeastContext, (int?)o["context"] ?? 100000),
            };
            foreach (var p in (o["players"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
            {
                if (CleanName((string)p["name"]) is not { } name || b.Seat(name) != null) continue;
                string model = ((string)p["model"])?.Trim();
                b.Seats.Add(new CrewSeat
                {
                    Name = name, Persona = (string)p["persona"] ?? "", Model = string.IsNullOrEmpty(model) ? DefaultModel : model,
                    On = (bool?)p["on"] ?? false, Told = (string)p["told"] ?? "", Language = (string)p["language"] ?? "", Until = (double?)p["until"],
                });
            }
            return b;
        }

        public static CrewBook Load(string path) => Read(JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("not a JSON object"));

        /// <summary>Writes a file so that nobody ever reads half of it.</summary>
        public static void WriteWhole(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            File.Move(tmp, path, true);
        }
    }
}
