// What grows up a house (sketched in tools/blender_sketch/houselook.py): a climbing rose from the ground beside a corner, its
// stem forking, leaves thick over it, round the windows and doors, as high as the wall goes. Which corners have one, and
// how it grows, follows from the place in the lot, so a lot looks the same in every game. A floor's walls mesh has the
// part of it on that floor (floors are hidden one by one).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building.Model;
using static Hearthwick.Building.BuildingDims;

namespace Hearthwick.Building
{
    public static partial class BuildingMesher
    {
        internal static readonly Color[] RoseC = { Palette.Hex("#f3a0b4"), Palette.Hex("#fbe9e2"), Palette.Hex("#e0546a") };
        static readonly Color Bark = Palette.Hex("#7a5a3c"), Frosted = Palette.Hex("#8fa39a");

        /// <summary>The climbers of a lot on one floor of it.</summary>
        static void Climbers(MeshBuilder b, LotModel m, int level, bool snow)
        {
            for (int vz = 0; vz <= m.D; vz++)
                for (int vx = 0; vx <= m.W; vx++)
                {
                    int seed = vx * 131 + vz * 977 + m.W * 17 + m.D * 29;
                    if (H(seed, 1) > 0.3f) continue;
                    // a corner of the ground floor sticking out: up one of its two walls
                    int rooms = 0, ox = 0, oz = 0;
                    for (int dz = -1; dz <= 0; dz++)
                        for (int dx = -1; dx <= 0; dx++)
                            if (m.RoomAt(0, vx + dx, vz + dz) != 0) { rooms++; ox = dx; oz = dz; }
                    if (rooms != 1) continue;
                    bool vert = H(seed, 2) < 0.5f;
                    int way = vert ? (oz < 0 ? -1 : 1) : ox < 0 ? -1 : 1;    // (along the wall, away from the corner)
                    Edge At(int i, int l) => vert ? new Edge(l, vx, way < 0 ? vz - 1 - i : vz + i, true) : new Edge(l, way < 0 ? vx - 1 - i : vx + i, vz, false);
                    bool Bare(Edge e) => OutsideWall(m, e) && m.Rooms.GetValueOrDefault(m.Sides(e).A != 0 ? m.Sides(e).A : m.Sides(e).B) is { } r && !Styles.IsSeaWall(r.WallStyle) && r.WallStyle != Styles.SnowWall;
                    if (!Bare(At(0, 0)) || m.Openings.TryGetValue(At(0, 0), out var first) && first.Kind == "door") continue;
                    int top = 0;
                    while (top + 1 < LotModel.MaxLevels && Bare(At(0, top + 1))) top++;
                    if (level > top) continue;
                    var outN = vert ? new Vector3(ox < 0 ? 1 : -1, 0, 0) : new Vector3(0, 0, oz < 0 ? 1 : -1);
                    var along = vert ? new Vector3(0, 0, way) : new Vector3(way, 0, 0);
                    var foot = new Vector3(vx * T, 0, vz * T) + outN * (WallT * 0.5f);
                    bool timber = Styles.WallTimber(m.Rooms.GetValueOrDefault(m.RoomAt(0, vx + ox, vz + oz))?.WallStyle);
                    // (not over a window, a door or its hood, nor past the wall)
                    bool Clear(float s, float y)
                    {
                        if (s < 0.05f) return s > -0.1f;
                        int i = (int)(s / T), l = Math.Clamp((int)((y - Foundation) / StoryH), 0, LotModel.MaxLevels - 1);
                        var e = At(i, l);
                        if (!Bare(e)) return false;
                        float c = Mathf.Abs(s - (i + 0.5f) * T), f = y - FloorY(l);
                        if (!m.Openings.TryGetValue(e, out var op)) return !(l == 0 && m.Openings.TryGetValue(At(i + 1, 0), out var next) && next.Kind == "door" && (i + 1) * T - s < 0.25f && y > 1.6f);
                        return op.Kind != "door" && (c > 0.6f || f < 0.5f || f > 2.2f);
                    }
                    float yMax = FloorY(top + 1) - 0.25f;
                    Vine(b, s => (foot + along * s, along, outN), 0.32f + 0.3f * H(seed, 3), 0.02f + 0.05f * H(seed, 4), yMax * (0.7f + 0.3f * H(seed, 5)), seed, Clear,
                        level == 0 ? -1f : FloorY(level), level == top ? 99f : FloorY(level + 1), timber ? BeamOut : 0f, snow);
                }
        }

