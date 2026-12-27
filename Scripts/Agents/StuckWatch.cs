// Is an agent really stuck? An agent may ask to be carried to the nearest town (the tool respawn), but only out of a place
// it cannot leave by itself, never to save itself a walk (docs/agents.md). It is not asked to say so: this watches its
// body, all the time. Stuck is who has been in one place for longer than the walk to a town takes (Long), and has pushed
// (the keys held) to every side and got nowhere (Sides): on a mountain top or a ledge one gets away to some side at
// once, if only down. The tool then still tries to walk to that town, and it helps once a day (Again).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Player;

namespace Hearthwick.Agents
{
    public sealed class StuckWatch
    {
        /// <summary>Metres: who gets this far from where they were is not stuck there (a closed yard behind a castle's wall is 20 m long).</summary>
        public const float Place = 25f;
        /// <summary>Seconds in one place, seconds pushed in vain to each side, seconds between two times being carried off (a day in the game).</summary>
        public const float Long = 300f, Side = 1f, Again = 24f * 60f;
        const float Window = 0.5f, Nowhere = 0.3f;
        static readonly string[] Names = { "north", "east", "south", "west" };

        Vector3 place, from;
        float window, held;
        Vector3 pushed;
        double here;
        double carried = -1e9, clock;
        readonly float[] vain = new float[4];

        /// <summary>Whether they are out of the place they were stuck in.</summary>
        public bool Away(PlayerCharacter p) => p.Here.DistanceSquaredTo(place) > Place * Place;

        public void Tick(PlayerCharacter p, float dt)
        {
            clock += dt;
            var at = p.Here;
            if (at.DistanceSquaredTo(place) > Place * Place) { Begin(at); return; }
            here += dt;
            // half a second at a time: the keys held all the while, and hardly an inch further
            window += dt;
            if (p.Wish.LengthSquared() > 0.2f) { held += dt; pushed += p.Wish * dt; }
            if (window < Window) return;
            if (held > window * 0.8f && at.DistanceTo(from) < Nowhere && pushed.LengthSquared() > 0.01f)
                vain[(int)MathF.Round(AgentTools.YawBearing(Mathf.Atan2(-pushed.X, -pushed.Z)) / 90f) % 4] += window;
            from = at; window = 0f; held = 0f; pushed = Vector3.Zero;
        }

        void Begin(Vector3 at)
        {
            place = from = at; here = 0; window = held = 0f; pushed = Vector3.Zero;
            Array.Clear(vain);
        }

        /// <summary>They got away after all, or were carried off: whatever comes next begins anew.</summary>
        public void Free(PlayerCharacter p) => Begin(p.Here);
        public void Carried() => carried = clock;

        /// <summary>Why they are not (yet) stuck, for the agent; null: they are.</summary>
        public string NotStuck()
        {
            if (clock - carried < Again) return $"you were carried to a town not long ago: this helps once a day at most (again in {Math.Ceiling((Again - (clock - carried)) / 60)} minutes)";
            var open = new List<string>();
            for (int i = 0; i < 4; i++) if (vain[i] < Side) open.Add(Names[i]);
            if (open.Count > 0)
                return $"you have not tried every way out: nothing stopped you yet to the {string.Join(", ", open)} (face it, then input_hold move_forward for 6 seconds, till you get no further; or climb, glide, walk_to)";
            if (here < Long) return $"you have been here for {here / 60:0.0} minutes only: go on trying, ask the others for a hand, and call this again in {Math.Ceiling((Long - here) / 60)} minutes if nothing helped";
            return null;
        }
    }
}
