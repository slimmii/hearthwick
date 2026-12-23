// The great trident Pearlspire is built round, and the keep about its shaft (sketched in tools/blender_sketch/nereids.py:
// great_trident, trident_keep). Seen from the shore it is what one sees of the palace: a fluted marble shaft wound with a
// spiral of sea-glass, a gold collar, a crescent crossbar, three gold prongs ending in leaf blades, a scallop crest on either
// face with the great pearl before it. The sea-glass (Tide) traces the blades, rings their sockets, runs along the crescent
// and round the collar, and shines at night, as the pearl does: so it is seen from afar by night as well as by day. The keep
// steps up round the shaft in drums with windows, each under a gallery of columns, to a ring roof of glazed tiles.
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nereids.Model;
using Hearthwick.World;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nereids
{
    public static partial class PalaceMeshes
    {
        const float HighWard = NereidPalace.HighWard;

        /// <summary>A blade about the middle of its foot, pointing up, its faces looking along -Z and +Z: a leaf with a midrib
        /// and two small barbs at its foot, a line of sea-glass tracing it and a drop of it where its faces meet.</summary>
        static void Spearhead(MeshBuilder b, float L, float w, float t)
        {
            Vector3[] o = { V(-w * 0.3f, 0f, 0f), V(-w, L * 0.3f, 0f), V(-w * 0.55f, L * 0.66f, 0f), V(0f, L, 0f), V(w * 0.55f, L * 0.66f, 0f), V(w, L * 0.3f, 0f), V(w * 0.3f, 0f, 0f) };
            foreach (float zz in new[] { -t, t })
            {
                var apex = V(0f, L * 0.32f, zz);
                var inner = V(0f, L * 0.4f, -zz);
                for (int k = 0; k + 1 < o.Length; k++) Tri(b, apex, o[k], o[k + 1], (k is 2 or 3) == (zz < 0f) ? GoldL : Gold, inner);
                Tri(b, apex, o[^1], o[0], GoldD, inner);
                var lift = V(0f, 0f, zz > 0f ? 0.06f : -0.06f);
                Glowing(b, () =>
                {
                    for (int k = 0; k + 1 < o.Length; k++)
                    {
                        Vector3 P(int j, float f) => apex + (o[k + j] - apex) * f + lift;
                        Quad(b, P(0, 0.56f), P(1, 0.56f), P(1, 0.71f), P(0, 0.71f), Tide, inner);
                    }
                    b.Sphere(apex + lift * 2f, w * 0.16f, Tide, 5, 8);
                });
            }
            foreach (int sg in Sides)
            {
                Tri(b, V(sg * w * 0.3f, 0f, -t * 0.4f), V(sg * w * 0.95f, -L * 0.2f, 0f), V(sg * w * 0.62f, L * 0.18f, 0f), GoldD, V(sg * w * 0.6f, 0f, t));
                Tri(b, V(sg * w * 0.3f, 0f, t * 0.4f), V(sg * w * 0.62f, L * 0.18f, 0f), V(sg * w * 0.95f, -L * 0.2f, 0f), GoldD, V(sg * w * 0.6f, 0f, -t));
            }
        }

        /// <summary>The trident the palace is built round (about the keep's axis, heights over the sea), some 128 m to its
        /// middle tip.</summary>
        public static void Trident(MeshBuilder b)
        {
            const float R = PalacePlan.ShaftR, C = PalacePlan.Collar, bar = PalacePlan.Cross;
            b.Turned(Vector3.Zero, new Vector2[] { new(R * 1.1f, -8f), new(R, -6f), new(R * 0.94f, C) }, Marble, 24, 0.5f, 990, null, j => j % 2 == 1 ? 1f : 0.9f);
            for (float y = 48f; y < C - 2f; y += 7f)
                b.Turned(Vector3.Zero, new Vector2[] { new(R * 0.95f, y), new(R * 1.12f, y + 0.35f), new(R * 1.12f, y + 1.3f), new(R * 0.95f, y + 1.65f) }, Gold, 24, 0.4f, 991 + (int)y, Rows(GoldD, GoldL, GoldD));
            // the spiral of sea-glass up the shaft
            var helix = new List<Vector3>();
            for (int k = 0; k <= 80; k++) { float a = 2f * Mathf.Tau * k / 80f; helix.Add(V(Mathf.Cos(a) * R, 46f + 24f * a / (2f * Mathf.Tau), Mathf.Sin(a) * R)); }
            Glowing(b, () => b.Tube(helix, 0.42f, Tide, 6));
            b.Turned(Vector3.Zero, new Vector2[] { new(R * 0.94f, C), new(R * 1.45f, C + 2.2f), new(R * 1.25f, C + 4f), new(R * 1.55f, C + 5.6f), new(R * 0.9f, bar + 1f) }, Gold, 24, 0.4f, 995, Rows(GoldD, GoldL, Gold, GoldL, GoldL));
            Glowing(b, () => b.Turned(Vector3.Zero, new Vector2[] { new(R * 1.32f, C + 3.3f), new(R * 1.42f, C + 3.8f), new(R * 1.32f, C + 4.3f) }, Tide, 24, 0.6f, 994));
            // the crescent crossbar, a line of sea-glass along either face of it
            var cross = new List<Vector3>(); var rad = new List<float>();
            for (int k = 0; k <= 20; k++)
            {
                float u = k / 10f - 1f;
                cross.Add(V(PalacePlan.CrossHalf * u, bar + PalacePlan.CrossRise * u * u, 0f));
                rad.Add(1.6f + 0.9f * Mathf.Pow(1f - Mathf.Abs(u), 1.5f));
            }
            b.Limb(cross, rad, Gold, 12, 0.6f, 996, twist: 0f);
            Glowing(b, () =>
            {
                foreach (int sz in Sides)
                {
                    var line = new List<Vector3>();
                    for (int k = 0; k < cross.Count; k++) line.Add(cross[k] + V(0f, 0f, sz * rad[k] * 0.97f));
                    b.Tube(line, 0.4f, Tide, 6);
                }
            });
            // the prongs, their sockets ringed with sea-glass, their blades
            foreach (int sg in Sides)
            {
                float x = sg * PalacePlan.CrossHalf, y0 = bar + PalacePlan.CrossRise;
                b.Turned(V(x, 0f, 0f), new Vector2[] { new(1.7f, y0 - 0.8f), new(2.4f, y0 + 0.8f), new(1.6f, y0 + 2.2f) }, GoldL, 14, 0.4f, 997 + sg, Rows(Gold, GoldL));
                b.Limb(new[] { V(x, y0 + 1f, 0f), V(x + sg * 0.9f, 96f, 0f), V(x + sg * 0.6f, 104f, 0f), V(x - sg * 0.2f, 108.5f, 0f) }, new[] { 1.5f, 1.4f, 1.3f, 1.2f }, Gold, 10, 0.6f, 998 + sg, twist: 0f);
                Glowing(b, () => b.Turned(V(x - sg * 0.2f, 0f, 0f), new Vector2[] { new(1.25f, 107.2f), new(1.6f, 107.7f), new(1.25f, 108.2f) }, Tide, 12, 0.6f, 1005 + sg));
                using (b.PushXf(Turn(V(x - sg * 0.2f, 108f, 0f), Vector3.Back, sg * 4f))) Spearhead(b, 13f, 3.3f, 1f);
            }
            b.Limb(new[] { V(0f, bar, 0f), V(0f, 96f, 0f), V(0f, 106f, 0f), V(0f, 112.5f, 0f) }, new[] { 2.1f, 1.8f, 1.65f, 1.5f }, Gold, 12, 0.6f, 1002, twist: 0f);
            Glowing(b, () => b.Turned(Vector3.Zero, new Vector2[] { new(1.55f, 111f), new(1.95f, 111.6f), new(1.55f, 112.2f) }, Tide, 12, 0.6f, 1007));
            using (b.PushXf(V(0f, 112f, 0f))) Spearhead(b, PalacePlan.Tip - 112f, 4.1f, 1.25f);
            // the crest on either face, the great pearl before it
            foreach (float face in new[] { 0f, 180f })
                using (b.PushXf(Vector3.Zero, face))
                {
                    Scallop(b, V(0f, bar - 3f, -2.6f), 12f, 15, new[] { Nacre, NacreP, NacreB }, 82f);
                    PearlAt(b, V(0f, PalacePlan.PearlY, -PalacePlan.PearlOut), PalacePlan.PearlR, 10, 16);
                    b.Turned(V(0f, 0f, -PalacePlan.PearlOut), new Vector2[] { new(2.2f, bar - 0.4f), new(3.3f, bar + 1f), new(2.6f, bar + 1.8f), new(0f, bar + 1.7f) }, Gold, 16, 0.4f, 1004 + (int)face, Rows(GoldD, GoldL, Gold));
                }
        }

        /// <summary>The keep about the trident's shaft on the high ward: a moulded plinth, two fluted drums with windows, each
        /// under a gallery of columns round a drum of nacre and a balustrade, a third gallery round the shaft itself, a ring
        /// roof of glazed tiles up to it with gold ribs.</summary>
        public static void Keep(MeshBuilder b)
        {
            b.Turned(Vector3.Zero, new Vector2[] { new(PalacePlan.KeepFoot, HighWard - 2f), new(10.6f, HighWard + 0.8f), new(11.1f, HighWard + 1f), new(11.1f, HighWard + 1.8f), new(PalacePlan.KeepR, HighWard + 2.1f) }, Marble, 32, 0.3f, 300, Rows(MarbleD, MarbleL, Gold, MarbleL, MarbleL));
            // (radius, drum from, drum to, gallery to, the next drum's radius)
            var tiers = new (float R, float Y0, float Y1, float G1, float Inner)[] { (PalacePlan.KeepR, HighWard + 2.1f, 16f, 22.5f, 7f), (7f, 23.3f, 32f, 38.5f, 5.6f) };
            for (int n = 0; n < tiers.Length; n++)
            {
                var (r, y0, y1, g1, inner) = tiers[n];
                b.Turned(Vector3.Zero, new Vector2[] { new(r, y0), new(r * 0.98f, y1) }, Marble, 32, 0.5f, 301 + n, null, Fluted);
                int k = 0;
                for (float y = y0 + 1.6f; y + 4.2f < y1 - 0.6f; y += 5.8f, k++)
                    for (int j = 0; j < 12; j++)
                    {
                        if ((j + k) % 2 == 1) continue;
                        float a = Mathf.Tau * (j + 0.25f) / 12f;
                        using (b.PushXf(V(Mathf.Cos(a) * r * 0.985f, y, Mathf.Sin(a) * r * 0.985f), YawOut(Mathf.Cos(a), Mathf.Sin(a)))) Window(b, 1.6f, 4f, 0.35f);
                    }
                b.Turned(Vector3.Zero, new Vector2[] { new(r * 0.98f, y1), new(r * 1.12f, y1 + 0.4f), new(r * 1.14f, y1 + 0.9f), new(r * 0.9f, y1 + 0.9f) }, MarbleL, 32, 0.3f, 303 + n, Rows(MarbleL, Gold, MarbleL));
                int ncol = Mathf.RoundToInt(Mathf.Tau * r / 2.2f);
                for (int j = 0; j < ncol; j++)
                {
                    float a = Mathf.Tau * (j + 0.5f) / ncol;
                    Column(b, Mathf.Cos(a) * r * 0.97f, Mathf.Sin(a) * r * 0.97f, y1 + 0.9f, g1 - 0.3f, n == 0 ? 0.42f : 0.36f, 310 + n * 40 + j);
                }
                using (b.Of(Finish.Gloss)) b.Turned(Vector3.Zero, new Vector2[] { new(inner * 0.92f, y1 + 0.9f), new(inner * 0.92f, g1) }, NacreB, 24, 0.5f, 305 + n);
                b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.05f, g1 - 0.3f), new(r * 1.09f, g1 + 0.3f), new(r * 1.09f, g1 + 0.8f), new(inner, g1 + 0.8f) }, MarbleL, 32, 0.3f, 306 + n, Rows(MarbleL, Gold, MarbleL));
                BalustradeRing(b, r * 1.04f, g1 + 0.8f, 320 + n);
            }
            const float rr = 5.6f, gy0 = 39.3f, gy1 = 45.5f;
            for (int j = 0; j < 14; j++)
            {
                float a = Mathf.Tau * (j + 0.5f) / 14f;
                Column(b, Mathf.Cos(a) * rr * 0.96f, Mathf.Sin(a) * rr * 0.96f, gy0, gy1 - 0.3f, 0.32f, 400 + j);
            }
            const float sr = PalacePlan.ShaftR;
            b.Turned(Vector3.Zero, new Vector2[] { new(rr * 1.06f, gy1 - 0.3f), new(rr * 1.1f, gy1 + 0.3f), new(rr * 1.1f, gy1 + 0.8f), new(rr * 0.9f, gy1 + 0.8f), new(sr * 1.3f, gy1 + 3.4f), new(sr * 0.98f, PalacePlan.KeepTop) }, Aqua, 32, 0.4f, 308, Rows(MarbleL, Gold, AquaD, Aqua, AquaL, AquaL));
            for (int j = 0; j < 16; j++)
            {
                float a = Mathf.Tau * j / 16f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                b.Tube(new[] { V(c * rr * 0.91f, gy1 + 0.82f, s * rr * 0.91f), V(c * sr * 1.31f, gy1 + 3.42f, s * sr * 1.31f), V(c * sr * 0.99f, PalacePlan.KeepTop + 0.02f, s * sr * 0.99f) }, 0.13f, Gold, 4);
            }
        }
    }
}
