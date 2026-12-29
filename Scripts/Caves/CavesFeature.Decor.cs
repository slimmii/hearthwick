// What is in the caves: their dripstone (laid out by Model/Dripstone.cs, built by DripstoneMeshes.cs), glowing crystals at the
// walls' foot (each cluster with its light), the frozen pools, the polar bears' den, the crystals on the chasms' pillars and
// down in their pits, icicles and drifts at the mouths. The icicles and the drifts are worked out with the cave, the rest when
// somebody comes near (CavesFeature.Fill.cs), all of it off the main thread.
//
// The materials: rock (Shaders/cave.gdshader), dripstone (toon, its finish wet: it glistens in the lantern), still water,
// crystals (Shaders/crystal.gdshader), glow-worms (they shine of themselves). Made on the main thread first (Materials).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.Caves
{
    public sealed partial class CavesFeature
    {
        static ShaderMaterial rockMat, stoneMat, waterMat, crystalMat, wormMat;
        static readonly Color[] Glows = { C("#86dcff"), C("#7cf2d6"), C("#c0a4ff") };

        static void Materials()
        {
            if (rockMat != null) return;
            rockMat = new ShaderMaterial { Shader = Mat.Surface("res://Shaders/cave.gdshader") };
            rockMat.SetShaderParameter(Names.Of("noise_tex"), ProcTex.Get("noise"));
            crystalMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/crystal.gdshader") };
            static ShaderMaterial Toon(float rim, Color emission)
            {
                var m = new ShaderMaterial { Shader = Mat.ToonShader };
                m.SetShaderParameter(Names.Of("detail_tex"), ProcTex.Detail);
                m.SetShaderParameter(Names.Of("rim"), rim);
                m.SetShaderParameter(Names.Of("emission"), emission);
                return m;
            }
            stoneMat = Toon(0.3f, Colors.Black);
            waterMat = Toon(0.6f, new Color(0.02f, 0.075f, 0.085f));
            wormMat = Toon(0f, new Color(0.45f, 0.95f, 0.85f));
        }

        /// <summary>Where the wall begins going out from a room's middle along a direction, at a height over the floor.</summary>
        static P2 WallToward(Cave c, CaveRoom r, P2 d, float up)
        {
            float t = c.Cast(new(r.At.X, r.Floor + up, r.At.Z), new(d.X, 0f, d.Z), MathF.Max(r.RU, r.RV) + 4f);
            return r.At + d * MathF.Max(0f, t - 0.15f);
        }

        static Vector3 V(P2 p, float y) => new(p.X, y, p.Z);

        /// <summary>What stands in a cave. deep: all but what is at its mouth; else that, and what one bumps into, which are always there.
        /// (The dice fall the same either way, so it is the same cave every time.)</summary>
        static void Decor(Made m, bool deep)
        {
            var c = m.Cave;
            var rnd = new Random(c.Seed + 77);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            bool plain = !Fittings.Rich;
            // (what is as large as a room is shaded by hand, in its colours: no creases worked out over the whole of it)
            MeshBuilder New(ShaderMaterial mat, Finish f = Finish.Auto)
            {
                var b = MeshBuilder.Lent(mat);
                b.Shade = 0f; b.Coarse = 1; b.Finish = f;
                return b;
            }

            // the dripstone, a mesh a room (and one for each tunnel's side of it: with the room it leads to)
            var tint = DripstoneMeshes.Of(c);
            var stone = new MeshBuilder[c.Rooms.Count]; var water = new MeshBuilder[c.Rooms.Count]; var worms = new MeshBuilder[c.Rooms.Count];
            for (int i = 0; i < stone.Length; i++) { stone[i] = New(stoneMat, Finish.Wet); water[i] = New(waterMat, Finish.Gloss); worms[i] = New(wormMat, Finish.Plain); }
            if (deep) foreach (var d in c.Dripstone.All)
            {
                int k = d.Room >= 0 ? d.Room : Nearest(c, d.At);
                DripstoneMeshes.Build(c, d, tint, stone[k], water[k], worms[k], plain);
            }
            else
            {
                var solid = new MeshBuilder(stoneMat) { Shade = 0f, Coarse = 1, Bevel = 0f };
                DripstoneMeshes.Solid(c, solid);
                m.Solid = solid.Faces();
            }

            var glow = New(crystalMat);
            var rock = New(stoneMat, Finish.Stone);
            foreach (var r in c.Rooms)
            {
                // crystals: in the grottoes, now and then elsewhere; each cluster lights its corner
                int clusters = r.Kind switch
                {
                    RoomKind.Grotto => 2 + rnd.Next(2), RoomKind.Hoard => 2, RoomKind.Den => 1, RoomKind.Chasm => 0,
                    _ => rnd.NextDouble() < 0.45 ? 1 : 0,
                };
                for (int i = 0, tries = 0; i < clusters && tries < 24; tries++)
                {
                    float a = R(0f, MathF.Tau);
                    var d = new P2(MathF.Cos(a), MathF.Sin(a));
                    var at = WallToward(c, r, d, 0.5f) - d * 0.35f;
                    float floor = c.FloorAt(at.X, at.Z, r.Floor);
                    // (not in a tunnel's mouth, nor behind the dripstone)
                    if (float.IsNaN(floor) || tries < 18 && (c.Dripstone.FromLanes(at) < 1.5f || c.Dripstone.Blocks(at.X, at.Z, 0.35f) || c.Dripstone.All.Any(q => q.Kind == DripKind.Flow && (q.At - at).Length < 1.7f))) continue;
                    var col = Glows[rnd.Next(Glows.Length)];
                    Crystals(glow, V(at, floor - 0.1f), d * -1f, rnd, col, R(1f, 1.35f), rock);
                    m.Lights.Add(("CrystalLight", col, 1.6f, 9f, 1.3f, V(at - d * 0.9f, floor + 1.1f)));
                    i++;
                }
                if (r.Pit != null) ChasmDecor(m, r, rnd, glow, rock);
                float mid = c.FloorAt(r.At.X, r.At.Z, r.Floor);
                if (float.IsNaN(mid)) continue;
                // beyond a chasm: a great cluster of crystals in the middle, the prize for getting across
                if (r.Kind == RoomKind.Hoard)
                {
                    var col = Glows[rnd.Next(Glows.Length)];
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * MathF.Tau / 3f + R(-0.3f, 0.3f);
                        var d = new P2(MathF.Cos(a), MathF.Sin(a));
                        Crystals(glow, V(r.At + d * 0.35f, mid - 0.1f), d, rnd, col, 1.6f, i == 0 ? rock : null);
                    }
                    m.Lights.Add(("HoardLight", col, 2.4f, 10f, 1.2f, V(r.At, mid + 2.6f)));
                }
                if (r.Kind == RoomKind.Pool) Pool(water[r.Index], stone[r.Index], c, r, mid + 0.05f, tint, rnd);
                // the den: a hollow of packed snow, and what is left of their suppers
                if (r.Kind == RoomKind.Den)
                {
                    var snow = new MeshBuilder(stoneMat);
                    // (a low rim, lumps of it round the hollow they sleep in)
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * MathF.Tau / 16f + R(-0.1f, 0.1f), rr = R(2.2f, 2.5f);
                        var q = r.At + new P2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
                        float fy = c.FloorAt(q.X, q.Z, mid);
                        if (float.IsNaN(fy)) continue;
                        float along = R(0.5f, 0.65f);
                        var lump = new Vector3(along * MathF.Abs(MathF.Sin(a)) + 0.3f * MathF.Abs(MathF.Cos(a)), R(0.14f, 0.22f), along * MathF.Abs(MathF.Cos(a)) + 0.3f * MathF.Abs(MathF.Sin(a)));
                        snow.Lump(V(q, fy - 0.02f), lump, Snow.Darkened(R(0f, 0.08f)), rnd.Next(), 1, 0.15f);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float a = R(0f, MathF.Tau), rr = R(3.2f, 4.2f);
                        var q = r.At + new P2(MathF.Cos(a) * rr, MathF.Sin(a) * rr);
                        float fy = c.FloorAt(q.X, q.Z, mid);
                        if (!float.IsNaN(fy)) FishBones(snow, V(q, fy + 0.03f), R(0f, MathF.Tau));
                    }
                    m.Parts.Add(("Den", snow, false, DecorRange));
                }
            }
            // the mouth: icicles along its arch, drifts blown in on its floor
            var ice = New(stoneMat, Finish.Wet);
            var frost = new DripstoneMeshes.Tint(C("#eef8fb"), C("#c3dfe9"), C("#86b0c6"));
            for (int i = 0; i < 22; i++)
            {
                var q = c.Foot + c.Dir * R(0.4f, 3.4f) + c.Dir.Right * R(-2.1f, 2.1f);
                float up = c.Cast(new(q.X, c.MouthFloor + 1.5f, q.Z), System.Numerics.Vector3.UnitY, 8f), ceil = c.MouthFloor + 1.5f + up;
                if (up >= 8f || !c.Holds(q.X, ceil - 0.3f, q.Z, 0.5f)) continue;
                float s = R(0f, 1f);
                DripstoneMeshes.Spire(ice, V(q, ceil + 0.2f), 0.45f + 0.9f * s * s, 0.07f + 0.08f * s, frost, rnd.Next(1 << 20), true, plain);
            }
            var drifts = new MeshBuilder(stoneMat);
            for (int i = 0; i < 6; i++)
            {
                var q = c.Foot + c.Dir * R(0.5f, 7f) + c.Dir.Right * ((i % 2 == 0 ? -1f : 1f) * R(1.1f, 1.9f));
                float fy = c.FloorAt(q.X, q.Z, c.MouthFloor);
                if (float.IsNaN(fy)) continue;
                drifts.Lump(V(q, fy - 0.05f), new Vector3(R(0.5f, 0.9f), R(0.2f, 0.35f), R(0.5f, 0.9f)), Snow, rnd.Next(), 2, 0.07f, 0.8f);
            }
            m.Parts.Add(("Icicles", ice, true, Terrain.FarFrom));
            m.Parts.Add(("Drifts", drifts, true, Terrain.FarFrom));
            m.Parts.Add(("Rocks", rock, false, DecorRange));
            m.Parts.Add(("Crystals", glow, false, DecorRange));
            for (int i = 0; i < stone.Length; i++)
            {
                m.Parts.Add(("Dripstone" + i, stone[i], false, DecorRange));
                m.Parts.Add(("Water" + i, water[i], false, DecorRange));
                m.Parts.Add(("Worms" + i, worms[i], false, DecorRange));
            }
            foreach (var p in m.Parts) if (p.Mouth == deep) p.B.Release();
            m.Parts.RemoveAll(p => p.Mouth == deep);
            if (!deep) { m.Lights.Clear(); foreach (var p in m.Parts) p.B.Prepare(); }
        }

        static int Nearest(Cave c, P2 p)
        {
            int best = 0;
            for (int i = 1; i < c.Rooms.Count; i++) if ((c.Rooms[i].At - p).Length - c.Rooms[i].RU < (c.Rooms[best].At - p).Length - c.Rooms[best].RU) best = i;
            return best;
        }

        /// <summary>A cluster of crystals leaning out from a wall's foot, on a lump of the rock they grow from: six-sided prisms with
        /// slanting tips, a great one in the middle and small ones round it (`size` scales them).</summary>
        static void Crystals(MeshBuilder b, Vector3 at, P2 outward, Random rnd, Color col, float size = 1f, MeshBuilder rock = null)
        {
            float F() => (float)rnd.NextDouble();
            int n = 6 + rnd.Next(5);
            for (int i = 0; i < n; i++)
            {
                float lean = (i == 0 ? 0.12f : 0.3f) + F() * 0.6f, spin = (F() - 0.5f) * (i == 0 ? 0.6f : 2.6f);
                var d = new Vector3(outward.X, 0, outward.Z).Rotated(Vector3.Up, spin) * MathF.Sin(lean) + Vector3.Up * MathF.Cos(lean);
                float len = (i == 0 ? 1.1f + 0.5f * F() : 0.25f + 0.65f * F()) * size, r = 0.05f * size + len * 0.1f;
                var foot = at + new Vector3((F() - 0.5f) * 0.65f, 0, (F() - 0.5f) * 0.65f) * size * (i == 0 ? 0.3f : 1f);
                Prism(b, foot, d, len, r, col.Lightened(0.12f * F()).Lerp(C("#8fa8ff"), 0.2f * F()), F() * 6f);
            }
            rock?.Lump(at + Vector3.Up * 0.04f, new Vector3(0.6f, 0.24f, 0.6f) * size, Rock2, rnd.Next(1 << 16), 1, 0.25f, 0.15f);
        }
        static readonly Color Rock2 = C("#5d6070");

        /// <summary>One crystal: its foot dark, the light gathering toward the tip (Shaders/crystal.gdshader reads the alpha).</summary>
        static void Prism(MeshBuilder b, Vector3 foot, Vector3 d, float len, float r, Color c, float turn)
        {
            var x = (MathF.Abs(d.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(d).Normalized();
            var y = d.Cross(x);
            Color A(float a, float k) => new(c.R * k, c.G * k, c.B * k, a);
            var tip = foot + d * (len + r * 2.4f) + x * r * 0.25f;
            for (int j = 0; j < 6; j++)
            {
                Vector3 P(int q, float k) { float a = turn + q * Mathf.Tau / 6f; return (x * MathF.Cos(a) + y * MathF.Sin(a)) * r * k; }
                Vector3 a0 = foot + P(j, 0.82f), b0 = foot + P(j + 1, 0.82f), up = d * len, a1 = foot + up + P(j, 1f) + d * (0.5f * r * MathF.Sin(j * 2.1f + turn)), b1 = foot + up + P(j + 1, 1f) + d * (0.5f * r * MathF.Sin((j + 1) % 6 * 2.1f + turn));
                var n = (P(j, 1f) + P(j + 1, 1f)).Normalized();
                int v0 = b.Vert(a0, n, A(0f, 0.55f), default), v1 = b.Vert(b0, n, A(0f, 0.55f), default), v2 = b.Vert(b1, n, A(0.7f, 1f), default), v3 = b.Vert(a1, n, A(0.7f, 1f), default);
                b.Tri(v0, v1, v2); b.Tri(v0, v2, v3);
                var tn = (n + d * 0.6f).Normalized();
                b.Tri(b.Vert(a1, tn, A(0.75f, 1f), default), b.Vert(b1, tn, A(0.75f, 1f), default), b.Vert(tip, tn, A(1f, 1f), default));
            }
        }

        /// <summary>A chasm's own: a little cluster of crystals glowing on the side of every pillar just under its top (so
        /// the next footing is seen in the dark), and down at the bottom of the pit, far below, crystals and their cold
        /// light (so it is seen how deep it goes) among fallen rocks.</summary>
        static void ChasmDecor(Made m, CaveRoom r, Random rnd, MeshBuilder glow, MeshBuilder rock)
        {
            var c = m.Cave;
            var pit = r.Pit;
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var col = Glows[rnd.Next(Glows.Length)];
            var axis = new P2(r.AxisX, r.AxisZ);
            foreach (var q in pit.Pillars)
            {
                // (on the side away from the way across, so it does not stand in the way of the eye)
                var (_, v) = r.Local(q.X, q.Z);
                var out1 = (axis.Right * (v >= 0f ? 1f : -1f) + axis * R(-0.5f, 0.5f)).Normalized;
                // (its foot sunk in the rock)
                var foot = new P2(q.X, q.Z) + out1 * (q.R - 0.3f);
                Crystals(glow, new Vector3(foot.X, q.Top - 0.6f, foot.Z), out1, rnd, col, 0.42f);
            }
            float bottom = pit.Bottom + 0.1f;
            for (int i = 0; i < 4; i++)
            {
                var at = r.World(R(-pit.Half, pit.Half) * 0.7f, R(-0.4f, 0.4f) * r.RV);
                float fy = c.FloorAt(at.X, at.Z, bottom + 1f);
                if (float.IsNaN(fy)) continue;
                float a = R(0f, MathF.Tau);
                Crystals(glow, new Vector3(at.X, fy - 0.1f, at.Z), new P2(MathF.Cos(a), MathF.Sin(a)), rnd, col, 1.3f, rock);
            }
            // (and the stone that has dripped down there since: sharp ones, far below)
            for (int i = 0; i < 14; i++)
            {
                var at = r.World(R(-pit.Half, pit.Half), R(-0.6f, 0.6f) * r.RV);
                float fy = c.FloorAt(at.X, at.Z, bottom + 1f), s = R(0.6f, 1.6f);
                if (float.IsNaN(fy) || fy > pit.Bottom + 2.5f) continue;
                if (i % 3 == 0) rock.Lump(new Vector3(at.X, fy + s * 0.2f, at.Z), new Vector3(s, s * 0.6f, s * 0.9f) * 0.8f, Rock2, rnd.Next(1 << 16), 1, 0.2f);
                else DripstoneMeshes.Spire(rock, new Vector3(at.X, fy, at.Z), s, s * 0.2f, DripstoneMeshes.Of(c), rnd.Next(1 << 20), false, !Fittings.Rich);
            }
            // a cold light high over the middle, so the pillars' frosted tops stand out of the dark
            m.Lights.Add(("ChasmLight", col.Lerp(Colors.White, 0.5f), 1.3f, 14f, 0.9f, new Vector3(r.At.X, r.Floor + 4.2f, r.At.Z)));
            m.Lights.Add(("PitLight", col, 1.8f, 10f, 1.1f, new Vector3(r.At.X, bottom + 2.5f, r.At.Z)));
        }

        /// <summary>A frozen pool in the middle of a room, level with its floor (one walks over it): clear dark ice over deep water,
        /// white at the shore, long cracks across it, a low lip of dripstone round it.</summary>
        static void Pool(MeshBuilder b, MeshBuilder stone, Cave c, CaveRoom r, float y, DripstoneMeshes.Tint tint, Random rnd)
        {
            int n = Fittings.Rich ? 48 : 24;
            float ph = (float)rnd.NextDouble() * 6.28f;
            float Shore(float a) => 0.52f * (1f + 0.13f * MathF.Sin(a * 2f + ph) + 0.08f * MathF.Sin(a * 5f + ph * 2f) + 0.03f * MathF.Sin(a * 9f + ph));
            Vector3 At(float a, float k, float up) { var q = r.World(MathF.Cos(a) * r.RU * Shore(a) * k, MathF.Sin(a) * r.RV * Shore(a) * k); return V(q, y + up); }
            float[] ks = { 0f, 0.35f, 0.68f, 0.88f, 1f };
            Color[] cs = { C("#1d5f7c"), C("#266f8a"), C("#4793a8"), C("#8fc3d1"), C("#dcedf3") };
            var g = new Vector3[ks.Length, n];
            for (int i = 0; i < ks.Length; i++) for (int j = 0; j < n; j++) g[i, j] = At(j * MathF.Tau / n, ks[i], 0f);
            b.Grid(g, Ice, wrapU: true, colorAt: (i, j) => cs[i].Lerp(IceDeep, 0.25f * DripH(j, i)), inside: (i, j) => g[i, j] + Vector3.Down);
            // the cracks: white hairs that fork
            for (int k = 0; k < 7; k++)
            {
                float a = ph + k * 0.9f + (float)rnd.NextDouble() * 0.5f, f = 0.1f + 0.2f * (float)rnd.NextDouble();
                var p = At(a, f, 0.006f);
                for (int s = 0; s < 5; s++)
                {
                    a += ((float)rnd.NextDouble() - 0.5f) * 0.55f; f += 0.14f;
                    if (f > 0.93f) break;
                    var q = At(a, f, 0.006f);
                    var side = (q - p).Cross(Vector3.Up).Normalized() * (0.02f - 0.003f * s);
                    b.Quad(p - side, q - side * 0.7f, q + side * 0.7f, p + side, C("#c6e2ec"), Vector3.Up);
                    p = q;
                }
            }
            (float K, float Up)[] lip = { (0.97f, -0.02f), (0.995f, 0.05f), (1.03f, 0.06f), (1.1f, 0.01f), (1.18f, -0.12f) };
            var l = new Vector3[lip.Length, n];
            for (int i = 0; i < lip.Length; i++)
                for (int j = 0; j < n; j++)
                {
                    var q = At(j * MathF.Tau / n, lip[i].K, lip[i].Up);
                    float fy = c.FloorAt(q.X, q.Z, y);
                    l[i, j] = float.IsNaN(fy) || i < 1 ? q : new Vector3(q.X, MathF.Max(q.Y, fy + lip[i].Up), q.Z);
                }
            stone.Grid(l, tint.Mid, wrapU: true, colorAt: (i, j) => i is 1 or 2 ? tint.Light : tint.Mid.Lerp(Gravel, i == 4 ? 0.8f : 0.2f), inside: (i, j) => l[i, j] + Vector3.Down);
        }
        static float DripH(int a, int b) => Faceted.H(a, b);

        /// <summary>A fish's bones: a spine, ribs, a head.</summary>
        static void FishBones(MeshBuilder b, Vector3 at, float yaw)
        {
            var bone = C("#e8e2d2");
            var f = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); var s = new Vector3(f.Z, 0, -f.X);
            b.Cylinder(at - f * 0.2f, at + f * 0.2f, 0.012f, 0.012f, bone, 4, false, false);
            for (int i = -2; i <= 2; i++)
            {
                var p = at + f * (i * 0.06f);
                b.Cylinder(p, p + s * 0.07f + f * 0.02f, 0.008f, 0.004f, bone, 3, false, false);
                b.Cylinder(p, p - s * 0.07f + f * 0.02f, 0.008f, 0.004f, bone, 3, false, false);
            }
            b.Ellipsoid(at + f * 0.24f, new Vector3(0.04f, 0.03f, 0.05f), bone, 4, 6);
            b.Triangle(at - f * 0.2f, at - f * 0.29f + s * 0.06f, at - f * 0.29f - s * 0.06f, bone, Vector3.Up);
        }
    }
}
