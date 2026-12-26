// The gaits (Ambient/Model/Gait.cs, BeastFrame.cs, Horses/Model/HorseFrame.cs, Characters/Model/Stride.cs): a foot that carries stands still on
// the ground and is reached by its leg, none goes under the ground, nothing snaps as the speed changes. `-- --gait` prints what
// a stride is at every speed.
using System;
using System.Collections.Generic;
using Hearthwick.Ambient.Model;
using Hearthwick.Characters.Model;
using Hearthwick.Horses.Model;

static partial class Program
{
    static int GaitMain()
    {
        Console.WriteLine("people:  m/s  steps/s  down  a step   leg short  sole under  hips lo..hi");
        foreach (float v in new[] { 0.3f, 0.6f, 1f, 1.3f, 1.6f, 2f, 2.6f, 3.5f, 4.5f, 5.6f, 7f, 8.2f, 10.7f })
        {
            var q = PersonStride(v);
            Console.WriteLine($"        {v,5:0.0}  {2f * q.S.Cadence,5:0.0}  {q.S.Duty,6:0.00}  {v / q.S.Cadence * 0.5f,5:0.00} m  {q.Short * 1000,5:0} mm  {q.Under * 1000,6:0} mm   {q.Lo * 100:0.0}..{q.Hi * 100:0.0} cm  run {q.S.Run:0.00}");
        }
        Console.Write("skirt poked through (mm):");
        foreach (float v in new[] { 0f, 0.6f, 1.3f, 2f, 2.6f, 3.5f, 4.5f, 5.6f, 7f, 8.2f, 10.7f }) Console.Write($"  {v:0.0} m/s {SkirtPoke(v).Poke * 1000:0}");
        Console.WriteLine();
        Console.WriteLine("horse:   m/s  gait  strides/s  down  a stride  hoof short  slips   under");
        foreach (float v in new[] { 0.5f, 1.2f, 2.2f, 3.5f, 5.2f, 7f, 9.5f, 12f, 14f })
        {
            var g = new Gait(Gait.Of(v, HorseFrame.Leg)); float f = Gait.Strides(g.V, HorseFrame.Leg); var (shrt, slip, under) = HorseStride(v);
            Console.WriteLine($"        {v,5:0.0}  {g.Kind:0.00}  {f,5:0.00}  {g.Duty,8:0.00}  {v / f,5:0.00} m  {shrt * 1000,6:0} mm  {slip * 1000,5:0} mm  {under * 1000,4:0} mm");
        }
        foreach (var (name, plan) in BeastPlan.All)
        {
            Console.WriteLine($"{name + ":",-8} m/s  gait  strides/s  down  a stride  foot short  slips   under");
            foreach (float v in new[] { 0.3f, 0.6f, 1.2f, 2f, 3f, 5f, 8f })
            {
                var f = new BeastFrame(plan); f.Step(v, 0f, 0f); float rate = v * f.Gait.Duty / (f.Gait.Reach * plan.Leg); var (shrt, slip, under) = BeastStride(plan, v);
                Console.WriteLine($"        {v,5:0.0}  {f.Gait.Kind:0.00}  {rate,5:0.00}  {f.Gait.Duty,8:0.00}  {v / rate,5:0.00} m  {shrt * 1000,6:0} mm  {slip * 1000,5:0} mm  {under * 1000,4:0} mm");
            }
        }
        var hf = new HorseFrame(); var bf = new BeastFrame(BeastPlan.All[0].Item2); var t0 = System.Diagnostics.Stopwatch.StartNew();
        for (int n = 0; n < 20000; n++) hf.Pose(new HorseFrame.Motion { Speed = 14f, Phase = n * 0.013f % 1f });
        double th = t0.Elapsed.TotalMilliseconds / 20; t0.Restart();
        for (int n = 0; n < 20000; n++) { bf.Step(5f, 0f, 0.016f); bf.Pose(bf.Plan.Rest[0], System.Numerics.Quaternion.Identity, 0f); }
        Console.WriteLine($"working out a horse takes {th:0.0} us a frame, another animal {t0.Elapsed.TotalMilliseconds / 20:0.0} us");
        foreach (var (d, bone, v, k) in Jumps()) Console.WriteLine($"horse: bone {bone,2} moves {d * 100,4:0.0} cm for 0.05 m/s more, at {v:0.00} m/s, {k:0.00} of the stride");
        return 0;
    }

