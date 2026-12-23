// The night of the water lilies (engine-free): what goes on over Mirror Lake at a moment of the shared clock, so every game sees
// the same and nothing is sent or saved. All year the lilies are shut. On the night of a full moon they open at midnight, one
// after another; out of each great one comes an elf, they dance, bow, and go back in, and the lilies shut again.
//
// The dance goes in rounds of four figures, each four bars of the waltz (MoonWaltz.cs) long: they sway, they twirl, they hop from
// foot to foot, and they fly once round the one in the middle, each to the next lily on. Pose gives where an elf is and how it
// stands, from nothing but who it is and how far the night has got: the feature (LilyElvesFeature.cs) only draws it.
using System;
using System.Numerics;

namespace Hearthwick.Moonlight.Model
{
    /// <summary>How an elf holds itself, as the rig takes it (CharacterRig.Dance; angles in radians, X swings forward).</summary>
    public struct DancePose
    {
        public Vector3 ArmL, ArmR, LegL, LegR, Body, Head;
        public float ElbowL, ElbowR, KneeL, KneeR, AnkleL, AnkleR;
        /// <summary>The hips' height over standing (metres of an unscaled figure): with Planted the feet decide instead.</summary>
        public float Lift;
        public bool Planted, Happy;

        public static DancePose Mix(in DancePose a, in DancePose b, float t)
        {
            float L(float x, float y) => x + (y - x) * t;
            return new DancePose
            {
                ArmL = Vector3.Lerp(a.ArmL, b.ArmL, t), ArmR = Vector3.Lerp(a.ArmR, b.ArmR, t), LegL = Vector3.Lerp(a.LegL, b.LegL, t), LegR = Vector3.Lerp(a.LegR, b.LegR, t),
                Body = Vector3.Lerp(a.Body, b.Body, t), Head = Vector3.Lerp(a.Head, b.Head, t), ElbowL = L(a.ElbowL, b.ElbowL), ElbowR = L(a.ElbowR, b.ElbowR),
                KneeL = L(a.KneeL, b.KneeL), KneeR = L(a.KneeR, b.KneeR), AnkleL = L(a.AnkleL, b.AnkleL), AnkleR = L(a.AnkleR, b.AnkleR), Lift = L(a.Lift, b.Lift),
                Planted = t < 0.5f ? a.Planted : b.Planted, Happy = t < 0.5f ? a.Happy : b.Happy,
            };
        }
    }

    /// <summary>An elf at a moment: which lily it stands in (and the one it flies on to, Fly 0..1 of the way there), how far it has
    /// come out (0 not at all .. 1), how far it has turned from facing the bank, how high over the lily it is and how hard its wings go.</summary>
    public struct ElfMoment
    {
        public int From, To;
        public float Fly, Out, Turn, High, Flutter;
        public DancePose Pose;
    }

    public static class LilyNight
    {
        /// <summary>The hours after midnight: each lily takes Opening to open, the last begins Spread after the first; the elves
        /// come out, dance from Dance to Bow, are gone by Gone, and the lilies shut from Shut.</summary>
        public const float Opening = 0.17f, Spread = 0.16f, Rise = 0.27f, RiseSpread = 0.1f, Dance = 0.53f, Bow = Dance + Rounds * RoundSeconds / 60f, Gone = Bow + 0.13f, Shut = Bow + 0.16f, End = Shut + Opening + Spread;
        /// <summary>The waltz: seconds a beat, a bar, a figure of the dance, and a round of the four; and how many rounds they dance.</summary>
        public const float Beat = 0.56f, Bar = 3f * Beat, Figure = 4f * Bar, RoundSeconds = 4f * Figure;
        public const int Rounds = 5;

        /// <summary>How far the night is, in hours after midnight, on a night they open; negative on any other, and before midnight.</summary>
        public static float Hours(int day, float hour) => hour < 12f && Moon.Full(day, hour) ? hour : -1f;
        /// <summary>Is there anything to see, or will there be within the hour?</summary>
        public static bool Tonight(int day, float hour) => Moon.Full(day, hour) && (hour > 22.5f || hour < End);

        /// <summary>How far a lily is open, 0 shut .. 1; delay 0..1: how late it is among the others.</summary>
        public static float Open(float hours, float delay)
        {
            if (hours <= 0f || hours >= End) return 0f;
            float at = delay * Spread;
            return Smooth((hours - at) / Opening) * (1f - Smooth((hours - Shut - at) / Opening));
        }
        /// <summary>Seconds of the dance at an hour (the clock's: an hour is a minute long, whatever the clock's own speed is).</summary>
        public static float Seconds(float hours) => (hours - Dance) * 60f;
        public static bool Dancing(float hours) => hours >= Dance && hours < Bow;
        /// <summary>How loud the waltz is, 0..1: it starts a little before the dance and dies away as they bow.</summary>
        public static float Music(float hours) => hours < Dance ? 0f : 1f - Smooth((hours - Bow) / 0.06f);

