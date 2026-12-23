// What a cave's dripstone (Model/Dripstone.cs) looks like: melted, ringed like candle wax, every layer lapping over the one
// before with a scalloped lip, dark under it. Stalagmites with round tips, stalactites that run out in a point, columns with
// pipes down their sides, curtains in folds with bands of colour along the hem, flowstone that follows the rock it runs down,
// basins of still water behind a rim of stone, glow-worms on the ceiling. Sketched in tools/blender_sketch/cavelook.py.
//
// Everything is built in the world's own coordinates into the builders of its room (any thread). Solid builds the same shapes
// with fewer sides for the collision, so what one sees is what one bumps into.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.World;
using NV = System.Numerics.Vector3;
using Noise = Hearthwick.World.Noise;

namespace Hearthwick.Caves
{
    static class DripstoneMeshes
    {
        /// <summary>The colours of one cave's stone: a fresh lip, the body, the dark of a groove.</summary>
        public readonly record struct Tint(Color Light, Color Mid, Color Deep)
        {
            /// <summary>Where it grows out of the rock, and the lime on the rock round it.</summary>
            public Color Root => Deep.Lerp(Foot, 0.35f);
            public Tint To(Tint o, float t) => t <= 0f ? this : new(Light.Lerp(o.Light, t), Mid.Lerp(o.Mid, t), Deep.Lerp(o.Deep, t));
        }

        static Color C(string h) => Palette.Hex(h);
        static readonly Tint Frost = new(C("#e9f5f8"), C("#b4d3dc"), C("#7598ab"));
        /// <summary>Ivory, rose, honey, a pale green: every cave has its own.</summary>
        static readonly Tint[] Tints =
        {
            new(C("#e4d6bd"), C("#c2a985"), C("#8d6d51")), new(C("#e6cdc0"), C("#c69a87"), C("#8d6258")),
            new(C("#e6d0a2"), C("#c59c61"), C("#895d38")), new(C("#d2dac6"), C("#a1b197"), C("#657869")),
        };
        static readonly Color Foot = new(0.36f, 0.35f, 0.38f), WaterRim = C("#a4ded3"), WaterMid = C("#2b95a2"), WaterDeep = C("#1a6c80"), Under = C("#2f8f97");

        public static Tint Of(Cave c) => Tints[(c.Seed & 0x7fffffff) / 7 % Tints.Length];

        static float H(int a, int b) => Faceted.H(a, b);
        static float Exp(float x) => MathF.Exp(-MathF.Max(0f, x));

        /// <summary>A layer's rows: how far up it, and how much of its lip it has: tucked in under the lip, the lip, its belly, and
        /// where the next one hangs over it. With plain shapes only the lip and the belly.</summary>
        static readonly (float F, float Lip)[] Rows = { (0f, -0.55f), (0.1f, 0.75f), (0.24f, 1f), (0.62f, 0.25f) }, Few = { (0.12f, 0.7f), (0.7f, 0.1f) };

        /// <summary>One piece. plain: fewer sides and rows (the collision, and Lowest).</summary>
        public static void Build(Cave c, Drip d, Tint own, MeshBuilder stone, MeshBuilder water, MeshBuilder worms, bool plain)
        {
            var t = own.To(Frost, d.Ice * 0.85f);
            var at = new Vector3(d.At.X, d.Y, d.At.Z);
            switch (d.Kind)
            {
                case DripKind.Stalagmite: Spire(stone, at, d.H, d.R, t, d.Seed, false, plain); break;
                case DripKind.Stalactite: Spire(stone, at + Vector3.Up * Sunk(d), d.H + Sunk(d), d.R, t, d.Seed, true, plain); break;
                case DripKind.Column: Column(stone, at + Vector3.Down * 0.15f, d.H + 0.15f + Sunk(d), d.R, t, d.Seed, plain); break;
                case DripKind.Curtain: Curtain(stone, c, d, t, plain); break;
                case DripKind.Flow: Flow(stone, c, d, t, plain); break;
                case DripKind.Basin: Basin(stone, water, at, d.R, d.H, t, d.Seed, plain); break;
                case DripKind.Boulder: Boulder(stone, at, d); break;
                case DripKind.Scree: if (!plain) Scree(stone, c, d); break;
                case DripKind.Worms: if (worms != null) Worms(worms, c, d); break;
            }
        }

