// The player's tame dogs on the Pets page (Pets/PetsFeature.cs): how each is doing, and calling it, telling it to stay,
// renaming it and letting it go from anywhere (the same requests as V and the naming card: DogsFeature.Commands.cs,
// DogsFeature.Names.cs).
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Core;
using Hearthwick.Pets;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature : IPetSource
    {
        public IEnumerable<Pet> Pets(GameWorld w)
        {
            var me = w.Player.Riding?.GlobalPosition ?? w.Player.GlobalPosition;
            foreach (var d in MyDogs.OrderBy(x => x.Index))
            {
                var dog = d;
                float far = new Vector2(d.GlobalPosition.X - me.X, d.GlobalPosition.Z - me.Z).Length();
                var pet = new Pet
                {
                    Id = "dog:" + d.Index, Name = d.DogName, Kind = d.Kind, Group = "Dogs", GroupOrder = 0, Body = d,
                    Staying = d.Staying, ModelSize = d.Size, ModelKey = $"dog{d.Look}|{d.Pup}|{d.Size}",
                    Model = () => PortraitOf(dog),
                    Rename = name => AskName(dog, name),
                    Stay = stay => AskStay(dog, stay),
                };
                if (d.Staying) { pet.Mood = PetMood.Staying; pet.Status = "Staying · " + PetText.Where(d.GlobalPosition, me); }
                else if (d.Waiting) { pet.Mood = PetMood.Waiting; pet.Status = far < 25f ? "Waiting outside for you" : "Waiting outside · " + PetText.Where(d.GlobalPosition, me); }
                else if (d.Munching) { pet.Mood = PetMood.WithYou; pet.Status = "Munching a treat"; }
                else if (far > 40f) { pet.Mood = PetMood.WithYou; pet.Status = $"On the way to you · {PetText.Distance(far)}"; }
                else { pet.Mood = PetMood.WithYou; pet.Status = "Following you"; }
                pet.Buttons.Add(d.Staying
                    ? new PetButton("call", $"Call {d.DogName}", () => AskStay(dog, false), Primary: true)
                    : new PetButton("stay", "Tell it to stay", () => AskStay(dog, true), Primary: true));
                pet.Buttons.Add(new PetButton("release", "Let go…", () => AskRelease(dog), Confirm: $"Really let {d.DogName} go?"));
                yield return pet;
            }
        }

        /// <summary>A stand-in of the dog for its portrait: sitting, wagging, its collar on (no name tag over it).</summary>
        static Node3D PortraitOf(Dog d)
        {
            var dog = new Dog { ProcessMode = ProcessModeEnum.Disabled };
            dog.Ready += () =>
            {
                dog.Setup(-1, d.Look, d.Pup, d.DogName, d.Size);
                dog.SetOwner("you", null);
                foreach (var tag in dog.GetChildren().OfType<Label3D>()) tag.Visible = false;
                dog.Place(Vector3.Zero, 0.15f);
                dog.Hold(DogPose.Sit, 0f, true);
            };
            return dog;
        }
    }
}
