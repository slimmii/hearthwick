// The gatehouses of a town's wall: the road goes through under an arch (and never shuts: the portcullis is drawn up, the doors are folded
// back with a garland on each), a round tower to either side of it with a hat of tiles, and over the way a timbered room on brackets through
// which the walk goes on. In a gate's own frame: x across the road, -z out of the town, y 0 on the road.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Projects.Model;
using Hearthwick.World;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Projects
{
    public static partial class ProjectMeshes
    {
        /// <summary>The way through: half how wide, how high its arch springs and rises; the room over it: half how wide, from front to back, how
        /// high; its doors: where, half how wide; how high the drums stand over the walk, and their hats over that.</summary>
        const float WayW = 2.8f, WaySp = 2.7f, WayRise = 1.75f, RoomW = 4.15f, RoomZ0 = -2.95f, RoomZ1 = 2.85f, RoomY = 2.75f, DrumUp = 4.3f, DrumHat = 5.4f;
        /// <summary>How far to the town of a gate's middle its room's doors are (one walks through on that line).</summary>
        internal const float RoomDoor = 0.7f;
        static float ArchAt(float x) => WaySp + WayRise * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (WayW * WayW)));
        static readonly Vector3 Hither = Vector3.Back;

        static void Gatehouse(Work w, TownWall line, WallPart part, int stage, Func<Vector3, float> g, int seed)
        {
            const float D_ = TownWall.Deep, DX = TownWall.DrumX, DZ = TownWall.DrumZ, DR = TownWall.DrumR, SX = TownWall.Shoulder, SR = TownWall.ShoulderR;
            float T = part.Post.Walk - part.Post.Road;
            if (stage == 0)
            {
                foreach (int s in Sides) StakeLine(w.B, g, V(s * 3.1f, 0, -4.4f), V(s * 5.2f, 0, -4.7f), V(s * 7.4f, 0, -3.4f), V(s * 7.6f, 0, -0.6f), V(s * 7.2f, 0, 2.2f), V(s * 5f, 0, 2.9f), V(s * 3.1f, 0, 2.9f), V(s * 3.1f, 0, -0.7f), V(s * 3.1f, 0, -4.4f));
                return;
            }
            float low = 1e9f;
            for (float x = -7.2f; x <= 7.2f; x += 1.2f) for (float z = -4.4f; z <= 2.8f; z += 1.2f) low = Mathf.Min(low, g(V(x, 0, z)));
            low = Mathf.Min(low, 0f);
            float lo = low - 0.3f, deep = low - 1.2f;
            int spring = Mathf.CeilToInt((WaySp - lo) / Course), rows = Mathf.CeilToInt((T - lo) / Course), high = Mathf.CeilToInt((T + DrumUp - lo) / Course);
            if (stage < 10) GateScaffold(w, g, T, stage, seed);

            // ---- what stands on the ground: the two legs with the way between them, the shoulders the wall comes to, the drums
            float top = stage == 1 ? 0.75f : stage <= 3 ? lo + spring * Course : T, drum = stage >= 5 ? T + DrumUp : top;
            var round = new Bend();
            foreach (int s in Sides)
            {
                var b = w.B;
                using (b.Of(Finish.Stone))
                {
                    foreach (int z in Sides) b.Fan(CoreC, Hither * z, [V(s * WayW, deep, z * D_), V(s * DX, deep, z * D_), V(s * DX, top, z * D_), V(s * WayW, top, z * D_)]);
                    b.Fan(CoreC, X * -s, [V(s * WayW, deep, -D_), V(s * WayW, deep, D_), V(s * WayW, Mathf.Min(top, WaySp), D_), V(s * WayW, Mathf.Min(top, WaySp), -D_)]);
                    b.Fan(CoreC, X * s, [V(s * DX, deep, 1f), V(s * DX, deep, D_), V(s * DX, top, D_), V(s * DX, top, 1f)]);
                    if (stage < 4) b.Fan(CoreC.Lightened(0.08f), Y, [V(s * WayW, top, -D_), V(s * DX, top, -D_), V(s * DX, top, D_), V(s * WayW, top, D_)]);
                    b.Cylinder(V(s * SX, low - 0.8f, 0), V(s * SX, stage < 4 ? top : T + 0.03f, 0), SR - 0.01f, SR - 0.01f, CoreC, N(24, 12), false, true);
                    b.Cylinder(V(s * DX, low - 0.8f, DZ), V(s * DX, drum, DZ), DR - 0.01f, DR - 0.01f, CoreC, N(26, 12), false, true);
                }
                w.Upright(false, deep, top, V(s * WayW, 0, -D_), V(s * DX, 0, -D_), V(s * DX, 0, D_), V(s * WayW, 0, D_));
                var c = Circle(round, SR + 0.05f, 12); for (int i = 0; i < 12; i++) c[i] += X * (s * SX);
                w.Upright(false, deep, stage < 4 ? top : T + 0.045f, c);
                c = Circle(round, DR + 0.05f, 14); for (int i = 0; i < 14; i++) c[i] += V(s * DX, 0, DZ);
                w.Upright(false, deep, drum, c);

                // the shoulder's stones: where neither the wall nor the block hides them
                using (At(w, V(s * SX, 0, 0)))
                {
                    float G(Vector3 p) => g(p + V(s * SX, 0, 0));
                    float t0 = s > 0 ? 0.62f : Mathf.Pi - 2.0f, t1 = s > 0 ? 2.0f : Mathf.Pi - 0.62f;
                    RingStone(w.At(1), round, SR + 0.12f, t0, t1, p => G(p) + 0.08f, 0.46f, 0.4f, 0.8f, i => HoneyOf(seed + 12, i).Darkened(0.05f), 0.06f);
                    for (int k = 2; k <= 4; k += 2) if (stage >= k) Stones(w.At(k), round.Face(SR, t0), 0f, (t1 - t0) * SR, lo, k == 2 ? 0 : spring, k == 2 ? spring : rows, x => G(round.Dir(t0 + x / SR) * SR) + 0.2f, _ => T - 0.1f, seed + 14, null, 0.42f, 0.78f);
                    if (stage >= 4)
                    {
                        RingStone(w.At(4), round, SR + 0.18f, t0, t1, _ => T - 0.04f, 0.2f, 0.36f, 0.7f, i => Vary(CapC, seed, i, 0.06f), 0.045f);
                        using (w.At(4).Of(Finish.Stone)) for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 9f, e = Mathf.Tau * (i + 0.97f) / 9f; w.At(4).Fan(Vary(FlagStone, seed, i, 0.1f), Y, [Y * (T + 0.046f), round.Dir(a) * (SR - 0.02f) + Y * (T + 0.046f), round.Dir((a + e) * 0.5f) * (SR - 0.02f) + Y * (T + 0.046f), round.Dir(e) * (SR - 0.02f) + Y * (T + 0.046f)]); }
                    }
                }
                // the drums'
                using (At(w, V(s * DX, 0, DZ)))
                {
                    float G(Vector3 p) => g(p + V(s * DX, 0, DZ));
                    // (from the arch round by the outside to the wall)
                    float t0 = s > 0 ? Mathf.Pi - 0.15f : Mathf.Pi + 0.72f, t1 = s > 0 ? Mathf.Tau + 0.72f - Mathf.Pi * 0.18f : Mathf.Tau + 0.15f;
                    for (int k = 0; k < 2; k++) RingStone(w.At(1), round, DR + 0.34f - 0.17f * k, t0 + 0.25f, t1 - 0.25f, p => G(p) + 0.08f + 0.47f * k, 0.46f, 0.6f, 0.85f, i => HoneyOf(seed + k + s, i).Darkened(0.05f).Lerp(BuildingMesher.MossDark, 0.35f * Mathf.Pow(H(seed + 3 + s, i + k), 2f)), 0.07f);
                    foreach (var (st, r0, r1) in new[] { (2, 0, spring), (4, spring, rows) }) if (stage >= st) Stones(w.At(st), round.Face(DR, t0), 0f, (t1 - t0) * DR, lo, r0, r1, x => G(round.Dir(t0 + x / DR) * DR) + 0.6f, _ => 99f, seed + 40 + s, null, 0.4f, 0.74f);
                    if (stage >= 2) foreach (float a in new[] { 1.5f, s > 0 ? 1.85f : 1.15f }) Slit(w.At(2), round.Dir(Mathf.Pi * a) * (DR + 0.06f) + Y * 1.75f, round.Way(Mathf.Pi * a), round.Dir(Mathf.Pi * a), 1.1f);
                    if (stage >= 5)
                    {
                        var d = w.At(5);
                        float up = T + DrumUp;
                        Stones(d, round.Face(DR, 0f), 0f, Mathf.Tau * DR, lo, rows, high, _ => -9f, _ => up, seed + 40 + s, null, 0.4f, 0.74f);
                        RingStone(d, round, DR + 0.18f, t0, t1, _ => T - 0.05f, 0.24f, 0.36f, 0.7f, i => Vary(CapC, seed, i, 0.06f), 0.05f);
                        RingStone(d, round, DR + 0.2f, 0f, Mathf.Tau, _ => up - 0.14f, 0.24f, 0.4f, 0.7f, i => Vary(CapC, seed + 1, i, 0.06f), 0.05f);
                        for (int k = 0; k < 12; k++) { var n = round.Dir(Mathf.Tau * (k + 0.5f) / 12f); d.Sweep(new[] { n * (DR + 0.04f) + Y * (up - 1f), n * (DR + 0.17f) + Y * (up - 0.62f), n * (DR + 0.32f) + Y * (up - 0.24f) }, new[] { 0.09f, 0.11f, 0.1f }, new[] { 0.09f, 0.11f, 0.1f }, CapC, N(6, 4)); }
                        foreach (float a in new[] { 1.5f, s > 0 ? 1.87f : 1.13f }) WallWindow(w.At(7), round.Dir(Mathf.Pi * a) * (DR + 0.07f) + Y * (T + 1.45f), round.Dir(Mathf.Pi * a), 0.54f, 0.92f, stage >= 7 ? 0.32f : 0f, 0.03f, (seed + s + (a == 1.5f ? 0 : 4)) * 2);
                        if (stage == 8) HatPoles(w.At(8), round, DR + 0.62f, up, up + DrumHat);
                        if (stage >= 9) Hat(w.At(9), round, DR + 0.66f, up, up + DrumHat, seed + 50 + s);
                        if (stage >= 11) Pennon(w.At(11), Y * (up + DrumHat), s < 0 ? 1 : 0);
                    }
                }
                if (stage >= 9) HatBody(w, round, DR + 0.6f, T + DrumUp, T + DrumUp + DrumHat, V(s * DX, 0, DZ));
            }
            // the block's own stones: its faces to either side of the way, the way's sides
            foreach (var (st, r0, r1) in new[] { (2, 0, spring), (4, spring, rows) })
            {
                if (stage < st) continue;
                var b = w.At(st);
                foreach (int z in Sides)
                {
                    float half = z < 0 ? 3.5f : DX;
                    Stones(b, x => (V(x, 0, z * D_), X, Hither * z), -half, half, lo, r0, r1, x => g(V(x, 0, z * D_)) - 0.15f, _ => T - 0.1f, seed + 20 + z, (x, y) => Mathf.Abs(x) < WayW + 0.42f && y < ArchAt(Mathf.Min(WayW, Mathf.Abs(x) * 0.87f)) + 0.52f, 0.4f, 0.8f, 0.5f);
                }
                foreach (int s in Sides)
                {
                    if (st == 2) Stones(b, x => (V(s * WayW, 0, x), Hither, X * -s), -D_ + 0.02f, D_ - 0.02f, lo, r0, r1, x => g(V(s * WayW, 0, x)) - 0.15f, _ => WaySp, seed + 31 + s, null, 0.5f, 1f, 0.5f);
                    Stones(b, x => (V(s * DX, 0, x), Hither, X * s), 1.5f, D_, lo, r0, r1, x => g(V(s * DX, 0, x)) - 0.15f, _ => T - 0.1f, seed + 33 + s, null, 0.4f, 0.7f, 0.5f);
                    if (st == 2) foreach (int z in Sides) for (int k = 0; k < 5; k++)
                    {
                        float wide = k % 2 != 0 ? 0.5f : 0.7f;
                        using (b.Of(Finish.Stone)) Cut(b, V(s * (WayW - 0.05f + wide * 0.5f), 0.27f + 0.5f * k, z * (D_ + 0.03f)), X, Hither * z, wide, 0.485f, 0.34f, Vary(CapC, k, s + 5, 0.1f), 0.045f);
                    }
                }
            }
            if (stage == 1) foreach (int s in Sides) foreach (int z in Sides) for (int k = 0; k < 3; k++) using (w.At(1).Of(Finish.Stone)) Cut(w.At(1), V(s * (WayW + 0.35f + 0.76f * k), g(V(s * 3.5f, 0, z * D_)) + 0.32f, z * D_), X, Hither * z, 0.73f, 0.72f, 0.24f, HoneyOf(seed + z, k + s), 0.06f);
            if (stage == 3) Centring(w.At(3));
            if (stage >= 3) foreach (int z in Sides)
            {
                var b = w.At(3);
                using var _ = b.Of(Finish.Stone);
                for (int k = 0; k < 15; k++)
                {
                    float t = Mathf.Pi * (k + 0.5f) / 15f, ex = Mathf.Cos(t), ey = Mathf.Sin(t);
                    var n = V(ex / WayW, ey / WayRise, 0).Normalized();
                    bool key = k == 7;
                    Cut(b, V(ex * (WayW + 0.24f), WaySp + ey * (WayRise + 0.24f), z * D_) + n * (key ? 0.1f : 0f) + Hither * (z * 0.07f), V(-n.Y, n.X, 0), Hither * z, key ? 0.72f : 0.62f, k % 2 != 0 ? 0.56f : 0.5f, key ? 0.52f : 0.36f + 0.014f * (k % 2), Vary(CapC, seed, k, 0.1f), 0.05f);
                }
            }
            if (stage >= 4) Vault(w, T, stage, seed);
            if (stage >= 6) OverRoom(w, line, part, T, stage, seed);
            if (stage >= 10) Open(w, T, seed);
            if (stage < 11) return;
            var o = w.At(11);
            Arms(o, V(0, T - 0.12f, RoomZ0 - 0.2f));
            foreach (int s in Sides) TownBanner(o, V(s * DX, T + 0.1f, DZ - DR - 0.17f), X, Fwd, 1.05f, 2.9f, FlagC[s < 0 ? 0 : 1]);
        }

        /// <summary>Both builders of a piece moved to a place of its own.</summary>
        static IDisposable At(Work w, Vector3 p) => new Moved(w.B.PushXf(p), w.Fresh.PushXf(p));
        sealed record Moved(IDisposable A, IDisposable B) : IDisposable { public void Dispose() { A.Dispose(); B.Dispose(); } }

        /// <summary>What an arch is laid over, till it bears itself.</summary>
        static void Centring(MeshBuilder b)
        {
            const int m = 10;
            foreach (float z in new[] { -2.1f, 0f, 2.1f })
            {
                Vector3 P(int k) { float t = Mathf.Pi * k / m; return V(Mathf.Cos(t) * (WayW - 0.12f), WaySp + Mathf.Sin(t) * (WayRise - 0.12f), z); }
                for (int k = 0; k < m; k++) b.Beam(P(k), P(k + 1), 0.16f, 0.16f, Light);
                b.Beam(V(-WayW + 0.1f, WaySp - 0.06f, z), V(WayW - 0.1f, WaySp - 0.06f, z), 0.16f, 0.18f, Palette.Wood);
                foreach (int s in Sides) { b.Beam(V(s * (WayW - 0.17f), -0.1f, z), V(s * (WayW - 0.17f), WaySp - 0.14f, z), 0.16f, 0.16f, PoleC); b.Beam(V(s * 0.1f, WaySp + 0.03f, z), V(s * 1.5f, WaySp + 1.3f, z), 0.11f, 0.1f, Light); }
                b.Beam(V(0, WaySp + 0.02f, z), V(0, WaySp + WayRise - 0.2f, z), 0.12f, 0.12f, Light);
            }
            for (int k = 0; k <= 12; k++) { float t = Mathf.Pi * k / 12f; b.Beam(V(Mathf.Cos(t) * (WayW - 0.02f), WaySp + Mathf.Sin(t) * (WayRise - 0.02f), -2.35f), V(Mathf.Cos(t) * (WayW - 0.02f), WaySp + Mathf.Sin(t) * (WayRise - 0.02f), 2.35f), 0.2f, 0.035f, Vary(Plank, 3, k, 0.14f)); }
        }

        /// <summary>The vault over the way, what lies on it up to the walk, the walk's floor there.</summary>
        static void Vault(Work w, float T, int stage, int seed)
        {
            const float D_ = TownWall.Deep, DX = TownWall.DrumX;
            var b = w.At(4);
            const int m = 14;
            using (b.Of(Finish.Stone))
            {
                for (int k = 0; k < m; k++)
                {
                    float t0 = Mathf.Pi * k / m, t1 = Mathf.Pi * (k + 1) / m, t = (t0 + t1) * 0.5f;
                    Vector3 P(float a, float z) => V(Mathf.Cos(a) * WayW, WaySp + Mathf.Sin(a) * WayRise, z);
                    var n = -V(Mathf.Cos(t) / WayW, Mathf.Sin(t) / WayRise, 0).Normalized();
                    for (int z = 0; z < 4; z++) b.Fan(HoneyOf(seed + k, z).Darkened(0.12f), n, [P(t0, -D_ + z * D_ * 0.5f), P(t1, -D_ + z * D_ * 0.5f), P(t1, -D_ + (z + 1) * D_ * 0.5f), P(t0, -D_ + (z + 1) * D_ * 0.5f)]);
                    foreach (int z in Sides) b.Fan(CoreC, Hither * z, [P(t0, z * D_), P(t1, z * D_), P(t1, z * D_) with { Y = T }, P(t0, z * D_) with { Y = T }]);
                    if (k % 2 == 0) { float a0 = Mathf.Cos(t0) * WayW, a1 = Mathf.Cos(Mathf.Pi * (k + 2) / m) * WayW, y = Mathf.Min(ArchAt(a0), ArchAt(a1)); w.Upright(false, y, T, V(a0, 0, -D_), V(a1, 0, -D_), V(a1, 0, D_), V(a0, 0, D_)); }
                }
                if (stage < 6) b.Fan(FlagStone, Y, [V(-DX, T, -D_), V(DX, T, -D_), V(DX, T, D_), V(-DX, T, D_)]);
                foreach (int z in Sides) for (int k = 0; k < 8; k++) { float half = z < 0 ? 3.4f : DX; Cut(b, V(half * ((k + 0.5f) / 4f - 1f), T - 0.05f, z * (D_ + 0.04f)), X, Hither * z, half * 0.25f - 0.02f, 0.2f, 0.36f, Vary(CapC, seed + z, k, 0.06f), 0.045f); }
            }
        }

        /// <summary>The room over the way: timber (6), its floor, walls and windows (7), rafters (8), a roof with dormers (9).</summary>
        static void OverRoom(Work w, TownWall line, WallPart part, float T, int stage, int seed)
        {
            const float D_ = TownWall.Deep, H_ = RoomY, W = RoomW, Z0 = RoomZ0, Z1 = RoomZ1, dw = 0.8f, dh = 2.15f, th = 0.09f, front = 3.1f;
            float y0 = T + 0.05f, y1 = T + H_;
            var b = w.At(6);
            using (b.Of(Finish.Wood))
            {
                foreach (int z in Sides)
                {
                    float at = z < 0 ? Z0 : Z1, half = z < 0 ? front : W;
                    var n = Hither * z;
                    void Rail(float y, float high, float deep) => Cut(b, V(0, y, at) + n * (deep * 0.5f - 0.05f), X, n, 2f * half + 0.1f, high, deep, Timb, 0.025f);
                    Rail(y0 + 0.05f, 0.26f, 0.2f); Rail(y1 - 0.08f, 0.2f, 0.19f); Rail(y0 + 0.86f, 0.13f, 0.17f);
                    for (int i = 0; i < 6; i++) Cut(b, V(-half + 2f * half * i / 5f, (y0 + y1) * 0.5f, at) + n * 0.02f, X, n, 0.17f, H_ - 0.3f, 0.15f, Timb, 0.02f);
                    float bay = 2f * half / 5f;
                    foreach (int i in new[] { 1, 3 })
                        foreach (int s in Sides) { float x = -half + bay * (i + 0.5f); b.Beam(V(x - s * bay * 0.42f, y0 + 0.93f, at) + n * (0.05f + 0.012f * s), V(x + s * bay * 0.42f, y1 - 0.2f, at) + n * (0.05f + 0.012f * s), 0.12f, 0.07f, Timb); }
                    // the brackets it stands out on
                    float back = z < 0 ? -D_ : D_;
                    for (int i = 0; i < 8; i++)
                    {
                        float x = -half + 0.3f + (2f * half - 0.6f) * i / 7f;
                        if (ArchAt(Mathf.Min(WayW, Mathf.Abs(x))) + 0.75f > T - 0.62f && Mathf.Abs(x) < 2.6f) continue;
                        b.Sweep(new[] { V(x, T - 0.7f, back) + n * 0.03f, V(x, T - 0.4f, back) + n * 0.2f, V(x, T - 0.06f, at) - n * 0.03f }, new[] { 0.08f, 0.1f, 0.08f }, new[] { 0.08f, 0.1f, 0.08f }, Timb, N(6, 4));
                    }
                }
                foreach (int s in Sides)
                {
                    foreach (float z in new[] { 0f, RoomDoor - dw - 0.09f, RoomDoor + dw + 0.09f, Z1 - 0.05f }) if (z != 0f) Cut(b, V(s * W, (y0 + y1) * 0.5f, z), Hither, X * s, 0.17f, H_ - 0.12f, 0.24f, Timb, 0.02f);
                    Cut(b, V(s * W, y1 - 0.08f, 1.3f), Hither, X * s, 3.1f, 0.2f, 0.26f, Timb, 0.02f);
                    Cut(b, V(s * W, y0 + dh + 0.07f, RoomDoor), Hither, X * s, 2f * dw + 0.02f, 0.15f, 0.25f, Timb, 0.02f);
                }
                for (int i = -1; i <= 1; i++) b.Beam(V(i * 2.1f, y1 - 0.1f, Z0 + 0.1f), V(i * 2.1f, y1 - 0.1f, Z1 - 0.1f), 0.18f, 0.2f, Timb);
            }
            // the floor: planks from side to side
            using (b.Of(Finish.Wood))
            {
                int k = N(18, 6);
                for (int i = 0; i < k; i++) Flag(b, V(-W - 0.02f, T, Mathf.Lerp(Z0, Z1, i / (float)k) + 0.006f), X, Hither, Y, 2f * W + 0.04f, (Z1 - Z0) / k - 0.012f, 0.055f, Vary(Plank, seed, i, 0.16f), seed + i);
                b.Fan(Timb.Darkened(0.1f), -Y, [V(-front, T - 0.01f, Z0), V(front, T - 0.01f, Z0), V(front, T - 0.01f, -D_), V(-front, T - 0.01f, -D_)]);
                b.Fan(Timb.Darkened(0.1f), -Y, [V(-W, T - 0.01f, D_), V(W, T - 0.01f, D_), V(W, T - 0.01f, Z1), V(-W, T - 0.01f, Z1)]);
            }
            w.Upright(false, T - 0.14f, T + 0.05f, V(-W, 0, Z0), V(W, 0, Z0), V(W, 0, Z1), V(-W, 0, Z1));
            // the rail toward the town, from the room to the wall's
            {
                int count = line.Runs.Count;
                foreach (var (run, end) in new[] { (line.Runs[part.Index], 1), (line.Runs[(part.Index + count - 1) % count], 2) })
                {
                    var port = part.Post.Local(end == 1 ? run.A : run.C);
                    float s = Mathf.Sign(port.X);
                    var stands = run.Stair == end;
                    var to = part.Post.Local((end == 1 ? run.A : run.C) + (stands ? run.U * (end == 1 ? 0.33f : -0.33f) : default) + run.Out * (stands ? -1.06f : RailO));
                    Rail(w, b, 1.12f, V(s * (W + 0.06f), T + 0.04f, stands ? 1.62f : 1.72f), V(to.X, T + 0.04f, to.Z));
                }
            }
            if (stage < 7)
            {
                foreach (int z in Sides) { float at = z < 0 ? Z0 : Z1, half = z < 0 ? front : W; Guard(w, V(-half, T, at), V(half, T, at), 0.1f, 1.1f); }
                return;
            }
            b = w.At(7);
            // walls of plaster, inside and out
            void Panel(Vector3 a, Vector3 c, Vector3 n, float low, float up) { b.Fan(Palette.Plaster, n, [a + n * 0.03f + Y * low, c + n * 0.03f + Y * low, c + n * 0.03f + Y * up, a + n * 0.03f + Y * up]); b.Fan(PlasterC, -n, [a - n * th + Y * low, c - n * th + Y * low, c - n * th + Y * up, a - n * th + Y * up]); }
            Panel(V(-front, 0, Z0), V(front, 0, Z0), Fwd, y0, y1); Panel(V(-W, 0, Z1), V(W, 0, Z1), Hither, y0, y1);
            foreach (int s in Sides)
            {
                Panel(V(s * W, 0, -0.3f), V(s * W, 0, RoomDoor - dw), X * s, y0, y1); Panel(V(s * W, 0, RoomDoor + dw), V(s * W, 0, Z1), X * s, y0, y1); Panel(V(s * W, 0, RoomDoor - dw), V(s * W, 0, RoomDoor + dw), X * s, y0 + dh, y1);
                float a = s * W - 0.12f, e = s * W + 0.12f;
                w.Upright(false, T, y1, V(a, 0, -0.3f), V(e, 0, -0.3f), V(e, 0, RoomDoor - dw), V(a, 0, RoomDoor - dw)); w.Upright(false, T, y1, V(a, 0, RoomDoor + dw), V(e, 0, RoomDoor + dw), V(e, 0, Z1), V(a, 0, Z1));
                w.Upright(false, y0 + dh, y1, V(a, 0, RoomDoor - dw), V(e, 0, RoomDoor - dw), V(e, 0, RoomDoor + dw), V(a, 0, RoomDoor + dw));
            }
            w.Upright(false, T - 0.1f, y1, V(-front - 0.1f, 0, Z0 - 0.08f), V(front + 0.1f, 0, Z0 - 0.08f), V(front + 0.1f, 0, Z0 + 0.12f), V(-front - 0.1f, 0, Z0 + 0.12f));
            w.Upright(false, T - 0.1f, y1, V(-W, 0, Z1 - 0.12f), V(W, 0, Z1 - 0.12f), V(W, 0, Z1 + 0.08f), V(-W, 0, Z1 + 0.08f));
            foreach (int z in Sides) foreach (int i in new[] { 0, 2, 4 })
            {
                float half = z < 0 ? front : W, x = -half + 2f * half * (i + 0.5f) / 5f;
                var p = V(x, y0 + 0.98f, z < 0 ? Z0 : Z1);
                WallWindow(b, p + Hither * (z * 0.035f), Hither * z, 0.7f, 1.05f, z < 0 ? 0.22f : 0.34f, 0.09f, (seed + i) * 2 + 1);
                // (from inside: the day in it)
                b.Fan(Palette.Glass, Hither * -z, [p + V(-0.35f, 0, -z * (th + 0.01f)), p + V(0.35f, 0, -z * (th + 0.01f)), p + V(0.35f, 1.05f, -z * (th + 0.01f)), p + V(-0.35f, 1.05f, -z * (th + 0.01f))]);
                b.Border(p + V(0, 0.525f, -z * (th + 0.01f)), X, Hither * -z, 0.84f, 1.19f, 0.07f, 0.06f, Timb);
            }
            // a table's worth of comfort: a bench under the windows, a lantern from the beam
            using (b.Of(Finish.Wood)) { Cut(b, V(0, T + 0.5f, Z1 - 0.36f), X, Hither, 3f, 0.08f, 0.4f, Light, 0.02f); foreach (int s in Sides) Cut(b, V(s * 1.3f, T + 0.25f, Z1 - 0.36f), X, Hither, 0.1f, 0.42f, 0.34f, Timb, 0.015f); }
            w.Hull(true, Corners(V(0, T, Z1 - 0.36f), X, Hither, 1.5f, 0.2f, 0.53f));
            foreach (float x in new[] { -1f, 0f, 1f }) w.Seats.Add((V(x, T + 0.54f, Z1 - 0.38f), V(x, T + 0.05f, Z1 - 1.05f), 0f, false));
            b.HangingLantern(V(0, y1 - 0.2f, 0), 0.14f);
            BuildingMesher.UseToon(b);
            w.Lamps.Add(V(0, y1 - 0.75f, 0));

            float mid = (Z0 + Z1) * 0.5f, halfZ = (Z1 - Z0) * 0.5f + 0.55f, eave = y1 - 0.3f, ridge = y1 + 3f, L = W + 0.15f;
            Vector3 F(int z, float x, float t) => V(Mathf.Lerp(-L, L, x) , Mathf.Lerp(eave, ridge, t), mid + z * halfZ * (1f - t));
            if (stage == 8)
            {
                b = w.At(8);
                foreach (int z in Sides) for (int i = 0; i <= 9; i++) b.Beam(F(z, i / 9f, 0.01f), F(z, i / 9f, 1f), 0.12f, 0.16f, Light);
                b.Beam(V(-L, ridge, mid), V(L, ridge, mid), 0.16f, 0.2f, Light);
                foreach (int z in Sides) foreach (float t in new[] { 0.3f, 0.62f }) b.Beam(F(z, 0f, t) + Y * 0.1f, F(z, 1f, t) + Y * 0.1f, 0.12f, 0.06f, Palette.Wood);
            }
            if (stage < 9) return;
            b = w.At(9);
            var col = InSnow ? BuildingMesher.RoofSnow : RoofC;
            foreach (int z in Sides)
            {
                var n = V(0, halfZ, z * (ridge - eave)).Normalized();
                b.Fan(Rich ? col.Darkened(0.35f) : col, n, [F(z, 0, 0), F(z, 1, 0), F(z, 1, 1), F(z, 0, 1)]);
                b.Fan(Timb.Darkened(0.1f), -n, [F(z, 0, 0) - n * 0.09f, F(z, 1, 0) - n * 0.09f, F(z, 1, 1) - n * 0.09f, F(z, 0, 1) - n * 0.09f]);
                b.Beam(F(z, 0, 0) - n * 0.05f, F(z, 1, 0) - n * 0.05f, 0.07f, 0.16f, Timb);
                if (Rich) BuildingMesher.Tiles(b, (x, t) => F(z, x, t), _ => n, _ => 0.02f, "rooftiles", col, seed + 70 + z, !InSnow);
                BuildingMesher.UseToon(b);
                BuildingMesher.Dormer(b, F(z, 0.5f, 0.32f) + n * 0.12f, Hither * z, RoofC, "rooftiles", Palette.Plaster, seed + 3, InSnow);
                BuildingMesher.UseToon(b);
            }
            foreach (int s in Sides)
            {
                b.Fan(Palette.Plaster, X * s, [V(s * W, y1 - 0.02f, Z0 + 0.03f), V(s * W, y1 - 0.02f, Z1 - 0.03f), V(s * W, ridge - 0.1f, mid)]);
                b.Beam(V(s * (W + 0.03f), y1, mid), V(s * (W + 0.03f), ridge - 0.2f, mid), 0.15f, 0.1f, Timb);
            }
            b.Fan(Plank.Darkened(0.12f), -Y, [V(-W, y1 - 0.01f, Z0), V(W, y1 - 0.01f, Z0), V(W, y1 - 0.01f, Z1), V(-W, y1 - 0.01f, Z1)]);
            BuildingMesher.RidgeCaps(b, new[] { V(-L, ridge + 0.02f, mid), V(L, ridge + 0.02f, mid) }, Y, col.Darkened(0.1f), seed);
            BuildingMesher.UseToon(b);
            w.Hull(true, V(-L, eave, mid - halfZ), V(L, eave, mid - halfZ), V(-L, eave, mid + halfZ), V(L, eave, mid + halfZ), V(-L, y1, mid), V(-L, ridge, mid), V(L, ridge, mid));
        }

        /// <summary>What says that a gate is open: its portcullis drawn up for good, its doors folded back, lanterns to come home by.</summary>
        static void Open(Work w, float T, int seed)
        {
            const float D_ = TownWall.Deep;
            var b = w.At(10);
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < 9; i++) { float x = -2.4f + 0.6f * i, y = ArchAt(x) - 0.02f; b.Box(V(x, y - 0.32f, -D_ + 0.75f), V(0.1f, 1f, 0.1f), Dark); Turn(b, V(x, y - 1f, -D_ + 0.75f), Iron, 5, 0f, -0.16f, 0.07f, 0f, 0.05f, 0.1f); }
                b.Box(V(0, WaySp + 1.05f, -D_ + 0.72f), V(4.4f, 0.11f, 0.13f), Dark);
            }
            foreach (int s in Sides)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -D_ + 1.45f + 0.52f * i, high = 2.75f + 0.5f * Mathf.Sin(Mathf.Pi * (i + 1) / 6f);
                    using (b.Of(Finish.Wood)) Cut(b, V(s * (WayW - 0.2f), high * 0.5f + 0.08f, z), Hither, X * -s, 0.5f, high, 0.12f, Vary(Palette.Wood, i, s + 8, 0.16f), 0.02f);
                }
                foreach (float y in new[] { 0.7f, 2.1f })
                {
                    using (b.Of(Finish.Metal)) b.Slab(V(s * (WayW - 0.28f), y, -D_ + 2.5f), Hither, X * -s, V(2.5f, 0.13f, 0.05f), Iron);
                    if (Rich) for (int i = 0; i < 5; i++) b.Rivet(V(s * (WayW - 0.305f), y, -D_ + 1.45f + 0.52f * i), X * -s, 0.04f, Iron);
                }
                var c = V(s * (WayW - 0.33f), 1.75f, -D_ + 2.5f);
                int m = N(16, 8);
                for (int k = 0; k < m; k++)
                {
                    float a = Mathf.Tau * k / m;
                    var q = c + (Hither * Mathf.Cos(a) + Y * Mathf.Sin(a)) * 0.34f;
                    b.Lump(q, V(0.05f, 0.1f, 0.1f), InSnow && Mathf.Sin(a) > 0.5f ? BuildingMesher.RoofSnow : k % 2 != 0 ? Palette.Hex("#4f8a4a") : Palette.Hex("#6fa757"), seed + k, 0, 0.15f);
                    if (k % 4 == 0) Blooms(b, q - X * (s * 0.06f), X * -s, 0.075f, k % 8 == 0 ? Red : White, seed + k);
                }
                Ribbon(b, c - Y * 0.34f - X * (s * 0.05f), X * -s);
                w.Upright(false, 0f, 2.9f, V(s * WayW, 0, -D_ + 1.2f), V(s * (WayW - 0.3f), 0, -D_ + 1.2f), V(s * (WayW - 0.3f), 0, -D_ + 3.8f), V(s * WayW, 0, -D_ + 3.8f));
                foreach (int z in Sides)
                {
                    var p = V(s * (WayW + (z < 0 ? 0.24f : 0.4f)), z < 0 ? 3.3f : 3.15f, z * (D_ + 0.2f));
                    BuildingMesher.WallLantern(b, p, X * -z, Hither * z);
                    BuildingMesher.UseToon(b);
                    if (s < 0) w.Lamps.Add(p + V(0, -0.1f, z * 0.45f));
                }
            }
            w.Lamps.Add(V(0, 3.2f, 0));
        }

        static void Ribbon(MeshBuilder b, Vector3 p, Vector3 n)
        {
            var u = Y.Cross(n);
            using var _ = b.Of(Finish.Cloth);
            foreach (int s in Sides) { b.Fan(Red, n, [p, p + u * (s * 0.17f) + Y * 0.08f + n * 0.02f, p + u * (s * 0.17f) - Y * 0.07f + n * 0.02f]); b.Fan(Red.Darkened(0.1f), n, [p, p + u * (s * 0.05f) - Y * 0.26f + n * 0.015f, p + u * (s * 0.13f) - Y * 0.22f + n * 0.015f]); }
        }

        /// <summary>The town's arms: its flame on a shield with a gilt edge, looking out over the road.</summary>
        static void Arms(MeshBuilder b, Vector3 q)
        {
            Vector2[] sh = { new(-0.68f, 0.57f), new(0.68f, 0.57f), new(0.68f, -0.07f), new(0.45f, -0.51f), new(0, -0.84f), new(-0.45f, -0.51f), new(-0.68f, -0.07f) };
            foreach (var (k, o, back, c, of) in new[] { (1.17f, 0f, 0.16f, Gold, Finish.Metal), (1f, 0.04f, 0.02f, FlagC[0], Finish.Gloss) })
            {
                using var _ = b.Of(of);
                var f = new Vector3[7];
                for (int i = 0; i < 7; i++) f[i] = q + V(sh[i].X * k, sh[i].Y * k, -o);
                b.Fan(c, Fwd, f);
                for (int i = 0; i < 7; i++) { var e = f[(i + 1) % 7]; var n = (e - f[i]).Cross(Fwd); if (n.Dot(f[i] - q) < 0f) n = -n; b.Fan(c.Darkened(0.12f), n, [f[i], e, e + Hither * back, f[i] + Hither * back]); }
            }
            void Paint(Color c, float o, params float[] xy) { var p = new Vector3[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = q + V(xy[i * 2] * 1.4f, xy[i * 2 + 1] * 1.4f, -o); b.Fan(c, Fwd, p); }
            var fire = Palette.Hex("#f2a13c"); var heart = Palette.Hex("#ffe08a");
            Paint(White, 0.05f, -0.3f, -0.26f, 0.3f, -0.26f, 0.34f, -0.19f, -0.34f, -0.19f);
            Paint(fire, 0.052f, -0.2f, -0.17f, 0.2f, -0.17f, 0.2f, 0.02f, 0f, 0.32f, -0.2f, 0.02f);
            Paint(fire, 0.056f, -0.2f, -0.17f, -0.05f, -0.17f, -0.17f, 0.2f, -0.29f, 0f); Paint(fire, 0.056f, 0.05f, -0.17f, 0.2f, -0.17f, 0.29f, 0f, 0.17f, 0.22f);
            Paint(heart, 0.062f, -0.1f, -0.17f, 0.1f, -0.17f, 0.12f, -0.05f, 0f, 0.13f, -0.12f, -0.05f);
        }

        static void GateScaffold(Work w, Func<Vector3, float> g, float T, int stage, int seed)
        {
            var lifts = new (int, Func<int, float>)[] { (1, _ => 2.3f), (3, _ => T - 0.35f), (5, _ => T + 2.1f) };
            foreach (int z in Sides)
            {
                float outer = z < 0 ? -5.75f : 4.2f, inner = z < 0 ? -4.72f : 3.22f;
                float[] x = z < 0 ? new[] { -7.4f, -5.25f, -3.1f, 3.1f, 5.25f, 7.4f } : new[] { -5.4f, -3.1f, 3.1f, 5.4f };
                var o = new Vector3[x.Length]; var q = new Vector3[x.Length];
                for (int i = 0; i < x.Length; i++) { o[i] = V(x[i], 0, outer); q[i] = V(x[i], 0, inner); }
                Staging(w, g, o, q, lifts, seed + z, z < 0 ? 2 : 1);
                // (over the way it is one long bay: a truss bears the planks)
                for (int k = 1; k < 3; k++) if (stage >= lifts[k].Item1) { float y = lifts[k].Item2(0) - 0.2f; w.At(lifts[k].Item1).Beam(V(-3.1f, y, outer), V(3.1f, y, outer), 0.12f, 0.2f, Light); w.At(lifts[k].Item1).Beam(V(-3.1f, y, inner), V(3.1f, y, inner), 0.12f, 0.2f, Light); }
            }
            if (stage >= 3)
            {
                // a crane on the front, a stone on its rope
                var b = w.At(stage >= 5 ? 5 : 3);
                float y = stage >= 5 ? T + 2.1f : T - 0.35f;
                Vector3 foot = V(3.1f, y, -5.75f), up = foot + Y * 2.6f, tip = up + V(-1.5f, 0.35f, -0.9f);
                b.Beam(foot, up, 0.14f, 0.14f, PoleC); b.Beam(up - (tip - up) * 0.3f, tip, 0.12f, 0.14f, PoleC); b.Beam(foot + Y * 1.3f, up.Lerp(tip, 0.55f), 0.09f, 0.09f, PoleC);
                float hang = 1.3f + 0.9f * H(seed, stage);
                using (b.Of(Finish.Metal)) b.Cylinder(tip + V(-0.05f, -0.12f, 0), tip + V(0.05f, -0.12f, 0), 0.12f, 0.12f, Iron, N(9, 6));
                Line(b, 0.02f, tip - Y * 0.2f, tip - Y * hang);
                using (b.Of(Finish.Stone)) Cut(b, tip - Y * (hang + 0.42f), X, Hither, 0.7f, 0.4f, 0.45f, HoneyOf(seed, stage), 0.04f);
                foreach (int s in Sides) Line(b, 0.014f, tip - Y * hang, tip + V(s * 0.36f, -hang - 0.22f, 0), tip + V(s * 0.36f, -hang - 0.6f, 0));
            }
            if (stage < 9) { var p = V(9.6f, 0, -4.6f); Stock(w, X, Hither, p + Y * g(p), Mathf.Min(3, stage / 2), seed); }
        }
    }
}
