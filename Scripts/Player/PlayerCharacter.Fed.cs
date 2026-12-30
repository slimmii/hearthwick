// What the player has eaten and what it does for them (Cooking/: the boosts of a meal; the feature hands them over): faster on foot
// (Walk) and in the water (Swim, DiveMove), a breath that lasts (AirStep), and a lighter climb (PlayerCharacter.Cliff.cs). The
// angler, the miner and the rower ask for theirs themselves.
using Hearthwick.Cooking.Model;

namespace Hearthwick.Player
{
    public sealed partial class PlayerCharacter
    {
        /// <summary>What is at work (the bag's: CookingFeature sets it), or null.</summary>
        public Meals Meals;
        /// <summary>How much better a meal makes them at it now (0: not at all).</summary>
        public float Fed(Boost b) => Meals?.Gain(b) ?? 0f;
        /// <summary>How long (seconds) the hay and water they gave their horse still does it good (Household/HouseholdFeature.cs).</summary>
        public double Fodder;
    }
}
