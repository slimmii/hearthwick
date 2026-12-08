// A pet as the Pets page (PetsFeature) sees it: one animal that is the player's own and comes when called (the tame dogs,
// the horse). Whoever keeps that kind of animal says which of them are this player's and what can be done with them
// (IPetSource: DogsFeature.Pets.cs, HorsesFeature.Pets.cs): the page itself knows no animal. Farm animals are not pets:
// nobody owns them, and they follow only on a rope.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Core;
using Hearthwick.World;

namespace Hearthwick.Pets
{
    /// <summary>How a pet is doing, for the colour of its status: with you, staying where it was told, waiting for you
    /// (outside a door), or off on its own (a horse grazing at home).</summary>
    public enum PetMood { WithYou, Staying, Waiting, Away }

    /// <summary>A button on a pet's page. Confirm: pressed once it asks this, pressed again it does it (letting go).</summary>
    public sealed record PetButton(string Id, string Label, Action Do, bool Primary = false, string Confirm = null);

    public sealed class Pet
    {
        /// <summary>Stable while the pet is the player's ("dog:12", "horse:own").</summary>
        public string Id;
        public string Name;
        /// <summary>"dog", "puppy", "horse": under the name in the list.</summary>
        public string Kind;
        /// <summary>The list's section ("Dogs", "Horses") and where it comes in the list.</summary>
        public string Group;
        public int GroupOrder;
        /// <summary>The animal in the world (where it is, and the map's paw).</summary>
        public Node3D Body;
        public PetMood Mood;
        /// <summary>One line: "Following you", "Staying · Barleyhollow · 420 m NE".</summary>
        public string Status;
        /// <summary>A stand-in for its portrait, built in the portrait's own little world (PetPortraits), and what makes
        /// it look different (a new portrait when this changes).</summary>
        public Func<Node3D> Model;
        public string ModelKey;
        /// <summary>How big the animal is (the portrait's camera stands back by this).</summary>
        public float ModelSize = 1f;
        /// <summary>Gives it a new name (null: it cannot be renamed from the page).</summary>
        public Action<string> Rename;
        /// <summary>Tells it to stay (true) or calls it along (false); null: it does not stay. "Everyone come / stay" uses it.</summary>
        public Action<bool> Stay;
        public bool Staying;
        public readonly List<PetButton> Buttons = new();
    }

    public interface IPetSource
    {
        /// <summary>This game's player's pets of this kind, now.</summary>
        IEnumerable<Pet> Pets(GameWorld w);
    }

    public static class PetText
    {
        static readonly string[] Compass = { Loc.N("N"), Loc.N("NE"), Loc.N("E"), Loc.N("SE"), Loc.N("S"), Loc.N("SW"), Loc.N("W"), Loc.N("NW") };

        /// <summary>Where something is, for a pet's status: the place's name and how far which way from the player
        /// ("Barleyhollow · 420 m NE"), or just the place when it is near.</summary>
        public static string Where(Vector3 at, Vector3 from)
        {
            var p = new P2(at.X, at.Z);
            string region = WorldLayout.RegionAt(p);
            string place = region == "Countryside" && WorldLayout.NearestTown(p) is { } t ? Loc.F("near {0}", t.Name) : WorldLayout.ShowRegion(region);
            float dx = at.X - from.X, dz = at.Z - from.Z, d = MathF.Sqrt(dx * dx + dz * dz);
            if (d < 25f) return place;
            // (north is -z; the bearing goes round clockwise from it)
            float bearing = MathF.Atan2(dx, -dz) * 180f / MathF.PI;
            int i = (int)MathF.Round(((bearing % 360f) + 360f) % 360f / 45f) % 8;
            return Loc.F("{0} · {1} {2}", place, Distance(d), Loc.T(Compass[i]));
        }

        public static string Distance(float d) => d < 1000f ? Loc.F("{0:0} m", MathF.Round(d / 10f) * 10f) : Loc.F("{0:0.0} km", d / 1000f);
    }
}