    /// <summary>How far each of a horse's bones moves for 0.05 m/s more, at the worst moment of the stride: the five that move most.</summary>
    static List<(float D, int Bone, float V, float Ph)> Jumps()
    {
        var a = new HorseFrame(); var b = new HorseFrame(); var worst = new (float D, int Bone, float V, float Ph)[HorseFrame.Count];
        for (int n = 0; n < 280; n++)
            for (int k = 0; k < 24; k++)
            {
                float v = n * 0.05f;
                a.Pose(new HorseFrame.Motion { Speed = v, Phase = k / 24f }); b.Pose(new HorseFrame.Motion { Speed = v + 0.05f, Phase = k / 24f });
                for (int i = 0; i < HorseFrame.Count; i++) { float d = (a.At[i] - b.At[i]).Length(); if (d > worst[i].D) worst[i] = (d, i, v, k / 24f); }
            }
        var l = new List<(float D, int Bone, float V, float Ph)>(worst); l.Sort((x, y) => y.D.CompareTo(x.D));
        return l.GetRange(0, 5);
    }

    /// <summary>The same for a farm animal, a goat, a bear or a dog.</summary>
    static (float Short, float Slip, float Under) BeastStride(BeastPlan plan, float v)
    {
        var f = new BeastFrame(plan); float shrt = 0f, slip = 0f, under = 0f; f.Step(v, 0f, 0f); float rate = v * f.Gait.Duty / (f.Gait.Reach * plan.Leg);
        void At(float ph)
        {
            f.Phase = ph; f.Step(v, 0f, 0f); var t = f.Trunk;
            f.Pose(plan.Rest[0] + new System.Numerics.Vector3(0, t.Y, 0), System.Numerics.Quaternion.CreateFromYawPitchRoll(t.Yaw, t.Pitch, t.Roll), t.Bend);
        }
        for (int l = 0; l < 4; l++)
        {
            float lo = 99f, hi = -99f, land = f.Gait.LandOf(l), duty = f.Gait.Duty;
            for (int k = 0; k <= 60; k++)
            {
                float u = duty * 0.998f * k / 60f; At(land + u);
                int b = BeastFrame.Leg0 + 4 * l + 3; var J = plan.Joints(l);
                float z = f.At[b].Z + System.Numerics.Vector3.Transform(new System.Numerics.Vector3(0, J[4].Y - J[3].Y, J[4].Z - J[3].Z), f.Turn[b]).Z - u / rate * v;
                lo = Math.Min(lo, z); hi = Math.Max(hi, z); shrt = Math.Max(shrt, f.Short[l]);
            }
            slip = Math.Max(slip, hi - lo);
        }
        for (int k = 0; k < 120; k++) { At(k / 120f); for (int l = 0; l < 4; l++) under = Math.Max(under, -f.Toe[l].Y); }
        return (shrt, slip, under);
    }

