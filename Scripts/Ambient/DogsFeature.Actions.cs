// What the dog keys do for the dog in focus, for the HUD (Core/PlayerActions.cs): a treat (X) and stay / come along (V).
using System.Collections.Generic;
using Hearthwick.Core;

namespace Hearthwick.Ambient
{
    public sealed partial class DogsFeature : IActionSource
    {
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (w.Focus is not Dog) yield break;
            if (TreatFocus is Dog fed) yield return PlayerAction.Key(TreatAction, $"Give {fed.DogName} a treat", ActionSlot.Focus, 10);
            if (StayFocus is Dog told)
                yield return PlayerAction.Key(StayAction, told.Staying ? $"Call {told.DogName} along" : $"Tell {told.DogName} to stay", ActionSlot.Focus, 11);
        }
    }
}
