// What the towns build together (engine-free): the kinds there are, what each costs, the pieces it goes up in (each comes, and the
// scaffold's go again, at a share of the money), and the ones there are in this world: where, how much is in the pot and who gave
// what. A project is paid for by everybody: whoever founds one puts in the first stone, anybody adds to it at its board, and it is
// finished once the pot holds what it costs. The fireworks are a pot of another sort: it is filled up, spent in one evening's show
// (FireworksShow.cs) and then begins again. A town's own project (ProjectKind.Town) there is once, where that town is: Hearthwick's is
// the wall round it, whose place nobody picks (WallRoute.cs finds it) and which goes up in hundreds of steps (WallPlan.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.World;

namespace Hearthwick.Projects.Model
{
    /// <summary>A piece of a project: it stands while the share of the money that is in lies in [From, Until).
    /// Name: what it is to whoever pays for it ("the gallery", English, Loc.N; null: nothing one would wait for).</summary>
    public sealed record Piece(string Id, float From, float Until = 9f, string Name = null)
    {
        /// <summary>Something to work with (the scaffold, a pile of stone), not part of the finished thing.</summary>
        public bool Works => Until < 2f;
        public bool Stands(float share) => share >= From && share < Until;
        /// <summary>Its name where there is more to it than Name (a wall's: "the arch of the north gate").</summary>
        public Called Full { get; init; }
        public string Shown => Full?.Shown ?? Loc.T(Name);
        public string English => Full?.English ?? Name;
    }

    public sealed class ProjectKind
    {
        public string Id { get; init; }
        /// <summary>What it is called ("Clock tower"), in a sentence ("the clock tower"), and what one gets of it (English, Loc.N).</summary>
        public string Name { get; init; }
        public string The { get; init; }
        public string About { get; init; }
        public string Icon { get; init; }
        /// <summary>So many tiles a side its ground is.</summary>
        public int Tiles { get; init; }
        /// <summary>What the first of its kind costs, and what whoever founds one puts in at once.</summary>
        public int Cost { get; init; }
        public int First { get; init; }
        /// <summary>A pot that is spent and filled again (the fireworks), not a building that is finished once.</summary>
        public bool Pot { get; init; }
        /// <summary>The town whose own it is, by id: there and nowhere else, once and for all (null: anybody's, anywhere).</summary>
        public string Town { get; init; }
        /// <summary>How high it is.</summary>
        public float Height { get; init; }
        /// <summary>Where its board stands on its ground (from the middle; the front is at -z).</summary>
        public (float X, float Z) Board { get; init; }
        public IReadOnlyList<Piece> Pieces { get; init; }

        /// <summary>The next piece that comes when more is given, or null.</summary>
        public Piece Next(float share) => Pieces.Where(p => p.From > share && p.Name != null && !Pieces.Any(q => q.Name == p.Name && q.From <= share)).OrderBy(p => p.From).FirstOrDefault();
    }

    public static class ProjectKinds
    {
        public const string Tower = "clock_tower", Springs = "hot_springs", Fireworks = "fireworks", Wall = "town_wall";

        static Piece P(string id, float from, float until = 9f) => new(id, from, until, Called(id));

