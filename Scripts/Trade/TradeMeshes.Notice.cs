// Today's notice on the notice boards (NoticeFeature.cs), sketched in tools/blender_sketch/trade.py (view "notice"): a
// sheet bigger and yellower than the others on the board, its lower corners curling up, a red band over it, the wanted
// thing itself pressed flat like a painting of it, three coins (it pays triple) and a wax seal.
// Its middle is the origin and its front looks along -Z, as the board's does.
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;

namespace Hearthwick.Trade
{
    public static partial class TradeMeshes
    {
        /// <summary>Where the sheet hangs in the board's frame (PropMeshes.NoticeBoard): over the old ones and their pins, a little askew.</summary>
        public static readonly Transform3D NoticeHangs = new(new Basis(Vector3.Back, Mathf.DegToRad(-2.5f)), new Vector3(0f, 1.24f, -0.078f));

        public static Mesh NoticeSheet => Made("notice", NoticePaper);

        /// <summary>The thing wanted, as it is on the sheet.</summary>
        public static Node3D NoticeThing(string item)
        {
            var n = BagArt.Make(item) ?? new Node3D();
            float k = 0.30f / BagArt.Height(item);
            n.Transform = new Transform3D(Basis.FromScale(V(k, k, k * 0.22f)), V(0f, -0.05f, -0.05f));
            return n;
        }

        static void CoinFlat(MeshBuilder b, float x, float y, float z, float r)
        {
            b.Cylinder(V(x, y, z), V(x, y, z - 0.012f), r, r, GoldD, 12);
            b.Cylinder(V(x, y, z - 0.012f), V(x, y, z - 0.016f), r * 0.8f, r * 0.8f, Gold, 12);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Tau * k / 5f + Mathf.Pi / 2f, px = x + Mathf.Cos(a) * r * 0.3f, py = y + Mathf.Sin(a) * r * 0.3f;
                b.Cylinder(V(px, py, z - 0.016f), V(px, py, z - 0.019f), r * 0.17f, r * 0.17f, GoldD, 6);
            }
        }

        static void NoticePaper(MeshBuilder b)
        {
            Color sheet = C("#ffd870"), edge = C("#dfa83c"), seal = C("#c8452f"), sealD = C("#9c2f24"), dash = C("#fff2d0");
            const float W = 0.62f, High = 0.84f;
            const int N = 6, M = 8;
            static Vector3 At(int i, int j, float back)
            {
                float u = i / (float)N * 2f - 1f, v = j / (float)M, curl = Mathf.Max(0f, Mathf.Abs(u) - 0.45f) * Mathf.Max(0f, v - 0.7f) * 1.6f;
                return V(u * W / 2f, High / 2f - v * High, -0.012f - curl + back);
            }
            for (int j = 0; j < M; j++)
                for (int i = 0; i < N; i++)
                {
                    var c = Shade(sheet, (H(810, j * 9 + i) - 0.5f) * 0.05f);
                    if (i is 0 or N - 1 || j is 0 or M - 1) c = c.Lerp(edge, 0.28f);
                    Vector3 p0 = At(i, j, 0f), p1 = At(i + 1, j, 0f), p2 = At(i + 1, j + 1, 0f), p3 = At(i, j + 1, 0f);
                    var front = (p1 - p0).Cross(p3 - p0).Normalized();
                    if (front.Z > 0f) front = -front;
                    b.Quad(p0, p1, p2, p3, c, front);
                    var back = V(0f, 0f, 0.004f);
                    b.Quad(p0 + back, p1 + back, p2 + back, p3 + back, edge, -front);
                }
            b.RoundBox(V(0f, 0.335f, -0.018f), V(0.62f, 0.1f, 0.014f), 0.005f, seal, 1);
            foreach (float x in new[] { -0.22f, 0f, 0.22f }) b.RoundBox(V(x, 0.335f, -0.027f), V(0.15f, 0.022f, 0.006f), 0.002f, dash, 1);
            foreach (float x in new[] { -0.27f, 0.27f }) b.Sphere(V(x, 0.385f, -0.03f), 0.022f, Iron, 5, 8);
            foreach (float x in new[] { -0.13f, 0f, 0.13f }) CoinFlat(b, x, -0.17f, -0.014f, 0.055f);
            // the seal on its two ribbons
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = V(s * 0.005f, -0.3f, -0.022f), e = V(s * 0.055f, -0.29f, -0.022f), f = V(s * 0.10f, -0.47f, -0.04f), g = V(s * 0.035f, -0.49f, -0.04f), back = V(0f, 0f, 0.002f);
                b.Quad(a, e, f, g, sealD, Vector3.Forward);
                b.Quad(a + back, e + back, f + back, g + back, sealD, Vector3.Back);
            }
            b.Cylinder(V(0f, -0.31f, -0.016f), V(0f, -0.31f, -0.042f), 0.06f, 0.05f, seal, 9);
            b.Cylinder(V(0f, -0.31f, -0.042f), V(0f, -0.31f, -0.046f), 0.032f, 0.03f, Shade(seal, 0.15f), 9);
        }
    }
}