        /// <summary>How far what hangs goes up into the rock: the ceiling is neither level nor quite where the field has it.</summary>
        static float Sunk(Drip d) => 0.2f + 0.7f * d.R;

        /// <summary>What one bumps into: whatever is Solid, and the flowstone.</summary>
        public static void Solid(Cave c, MeshBuilder b)
        {
            foreach (var d in c.Dripstone.All) if (d.Solid || d.Kind == DripKind.Flow) Build(c, d, Tints[0], b, null, null, true);
        }

        /// <summary>The heights of n layers' lips over h metres, root to tip, uneven.</summary>
        static float[] Layers(float h, int n, int seed)
        {
            var y = new float[n + 1];
            float sum = 0f;
            for (int i = 0; i < n; i++) y[i + 1] = sum += 0.7f + 0.6f * H(seed, 40 + i);
            for (int i = 1; i <= n; i++) y[i] *= h / sum;
            return y;
        }

        static Color Rooted(Color c, Tint t, float y, float reach) => c.Lerp(t.Root, 0.85f * Exp(y / reach));

        /// <summary>A stalagmite on foot (down: a stalactite hanging from it), h long and r thick at its root.</summary>
        public static void Spire(MeshBuilder b, Vector3 foot, float h, float r, Tint t, int seed, bool down, bool plain)
        {
            bool small = r < 0.11f;
            var rows = plain || small ? Few : Rows;
            int lobes = r < 0.2f ? 3 : 3 + (int)(H(seed, 3) * 2.99f), seg = plain ? 7 : small ? 6 : r < 0.2f ? 9 : r < 0.3f ? 12 : 16;
            int n = Math.Clamp((int)MathF.Round(h / (0.2f + 0.3f * r) * (down ? 0.62f : 1f)), 2, plain ? 5 : small ? 3 : 10);
            float ph = H(seed, 1) * 6.28f, fat = H(seed, 2), lx = (H(seed, 4) - 0.5f) * 0.16f * h, lz = (H(seed, 5) - 0.5f) * 0.16f * h;
            var ys = Layers(h, n, seed);
            float Body(float k) => down ? 0.62f * MathF.Pow(1f - k, 2.4f) + 0.38f * MathF.Pow(1f - k, 0.75f)
                : (0.3f + 0.2f * fat) * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(MathF.Max(0f, (k - 0.8f) / 0.2f), 2.6f))) + (0.7f - 0.2f * fat) * MathF.Pow(1f - k, 1f + 0.9f * fat);
            int R = n * rows.Length + (down ? 1 : 2);
            var g = new Vector3[R, seg];
            var y0 = new float[R]; var f0 = new float[R]; var k0 = new int[R];
            int i = 0;
            for (int k = 0; k < n; k++)
            {
                float jit = 0.93f + 0.14f * H(seed, 60 + k), sp = H(seed, 80 + k) * 6.28f, hk = ys[k + 1] - ys[k];
                foreach (var (f, lip) in rows)
                {
                    y0[i] = ys[k] + f * hk; f0[i] = f; k0[i] = k;
                    for (int j = 0; j < seg; j++)
                    {
                        float a = Mathf.Tau * j / seg;
                        // (the lip runs down in drops)
                        float drop = k == 0 && !down ? 0f : MathF.Pow(0.5f + 0.5f * MathF.Sin(a * lobes + sp), 1.5f) * (1f - f) * 0.34f * hk;
                        float y = y0[i] + (down ? drop : -drop), q = Math.Clamp(y / h, 0f, 1f);
                        float rr = r * Body(q) * (jit + (down ? 0.08f : 0.105f) * lip * (1f - 0.3f * q)) + r * (down ? 0.35f : 0.55f) * Exp(y / (0.09f + 0.28f * r));
                        rr *= 1f + 0.05f * MathF.Sin(a * 2f + ph + y) + 0.03f * MathF.Sin(a * lobes + sp);
                        if (!down && i == 0) y = -0.06f - 0.2f * r;
                        g[i, j] = foot + new Vector3(MathF.Sin(a) * rr + (down ? 0f : lx * q * q), down ? -y : y, -MathF.Cos(a) * rr + (down ? 0f : lz * q * q));
                    }
                    i++;
                }
            }
            var tip = foot + (down ? new Vector3(0, -h, 0) : new Vector3(lx, h, lz));
            if (!down)
            {
                for (int j = 0; j < seg; j++) { float a = Mathf.Tau * j / seg; g[i, j] = tip + new Vector3(MathF.Sin(a) * r * 0.2f, -0.03f * h, -MathF.Cos(a) * r * 0.2f); }
                y0[i] = 0.97f * h; f0[i] = 0.6f; k0[i++] = n;
            }
            for (int j = 0; j < seg; j++) g[i, j] = tip;
            y0[i] = h; f0[i] = 0.6f; k0[i] = n;
            Color At(int ri, int j)
            {
                float q = y0[ri] / h, f = f0[ri], a = Mathf.Tau * j / seg;
                var c = t.Mid.Lerp(t.Light, 0.3f + 0.3f * q + 0.4f * H(seed, 100 + k0[ri]));
                if (f == 0f) c = c.Lerp(t.Deep.Darkened(0.25f), 0.8f);
                else if (f < 0.3f) c = c.Lerp(t.Light, 0.55f);
                c = c.Lerp(t.Deep, 0.3f * (0.5f + 0.5f * MathF.Sin(a * 3f + ph * 3f)) * (1f - q));
                // (what is in the rock counts for nothing)
                return Rooted(c, t, down ? y0[ri] - 0.2f - 0.7f * r : y0[ri], 0.14f + 0.4f * r);
            }
            b.Grid(g, t.Mid, wrapU: true, colorAt: At, inside: (ri, j) => new Vector3(tip.X, 0f, tip.Z).Lerp(new Vector3(foot.X, 0f, foot.Z), 1f - y0[ri] / h * (y0[ri] / h)) + new Vector3(0f, foot.Y + (down ? -1f : 1f) * y0[ri] * 0.96f, 0f));
        }

        /// <summary>A column, from its foot up h metres: fat at both ends, a waist, pipes down its sides.</summary>
        static void Column(MeshBuilder b, Vector3 foot, float h, float r, Tint t, int seed, bool plain)
        {
            var rows = plain ? Few : Rows;
            int seg = plain ? 9 : r < 0.24f ? 15 : 21, pipes = seg / 3, n = Math.Max(plain ? 2 : 3, (int)MathF.Round(h / (plain ? 1.4f : 0.85f)));
            float ph = H(seed, 1) * 6.28f, waist = 0.45f + 0.12f * H(seed, 2);
            var ys = Layers(h, n, seed);
            int R = n * rows.Length + 1;
            var g = new Vector3[R, seg];
            var y0 = new float[R]; var f0 = new float[R]; var k0 = new int[R];
            Vector3 Mid(float y) { float q = y / h; return foot + new Vector3(MathF.Sin(q * 4f + ph) * 0.1f * r, y, MathF.Cos(q * 3f + ph) * 0.1f * r); }
            float PipeAt(float a, int k) => plain ? 0.75f : MathF.Pow(MathF.Abs(MathF.Sin(a * pipes * 0.5f + 0.25f * MathF.Sin(k + ph))), 0.6f);
            int i = 0;
            for (int k = 0; k <= n; k++)
                foreach (var (f, lip) in k < n ? rows : new[] { (0.6f, 0f) })
                {
                    float hk = k < n ? ys[k + 1] - ys[k] : 0f, jit = 0.95f + 0.1f * H(seed, 60 + k);
                    y0[i] = ys[k] + f * hk; f0[i] = f; k0[i] = k;
                    for (int j = 0; j < seg; j++)
                    {
                        float a = Mathf.Tau * j / seg, pipe = PipeAt(a, k), y = y0[i] - (k > 0 && k < n ? pipe * 0.3f * hk * (1f - f) : 0f), q = Math.Clamp(y / h, 0f, 1f);
                        float w = 0.45f + 0.55f * MathF.Pow(MathF.Abs((q - waist) / (q < waist ? waist : 1f - waist)), 1.8f);
                        float rr = r * (w * (0.8f + 0.27f * pipe) * jit + 0.075f * lip) + r * 0.55f * (Exp(y / 0.2f) + Exp((h - y) / 0.35f));
                        rr *= 1f + 0.07f * MathF.Sin(a * 2f + ph + y * 0.7f);
                        g[i, j] = Mid(y) + new Vector3(MathF.Sin(a) * rr, 0f, -MathF.Cos(a) * rr);
                    }
                    i++;
                }
            Color At(int ri, int j)
            {
                float f = f0[ri], pipe = PipeAt(Mathf.Tau * j / seg, k0[ri]);
                var c = t.Deep.Lerp(t.Mid.Lerp(t.Light, 0.35f + 0.5f * H(seed, 100 + k0[ri])), 0.35f + 0.65f * pipe);
                if (f == 0f) c = c.Lerp(t.Deep.Darkened(0.2f), 0.7f);
                else if (f < 0.3f) c = c.Lerp(t.Light, 0.4f);
                return Rooted(Rooted(c, t, y0[ri] - 0.15f, 0.3f), t, h - y0[ri] - 0.2f - 0.7f * r, 0.5f);
            }
            b.Grid(g, t.Mid, wrapU: true, colorAt: At, inside: (ri, j) => Mid(y0[ri]));
        }

        /// <summary>A curtain along a crack of the ceiling, in folds that open downwards.</summary>
        static void Curtain(MeshBuilder b, Cave c, Drip d, Tint t, bool plain)
        {
            int n = plain ? 9 : 19, m = plain ? 4 : 8;
            float ph = d.Seed % 628 * 0.01f;
            var way = new P2(MathF.Cos(d.Turn), MathF.Sin(d.Turn));
            var top = new Vector3[n];
            for (int j = 0; j < n; j++)
            {
                float s = j / (n - 1f), u = (s * 2f - 1f) * d.R;
                var p = d.At + way * u + way.Right * (0.16f * MathF.Sin(s * 5f + ph));
                float up = c.Cast(new NV(p.X, d.Y - 0.7f, p.Z), NV.UnitY, 5f);
                top[j] = new Vector3(p.X, c.Air(p.X, d.Y - 0.7f, p.Z) >= 0f ? d.Y - 0.7f : d.Y - 0.7f + MathF.Min(up, 2f), p.Z);
            }
            float Hem(int j) { float s = j / (n - 1f); return d.H * (0.25f + 0.75f * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Min(1f, s * 1.05f + 0.03f))), 0.7f)) * (0.72f + 0.28f * MathF.Pow(MathF.Abs(MathF.Sin(s * 11f + ph)), 0.6f)); }
            for (int side = -1; side <= 1; side += 2)
            {
                var g = new Vector3[m + 1, n];
                for (int j = 0; j < n; j++)
                {
                    var run = (top[Math.Min(n - 1, j + 1)] - top[Math.Max(0, j - 1)]) * new Vector3(1f, 0f, 1f);
                    var nn = new Vector3(-run.Z, 0f, run.X).Normalized();
                    for (int i = 0; i <= m; i++)
                    {
                        float v = i / (float)m;
                        g[i, j] = top[j] + Vector3.Up * (0.16f - (Hem(j) + 0.16f) * v) + nn * (MathF.Sin(j / (n - 1f) * 19f + ph) * 0.17f * MathF.Pow(v, 0.8f) + side * 0.1f * (1f - 0.8f * v));
                    }
                }
                int sd = side;
                b.Grid(g, t.Mid, colorAt: (i, j) => t.Mid.Lerp(t.Light, 0.6f).Lerp(t.Deep, !plain && (i == m - 1 || i == m - 3) ? 0.75f : 0.12f * (j % 2)).Lerp(t.Root, 0.85f * (1f - MathF.Min(1f, i / 3f))),
                    inside: (i, j) =>
                    {
                        var run = (top[Math.Min(n - 1, j + 1)] - top[Math.Max(0, j - 1)]) * new Vector3(1f, 0f, 1f);
                        return g[i, j] - new Vector3(-run.Z, 0f, run.X).Normalized() * sd;
                    });
            }
        }

        /// <summary>Flowstone down a wall: it swells out of the rock in pipes and terraces, wider and thicker going down, and runs out
        /// into the rock at its edges.</summary>
        static void Flow(MeshBuilder b, Cave c, Drip d, Tint t, bool plain)
        {
            var rows = plain ? Few : Rows;
            var room = c.Rooms[d.Room];
            int n = plain ? 8 : 24, T = Math.Max(3, (int)MathF.Round(d.H / 0.75f)), pipes = 3 + d.Seed % 2;
            float ph = H(d.Seed, 1) * 6.28f, thick = 0.5f, from = room.Floor + 1.4f;
            var ys = Layers(d.H, T, d.Seed);
            int R = T * rows.Length;
            var g = new Vector3[R, n + 1]; var into = new Vector3[R, n + 1];
            var pipe = new float[R, n + 1]; var edge = new float[n + 1]; var f0 = new float[R];
            int i = 0;
            for (int k = T - 1; k >= 0; k--)
                for (int q = rows.Length - 1; q >= 0; q--)
                {
                    var (f, lip) = rows[q];
                    float hk = ys[k + 1] - ys[k], v = 1f - (ys[k] + f * hk) / d.H, push = 0.12f * H(d.Seed, 60 + k);
                    f0[i] = f;
                    for (int j = 0; j <= n; j++)
                    {
                        float u = j / (float)n * 2f - 1f, p = pipe[i, j] = MathF.Pow(MathF.Abs(MathF.Sin(u * pipes * 1.57f + ph)), 0.6f);
                        edge[j] = MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(u), 2.4f));
                        float y = d.Y + ys[k] + f * hk - (k > 0 ? p * 0.35f * hk * (1f - f) : 0f), a = d.Turn + u * d.R * (0.5f + 0.52f * v);
                        // (from a little over the floor in the room's middle, up or down along the way to the height it is wanted at)
                        var dir = new NV(MathF.Cos(a), 0f, MathF.Sin(a));
                        float yy = MathF.Max(y, d.Y + 0.25f), cy = Math.Clamp(yy, room.Floor + 0.5f, room.Floor + room.Height * 0.7f);
                        var org = new NV(room.At.X, cy, room.At.Z);
                        var to = NV.Normalize(dir * MathF.Max(2f, room.RimToward(new P2(dir.X, dir.Z))) + new NV(0f, yy - cy, 0f));
                        var hit = org + to * c.Cast(org, to, 26f);
                        float th = thick * edge[j] * (0.3f + 0.4f * p + 0.55f * v * v + push + 0.24f * lip) * Noise.Smooth(0f, 0.35f, v) - 0.34f * (1f - edge[j]) - 0.22f * (1f - Noise.Smooth(0f, 0.08f, v));
                        into[i, j] = new Vector3(-dir.X, 0f, -dir.Z);
                        g[i, j] = new Vector3(hit.X, MathF.Max(y, d.Y - 0.06f), hit.Z) + into[i, j] * th;
                    }
                    i++;
                }
            Color At(int ri, int j)
            {
                float f = f0[ri], p = pipe[ri, j];
                var col = t.Mid.Lerp(t.Light, 0.35f + 0.4f * p);
                col = col.Lerp(t.Deep.Darkened(f == 0f ? 0.2f : 0f), f == 0f ? 0.75f : 0.55f * (1f - p) * (1f - p));
                if (f > 0f && f < 0.3f) col = col.Lerp(t.Light, 0.5f);
                return Foot.Lerp(col, Noise.Smooth(0f, 0.3f, edge[j]));
            }
            b.Grid(g, t.Mid, colorAt: At, inside: (ri, j) => g[ri, j] - into[ri, j]);
        }

        /// <summary>A basin of still water behind a rim of stone with a scalloped edge.</summary>
        static void Basin(MeshBuilder b, MeshBuilder water, Vector3 at, float r, float h, Tint t, int seed, bool plain)
        {
            int seg = plain ? 14 : 30;
            float ph = H(seed, 1) * 6.28f;
            float Lobe(float a) => 1f + 0.13f * MathF.Sin(a * 2f + ph) + 0.07f * MathF.Sin(a * 5f + ph * 2f) + 0.03f * MathF.Sin(a * 11f + ph);
            (float K, float Y)[] prof = { (1.1f + 0.35f * h / r, -0.06f), (1f + 0.22f * h / r, h * 0.35f), (1.03f + 0.05f * h / r, h * 0.8f), (1f, h), (0.95f, h * 0.98f), (0.9f, h * 0.75f), (0.8f, h * 0.45f), (0f, h * 0.4f) };
            var g = new Vector3[prof.Length, seg];
            for (int i = 0; i < prof.Length; i++)
                for (int j = 0; j < seg; j++)
                {
                    float a = Mathf.Tau * j / seg, k = r * prof[i].K * Lobe(a) * (i < 3 ? 1f + 0.02f * MathF.Sin(a * 23f) : 1f);
                    g[i, j] = at + new Vector3(MathF.Sin(a) * k, prof[i].Y, -MathF.Cos(a) * k);
                }
            Color[] c = { t.Deep.Lerp(Foot, 0.4f), t.Mid, t.Mid, t.Light, t.Light, t.Mid.Lerp(Under, 0.5f), Under, WaterDeep };
            // (seen from outside and from above: from under the rim's middle)
            b.Grid(g, t.Mid, wrapU: true, colorAt: (i, j) => i is 1 or 2 && j % 2 == 0 ? c[i].Lerp(t.Deep, 0.35f) : c[i], inside: (i, j) => i < 4 ? new Vector3(at.X, g[i, j].Y - 0.1f, at.Z) : g[i, j] + Vector3.Down * 0.3f + (g[i, j] - at) * 0.2f);
            if (water == null) return;
            float[] ks = { 0f, 0.5f, 0.85f, 0.97f };
            Color[] wc = { WaterDeep, WaterMid, C("#58bdbb"), WaterRim };
            var w = new Vector3[ks.Length, seg];
            for (int i = 0; i < ks.Length; i++)
                for (int j = 0; j < seg; j++) { float a = Mathf.Tau * j / seg, k = r * ks[i] * 0.95f * Lobe(a); w[i, j] = at + new Vector3(MathF.Sin(a) * k, h * 0.86f, -MathF.Cos(a) * k); }
            water.Grid(w, WaterMid, wrapU: true, colorAt: (i, j) => wc[i], inside: (i, j) => w[i, j] + Vector3.Down);
        }

        static readonly Color Stone = C("#7d808b"), StoneDark = C("#61646f"), Rime = C("#dfe8ef");

        /// <summary>A rock come down from the ceiling: a flat-sided lump, frosted on top near the mouth.</summary>
        static void Boulder(MeshBuilder b, Vector3 at, Drip d)
        {
            var c = Stone.Lerp(StoneDark, H(d.Seed, 1));
            using (b.Of(Finish.Stone))
                b.Lump(at + Vector3.Up * d.H * 0.42f, new Vector3(d.R * 1.02f, d.H * 0.72f, d.R * (0.78f + 0.2f * H(d.Seed, 2))), c, d.Seed & 0xffff, 1, 0.24f, 0.12f, 0.14f,
                    d.Ice > 0.2f ? n => n.Y > 0.55f ? c.Lerp(Rime, d.Ice) : c : null, 0.35f);
        }

        /// <summary>Broken bits of stone strewn over the floor.</summary>
        static void Scree(MeshBuilder b, Cave c, Drip d)
        {
            int n = (int)(d.R * (Fittings.Rich ? 14f : 6f));
            using (b.Of(Finish.Stone))
                for (int i = 0; i < n; i++)
                {
                    float a = H(d.Seed, i) * Mathf.Tau, f = MathF.Sqrt(H(d.Seed, 50 + i)) * d.R, s = 0.025f + 0.085f * MathF.Pow(H(d.Seed, 90 + i), 2.2f);
                    var p = d.At + new P2(MathF.Cos(a), MathF.Sin(a)) * f;
                    float y = c.FloorAt(p.X, p.Z, d.Y);
                    if (float.IsNaN(y) || MathF.Abs(y - d.Y) > 0.6f) continue;
                    b.Lump(new Vector3(p.X, y + s * 0.3f, p.Z), new Vector3(s, s * 0.6f, s * (0.7f + 0.4f * H(d.Seed, 130 + i))), Stone.Lerp(StoneDark, H(d.Seed, 170 + i)).Lerp(Rime, 0.5f * d.Ice), (d.Seed & 0xffff) + i, 0, 0.25f, 0.05f);
                }
        }

        /// <summary>Glow-worms: a sky of little lights on the ceiling, in drifts, each on a thread.</summary>
        static void Worms(MeshBuilder b, Cave c, Drip d)
        {
            var rnd = new Random(d.Seed);
            var room = c.Rooms[d.Room];
            float R() => (float)rnd.NextDouble();
            int most = Fittings.Rich ? 170 : 80;
            for (int i = 0; i < most * 3 && most > 0; i++)
            {
                float a = R() * Mathf.Tau, f = MathF.Sqrt(R()) * 0.88f;
                var p = room.World(MathF.Cos(a) * room.RU * f, MathF.Sin(a) * room.RV * f);
                if (Cave.Value3(p.X / 1.9f, 0.5f, p.Z / 1.9f, d.Seed) < 0.35f + 0.35f * R()) continue;
                var org = new NV(p.X, room.Floor + 1.6f, p.Z);
                float up = c.Air(org.X, org.Y, org.Z) < 0f ? c.Cast(org, NV.UnitY, 12f) : 12f;
                if (up >= 12f || up < 1.2f) continue;
                float s = 0.014f + 0.016f * R(), len = 0.08f + 0.16f * R();
                var at = new Vector3(p.X, org.Y + up - len, p.Z);
                var col = C("#8ff6e4").Lerp(C("#8fd0ff"), R());
                b.Cylinder(at + Vector3.Up * s, at + Vector3.Up * (len + 0.1f), 0.0025f, 0.0025f, col.Darkened(0.65f), 3, false, false);
                b.Cylinder(at, at + Vector3.Up * s * 1.5f, s, 0f, col, 4, false, false, smooth: false);
                b.Cylinder(at - Vector3.Up * s * 1.5f, at, 0f, s, col, 4, false, false, smooth: false);
                most--;
            }
        }
    }
}
