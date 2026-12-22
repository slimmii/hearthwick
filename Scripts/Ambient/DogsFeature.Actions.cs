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
            if (TreatFocus is Dog fed) yield return PlayerAction.Key(TreatAction, Loc.F("Give {0} a treat", fed.DogName), ActionSlot.Focus, 10) with { Short = Loc.T("Give a treat"), About = fed.DogName };
            if (StayFocus is Dog told)
                yield return PlayerAction.Key(StayAction, told.Staying ? Loc.F("Call {0} along", told.DogName) : Loc.F("Tell {0} to stay", told.DogName), ActionSlot.Focus, 11) with { Short = told.Staying ? Loc.T("Come along") : Loc.T("Stay here"), About = told.DogName };
        }
    }
}