    /// <summary>How far a leg comes out through the panels of a skirt before and behind it, at the worst moment of a stride.</summary>
    static (float Poke, float At) SkirtPoke(float v)
    {
        var s = new Stride(v, v > 0f ? 1f : 0f, 0f, 1f); var d = new SkirtDrape(0.135f, 0.18f, 0.235f, -0.425f); float worst = 0f, at = 0f, dt = 1f / 60f, u = 0f;
        Span<(float Y, float Z, float R)> c = stackalloc (float, float, float)[6];
        for (int k = 0; k < 240; k++, u = (u + dt * s.Cadence) % 1f)
        {
            var l = s.At(u); var r = s.At(u + 0.5f); float h = s.Hips(u, l, r);
            SkirtDrape.Leg J(Stride.Foot f) { var (t, n) = Stride.Leg(f.Z, f.Y - h); return new(t, -n, f.Pitch - (t - n)); }
            var jl = J(l); var jr = J(r); d.Step(dt, jl, jr, 0f, 0f, 1f);
            if (k < 30) continue;
            for (int p = 0; p < SkirtDrape.Panels; p++)
            {
                SkirtDrape.Round(p % 2 == 0 ? jl : jr, c); float o = p < 2 ? -1f : 1f; var (_, _, my, mz) = d.Panel(p); var (hy, hz) = d.Hem(p);
                foreach (var (y, z, _) in c)
                {
                    // (the middle of each part against the cloth at its height)
                    if (y > -0.02f || y < hy) continue;
                    float cloth = y > my ? o * d.Waist + (mz - o * d.Waist) * (y / my) : mz + (hz - mz) * ((y - my) / (hy - my)), q = (z - cloth) * o + 0.03f;
                    if (q > worst) { worst = q; at = u; }
                }
            }
        }
        return (worst, at);
    }

    static (Stride S, float Short, float Under, float Lo, float Hi) PersonStride(float v, float held = 0f)
    {
        var s = new Stride(v, 1f, 0f, held); float shrt = 0f, under = 0f, lo = 9f, hi = 0f;
        for (int k = 0; k < 240; k++)
        {
            float u = k / 240f; var l = s.At(u); var r = s.At(u + 0.5f); float h = s.Hips(u, l, r);
            lo = Math.Min(lo, h); hi = Math.Max(hi, h);
            foreach (var f in new[] { l, r })
            {
                float d = MathF.Sqrt(f.Z * f.Z + (h - f.Y) * (h - f.Y));
                if (f.Down) shrt = Math.Max(shrt, d - Stride.Reach);
                under = Math.Max(under, Stride.Contact(f.Pitch) - f.Y);
            }
        }
        return (s, shrt, under, lo, hi);
    }

    /// <summary>How far a hoof that carries falls short of its place, and how far it moves over the ground; how far one goes under it.</summary>
    static (float Short, float Slip, float Under) HorseStride(float v)
    {
        var f = new HorseFrame(); float shrt = 0f, slip = 0f, under = 0f; float rate = Gait.Strides(Gait.Of(v, HorseFrame.Leg), HorseFrame.Leg); var g = new Gait(Gait.Of(v, HorseFrame.Leg));
        var at = new (float Lo, float Hi)[4];
        for (int l = 0; l < 4; l++)
        {
            at[l] = (99f, -99f);
            for (int k = 0; k <= 60; k++)
            {
                // (through the one time it is down, on the ground that runs by under it)
                float ph = g.LandOf(l) + g.Duty * 0.998f * k / 60f;
                f.Pose(new HorseFrame.Motion { Speed = v, Phase = ph });
                var J = l < 2 ? HorseFrame.Fore : HorseFrame.Hind; int b = HorseFrame.Leg0 + 4 * l + 3;
                var toe = f.Now(b, new System.Numerics.Vector3(HorseFrame.Rest[b].X, J[4].Y, J[4].Z));
                float z = toe.Z - (ph - g.LandOf(l)) / rate * v;
                at[l] = (Math.Min(at[l].Lo, z), Math.Max(at[l].Hi, z));
                shrt = Math.Max(shrt, f.Short[l]);
            }
            slip = Math.Max(slip, at[l].Hi - at[l].Lo);
        }
        for (int k = 0; k < 120; k++)
        {
            f.Pose(new HorseFrame.Motion { Speed = v, Phase = k / 120f });
            for (int l = 0; l < 4; l++) under = Math.Max(under, -f.Toe[l].Y);
        }
        return (shrt, slip, under);
    }

