// The moon and the night of the water lilies (Scripts/Moonlight/Model): the phases, the elves' dance, and where the lilies
// grow on every seed (--lilies).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Hearthwick.Moonlight.Model;
using Hearthwick.World;

static partial class Program
{
    static void MoonChecks()
    {
        // one moon from dusk till dawn, a phase a night, full once a round
        bool whole = true, turns = true;
        for (int d = 1; d < 40; d++)
        {
            whole &= Moon.Phase(d, 19f) == Moon.Phase(d, 23.9f) && Moon.Phase(d, 23.9f) == Moon.Phase(d + 1, 0.1f) && Moon.Phase(d + 1, 0.1f) == Moon.Phase(d + 1, 7f);
            turns &= Moon.Phase(d + 1, 20f) == (Moon.Phase(d, 20f) + 1) % Moon.Nights;
        }
        Check(whole && turns, "the moon is the same from dusk till dawn, and a phase on the next night");
        Check(Moon.Lit(0) < 0.001f && MathF.Abs(Moon.Lit(2) - 0.5f) < 0.001f && Moon.Lit(4) > 0.999f, "the disc is dark, half and full");
        Check(Moon.Full(3, 22f) && Moon.Full(4, 1f) && !Moon.Full(4, 22f) && Moon.TillFull(1, 20f) == 2 && Moon.TillFull(4, 20f) == 7, "a new world's first full moon is on its third night");

        // its night is clear, whatever the seed drew for it
        string cloudy = "";
        for (int seed = 1; seed <= 200; seed++)
            for (int d = 3; d < 60; d += Moon.Nights)
                for (float h = 22f; h <= 27f; h += 0.5f)
                {
                    var w = Hearthwick.Skies.Model.Weather.At(seed, h < 24f ? d : d + 1, h % 24f);
                    if (w.Cover > 0.5f || w.Rain > 0f || w.Fog > 0.05f) cloudy = $"seed {seed}, day {d}, {h % 24f:0.0} h: {w}";
                }
        Check(cloudy == "", $"the sky is clear on the night of a full moon {cloudy}");

        // the lilies: shut, open at midnight, shut again before dawn
        Check(LilyNight.Hours(3, 23.9f) < 0f && LilyNight.Hours(4, 0.5f) == 0.5f && LilyNight.Hours(5, 0.5f) < 0f, "the lilies' night is after midnight under a full moon");
        Check(LilyNight.Open(-1f, 0f) == 0f && LilyNight.Open(0.001f, 0f) < 0.05f && LilyNight.Open(LilyNight.Dance, 1f) > 0.999f && LilyNight.Open(LilyNight.Bow, 0f) > 0.999f && LilyNight.Open(LilyNight.End, 1f) < 0.01f, "they open after midnight, stay open for the dance and shut");
        Check(LilyNight.End < 5f, $"it is over before dawn ({LilyNight.End:0.0} h)");

        // the dance: nobody jumps from one place, turn or pose to another, nobody shares a lily, all end up in their own
        int ring = LilyGrove.Ring;
        float worst = 0f, worstLimb = 0f, worstTurn = 0f; string where = "", whereLimb = "", whereTurn = "";
        bool alone = true;
        const float step = 1f / 60f / 60f;     // a frame at sixty a second (an hour is a minute)
        for (int who = 0; who <= ring; who++)
        {
            Vector3 was = default; ElfMoment m0 = default; bool first = true;
            for (float h = LilyNight.Rise - 0.02f; h < LilyNight.Gone + 0.05f; h += step)
            {
                var m = LilyNight.At(h, who, ring);
                Vector3 On(int i) => i >= ring ? Vector3.Zero : new Vector3(MathF.Cos(MathF.Tau * i / ring), 0f, MathF.Sin(MathF.Tau * i / ring)) * LilyGrove.RingR;
                var at = Vector3.Lerp(On(m.From), On(m.To), m.Fly) + new Vector3(0f, m.High + m.Out, 0f);
                if (!first)
                {
                    float d = (at - was).Length();
                    if (d > worst) { worst = d; where = $"elf {who} at {h:0.000}"; }
                    float turn = MathF.Abs(MathF.IEEERemainder(m.Turn - m0.Turn, MathF.Tau));
                    if (turn > worstTurn) { worstTurn = turn; whereTurn = $"elf {who} at {h:0.000}"; }
                    foreach (float l in new[] { (m.Pose.ArmL - m0.Pose.ArmL).Length(), (m.Pose.ArmR - m0.Pose.ArmR).Length(), (m.Pose.LegL - m0.Pose.LegL).Length(), (m.Pose.LegR - m0.Pose.LegR).Length(), MathF.Abs(m.Pose.KneeL - m0.Pose.KneeL), MathF.Abs(m.Pose.ElbowR - m0.Pose.ElbowR), (m.Pose.Body - m0.Pose.Body).Length() })
                        if (l > worstLimb) { worstLimb = l; whereLimb = $"elf {who} at {h:0.000}"; }
                }
                was = at; m0 = m; first = false;
            }
        }
        for (float h = LilyNight.Rise; h < LilyNight.Gone; h += 0.01f)
            alone &= Enumerable.Range(0, ring + 1).Select(w => LilyNight.At(h, w, ring).From).Distinct().Count() == ring + 1;
        Check(worst < 0.09f, $"no elf leaps from one place to another ({worst * 100f:0.0} cm in a frame, {where})");
        Check(worstTurn < 0.25f, $"nor turns at once ({worstTurn:0.00} rad in a frame, {whereTurn})");
        Check(worstLimb < 0.3f, $"nor snaps from one pose to the next ({worstLimb:0.00} rad in a frame, {whereLimb})");
        Check(alone, "every elf has a lily of its own");
    }

    static List<string> LilyProblems(Heightfield hf, out string report)
    {
        var g = LilyGrove.Get(hf);
        report = g == null ? "no grove" : $"at ({g.At.X:0},{g.At.Z:0}), the bank at ({g.Bank.X:0},{g.Bank.Z:0}), {(WorldLayout.RoadEdgeDist(g.Bank) < 48f ? $"a road {WorldLayout.RoadEdgeDist(g.Bank):0} m off" : "no road near")}, {g.Leaves.Count} leaves, {g.Lilies.Min(l => Hearthwick.Boats.Model.Moorings.Depth(hf, l.At.X, l.At.Z)):0.0} to {g.Lilies.Max(l => Hearthwick.Boats.Model.Moorings.Depth(hf, l.At.X, l.At.Z)):0.0} m deep";
        return g == null ? new List<string> { "the lake has no room for the lilies" } : g.Problems(hf);
    }
}