        /// <summary>What a piece is to whoever pays for it (several may be of one thing).</summary>
        static string Called(string id) => id.TrimEnd('0', '1', '2', '3', '4', '5') switch
        {
            "plinth" => Loc.N("the steps and the plinth"), "courses" => Loc.N("the stone walls"), "doorway" => Loc.N("the doorway"), "timbered" => Loc.N("the timbered floor"), "gallery" => Loc.N("the gallery"),
            "clockwall" => Loc.N("the clock's room"), "belfry" => Loc.N("the belfry"), "roof" => Loc.N("the roof"), "vane" => Loc.N("the weathervane"), "dials" => Loc.N("the four dials"), "bell" => Loc.N("the bell"),
            "railing" => Loc.N("the gallery's railing"), "climb" => Loc.N("the ladder up to the gallery"), "square" => Loc.N("the square with its benches"),
            "bed" => Loc.N("the floor of the pool"), "rim" => Loc.N("the ring of boulders"), "steps" => Loc.N("the steps into the pool"), "crag" => Loc.N("the rocks"), "upper" => Loc.N("the upper basin"), "flume" => Loc.N("the spring"), "pool" when id == "pool2" => Loc.N("water to sit in"),
            "deck" => Loc.N("the deck"), "posts" => Loc.N("the posts of the bathhouse"), "bathroof" => Loc.N("the bathhouse's roof"), "bathhouse" => Loc.N("the bathhouse"), "lanterns" => Loc.N("the lanterns"), "green" => Loc.N("the garden round it"),
            "small" => Loc.N("the small rockets"), "rack" => Loc.N("the mortars"), "mid" => Loc.N("more rockets"), "big" => Loc.N("the big rockets"), "dress" => Loc.N("the bunting"), "wheels" => Loc.N("two fire wheels"), "wheel" => Loc.N("the great fire wheel"),
            _ => null,
        };

        public static readonly IReadOnlyList<ProjectKind> All = new[]
        {
            new ProjectKind
            {
                Id = Tower, Name = Loc.N("Clock tower"), The = Loc.N("the clock tower"), Icon = "clock", Tiles = 8, Cost = 40000, First = 500, Height = 23f, Board = (2.5f, -5.75f),
                About = Loc.N("Four gilt dials that tell the hour, a bell that is heard all over town, and a gallery to look out from, or to fly off."),
                Pieces = new[]
                {
                    P("staked", 0, .93f), P("pile", 0, .62f), P("lift0", .01f, .97f), P("lift1", .14f, .955f), P("lift2", .27f, .94f), P("lift3", .42f, .91f), P("lift4", .55f, .885f), P("lift5", .67f, .86f),
                    P("hoist0", .02f, .14f), P("hoist1", .14f, .27f), P("hoist2", .27f, .42f), P("hoist3", .42f, .55f), P("hoist4", .55f, .67f), P("hoist5", .67f, .86f),
                    P("plinth", .04f), P("courses0", .07f), P("courses1", .1f), P("doorway", .12f), P("courses2", .16f), P("timbered0", .2f), P("timbered1", .24f), P("gallery", .3f), P("clockwall", .35f), P("belfry", .46f),
                    P("rafters", .58f, .72f), P("roof0", .62f), P("roof1", .67f), P("roof2", .72f), P("vane", .76f), P("dials", .8f), P("bell", .84f), P("railing", .9f), P("climb", .975f), P("square", 1f),
                },
            },
            new ProjectKind
            {
                Id = Springs, Name = Loc.N("Hot springs"), The = Loc.N("the hot springs"), Icon = "steam", Tiles = 8, Cost = 12000, First = 250, Height = 5.5f, Board = (2.5f, -5.75f),
                About = Loc.N("A steaming pool under a spring in the rocks, to sit in together. A good soak makes your legs light for a while."),
                Pieces = new[]
                {
                    P("staked", 0, .9f), P("stonepile", 0, .7f), P("catwalk", .01f, .8f), P("shear", .04f, .6f), P("dug", .03f, .2f), P("bed", .2f),
                    P("rim0", .08f), P("rim1", .115f), P("rim2", .15f), P("rim3", .185f), P("rim4", .22f), P("rim5", .255f), P("steps", .3f), P("crag0", .35f), P("crag1", .4f), P("crag2", .45f), P("upper", .5f), P("flume", .55f),
                    P("pool0", .55f, .6f), P("pool1", .6f, .65f), P("pool2", .65f), P("deck", .7f), P("posts", .75f), P("bathroof", .8f), P("bathhouse", .86f), P("lanterns", .92f), P("green", 1f),
                },
            },
            new ProjectKind
            {
                Id = Fireworks, Name = Loc.N("Fireworks night"), The = Loc.N("the fireworks"), Icon = "rocket", Tiles = 6, Cost = 5000, First = 100, Height = 6.5f, Pot = true, Board = (2.5f, -4.2f),
                About = Loc.N("Rockets, mortars and wheels over the whole valley at nine in the evening. The fuller the pot, the longer and the bigger the show; then it is filled anew."),
                Pieces = new[]
                {
                    P("stage", 0), P("frame", 0), P("small", .05f), P("rack0", .15f), P("mid", .3f), P("rack1", .4f), P("big", .55f), P("rack2", .65f), P("dress", .75f), P("wheels", .85f), P("wheel", 1f),
                },
            },
            new ProjectKind
            {
                Id = Wall, Name = Loc.N("Town wall"), The = Loc.N("Hearthwick's town wall"), Icon = "wall", Tiles = 8, Cost = 100000, First = 1000, Height = 13f, Town = "hearthwick",
                About = Loc.N("Honey-coloured stone all round Hearthwick, with towers, a gate on every road that is never shut, and a walk on top to stroll along. It runs clear of everybody's house and land."),
                Pieces = Array.Empty<Piece>(),
            },
        };

