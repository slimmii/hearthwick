// A round at the range (engine-free): the player and two who shoot there every day, nine arrows each, three at every distance, one after
// the other at their own targets. What an arrow is worth is what it hit (Target.Worth, coins). Whoever has the most at the end has won; of two
// with as much the one whose arrows lie nearer the middle.
using System;
using System.Collections.Generic;

namespace Hearthwick.Archery.Model
{
    public sealed class ArcherScore
    {
        public string Name;
        /// <summary>What each arrow so far was worth.</summary>
        public readonly List<int> Arrows = new();
        public int Coins { get; private set; }
        /// <summary>How far off the middle they all were together (metres).</summary>
        public float Off { get; private set; }
        public bool Done => Arrows.Count >= ArcheryKinds.Sheaf;
        public int Add(float off)
        {
            int n = Target.Worth(off);
            Arrows.Add(n);
            Coins += n;
            Off += MathF.Min(off, 2f * Target.R);
            return n;
        }
    }

    public sealed class ArcheryMatch
    {
        public readonly ArcheryKind Kind;
        public readonly ArcherScore Me;
        /// <summary>The others (none when one only practises).</summary>
        public readonly ArcherScore[] Rivals;
        readonly Random dice;

        public ArcheryMatch(ArcheryKind kind, string me, Random dice)
        {
            Kind = kind; this.dice = dice;
            Me = new ArcherScore { Name = me };
            Rivals = kind.Near <= 0f ? Array.Empty<ArcherScore>() : Array.ConvertAll(ArcheryKinds.Rivals, n => new ArcherScore { Name = n });
        }

        /// <summary>Which target the how manieth arrow goes at (0 the nearest; three arrows each).</summary>
        public static int TargetOf(int arrow) => Math.Min(ArcherySpot.Distances.Length - 1, arrow / (ArcheryKinds.Sheaf / ArcherySpot.Distances.Length));
        public int MyTarget => TargetOf(Me.Arrows.Count);
        /// <summary>Everybody has shot their arrows.</summary>
        public bool Done { get { if (!Me.Done) return false; foreach (var r in Rivals) if (!r.Done) return false; return true; } }

        /// <summary>Where one of the others hits with their next arrow: how far aside and up from the middle of its target (metres).</summary>
        public (float X, float Y) Shot(int rival)
        {
            float s = (Kind.Near + Kind.Far * ArcherySpot.Distances[TargetOf(Rivals[rival].Arrows.Count)]) * (rival == 0 ? 1.08f : 0.94f);
            return (s * Gauss(), s * Gauss());
        }
        float Gauss() => (float)(Math.Sqrt(-2.0 * Math.Log(1.0 - dice.NextDouble())) * Math.Cos(Math.Tau * dice.NextDouble()));

        static bool Ahead(ArcherScore a, ArcherScore b) => a.Coins != b.Coins ? a.Coins > b.Coins : a.Off < b.Off;
        /// <summary>The place one has now (1: the first).</summary>
        public int Place(ArcherScore of)
        {
            int n = 1;
            if (of != Me && !Ahead(of, Me)) n++;
            foreach (var r in Rivals) if (r != of && Ahead(r, of)) n++;
            return n;
        }
        public bool Won => Rivals.Length > 0 && Place(Me) == 1;
    }
}
