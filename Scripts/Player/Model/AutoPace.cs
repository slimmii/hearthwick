// How whoever goes by themselves along a road (RoadRoute.cs) steers and how fast they take a bend (engine-free; Player/AutoRunFeature.cs,
// and Tests/ModelTest rides the roads with it).
using System;

namespace Hearthwick.Player.Model
{
    public static class AutoPace
    {
        /// <summary>How far ahead on the road they head for (m).</summary>
        public static float Look(bool horse, float speed) => horse ? Math.Clamp(speed * 0.42f, 2.5f, 6f) : Math.Clamp(speed * 0.3f, 1.5f, 2.5f);

        /// <summary>A horse's reins (rad/s) for a point `diff` off its nose, going at that share of a gallop: it turns no faster than under a rider.</summary>
        public static float Rein(float diff, float share)
        {
            float most = 2.4f - Math.Clamp(share, 0f, 1f);
            return Math.Clamp(diff * 4f, -most, most);
        }

        /// <summary>How fast a horse goes that may go at `top`: slower into a bend, and round to where the way is.</summary>
        public static float Horse(RoadRoute way, float top, float diff)
        {
            float v = Math.Min(top, way.Pace(1.1f, 5f, 2.6f));
            float off = MathF.Abs(diff);
            return off > 1.2f ? Math.Min(v, 1.6f) : off > 0.6f ? Math.Min(v, 3.2f) : v;
        }
    }
}