        public static ProjectKind Get(string id) => All.FirstOrDefault(k => k.Id == id);

        /// <summary>What a next one of a kind costs, with so many finished already: half as much again each time.</summary>
        public static int CostOf(ProjectKind k, int finished) => k.Pot || k.Town != null ? k.Cost : (int)(Math.Round(k.Cost * Math.Pow(1.5, finished) / 100.0) * 100);
    }

    /// <summary>What somebody put in, all together.</summary>
    public sealed class Giver
    {
        public string Key, Name;
        public int Coins;
    }

    /// <summary>One project in the world.</summary>
    public sealed class Project
    {
        public string Id;
        public ProjectKind Kind;
        public LotSite Site;
        public float Pad;
        /// <summary>A town wall: where it runs and how it goes up (null: anything else).</summary>
        public WallPlan Wall;
        public int Cost, Paid;
        /// <summary>Who founded it (their bag's key, and what they were called), and on which day.</summary>
        public string Founder, FounderName;
        public int Day;
        /// <summary>The day it was finished (0: not yet).</summary>
        public int Done;
        /// <summary>Most coins first.</summary>
        public readonly List<Giver> Givers = new();
        /// <summary>The fireworks: they go up this evening, full or not (somebody who gave said so).</summary>
        public bool Tonight;
        /// <summary>The last show: on which day, and how much was in the pot for it.</summary>
        public int ShowDay, ShowPaid;

        public float Share => Cost <= 0 ? 1f : Math.Clamp(Paid / (float)Cost, 0f, 1f);
        public bool Finished => Done > 0;
        public int Left => Math.Max(0, Cost - Paid);
        /// <summary>What comes next, and for how many coins more (null: nothing more).</summary>
        public (Piece Piece, int Coins)? Next => Finished || NextPiece is not { } n ? null : (n, CoinsTo(n.From));
        Piece NextPiece => Wall == null ? Kind.Next(Share) : Wall.Next(Share) is { } s ? new Piece($"{s.Part.Id}:{s.Stage}", s.From, 9f, s.Name.Text) { Full = s.Name } : null;
        /// <summary>So many coins more bring it to a share.</summary>
        public int CoinsTo(float share) => Math.Max(1, (int)Math.Ceiling(share * (double)Cost - 0.01) - Paid);
        /// <summary>The next milestone, and for how many coins more (null: there is none).</summary>
        public (Called Name, int Coins)? Ahead => Finished || Wall?.Ahead(Share) is not { } m ? null : (m.Name, CoinsTo(m.At));
        public int GivenBy(string key) => Givers.FirstOrDefault(g => g.Key == key)?.Coins ?? 0;

        public JsonObject ToJson()
        {
            var o = Plain();
            if (Wall != null) o["wall"] = Wall.Line.ToJson();
            return o;
        }

