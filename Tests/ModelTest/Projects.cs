// What the valley builds together (Scripts/Projects/Model): the kinds and their pieces, the pot and who gave, what may be done and
// what not, that it is kept as it was, the ground it may stand on, and the fireworks (the same in every game, and never more at
// once than can be drawn).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Projects.Model;
using Hearthwick.World;

static partial class Program
{
    static void ProjectChecks()
    {
        // the kinds: something stands from the first stone on, all that is worked with goes again, and coins always buy something soon
        Check(ProjectKinds.All.Count == 4 && ProjectKinds.All.Select(k => k.Id).Distinct().Count() == 4 && ProjectKinds.Get("nonsense") == null, "four things to build together");
        foreach (var k in ProjectKinds.All.Where(k => k.Town == null))
        {
            Check(k.First > 0 && k.First * 10 < k.Cost && k.Pieces.Select(p => p.Id).Distinct().Count() == k.Pieces.Count && k.Pieces.All(p => p.From >= 0f && p.From <= 1f && p.Until > p.From), $"{k.Id}: its pieces are in order");
            float first = k.First / (float)k.Cost;
            Check(k.Pieces.Any(p => p.Stands(first)), $"{k.Id}: something stands from the first stone on");
            Check(k.Pieces.Where(p => !p.Works).All(p => p.Stands(1f)) && k.Pieces.Where(p => p.Works).All(p => !p.Stands(1f)), $"{k.Id}: finished, all of it stands and nothing one works with");
            if (!k.Pot) Check(k.Pieces.Any(p => p.Works && p.Stands(first)) && k.Pieces.Any(p => p.From >= 1f), $"{k.Id}: it begins as a building site, and the last coins bring something");
            Check(k.Pieces.All(p => p.Works || p.From == 0f || p.Name != null), $"{k.Id}: what comes has a name");
            var steps = k.Pieces.SelectMany(p => p.Works ? new[] { p.From, p.Until } : new[] { p.From }).Append(1f).Where(f => f <= 1f).Distinct().OrderBy(f => f).ToList();
            float gap = steps.Zip(steps.Skip(1), (a, b) => b - a).Max();
            Check(gap <= 0.2f, $"{k.Id}: never long without anything new ({gap:0.00})");
            int half = k.Tiles / 2; float edge = k.Tiles * WorldLayout.Tile * 0.5f;
            Check(MathF.Abs(k.Board.X) < edge && MathF.Abs(k.Board.Z) < edge && half > 0, $"{k.Id}: its board is on its ground");
        }
        var tower = ProjectKinds.Get(ProjectKinds.Tower); var fires = ProjectKinds.Get(ProjectKinds.Fireworks);
        // the scaffold is there before the wall it is for, lift by lift, and comes down again from the top
        var lifts = tower.Pieces.Where(p => p.Id.StartsWith("lift")).ToList();
        Check(lifts.Count == 6 && lifts.Zip(lifts.Skip(1), (a, b) => a.From < b.From && a.Until > b.Until).All(x => x) && lifts[0].From < tower.Pieces.First(p => p.Id == "plinth").From, "the scaffold goes up before the walls and comes down from the top");

        // founding, giving
        var c = new Commons();
        var site = Commons.SiteOf(tower, new P2(40f, -80f), 1);
        var t = c.Found(tower, site, 6f, "a", "Ann", 3);
        Check(t.Id == "project_1" && t.Site.Id == t.Id && t.Paid == tower.First && t.GivenBy("a") == tower.First && t.Founder == "a" && !t.Finished && c.Open(tower) == t, "whoever founds it pays the first stone");
        Check(c.Problem(tower) != null && c.Problem(fires) == null, "one of a kind at a time, the others beside it");
        Check(t.Next is { } n && n.Coins == (int)Math.Ceiling(n.Piece.From * (double)t.Cost - 0.01) - t.Paid && n.Piece.Name != null, "it says what comes next, and for how much");
        int nx = t.Next.Value.Coins; var piece = t.Next.Value.Piece;
        c.Give(t, "b", "Ben", nx - 1, 3); Check(!piece.Stands(t.Share), "a coin short it is not there yet");
        c.Give(t, "b", "Ben", 1, 3); Check(piece.Stands(t.Share) && t.Next.Value.Piece != piece, "with that coin it stands");
        Check(c.Give(t, "a", "Ann", 0, 3) == 0 && c.Give(t, "a", "Ann", -50, 3) == 0, "nothing, or less, is no gift");
        c.Give(t, "c", "Cas", 20000, 4);
        Check(t.Givers.Select(g => g.Key).SequenceEqual(new[] { "c", "b", "a" }) && t.Givers.Sum(g => g.Coins) == t.Paid, "who gave most is first, and nothing gets lost");
        Check(Commons.DropProblem(t, "b") != null && Commons.DropProblem(t, "a") == null, "only who founded it may give it up");
        int left = t.Left;
        Check(c.Give(t, "b", "Ben", 1000000, 5) == left && t.Finished && t.Done == 5 && t.Paid == t.Cost && t.Next == null, "it takes no more than it needs, and then it is finished");
        Check(c.Give(t, "b", "Ben", 10, 5) == 0 && Commons.DropProblem(t, "a") != null, "finished it takes nothing, and is everybody's");
        Check(c.Problem(tower) == null && c.CostOf(tower) == (int)(tower.Cost * 1.5) && ProjectKinds.CostOf(fires, 4) == fires.Cost, "the next tower costs half as much again; the pot stays as large");

        // the fireworks: a pot that is spent and begins again
        var f = c.Found(fires, Commons.SiteOf(fires, new P2(-80f, 40f), 0), 5f, "a", "Ann", 5);
        Check(!Commons.Lit(f) && Commons.TonightProblem(f, "a") != null, "too little in the pot: no show");
        c.Give(f, "b", "Ben", 1000, 5);
        Check(Commons.TonightProblem(f, "a") == null && Commons.TonightProblem(f, "z") != null && Commons.TonightProblem(t, "a") != null && !Commons.Lit(f), "somebody who gave may say this evening");
        f.Tonight = true; Check(Commons.Lit(f), "said so, they go up");
        f.Tonight = false; c.Give(f, "b", "Ben", 100000, 5); Check(Commons.Lit(f) && !f.Finished && f.Left == 0, "a full pot goes up by itself");
        Commons.Light(f, 6);
        Check(f.Paid == 0 && f.Givers.Count == 0 && f.ShowDay == 6 && f.ShowPaid == fires.Cost && !Commons.Lit(f) && c.Give(f, "a", "Ann", 5, 7) == 5, "the pot is spent and begins again");

        // kept as it was
        var text = c.ToJson().ToJsonString(); var d = new Commons();
        d.All.AddRange(Commons.Read(JsonNode.Parse(text))); d.Next(JsonNode.Parse(text));
        Check(d.ToJson().ToJsonString() == text && d.All[0].Site.Center.X == t.Site.Center.X && d.All[0].Site.Center.Z == t.Site.Center.Z && d.All[0].Site.Turns == 1, "the projects are kept as they were");
        Check(Commons.Read(JsonNode.Parse("{\"all\":[{\"kind\":\"zeppelin\",\"id\":\"project_9\"},7,{\"kind\":\"fireworks\"}]}")).Count == 0 && Commons.Read(null).Count == 0, "what this version does not know is left out");
        while (c.All.Count < Commons.Most) { var k = ProjectKinds.Get(ProjectKinds.Springs); var p = c.Found(k, Commons.SiteOf(k, new P2(0, 0), 0), 0f, "a", "Ann", 8); c.Give(p, "a", "Ann", p.Cost, 8); }
        Check(c.Problem(ProjectKinds.Get(ProjectKinds.Springs)) != null && c.All.Select(p => p.Id).Distinct().Count() == c.All.Count, "at some point the valley is full");

        WallChecks();

        // the show: the same everywhere, another every night, bigger for more, and never more at once than there is room for
        for (int day = 1; day <= 60; day++)
        {
            var full = new FireworksShow(1207, day, fires.Cost, fires.Cost); var least = new FireworksShow(1207, day, Commons.LeastShow, fires.Cost);
            if (day == 1)
            {
                Check(full.Shells.SequenceEqual(new FireworksShow(1207, day, fires.Cost, fires.Cost).Shells) && !full.Shells.SequenceEqual(new FireworksShow(1207, 2, fires.Cost, fires.Cost).Shells), "the same show in every game, another one another night");
                Check(least.Shells.Count >= 20 && full.Shells.Count > least.Shells.Count * 4 && full.Length > least.Length * 2 && full.Wheels && !least.Wheels, "more coins, a bigger show");
            }
            if (full.Densest() > FireworksShow.Slots || full.Length > 130f || least.Length < 25f || full.Shells.Any(s => s.Ends > full.Length || s.High < 35f)) Check(false, $"the show of day {day}: {full.Densest()} at once, {full.Length:0} s");
        }
    }
}
