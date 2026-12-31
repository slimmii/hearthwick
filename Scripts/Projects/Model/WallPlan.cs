// How a town's wall goes up (engine-free): its parts (the gates, the towers, the stretches of wall between them), the stages each goes through
// from a staked line to the last banner, and at which share of the money each stage comes. The gates first, one after the other; then
// the wall from gate to gate, a front of masons moving along it, scaffolding ahead of them; then the towers' tops; then what makes it a
// pleasure to look at; the last coins hang the banners on the gates. Some three hundred steps, so every few hundred coins something
// new stands, and a milestone each time a gate, or the wall between two of them, is there. What a stage looks like: Projects/WallMeshes.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Projects.Model
{
    /// <summary>A name with others in it ("the arch of {0}": "the north gate"), English templates, shown in the player's language.</summary>
    public sealed record Called(string Text, params object[] Of)
    {
        public string Shown => Of.Length == 0 ? Loc.T(Text) : Loc.F(Text, Of.Select(o => o is Called c ? c.Shown : o).ToArray());
        public string English => Of.Length == 0 ? Text : string.Format(System.Globalization.CultureInfo.InvariantCulture, Text, Of.Select(o => o is Called c ? c.English : o).ToArray());
    }

    /// <summary>A part of the wall: a post (gate, tower) or the run after one. From[k]: the share at which stage k + 1 of it stands (0: only staked out).</summary>
    public sealed class WallPart
    {
        public string Id;
        public int Index;
        public WallPost Post;
        public WallRun Run;
        public Called Name;
        public float[] From;
        public int Stages => From.Length;
        public int StageAt(float share) { int k = 0; while (k < From.Length && share >= From[k]) k++; return k; }
        /// <summary>Its middle on the ground.</summary>
        public P2 Middle => Post?.At ?? Run.At(Run.Long * 0.5f);
    }

    public sealed record WallStep(WallPart Part, int Stage, float From, Called Name);
    public sealed record WallMilestone(float At, Called Name);

    public sealed class WallPlan
    {
        /// <summary>So many stages a gate, a tower of either sort and a stretch of wall go through.</summary>
        public const int GateStages = 11, HatStages = 8, OpenStages = 6, RunStages = 6;

        public readonly TownWall Line;
        public readonly List<WallPart> Parts = new();
        /// <summary>All that comes, in order, and the milestones among it.</summary>
        public readonly List<WallStep> Steps = new();
        public readonly List<WallMilestone> Milestones = new();

        static readonly string[] Compass =
        {
            Loc.N("the north gate"), Loc.N("the north-east gate"), Loc.N("the east gate"), Loc.N("the south-east gate"),
            Loc.N("the south gate"), Loc.N("the south-west gate"), Loc.N("the west gate"), Loc.N("the north-west gate"),
        };
        static readonly string[] Towers =
        {
            Loc.N("the Owl Tower"), Loc.N("the Swallow Tower"), Loc.N("the Miller's Tower"), Loc.N("the Lark Tower"), Loc.N("the Kettle Tower"), Loc.N("the Beacon Tower"), Loc.N("the Pumpkin Tower"), Loc.N("the Heron Tower"),
            Loc.N("the Candle Tower"), Loc.N("the Star Tower"), Loc.N("the Baker's Tower"), Loc.N("the Wind Tower"), Loc.N("the Dove Tower"), Loc.N("the Sunset Tower"), Loc.N("the Honey Tower"), Loc.N("the Watch Tower"),
            Loc.N("the Rose Tower"), Loc.N("the Meadow Tower"), Loc.N("the Bell Tower"), Loc.N("the Hedgehog Tower"), Loc.N("the Apple Tower"), Loc.N("the Lantern Tower"), Loc.N("the Fox Tower"), Loc.N("the Barley Tower"),
            Loc.N("the Smith's Tower"), Loc.N("the Moon Tower"), Loc.N("the Bramble Tower"), Loc.N("the Magpie Tower"), Loc.N("the Thyme Tower"), Loc.N("the Cat Tower"),
        };
        static readonly string[] GateStage =
        {
            Loc.N("the foundations of {0}"), Loc.N("the pillars of {0}"), Loc.N("the arch of {0}"), Loc.N("the vault of {0}"), Loc.N("the two drums of {0}"), Loc.N("the frame of the room over {0}"),
            Loc.N("the room over {0}"), Loc.N("the rafters of {0}"), Loc.N("the roofs of {0}"), Loc.N("the open doors of {0}"), Loc.N("the arms and banners of {0}"),
        };
        static readonly string[] HatStage =
        {
            Loc.N("the foundations of {0}"), Loc.N("the lower half of {0}"), Loc.N("the upper half of {0}"), Loc.N("the guardroom of {0}"),
            Loc.N("the timbered top of {0}"), Loc.N("the rafters of {0}"), Loc.N("the tiled hat of {0}"), Loc.N("the windows and the pennant of {0}"),
        };
        static readonly string[] OpenStage =
        {
            Loc.N("the foundations of {0}"), Loc.N("the lower half of {0}"), Loc.N("the upper half of {0}"), Loc.N("the parapet of {0}"), Loc.N("the merlons of {0}"), Loc.N("the fire basket on {0}"),
        };
        static readonly string[] RunStage =
        {
            Loc.N("the foot of {0}"), Loc.N("the lower courses of {0}"), Loc.N("the upper courses of {0}"), Loc.N("the walk on {0}"), Loc.N("the battlements on {0}"), Loc.N("the flowers and banners on {0}"),
        };
        // (how much work each stage is, beside a stretch of wall's of twenty metres)
        static readonly float[] GateWork = { 2f, 2f, 2f, 2.4f, 2.2f, 1.6f, 1.8f, 1.2f, 2f, 1.4f, 1.2f }, HatWork = { 1f, 1.2f, 1.2f, 1.1f, 1.2f, 0.7f, 1.2f, 0.8f }, OpenWork = { 1f, 1.2f, 1.2f, 0.8f, 0.9f, 0.7f }, RunWork = { 0.9f, 1.1f, 1.1f, 1f, 1f, 0.8f };

        /// <summary>The first thing stands from this share on.</summary>
        const float First = 0.005f;

        public WallPlan(TownWall line)
        {
            Line = line;
            int n = line.Posts.Count;
            var names = Names(line);
            for (int i = 0; i < n; i++)
            {
                var p = line.Posts[i];
                Parts.Add(new WallPart { Id = (p.Gate ? "gate" : "tower") + i, Index = i, Post = p, Name = names[i], From = new float[StagesOf(p.Kind)] });
                Parts.Add(new WallPart { Id = "wall" + i, Index = i, Run = line.Runs[i], Name = new Called(Loc.N("the wall from {0} to {1}"), names[i], names[(i + 1) % n]), From = new float[RunStages] });
            }
            // the order: every stage has its hour, the masons go from one to the next
            var all = new List<(float Hour, WallPart P, int Stage, float Work)>();
            var gates = Parts.Where(p => p.Post?.Gate == true).ToList();
            float T = 0f;
            var ends = new List<(float Hour, Called Name)>();
            for (int g = 0; g < gates.Count; g++)
            {
                for (int k = 0; k < GateStages - 1; k++) all.Add((T + g * 8f + k, gates[g], k, GateWork[k]));
                ends.Add((T + g * 8f + GateStages - 2, new Called(Loc.N("Finished and open: {0}"), gates[g].Name)));
            }
            T = 1000f;
            for (int g = 0; g < gates.Count; g++)
            {
                int at = Parts.IndexOf(gates[g]) + 1, k = 0;
                float last = 0f;
                for (; !(Parts[at % Parts.Count].Post?.Gate ?? false); at++, k++)
                {
                    var p = Parts[at % Parts.Count];
                    int upTo = p.Run != null ? RunStages - 1 : p.Post.Kind == WallPostKind.Hat ? 4 : 5;
                    for (int s = 0; s < upTo; s++) { all.Add((T + k * 1.7f + s, p, s, WorkOf(p, s))); last = MathF.Max(last, T + k * 1.7f + s); }
                }
                ends.Add((last, new Called(Loc.N("The wall runs from {0} to {1}"), gates[g].Name, gates[(g + 1) % gates.Count].Name)));
                T += 1000f;
            }
            var towers = Parts.Where(p => p.Post is { Gate: false }).ToList();
            for (int i = 0; i < towers.Count; i++)
            {
                bool hat = towers[i].Post.Kind == WallPostKind.Hat;
                for (int s = hat ? 4 : 5; s < towers[i].Stages; s++) all.Add((T + i * 2.3f + s - (hat ? 4 : 5), towers[i], s, WorkOf(towers[i], s)));
                if (i == towers.Count / 2) ends.Add((T + i * 2.3f + 3f, new Called(Loc.N("Half of the towers have their tops"))));
            }
            ends.Add((T + 990f, new Called(Loc.N("All the towers have their tops"))));
            T += 1000f;
            foreach (var p in Parts.Where(p => p.Run != null)) all.Add((T + p.Index, p, RunStages - 1, WorkOf(p, RunStages - 1)));
            ends.Add((T + 990f, new Called(Loc.N("There are flowers and banners all along the wall"))));
            T += 1000f;
            for (int g = gates.Count - 1; g >= 0; g--) all.Add((T + gates.Count - g, gates[g], GateStages - 1, GateWork[GateStages - 1]));
            all.Sort((a, b) => a.Hour != b.Hour ? a.Hour.CompareTo(b.Hour) : a.P.Index.CompareTo(b.P.Index));

            float whole = all.Skip(1).Sum(a => a.Work), sum = 0f;
            for (int i = 0; i < all.Count; i++)
            {
                var (hour, p, s, work) = all[i];
                if (i > 0) sum += work;
                float from = i == all.Count - 1 ? 1f : First + (1f - First) * (sum / whole);
                p.From[s] = from;
                Steps.Add(new WallStep(p, s + 1, from, new Called(TextOf(p, s), p.Name)));
                while (ends.Count > 0 && ends[0].Hour <= hour && (i + 1 == all.Count || all[i + 1].Hour > ends[0].Hour)) { Milestones.Add(new WallMilestone(from, ends[0].Name)); ends.RemoveAt(0); }
                while (ends.Count > 0 && i + 1 < all.Count && all[i + 1].Hour > ends[0].Hour) { Milestones.Add(new WallMilestone(from, ends[0].Name)); ends.RemoveAt(0); }
            }
            Milestones.Sort((a, b) => a.At.CompareTo(b.At));
        }

        public static int StagesOf(WallPostKind k) => k == WallPostKind.Gate ? GateStages : k == WallPostKind.Hat ? HatStages : OpenStages;
        static float WorkOf(WallPart p, int s) => p.Run != null ? RunWork[s] * MathF.Max(0.5f, p.Run.Long / 20f) : p.Post.Kind == WallPostKind.Hat ? HatWork[s] : OpenWork[s];
        static string TextOf(WallPart p, int s) => p.Run != null ? RunStage[s] : p.Post.Gate ? GateStage[s] : p.Post.Kind == WallPostKind.Hat ? HatStage[s] : OpenStage[s];

        /// <summary>Every gate by where it lies seen from the middle (no two alike), every tower a name of its own.</summary>
        static Called[] Names(TownWall w)
        {
            var town = WorldLayout.Towns.FirstOrDefault(t => t.Id == w.Town)?.Center ?? w.Middle;
            var res = new Called[w.Posts.Count];
            var taken = new HashSet<int>();
            var pairs = new List<(float Off, int Post, int Way)>();
            for (int i = 0; i < res.Length; i++)
            {
                if (!w.Posts[i].Gate) continue;
                var d = w.Posts[i].At - town;
                float a = MathF.Atan2(d.X, -d.Z) / (MathF.PI / 4f);
                for (int k = 0; k < 8; k++) { float o = MathF.Abs(a - k); o %= 8f; pairs.Add((MathF.Min(o, 8f - o) + (k & 1) * 0.35f, i, k)); }
            }
            foreach (var (_, i, k) in pairs.OrderBy(p => p.Off).ThenBy(p => p.Post)) if (res[i] == null && taken.Add(k)) res[i] = new Called(Compass[k]);
            int t = 0;
            for (int i = 0; i < res.Length; i++) res[i] ??= new Called(Towers[t++ % Towers.Length]);
            return res;
        }

        public WallPart Get(string id) => Parts.FirstOrDefault(p => p.Id == id);
        /// <summary>What comes next, more than this share being paid (null: nothing).</summary>
        public WallStep Next(float share) { foreach (var s in Steps) if (s.From > share) return s; return null; }
        /// <summary>The last that came (null: nothing yet).</summary>
        public WallStep Last(float share) { WallStep l = null; foreach (var s in Steps) { if (s.From > share) break; l = s; } return l; }
        /// <summary>The next milestone, and those passed between two shares.</summary>
        public WallMilestone Ahead(float share) => Milestones.FirstOrDefault(m => m.At > share);
        public IEnumerable<WallMilestone> Passed(float was, float now) => Milestones.Where(m => m.At > was && m.At <= now);
        /// <summary>So many of its steps are done.</summary>
        public int Done(float share) => Steps.Count(s => s.From <= share);
    }
}
