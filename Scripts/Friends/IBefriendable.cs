// Somebody one can make friends with by giving them things (Friends/FriendsFeature.cs): the villagers and the residents
// of the houses players build. Who they are goes by the person, not the face: a villager by its place in VillagersFeature.All,
// a resident by its lot and uid, so becoming someone takes nobody's friends along, and a new look keeps them.
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;

namespace Hearthwick.Friends
{
    public interface IBefriendable : IInteractable
    {
        /// <summary>Who they are in every game of a world: "v12" a villager, "r&lt;lot&gt;:&lt;uid&gt;" a resident.</summary>
        string FriendId { get; }
        /// <summary>What they are called now.</summary>
        string FriendName { get; }
        /// <summary>What their tastes follow from (Model/Tastes.cs): the same in every game.</summary>
        int TasteSeed { get; }
        /// <summary>Where they live: what their presents come from (Model/Gifts.cs: Present).</summary>
        Area FriendHome { get; }
        /// <summary>Out and about, awake: somebody can hand them something.</summary>
        bool CanTakeGift { get; }
        Node3D Body { get; }
        /// <summary>Stops and turns to whoever it is for a while.</summary>
        void Hold(IAvatar who, double seconds);
        /// <summary>Their speech bubble is up (the hearts over their head make way for it).</summary>
        bool Speaking { get; }
        /// <summary>Says a line (a SpokenLine, packed) to everybody about.</summary>
        void Say(string text, double seconds = 4);
    }
}
