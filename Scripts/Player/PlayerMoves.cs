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
        static string drag, dragLang;

        public void Actions(GameWorld w, List<PlayerAction> into)
        {
            var p = w.Player;
            if (p.Fainted || !p.ControlsEnabled) return;
            if (p.Riding == null)
            {
                if (p.Gliding)
                {
                    into.Add(A.Keys(Loc.T("Steer"), Slot.Move, 0, A.Wasd));
                    into.Add(A.Key(GameInput.Sprint, Loc.T("Speed up"), Slot.Move, 1));
                    into.Add(A.Key(GameInput.Walk, Loc.T("Brake"), Slot.Move, 2));
                    into.Add(A.Key(GameInput.Jump, Loc.T("Fold the wing"), Slot.Context, 10));
                    if (p.GlideLift > 0.5f) into.Add(A.Note(Loc.T("Warm air from the fire: circle in it to climb")));
                }
                else if (p.OnLadder != null)
                {
                    into.Add(A.Keys(Loc.T("Climb / turn back"), Slot.Move, 0, A.UpDown));
                    into.Add(A.Key(GameInput.Sprint, Loc.T("Faster"), Slot.Move, 1));
                    into.Add(A.Key(GameInput.Jump, Loc.T("Let go"), Slot.Context, 10));
                }
                else if (p.OnCliff)
                {
                    // (breath is the ring by the climber: PlayerCharacter.Cliff.cs)
                    if (p.Winded) into.Add(A.Note(Loc.T("Winded: rest on a ledge")));
                    into.Add(A.Keys(Loc.T("Up / down"), Slot.Move, 0, A.UpDown));
                    into.Add(A.Keys(Loc.T("Along the rock"), Slot.Move, 1, A.LeftRight));
                    into.Add(A.Key(GameInput.Jump, Loc.T("Leap"), Slot.Context, 10));
                    into.Add(A.Key(GameInput.Walk, Loc.T("Let go"), Slot.Context, 11));
                }
                else if (p.Swimming)
                {
                    into.Add(A.Keys(Loc.T("Swim"), Slot.Move, 0, A.Wasd));
                    into.Add(A.Key(GameInput.Sprint, Loc.T("Crawl"), Slot.Move, 1));
                    into.Add(A.Key(GameInput.Walk, Loc.T("Paddle"), Slot.Move, 2, more: true));
                    if (p.Ledge != null) into.Add(A.Key(GameInput.Jump, Loc.T("Climb out"), Slot.Context, 0));
                    else into.Add(A.Key(GameInput.Jump, Loc.T("Hop"), Slot.Move, 3));
                }
                else if (p.Seated == null)
                {
                    if (p.GliderReady) into.Add(A.Key(GameInput.Jump, Loc.T("Open the paraglider"), Slot.Context, 0));
                    into.Add(new A(A.Wasd, Loc.T("Move"), Slot.Global, -10, more: true));
                    into.Add(A.Key(GameInput.Sprint, Loc.T("Sprint"), Slot.Global, -9, more: true));
                    into.Add(A.Key(GameInput.Jump, Loc.T("Jump, again: flip"), Slot.Global, -8, more: true));
                    into.Add(A.Key(GameInput.Walk, Loc.T("Walk"), Slot.Global, -7, more: true));
                    into.Add(A.Key(GameInput.Customize, Loc.T("Look"), Slot.Global, 15));
                }
            }
            if (dragLang != Loc.Lang) { dragLang = Loc.Lang; drag = "=" + Loc.T("Right-drag"); }
            into.Add(A.Key(drag, Loc.T("Camera"), Slot.Global, 90, more: true));
            into.Add(A.Key(GameInput.Cancel, Loc.T("Menu"), Slot.Global, 91, more: true));
        }
    }
}
