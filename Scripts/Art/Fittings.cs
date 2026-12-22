// The smith's and the carver's stock (sketched in tools/blender_sketch/trainlook.py, cablelook.py and proplook.py): what
// makes a made thing look made, shared by the train, the cable car, boats, stalls and furniture: rivets, turned parts lying
// along an axis, bent pipes, painted lines and beading round a panel, the valley's arms on a shield, turned posts, arched
// brackets, scalloped valances, gathered curtains, lanterns, ropes. Fine work (rivets, thin lines) is left out where shapes
// are plain (GraphicsPreset.PlainShapes).
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.Art
{
    public static class Fittings
    {
        /// <summary>Fine work is made at all.</summary>
        public static readonly bool Rich = !World.GraphicsFeature.Started.PlainShapes;

        public static readonly Color Brass = Palette.Hex("#e3b54e"), Copper = Palette.Hex("#c9794a"), Steel = Palette.Hex("#b9bec7"), Iron = Palette.Hex("#4d4f57"), Cream = Palette.Hex("#f2e5c4");
        static readonly float[] Sides = { -1f, 1f };

        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A smooth line through the keys (Catmull-Rom), n pieces.</summary>
        public static Vector3[] Smooth(IReadOnlyList<Vector3> keys, int n)
        {
            var o = new Vector3[n + 1];
            int m = keys.Count;
            for (int k = 0; k <= n; k++)
            {
                float u = k / (float)n * (m - 1);
                int i = Math.Min((int)u, m - 2);
                o[k] = keys[i].CubicInterpolate(keys[i + 1], keys[Math.Max(i - 1, 0)], keys[Math.Min(i + 2, m - 1)], u - i);
            }
            return o;
        }

        static float[] Fill(float v, int n) { var a = new float[n]; Array.Fill(a, v); return a; }

        /// <summary>A turned part lying along z: its profile (radius, z).</summary>
        public static void TurnedZ(this MeshBuilder b, Vector3 c, IList<Vector2> prof, Color col, int seg = 20)
        {
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.Pi * 0.5f), c))) b.Lathe(Vector3.Zero, prof, col, seg);
        }

        /// <summary>A turned part lying along x: its profile (radius, x), outward along side (-1 or 1).</summary>
        public static void TurnedX(this MeshBuilder b, Vector3 c, float side, IList<Vector2> prof, Color col, int seg = 20)
        {
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, -side * Mathf.Pi * 0.5f), c))) b.Lathe(Vector3.Zero, prof, col, seg);
        }

        /// <summary>A rivet's or a bolt's low round head on a face that looks along n.</summary>
        public static void Rivet(this MeshBuilder b, Vector3 p, Vector3 n, float r, Color col)
        {
            if (!Rich) return;
            n = n.Normalized();
            var u = n.Cross(Mathf.Abs(n.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var v = n.Cross(u);
            Span<Vector3> ring = stackalloc Vector3[6];
            int first = -1, m = 6;
            for (int k = 0; k < m; k++)
            {
                float a = Mathf.Tau * k / m;
                var d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                int i = b.Vert(p + d * r, (d + n * 0.25f).Normalized(), col, Vector2.Zero);
                b.Vert(p + d * (r * 0.55f) + n * (r * 0.6f), (d * 0.5f + n).Normalized(), col, Vector2.Zero);
                if (first < 0) first = i;
            }
            for (int k = 0; k < m; k++) { int i = first + k * 2, j = first + (k + 1) % m * 2; b.Tri(i, j, j + 1); b.Tri(i, j + 1, i + 1); }
            for (int k = 1; k + 1 < m; k++) b.Tri(first + 1, first + k * 2 + 1, first + k * 2 + 3);
        }

        /// <summary>A bent pipe, a rail, a scroll: round, along a smooth line through the keys.</summary>
        public static void Pipe(this MeshBuilder b, IReadOnlyList<Vector3> keys, float r, Color col, int n = 10, int seg = 8, float tip = -1f)
        {
            if (!Rich) n = Math.Max(keys.Count - 1, n / 2);
            var rs = new float[n + 1];
            for (int i = 0; i <= n; i++) rs[i] = tip < 0f ? r : Mathf.Lerp(r, tip, i / (float)n);
            b.Sweep(Smooth(keys, n), rs, rs, col, Rich ? seg : Math.Min(seg, 5));
        }

        /// <summary>A flat frame on a face (a painted line, beading, a moulding): w by h outside, its strips t wide, d thick.</summary>
        public static void Border(this MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float w, float h, float t, float d, Color col)
        {
            var v = n.Cross(u); if (v.Y < 0f) v = -v;
            c += n * (d * 0.5f);
            b.Slab(c + v * (h * 0.5f - t * 0.5f), u, n, new Vector3(w, t, d), col, true);
            b.Slab(c - v * (h * 0.5f - t * 0.5f), u, n, new Vector3(w, t, d), col, true);
            foreach (float s in Sides) b.Slab(c + u * (s * (w * 0.5f - t * 0.5f)), u, n, new Vector3(t, h - 2f * t, d), col, true);
        }

        static readonly Vector2[] ShieldLine = { new(-0.5f, 0.55f), new(0, 0.6f), new(0.5f, 0.55f), new(0.5f, 0.05f), new(0.34f, -0.36f), new(0, -0.66f), new(-0.34f, -0.36f), new(-0.5f, 0.05f) };
        static readonly Vector2[] FlameLine = { new(0, 0.42f), new(0.13f, 0.16f), new(0.22f, -0.02f), new(0.18f, -0.24f), new(0, -0.33f), new(-0.18f, -0.24f), new(-0.22f, -0.02f), new(-0.1f, 0.06f) };

        /// <summary>The valley's arms, the flame of a hearth on a brass-rimmed shield, s high and as wide; u along the face, n out of it.</summary>
        public static void Arms(this MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float s, Color field)
        {
            var v = n.Cross(u); if (v.Y < 0f) v = -v;
            Span<Vector3> p = stackalloc Vector3[8];
            Span<Vector3> q = stackalloc Vector3[8];
            Vector3 At(Vector2 l, float k, float o) => c + (u * l.X + v * l.Y) * (s * k) + n * o;
            for (int i = 0; i < 8; i++) { p[i] = At(ShieldLine[i], 1f, 0.03f); q[i] = At(ShieldLine[i], 1.05f, 0f); }
            b.Fan(Brass, n, p);
            for (int i = 0; i < 8; i++) { int j = (i + 1) % 8; b.Fan(Brass.Darkened(0.12f), p[i] - c + p[j] - c, [q[i], q[j], p[j], p[i]]); }
            using (b.Of(Finish.Gloss))
            {
                for (int i = 0; i < 8; i++) p[i] = At(ShieldLine[i], 0.84f, 0.036f);
                b.Fan(field, n, p);
                for (int i = 0; i < 8; i++) p[i] = At(FlameLine[i], 1f, 0.041f);
                b.Fan(Palette.Hex("#e8742c"), n, p);
                for (int i = 0; i < 8; i++) p[i] = At(FlameLine[i] * 0.55f + new Vector2(0, -0.1f), 1f, 0.046f);
                b.Fan(Palette.Hex("#ffd35a"), n, p);
            }
        }

        /// <summary>A turned post from foot, h high, r at its thickest: square blocks' roundness left out, rings and a waist.</summary>
        public static void TurnedPost(this MeshBuilder b, Vector3 foot, float h, float r, Color col, int seg = 10)
        {
            if (!Rich) { b.Cylinder(foot, foot + Vector3.Up * h, r * 0.75f, r * 0.75f, col, 7); return; }
            Vector2 V(float k, float y) => new(r * k, y);
            float e = Mathf.Min(0.12f, h * 0.12f);
            b.Lathe(foot, new[] { V(1f, 0), V(1f, e), V(0.62f, e * 1.25f), V(0.87f, e * 1.65f), V(0.56f, e * 2.2f), V(0.7f, h * 0.45f), V(0.56f, h - e * 2.6f), V(0.87f, h - e * 2.2f), V(0.62f, h - e * 1.8f), V(1f, h - e * 1.5f), V(1f, h) }, col, seg);
        }

        /// <summary>An arched bracket from a post to the beam over it: its foot, its way (level) and how far and high it reaches.</summary>
        public static void Arch(this MeshBuilder b, Vector3 foot, Vector3 way, float reach, float rise, float w, float d, Color col)
        {
            var side = way.Cross(Vector3.Up).Normalized();
            Vector3 P(float x, float y) => foot + way * (reach * x) + Vector3.Up * (rise * y);
            var p = Smooth(new[] { P(0, 0), P(0.1f, 0.47f), P(0.42f, 0.84f), P(1f, 1f) }, Rich ? 6 : 3);
            b.Sweep(p, Fill(d, p.Length), Fill(w, p.Length), col, Rich ? 8 : 4, up: Fillv(side, p.Length), n: 3f);
        }
        static Vector3[] Fillv(Vector3 v, int n) { var a = new Vector3[n]; Array.Fill(a, v); return a; }

        /// <summary>A valance's scallops hanging from the line a to c, in two colours by turns, looking along n (and seen from behind).</summary>
        public static void Valance(this MeshBuilder b, Vector3 a, Vector3 c, Vector3 n, float drop, float width, Color c0, Color c1)
        {
            var d = c - a; float ln = d.Length(); d /= ln;
            int cnt = Math.Max(1, Mathf.RoundToInt(ln / width));
            float hw = ln / cnt * 0.5f;
            using var _ = b.Of(Finish.Cloth);
            for (int k = 0; k < cnt; k++)
            {
                var m = a + d * (hw * (2 * k + 1));
                Vector3 P(float x, float y) => m + d * (x * hw) + Vector3.Down * (y * drop);
                var col = (k & 1) == 0 ? c0 : c1;
                b.Fan(col, n, [P(-1, 0), P(1, 0), P(1, 0.55f), P(0.6f, 0.87f), P(0, 1f), P(-0.6f, 0.87f), P(-1, 0.55f)]);
                b.Fan(col.Darkened(0.15f), -n, [P(-1, 0), P(1, 0), P(1, 0.55f), P(0.6f, 0.87f), P(0, 1f), P(-0.6f, 0.87f), P(-1, 0.55f)]);
            }
        }

        /// <summary>A curtain gathered at a post: hung from top, spreading `way` for `w`, h long, tied at 0.68 of it.</summary>
        public static void Curtain(this MeshBuilder b, Vector3 top, Vector3 way, Vector3 n, float w, float h, Color col)
        {
            int m = Rich ? 7 : 4;
            Span<Vector2> rows = [new(0, 1f), new(0.28f, 0.87f), new(0.53f, 0.5f), new(0.65f, 0.23f), new(0.79f, 0.4f), new(1f, 0.56f)];
            var g = new Vector3[rows.Length, m];
            for (int i = 0; i < rows.Length; i++)
                for (int j = 0; j < m; j++)
                {
                    float q = j / (m - 1f);
                    g[i, j] = top + Vector3.Down * (h * rows[i].X) + way * (w * rows[i].Y * q) + n * (Mathf.Sin(q * 15f) * 0.018f * (0.4f + rows[i].Y));
                }
            using (b.Of(Finish.Cloth)) b.Grid(g, col, colorAt: (i, j) => Tone(col, (j & 1) == 0 ? -0.1f : 0.06f), doubleSided: true);
            b.Sphere(top + Vector3.Down * (h * 0.66f) + way * (w * 0.11f), 0.034f, Brass, 4, 7);
        }

        /// <summary>A lantern hanging under p on a rod: glass that is lit at night (Mat.NightGlow) under a brass hood. Its light is at
        /// p less drop and 0.12 more.</summary>
        public static void HangingLantern(this MeshBuilder b, Vector3 p, float drop = 0.2f, float k = 1f)
        {
            b.Cylinder(p, p + Vector3.Down * drop, 0.012f, 0.012f, Iron, 5);
            var q = p + Vector3.Down * (drop + 0.3f * k);
            Vector2 V(float r, float y) => new(r * k, y * k);
            b.Lathe(q, new[] { V(0, 0.34f), V(0.03f, 0.32f), V(0.04f, 0.28f), V(0.13f, 0.2f), V(0.14f, 0.18f), V(0.11f, 0.17f) }, Brass, 8);
            b.Lathe(q, new[] { V(0.12f, 0f), V(0.13f, -0.02f), V(0.09f, -0.05f), V(0.02f, -0.08f), V(0, -0.1f) }, Brass, 8);
            if (Rich)
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.Tau * i / 4f + 0.4f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * k;
                    b.Cylinder(q + d * 0.104f + Vector3.Up * (0.18f * k), q + d * 0.116f, 0.009f, 0.009f, Iron, 4, false, false);
                }
            var was = b.Current;
            b.Use(Mat.NightGlow);
            b.Lathe(q, new[] { V(0.095f, 0.175f), V(0.107f, 0f) }, Palette.Glass, 8);
            b.Use(was);
        }

        /// <summary>A little finial: a spear's head on a ball (h high).</summary>
        public static void Spike(this MeshBuilder b, Vector3 p, float h, Color col, int seg = 7)
        {
            float r = h * 0.19f;
            if (Rich) b.Lathe(p, new Vector2[] { new(r, 0), new(r * 0.6f, h * 0.22f), new(r * 1.1f, h * 0.42f), new(r * 0.55f, h * 0.62f), new(0, h) }, col, seg);
            else b.Cylinder(p, p + Vector3.Up * h, r, 0f, col, 5);
        }

        /// <summary>A laid rope along a line: its strands show as turns of light and dark.</summary>
        public static void Rope(this MeshBuilder b, IList<Vector3> path, float r, Color col, int seg = 6)
        {
            var rs = Fill(r, path.Count);
            using (b.Of(Finish.Straw)) b.Sweep(path, rs, rs, col, seg, colorAt: (i, j) => Tone(col, ((i + j) % 3) switch { 0 => -0.2f, 1 => 0.04f, _ => 0.12f }));
        }

        /// <summary>A scroll of bar iron: from radius r0 at the angle t0 winding in to r1 (u and v span its plane).</summary>
        public static void Scroll(this MeshBuilder b, Vector3 c, Vector3 u, Vector3 v, float r0, float r1, float t0, float turns, float th, Color col, int n = 16, int seg = 5)
        {
            if (!Rich) return;
            var p = new Vector3[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float a = t0 + turns * Mathf.Tau * k / n, r = Mathf.Lerp(r0, r1, k / (float)n);
                p[k] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
            }
            var w = Fill(th, n + 1);
            b.Sweep(p, w, w, col, seg, up: new[] { u.Cross(v) });
        }

        static readonly Vector2[] BoardLine = { new(0.92f, 0), new(0.92f, 0.2f), new(0.5f, 0.3f), new(0.92f, 0.42f), new(0.75f, 0.62f), new(0.4f, 0.7f), new(0.92f, 0.85f), new(0.92f, 1f) };

        /// <summary>A balustrade of flat boards sawn to a waist from a to c (level), h high over it: what is cut out between two shows as
        /// a heart. Two colours by turns.</summary>
        public static void Balusters(this MeshBuilder b, Vector3 a, Vector3 c, float h, Color c0, Color c1, float width = 0.26f)
        {
            var d = c - a; float ln = d.Length(); d /= ln;
            var n = d.Cross(Vector3.Up).Normalized();
            using var _ = b.Of(Finish.Wood);
            if (!Rich) { b.Slab((a + c) * 0.5f + Vector3.Up * (h * 0.5f), d, n, new Vector3(ln, h, 0.03f), c0, true); return; }
            int cnt = Math.Max(1, Mathf.RoundToInt(ln / width));
            float hw = ln / cnt * 0.5f;
            for (int k = 0; k < cnt; k++)
            {
                var m = a + d * (hw * (2 * k + 1));
                var col = (k & 1) == 0 ? c0 : c1;
                Vector3 P(int i, float s, float o) => m + d * (BoardLine[i].X * hw * s) + Vector3.Up * (BoardLine[i].Y * h) + n * o;
                // (each board in bands: its outline is not convex)
                for (int i = 0; i + 1 < BoardLine.Length; i++)
                    foreach (float s in Sides) b.Fan(col, n * s, [P(i, -1, s * 0.018f), P(i, 1, s * 0.018f), P(i + 1, 1, s * 0.018f), P(i + 1, -1, s * 0.018f)]);
                for (int i = 1; i < 6; i++)
                    foreach (float s in Sides) b.Fan(col.Darkened(0.25f), d * s, [P(i, s, 0.018f), P(i, s, -0.018f), P(i + 1, s, -0.018f), P(i + 1, s, 0.018f)]);
            }
        }

        /// <summary>Two carved horns crossed over a gable's top at p, u across, s big.</summary>
        public static void Horns(this MeshBuilder b, Vector3 p, Vector3 u, float s, Color col)
        {
            var n = u.Cross(Vector3.Up);
            foreach (float sx in Sides)
            {
                Vector3 P(float x, float y) => p + (u * (sx * x) + Vector3.Up * y + n * (sx * 0.05f)) * s;
                var k = Smooth(new[] { P(-0.1f, -0.35f), P(0.1f, 0.12f), P(0.42f, 0.52f), P(0.88f, 0.66f), P(1.25f, 0.42f), P(1.32f, 0.14f) }, Rich ? 12 : 5);
                var w = new float[k.Length];
                for (int i = 0; i < w.Length; i++) { float t = i / (w.Length - 1f); w[i] = s * (0.115f * (1f - t * t) + 0.012f) * (Rich && i % 2 == 1 && i < w.Length - 2 ? 1.14f : 1f); }
                using (b.Of(Finish.Wood)) b.Sweep(k, w, w, col, Rich ? 8 : 5);
            }
        }

        /// <summary>A bell hung at p (its crown), h high, open below, its clapper in it.</summary>
        public static void BellAt(this MeshBuilder b, Vector3 p, float h, Color col)
        {
            Vector2 V(float r, float y) => new(r * h, y * h);
            int seg = Rich ? 16 : 9;
            b.Lathe(p, new[] { V(0.03f, 0f), V(0.09f, -0.03f), V(0.2f, -0.1f), V(0.32f, -0.24f), V(0.36f, -0.5f), V(0.42f, -0.78f), V(0.56f, -0.97f), V(0.58f, -1f), V(0.5f, -1f), V(0.36f, -0.7f), V(0.28f, -0.25f), V(0f, -0.15f) }, col, seg);
            if (Rich) b.Lathe(p, new[] { V(0.375f, -0.5f), V(0.4f, -0.53f), V(0.385f, -0.57f) }, col.Darkened(0.15f), seg);
            b.Sphere(p + Vector3.Down * h, h * 0.12f, Iron, 5, 8);
        }
    }
}
