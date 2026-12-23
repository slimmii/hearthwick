// The valley's weather, engine-free: what the sky does at a moment of the world's clock. It is worked out from the seed
// and the hour alone, as the northern lights are, so every game in a world has the same weather and nothing of it is
// sent or saved. (The snowy north has weather of its own: World/Snowfall.cs. Skies/WeatherFeature.cs brings the two
// together for where the camera is, and shows it.)
//
// The days fall into spells of about five hours, each of a kind drawn from the seed, one running into the next. Rain only
// falls out of a closed sky: the clouds gather first and break up after. Some mornings mist lies over the land till the
// sun has burnt it off. A new world begins on a fair day, and the night of a full moon is always clear (what comes out for
// one, the lilies of Mirror Lake, is only there every eighth night: Moonlight/Model/Moon.cs).
using System;
using System.Collections.Generic;
using Hearthwick.Moonlight.Model;

namespace Hearthwick.Skies.Model
{
    public enum SkyKind { Sunny, Fair, Cloudy, Overcast, Fog, Drizzle, Rain, Thunder }

    /// <summary>The weather at one moment, each 0..1: how much of the sky the clouds cover, how far they have closed into one
    /// grey deck, how hard it rains, how thick the fog is, how much thunder there is in it, the wind (1 an ordinary day's),
    /// how wet the ground is, and a rainbow.</summary>
    public readonly record struct Weather(float Cover, float Deck, float Rain, float Fog, float Thunder, float Wind, float Wet = 0f, float Rainbow = 0f)
    {
        /// <summary>A spell's length and how far its ends may shift (hours), and how long one takes to run into the next.</summary>
        const float Spell = 5f, Shift = 1.2f, Turn = 0.8f;
        /// <summary>The first spell that is drawn: till the first evening it is fair.</summary>
        const float FairUntil = 24f + 19.5f;
        /// <summary>Hours the ground takes to dry.</summary>
        const float Drying = 3.2f;

        /// <summary>The sky with the weather turned off: a few clouds, more on one day than on another.</summary>
        public static Weather Still(int day, float hour)
        {
            float t = day + hour / 24f;
            return new(0.38f + 0.1f * MathF.Sin(t * 2.3f) + 0.05f * MathF.Sin(t * 0.9f + 1f), 0f, 0f, 0f, 0f, 1f);
        }

        /// <summary>What each kind is like at its height.</summary>
        public static Weather Of(SkyKind k) => k switch
        {
            SkyKind.Sunny => new(0.15f, 0f, 0f, 0f, 0f, 0.7f),
            SkyKind.Fair => new(0.38f, 0f, 0f, 0f, 0f, 1f),
            SkyKind.Cloudy => new(0.62f, 0.12f, 0f, 0f, 0f, 1.3f),
            SkyKind.Overcast => new(0.9f, 0.6f, 0f, 0.05f, 0f, 1.1f),
            SkyKind.Fog => new(0.6f, 0.5f, 0f, 0.8f, 0f, 0.35f),
            SkyKind.Drizzle => new(0.93f, 0.7f, 0.32f, 0.14f, 0f, 1f),
            SkyKind.Rain => new(0.98f, 0.8f, 0.8f, 0.2f, 0f, 1.6f),
            _ => new(1f, 0.7f, 1f, 0.2f, 1f, 2.3f),
        };

        /// <summary>What one would call it.</summary>
        public SkyKind Kind => Thunder > 0.45f ? SkyKind.Thunder : Rain > 0.55f ? SkyKind.Rain : Rain > 0.05f ? SkyKind.Drizzle : Fog > 0.32f ? SkyKind.Fog
            : Cover > 0.8f ? SkyKind.Overcast : Cover > 0.52f ? SkyKind.Cloudy : Cover > 0.26f ? SkyKind.Fair : SkyKind.Sunny;

        static uint Hash(int seed, int k, int what)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9e3779b1u ^ (uint)k * 0x85ebca77u ^ (uint)what * 0xc2b2ae3du;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
                return h;
            }
        }
        static float Dice(int seed, int k, int what) => (Hash(seed, k, what) >> 8) * (1f / 16777216f);
        static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }
        static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>When spell k begins, hours on the world's clock (24 x day + hour).</summary>
        static float Start(int seed, int k) => k * Spell + (Dice(seed, k, 1) * 2f - 1f) * Shift;

        /// <summary>How often each kind comes, of a hundred spells.</summary>
        static readonly (SkyKind Kind, int Of100)[] Odds =
        {
            (SkyKind.Sunny, 24), (SkyKind.Fair, 30), (SkyKind.Cloudy, 14), (SkyKind.Overcast, 6), (SkyKind.Fog, 6), (SkyKind.Drizzle, 7), (SkyKind.Rain, 9), (SkyKind.Thunder, 4),
        };

        static SkyKind Drawn(int seed, int k)
        {
            float d = Dice(seed, k, 2) * 100f;
            foreach (var (kind, n) in Odds) if ((d -= n) < 0f) return kind;
            return SkyKind.Fair;
        }

        static bool IsWet(SkyKind k) => k >= SkyKind.Drizzle;

        /// <summary>From when to when the sky is clear on the night of a full moon (hours on the clock of the day it begins on).</summary>
        const float ClearFrom = 21.5f, ClearTo = 27.5f;

        /// <summary>Whether a spell (or its turn into the next) reaches into the night of a full moon.</summary>
        static bool Moonlit(float from, float to)
        {
            for (int n = (int)MathF.Floor(from / 24f) - 1; n * 24f + ClearFrom < to + Turn; n++)
                if (Moon.PhaseOf(n) == Moon.FullMoon && from - Turn < n * 24f + ClearTo) return true;
            return false;
        }

        /// <summary>The kind of spell k. After two wet spells it clears up, whatever was drawn, and so it does for a full moon.</summary>
        static SkyKind KindOf(int seed, int k)
        {
            if (Start(seed, k) < FairUntil) return SkyKind.Fair;
            if (Moonlit(Start(seed, k), Start(seed, k + 1))) return SkyKind.Sunny;
            var kind = Drawn(seed, k);
            return IsWet(kind) && IsWet(Drawn(seed, k - 1)) && IsWet(Drawn(seed, k - 2)) ? SkyKind.Sunny : kind;
        }

        /// <summary>The sky over the valley without what it left on the ground.</summary>
        static Weather Sky(int seed, float t)
        {
            int k = (int)MathF.Floor(t / Spell);
            while (Start(seed, k) > t) k--;
            while (Start(seed, k + 1) <= t) k++;
            // the nearer end of the spell: in the turn round it both are in the sky
            float from = Start(seed, k), to = Start(seed, k + 1);
            var (a, b, w) = t - from < to - t ? (KindOf(seed, k - 1), KindOf(seed, k), Smooth(from - Turn, from + Turn, t)) : (KindOf(seed, k), KindOf(seed, k + 1), Smooth(to - Turn, to + Turn, t));
            Weather p = Of(a), q = Of(b);
            // (no two fair days alike)
            float cover = Mix(p.Cover, q.Cover, w), own = 0.05f * MathF.Sin(t * 0.61f + seed) + 0.03f * MathF.Sin(t * 1.7f);
            cover = Math.Clamp(cover + own * (1f - Smooth(0.7f, 0.9f, cover)), 0.08f, 1f);
            float closed = Smooth(0.7f, 0.92f, cover);
            float rain = Mix(p.Rain, q.Rain, w) * closed * (0.85f + 0.15f * MathF.Sin(t * 5.3f));
            float fog = Mix(p.Fog, q.Fog, w);
            // morning mist, some days
            int day = (int)MathF.Floor(t / 24f);
            float hour = t - day * 24f, lies = Dice(seed, day, 3);
            if (lies < 0.38f && t > 48f) fog = MathF.Max(fog, (0.3f + 0.9f * lies) * Smooth(4.2f, 5.6f, hour) * (1f - Smooth(7.8f, 9.8f, hour)) * (1f - Smooth(0.55f, 0.95f, cover)));
            return new(cover, Mix(p.Deck, q.Deck, w), rain, fog, Mix(p.Thunder, q.Thunder, w) * closed * Smooth(0.4f, 0.8f, rain), Mix(p.Wind, q.Wind, w));
        }

        /// <summary>The weather over the valley at an hour of a day.</summary>
        public static Weather At(int seed, int day, float hour)
        {
            float t = day * 24f + hour;
            var now = Sky(seed, t);
            float wet = Smooth(0f, 0.25f, now.Rain), before = 0f;
            for (int i = 1; i <= 8; i++)
            {
                float ago = Drying * i / 8f, r = Sky(seed, t - ago).Rain;
                wet = MathF.Max(wet, Smooth(0f, 0.25f, r) * (1f - ago / Drying));
                if (ago is > 0.3f and < 2.9f) before = MathF.Max(before, r);
            }
            // a rainbow: rain just gone by, the clouds breaking up
            float bow = Smooth(0.2f, 0.5f, before) * (1f - Smooth(0.1f, 0.45f, now.Rain)) * (1f - Smooth(0.8f, 0.95f, now.Cover)) * (1f - Smooth(0.2f, 0.5f, now.Fog));
            return now with { Wet = wet, Rainbow = bow };
        }

        /// <summary>The sky over the snowy north: it closes while the snow falls (falling, 0..1: World/Snowfall.cs) and stays open for
        /// the northern lights (0..1).</summary>
        public static Weather Snowy(float falling, float lights) =>
            new(Mix(0.34f, 0.97f, Smooth(0f, 0.45f, falling)) * (1f - 0.7f * lights * (1f - falling)), 0.7f * falling, 0f, 0.16f * falling, 0f, 0.8f + 0.5f * falling);

        /// <summary>The kinds of the spells that begin within a day (0 the first), with the hour each begins at: what a test
        /// or a tool lists.</summary>
        public static IEnumerable<(float Hour, SkyKind Kind)> Spells(int seed, int day)
        {
            for (int k = (int)(day * 24f / Spell) - 1; Start(seed, k) < day * 24f + 24f; k++)
                if (Start(seed, k) >= day * 24f) yield return (Start(seed, k) - day * 24f, KindOf(seed, k));
        }

        /// <summary>Halfway to another weather (t 0..1).</summary>
        public Weather Toward(Weather o, float t) => new(Mix(Cover, o.Cover, t), Mix(Deck, o.Deck, t), Mix(Rain, o.Rain, t), Mix(Fog, o.Fog, t),
            Mix(Thunder, o.Thunder, t), Mix(Wind, o.Wind, t), Mix(Wet, o.Wet, t), Mix(Rainbow, o.Rainbow, t));

        /// <summary>The lightning of a thunderstorm: about one flash in every Between hours of the clock. The n-th: the hour it comes
        /// (24 x day + hour), the way it lies (radians) and how far off it is (0..1).</summary>
        public const float Between = 0.22f;
        public static (float At, float Yaw, float Far) Flash(int seed, int n) => ((n + 0.1f + 0.8f * Dice(seed, n, 4)) * Between, Dice(seed, n, 5) * MathF.Tau, Dice(seed, n, 6));
    }
}