        static float Smooth(float x) { x = Math.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }
        static float Sin(float x) => MathF.Sin(x);
        static float Cos(float x) => MathF.Cos(x);

        /// <summary>The elf `who` of `ring` round the middle (who = ring: the one in the middle, who never leaves it).</summary>
        public static ElfMoment At(float hours, int who, int ring)
        {
            var m = new ElfMoment { From = who, To = who, Pose = Stand(who, hours * 60f), Flutter = 0.25f };
            if (hours <= 0f) return m;
            bool lead = who >= ring;
            float own = lead ? 0f : (who + 1f) / ring;
            // out of the lily: up, and a stretch, looking round
            float rise = (hours - Rise - own * RiseSpread) / 0.07f;
            m.Out = Smooth(rise);
            if (hours < Dance)
            {
                float stretch = Smooth((rise - 0.7f) / 0.6f) * (1f - Smooth((rise - 1.5f) / 0.6f));
                m.Pose = DancePose.Mix(m.Pose, Reach(0.15f), stretch);
                m.Flutter = 0.25f + 0.75f * Math.Clamp(1.4f - MathF.Abs(rise - 0.8f), 0f, 1f);
                return m;
            }
            float t = Seconds(Math.Min(hours, Bow));
            int round = Math.Min((int)(t / RoundSeconds), Rounds - 1);
            float into = t - round * RoundSeconds;
            int figure = Math.Min((int)(into / Figure), 3);
            float f = into - figure * Figure;
            // (each lap of flying has brought them one lily on)
            if (!lead) m.From = m.To = (who + round) % ring;
            var pose = Step(figure, f, hours * 60f, who, lead, ref m);
            // (one figure passes into the next)
            float blend = Smooth(f / 0.5f);
            if (blend < 1f)
            {
                var was = default(ElfMoment);
                pose = DancePose.Mix(t < Figure ? Stand(who, hours * 60f) : Step((figure + 3) % 4, Figure, hours * 60f, who, lead, ref was), pose, blend);
            }
            if (!lead && figure == 3) m.To = (m.From + 1) % ring;
            m.Pose = pose;
            if (hours >= Bow)
            {
                // a bow to the moon, and back in
                float b = (hours - Bow) * 60f;
                if (!lead) m.From = m.To = (who + Rounds) % ring;
                m.Fly = 0f; m.High = 0f; m.Turn = 0f; m.Flutter = 0.2f;
                m.Pose = DancePose.Mix(Stand(who, hours * 60f), Bowed(), Smooth(b / 1.1f) * (1f - Smooth((b - 2.6f) / 1f)));
                m.Out = 1f - Smooth((hours - Bow - 0.07f - own * 0.02f) / 0.04f);
            }
            return m;
        }

        // ---- the figures