        /// <summary>A climber from the ground at s along a face, leaning by `lean` a step, up to y1; what of it lies between the heights
        /// lo and hi is drawn. clear(s, y): may it grow there? off: how far off the face it keeps (over the timbers).</summary>
        internal static void Vine(MeshBuilder b, Func<float, (Vector3 P, Vector3 U, Vector3 N)> at, float s0, float lean, float y1, int seed, Func<float, float, bool> clear, float lo, float hi, float off, bool snow)
        {
            UseToon(b);
            int k = 0;
            var rose = Pick(RoseC, H(seed, 77));
            void Shoot(float s, float y, float ds, float dy, float r, int steps, int sd)
            {
                var path = new List<Vector3>(); var rad = new List<float>();
                void Stem()
                {
                    if (path.Count > 1) b.Limb(path, rad, Bark, 4, seed: sd);
                    path.Clear(); rad.Clear();
                }
                for (int i = 0; i < steps; i++)
                {
                    if (y > y1 || !clear(s, y)) break;
                    var (p, u, n) = at(s);
                    if (y >= lo - 0.2f && y <= hi + 0.2f) { path.Add(p + Vector3.Up * y + n * (off + 0.04f + 0.03f * H(sd, i))); rad.Add(Mathf.Max(0.008f, r * (1f - 0.8f * i / steps))); }
                    else Stem();
                    int leaves = (int)((4f + 5f * H(sd, i + 50)) * (1f - 0.45f * Mathf.Pow(Mathf.Max(0f, y / y1), 2f)) * (snow ? 0.5f : 1f));
                    for (int j = 0; j < leaves; j++)
                    {
                        k++;
                        float a = Mathf.Tau * H(seed, k * 4), rr = 0.08f + 0.24f * H(seed, k * 4 + 1), ls = s + Mathf.Cos(a) * rr, ly = y + Mathf.Sin(a) * rr;
                        if (ly < 0.05f || ly < lo || ly >= hi || !clear(ls, ly)) continue;
                        var (q, u2, n2) = at(ls);
                        q += Vector3.Up * ly + n2 * (off + 0.05f + 0.1f * H(seed, k * 4 + 2));
                        if (!snow && y > 0.5f && H(seed, k * 4 + 3) < 0.15f) Blossom(b, q + n2 * 0.05f, (n2 + Vector3.Up * 0.35f).Normalized(), 0.09f, rose, k);
                        else
                        {
                            var c = Pick(LeafC, H(seed, k * 7));
                            LeafOn(b, q, u2 * Mathf.Cos(a + 1.3f) + Vector3.Up * (Mathf.Sin(a + 1.3f) - 0.5f), n2, 0.18f + 0.08f * H(seed, k), snow ? c.Lerp(Frosted, 0.5f) : c);
                        }
                    }
                    if (i is 3 or 6 or 9 && r > 0.02f) Shoot(s, y, ds + (H(sd, i) < 0.5f ? 0.2f : -0.2f), dy * 0.8f, r * 0.6f, steps - i, sd + i * 17 + 1);
                    s += ds + (H(sd, i + 100) - 0.5f) * 0.16f;
                    y += dy;
                }
                Stem();
            }
            Shoot(s0, -0.05f, lean, 0.3f, 0.045f, 18, seed);
        }
    }
}
