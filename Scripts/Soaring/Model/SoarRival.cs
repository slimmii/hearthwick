// How Falka flies (engine-free): the whole flight is worked out before the leap, with the same wing and through the same air as the player's, and
// then only played. A pilot heads for a column in every band, where it will be by then, or for none of them; of many such flights the farthest
// says what the day's air is good for, and hers is the one that comes nearest to her share of that (SoarKind.Share). So she flies as well as the
// flight's name says on every seed and every day, and can always be beaten.
using System;
using System.Collections.Generic;
using Hearthwick.Paragliding.Model;
using Hearthwick.World;

namespace Hearthwick.Soaring.Model
{
    public sealed class SoarFlight
    {
        /// <summary>A moment of it, every Every seconds.</summary>
        public readonly record struct Moment(float X, float Y, float Z, float Yaw, float Speed, float Vy);
        public const float Every = 0.1f;
        public readonly List<Moment> Way = new();
        public float Metres, Farthest;
        public int Caught;
        /// <summary>It ended in water.</summary>
        public bool Wet;
        /// <summary>It ended where nobody should: in the storm, on a house.</summary>
        public bool Bad;
        public float Time => (Way.Count - 1) * Every;

        /// <summary>Where she is, so many seconds after her leap.</summary>
        public Moment At(float t)
        {
            float f = Math.Clamp(t / Every, 0f, Way.Count - 1);
            int i = Math.Min((int)f, Way.Count - 1), j = Math.Min(i + 1, Way.Count - 1);
            Moment a = Way[i], b = Way[j];
            float u = f - i, turn = MathF.IEEERemainder(b.Yaw - a.Yaw, MathF.Tau);
            return new Moment(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u, a.Z + (b.Z - a.Z) * u, a.Yaw + turn * u, a.Speed + (b.Speed - a.Speed) * u, a.Vy + (b.Vy - a.Vy) * u);
        }
    }

    public static class SoarRival
    {
        /// <summary>One leaves the lip at this speed, a little upward.</summary>
        public const float Leap = 8f, Hop = 3.5f;
        /// <summary>She leaps so many seconds before the player does: the air's clock (SoarAir) starts with the player's leap.</summary>
        public const float Lead = 2.05f;

        public static float Ground(Heightfield hf, float x, float z)
        {
            float g = Boats.Model.Moorings.Ground(hf, x, z), w = hf.WaterAt(x, z);
            return float.IsNaN(w) ? g : MathF.Max(g, w);
        }

        public static Glider.Flight Off(SoarSpot s, P2 mark)
        {
            var at = s.ToWorld(new P2(mark.X, -SoarSpot.Deep - 0.3f));
            return new Glider.Flight { X = at.X, Y = s.Floor, Z = at.Z, Yaw = s.Yaw, Speed = Leap, Vy = Hop, Racing = true };
        }

        /// <summary>How far one gets on a course (its yaw) by only turning into it, out of the storm.</summary>
        public static float Straight(SoarSpot s, Heightfield hf, float course)
        {
            var f = Off(s, SoarSpot.Mark);
            const float dt = 0.1f;
            for (float t = 0f; t < 600f; t += dt)
            {
                f.Step(dt, t < 1f ? 0f : Math.Clamp(MathF.IEEERemainder(course - f.Yaw, MathF.Tau) * 1.8f, -1f, 1f), 0f);
                if (WorldLayout.Storm(f.X, f.Z) > 0.03f || !WorldLayout.Inside(f.X, f.Z, WorldLayout.EdgeMargin + 30f) || f.Y <= Ground(hf, f.X, f.Z) || WorldLayout.Hold?.Near(f.X, f.Z, 20f) == true) break;
            }
            return s.Metres(f.X, f.Z);
        }