        static DancePose Step(int figure, float f, float now, int who, bool lead, ref ElfMoment m)
        {
            float bar = f / Bar, w = MathF.Tau * bar / 2f, beat = MathF.Tau * f / Beat;
            m.Flutter = 0.3f;
            switch (figure)
            {
                case 0:
                {
                    // swaying from foot to foot, a bar to each side, the arms sweeping along overhead
                    float s = Sin(w), dip = MathF.Abs(Cos(w));
                    m.Turn = 0.3f * s;
                    return new DancePose
                    {
                        ArmL = new(0.35f, 0f, -1.35f - 0.75f * s), ArmR = new(0.35f, 0f, 1.35f - 0.75f * s), ElbowL = 0.45f, ElbowR = 0.45f,
                        LegL = new(0.12f * dip, 0f, -0.1f - 0.16f * s), LegR = new(0.12f * dip, 0f, 0.1f - 0.16f * s), KneeL = -0.32f * dip - 0.25f * MathF.Max(0f, s), KneeR = -0.32f * dip - 0.25f * MathF.Max(0f, -s),
                        AnkleL = 0.15f * dip, AnkleR = 0.15f * dip, Body = new(0.04f, 0f, 0.17f * s), Head = new(0.08f, 0f, 0.16f * s), Planted = true, Happy = true,
                    };
                }
                case 1:
                {
                    // twirling on tiptoe, arms in a ring overhead: twice one way, twice back
                    float half = 2f * Bar, u = f < half ? f / half : (f - half) / half, way = (f < half ? 1f : -1f) * (who % 2 == 0 ? 1f : -1f);
                    m.Turn = way * 2f * MathF.Tau * Smooth(u);
                    float fast = Sin(MathF.PI * u);
                    m.Flutter = 0.3f + 0.3f * fast;
                    return new DancePose
                    {
                        ArmL = new(0.25f, 0f, -2.2f - 0.3f * fast), ArmR = new(0.25f, 0f, 2.2f + 0.3f * fast), ElbowL = 0.75f, ElbowR = 0.75f,
                        LegL = new(0.05f, 0f, -0.03f), LegR = new(0.75f * fast, 0f, 0.5f * fast), KneeR = -1.5f * fast, AnkleL = -0.55f * fast, AnkleR = -0.6f * fast,
                        Body = new(0.03f, 0f, 0.05f * Sin(beat / 3f)), Head = new(0.16f, 0f, 0f), Planted = true, Happy = true,
                    };
                }
                case 2:
                {
                    // hopping on the beat, a leg kicked out to the side in turn, hands on the hips and thrown up at every bar's end
                    float hop = MathF.Abs(Sin(beat / 2f)), side = ((int)(f / Beat) & 1) == 0 ? 1f : -1f, up = Smooth((bar % 1f - 0.6f) / 0.2f) * (1f - Smooth((bar % 1f - 0.9f) / 0.1f));
                    float kl = MathF.Max(0f, side) * hop, kr = MathF.Max(0f, -side) * hop;
                    m.High = 0.1f * hop;
                    m.Turn = 0.35f * Sin(w);
                    return new DancePose
                    {
                        ArmL = new(-0.1f + 0.5f * up, 0f, -0.85f - 1.5f * up), ArmR = new(-0.1f + 0.5f * up, 0f, 0.85f + 1.5f * up), ElbowL = 1.45f - 1.1f * up, ElbowR = 1.45f - 1.1f * up,
                        LegL = new(0.3f * kl, 0f, -0.75f * kl - 0.05f), LegR = new(0.3f * kr, 0f, 0.75f * kr + 0.05f), KneeL = -0.35f * (1f - hop) - 0.15f * kr, KneeR = -0.35f * (1f - hop) - 0.15f * kl,
                        AnkleL = -0.3f * hop, AnkleR = -0.3f * hop, Body = new(0f, 0f, -0.1f * side * hop), Head = new(0.05f, 0f, 0.1f * side * hop), Planted = true, Happy = true,
                    };
                }
                default:
                {
                    // up on their wings and round to the next lily; the one in the middle goes up on the spot, turning
                    float u = f / Figure, go = Smooth((u - 0.08f) / 0.8f), air = Smooth(u / 0.16f) * (1f - Smooth((u - 0.84f) / 0.16f)), bob = Sin(MathF.Tau * f / Bar + who);
                    m.Fly = lead ? 0f : go;
                    m.High = air * ((lead ? 1.15f : 0.8f) + 0.12f * bob);
                    m.Turn = lead ? 2f * MathF.Tau * go : 0f;
                    m.Flutter = 0.35f + 0.65f * air;
                    return DancePose.Mix(Stand(who, now), new DancePose
                    {
                        ArmL = new(lead ? 0.3f : 0.9f, 0f, -1.75f - 0.15f * bob), ArmR = new(lead ? 0.3f : 0.9f, 0f, 1.75f + 0.15f * bob), ElbowL = 0.25f, ElbowR = 0.25f,
                        LegL = new(-0.35f, 0f, -0.05f), LegR = new(0.35f, 0f, 0.05f), KneeL = -0.35f, KneeR = -1.1f, AnkleL = -0.7f, AnkleR = -0.7f,
                        Body = new(lead ? 0.05f : -0.38f, 0f, 0.05f * bob), Head = new(lead ? 0.2f : 0.35f, 0f, 0f), Lift = 0f, Planted = false, Happy = true,
                    }, air);
                }
            }
        }

        static DancePose Stand(int who, float t)
        {
            float b = Sin(t * 1.7f + who * 1.3f);
            return new DancePose
            {
                ArmL = new(0.1f, 0f, -0.3f - 0.05f * b), ArmR = new(0.1f, 0f, 0.3f + 0.05f * b), ElbowL = 0.4f, ElbowR = 0.4f, LegL = new(0f, 0f, -0.03f), LegR = new(0f, 0f, 0.03f),
                Body = new(0f, 0f, 0.03f * b), Head = new(0.08f, 0.25f * Sin(t * 0.9f + who * 2.1f), 0f), Planted = true,
            };
        }
        static DancePose Reach(float out_) => new()
        {
            ArmL = new(0.1f, 0f, -2.6f - out_), ArmR = new(0.1f, 0f, 2.6f + out_), ElbowL = 0.15f, ElbowR = 0.15f, AnkleL = -0.4f, AnkleR = -0.4f, Body = new(0.1f, 0f, 0f), Head = new(0.3f, 0f, 0f), Planted = true, Happy = true,
        };
        static DancePose Bowed() => new()
        {
            ArmL = new(-0.5f, 0f, -0.95f), ArmR = new(1.1f, 0f, -0.35f), ElbowL = 0.15f, ElbowR = 1.3f, LegL = new(1.0f, 0f, -0.04f), LegR = new(0.55f, 0f, 0.05f), KneeL = -0.55f, KneeR = -0.95f, AnkleL = 0.25f, AnkleR = 0.2f,
            Body = new(-0.75f, 0f, 0f), Head = new(0.1f, 0f, 0f), Planted = true, Happy = true,
        };
    }
}
