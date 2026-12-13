// The snowballs and snowmen players make in the snowy north (engine-free). A pile is one ball lying in the snow, a stack
// of two or three, or one held by a player (carried in their arms or pushed along the ground in front of them: then it is
// one ball, and where it is follows the holder). A ball grows as it is rolled over open snow (Rolled: its size squared by
// Grow per metre, so it is quick at first and slower as it gets big, up to MaxR). A stack is made by putting a ball on top
// of another no smaller than it (Fits), up to MaxHigh; a stack of two or three can be decorated (Decor: a seed, from which
// Scripts/Snowmen/SnowmanMeshes.cs puts eyes, a nose, a hat... on it, so only the number is sent and saved).
//
// The list goes over the net as one line of text (Pack / Unpack) and into the save as json (the feature does that).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Hearthwick.Snowmen.Model
{
    public sealed class SnowPile
    {
        public int Id;
        /// <summary>Where it stands (a held one: where it was last seen, kept up by the game that keeps the list).</summary>
        public float X, Z;
        /// <summary>The way a decorated one's face looks (a yaw: it faces (-sin, -cos)).</summary>
        public float Yaw;
        /// <summary>The balls' radii, the bottom one first (1 to Snowballs.MaxHigh of them).</summary>
        public List<float> Balls = new();
        /// <summary>What it is decorated with (a seed; 0: bare).</summary>
        public int Decor;
        /// <summary>Who made the bottom ball (the player's name).</summary>
        public string Owner = "";
        /// <summary>Who holds it (their net id: SharedWorld.MyId for the local player), or Snowballs.Nobody.</summary>
        public int Holder = Snowballs.Nobody;
        /// <summary>Held: pushed along the ground (rolling, and growing), not carried.</summary>
        public bool Rolling;

        public bool Held => Holder != Snowballs.Nobody;
        public int Count => Balls.Count;
        public float Bottom => Balls.Count > 0 ? Balls[0] : 0f;
        public float Top => Balls.Count > 0 ? Balls[^1] : 0f;
        /// <summary>How tall it stands, from the ground.</summary>
        public float Height => Snowballs.Height(Balls);
        public bool Decorable => !Held && Balls.Count >= 2;

        public SnowPile Copy() => new()
        {
            Id = Id, X = X, Z = Z, Yaw = Yaw, Balls = new List<float>(Balls), Decor = Decor, Owner = Owner, Holder = Holder, Rolling = Rolling,
        };
    }

    public static class Snowballs
    {
        public const int Nobody = -1;
        /// <summary>Balls in a stack at most, and piles in the world (the oldest lone ball goes when there are more).</summary>
        public const int MaxHigh = 3, MaxPiles = 120;
        /// <summary>A new ball's radius, the biggest one rolls, the biggest one is lifted (bigger ones are only rolled).</summary>
        public const float Start = 0.12f, MaxR = 0.55f, MaxCarry = 0.42f;
        /// <summary>How much a ball's radius squared grows per metre rolled over open snow.</summary>
        public const float Grow = 0.011f;
        /// <summary>A ball goes on top of one that is at least this much of its size (a little bigger is let pass: they
        /// snap together easily).</summary>
        public const float Fits = 0.88f;
        /// <summary>How near another pile a ball may be put down (between their edges).</summary>
        public const float Gap = 0.15f;

        /// <summary>A ball of radius r rolled on over `metres` of open snow.</summary>
        public static float Rolled(float r, float metres) => Math.Min(MaxR, MathF.Sqrt(r * r + Grow * Math.Max(0f, metres)));

        /// <summary>How far rolling one from Start to radius r takes (metres).</summary>
        public static float MetresTo(float r) => (r * r - Start * Start) / Grow;

        /// <summary>0 for the smallest ball .. 1 for the biggest.</summary>
        public static float Size(float r) => Math.Clamp((r - Start) / (MaxR - Start), 0f, 1f);

        /// <summary>The centre's height over the ground of ball i of a stack: the bottom one sunk in a little, each next one
        /// sat down into the one under it.</summary>
        public static float CentreY(IReadOnlyList<float> radii, int i)
        {
            if (radii.Count == 0) return 0f;
            float y = radii[0] * 0.88f;
            for (int k = 1; k <= i && k < radii.Count; k++) y += (radii[k - 1] + radii[k]) * 0.8f;
            return y;
        }

        public static float Height(IReadOnlyList<float> radii) => radii.Count == 0 ? 0f : CentreY(radii, radii.Count - 1) + radii[^1];

        /// <summary>Why a ball of radius r does not go on top of this pile, as an id (null: it does).</summary>
        public static string StackProblem(SnowPile p, float r)
        {
            if (p == null || p.Held || p.Count == 0) return "gone";
            if (p.Count >= MaxHigh) return "full";
            if (p.Top < r * Fits) return "too_big";
            return null;
        }

        /// <summary>A decoration seed that is never 0 (bare) and not the one it had.</summary>
        public static int NewDecor(Random rnd, int was)
        {
            int d;
            do d = rnd.Next(1, int.MaxValue); while (d == was);
            return d;
        }

        // ---- the list as one line: id x z yaw decor holder rolling owner r1,r2,r3; ...

        public static string Pack(IEnumerable<SnowPile> piles)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            foreach (var p in piles)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(p.Id.ToString(ci)).Append(' ').Append(p.X.ToString("0.###", ci)).Append(' ').Append(p.Z.ToString("0.###", ci)).Append(' ')
                  .Append(p.Yaw.ToString("0.###", ci)).Append(' ').Append(p.Decor.ToString(ci)).Append(' ').Append(p.Holder.ToString(ci)).Append(' ')
                  .Append(p.Rolling ? '1' : '0').Append(' ').Append(Uri.EscapeDataString(p.Owner ?? "")).Append(' ')
                  .Append(string.Join(",", p.Balls.Select(r => r.ToString("0.####", ci))));
            }
            return sb.ToString();
        }

        public static List<SnowPile> Unpack(string s)
        {
            var list = new List<SnowPile>();
            if (string.IsNullOrEmpty(s)) return list;
            var ci = CultureInfo.InvariantCulture;
            foreach (var part in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var t = part.Split(' ');
                if (t.Length < 9) continue;
                if (!int.TryParse(t[0], NumberStyles.Integer, ci, out int id) || !float.TryParse(t[1], NumberStyles.Float, ci, out float x)
                    || !float.TryParse(t[2], NumberStyles.Float, ci, out float z) || !float.TryParse(t[3], NumberStyles.Float, ci, out float yaw)
                    || !int.TryParse(t[4], NumberStyles.Integer, ci, out int decor) || !int.TryParse(t[5], NumberStyles.Integer, ci, out int holder)) continue;
                var balls = new List<float>();
                foreach (var r in t[8].Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (float.TryParse(r, NumberStyles.Float, ci, out float rv) && rv > 0f) balls.Add(Math.Clamp(rv, 0.05f, MaxR));
                if (balls.Count == 0 || balls.Count > MaxHigh) continue;
                list.Add(new SnowPile
                {
                    Id = id, X = x, Z = z, Yaw = yaw, Decor = decor, Holder = holder, Rolling = t[6] == "1", Owner = Uri.UnescapeDataString(t[7]), Balls = balls,
                });
            }
            return list;
        }
    }
}
