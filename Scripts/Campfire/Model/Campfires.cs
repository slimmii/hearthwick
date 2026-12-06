// The campfires players light (engine-free). A fire is where it stands, which way the one who lit it faced, whose it is
// and when it was lit, on the shared clock (game minutes since day 0, Clock.Minutes). Everything else follows from the
// clock: it burns for Burn minutes (low for the last hour), glows as embers for a while after, then lies there as a
// ring of cold ash until it is gone. So every game shows the same fire without anything but this record being sent, and
// resting by one (T) moves the clock on and stokes it by as much (Stoke).
//
// The list goes over the net as one line of text (Pack / Unpack) and into the save as json (the feature does that).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hearthwick.Campfire.Model
{
    public enum FireState { Burning, Embers, Ash, Gone }

    public sealed class Fire
    {
        public int Id;
        public float X, Z, Yaw;
        public string Owner = "";
        /// <summary>When it was lit (or last stoked), in game minutes (Campfires.Minutes).</summary>
        public double LitAt;

        /// <summary>How long it has burnt (a clock set back to before it was lit: just lit).</summary>
        public double Age(double now) => Math.Max(0.0, now - LitAt);
        public FireState State(double now) => Campfires.StateAt(Age(now));
        /// <summary>How big the flames are (0 none .. 1 a good blaze): they come up as it catches and die down at the end.</summary>
        public float Flame(double now) => Campfires.FlameAt(Age(now));
        /// <summary>How brightly it glows (flames or embers), 0..1: the light and the sparks go by it.</summary>
        public float Glow(double now) => Campfires.GlowAt(Age(now));
        public bool Lit(double now) => State(now) is FireState.Burning or FireState.Embers;
    }

    public static class Campfires
    {
        /// <summary>Game minutes it burns, glows as embers after, and lies there as ash after that.</summary>
        public const double Burn = 6 * 60, Embers = 90, Ash = 12 * 60;
        /// <summary>Fires one player may have at once (lighting one more puts out their oldest), and in the world.</summary>
        public const int PerPlayer = 3, MaxFires = 32;
        /// <summary>How far from the fire the logs to sit on lie, and the pets sit.</summary>
        public const float LogDist = 1.3f, PetDist = 1.05f;
        /// <summary>The stones' ring (where nobody steps), and how near another fire may be lit.</summary>
        public const float RingRadius = 0.6f, Spacing = 3.4f;

        public static double Minutes(int day, float hour) => day * 1440.0 + hour * 60.0;

        public static FireState StateAt(double age) =>
            age < Burn ? FireState.Burning : age < Burn + Embers ? FireState.Embers : age < Burn + Embers + Ash ? FireState.Ash : FireState.Gone;

        public static float FlameAt(double age)
        {
            if (age < 0 || age >= Burn) return 0f;
            float catching = (float)Math.Min(1.0, 0.35 + age / 4.0);      // (game minutes: it catches in a few seconds)
            float dying = (float)Math.Min(1.0, (Burn - age) / 60.0);
            return catching * (0.25f + 0.75f * dying);
        }

        public static float GlowAt(double age)
        {
            if (age < 0) return 0f;
            if (age < Burn) return 0.3f + 0.7f * FlameAt(age);
            if (age < Burn + Embers) return 0.3f * (float)(1.0 - (age - Burn) / Embers);
            return 0f;
        }

        /// <summary>The places round a fire, as angles (radians, x = cos, z = sin) from its centre. The one who lit it stood on
        /// one side (SideAngle); the two logs lie to their left and right, so that side and the one across stay open, and
        /// that is where the pets sit first, then between those and the logs.</summary>
        public static float LogAngle(Fire f, int i) => SideAngle(f) + (i == 0 ? 0.5f : -0.5f) * MathF.PI;
        public static float PetAngle(Fire f, int slot)
        {
            float[] offs = { 1f, 0f, 0.75f, -0.75f, 0.25f, -0.25f, 0.88f, -0.88f, 0.12f, -0.12f };
            return SideAngle(f) + offs[slot % offs.Length] * MathF.PI + (slot >= offs.Length ? 0.08f : 0f);
        }
        /// <summary>The angle round the fire of the side the one who lit it stood (they faced the fire along its yaw).</summary>
        public static float SideAngle(Fire f) => MathF.Atan2(MathF.Cos(f.Yaw), MathF.Sin(f.Yaw));

        // ---- the list as one line: id x z yaw litAt owner; ...

        public static string Pack(IEnumerable<Fire> fires)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            foreach (var f in fires)
            {
                if (sb.Length > 0) sb.Append(';');
                sb.Append(f.Id.ToString(ci)).Append(' ').Append(f.X.ToString("0.###", ci)).Append(' ').Append(f.Z.ToString("0.###", ci)).Append(' ')
                  .Append(f.Yaw.ToString("0.###", ci)).Append(' ').Append(f.LitAt.ToString("0.###", ci)).Append(' ').Append(Uri.EscapeDataString(f.Owner ?? ""));
            }
            return sb.ToString();
        }

        public static List<Fire> Unpack(string s)
        {
            var list = new List<Fire>();
            if (string.IsNullOrEmpty(s)) return list;
            var ci = CultureInfo.InvariantCulture;
            foreach (var part in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var t = part.Split(' ');
                if (t.Length < 6) continue;
                if (!int.TryParse(t[0], NumberStyles.Integer, ci, out int id) || !float.TryParse(t[1], NumberStyles.Float, ci, out float x)
                    || !float.TryParse(t[2], NumberStyles.Float, ci, out float z) || !float.TryParse(t[3], NumberStyles.Float, ci, out float yaw)
                    || !double.TryParse(t[4], NumberStyles.Float, ci, out double lit)) continue;
                list.Add(new Fire { Id = id, X = x, Z = z, Yaw = yaw, LitAt = lit, Owner = Uri.UnescapeDataString(t[5]) });
            }
            return list;
        }
    }
}
