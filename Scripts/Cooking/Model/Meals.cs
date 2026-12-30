// What a player has eaten and what it still does (engine-free): one boost per herb's kind, how strong and for how long yet. Several
// kinds go together. Eating the same kind again adds to it: what is left of a weaker one counts for less, so nobody stretches a
// feast with soups, and there is an end to how much one can eat. Kept in the bag's file (Bag/Model/Bag.cs: each player's own, never
// sent), stepped by CookingFeature while one plays. What the numbers do is with whoever asks: PlayerCharacter (walking, swimming,
// diving, climbing), Fishing/FishingFeature.cs, Dwarves/MineFeature.Digging.cs and Boats/Boat.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hearthwick.Cooking.Model
{
    /// <summary>A boost at work.</summary>
    public sealed class Running
    {
        public Boost Boost;
        /// <summary>1..5 (Recipes.StarsOf).</summary>
        public int Stars;
        /// <summary>Seconds of play left.</summary>
        public double Left;
    }

    public sealed class Meals
    {
        /// <summary>How long a helping lasts (seconds of play), by how much longer when eaten warm beside a fire, and how much of one
        /// kind there can be at once.</summary>
        public const double Lasts = 480, Warm = 1.5, Most = 960;
        /// <summary>With this much left there is no room for more of it.</summary>
        const double Full = Most - 60;

        readonly List<Running> running = new();
        /// <summary>In the order they were first eaten.</summary>
        public IReadOnlyList<Running> All => running;
        public Running Get(Boost b) { foreach (var r in running) if (r.Boost == b) return r; return null; }
        public int Stars(Boost b) => Get(b)?.Stars ?? 0;

        /// <summary>Is there room for another helping of this?</summary>
        public bool CanEat(Boost b, int stars) => Get(b) is not Running r || Kept(r, stars) < Full;

        /// <summary>What is left of a boost once one of so many stars is eaten on top of it.</summary>
        static double Kept(Running r, int stars) => r.Left * Math.Min(1.0, r.Stars / (double)Math.Max(r.Stars, stars));

        /// <summary>Eats a helping (false: no room for it). A weaker one than what is at work adds less time to it.</summary>
        public bool Eat(Boost b, int stars, bool warm)
        {
            stars = Math.Clamp(stars, 1, Recipes.MostStars);
            if (!CanEat(b, stars)) return false;
            double time = Lasts * (warm ? Warm : 1.0);
            if (Get(b) is Running r)
            {
                int top = Math.Max(r.Stars, stars);
                r.Left = Math.Min(Most, Kept(r, stars) + time * stars / top);
                r.Stars = top;
            }
            else running.Add(new Running { Boost = b, Stars = stars, Left = Math.Min(Most, time) });
            return true;
        }

        /// <summary>Time goes by. What wore off just now.</summary>
        public List<Boost> Step(double dt)
        {
            List<Boost> over = null;
            for (int i = running.Count - 1; i >= 0; i--)
            {
                running[i].Left -= dt;
                if (running[i].Left > 0) continue;
                (over ??= new()).Add(running[i].Boost);
                running.RemoveAt(i);
            }
            return over;
        }

        /// <summary>The dishes one has ever cooked (their ids in the bag, Recipes.MealId).</summary>
        public readonly SortedSet<string> Cooked = new(StringComparer.Ordinal);

        public void Clear() { running.Clear(); Cooked.Clear(); }

        /// <summary>Is there anything to keep?</summary>
        public bool Any => running.Count > 0 || Cooked.Count > 0;
        public JsonObject ToJson() => new()
        {
            ["at_work"] = new JsonArray(running.Select(r => (JsonNode)new JsonObject { ["boost"] = r.Boost.ToString().ToLowerInvariant(), ["stars"] = r.Stars, ["left"] = Math.Round(r.Left, 1) }).ToArray()),
            ["cooked"] = new JsonArray(Cooked.Select(c => (JsonNode)c).ToArray()),
        };

        public static Meals FromJson(JsonNode n)
        {
            var m = new Meals();
            if (n is not JsonObject o) return m;
            if (o["cooked"] is JsonArray had) foreach (var c in had) if ((string)c is string id) m.Cooked.Add(id);
            if (o["at_work"] is not JsonArray arr) return m;
            foreach (var j in arr)
            {
                if (!Enum.TryParse<Boost>((string)j?["boost"] ?? "", true, out var b) || !Enum.IsDefined(b) || m.Get(b) != null) continue;
                double left = Math.Min(Most, (double?)j["left"] ?? 0);
                if (left > 0) m.running.Add(new Running { Boost = b, Stars = Math.Clamp((int?)j["stars"] ?? 1, 1, Recipes.MostStars), Left = left });
            }
            return m;
        }

        // ---------------------------------------------------------------- what the stars are worth

        /// <summary>(Four and five only with water from a spring in the pan.)</summary>
        static float Pick(int stars, float one, float two, float three, float four, float five) => stars switch { <= 0 => 0f, 1 => one, 2 => two, 3 => three, 4 => four, _ => five };

        /// <summary>How much better (0.2: a fifth) so many stars make one at it: faster on foot, faster in the water, fish sooner at the
        /// float, breath lasting longer, less breath for a climb (and a quicker one), quicker at the rock and the oars.</summary>
        public static float Gain(Boost b, int stars) => b switch
        {
            Boost.Walk => Pick(stars, 0.12f, 0.2f, 0.3f, 0.38f, 0.45f),
            Boost.Swim => Pick(stars, 0.2f, 0.35f, 0.5f, 0.62f, 0.75f),
            Boost.Fish => Pick(stars, 0.3f, 0.45f, 0.6f, 0.7f, 0.8f),
            Boost.Breath => Pick(stars, 0.4f, 0.75f, 1.2f, 1.6f, 2f),
            Boost.Climb => Pick(stars, 0.25f, 0.4f, 0.55f, 0.64f, 0.72f),
            _ => Pick(stars, 0.15f, 0.25f, 0.35f, 0.43f, 0.5f),
        };

        /// <summary>What it is at work now (0: nothing).</summary>
        public float Gain(Boost b) => Gain(b, Stars(b));

        /// <summary>What it does, in a line ("Walk and run 20% faster").</summary>
        public static string Does(Boost b, int stars) => Does(b, Percent(b, stars).ToString());
        /// <summary>The same from one star to three ("Walk and run 12-30% faster"): what a herb can do (without water from a spring).</summary>
        public static string Does(Boost b) => Does(b, $"{Percent(b, 1)}-{Percent(b, 3)}");
        static int Percent(Boost b, int stars) => (int)MathF.Round(Gain(b, stars) * 100f);
        static string Does(Boost b, string by)
        {
            return b switch
            {
                Boost.Walk => Loc.F("Walk and run {0}% faster", by),
                Boost.Swim => Loc.F("Swim and dive {0}% faster", by),
                Boost.Fish => Loc.F("Fish come {0}% sooner, from farther off, and hold on longer", by),
                Boost.Breath => Loc.F("Your breath lasts {0}% longer under water", by),
                Boost.Climb => Loc.F("Climbing takes {0}% less breath, and goes quicker", by),
                _ => Loc.F("Dig and row {0}% faster", by),
            };
        }

        /// <summary>What it is about, in a word or two (English, Loc.N).</summary>
        public static string Called(Boost b) => b switch
        {
            Boost.Walk => Loc.N("Quick feet"), Boost.Swim => Loc.N("Otter's stroke"), Boost.Fish => Loc.N("Fisher's luck"),
            Boost.Breath => Loc.N("Deep breath"), Boost.Climb => Loc.N("Sure grip"), _ => Loc.N("Strong arms"),
        };
    }
}