        JsonObject Plain() => new()
        {
            ["id"] = Id, ["kind"] = Kind.Id, ["x"] = Site.Center.X, ["z"] = Site.Center.Z, ["turns"] = Site.Turns, ["pad"] = Pad, ["cost"] = Cost, ["paid"] = Paid,
            ["founder"] = Founder, ["founder_name"] = FounderName, ["day"] = Day, ["done"] = Done, ["tonight"] = Tonight, ["show_day"] = ShowDay, ["show_paid"] = ShowPaid,
            ["givers"] = new JsonArray(Givers.Select(g => (JsonNode)new JsonObject { ["key"] = g.Key, ["name"] = g.Name, ["n"] = g.Coins }).ToArray()),
        };

        /// <summary>Null when it is of a kind this version does not know. known: how its wall goes up, if it is there already (it never changes,
        /// and is some work to think out: not at every coin somebody gives).</summary>
        public static Project FromJson(JsonNode n, WallPlan known = null)
        {
            if (n is not JsonObject o || ProjectKinds.Get((string)o["kind"]) is not { } kind || (string)o["id"] is not { Length: > 0 } id) return null;
            var p = new Project
            {
                Id = id, Kind = kind, Pad = (float?)o["pad"] ?? 0f, Cost = (int?)o["cost"] ?? kind.Cost, Paid = (int?)o["paid"] ?? 0, Founder = (string)o["founder"], FounderName = (string)o["founder_name"] ?? "",
                Day = (int?)o["day"] ?? 1, Done = (int?)o["done"] ?? 0, Tonight = (bool?)o["tonight"] ?? false, ShowDay = (int?)o["show_day"] ?? 0, ShowPaid = (int?)o["show_paid"] ?? 0,
                Site = Commons.SiteOf(kind, new P2((float?)o["x"] ?? 0f, (float?)o["z"] ?? 0f), (int?)o["turns"] ?? 0),
            };
            if (kind.Town != null)
            {
                if (known == null)
                {
                    if (TownWall.FromJson(o["wall"]) is not { } line) return null;
                    known = new WallPlan(line);
                }
                p.Wall = known;
                p.Site = Commons.SiteOf(kind, known.Line);
            }
            p.Site.Id = id;
            foreach (var g in o["givers"] as JsonArray ?? new JsonArray())
                if (g is JsonObject q && (string)q["key"] is { Length: > 0 } key) p.Givers.Add(new Giver { Key = key, Name = (string)q["name"] ?? "", Coins = (int?)q["n"] ?? 0 });
            return p;
        }
    }

    /// <summary>All the projects of a world, and what may be done with them. Who asks goes by their bag's key.</summary>
    public sealed class Commons
    {
        /// <summary>So many there may be at once, finished ones and all.</summary>
        public const int Most = 16;
        /// <summary>The fireworks go up at this hour, with at least so much in the pot.</summary>
        public const float ShowHour = 21f;
        public const int LeastShow = 500;

        public readonly List<Project> All = new();
        int next = 1;

        public Project Get(string id) => All.FirstOrDefault(p => p.Id == id);
        /// <summary>The one of a kind that is still being paid for (one at a time), or null.</summary>
        public Project Open(ProjectKind k) => All.FirstOrDefault(p => p.Kind == k && !p.Finished);
        public int CostOf(ProjectKind k) => ProjectKinds.CostOf(k, All.Count(p => p.Kind == k && p.Finished));

        /// <summary>The ground a project of a kind takes, its middle on the tiles' grid nearest to a point, its front turned so many quarter turns.</summary>
        public static LotSite SiteOf(ProjectKind k, P2 at, int turns)
        {
            const float T = WorldLayout.Tile;
            int x0 = (int)MathF.Round(at.X / T - k.Tiles * 0.5f), z0 = (int)MathF.Round(at.Z / T - k.Tiles * 0.5f);
            var s = Plots.Make(x0, z0, x0 + k.Tiles - 1, z0 + k.Tiles - 1, turns);
            s.Project = k.Id;
            s.Name = k.Name;
            s.Region = WorldLayout.TownAt(s.Center)?.Name ?? k.Name;
            return s;
        }

