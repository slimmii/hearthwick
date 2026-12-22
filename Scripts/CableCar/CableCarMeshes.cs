// The cable car's meshes: the cabin and its carriage, and the towers (the stations: CableCarMeshes.Station.cs). Sketched in
// tools/blender_sketch/cablelook.py: a cabin like a painted alpine gondola (bowed panels lined in cream, turned posts and
// arches, flower boxes, a swept roof of tiles, scrolled ironwork up to the rope), a carriage of red plates on grooved
// wheels, timber towers on feet of field stones with a lantern under each arm and a pointed cap. Sizes and places are
// cablecar.py's. Game metres, y up, -Z forward.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.CableCar
{
    public static partial class CableCarMeshes
    {
        const float Gauge = CableLine.Gauge, Hang = CableLine.Hang;
        public const float CabW = 2.2f, CabL = 2.8f, CabH = 2.3f;
        public static readonly Color Paint = Palette.Hex("#2f8f8a");
        static readonly Color PaintDark = Palette.Hex("#256f70"), RoofCol = Palette.Hex("#d9553f"), Red = Palette.Hex("#b8432f"), Shingle = Palette.Hex("#8a5a3a"), Dark = Palette.Hex("#3e4049");
        static Color Brass => Fittings.Brass;
        static Color Cream => Fittings.Cream;
        static bool Rich => Fittings.Rich;
        static readonly float[] Sides = { -1f, 1f };
        public const float HallHalfW = CableLine.HallHalfW, HallHalfL = CableLine.HallHalfL, Eaves = 6.2f, Ridge = 8.4f;
        /// <summary>The bullwheel's middle (station local z, toward the door); its radius is Gauge / 2.</summary>
        public const float WheelZ = 3f;
        /// <summary>The cabin's bench: its seat's height, how far its middle stands from the cabin's middle (on the side
        /// away from the door), where a sitter's hips go and how far the seat runs in front of them.</summary>
        public const float BenchY = 0.46f, BenchX = 0.82f, HipX = 0.92f, BenchReach = 0.33f;
        public static readonly float[] BenchZ = { -0.7f, 0f, 0.7f };
        /// <summary>The bell on a platform (station local).</summary>
        public static readonly Vector3 Bell = new(1.25f, 0f, HallHalfL - 1.05f);

        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector2[] P2(params float[] v) { var a = new Vector2[v.Length / 2]; for (int i = 0; i < a.Length; i++) a[i] = new(v[2 * i], v[2 * i + 1]); return a; }

        // ------------------------------------------------------------------ the cabin

        const float Sill = 1.0f;
        static float Bow(float y) => 0.085f * Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Clamp(y / Sill, 0f, 1f), 0.8f));

        /// <summary>A panel from the floor to the sill, bowed out like a coach's, a cream line round it (c the middle of its foot).</summary>
        static void Panel(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float w)
        {
            int rows = Rich ? 6 : 2;
            using var _ = b.Of(Finish.Gloss);
            foreach (float s in Sides)
            {
                var g = new Vector3[rows + 1, 2];
                for (int i = 0; i <= rows; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        float y = Sill * i / rows;
                        g[i, j] = c + u * ((j - 0.5f) * w) + Vector3.Up * y + n * (Bow(y) * (s > 0 ? 1f : 0.55f) + s * 0.025f);
                    }
                b.Grid(g, s > 0 ? Paint : Paint.Lightened(0.12f), inside: (i, j) => g[i, j] - n * s);
            }
            if (!Rich) return;
            Vector3 L(float x, float y) => c + u * x + Vector3.Up * y + n * (Bow(y) + 0.031f);
            float ww = w * 0.5f - 0.09f;
            foreach (var (y0, y1) in new[] { (0.13f, 0.16f), (0.84f, 0.87f) }) b.Fan(Cream, n, [L(-ww, y0), L(ww, y0), L(ww, y1), L(-ww, y1)]);
            foreach (var (x0, x1) in new[] { (-ww, -ww + 0.03f), (ww - 0.03f, ww) })
                for (int i = 0; i < 5; i++)
                {
                    float y0 = Mathf.Lerp(0.16f, 0.84f, i / 5f), y1 = Mathf.Lerp(0.16f, 0.84f, (i + 1) / 5f);
                    b.Fan(Cream, n, [L(x0, y0), L(x1, y0), L(x1, y1), L(x0, y1)]);
                }
        }

        /// <summary>A cabin about its floor's middle, its door on the side door (-1: -x, 1: +x); the hanger rises from its
        /// roof to Hang, bent out round the rope on the side away from the door. The carriage is apart (Carriage).</summary>
        public static void Cabin(MeshBuilder b, int door)
        {
            const float hw = CabW / 2, hl = CabL / 2;
            Color dk = Palette.WoodDark, lt = Palette.WoodLight;
            // the floor of boards over a shallow keel
            b.RoundBox(V(0, -0.085f, 0), V(CabW + 0.1f, 0.15f, CabL + 0.1f), 0.04f, dk, 2);
            b.RoundBox(V(0, -0.18f, 0), V(CabW - 0.35f, 0.09f, CabL - 0.35f), 0.04f, dk.Darkened(0.2f), 2);
            using (b.Of(Finish.Wood))
                for (int k = 0; k < 9; k++) b.Box(V(0, -0.005f, (k - 4) * 0.3f), V(CabW - 0.15f, 0.012f, 0.288f), Faceted.H(3, k) < 0.5f ? lt : lt.Darkened(0.07f), bottom: false);
            foreach (float sz in Sides)
            {
                // an end: its panel with the valley's arms, the sill, a turned post between two arches, a box of flowers outside
                Panel(b, V(0, 0, sz * (hl - 0.05f)), Vector3.Right, V(0, 0, sz), CabW - 0.16f);
                b.Arms(V(0, 0.47f, sz * (hl + 0.065f)), V(-sz, 0, 0), V(0, 0, sz), 0.42f, Red);
                b.RoundBox(V(0, Sill + 0.03f, sz * (hl - 0.02f)), V(CabW, 0.08f, 0.2f), 0.03f, dk, 2);
                b.TurnedPost(V(0, Sill + 0.06f, sz * (hl - 0.05f)), CabH - Sill - 0.12f, 0.045f, dk, 8);
                foreach (float sx in Sides)
                {
                    b.Arch(V(sx * (hw - 0.12f), CabH - 0.52f, sz * (hl - 0.05f)), V(-sx, 0, 0), 0.42f, 0.4f, 0.035f, 0.045f, dk);
                    b.Arch(V(sx * 0.03f, CabH - 0.46f, sz * (hl - 0.05f)), V(sx, 0, 0), 0.4f, 0.34f, 0.03f, 0.04f, dk);
                }
                if (Rich) BuildingMesher.FlowerBox(b, V(0, Sill + 0.09f, sz * (hl + 0.22f)), V(-sz, 0, 0), V(0, 0, sz), 1.5f, 3 + (int)sz + door * 5, false);
                b.RoundBox(V(0, CabH - 0.06f, sz * hl), V(CabW + 0.1f, 0.14f, 0.15f), 0.04f, dk, 2);
            }
            b.Use(Mat.Toon);
            foreach (float sx in Sides)
            {
                if (sx == door)
                    foreach (float sz in Sides)
                    {
                        Panel(b, V(sx * (hw - 0.05f), 0, sz * (hl * 0.62f + 0.03f)), Vector3.Back, V(sx, 0, 0), hl * 0.72f);
                        b.RoundBox(V(sx * (hw - 0.02f), Sill + 0.03f, sz * (hl * 0.62f + 0.03f)), V(0.2f, 0.08f, hl * 0.76f), 0.03f, dk, 2);
                        b.TurnedPost(V(sx * (hw - 0.05f), 0, sz * hl * 0.27f), CabH - 0.08f, 0.05f, dk, 8);
                        b.Arch(V(sx * (hw - 0.05f), CabH - 0.55f, sz * hl * 0.25f), V(0, 0, -sz), 0.34f, 0.42f, 0.035f, 0.05f, dk);
                        b.Pipe(new[] { V(sx * (hw + 0.03f), 0.75f, sz * 0.42f), V(sx * (hw + 0.12f), 0.82f, sz * 0.42f), V(sx * (hw + 0.12f), 1.5f, sz * 0.42f), V(sx * hw, 1.58f, sz * 0.42f) }, 0.018f, Brass, 10, 6);
                    }
                else
                {
                    Panel(b, V(sx * (hw - 0.05f), 0, 0), Vector3.Back, V(sx, 0, 0), CabL - 0.16f);
                    b.RoundBox(V(sx * (hw - 0.02f), Sill + 0.03f, 0), V(0.2f, 0.08f, CabL), 0.03f, dk, 2);
                    foreach (float z in new[] { -0.45f, 0.45f })
                    {
                        b.TurnedPost(V(sx * (hw - 0.05f), Sill + 0.06f, z), CabH - Sill - 0.12f, 0.045f, dk, 8);
                        foreach (float sz in Sides) b.Arch(V(sx * (hw - 0.05f), CabH - 0.46f, z + sz * 0.03f), V(0, 0, sz), 0.4f, 0.34f, 0.03f, 0.04f, dk);
                    }
                }
                foreach (float sz in Sides)
                {
                    b.RoundBox(V(sx * (hw - 0.06f), CabH / 2, sz * (hl - 0.06f)), V(0.14f, CabH, 0.14f), 0.045f, dk, 2);
                    b.RoundBox(V(sx * (hw - 0.06f), Sill + 0.03f, sz * (hl - 0.06f)), V(0.2f, 0.12f, 0.2f), 0.04f, Brass, 2);
                    b.RoundBox(V(sx * (hw - 0.06f), CabH - 0.2f, sz * (hl - 0.06f)), V(0.19f, 0.08f, 0.19f), 0.03f, Brass, 2);
                }
                b.RoundBox(V(sx * hw, CabH - 0.06f, 0), V(0.15f, 0.14f, CabL + 0.1f), 0.04f, dk, 2);
            }
            // the bench along the wall without the door: slats on carved feet, a slatted back
            float bx = -door * BenchX;
            for (int k = 0; k < 4; k++) b.RoundBox(V(bx + (k - 1.5f) * 0.12f, BenchY - 0.025f, 0), V(0.105f, 0.05f, CabL - 0.4f), 0.015f, Palette.Wood, 1);
            foreach (float z in new[] { -1f, 0f, 1f }) b.RoundBox(V(bx, (BenchY - 0.05f) / 2, z), V(0.36f, BenchY - 0.05f, 0.07f), 0.02f, dk, 1);
            for (int k = 0; k < 3; k++) b.RoundBox(V(bx - door * 0.2f, 0.62f + 0.13f * k, 0), V(0.035f, 0.1f, CabL - 0.35f), 0.012f, Palette.Wood, 1);
            // the roof: swept slopes of tiles, a cream gable with a wheel window, a scalloped valance along the eaves
            const float ov = 0.3f, y0 = CabH - 0.06f, rise = 0.92f, flare = 0.42f;
            BuildingMesher.SweptGable(b, hw + ov, y0, rise, -hl - ov, hl + ov, "rooftiles", RoofCol, Cream, 5 + door, flare, 0.06f, false, 0.11f);
            b.Use(Mat.Toon);
            foreach (float sz in Sides)
            {
                float z = sz * (hl + 0.02f);
                Vector3 G(float s, float t) => V(s * (hw + ov) * (1 - t), y0 + rise * BuildingMesher.Sweep01(t, flare), z);
                foreach (float back in Sides)
                {
                    var q = V(0, 0, back * 0.012f);
                    b.Fan(Cream, V(0, 0, back), [G(-1, 0.06f) + q, G(1, 0.06f) + q, G(1, 0.35f) + q, G(-1, 0.35f) + q]);
                    b.Fan(Cream, V(0, 0, back), [G(-1, 0.35f) + q, G(1, 0.35f) + q, G(1, 0.65f) + q, G(0, 1f) + q, G(-1, 0.65f) + q]);
                }
                var eye = V(0, y0 + 0.36f, z + sz * 0.02f);
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, sz * Mathf.Pi * 0.5f), eye))) b.Lathe(Vector3.Zero, P2(0.18f, -0.02f, 0.18f, 0.025f, 0.135f, 0.03f, 0.13f, 0f), Paint, Rich ? 16 : 8);
                if (Rich) for (int k = 0; k < 4; k++) { float a = Mathf.Pi * k / 4f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.14f; b.Beam(eye - d, eye + d, 0.02f, 0.02f, Paint); }
                b.Spike(V(0, y0 + rise + 0.1f, sz * (hl + ov)), 0.42f, Brass, 8);
                b.HangingLantern(V(0, y0 + 0.02f, sz * (hl + 0.24f)));
            }
            foreach (float sx in Sides) b.Valance(V(sx * (hw + ov - 0.02f), y0 + 0.03f, -hl - ov), V(sx * (hw + ov - 0.02f), y0 + 0.03f, hl + ov), V(sx, 0, 0), 0.17f, 0.2f, Paint, Cream);
            // the hanger: an iron foot over the ridge with scrolled stays, and the crook round the rope
            float o = -door * 0.42f, r0 = y0 + rise;
            using (b.Of(Finish.Metal))
            {
                b.Lathe(V(0, r0 + 0.02f, 0), P2(0.36f, 0, 0.34f, 0.1f, 0.2f, 0.16f, 0.12f, 0.28f, 0.13f, 0.32f, 0.07f, 0.38f, 0.07f, 0.42f), Dark, Rich ? 14 : 7);
                b.Pipe(new[] { V(0, r0 + 0.3f, 0), V(0, Hang - 0.85f, 0), V(0, Hang - 0.65f, 0), V(o * 0.6f, Hang - 0.45f, 0), V(o, Hang - 0.22f, 0), V(o * 1.05f, Hang + 0.1f, 0), V(o * 0.85f, Hang + 0.4f, 0), V(0, Hang + 0.5f, 0) }, 0.062f, Dark, 18, 8);
                foreach (float sz in Sides)
                {
                    b.Pipe(new[] { V(0, r0 + 0.05f, sz * 0.75f), V(0, r0 + 0.35f, sz * 0.5f), V(0, r0 + 0.62f, sz * 0.12f), V(0, Hang - 0.75f, 0) }, 0.033f, Dark, 8, 6);
                    b.Scroll(V(0, r0 + 0.3f, sz * 0.26f), V(0, 0, sz), Vector3.Up, 0.13f, 0.03f, 0, 1.4f, 0.016f, Brass);
                }
            }
            b.Sphere(V(0, Hang - 0.72f, 0), 0.1f, Brass, 8, 12);
        }

        static readonly Vector2[] PlateLine = P2(-0.72f, 0.2f, -0.5f, 0.08f, 0.5f, 0.08f, 0.72f, 0.2f, 0.66f, 0.5f, 0.3f, 0.64f, -0.3f, 0.64f, -0.66f, 0.5f);

        /// <summary>The carriage on the rope (y = 0 is the rope): two grooved wheels riding on it between red plates, bolted in brass.</summary>
        public static void Carriage(MeshBuilder b)
        {
            b.RoundBox(V(0, 0.52f, 0), V(0.17f, 0.18f, 1.35f), 0.04f, Dark, 2);
            Span<Vector3> p = stackalloc Vector3[8];
            foreach (float sx in Sides)
            {
                using (b.Of(Finish.Gloss))
                {
                    for (int i = 0; i < 8; i++) p[i] = V(sx * 0.115f, PlateLine[i].Y, PlateLine[i].X);
                    b.Fan(Red, V(sx, 0, 0), p);
                    for (int i = 0; i < 8; i++) p[i] = V(sx * 0.095f, PlateLine[i].Y, PlateLine[i].X);
                    b.Fan(Red.Darkened(0.3f), V(-sx, 0, 0), p);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 q = PlateLine[i], r = PlateLine[(i + 1) % 8];
                        b.Fan(Red.Darkened(0.15f), V(0, (q.Y + r.Y) / 2 - 0.36f, (q.X + r.X) / 2), [V(sx * 0.095f, q.Y, q.X), V(sx * 0.115f, q.Y, q.X), V(sx * 0.115f, r.Y, r.X), V(sx * 0.095f, r.Y, r.X)]);
                    }
                }
                foreach (float z in Sides) b.TurnedX(V(sx * 0.115f, 0.24f, z * 0.5f), sx, P2(0.09f, 0, 0.08f, 0.03f, 0.03f, 0.05f, 0, 0.05f), Brass, 10);
                foreach (float z in new[] { -0.22f, 0f, 0.22f }) b.Rivet(V(sx * 0.115f, 0.52f, z), V(sx, 0, 0), 0.03f, Brass);
            }
            foreach (float sz in Sides) b.TurnedX(V(0, 0.24f, sz * 0.5f), 1f, P2(0.05f, -0.088f, 0.24f, -0.088f, 0.24f, -0.06f, 0.2f, -0.02f, 0.2f, 0.02f, 0.24f, 0.06f, 0.24f, 0.088f, 0.05f, 0.088f), Fittings.Iron, Rich ? 20 : 9);
        }

        // ------------------------------------------------------------------ a tower

        /// <summary>A timber tower about the ground at its middle, its crossarm across x carrying the ropes at height h;
        /// each leg reaches down to the ground under it (ground(x, z): the height there less the middle's).</summary>
        public static void Tower(MeshBuilder b, float h, Func<float, float, float> ground, bool snow = false)
        {
            float fx = CableLine.TowerSpread(h), fz = CableLine.TowerSpreadAlong(h);
            const float tx = 0.55f, tz = 0.45f;
            Color leg = Palette.WoodDark, brace = Palette.Wood;
            float top = h - 0.45f;
            int seed = (int)(h * 97f);
            Vector3 At(float sx, float sz, float y)
            {
                float t = y / top;
                return V(sx * (fx + (tx - fx) * t), y, sz * (fz + (tz - fz) * t));
            }
            void Bar(Vector3 a, Vector3 c, float w, float d) { if (Rich) b.RoundBeam(a, c, w, d, brace, 0.035f); else b.Beam(a, c, w, d, brace); }
            foreach (float sx in Sides)
                foreach (float sz in Sides)
                {
                    float g = ground(sx * fx, sz * fz);
                    // (a leg on lower ground than the middle runs on down; on higher ground it starts higher)
                    var foot = At(sx, sz, 0) + V(0, g, 0);
                    using (b.Of(Finish.Wood)) b.Cylinder(foot - V(0, 0.3f, 0), At(sx, sz, top), 0.17f, 0.12f, leg, Rich ? 9 : 5);
                    // its foot of field stones, an iron shoe over it
                    if (Rich)
                    {
                        foreach (var n in new[] { Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward })
                        {
                            var u = Vector3.Up.Cross(n);
                            BuildingMesher.StoneRun(b, s => (foot + n * 0.29f + u * (s - 0.38f), u, n), 0f, 0.76f, [-0.35f, 0.05f, 0.33f, 0.58f], seed + (int)(sx * 7 + sz * 3 + n.X * 11 + n.Z * 19), 0.09f, 0.22f, 0.42f, snow ? 0f : 0.35f);
                        }
                        b.RoundBox(foot + V(0, 0.55f, 0), V(0.72f, 0.14f, 0.72f), 0.06f, snow ? BuildingMesher.RoofSnow : BuildingMesher.FieldStones[1], 2);
                        b.Cylinder(foot + V(0, 0.6f, 0), foot + (At(sx, sz, 1f) - At(sx, sz, 0)) * 0.3f + V(0, 0.6f, 0), 0.2f, 0.19f, Fittings.Iron, 9);
                    }
                    else b.Box(V(foot.X, g + 0.2f, foot.Z), V(0.7f, 0.65f, 0.7f), Palette.StoneDark);
                }
            var ys = new System.Collections.Generic.List<float>();
            for (float y = 3.2f; y < top - 1f; y += 3.5f) ys.Add(y);
            ys.Add(top);
            float prev = float.NaN;
            foreach (float y in ys)
            {
                foreach (var (a, c) in new[] { (At(-1, -1, y), At(1, -1, y)), (At(-1, 1, y), At(1, 1, y)), (At(-1, -1, y), At(-1, 1, y)), (At(1, -1, y), At(1, 1, y)) })
                {
                    var d = (c - a).Normalized() * 0.24f;
                    Bar(a - d, c + d, 0.15f, 0.17f);
                }
                if (Rich)
                    foreach (float sx in Sides)
                        foreach (float sz in Sides) { float r = Mathf.Lerp(0.17f, 0.12f, y / top) + 0.02f; b.Cylinder(At(sx, sz, y - 0.17f), At(sx, sz, y - 0.09f), r, r, Fittings.Iron, 9); b.Cylinder(At(sx, sz, y + 0.1f), At(sx, sz, y + 0.18f), r, r, Fittings.Iron, 9); }
                if (!float.IsNaN(prev))
                    foreach (float sz in Sides)
                    {
                        Bar(At(-1, sz, prev), At(1, sz, y), 0.1f, 0.11f);
                        Bar(At(1, sz, prev), At(-1, sz, y), 0.1f, 0.11f);
                        float w0 = At(1, sz, prev).X, w1 = At(1, sz, y).X, yy = prev + (y - prev) * w0 / (w0 + w1);
                        b.Rivet(V(0, yy, At(1, sz, yy).Z + sz * 0.055f), V(0, 0, sz), 0.09f, Fittings.Iron);
                    }
                prev = y;
            }
            // the crossarm, a red line along it, its ends carved in a curl; arched struts; a lantern under each arm
            const float arm = Gauge / 2 + 0.3f;
            b.RoundBox(V(0, top + 0.12f, 0), V(2 * arm, 0.32f, 0.38f), 0.06f, leg, 2);
            if (Rich) b.Box(V(0, top + 0.12f, 0), V(2 * arm - 0.5f, 0.05f, 0.395f), Red);
            foreach (float sx in Sides)
            {
                using (b.Of(Finish.Wood)) b.Scroll(V(sx * (arm + 0.1f), top + 0.3f, 0), V(sx, 0, 0), Vector3.Up, 0.3f, 0.05f, -1.9f, 1.25f, 0.09f, leg, 18, 7);
                foreach (float sz in Sides) b.Arch(V(sx * 0.62f, top - 2.3f, sz * 0.13f), V(sx, 0, 0), 2.1f, 2.3f, 0.065f, 0.085f, brace);
                float cx = sx * Gauge / 2;
                // the saddle: a bowed iron shoe on struts under the rope, a brass roller at each of its ends
                b.Sweep(new[] { V(cx, h - 0.14f, -0.8f), V(cx, h - 0.075f, -0.4f), V(cx, h - 0.06f, 0), V(cx, h - 0.075f, 0.4f), V(cx, h - 0.14f, 0.8f) }, new[] { 0.11f, 0.11f, 0.11f, 0.11f, 0.11f }, new[] { 0.055f, 0.055f, 0.055f, 0.055f, 0.055f }, Dark, Rich ? 8 : 4, up: new[] { Vector3.Up }, n: 3f, roundCaps: false);
                foreach (float z in new[] { -0.45f, 0f, 0.45f }) b.Beam(V(cx, top + 0.2f, z * 0.35f), V(cx, h - 0.1f, z), 0.09f, 0.09f, Fittings.Iron);
                if (Rich) foreach (float z in new[] { -0.7f, 0.7f }) b.TurnedX(V(cx, h - 0.13f, z), 1f, P2(0.02f, -0.15f, 0.1f, -0.15f, 0.1f, -0.11f, 0.06f, -0.08f, 0.06f, 0.08f, 0.1f, 0.11f, 0.1f, 0.15f, 0.02f, 0.15f), Brass, 10);
                b.HangingLantern(V(sx * 1.75f, top - 0.02f, 0), 0.2f, 1.25f);
            }
            // over the middle: a box of boards with the valley's arms under a pointed cap of shingles, a spike with a pennant
            b.RoundBox(V(0, top + 0.62f, 0), V(1f, 0.75f, 0.8f), 0.04f, brace, 2);
            foreach (float sz in Sides) b.Arms(V(0, top + 0.68f, sz * 0.4f), V(-sz, 0, 0), V(0, 0, sz), 0.44f, Paint);
            BuildingMesher.PointedCap(b, V(0, top + 0.86f, 0), 0.92f, 0.82f, 1.25f, "shingles", snow ? Shingle.Lightened(0.05f) : Shingle, seed, snow);
            b.Use(Mat.Toon);
            var tip = V(0, top + 1.98f, 0);
            b.Lathe(tip, P2(0.13f, 0, 0.08f, 0.12f, 0.14f, 0.22f, 0.05f, 0.34f, 0.03f, 0.9f, 0.055f, 0.96f, 0, 1.1f), Brass, Rich ? 10 : 5);
            using (b.Of(Finish.Cloth))
                foreach (float s in Sides)
                {
                    var q = V(0, 0, 0.004f * s);
                    b.Fan(Palette.Hex("#e8742c"), V(0, 0, s), [tip + V(0.02f, 0.82f, 0) + q, tip + V(0.36f, 0.74f, 0.06f) + q, tip + V(0.36f, 0.52f, 0.06f) + q, tip + V(0.02f, 0.44f, 0) + q]);
                    b.Fan(Palette.Hex("#e8742c").Darkened(0.1f), V(0, 0, s), [tip + V(0.36f, 0.74f, 0.06f) + q, tip + V(0.78f, 0.62f, 0) + q, tip + V(0.36f, 0.52f, 0.06f) + q]);
                }
        }

        /// <summary>The valley station's steps down from its door: how high and deep each is, and how many it takes.</summary>
        public const float StepRise = 0.3f, StepRun = 0.6f;
        /// <summary>How far the summit station's ramp runs out from its door.</summary>
        public const float RampRun = 1.6f;
        public static int Steps(Func<float, float, float> ground)
        {
            int n = 0;
            while (n < 12 && -0.3f - n * StepRise > ground(0, HallHalfL + 0.25f + (n + 0.5f) * StepRun) + 0.05f) n++;
            return n;
        }
    }
}
