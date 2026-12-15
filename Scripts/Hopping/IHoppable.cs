// An animal one can hop into (Hopping/HopFeature.cs): the farm and pond animals, the goats and the polar bears
// (Ambient/Animals.cs), the dogs (Ambient/Dog.cs) and the horses (Horses/Horse.cs). While someone is in it (Hopper), its
// own will is off: in every game whoever drives it places it and it animates itself from what it is told (HopTo); the
// feature that runs it skips it, and its entity record is not sent (the hopper's own state carries it). Out again
// (HopEnd), it goes on from where it was left.
//
// The features that own animals hand them over as an IHopSource, so a new kind of animal is one more source and one
// more Critter (Model/Critter.cs).
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.Hopping
{
    /// <summary>What a hopped animal does this frame (the hopper's game says it, every game shows it).</summary>
    public enum HopAct : byte { None, Graze, Rest, Sit }

    public struct HopMove
    {
        public Vector3 At;
        public float Yaw, Speed, Climb;
        public HopAct Act;
        public bool Grounded, Swimming, Flutter;
        /// <summary>Seconds since it last called out (E), or -1: its head goes up (a bear rears up).</summary>
        public float Calling;
    }

    public interface IHoppable
    {
        /// <summary>Who it is, the same in every game: "a12" (an ambient animal), "d3" (a dog), "h:ranch2" (a horse).</summary>
        string HopId { get; }
        /// <summary>Its kind (Critter.Of).</summary>
        string HopKind { get; }
        /// <summary>What the prompt calls it ("the sheep", "Biscuit").</summary>
        string HopName { get; }
        Node3D HopNode { get; }
        /// <summary>Its size against a grown one of its kind (a lamb, a piglet, a cub, a small dog).</summary>
        float HopScale { get; }
        /// <summary>It may be hopped into now: nobody in it, not on a rope or ridden, in sight.</summary>
        bool HopFree { get; }
        /// <summary>The player in it (the local one or another's copy), or null: its own will.</summary>
        IAvatar Hopper { get; set; }
        /// <summary>Placed and animated as told (every frame while someone is in it).</summary>
        void HopTo(in HopMove m, float dt);
        /// <summary>Its own will again, from where it stands.</summary>
        void HopEnd();
    }

    /// <summary>A feature with animals one can hop into.</summary>
    public interface IHopSource
    {
        IEnumerable<IHoppable> Hoppables { get; }
    }
}
