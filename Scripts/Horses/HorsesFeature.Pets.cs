// The player's own horses on the Pets page (Pets/PetsFeature.cs): where each is and what it is doing, and whistling for
// it from anywhere (as H does for the last one ridden), and renaming it (HorsesFeature.Names.cs).
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Pets;
using Hearthwick.World;

namespace Hearthwick.Horses
{
    public sealed partial class HorsesFeature : IPetSource
    {
        public IEnumerable<Pet> Pets(GameWorld w)
        {
            var p = w.Player;
            var me = p.Riding?.GlobalPosition ?? p.GlobalPosition;
            foreach (var h in Horses.Where(x => x.Owned).OrderBy(x => x.Id))
            {
                var horse = h;
                float far = new Vector2(h.GlobalPosition.X - me.X, h.GlobalPosition.Z - me.Z).Length();
                var pet = new Pet
                {
                    Id = "horse:" + h.Id, Name = h.Look.Name, Kind = Loc.N("horse"), Group = Loc.N("Horses"), GroupOrder = 1, Body = h,
                    ModelSize = 3.1f, ModelKey = LookKey(h), Model = () => PortraitOf(horse),
                    Rename = name => AskName(horse, name),
                };
                bool graze = h.State == HorseState.Graze, wander = h.State == HorseState.Wander;
                if (h.Rider == p) { pet.Mood = PetMood.WithYou; pet.Status = Loc.T("You're riding it"); }
                else if (h.Rider != null) { pet.Mood = PetMood.Away; pet.Status = Loc.F("{0} is riding it", h.Rider.Appearance.Name); }
                else if (h.State == HorseState.Follow) { pet.Mood = PetMood.WithYou; pet.Status = far < 25f ? Loc.T("Coming up to you") : Loc.F("On the way to you · {0}", PetText.Distance(far)); }
                else if (far < 25f) { pet.Mood = PetMood.WithYou; pet.Status = graze ? Loc.T("Grazing near you") : wander ? Loc.T("Wandering near you") : Loc.T("Waiting near you"); }
                else { pet.Mood = PetMood.Away; string where = PetText.Where(h.GlobalPosition, me); pet.Status = graze ? Loc.F("Grazing · {0}", where) : wander ? Loc.F("Wandering · {0}", where) : Loc.F("Waiting · {0}", where); }
                if (h.Rider == null) pet.Buttons.Add(new PetButton("whistle", Loc.T("Whistle"), () => Whistle(horse), Primary: true));
                yield return pet;
            }
        }

        /// <summary>What the horse's portrait shows (its look but not its name, so a new name keeps the portrait).</summary>
        static string LookKey(Horse h)
        {
            var j = h.Look.ToJson();
            j.Remove("name");
            return j.ToJsonString();
        }

        /// <summary>A stand-in of the horse for its portrait: standing still, turned a little toward the camera.</summary>
        static Node3D PortraitOf(Horse h)
        {
            var horse = new Horse { Puppet = true, Name = "Portrait" };
            horse.SetLook(h.Look);
            horse.Ready += () =>
            {
                // (nothing of the world's: no doors open for it, nobody bumps into it)
                DoorOpeners.Remove(horse);
                horse.CollisionLayer = 0;
                horse.CollisionMask = 0;
                horse.PuppetTo(Vector3.Zero, 0.8f, 0f);
            };
            return horse;
        }
    }
}
