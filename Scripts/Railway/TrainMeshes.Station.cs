// The railway's buildings and signs, in the houses' look (Building/BuildingMesher.*.cs): the station house with its clock, its
// name over the eave and a tiled canopy on iron posts over the platform; the name boards; the signs at level crossings.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.Trains
{
    public static partial class TrainMeshes
    {
        /// <summary>The station house, its front (local -Z) toward the platform, in the houses' pudgy look (BuildingMesher.Pudgy.cs):
        /// plaster and chunky rounded timbers, fat round corner posts, a stone plinth, the puffed hip roof with rolled edges, a
        /// door between windows, a clock over the door, a chubby chimney; with a canopy reaching out over the platform.</summary>
        public static Mesh StationHouse(float canopyDepth, int seed, bool snow = false)
        {
            var b = new MeshBuilder();
            var rnd = new Random(seed);
            float w = 8.4f, d = 5.0f, h = 3.4f, y0 = 0.4f, ry = y0 + h;
            var wall = Palette.WallPaint[rnd.Next(Palette.LandWallPaints)].Lerp(Palette.Plaster, 0.5f);
            var roofCol = Palette.RoofPaint[rnd.Next(Palette.LandRoofPaints)];
            var paint = Palette.Fabric[rnd.Next(Palette.Fabric.Length)];
            const float bw = BuildingMesher.BeamW, bo = BuildingMesher.BeamOut, br = BuildingMesher.BeamR;
            // a stone plinth bulging out at the foot, the walls
            b.Use(Mat.Pattern("stone")); b.UvScale = ProcTex.Metres("stone");
            float po = BuildingMesher.PlinthOut, pt = y0 + 0.25f;
            b.RoundBox(new Vector3(0, (pt - 0.25f) * 0.5f, d * 0.5f), new Vector3(w + po * 2, pt + 0.25f, d + po * 2), BuildingMesher.PlinthR, Palette.Stone, 3);
            if (Rich)
            {
                b.Use(Mat.Toon); b.UvScale = 1f;
                foreach (var (o, u, n, ln) in new[] { (new Vector3(w * 0.5f, 0, 0), Vector3.Left, Vector3.Forward, w), (new Vector3(-w * 0.5f, 0, d), Vector3.Right, Vector3.Back, w), (new Vector3(-w * 0.5f, 0, 0), Vector3.Back, Vector3.Left, d), (new Vector3(w * 0.5f, 0, d), Vector3.Forward, Vector3.Right, d) })
                    BuildingMesher.StoneRun(b, s => (o + u * s + n * (po - 0.05f), u, n), -po, ln + po, [-0.05f, 0.2f, 0.42f, pt + 0.03f], seed + (int)(ln * 10 + n.X * 3 + n.Z), 0.09f);
            }
            b.Use(Mat.Pattern("plaster")); b.UvScale = ProcTex.Metres("plaster");
            b.Box(new Vector3(0, y0 + h * 0.5f, d * 0.5f), new Vector3(w, h, d), wall);
            b.Use(Mat.Toon); b.UvScale = 1f;
            var beam = Palette.WoodDark;
            // the timber frame: rails and posts a little proud of the walls, braces on the ends
            float yMid = y0 + h * 0.62f;
            // (the rails lie a hair behind the posts they cross: never two of them in one plane)
            const float rb = 0.012f;
            foreach (float z in new[] { -bo * 0.5f, d + bo * 0.5f })
            {
                foreach (float x in new[] { -w * 0.25f, 0f, w * 0.25f })
                    b.RoundBox(new Vector3(x, y0 + h * 0.5f, z), new Vector3(bw, h, bo), br, beam, 2);
                foreach (float y in new[] { y0 + 0.2f, yMid, ry - bw * 0.5f })
                    b.RoundBox(new Vector3(0, y, z + (z < 0f ? rb : -rb)), new Vector3(w, bw, bo), br, beam, 2);
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (w * 0.5f + bo * 0.5f);
                b.RoundBox(new Vector3(x, y0 + h * 0.5f, d * 0.5f), new Vector3(bo, h, bw), br, beam, 2);
                foreach (float y in new[] { y0 + 0.2f, yMid, ry - bw * 0.5f })
                    b.RoundBox(new Vector3(x - sx * rb, y, d * 0.5f), new Vector3(bo, bw, d), br, beam, 2);
                b.RoundBeam(new Vector3(x, y0 + 0.3f, 0.25f), new Vector3(x, yMid - 0.1f, d * 0.5f - 0.15f), bo, bw * 0.85f, beam, br * 0.8f);
                b.RoundBeam(new Vector3(x, y0 + 0.3f, d - 0.25f), new Vector3(x, yMid - 0.1f, d * 0.5f + 0.15f), bo, bw * 0.85f, beam, br * 0.8f);
                // fat round posts on the corners, a little outward so they stay out of the walls' faces
                foreach (float z in new[] { 0f, d })
                {
                    var c = new Vector3(sx * (w * 0.5f + 0.08f), 0, z + (z > 0 ? 0.08f : -0.08f));
                    b.Cylinder(c + Vector3.Up * (pt - 0.05f), c + Vector3.Up * (ry - 0.01f), BuildingMesher.CornerR, BuildingMesher.CornerR, beam, 14);
                }
            }
            // the door of planks on strap hinges in a chunky frame, a lantern on each side of it
            b.RoundBox(new Vector3(0, y0 + 1.1f, -0.08f), new Vector3(1.4f, 2.2f, 0.16f), 0.06f, Palette.Wood, 2);
            b.RoundBox(new Vector3(0, y0 + 2.25f, -0.12f), new Vector3(1.7f, 0.26f, 0.26f), 0.08f, Palette.Wood, 2);
            b.RoundBox(new Vector3(0, y0 + 0.06f, -0.3f), new Vector3(1.7f, 0.14f, 0.5f), 0.04f, Palette.Stone, 2);
            using (b.Of(Finish.Wood))
                for (int i = 0; i < 5; i++) b.Box(new Vector3((i - 2) * 0.212f, y0 + 1.1f, -0.17f), new Vector3(0.2f, 1.95f, 0.06f), paint.Darkened(0.05f * (i & 1)));
            foreach (float y in new[] { 0.5f, 1.7f })
            {
                b.Box(new Vector3(-0.12f, y0 + y, -0.207f), new Vector3(0.8f, 0.07f, 0.014f), Palette.Iron);
                for (int k = 0; k < 4; k++) b.Rivet(new Vector3(-0.44f + 0.2f * k, y0 + y, -0.214f), Vector3.Forward, 0.018f, Palette.Iron.Lightened(0.2f));
            }
            b.Sphere(new Vector3(0.36f, y0 + 0.95f, -0.23f), 0.055f, Brass, 5, 8);
            foreach (float sx in Sides) BuildingMesher.WallLantern(b, new Vector3(sx * 0.95f, y0 + 1.75f, -bo), Vector3.Right, Vector3.Forward);
            // windows: leaded panes and curtains, shutters of planks, flower boxes (front and back)
            foreach (float sz in Sides)
                foreach (float wx in new[] { -2.75f, -1.45f, 1.45f, 2.75f })
                {
                    if (Mathf.Abs(wx) < 2f) continue;
                    float zf = sz < 0 ? 0f : d;
                    Vector3 n = new(0, 0, sz), u = new(-sz, 0, 0);
                    var foot = new Vector3(wx, 1.45f, zf);
                    b.RoundBox(new Vector3(wx, 2.0f, zf + sz * 0.05f), new Vector3(1.12f, 1.32f, 0.16f), 0.05f, Palette.Wood, 2);
                    b.Use(Mat.NightGlow);
                    b.Box(new Vector3(wx, 2.0f, zf + sz * 0.12f), new Vector3(0.9f, 1.1f, 0.03f), BuildingMesher.WindowLight(seed + (int)(wx * 4)));
                    b.Use(Mat.Toon);
                    BuildingMesher.Panes(b, foot, u, n, 0.9f, 1.1f, 0.137f, seed + (int)(wx * 4), true);
                    if (Rich) BuildingMesher.WindowDress(b, foot, u, n, 0.9f, 1.1f, 0.1f, seed + (int)(wx * 3 + sz), paint, 0.42f, 0.42f, true, snow);
                    b.RoundBox(new Vector3(wx, 1.36f, zf + sz * 0.14f), new Vector3(1.25f, 0.13f, 0.3f), 0.05f, Palette.Wood, 2);
                }
            // a climbing rose up a corner of each end
            if (Rich)
                foreach (float sx in Sides)
                    BuildingMesher.Vine(b, s => (new Vector3(sx * (w * 0.5f + bo), 0, s), new Vector3(0, 0, 1), new Vector3(sx, 0, 0)), sx < 0 ? 1.0f : d - 1.2f, sx * -0.04f, ry - 0.2f, seed + (int)(sx * 5), (s, y) => s > -0.1f && s < d + 0.1f, 0f, ry, 0.02f, snow);
            // the houses' puffed hip roof, a chubby chimney, and the clock over the door
            BuildingMesher.PuffyRoof(b, new Vector3(0, ry, d * 0.5f), w, d, roofCol, "rooftiles", hip: true, snow);
            b.Use(Mat.Toon); b.UvScale = 1f;
            float rise = d * 0.5f * BuildingDims.RoofPitch;
            BuildingMesher.Chimney(b, new Vector3(w * 0.28f, ry - 0.4f, d * 0.7f), rise + BuildingMesher.RoofTh + 1.0f, snow);
            b.Use(Mat.Toon); b.UvScale = 1f;
            var clock = new Vector3(0, y0 + 2.95f, -bo - 0.08f);
            b.TurnedZ(clock, P2s(0.4f, 0.08f, 0.4f, 0.02f, 0.36f, -0.02f, 0.33f, -0.02f), beam, 20);
            b.TurnedZ(clock, P2s(0.35f, -0.01f, 0.345f, -0.05f, 0.31f, -0.06f, 0.295f, -0.03f), Brass, 20);
            b.Cylinder(clock, clock - new Vector3(0, 0, 0.035f), 0.31f, 0.31f, Palette.White, 20);
            for (int k = 0; k < 12; k++) { float a = Mathf.Tau * k / 12f; b.Beam(clock + new Vector3(Mathf.Sin(a) * 0.27f, Mathf.Cos(a) * 0.27f, -0.038f), clock + new Vector3(Mathf.Sin(a) * 0.225f, Mathf.Cos(a) * 0.225f, -0.038f), k % 3 == 0 ? 0.03f : 0.014f, 0.01f, Palette.Ink); }
            b.Beam(clock - new Vector3(0, 0, 0.045f), clock + new Vector3(0, 0.21f, -0.045f), 0.03f, 0.012f, Palette.Ink);
            b.Beam(clock - new Vector3(0, 0, 0.05f), clock + new Vector3(0.12f, -0.07f, -0.05f), 0.036f, 0.012f, Palette.Ink);
            b.Sphere(clock - new Vector3(0, 0, 0.055f), 0.024f, Brass, 4, 8);
            // the town's name over the eave (RailwayFeature writes it at (0, 4.62, -0.62)): a carved board under a little roof
            foreach (float sx in Sides)
            {
                b.Beam(new Vector3(sx * 1.55f, ry - 0.1f, -0.42f), new Vector3(sx * 1.55f, ry + 1.2f, -0.42f), 0.12f, 0.12f, Palette.WoodDark);
                b.Beam(new Vector3(sx * 1.55f, ry + 1.05f, -0.42f), new Vector3(sx * 1.55f, ry + 0.75f, 0.5f), 0.09f, 0.09f, Palette.WoodDark);
                b.Spike(new Vector3(sx * 1.95f, ry + 1.32f, -0.45f), 0.3f, Brass);
            }
            b.RoundBox(new Vector3(0, 4.62f, -0.5f), new Vector3(3.7f, 0.68f, 0.1f), 0.03f, LocoGreen, 2);
            b.Border(new Vector3(0, 4.62f, -0.55f), Vector3.Right, Vector3.Forward, 3.56f, 0.56f, 0.03f, 0.012f, Brass);
            foreach (float sx in Sides) b.Arms(new Vector3(sx * 1.84f, 4.62f, -0.55f), Vector3.Right, Vector3.Forward, 0.34f, Cream);
            foreach (float sz in Sides)
            {
                Vector3 e0 = new(-2.05f, ry + 1.14f, -0.48f + sz * 0.34f), e1 = new(2.05f, ry + 1.14f, -0.48f + sz * 0.34f);
                SignRoof(b, e0, e1, new Vector3(-2.05f, ry + 1.34f, -0.48f), new Vector3(2.05f, ry + 1.34f, -0.48f), snow ? BuildingMesher.RoofSnow : roofCol, seed + (int)sz, !snow);
            }
            if (canopyDepth > 0) Canopy(b, canopyDepth, y0, snow ? BuildingMesher.RoofSnow : roofCol, seed, snow);
            return b.ToMesh();
        }

        /// <summary>One slope of a sign's little roof: the eave from e0 to e1, the ridge from r0 to r1.</summary>
        static void SignRoof(MeshBuilder b, Vector3 e0, Vector3 e1, Vector3 r0, Vector3 r1, Color c, int seed, bool moss)
        {
            if (Rich) { BuildingMesher.SmallSlope(b, e0, e1, r0, r1, c, "shingles", seed, moss); return; }
            var n = (e1 - e0).Cross(r0 - e0).Normalized(); if (n.Y < 0f) n = -n;
            b.Fan(c, n, [e0 + n * 0.05f, e1 + n * 0.05f, r1 + n * 0.05f, r0 + n * 0.05f]);
            b.Fan(Palette.Wood, -n, [e0, e1, r1, r0]);
        }

        /// <summary>The canopy over the platform: turned iron posts on stone feet with scrolled brackets, boards under courses of tiles,
        /// a striped valance along its front, lanterns and baskets of flowers under it.</summary>
        static void Canopy(MeshBuilder b, float depth, float y0, Color roofCol, int seed, bool snow)
        {
            const float cl = 15f;
            float top0 = y0 + 2.45f, top1 = top0 - 0.4f, pz = -depth + 0.35f;   // (under the clock, and under the roof's eave roll)
            int bay = 0;
            for (float x = -cl * 0.5f + 0.3f; x <= cl * 0.5f; x += 3.6f, bay++)
            {
                b.RoundBox(new Vector3(x, 0.12f, pz), new Vector3(0.36f, 0.26f, 0.36f), 0.05f, Palette.Stone, 2);
                using (b.Of(Finish.Gloss)) b.TurnedPost(new Vector3(x, 0.24f, pz), top1 - 0.3f, 0.12f, LocoGreen, 12);
                foreach (var d in new[] { Vector3.Right, Vector3.Left, Vector3.Back })
                {
                    if (x + d.X < -cl * 0.5f || x + d.X > cl * 0.5f) continue;
                    var foot = new Vector3(x, top1 - 0.75f, pz) + d * 0.07f;
                    b.Arch(foot, d, 0.7f, 0.66f, 0.03f, 0.04f, LocoGreen);
                    if (!Rich) continue;
                    // a scroll in the bracket's corner
                    Vector3 S(float r, float t) => foot + d * (0.2f + r * Mathf.Cos(t)) + Vector3.Up * (0.52f + r * Mathf.Sin(t));
                    var scroll = new Vector3[14];
                    for (int k = 0; k < 14; k++) scroll[k] = S(0.13f - 0.0075f * k, 0.6f + k * 0.62f);
                    var rr = new float[14]; Array.Fill(rr, 0.014f);
                    b.Sweep(scroll, rr, rr, Brass, 5, up: new[] { d.Cross(Vector3.Up) });
                }
                b.RoundBeam(new Vector3(x, top1 - 0.03f, pz), new Vector3(x, top0 - 0.05f, -0.1f), 0.12f, 0.12f, Palette.Wood, 0.03f);
                if (x + 1.8f < cl * 0.5f)
                {
                    var under = new Vector3(x + 1.8f, top1 + 0.02f, pz + 0.1f);
                    if ((bay & 1) == 0) BuildingMesher.HangingBasket(b, under, seed + bay, snow, 0.45f); else b.HangingLantern(under, 0.12f, 1.2f);
                }
            }
            b.RoundBeam(new Vector3(-cl * 0.5f + 0.05f, top1 - 0.02f, pz), new Vector3(cl * 0.5f - 0.05f, top1 - 0.02f, pz), 0.14f, 0.14f, Palette.Wood, 0.03f);
            Vector3 a0 = new(0, top0 + 0.02f, 0.05f), a1 = new(0, top1 + 0.02f, -depth);
            var dir = a0 - a1;
            var n = Vector3.Right.Cross(dir).Normalized(); if (n.Y < 0f) n = -n;
            Vector3 At(float u, float t) => a1 + dir * t + Vector3.Right * (Mathf.Lerp(-cl * 0.5f, cl * 0.5f, u)) + n * 0.02f;
            b.Use(Mat.Pattern("planks")); b.UvScale = ProcTex.Metres("planks");
            b.Quad(At(0, 0), At(1, 0), At(1, 1), At(0, 1), Palette.WoodLight, -n);
            b.Use(Mat.Toon); b.UvScale = 1f;
            const float th = 0.12f;
            b.Quad(At(0, 0) + n * th, At(1, 0) + n * th, At(1, 1) + n * th, At(0, 1) + n * th, roofCol.Darkened(Rich ? 0.3f : 0f), n);
            if (Rich) BuildingMesher.Tiles(b, At, _ => n, _ => th, "rooftiles", roofCol, seed, !snow);
            b.Beam(At(0, 0) + n * 0.06f, At(1, 0) + n * 0.06f, 0.1f, 0.16f, Palette.Wood);
            foreach (float u in new[] { 0f, 1f }) b.Beam(At(u, 0) + n * 0.09f, At(u, 1) + n * 0.09f, 0.1f, 0.22f, Palette.Wood);
            b.Valance(At(0, 0) + new Vector3(0, 0.0f, -0.062f), At(1, 0) + new Vector3(0, 0.0f, -0.062f), Vector3.Forward, 0.26f, 0.34f, LocoGreen, Cream);
        }

        /// <summary>A station name board (the label is a Label3D the caller adds at y = 2.15): turned posts on stone feet, a cream field
        /// in a green frame with brass beading, a little shingled roof, spikes, leaves round a foot.</summary>
        public static void NameBoard(MeshBuilder b)
        {
            foreach (float sx in Sides)
            {
                float x = sx * 1.3f;
                b.RoundBox(new Vector3(x, 0.1f, 0), new Vector3(0.32f, 0.24f, 0.32f), 0.05f, Palette.Stone, 2);
                using (b.Of(Finish.Gloss)) b.TurnedPost(new Vector3(x, 0.2f, 0), 2.35f, 0.085f, LocoGreen, 10);
                b.Spike(new Vector3(x, 2.68f, 0), 0.26f, Brass);
                b.Arch(new Vector3(x - sx * 0.05f, 1.35f, 0), new Vector3(-sx, 0, 0), 0.5f, 0.46f, 0.025f, 0.035f, LocoGreen);
            }
            using (b.Of(Finish.Gloss))
            {
                b.RoundBox(new Vector3(0, 2.15f, 0), new Vector3(2.5f, 0.66f, 0.07f), 0.025f, LocoGreen, 2);
                foreach (float s in Sides) b.Box(new Vector3(0, 2.15f, s * 0.03f), new Vector3(2.26f, 0.46f, 0.03f), Cream);
            }
            foreach (float s in Sides) b.Border(new Vector3(0, 2.15f, s * 0.035f), Vector3.Right, new Vector3(0, 0, s), 2.36f, 0.54f, 0.03f, 0.016f, Brass);
            foreach (float s in Sides) SignRoof(b, new Vector3(-1.5f, 2.52f, s * 0.24f), new Vector3(1.5f, 2.52f, s * 0.24f), new Vector3(-1.5f, 2.68f, 0), new Vector3(1.5f, 2.68f, 0), Palette.Hex("#8a5a3a"), 7 + (int)s, false);
        }

        /// <summary>A level crossing's warning sign: a white St Andrew's cross with red edges, bolted to a post with a stone foot and a
        /// spike; a lantern hangs beside it.</summary>
        public static void Crossbuck(MeshBuilder b)
        {
            b.RoundBox(new Vector3(0, 0.08f, 0), new Vector3(0.3f, 0.26f, 0.3f), 0.05f, Palette.Stone, 2);
            b.Cylinder(new Vector3(0, 0.1f, 0), new Vector3(0, 2.35f, 0), 0.065f, 0.055f, Palette.White, 10);
            foreach (float y in new[] { 0.5f, 1.2f }) b.Cylinder(new Vector3(0, y, 0), new Vector3(0, y + 0.22f, 0), 0.068f, 0.066f, WheelRed, 10, false, false);
            b.Spike(new Vector3(0, 2.35f, 0), 0.26f, Brass);
            foreach (float a in new[] { 0.6f, -0.6f })
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, a), new Vector3(0, 2.05f, a > 0 ? -0.07f : -0.1f))))
                {
                    b.RoundBox(Vector3.Zero, new Vector3(1.2f, 0.21f, 0.035f), 0.012f, WheelRed, 1);
                    b.Box(new Vector3(0, 0, -0.012f), new Vector3(1.08f, 0.13f, 0.03f), Palette.White);
                    foreach (float s in Sides) b.Rivet(new Vector3(s * 0.48f, 0, -0.027f), Vector3.Forward, 0.02f, Palette.Iron);
                }
            b.Rivet(new Vector3(0, 2.05f, -0.13f), Vector3.Forward, 0.035f, Palette.Iron);
            b.Pipe(new Vector3[] { new(0.05f, 1.5f, 0), new(0.16f, 1.6f, 0), new(0.3f, 1.58f, 0), new(0.34f, 1.5f, 0) }, 0.014f, Palette.Iron, 8, 5);
            b.HangingLantern(new Vector3(0.34f, 1.5f, 0), 0.02f, 0.9f);
        }
    }
}
