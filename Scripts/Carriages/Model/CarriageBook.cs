// Every carriage of a world (engine-free): whose each is, which horse it is hitched to, where it stood last. The game that
// keeps the living world has the book (Carriages/CarriagesFeature.cs) and saves it with the world; the others have a copy.
// Whose a carriage is goes by the bag's key, as with the showpieces and what is built together.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Core;

namespace Hearthwick.Carriages.Model
{
    public sealed class CarriageEntry
    {
        /// <summary>Its number (1 to CarriageBook.Most): how whoever sits in it says which one over the net.</summary>
        public int Number;
        public CarriageKind Kind;
        public int Paint;
        /// <summary>Whose it is (their bag's key), and what they are called.</summary>
        public string Owner, OwnerName = "";
        /// <summary>The horse between its shafts (its id), or null.</summary>
        public string Horse;
        /// <summary>In the cartwright's shed, out of the way: nowhere in the world till its owner has it brought out.</summary>
        public bool Shed;
        /// <summary>Where it stands: its rear axle's middle, the way it looks.</summary>
        public float X, Y, Z, Yaw;

        public JsonObject ToJson() => new()
        {
            ["n"] = Number, ["kind"] = Kind.Id, ["paint"] = Paint, ["owner"] = Owner, ["owner_name"] = OwnerName, ["horse"] = Horse, ["shed"] = Shed ? true : null,
            ["x"] = MathF.Round(X, 3), ["y"] = MathF.Round(Y, 3), ["z"] = MathF.Round(Z, 3), ["yaw"] = MathF.Round(Yaw, 4),
        };

        public static CarriageEntry FromJson(JsonNode n)
        {
            if (n is not JsonObject o || CarriageKinds.Get((string)o["kind"]) is not { } kind || (int?)o["n"] is not int number || number < 1 || number > CarriageBook.Most) return null;
            return new CarriageEntry
            {
                Number = number, Kind = kind, Paint = Math.Clamp((int?)o["paint"] ?? 0, 0, CarriageKinds.Paints.Length - 1), Owner = (string)o["owner"], OwnerName = (string)o["owner_name"] ?? "",
                Horse = (string)o["horse"] is { Length: > 0 } h ? h : null, Shed = (bool?)o["shed"] ?? false, X = (float?)o["x"] ?? 0f, Y = (float?)o["y"] ?? 0f, Z = (float?)o["z"] ?? 0f, Yaw = (float?)o["yaw"] ?? 0f,
            };
        }
    }

    public sealed class CarriageBook
    {
        /// <summary>So many there are in a world at most, and so many anybody has.</summary>
        public const int Most = 100, Each = 3;

        public readonly List<CarriageEntry> All = new();

        public CarriageEntry Get(int number) { foreach (var e in All) if (e.Number == number) return e; return null; }
        public CarriageEntry Of(string horse) { foreach (var e in All) if (e.Horse == horse && horse != null) return e; return null; }
        public int Has(string owner) => All.Count(e => e.Owner == owner);

        /// <summary>What the cartwright gives for one again.</summary>
        public static int Back(CarriageKind k) => k.Price / 2;

        /// <summary>Why somebody may not buy another one (English, Loc.N; null: they may).</summary>
        public string BuyProblem(string owner) =>
            All.Count >= Most ? Loc.N("There are as many carriages on the roads as they can take") : Has(owner) >= Each ? Loc.N("You have three already: sell one first") : null;

        /// <summary>Somebody buys one: it stands there.</summary>
        public CarriageEntry Buy(CarriageKind k, int paint, string owner, string name)
        {
            int n = 1;
            while (Get(n) != null) n++;
            var e = new CarriageEntry { Number = n, Kind = k, Paint = Math.Clamp(paint, 0, CarriageKinds.Paints.Length - 1), Owner = owner, OwnerName = name ?? "" };
            All.Add(e);
            return e;
        }

        /// <summary>Why a horse cannot be hitched to one (null: it can).</summary>
        public string HitchProblem(CarriageEntry e, string horse, string who) =>
            e.Owner != who ? Loc.N("That is somebody else's carriage") : e.Shed ? Loc.N("It stands in the cartwright's shed") : e.Horse != null ? Loc.N("There is a horse before it already") : Of(horse) != null ? Loc.N("That horse has a carriage behind it already") : null;

        // ---- saving, and what the others are told

        public JsonObject ToJson() => new() { ["v"] = 1, ["all"] = new JsonArray(All.Select(e => (JsonNode)e.ToJson()).ToArray()) };

        /// <summary>The carriages of a save or a message: no number twice, no horse before two of them.</summary>
        public static List<CarriageEntry> Read(JsonNode n)
        {
            var list = new List<CarriageEntry>();
            foreach (var x in n?["all"] as JsonArray ?? new JsonArray())
            {
                if (CarriageEntry.FromJson(x) is not { } e || list.Any(o => o.Number == e.Number)) continue;
                if (e.Horse != null && list.Any(o => o.Horse == e.Horse)) e.Horse = null;
                list.Add(e);
            }
            return list;
        }
    }
}
