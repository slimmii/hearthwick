// The keys of the player's own states for the HUD (Core/PlayerActions.cs): walking, swimming, a ladder, a cliff. What a
// horse, the train or the cable car does with the keys, they say themselves.
using System.Collections.Generic;
using Hearthwick.Core;
using A = Hearthwick.Core.PlayerAction;
using Slot = Hearthwick.Core.ActionSlot;

namespace Hearthwick.Player
{
    public sealed class PlayerMoves : IActionSource
    {
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            var p = w.Player;
            if (p.Fainted || !p.ControlsEnabled) yield break;
            if (p.Riding == null)
            {
                if (p.OnLadder != null)
                {
                    yield return A.Keys("Climb / turn back", Slot.Move, 0, GameInput.Forward, GameInput.Back);
                    yield return A.Key(GameInput.Sprint, "Faster", Slot.Move, 1);
                    yield return A.Key(GameInput.Jump, "Let go", Slot.Context, 10);
                }
                else if (p.OnCliff)
                {
                    // (breath is the ring by the climber: PlayerCharacter.Cliff.cs)
                    if (p.Winded) yield return A.Note("Winded: rest on a ledge");
                    yield return A.Keys("Up / down", Slot.Move, 0, GameInput.Forward, GameInput.Back);
                    yield return A.Keys("Along the rock", Slot.Move, 1, GameInput.Left, GameInput.Right);
                    yield return A.Key(GameInput.Jump, "Leap", Slot.Context, 10);
                    yield return A.Key(GameInput.Walk, "Let go", Slot.Context, 11);
                }
                else if (p.Swimming)
                {
                    yield return A.Keys("Swim", Slot.Move, 0, GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
                    yield return A.Key(GameInput.Sprint, "Crawl", Slot.Move, 1);
                    yield return A.Key(GameInput.Walk, "Paddle", Slot.Move, 2, more: true);
                    if (p.Ledge != null) yield return A.Key(GameInput.Jump, "Climb out", Slot.Context, 0);
                    else yield return A.Key(GameInput.Jump, "Hop", Slot.Move, 3);
                }
                else if (p.Seated == null)
                {
                    yield return new A(new[] { GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right }, "Move", Slot.Global, -10, more: true);
                    yield return A.Key(GameInput.Sprint, "Sprint", Slot.Global, -9, more: true);
                    yield return A.Key(GameInput.Jump, "Jump, again: flip", Slot.Global, -8, more: true);
                    yield return A.Key(GameInput.Walk, "Walk", Slot.Global, -7, more: true);
                    yield return A.Key(GameInput.Customize, "Look", Slot.Global, 15);
                }
            }
            yield return A.Key("=Right-drag", "Camera", Slot.Global, 90, more: true);
            yield return A.Key(GameInput.Cancel, "Menu", Slot.Global, 91, more: true);
        }
    }
}
