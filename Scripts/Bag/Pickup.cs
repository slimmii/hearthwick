// Something lying in the world to pick up into the bag: E takes it, it flies to whoever took it, and it is in their bag.
// Whoever puts one down gives it its Item and Model, adds it to GameWorld.Interactables and says whether it is there
// (Here). What a bag holds is each player's own, so a pickup says nothing to the other games.
using System;
using Godot;
using Hearthwick.Core;
using Hearthwick.Player;

namespace Hearthwick.Bags
{
    public sealed partial class Pickup : Node3D, IInteractable
    {
        /// <summary>The flight into the bag, seconds.</summary>
        const float FlyTime = 0.9f;

        public string Item;
        /// <summary>The thing itself, a child of this node: it floats off it when taken.</summary>
        public Node3D Model;
        /// <summary>English (Loc.N): what E does.</summary>
        public string Prompt = Loc.N("Pick up");
        /// <summary>It lies here to be taken.</summary>
        public bool Here = true;
        /// <summary>From how far off it can be taken (metres).</summary>
        public float Reach = 2.2f;
        public Action Taken;
        float fly = -1f;
        PlayerCharacter taker;

        /// <summary>On its way into the bag.</summary>
        public bool Flying => fly >= 0f;

        public Vector3 InteractPoint => GlobalPosition;
        public float InteractRadius => Reach;
        public Vector3 MarkerPoint => GlobalPosition + Vector3.Up * 0.75f;
        public string InteractPrompt => Loc.T(Prompt);
        public bool CanInteract(PlayerCharacter p) => Here && !Flying;

        public void Interact(PlayerCharacter p)
        {
            if (!CanInteract(p) || GameWorld.Current?.Feature<BagFeature>() is not BagFeature bag) return;
            if (bag.Put(Item) <= 0) return;
            fly = 0f;
            taker = p;
            Taken?.Invoke();
        }

        public override void _Process(double delta)
        {
            if (Model == null) return;
            if (Flying)
            {
                fly += (float)delta / FlyTime;
                if (fly >= 1f || !IsInstanceValid(taker)) { fly = -1f; taker = null; Model.Position = Vector3.Zero; Model.Scale = Vector3.One; }
                else
                {
                    // up out of where it lay, then to their chest, getting small
                    var to = taker.GlobalPosition + Vector3.Up * 0.75f * taker.Rig.Scale.Y;
                    float k = Mathf.SmoothStep(0.15f, 1f, fly);
                    Model.GlobalPosition = GlobalPosition.Lerp(to, k) + Vector3.Up * 0.55f * Mathf.Sin(Mathf.Pi * Mathf.Min(fly * 1.1f, 1f));
                    Model.Scale = Vector3.One * Mathf.Lerp(1f, 0.15f, Mathf.SmoothStep(0.55f, 1f, fly));
                }
            }
            Model.Visible = Here || Flying;
        }
    }
}
