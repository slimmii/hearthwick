// What the dog keys do for the dog in focus, for the HUD (Core/PlayerActions.cs): a treat (X) and stay / come along (V).
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature : IActionSource
    {
        public void Actions(GameWorld w, List<PlayerAction> into)
        {
            if (w.Focus is not Dog) return;
            if (TreatFocus is Dog fed) into.Add(PlayerAction.Key(TreatAction, Loc.F("Give {0} a treat", fed.DogName), ActionSlot.Focus, 10));
            if (StayFocus is Dog told)
                into.Add(PlayerAction.Key(StayAction, told.Staying ? Loc.F("Call {0} along", told.DogName) : Loc.F("Tell {0} to stay", told.DogName), ActionSlot.Focus, 11));
        }
    }
}
