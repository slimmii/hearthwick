// Whether this game has a screen at all. A headless game (a dedicated host, an AI agent's body, a test run with
// --headless) is never looked at: what only the eye needs (birds and butterflies, the fires' flicker and sparks, the
// smoke, the HUD) is skipped there. What matters to play (where things are, physics, the living world, what an agent's
// tools report) never asks this.
using Godot;

namespace Hearthwick.Core
{
    public static class Display
    {
        /// <summary>No screen: nobody sees this game's picture.</summary>
        public static readonly bool Headless = DisplayServer.GetName() == "headless";
    }
}
