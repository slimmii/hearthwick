// Hair: each style is a sculpted shell grown out of the head (Shell: chunky locks with pointed tips and grooves that
// fan out from the crown, curtains that hang and curl in), plus swept locks for tails, buns, braids, spikes and cowlicks.
// Under a hat the shell stays thin enough to fit (Part.Covers) and tall pieces are left out.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Characters
{
    public static partial class CharacterParts
    {
        static bool HatOn(Appearance a) => !float.IsNaN(HatOf(a).Covers);
        static bool Hooded(Appearance a) => HatOf(a).Encloses;

        /// <summary>Builds a hair shell, fitted under the worn hat.</summary>
        static void HairShell(MeshBuilder b, Appearance a, Shell s, Color? colour = null)
        {
            var hat = HatOf(a);
            if (!float.IsNaN(hat.Covers)) { s.Cap = hat.Covers; s.Circlet = hat.Circlet; }
            if (hat.Encloses)
            {
                s.Cap = -1f;
                for (int i = 0; i < s.Edge.Length; i++) s.Edge[i].y = Mathf.Max(s.Edge[i].y, s.Edge[i].deg < 60 ? s.Edge[i].y : -0.2f);
                s.Flare = 0; s.Bump = null;
            }
            var c = colour ?? a.HairC;
            if (!Rich || hat.Encloses || s.Under == 0) { s.Build(b, c); return; }
            // the shell is the shade between the locks that lie on it
            s.Build(b, c.Darkened(0.14f), 84);
            LockRow(b, s, c, s.Under, s.LockW, s.LockD, 0.3f, s.Sweep, s.Flick, s.Seed * 10);
            if (s.Over > 0) LockRow(b, s, c.Lightened(0.03f), s.Over, s.LockW * 0.95f, s.LockD, 0.06f, s.Sweep * 1.4f, s.Flick * 1.5f, s.Seed * 10 + 7, s.LockD * 0.75f, s.OverReach, 0.2f);
        }

        /// <summary>A lock swept along a Bezier curve from root to tip, flat against `up` (default away from the head), its
        /// half width w tapering to a point (bulge: fattest part, 0..1).</summary>
        static void Lock(MeshBuilder b, Color c, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float w, float d, int n = 12, float bulge = 0.3f,
            Vector3? upDir = null, float tipW = 0f, float rootK = 0.75f)
        {
            var pts = MeshBuilder.Bezier(p0, p1, p2, p3, n);
            var ws = new List<float>(); var ds = new List<float>(); var ups = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float k = t < bulge ? Mathf.Lerp(rootK, 1f, Mathf.Sin(t / bulge * Mathf.Pi * 0.5f)) : Mathf.Lerp(tipW, 1f, Mathf.Pow(Mathf.Max(0f, Mathf.Cos((t - bulge) / (1f - bulge) * Mathf.Pi * 0.5f)), 0.8f));
                ws.Add(w * k); ds.Add(d * k);
                ups.Add(upDir ?? pts[i].Normalized());
            }
            b.Sweep(pts, ws, ds, c, 10, ups, 2.2f, colorAt: (i, j) => c.Darkened(0.08f * i / n));
        }

        /// <summary>A hair tie (a small ring) at p facing along axis.</summary>
        static void Tie(MeshBuilder b, Vector3 p, Vector3 axis, float r, Color c)
        {
            axis = axis.Normalized();
            var x = (Mathf.Abs(axis.Y) > 0.9f ? Vector3.Right : Vector3.Up).Cross(axis).Normalized();
            var y = axis.Cross(x);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 18; i++) { float t = Mathf.Tau * i / 18f; ring.Add(p + (x * Mathf.Cos(t) + y * Mathf.Sin(t)) * r); }
            b.Tube(ring, 0.014f, c, 8, false);
        }

        /// <summary>A bundle of locks hanging from a tie: a fat main lock and thinner ones around it ending at other lengths.</summary>
        static void Tail(MeshBuilder b, Color c, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float w, int seed)
        {
            Lock(b, c, p0, p1, p2, p3, w, w * 0.9f, 14, 0.32f, rootK: 0.7f);
            var rnd = new Random(seed);
            var side = (p3 - p0).Cross(Vector3.Up);
            side = side.LengthSquared() > 1e-6f ? side.Normalized() : Vector3.Right;
            var fwd = (p3 - p0).Cross(side).Normalized();
            for (int k = 0; k < 4; k++)
            {
                float ang = k * Mathf.Tau / 4f + 0.4f;
                var off = (side * Mathf.Cos(ang) + fwd * Mathf.Sin(ang)) * w * 0.55f;
                float len = 0.78f + (float)rnd.NextDouble() * 0.16f;
                var q3 = p0.Lerp(p3, len) + off * 0.6f + side * ((float)rnd.NextDouble() - 0.5f) * w * 0.6f;
                Lock(b, c.Lightened(0.02f), p0 + off * 0.3f, p1 + off, p2 + off, q3, w * 0.55f, w * 0.5f, 12, 0.35f);
            }
        }

        static void RegisterHair()
        {
            Hair.Add(new Part("short", Loc.N("Short"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.16f), (30f, 0.14f), (55f, 0.07f), (75f, 0.03f), (100f, 0.02f), (140f, -0.1f), (180f, -0.15f) },
                    Top = 0.058f, Side = 0.03f, EdgeT = 0.018f, Locks = 22, TipLen = 0.045f, TipSharp = 1.15f, Groove = 0.35f, CrownBack = 0.35f, Seed = 3,
                });
                if (!HatOn(a) && !Hooded(a))
                {
                    var c = a.HairC.Lightened(0.03f);
                    var r = new Vector3(0.02f, HH + 0.04f, 0.1f);
                    Lock(b, c, r, r + new Vector3(0.02f, 0.06f, -0.02f), r + new Vector3(0.06f, 0.1f, -0.06f), r + new Vector3(0.1f, 0.09f, -0.12f), 0.035f, 0.022f, 10, 0.25f, Vector3.Up);
                }
            }));
            Hair.Add(new Part("bob", Loc.N("Bob"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.135f), (35f, 0.11f), (50f, 0.02f), (62f, -0.15f), (90f, -0.24f), (180f, -0.21f) },
                    Top = 0.062f, Side = 0.042f, EdgeT = 0.02f, Hang = 1f, CurtainT = 0.04f, Curl = 0.035f,
                    Locks = 26, TipLen = 0.035f, TipSharp = 1.1f, Groove = 0.3f, CrownBack = 0.3f, Seed = 5,
                });
            }) { HidesEars = true });
            Hair.Add(new Part("long", Loc.N("Long"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.13f), (32f, 0.1f), (48f, -0.02f), (60f, -0.24f), (85f, -0.3f), (125f, -0.5f), (180f, -0.6f) },
                    Top = 0.06f, Side = 0.04f, EdgeT = 0.02f, Hang = 1f, CurtainT = 0.04f, Curl = 0.01f, Flare = 0.05f,
                    Locks = 24, TipLen = 0.065f, TipSharp = 1.2f, Groove = 0.3f, CrownBack = 0.3f, Seed = 7,
                });
            }) { HidesEars = true });
            Hair.Add(new Part("ponytail", Loc.N("Ponytail"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.15f), (35f, 0.12f), (60f, 0.04f), (90f, -0.02f), (140f, -0.12f), (180f, -0.16f) },
                    Top = 0.046f, Side = 0.026f, EdgeT = 0.016f, Locks = 18, TipLen = 0.03f, TipSharp = 1.3f, Groove = 0.25f, CrownBack = 0.15f, Seed = 9,
                });
                if (Hooded(a)) return;
                var c = a.HairC;
                var t0 = new Vector3(0, 0.07f, HD + 0.035f);
                Tie(b, t0, new Vector3(0, 0.3f, 1f), 0.042f, a.Outfit2C);
                Tail(b, c, t0 + new Vector3(0, 0, -0.01f), t0 + new Vector3(0, 0.07f, 0.15f), new Vector3(0, -0.12f, HD + 0.17f), new Vector3(0, -0.38f, HD + 0.08f), 0.058f, 3);
            }));
            Hair.Add(new Part("pigtails", Loc.N("Pigtails"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.14f), (35f, 0.12f), (60f, 0.04f), (90f, -0.03f), (140f, -0.13f), (180f, -0.16f) },
                    Top = 0.046f, Side = 0.028f, EdgeT = 0.016f, Locks = 20, TipLen = 0.035f, TipSharp = 1.3f, Groove = 0.3f, CrownBack = 0.2f, Phase = 0.5f, Seed = 11,
                });
                if (Hooded(a)) return;
                var c = a.HairC;
                foreach (float s in Sides)
                {
                    var t0 = new Vector3(s * (HW + 0.025f), 0.0f, 0.1f);
                    Tie(b, t0, new Vector3(s, 0.1f, 0.2f), 0.036f, a.Outfit2C);
                    Tail(b, c, t0 - new Vector3(s * 0.01f, 0, 0), t0 + new Vector3(s * 0.12f, 0.02f, 0.03f), t0 + new Vector3(s * 0.12f, -0.18f, 0.02f), t0 + new Vector3(s * 0.06f, -0.36f, -0.03f), 0.05f, 5 + (int)s);
                }
            }));
            Hair.Add(new Part("bun", Loc.N("Bun"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.15f), (35f, 0.13f), (60f, 0.05f), (90f, -0.01f), (140f, -0.12f), (180f, -0.15f) },
                    Top = 0.044f, Side = 0.026f, EdgeT = 0.016f, Locks = 20, TipLen = 0.03f, TipSharp = 1.2f, Groove = 0.25f, CrownBack = 0.05f, Seed = 13,
                });
                if (Hooded(a)) return;
                var c = a.HairC;
                bool hat = HatOn(a);
                var centre = hat ? new Vector3(0, -0.07f, HD + 0.08f) : new Vector3(0, HH + 0.075f, 0.1f);
                var axis = hat ? new Vector3(0, 0.2f, 1f).Normalized() : new Vector3(0, 1f, 0.35f).Normalized();
                float r0 = hat ? 0.095f : 0.12f;
                var basis = new Basis(Vector3.Up.Cross(axis).Normalized(), Vector3.Up.AngleTo(axis));
                if (axis.IsEqualApprox(Vector3.Up)) basis = Basis.Identity;
                using (b.PushXf(new Transform3D(basis, centre)))
                    b.Blob(Vector3.Zero, d =>
                    {
                        float ang = Mathf.Atan2(d.X, d.Z);
                        float spiral = Mathf.Sin(ang * 3f + d.Y * 9f);
                        return r0 * (1f - 0.07f * spiral * spiral) * (d.Y < 0 ? 1f + d.Y * 0.25f : 1f);
                    }, c, 16, 32, d => c.Darkened(0.05f + 0.07f * (1f - d.Y)));
                Tie(b, centre - axis * r0 * 0.75f, axis, r0 * 0.62f, a.Outfit2C);
            }));
            Hair.Add(new Part("spiky", Loc.N("Spiky"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.15f), (35f, 0.13f), (60f, 0.06f), (90f, 0.02f), (140f, -0.1f), (180f, -0.14f) },
                    Top = 0.035f, Side = 0.026f, EdgeT = 0.016f, Locks = 16, TipLen = 0.06f, TipSharp = 2f, Groove = 0.4f, CrownBack = 0.25f, Seed = 15,
                });
                if (HatOn(a) || Hooded(a)) return;
                var c = a.HairC;
                // flattened blades swept up and back from the crown, bigger toward the back, curving at the tips
                var spikes = new (float th, float ph, float len)[]
                {
                    (0.25f, 0f, 0.11f), (0.5f, 0.75f, 0.12f), (0.5f, -0.75f, 0.12f), (0.62f, 1.6f, 0.12f), (0.62f, -1.6f, 0.12f),
                    (0.55f, 2.5f, 0.15f), (0.55f, -2.5f, 0.15f), (0.45f, 3.14f, 0.16f), (0.95f, 2.9f, 0.14f), (0.95f, -2.9f, 0.14f),
                    (1.0f, 2.1f, 0.12f), (1.0f, -2.1f, 0.12f), (0.85f, 1.25f, 0.1f), (0.85f, -1.25f, 0.1f),
                };
                var tilt = new Basis(Vector3.Right, 0.3f);
                foreach (var (th, ph, len) in spikes)
                {
                    var dir = tilt * new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(ph));
                    var (p, n) = HeadShape.AtDir(dir);
                    var root = p + n * 0.012f;
                    var outv = (n * 1.0f + Vector3.Up * 0.35f + Vector3.Back * 0.85f).Normalized();
                    var bend = (Vector3.Back * 0.8f + Vector3.Down * 0.2f).Normalized();
                    var side = n.Cross(Vector3.Up);
                    side = side.LengthSquared() > 1e-4f ? side.Normalized() : Vector3.Right;
                    var flat = outv.Cross(side).Normalized();
                    Lock(b, c, root - n * 0.025f, root + outv * len * 0.45f, root + outv * len * 0.85f + bend * len * 0.15f, root + outv * len * 0.95f + bend * len * 0.4f,
                        0.05f, 0.028f, 12, 0.18f, flat, rootK: 1f);
                }
            }));
            Hair.Add(new Part("curly", Loc.N("Curly"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.15f), (35f, 0.12f), (55f, 0.0f), (80f, -0.1f), (120f, -0.16f), (180f, -0.18f) },
                    Top = 0.085f, Side = 0.065f, EdgeT = 0.03f, Hang = 0.6f, CurtainT = 0.05f, Curl = 0.02f,
                    Locks = 15, TipLen = 0.035f, TipSharp = 0.55f, Groove = 0.25f, CrownBack = 0.2f, Seed = 17,
                    Bump = (s, phi) => 0.022f * Mathf.Pow(Mathf.Abs(Mathf.Sin(phi * 6.5f + s * 3f) * Mathf.Sin(s * Mathf.Pi * 4.2f)), 0.7f),
                });
                // round curls over the silhouette: along the hairline and over the crown (fewer under a hat)
                var c = a.HairC;
                bool hat = HatOn(a) || Hooded(a);
                var rnd = new Random(31);
                var tilt = new Basis(Vector3.Right, 0.2f);
                for (int i = 0; i < 34; i++)
                {
                    float th = i < 16 ? 1.05f + (float)rnd.NextDouble() * 0.45f : 0.25f + (float)rnd.NextDouble() * 0.8f;
                    float ph = (i < 16 ? (i + 0.5f) / 16f : (float)rnd.NextDouble()) * Mathf.Tau;
                    if (Mathf.Cos(ph) > 0.5f && th > 0.9f) continue;          // keep the face clear
                    var (p, n) = HeadShape.AtDir(tilt * new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(ph)));
                    if (hat && p.Y > HatOf(a).Covers - 0.04f) continue;
                    float r = 0.042f + (float)rnd.NextDouble() * 0.018f;
                    var ctr = p + n * (0.06f + r * 0.2f);
                    b.Blob(ctr, d =>
                    {
                        float sw = Mathf.Sin(Mathf.Atan2(d.X, d.Z) * 2f + d.Y * 3f);
                        return r * (1f - 0.08f * sw * sw);
                    }, i % 3 == 0 ? c.Lightened(0.03f) : c, 8, 12, d => c.Darkened(0.08f * Mathf.Max(0f, -d.Dot(n))));
                }
            }) { HidesEars = true });
            Hair.Add(new Part("braid", Loc.N("Braid"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.15f), (35f, 0.12f), (60f, 0.04f), (90f, -0.03f), (140f, -0.13f), (180f, -0.17f) },
                    Top = 0.046f, Side = 0.028f, EdgeT = 0.016f, Locks = 20, TipLen = 0.03f, TipSharp = 1.2f, Groove = 0.25f, CrownBack = 0.3f, Phase = 0.5f, Seed = 19,
                });
                if (Hooded(a)) return;
                var c = a.HairC;
                // plaited lobes down the back, alternating left and right
                var start = new Vector3(0, -0.12f, HD + 0.03f);
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    float s = i % 2 == 0 ? 1f : -1f;
                    float sz = Mathf.Lerp(1f, 0.62f, t);
                    var p = start + new Vector3(s * 0.012f * sz, -i * 0.062f, -t * t * 0.07f);
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Back, s * 0.55f) * new Basis(Vector3.Right, -0.25f), p)))
                        b.Ellipsoid(Vector3.Zero, new Vector3(0.042f, 0.052f, 0.038f) * sz, i % 2 == 0 ? c : c.Darkened(0.06f), 8, 14);
                }
                var end = start + new Vector3(0, -7 * 0.062f - 0.04f, -0.075f);
                Tie(b, end + new Vector3(0, 0.012f, 0), Vector3.Up, 0.026f, a.Outfit2C);
                Lock(b, c, end, end + new Vector3(0, -0.03f, 0), end + new Vector3(0.01f, -0.07f, -0.01f), end + new Vector3(0.0f, -0.1f, -0.02f), 0.03f, 0.026f, 8, 0.3f, Vector3.Back);
            }));
            Hair.Add(new Part("tonsure", Loc.N("Monk"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.12f), (60f, 0.02f), (90f, -0.05f), (180f, -0.13f) },
                    Top = 0.032f, Side = 0.03f, EdgeT = 0.016f, Locks = 26, TipLen = 0.025f, TipSharp = 1.2f, Groove = 0.25f, CrownBack = 0.45f,
                    TopHole = 0.62f, Seed = 21,
                });
            }));
            Hair.Add(new Part("bald", Loc.N("Bald"), (b, a) => { }));
            Hair.Add(new Part("bowl", Loc.N("Bowl Cut"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.105f), (30f, 0.1f), (55f, 0.0f), (80f, -0.06f), (180f, -0.1f) },
                    Top = 0.064f, Side = 0.05f, EdgeT = 0.026f, Hang = 0.7f, CurtainT = 0.045f, Curl = 0.03f,
                    Locks = 44, TipLen = 0.012f, TipSharp = 0.8f, Groove = 0.12f, CrownBack = 0.0f, Seed = 23,
                });
            }) { HidesEars = true });
            Hair.Add(new Part("wavy", Loc.N("Wavy"), (b, a) =>
            {
                HairShell(b, a, new Shell
                {
                    Edge = new[] { (0f, 0.14f), (25f, 0.08f), (45f, -0.02f), (60f, -0.2f), (90f, -0.34f), (180f, -0.4f) },
                    Top = 0.064f, Side = 0.046f, EdgeT = 0.022f, Hang = 1f, CurtainT = 0.045f, Curl = -0.02f, Flare = 0.07f,
                    Locks = 14, TipLen = 0.07f, TipSharp = 0.75f, Groove = 0.35f, CrownBack = 0.35f, CrownSide = 0.3f, Seed = 25,
                });
            }) { HidesEars = true });
        }
    }
}