        /// <summary>A wall takes no ground of its own: its first gate stands for it.</summary>
        public static LotSite SiteOf(ProjectKind k, TownWall w) => new() { Center = w.Posts[0].At, Width = 1, Depth = 1, Custom = true, Project = k.Id, Name = k.Name, Region = WorldLayout.Towns.FirstOrDefault(t => t.Id == w.Town)?.Name ?? k.Name };

        /// <summary>Why no project of a kind can be founded now (null: it can; where is another matter: Plots.Why).</summary>
        public Plots.Reason? Problem(ProjectKind k)
        {
            if (k.Town != null && All.Any(q => q.Kind == k && q.Finished)) return new Plots.Reason(Loc.N("It stands already, all of it"));
            if (Open(k) is { } p) return k.Pot ? new Plots.Reason(Loc.N("The valley has its fireworks already")) : new Plots.Reason(Loc.N("One is being built already: finish that one first"));
            if (All.Count >= Most) return new Plots.Reason(Loc.N("The valley is full of what was built together"));
            return null;
        }

        /// <summary>Founds one (whoever does puts in the first stone).</summary>
        public Project Found(ProjectKind k, LotSite site, float pad, string key, string name, int day, WallPlan wall = null)
        {
            while (Get("project_" + next) != null) next++;
            var p = new Project { Id = "project_" + next++, Kind = k, Site = site, Pad = pad, Cost = CostOf(k), Founder = key, FounderName = name, Day = day, Wall = wall };
            site.Id = p.Id;
            All.Add(p);
            Give(p, key, name, k.First, day);
            return p;
        }

        /// <summary>Puts coins into a project's pot: so many it took (no more than it still needs).</summary>
        public int Give(Project p, string key, string name, int coins, int day)
        {
            int n = p.Finished ? 0 : Math.Clamp(coins, 0, p.Left);
            if (n == 0) return 0;
            var g = p.Givers.FirstOrDefault(x => x.Key == key);
            if (g == null) p.Givers.Add(g = new Giver { Key = key });
            g.Name = name;
            g.Coins += n;
            p.Givers.Sort((a, b) => b.Coins.CompareTo(a.Coins));
            p.Paid += n;
            if (p.Left == 0 && !p.Kind.Pot) p.Done = Math.Max(1, day);
            return n;
        }

        /// <summary>Why somebody may not give a project up (null: they may): only who founded it, and not once it is finished.</summary>
        public static string DropProblem(Project p, string key) => p.Finished ? Loc.N("It is finished: it belongs to everybody now") : p.Founder != key ? Loc.N("Only whoever founded it can give it up") : null;

        /// <summary>Why the fireworks may not go up this evening as they are (null: they may, or will).</summary>
        public static string TonightProblem(Project p, string key) => !p.Kind.Pot ? Loc.N("Those are no fireworks") : p.Paid < LeastShow ? Loc.N("There is too little in the pot for a show") : p.GivenBy(key) == 0 ? Loc.N("Only who gave something can say so") : null;

        /// <summary>Is there a show this evening?</summary>
        public static bool Lit(Project p) => p.Kind.Pot && p.Paid >= LeastShow && (p.Tonight || p.Left == 0);

        /// <summary>The show begins: what is in the pot is spent, and the pot begins again.</summary>
        public static void Light(Project p, int day)
        {
            p.ShowDay = day; p.ShowPaid = p.Paid;
            p.Paid = 0; p.Tonight = false;
            p.Givers.Clear();
        }

        // ---- saving, and what the others are told

        public JsonObject ToJson() => new() { ["v"] = 1, ["next"] = next, ["all"] = new JsonArray(All.Select(p => (JsonNode)p.ToJson()).ToArray()) };

        public static List<Project> Read(JsonNode n) => (n?["all"] as JsonArray ?? new JsonArray()).Select(x => Project.FromJson(x)).Where(p => p != null).ToList();
        public void Next(JsonNode n) => next = Math.Max(1, (int?)n?["next"] ?? 1);
        public void Clear() { All.Clear(); next = 1; }
    }
}
