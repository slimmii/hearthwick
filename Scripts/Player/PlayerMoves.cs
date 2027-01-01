// The keys of the player's own states for the HUD (Core/PlayerActions.cs): walking, swimming, a ladder, a cliff, the
// paraglider. What a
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
                if (p.Gliding)
                {
                    yield return A.Keys(Loc.T("Steer"), Slot.Move, 0, GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
                    yield return A.Key(GameInput.Sprint, Loc.T("Speed up"), Slot.Move, 1);
                    yield return A.Key(GameInput.Walk, Loc.T("Brake"), Slot.Move, 2);
                    yield return A.Key(GameInput.Jump, Loc.T("Fold the wing"), Slot.Context, 10);
                    if (p.Racing) yield return A.Note(p.Updraft > 0.5f ? Loc.T("Up you go!") : Loc.T("Fly through the columns of rising air"));
                    else if (p.GlideLift > 0.5f) yield return A.Note(Loc.T("Warm air from the fire: circle in it to climb"));
                }
                else if (p.OnLadder != null)
                {
                    yield return A.Keys(Loc.T("Climb / turn back"), Slot.Move, 0, GameInput.Forward, GameInput.Back);
                    yield return A.Key(GameInput.Sprint, Loc.T("Faster"), Slot.Move, 1);
                    yield return A.Key(GameInput.Jump, Loc.T("Let go"), Slot.Context, 10);
                }
                else if (p.OnCliff)
                {
                    // (breath is the ring by the climber: PlayerCharacter.Cliff.cs)
                    if (p.Winded) yield return A.Note(Loc.T("Winded: rest on a ledge"));
                    yield return A.Keys(Loc.T("Up / down"), Slot.Move, 0, GameInput.Forward, GameInput.Back);
                    yield return A.Keys(Loc.T("Along the rock"), Slot.Move, 1, GameInput.Left, GameInput.Right);
                    yield return A.Key(GameInput.Jump, Loc.T("Leap"), Slot.Context, 10);
                    yield return A.Key(GameInput.Walk, Loc.T("Let go"), Slot.Context, 11);
                }
                else if (p.Diving)
                {
                    // (the breath is the ring by the diver: Diving/DivingFeature.cs)
                    if (p.Air < 0.3f) yield return A.Note(Loc.T("Running out of air: up to the surface!"));
                    yield return A.Keys(Loc.T("Swim where you look"), Slot.Move, 0, GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
                    yield return A.Key(GameInput.Sprint, Loc.T("Faster"), Slot.Move, 1);
                    yield return A.Key(GameInput.Jump, Loc.T("Up"), Slot.Move, 2);
                    yield return A.Key(GameInput.Walk, Loc.T("Down"), Slot.Move, 3);
                }
                else if (p.Swimming || p.Mermaid)
                {
                    yield return A.Keys(Loc.T("Swim"), Slot.Move, 0, GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right);
                    yield return A.Key(GameInput.Sprint, p.Mermaid ? Loc.T("Faster") : Loc.T("Crawl"), Slot.Move, 1);
                    if (p.DeepHere) yield return A.Key(GameInput.Walk, Loc.T("Dive"), Slot.Context, 1);
                    else if (!p.Mermaid) yield return A.Key(GameInput.Walk, Loc.T("Paddle"), Slot.Move, 2, more: true);
                    if (p.Ledge != null) yield return A.Key(GameInput.Jump, Loc.T("Climb out"), Slot.Context, 0);
                    else yield return A.Key(GameInput.Jump, p.Mermaid ? Loc.T("Leap") : Loc.T("Hop"), Slot.Move, 3);
                }
                else if (p.Seated == null)
                {
                    if (p.GliderReady) yield return A.Key(GameInput.Jump, Loc.T("Open the paraglider"), Slot.Context, 0);
                    yield return new A(new[] { GameInput.Forward, GameInput.Left, GameInput.Back, GameInput.Right }, Loc.T("Move"), Slot.Global, -10, more: true);
                    yield return A.Key(GameInput.Sprint, Loc.T("Sprint"), Slot.Global, -9, more: true);
                    yield return A.Key(GameInput.Jump, Loc.T("Jump, again: flip"), Slot.Global, -8, more: true);
                    yield return A.Key(GameInput.Walk, Loc.T("Walk"), Slot.Global, -7, more: true);
                    yield return A.Deed(GameInput.Customize, Loc.T("Change your look"), "look", 30);
                }
            }
            yield return A.Key("=" + Loc.T("Right-drag"), Loc.T("Camera"), Slot.Global, 90, more: true);
            yield return A.Page(GameInput.Cancel, Loc.T("Menu"), "menu", 99);
        }
    }
}