    static void Gaits()
    {
        for (float v = 0.2f; v <= 9f; v += 0.1f)
        {
            var q = PersonStride(v);
            Check(q.Short < 0.008f, $"a person at {v:0.0} m/s reaches the ground with the leg that carries (short by {q.Short * 1000:0} mm)");
            Check(q.Under < 0.004f, $"no sole under the ground at {v:0.0} m/s ({q.Under * 1000:0} mm)");
            float skirted = PersonStride(v, 1f).Under;
            Check(skirted < 0.004f, $"nor in a long skirt ({skirted * 1000:0} mm)");
            Check(Math.Abs(q.S.Length * q.S.Cadence - v * q.S.Duty) < 0.01f * v, $"a person's foot stands still at {v:0.0} m/s");
        }
        for (float v = 0.3f; v <= 14f; v += 0.25f)
        {
            var (shrt, slip, under) = HorseStride(v);
            Check(shrt < 0.03f, $"a horse at {v:0.0} m/s reaches the ground with the legs that carry (short by {shrt * 1000:0} mm)");
            Check(slip < 0.035f, $"its hooves stand still at {v:0.0} m/s (slip {slip * 1000:0} mm)");
            Check(under < 0.002f, $"no hoof under the ground at {v:0.0} m/s");
        }
        foreach (var (name, plan) in BeastPlan.All)
            for (float v = 0.3f; v <= 9f; v += 0.3f)
            {
                var (shrt, slip, under) = BeastStride(plan, v);
                Check(shrt < 0.035f * plan.Leg, $"a {name} at {v:0.0} m/s reaches the ground with the legs that carry (short by {shrt * 1000:0} mm)");
                Check(slip < 0.04f * plan.Leg, $"a {name}'s feet stand still at {v:0.0} m/s (slip {slip * 1000:0} mm)");
                Check(under < 0.002f, $"no foot of a {name} under the ground at {v:0.0} m/s");
            }
        // a long skirt goes with the legs: nothing of them comes through it (but the boots under its hem)
        for (float v = 0f; v <= 10.8f; v += 0.4f)
        {
            var (poke, when) = SkirtPoke(v);
            Check(poke < 0.02f, $"no leg comes through a long skirt at {v:0.0} m/s ({poke * 1000:0} mm at {when:0.00} of the stride)");
        }
        // nothing snaps as it speeds up: a little faster is a little different, at every moment of the stride
        var (jump, bone, at, _) = Jumps()[0];
        var a = new HorseFrame();
        Check(jump < 0.06f, $"a horse goes from one gait to the next without a snap (bone {bone} moves {jump * 100:0.0} cm at {at:0.0} m/s)");
        // whatever it does, nothing is lost: every bone somewhere near it, every turn a turn
        var rnd = new Random(7); float R() => (float)rnd.NextDouble();
        bool sound = true;
        for (int k = 0; k < 4000; k++)
        {
            a.Pose(new HorseFrame.Motion
            {
                Speed = R() * 16f - 2f, Phase = R(), Shuffle = R(), Lean = R() - 0.5f, Bend = R() * 2f - 1f, Graze = R(), Toss = R(), Nose = R() * 2f - 1f, Air = R(), Rise = R() * 2f - 1f, Ease = R() * 2f - 1f,
                TailSwing = R() - 0.5f, TailLag = R() - 0.5f, Ground0 = R() * 0.4f - 0.2f, Ground1 = R() * 0.4f - 0.2f, Ground2 = R() * 0.4f - 0.2f, Ground3 = R() * 0.4f - 0.2f, Look = R(),
            });
            for (int i = 0; i < HorseFrame.Count; i++) sound &= a.At[i].Length() < 4f && Math.Abs(a.Turn[i].Length() - 1f) < 0.01f;
        }
        Check(sound, "a horse's bones hold together whatever it does at once");
    }
}