        /// <summary>A flight from a mark: aim the way it starts out (radians off straight on, + to the left), misses says of a band whether it lets
        /// it go by.</summary>
        public static SoarFlight Fly(SoarSpot s, Heightfield hf, SoarAir air, P2 mark, float aim, Func<int, bool> misses, float lead = 0f)
        {
            var o = new SoarFlight();
            var f = Off(s, mark);
            var lift = new SoarLift();
            var lip = s.Lip;
            const float dt = 0.05f;
            float heading = s.Course + aim;
            Updraft to = null;
            int band = 0;
            o.Way.Add(new(f.X, f.Y, f.Z, f.Yaw, f.Speed, f.Vy));
            for (int i = 1; i < 12000; i++)
            {
                float t = i * dt, clock = t - lead;
                var at = new P2(f.X, f.Z);
                float far = (at - lip).Length;
                // the next band: the column that takes the least turning
                while (to == null && band < air.Bands)
                {
                    if (!misses(band))
                    {
                        float least = float.MaxValue;
                        foreach (var u in air.All)
                        {
                            if (u.Band != band || lift.Spent(u) || (u.At - lip).Length < far) continue;
                            var d = u.Now(clock + (u.At - at).Length / (Glider.Trim * Glider.RaceSpeed)) - at;
                            float off = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-d.X, -d.Z) - heading, MathF.Tau));
                            if (off < least) { least = off; to = u; }
                        }
                        if (least > 1.1f) to = null;
                    }
                    if (to == null)
                    {
                        // (this one goes by: on to the next once past it)
                        if (far < SoarAir.First + band * SoarAir.Step) break;
                        band++;
                    }
                }
                float want = heading;
                if (to != null)
                {
                    var d = to.Now(clock + (to.At - at).Length / (Glider.Trim * Glider.RaceSpeed)) - at;
                    if (lift.Spent(to) || (to.At - lip).Length < far - 4f) { to = null; band++; }
                    else want = heading = MathF.Atan2(-d.X, -d.Z);
                }
                else if (far > 60f) { var d = at - lip; want = heading = MathF.Atan2(-d.X, -d.Z); }
                float turn = t < 1f ? 0f : Math.Clamp(MathF.IEEERemainder(want - f.Yaw, MathF.Tau) * 1.8f, -1f, 1f);
                float up = lift.Step(air, f.X, f.Z, clock, dt, out _);
                f.Step(dt, turn, 0f, up, Math.Min(1f, t / Glider.OpenTime));
                if (i % 2 == 0) o.Way.Add(new(f.X, f.Y, f.Z, f.Yaw, f.Speed, f.Vy));
                float g = Ground(hf, f.X, f.Z);
                bool storm = WorldLayout.Storm(f.X, f.Z) > 0.1f || !WorldLayout.Inside(f.X, f.Z, WorldLayout.EdgeMargin + 20f) || WorldLayout.Hold?.Near(f.X, f.Z, 20f) == true;
                if (f.Y > g + 0.05f && !storm) continue;
                float w = hf.WaterAt(f.X, f.Z);
                o.Wet = !float.IsNaN(w) && w > hf.Height(f.X, f.Z) + 0.3f;
                o.Bad = storm || WorldLayout.NearestLot(new P2(f.X, f.Z), out float ld) != null && ld < 5f || WorldLayout.Palace?.Near(f.X, f.Z, 20f) == true;
                o.Way.Add(new(f.X, MathF.Max(g, f.Y), f.Z, f.Yaw, f.Speed, 0f));
                break;
            }
            o.Caught = lift.Caught;
            o.Metres = s.Metres(f.X, f.Z);
            return o;
        }

        /// <summary>Her flight in this air. Takes a while (a few hundred ms): not on the main thread.</summary>
        public static SoarFlight Make(SoarSpot s, Heightfield hf, SoarAir air, int seed)
        {
            // (fifty flights: some that take every column, some that take hardly any, this way and that)
            var all = new SoarFlight[50];
            System.Threading.Tasks.Parallel.For(0, all.Length, k =>
            {
                var dice = new Random(unchecked(seed * 31 + k * 977));
                float often = k < 10 ? 0f : (k - 10) / 44f, aim = k < 10 ? 0.07f * (k - 4.5f) : 0.5f * ((float)dice.NextDouble() - 0.5f);
                var missed = new bool[Math.Max(1, air.Bands)];
                for (int i = 0; i < missed.Length; i++) missed[i] = dice.NextDouble() < often;
                all[k] = Fly(s, hf, air, SoarSpot.HerMark, aim, b => missed[b], Lead);
            });
            float best = 0f;
            foreach (var f in all) if (!f.Bad) best = MathF.Max(best, f.Metres);
            float want = best * air.Kind.Share, off = float.MaxValue;
            SoarFlight pick = null;
            foreach (var f in all)
            {
                // (never farther than her share, if it can be: what is over it counts double)
                float d = MathF.Abs(f.Metres - want) * (f.Metres > want ? 2f : 1f) + (f.Bad ? 900f : f.Wet ? 90f : 0f);
                if (d < off) { off = d; pick = f; }
            }
            pick.Farthest = best;
            return pick;
        }
    }
}
