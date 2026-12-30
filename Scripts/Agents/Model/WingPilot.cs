// The one at the wing's bar (docs/agents.md, Jobs: glide_to): every moment which way to steer and how to hold the bar, to come down at a landing.
// On the way it goes where WingRoute.Need says less height is wanted, on the speed bar while there is height to spare. Near the landing what is
// left of it is flown off in circles, wide and fast high up, tight and on the brakes lower down, so one comes down within a few metres. Engine-free:
// Agents/AgentJobs.Glide.cs flies the player by it, Tests/ModelTest (--wayup) a wing of numbers.
using System;
using Hearthwick.World;

namespace Hearthwick.Agents.Model
{
    public sealed class WingPilot
    {
        readonly WingRoute route;
        readonly WingRoute.Need need;
        readonly Heightfield hf;
        readonly bool thrifty;
        bool fast, circling, wide;
        float sense = 1f;

        /// <summary>thrifty: height to spare is kept for going farther, not spent on speed.</summary>
        public WingPilot(Heightfield hf, WingRoute route, WingRoute.Need need, bool thrifty = false) { this.thrifty = thrifty; this.hf = hf; this.route = route; this.need = need; }

        /// <summary>Metres to the landing, over the ground.</summary>
        public float Dist(float x, float z) => (need.To - new P2(x, z)).Length;
        /// <summary>How high this is over the landing.</summary>
        public float High(float y) => y - need.ToY;
        /// <summary>Flying off the height that is left, over the landing.</summary>
        public bool Circling => circling;

        /// <summary>The way to steer (a yaw) and the bar (-1 brakes, 0 trim, 1 fast), from where the wing is and the way it flies.</summary>
        public (float Yaw, float Bar) Steer(float x, float y, float z, float yaw)
        {
            var me = new P2(x, z);
            var to = need.To - me;
            float d = to.Length, high = y - need.ToY;
            if (d < 130f && Clear(x, y, z))
            {
                fast = false;
                // (on the brakes one comes down a metre for every 3.4: more than that is circled off)
                bool much = high > d / 3.4f + (circling ? 0f : 3f);
                if (!much) { circling = false; return (YawOf(to), high > d / 6.5f ? -1f : 0f); }
                if (!circling)
                {
                    circling = true;
                    var f = new P2(-MathF.Sin(yaw), -MathF.Cos(yaw));
                    sense = to.X * f.Z - to.Z * f.X > 0f ? 1f : -1f;   // (round the way one comes in already)
                }
                wide = high > (wide ? 28f : 36f);
                float r = wide ? 24f : 7f;
                var dir = d > 0.5f ? new P2(to.X / d, to.Z / d) : new P2(1f, 0f);
                var side = new P2(-dir.Z * sense, dir.X * sense);
                float inward = Math.Clamp((d - r) / r, -1f, 2.5f);
                return (YawOf(side + dir * inward), wide ? 1f : -1f);
            }
            circling = false;
            int c = route.At(me);
            if (float.IsInfinity(need.Height[c])) { fast = false; return (YawOf(to), 0f); }
            float spare = y - need.Height[c];
            fast = !thrifty && spare > (fast ? 18f : 40f);
            int n = c;
            for (int k = 0; k < 3; k++) n = need.Next[n];
            return (YawOf(route.Mid(n) - me), fast ? 1f : 0f);
        }

        /// <summary>Nothing in the way of coming in straight from here.</summary>
        bool Clear(float x, float y, float z)
        {
            for (int k = 1; k < 10; k++)
            {
                float t = k / 10f, px = x + (need.To.X - x) * t, pz = z + (need.To.Z - z) * t, py = y + (need.ToY + 1f - y) * t;
                if (hf.Height(px, pz) > py - 1f - 3f * MathF.Min(1f, (1f - t) * 4f)) return false;
            }
            return true;
        }

        static float YawOf(P2 d) => MathF.Atan2(-d.X, -d.Z);
    }
}
