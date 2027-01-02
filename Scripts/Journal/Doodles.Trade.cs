// The drawings of the journal's chapter about the trade: what there is to find and sell (BagItems), the traders (the sign on
// their wagon: Trade/TradeMeshes.Wagons.cs), a coin with a price in it, and the icons of the deeds. Drawn the way Doodles.cs says.
// A new thing to sell: one more case in Find.
using Godot;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Trade.Model;

namespace Hearthwick.Journal
{
    public static partial class Doodles
    {
        static readonly Color Coins = Palette.Hex("#f2c14e"), LeafGreen = Palette.Hex("#5f9a4b"), Straw = Palette.Hex("#d9a648"), Clay = Palette.Hex("#c8743c"), PearlPink = Palette.Hex("#e6b9c4"), NacreBlue = Palette.Hex("#8fc9c9");

        /// <summary>A corked bottle with water from a spring in it, or with the northern lights and a few stars.</summary>
        static void Flask(Sketch k, bool full, bool stars)
        {
            k.C(0.42f, 0.2f, 0.41f, 0.3f, 0.36f, 0.36f, 0.26f, 0.45f, 0.23f, 0.56f, 0.23f, 0.84f, 0.29f, 0.92f, 0.5f, 0.93f, 0.71f, 0.92f, 0.77f, 0.84f, 0.77f, 0.56f, 0.74f, 0.45f, 0.64f, 0.36f, 0.59f, 0.3f, 0.58f, 0.2f);
            k.E(0.5f, 0.19f, 0.11f, 0.025f); k.L(0.42f, 0.17f, 0.4f, 0.07f, 0.6f, 0.07f, 0.58f, 0.17f);
            k.C(0.4f, 0.31f, 0.5f, 0.34f, 0.6f, 0.31f); k.C(0.39f, 0.34f, 0.5f, 0.37f, 0.61f, 0.34f);
            if (!full) return;
            k.C(0.25f, 0.5f, 0.38f, 0.53f, 0.5f, 0.5f, 0.62f, 0.47f, 0.75f, 0.5f);
            k.Fill(Palette.Hex("#c9a26a"), 40f, false, 0.42f, 0.16f, 0.41f, 0.08f, 0.59f, 0.08f, 0.58f, 0.16f);
            if (stars)
            {
                foreach (var (x, y) in new[] { (0.35f, 0.6f), (0.6f, 0.58f), (0.68f, 0.72f), (0.33f, 0.82f), (0.52f, 0.86f) }) { k.L(x - 0.03f, y, x + 0.03f, y); k.L(x, y - 0.035f, x, y + 0.035f); }
                k.C(0.25f, 0.72f, 0.38f, 0.64f, 0.5f, 0.74f, 0.62f, 0.8f, 0.75f, 0.68f);
                k.Fill(Palette.Hex("#3f56b8"), -40f, true, 0.25f, 0.51f, 0.5f, 0.51f, 0.75f, 0.51f, 0.75f, 0.84f, 0.5f, 0.91f, 0.25f, 0.84f);
                k.Fill(Palette.Hex("#3fae8a"), 80f, true, 0.26f, 0.72f, 0.38f, 0.65f, 0.5f, 0.74f, 0.62f, 0.8f, 0.74f, 0.69f, 0.74f, 0.58f, 0.6f, 0.66f, 0.42f, 0.56f, 0.26f, 0.62f);
                return;
            }
            // (a drop on its label, and one running down the cold glass)
            k.L(0.32f, 0.6f, 0.68f, 0.6f, 0.68f, 0.84f, 0.32f, 0.84f, 0.32f, 0.6f); k.C(0.5f, 0.64f, 0.44f, 0.74f, 0.47f, 0.8f, 0.53f, 0.8f, 0.56f, 0.74f, 0.5f, 0.64f);
            k.C(0.84f, 0.5f, 0.81f, 0.56f, 0.84f, 0.59f, 0.87f, 0.56f, 0.84f, 0.5f);
            k.Fill(Palette.Hex("#6cc0e6"), -40f, false, 0.25f, 0.51f, 0.75f, 0.51f, 0.75f, 0.59f, 0.25f, 0.59f); k.Fill(Palette.Hex("#6cc0e6"), -40f, false, 0.25f, 0.85f, 0.75f, 0.85f, 0.7f, 0.91f, 0.3f, 0.91f);
        }

        /// <summary>Something to find and sell, by its item.</summary>
        public static void Find(Pencil pen, string id, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known);
            switch (id)
            {
                case BagItems.Apple:
                    k.Loop(0.5f, 0.32f, 0.66f, 0.25f, 0.82f, 0.34f, 0.85f, 0.55f, 0.75f, 0.78f, 0.6f, 0.88f, 0.5f, 0.84f, 0.4f, 0.88f, 0.25f, 0.78f, 0.15f, 0.55f, 0.18f, 0.34f, 0.34f, 0.25f);
                    k.C(0.5f, 0.36f, 0.5f, 0.22f, 0.56f, 0.1f);
                    k.C(0.53f, 0.2f, 0.66f, 0.06f, 0.82f, 0.1f, 0.72f, 0.21f, 0.53f, 0.2f);
                    if (!known) break;
                    k.C(0.42f, 0.34f, 0.5f, 0.38f, 0.58f, 0.34f); k.C(0.25f, 0.5f, 0.27f, 0.4f, 0.34f, 0.35f);
                    k.Fill(Palette.Hex("#e0453a"), -40f, true, 0.5f, 0.35f, 0.66f, 0.27f, 0.82f, 0.36f, 0.83f, 0.55f, 0.74f, 0.77f, 0.6f, 0.86f, 0.5f, 0.82f, 0.4f, 0.86f, 0.26f, 0.77f, 0.17f, 0.55f, 0.2f, 0.36f, 0.34f, 0.27f);
                    k.Fill(LeafGreen, 30f, true, 0.54f, 0.2f, 0.66f, 0.08f, 0.8f, 0.11f, 0.71f, 0.2f);
                    break;
                case BagItems.Cabbage:
                    // the head, and the leaves it sits in
                    k.Loop(0.5f, 0.16f, 0.7f, 0.22f, 0.79f, 0.42f, 0.73f, 0.64f, 0.5f, 0.74f, 0.27f, 0.64f, 0.21f, 0.42f, 0.3f, 0.22f);
                    k.C(0.22f, 0.48f, 0.08f, 0.5f, 0.05f, 0.66f, 0.14f, 0.78f, 0.3f, 0.86f, 0.5f, 0.88f, 0.7f, 0.86f, 0.86f, 0.78f, 0.95f, 0.66f, 0.92f, 0.5f, 0.78f, 0.48f);
                    if (!known) break;
                    k.C(0.5f, 0.74f, 0.47f, 0.5f, 0.52f, 0.2f); k.C(0.48f, 0.56f, 0.36f, 0.46f, 0.32f, 0.32f); k.C(0.48f, 0.5f, 0.62f, 0.42f, 0.66f, 0.28f); k.C(0.49f, 0.66f, 0.6f, 0.6f, 0.7f, 0.5f);
                    k.C(0.5f, 0.87f, 0.3f, 0.78f, 0.14f, 0.62f); k.C(0.5f, 0.87f, 0.72f, 0.78f, 0.86f, 0.62f);
                    k.Fill(Palette.Hex("#8e4a94"), -40f, true, 0.5f, 0.17f, 0.7f, 0.23f, 0.78f, 0.42f, 0.72f, 0.63f, 0.5f, 0.73f, 0.28f, 0.63f, 0.22f, 0.42f, 0.31f, 0.23f);
                    k.Fill(Palette.Hex("#5f8a78"), 50f, true, 0.22f, 0.5f, 0.08f, 0.52f, 0.07f, 0.66f, 0.16f, 0.77f, 0.5f, 0.87f, 0.84f, 0.77f, 0.93f, 0.66f, 0.92f, 0.52f, 0.78f, 0.5f, 0.7f, 0.68f, 0.5f, 0.76f, 0.3f, 0.68f);
                    break;
                case BagItems.Pumpkin:
                    Pumpkin(k, known);
                    break;
                case BagItems.Nacre:
                    // the half of a shell, its inside up
                    k.Loop(0.14f, 0.62f, 0.1f, 0.42f, 0.24f, 0.24f, 0.46f, 0.16f, 0.7f, 0.2f, 0.88f, 0.36f, 0.92f, 0.56f, 0.78f, 0.74f, 0.54f, 0.84f, 0.3f, 0.8f);
                    k.Loop(0.22f, 0.6f, 0.19f, 0.44f, 0.3f, 0.31f, 0.48f, 0.25f, 0.68f, 0.28f, 0.81f, 0.4f, 0.83f, 0.54f, 0.72f, 0.67f, 0.53f, 0.75f, 0.34f, 0.72f);
                    if (!known) break;
                    k.C(0.3f, 0.6f, 0.34f, 0.44f, 0.5f, 0.36f, 0.68f, 0.4f); k.C(0.4f, 0.66f, 0.44f, 0.53f, 0.56f, 0.47f, 0.7f, 0.5f);
                    k.L(0.86f, 0.14f, 0.92f, 0.08f); k.L(0.78f, 0.1f, 0.8f, 0.03f); k.L(0.91f, 0.22f, 0.98f, 0.2f);
                    k.Fill(NacreBlue, -40f, true, 0.22f, 0.6f, 0.2f, 0.44f, 0.31f, 0.32f, 0.48f, 0.26f, 0.62f, 0.28f, 0.5f, 0.45f, 0.34f, 0.7f);
                    k.Fill(PearlPink, 40f, true, 0.62f, 0.28f, 0.8f, 0.4f, 0.82f, 0.54f, 0.71f, 0.66f, 0.53f, 0.74f, 0.36f, 0.7f, 0.5f, 0.46f);
                    break;
                case BagItems.Pearl: case BagItems.BlackPearl:
                {
                    bool black = id == BagItems.BlackPearl;
                    k.E(0.5f, 0.46f, 0.25f, 0.25f);
                    // on its shell
                    k.C(0.08f, 0.66f, 0.2f, 0.82f, 0.5f, 0.92f, 0.8f, 0.82f, 0.92f, 0.66f, 0.78f, 0.7f, 0.72f, 0.62f); k.C(0.28f, 0.62f, 0.22f, 0.7f, 0.08f, 0.66f);
                    if (!known) break;
                    k.C(0.34f, 0.42f, 0.38f, 0.32f, 0.48f, 0.27f); k.E(0.41f, 0.37f, 0.025f, 0.025f);
                    k.C(0.36f, 0.72f, 0.38f, 0.82f); k.C(0.5f, 0.73f, 0.5f, 0.88f); k.C(0.64f, 0.72f, 0.62f, 0.82f);
                    k.L(0.83f, 0.24f, 0.91f, 0.17f); k.L(0.74f, 0.14f, 0.78f, 0.05f); k.L(0.17f, 0.24f, 0.09f, 0.17f); k.L(0.26f, 0.14f, 0.22f, 0.05f);
                    if (black) { k.FillE(Palette.Hex("#2f2a44"), -40f, 0.5f, 0.46f, 0.24f, 0.24f); k.FillE(Palette.Hex("#3f6f66"), 40f, 0.53f, 0.5f, 0.17f, 0.16f); k.Fill(Palette.Hex("#8a5fb0"), 20f, true, 0.1f, 0.67f, 0.22f, 0.8f, 0.5f, 0.9f, 0.78f, 0.8f, 0.9f, 0.67f, 0.74f, 0.71f, 0.5f, 0.75f, 0.26f, 0.71f); }
                    else { k.FillE(PearlPink, 30f, 0.55f, 0.52f, 0.16f, 0.15f); k.Fill(StoneGrey, -40f, true, 0.1f, 0.67f, 0.22f, 0.8f, 0.5f, 0.9f, 0.78f, 0.8f, 0.9f, 0.67f, 0.74f, 0.71f, 0.5f, 0.75f, 0.26f, 0.71f); }
                    break;
                }
                case BagItems.Beans:
                    // a pod, and one open with its beans
                    k.C(0.1f, 0.3f, 0.26f, 0.16f, 0.5f, 0.2f, 0.72f, 0.36f, 0.9f, 0.62f, 0.94f, 0.72f); k.C(0.1f, 0.3f, 0.3f, 0.34f, 0.5f, 0.4f, 0.7f, 0.56f, 0.94f, 0.72f);
                    k.C(0.06f, 0.52f, 0.22f, 0.44f, 0.4f, 0.54f, 0.56f, 0.72f, 0.7f, 0.92f); k.C(0.06f, 0.52f, 0.16f, 0.7f, 0.34f, 0.84f, 0.54f, 0.92f, 0.7f, 0.92f);
                    k.C(0.1f, 0.3f, 0.05f, 0.24f, 0.07f, 0.16f);
                    if (!known) break;
                    foreach (var (x, y) in new[] { (0.22f, 0.6f), (0.35f, 0.7f), (0.49f, 0.82f) }) { k.E(x, y, 0.065f, 0.05f); k.Dot(x - 0.02f, y, 0.009f); k.Dot(x + 0.02f, y + 0.015f, 0.009f); }
                    foreach (var (x, y) in new[] { (0.3f, 0.26f), (0.46f, 0.3f), (0.6f, 0.4f), (0.74f, 0.52f) }) k.E(x, y, 0.022f, 0.018f);
                    k.Fill(Palette.Hex("#d9648a"), -40f, true, 0.12f, 0.3f, 0.27f, 0.18f, 0.5f, 0.22f, 0.71f, 0.38f, 0.91f, 0.68f, 0.69f, 0.53f, 0.5f, 0.38f, 0.3f, 0.32f);
                    k.Fill(Straw, 30f, true, 0.08f, 0.53f, 0.22f, 0.47f, 0.39f, 0.57f, 0.55f, 0.75f, 0.67f, 0.9f, 0.54f, 0.9f, 0.35f, 0.82f, 0.17f, 0.69f);
                    break;
                case BagItems.Honey:
                    // the crock, run over at its rim
                    k.E(0.48f, 0.3f, 0.24f, 0.06f);
                    k.C(0.24f, 0.3f, 0.26f, 0.38f, 0.17f, 0.5f, 0.17f, 0.7f, 0.27f, 0.86f, 0.48f, 0.9f, 0.69f, 0.86f, 0.79f, 0.7f, 0.79f, 0.5f, 0.7f, 0.38f, 0.72f, 0.3f);
                    k.C(0.3f, 0.35f, 0.3f, 0.5f, 0.35f, 0.56f, 0.39f, 0.48f, 0.43f, 0.42f, 0.48f, 0.6f, 0.53f, 0.66f, 0.57f, 0.5f, 0.62f, 0.4f);
                    if (!known) break;
                    k.L(0.58f, 0.28f, 0.8f, 0.06f); k.L(0.61f, 0.31f, 0.84f, 0.09f); k.E(0.82f, 0.07f, 0.028f, 0.028f);
                    // a bee, on its way home
                    k.E(0.12f, 0.16f, 0.05f, 0.035f); k.E(0.11f, 0.1f, 0.03f, 0.025f); k.L(0.11f, 0.13f, 0.11f, 0.19f); k.L(0.14f, 0.13f, 0.14f, 0.19f);
                    k.Fill(Coins, -40f, true, 0.25f, 0.31f, 0.48f, 0.36f, 0.71f, 0.31f, 0.62f, 0.41f, 0.57f, 0.51f, 0.53f, 0.64f, 0.48f, 0.59f, 0.43f, 0.43f, 0.36f, 0.54f, 0.31f, 0.49f);
                    k.Fill(Clay, 40f, true, 0.19f, 0.52f, 0.19f, 0.7f, 0.28f, 0.84f, 0.48f, 0.88f, 0.68f, 0.84f, 0.77f, 0.7f, 0.77f, 0.52f, 0.6f, 0.58f, 0.5f, 0.69f, 0.36f, 0.6f);
                    break;
                case BagItems.Lavender:
                {
                    // a bunch, tied with a ribbon
                    foreach (var (x, y) in new[] { (0.2f, 0.2f), (0.36f, 0.1f), (0.52f, 0.07f), (0.68f, 0.11f), (0.83f, 0.22f) })
                    {
                        float foot = Mathf.Lerp(0.5f, x, 0.16f);
                        k.C(foot, 0.7f, Mathf.Lerp(foot, x, 0.6f), 0.5f, x, y + 0.26f);
                        k.Loop(x, y - 0.05f, x + 0.045f, y + 0.05f, x + 0.04f, y + 0.22f, x, y + 0.28f, x - 0.04f, y + 0.22f, x - 0.045f, y + 0.05f);
                    }
                    k.L(0.46f, 0.7f, 0.38f, 0.94f); k.L(0.5f, 0.7f, 0.49f, 0.95f); k.L(0.54f, 0.7f, 0.62f, 0.94f);
                    if (!known) break;
                    k.L(0.43f, 0.68f, 0.57f, 0.68f, 0.57f, 0.74f, 0.43f, 0.74f, 0.43f, 0.68f); k.C(0.57f, 0.71f, 0.7f, 0.64f, 0.72f, 0.74f, 0.57f, 0.72f); k.C(0.57f, 0.73f, 0.66f, 0.8f, 0.7f, 0.88f);
                    foreach (var (x, y) in new[] { (0.2f, 0.2f), (0.36f, 0.1f), (0.52f, 0.07f), (0.68f, 0.11f), (0.83f, 0.22f) })
                        k.Fill(Palette.Hex("#8a6fc4"), -40f, true, x, y - 0.04f, x + 0.04f, y + 0.05f, x + 0.04f, y + 0.22f, x, y + 0.27f, x - 0.04f, y + 0.22f, x - 0.04f, y + 0.05f);
                    break;
                }
                case BagItems.Blackberry: case BagItems.Winterberry:
                {
                    bool winter = id == BagItems.Winterberry;
                    k.C(0.08f, 0.16f, 0.34f, 0.2f, 0.56f, 0.14f, 0.92f, 0.22f);
                    if (winter)
                    {
                        // a bare twig, the berries close along it
                        k.L(0.3f, 0.19f, 0.24f, 0.05f); k.L(0.66f, 0.16f, 0.76f, 0.04f);
                        foreach (var (x, y) in new[] { (0.2f, 0.33f), (0.36f, 0.42f), (0.52f, 0.32f), (0.68f, 0.43f), (0.83f, 0.36f), (0.3f, 0.64f), (0.5f, 0.6f), (0.66f, 0.68f) })
                        {
                            k.E(x, y, 0.078f, 0.078f);
                            if (!known) continue;
                            k.C(x, y - 0.08f, x + 0.01f, (y + 0.12f) * 0.5f, x + 0.02f, 0.17f);
                            k.C(x - 0.04f, y - 0.005f, x - 0.03f, y - 0.035f, x, y - 0.045f);
                            k.FillE(Palette.Hex("#d9382f"), -40f, x, y, 0.072f, 0.072f);
                        }
                        if (known) foreach (var (x, y) in new[] { (0.12f, 0.8f), (0.86f, 0.8f) }) for (int i = 0; i < 3; i++) { var d = Vector2.FromAngle(Mathf.Pi * i / 3f) * 0.06f; k.L(x - d.X, y - d.Y, x + d.X, y + d.Y); }
                        break;
                    }
                    foreach (var (x, y, s) in new[] { (0.3f, 0.5f, 1f), (0.68f, 0.58f, 1.1f) })
                    {
                        k.C(x, y - 0.17f * s, x + 0.02f, 0.28f, x + 0.04f, 0.17f);
                        k.Loop(x, y - 0.19f * s, x + 0.14f * s, y - 0.12f * s, x + 0.15f * s, y + 0.06f * s, x, y + 0.24f * s, x - 0.15f * s, y + 0.06f * s, x - 0.14f * s, y - 0.12f * s);
                        if (!known) continue;
                        foreach (var (dx, dy) in new[] { (-0.07f, -0.09f), (0.05f, -0.1f), (-0.08f, 0.03f), (0.02f, 0.01f), (0.1f, 0.02f), (-0.02f, 0.13f) }) k.E(x + dx * s, y + dy * s, 0.045f * s, 0.045f * s);
                        k.Fill(Palette.Hex("#4a3560"), -40f, true, x, y - 0.18f * s, x + 0.13f * s, y - 0.11f * s, x + 0.14f * s, y + 0.06f * s, x, y + 0.22f * s, x - 0.14f * s, y + 0.06f * s, x - 0.13f * s, y - 0.11f * s);
                    }
                    k.C(0.5f, 0.16f, 0.4f, 0.28f, 0.46f, 0.42f, 0.58f, 0.34f, 0.5f, 0.16f);
                    if (known) k.Fill(LeafGreen, 30f, true, 0.5f, 0.18f, 0.42f, 0.28f, 0.47f, 0.4f, 0.57f, 0.33f);
                    break;
                }
                case BagItems.Mushroom:
                    // two golden trumpets
                    k.C(0.08f, 0.26f, 0.2f, 0.16f, 0.4f, 0.22f, 0.56f, 0.15f, 0.7f, 0.26f); k.C(0.08f, 0.26f, 0.26f, 0.36f, 0.32f, 0.6f, 0.3f, 0.88f, 0.46f, 0.9f, 0.46f, 0.6f, 0.52f, 0.38f, 0.7f, 0.26f);
                    k.C(0.54f, 0.54f, 0.68f, 0.47f, 0.8f, 0.52f, 0.93f, 0.5f); k.C(0.54f, 0.54f, 0.66f, 0.62f, 0.69f, 0.76f, 0.66f, 0.9f, 0.78f, 0.9f, 0.79f, 0.74f, 0.84f, 0.61f, 0.93f, 0.5f);
                    if (!known) break;
                    k.C(0.2f, 0.28f, 0.33f, 0.4f, 0.36f, 0.64f); k.C(0.37f, 0.28f, 0.39f, 0.46f, 0.4f, 0.64f); k.C(0.56f, 0.27f, 0.46f, 0.42f, 0.43f, 0.62f); k.C(0.68f, 0.57f, 0.73f, 0.66f, 0.73f, 0.77f);
                    k.C(0.14f, 0.92f, 0.5f, 0.95f, 0.9f, 0.92f);
                    k.Fill(Palette.Hex("#eba52f"), -40f, true, 0.1f, 0.26f, 0.2f, 0.18f, 0.4f, 0.24f, 0.56f, 0.17f, 0.68f, 0.27f, 0.52f, 0.37f, 0.45f, 0.6f, 0.45f, 0.88f, 0.32f, 0.86f, 0.33f, 0.6f, 0.27f, 0.36f);
                    k.Fill(Palette.Hex("#eba52f"), -40f, true, 0.56f, 0.54f, 0.68f, 0.49f, 0.8f, 0.54f, 0.91f, 0.51f, 0.83f, 0.61f, 0.78f, 0.74f, 0.77f, 0.88f, 0.67f, 0.88f, 0.7f, 0.76f, 0.67f, 0.61f);
                    break;
                case BagItems.Cockle:
                    Shell(k, known, Palette.Hex("#e0a27a"));
                    break;
                case BagItems.SpringWater: case BagItems.StarWater:
                    Flask(k, known, id == BagItems.StarWater);
                    break;
                case BagItems.GlowCrystal:
                    k.L(0.4f, 0.86f, 0.32f, 0.36f, 0.44f, 0.08f, 0.6f, 0.34f, 0.6f, 0.86f); k.L(0.32f, 0.36f, 0.46f, 0.42f, 0.6f, 0.34f); k.L(0.46f, 0.42f, 0.48f, 0.86f); k.L(0.44f, 0.08f, 0.46f, 0.42f);
                    k.L(0.36f, 0.62f, 0.24f, 0.46f, 0.14f, 0.56f, 0.28f, 0.86f); k.L(0.6f, 0.62f, 0.74f, 0.5f, 0.84f, 0.62f, 0.72f, 0.86f);
                    k.C(0.2f, 0.86f, 0.5f, 0.92f, 0.82f, 0.86f);
                    if (!known) break;
                    foreach (var (x0, y0, x1, y1) in new[] { (0.18f, 0.3f, 0.1f, 0.24f), (0.26f, 0.16f, 0.2f, 0.08f), (0.66f, 0.16f, 0.72f, 0.08f), (0.76f, 0.32f, 0.86f, 0.26f) }) k.L(x0, y0, x1, y1);
                    k.Fill(Palette.Hex("#5fd0d9"), -40f, false, 0.4f, 0.86f, 0.32f, 0.36f, 0.44f, 0.08f, 0.6f, 0.34f, 0.6f, 0.86f);
                    k.Fill(Palette.Hex("#8f8ae0"), 30f, false, 0.36f, 0.62f, 0.24f, 0.46f, 0.14f, 0.56f, 0.28f, 0.86f, 0.39f, 0.86f); k.Fill(Palette.Hex("#8f8ae0"), 30f, false, 0.6f, 0.62f, 0.74f, 0.5f, 0.84f, 0.62f, 0.72f, 0.86f, 0.6f, 0.86f);
                    break;
                case BagItems.Edelweiss:
                {
                    const float cx = 0.5f, cy = 0.4f;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = Mathf.Tau * i / 8f + 0.2f, r = i % 2 == 0 ? 0.36f : 0.28f;
                        Vector2 d = Vector2.FromAngle(a), n = new(-d.Y, d.X), c = new(cx, cy), l = c + d * r * 0.55f + n * 0.065f, t = c + d * r, rr = c + d * r * 0.55f - n * 0.065f, f = c + d * 0.1f;
                        k.C(f.X, f.Y, l.X, l.Y, t.X, t.Y, rr.X, rr.Y, f.X, f.Y);
                    }
                    k.C(0.5f, 0.7f, 0.52f, 0.82f, 0.49f, 0.95f);
                    foreach (var (dx, dy) in new[] { (0f, 0f), (0.06f, 0.01f), (-0.055f, 0.02f), (0.01f, -0.06f), (0.005f, 0.06f) }) { k.E(cx + dx, cy + dy, 0.028f, 0.028f); if (known) k.FillE(Coins, 40f, cx + dx, cy + dy, 0.026f, 0.026f); }
                    if (!known) break;
                    k.C(0.5f, 0.84f, 0.36f, 0.78f, 0.28f, 0.84f, 0.5f, 0.88f);
                    k.Fill(LeafGreen, 30f, true, 0.5f, 0.85f, 0.37f, 0.8f, 0.3f, 0.84f, 0.49f, 0.87f);
                    k.Fill(Palette.Hex("#b9c9d4"), -40f, true, 0.5f, 0.06f, 0.6f, 0.26f, 0.84f, 0.3f, 0.68f, 0.5f, 0.66f, 0.72f, 0.48f, 0.6f, 0.26f, 0.68f, 0.32f, 0.46f, 0.18f, 0.28f, 0.4f, 0.26f);
                    break;
                }
                default: if (!GemOf(k, id, known)) k.E(0.5f, 0.5f, 0.3f, 0.3f); break;
            }
        }

        // ---- the gems of the mine under Emberhold, each cut by nature its own way

        /// <summary>A stone's outline, its edges, its light side and its dark one.</summary>
        static void Cut(Sketch k, bool known, Color c, float[] round, float[][] edges, float[] light = null, float[] dark = null)
        {
            var shut = new float[round.Length + 2];
            round.CopyTo(shut, 0); shut[^2] = round[0]; shut[^1] = round[1];
            k.L(shut);
            if (!known) return;
            foreach (var e in edges) k.L(e);
            k.Fill(c, -40f, false, round);
            if (dark != null) k.Fill(c.Darkened(0.3f), 35f, false, dark);
            if (light != null) k.Fill(c.Lightened(0.55f), 80f, false, light);
        }

        /// <summary>A crystal standing on a point: a prism with a pointed head.</summary>
        static void Spike(Sketch k, bool known, Color c, float x, float y, float lean, float w, float h)
        {
            Vector2 o = new(x, y), d = new(Mathf.Sin(lean), -Mathf.Cos(lean)), n = new(-d.Y, d.X);
            Vector2 a = o - n * w, b = a + d * h * 0.68f, t = o + d * h, e = o + n * w + d * h * 0.74f, f = o + n * w, m = o + n * w * 0.2f, g = m + d * h * 0.62f;
            Cut(k, known, c, new[] { a.X, a.Y, b.X, b.Y, t.X, t.Y, e.X, e.Y, f.X, f.Y }, new[] { new[] { b.X, b.Y, g.X, g.Y, e.X, e.Y }, new[] { g.X, g.Y, m.X, m.Y }, new[] { g.X, g.Y, t.X, t.Y } }, null, new[] { g.X, g.Y, e.X, e.Y, f.X, f.Y, m.X, m.Y });
        }

        static void Glints(Sketch k, bool known, params (float X, float Y)[] at)
        {
            if (known) foreach (var (x, y) in at) { k.L(x - 0.04f, y, x + 0.04f, y); k.L(x, y - 0.05f, x, y + 0.05f); }
        }

        static bool GemOf(Sketch k, string id, bool known)
        {
            var c = Dwarves.HoldMeshes.GemColour(id);
            switch (id)
            {
                case BagItems.RoseQuartz:
                    // lumps of it, grown together
                    Cut(k, known, c, new[] { 0.3f, 0.34f, 0.46f, 0.2f, 0.66f, 0.24f, 0.76f, 0.44f, 0.64f, 0.6f, 0.4f, 0.58f }, new[] { new[] { 0.3f, 0.34f, 0.5f, 0.38f, 0.76f, 0.44f }, new[] { 0.46f, 0.2f, 0.5f, 0.38f, 0.4f, 0.58f }, new[] { 0.5f, 0.38f, 0.64f, 0.6f } }, new[] { 0.3f, 0.34f, 0.46f, 0.2f, 0.5f, 0.38f });
                    Cut(k, known, c, new[] { 0.08f, 0.7f, 0.2f, 0.54f, 0.4f, 0.58f, 0.46f, 0.76f, 0.34f, 0.9f, 0.14f, 0.88f }, new[] { new[] { 0.08f, 0.7f, 0.28f, 0.72f, 0.46f, 0.76f }, new[] { 0.2f, 0.54f, 0.28f, 0.72f, 0.34f, 0.9f } }, new[] { 0.08f, 0.7f, 0.2f, 0.54f, 0.28f, 0.72f });
                    Cut(k, known, c, new[] { 0.5f, 0.76f, 0.64f, 0.6f, 0.84f, 0.62f, 0.94f, 0.78f, 0.8f, 0.92f, 0.58f, 0.9f }, new[] { new[] { 0.5f, 0.76f, 0.72f, 0.76f, 0.94f, 0.78f }, new[] { 0.64f, 0.6f, 0.72f, 0.76f, 0.58f, 0.9f } }, new[] { 0.64f, 0.6f, 0.84f, 0.62f, 0.72f, 0.76f });
                    return true;
                case BagItems.Amethyst:
                    // spikes out of one foot
                    Spike(k, known, c, 0.3f, 0.82f, -0.5f, 0.075f, 0.5f); Spike(k, known, c, 0.72f, 0.82f, 0.5f, 0.075f, 0.46f); Spike(k, known, c, 0.5f, 0.84f, 0.04f, 0.115f, 0.76f);
                    k.C(0.16f, 0.84f, 0.34f, 0.92f, 0.52f, 0.88f, 0.7f, 0.93f, 0.86f, 0.84f);
                    Glints(k, known, (0.16f, 0.2f), (0.82f, 0.26f));
                    return true;
                case BagItems.Garnet:
                    // twelve lozenges
                    Cut(k, known, c, new[] { 0.5f, 0.1f, 0.84f, 0.3f, 0.84f, 0.7f, 0.5f, 0.9f, 0.16f, 0.7f, 0.16f, 0.3f }, new[] { new[] { 0.5f, 0.1f, 0.33f, 0.4f, 0.5f, 0.7f, 0.67f, 0.4f, 0.5f, 0.1f }, new[] { 0.16f, 0.3f, 0.33f, 0.4f, 0.16f, 0.7f }, new[] { 0.84f, 0.3f, 0.67f, 0.4f, 0.84f, 0.7f }, new[] { 0.5f, 0.7f, 0.5f, 0.9f } }, new[] { 0.5f, 0.1f, 0.33f, 0.4f, 0.16f, 0.3f }, new[] { 0.5f, 0.7f, 0.67f, 0.4f, 0.84f, 0.7f, 0.5f, 0.9f });
                    return true;
                case BagItems.Topaz:
                    // a long prism, a roof on it
                    Cut(k, known, c, new[] { 0.34f, 0.3f, 0.5f, 0.1f, 0.68f, 0.28f, 0.7f, 0.86f, 0.5f, 0.93f, 0.32f, 0.86f }, new[] { new[] { 0.34f, 0.3f, 0.48f, 0.36f, 0.68f, 0.28f }, new[] { 0.5f, 0.1f, 0.48f, 0.36f, 0.5f, 0.93f }, new[] { 0.37f, 0.46f, 0.44f, 0.48f }, new[] { 0.37f, 0.6f, 0.44f, 0.62f } }, new[] { 0.34f, 0.3f, 0.48f, 0.36f, 0.5f, 0.93f, 0.32f, 0.86f }, new[] { 0.48f, 0.36f, 0.68f, 0.28f, 0.7f, 0.86f, 0.5f, 0.93f });
                    Glints(k, known, (0.8f, 0.2f), (0.2f, 0.18f));
                    return true;
                case BagItems.Emerald:
                    // the cut that has its name
                    Cut(k, known, c, new[] { 0.32f, 0.1f, 0.68f, 0.1f, 0.82f, 0.24f, 0.82f, 0.76f, 0.68f, 0.9f, 0.32f, 0.9f, 0.18f, 0.76f, 0.18f, 0.24f }, new[] { new[] { 0.4f, 0.26f, 0.6f, 0.26f, 0.67f, 0.33f, 0.67f, 0.67f, 0.6f, 0.74f, 0.4f, 0.74f, 0.33f, 0.67f, 0.33f, 0.33f, 0.4f, 0.26f }, new[] { 0.32f, 0.1f, 0.4f, 0.26f }, new[] { 0.68f, 0.1f, 0.6f, 0.26f }, new[] { 0.82f, 0.24f, 0.67f, 0.33f }, new[] { 0.82f, 0.76f, 0.67f, 0.67f }, new[] { 0.68f, 0.9f, 0.6f, 0.74f }, new[] { 0.32f, 0.9f, 0.4f, 0.74f }, new[] { 0.18f, 0.76f, 0.33f, 0.67f }, new[] { 0.18f, 0.24f, 0.33f, 0.33f } }, new[] { 0.4f, 0.26f, 0.6f, 0.26f, 0.33f, 0.67f, 0.33f, 0.33f }, new[] { 0.82f, 0.24f, 0.82f, 0.76f, 0.67f, 0.67f, 0.67f, 0.33f });
                    return true;
                case BagItems.Sapphire:
                    // two points, a waist
                    Cut(k, known, c, new[] { 0.5f, 0.05f, 0.76f, 0.48f, 0.5f, 0.95f, 0.24f, 0.48f }, new[] { new[] { 0.24f, 0.48f, 0.42f, 0.54f, 0.62f, 0.53f, 0.76f, 0.48f }, new[] { 0.5f, 0.05f, 0.42f, 0.54f, 0.5f, 0.95f }, new[] { 0.5f, 0.05f, 0.62f, 0.53f, 0.5f, 0.95f } }, new[] { 0.5f, 0.05f, 0.42f, 0.54f, 0.24f, 0.48f }, new[] { 0.5f, 0.95f, 0.62f, 0.53f, 0.76f, 0.48f });
                    Glints(k, known, (0.18f, 0.2f), (0.84f, 0.76f));
                    return true;
                case BagItems.Ruby:
                    // a thick tablet of six sides
                    Cut(k, known, c, new[] { 0.3f, 0.24f, 0.7f, 0.24f, 0.92f, 0.44f, 0.92f, 0.62f, 0.7f, 0.82f, 0.3f, 0.82f, 0.08f, 0.62f, 0.08f, 0.44f }, new[] { new[] { 0.08f, 0.44f, 0.3f, 0.63f, 0.7f, 0.63f, 0.92f, 0.44f }, new[] { 0.3f, 0.63f, 0.3f, 0.82f }, new[] { 0.7f, 0.63f, 0.7f, 0.82f }, new[] { 0.42f, 0.36f, 0.5f, 0.5f, 0.58f, 0.36f } }, new[] { 0.3f, 0.24f, 0.7f, 0.24f, 0.3f, 0.63f, 0.08f, 0.44f }, new[] { 0.3f, 0.63f, 0.7f, 0.63f, 0.7f, 0.82f, 0.3f, 0.82f });
                    return true;
                case BagItems.Diamond:
                    Cut(k, known, c, new[] { 0.28f, 0.22f, 0.72f, 0.22f, 0.93f, 0.42f, 0.5f, 0.92f, 0.07f, 0.42f }, new[] { new[] { 0.07f, 0.42f, 0.93f, 0.42f }, new[] { 0.28f, 0.22f, 0.36f, 0.42f, 0.5f, 0.22f, 0.64f, 0.42f, 0.72f, 0.22f }, new[] { 0.36f, 0.42f, 0.5f, 0.92f, 0.64f, 0.42f } }, new[] { 0.28f, 0.22f, 0.5f, 0.22f, 0.36f, 0.42f, 0.07f, 0.42f }, new[] { 0.64f, 0.42f, 0.93f, 0.42f, 0.5f, 0.92f });
                    Glints(k, known, (0.12f, 0.14f), (0.86f, 0.12f), (0.86f, 0.76f));
                    return true;
                case BagItems.EmberOpal:
                    // a lump in its rind, broken open: fire in it, and the colours that go over it
                    k.Loop(0.5f, 0.12f, 0.78f, 0.2f, 0.92f, 0.46f, 0.84f, 0.74f, 0.58f, 0.88f, 0.28f, 0.84f, 0.1f, 0.62f, 0.12f, 0.34f, 0.28f, 0.16f);
                    k.L(0.3f, 0.3f, 0.46f, 0.24f, 0.62f, 0.3f, 0.78f, 0.38f, 0.76f, 0.58f, 0.64f, 0.72f, 0.44f, 0.74f, 0.28f, 0.64f, 0.22f, 0.46f, 0.3f, 0.3f);
                    if (!known) return true;
                    k.C(0.34f, 0.42f, 0.44f, 0.36f, 0.52f, 0.42f, 0.64f, 0.4f); k.C(0.32f, 0.54f, 0.46f, 0.5f, 0.56f, 0.56f, 0.7f, 0.5f); k.C(0.4f, 0.65f, 0.5f, 0.62f, 0.6f, 0.65f);
                    k.Fill(Palette.Hex("#6b4a50"), 20f, true, 0.5f, 0.13f, 0.78f, 0.21f, 0.91f, 0.46f, 0.83f, 0.73f, 0.58f, 0.87f, 0.28f, 0.83f, 0.11f, 0.62f, 0.13f, 0.34f, 0.28f, 0.17f);
                    k.Fill(c, -40f, false, 0.3f, 0.3f, 0.46f, 0.24f, 0.62f, 0.3f, 0.78f, 0.38f, 0.76f, 0.58f, 0.64f, 0.72f, 0.44f, 0.74f, 0.28f, 0.64f, 0.22f, 0.46f);
                    k.Fill(Palette.Hex("#ffd76a"), 50f, true, 0.34f, 0.42f, 0.44f, 0.34f, 0.52f, 0.42f, 0.44f, 0.5f); k.Fill(Palette.Hex("#35c2b0"), 10f, true, 0.54f, 0.52f, 0.7f, 0.46f, 0.68f, 0.6f, 0.58f, 0.64f);
                    return true;
            }
            return false;
        }

        static void Pumpkin(Sketch k, bool known)
        {
            k.Loop(0.5f, 0.3f, 0.68f, 0.24f, 0.88f, 0.36f, 0.95f, 0.58f, 0.86f, 0.8f, 0.66f, 0.88f, 0.5f, 0.85f, 0.34f, 0.88f, 0.14f, 0.8f, 0.05f, 0.58f, 0.12f, 0.36f, 0.32f, 0.24f);
            k.C(0.46f, 0.3f, 0.45f, 0.2f, 0.36f, 0.12f); k.C(0.55f, 0.3f, 0.54f, 0.17f, 0.44f, 0.08f, 0.36f, 0.12f);
            if (!known) return;
            k.C(0.5f, 0.3f, 0.4f, 0.4f, 0.37f, 0.6f, 0.48f, 0.85f); k.C(0.5f, 0.3f, 0.6f, 0.4f, 0.63f, 0.6f, 0.52f, 0.85f);
            k.C(0.36f, 0.27f, 0.2f, 0.4f, 0.2f, 0.68f, 0.33f, 0.87f); k.C(0.64f, 0.27f, 0.8f, 0.4f, 0.8f, 0.68f, 0.67f, 0.87f);
            k.C(0.56f, 0.24f, 0.68f, 0.14f, 0.76f, 0.2f, 0.7f, 0.1f, 0.82f, 0.06f);
            k.Fill(Palette.Hex("#f08a2c"), -40f, true, 0.5f, 0.32f, 0.68f, 0.26f, 0.86f, 0.38f, 0.93f, 0.58f, 0.84f, 0.79f, 0.66f, 0.86f, 0.5f, 0.83f, 0.34f, 0.86f, 0.16f, 0.79f, 0.07f, 0.58f, 0.14f, 0.38f, 0.32f, 0.26f);
            k.Fill(LeafGreen, 30f, true, 0.47f, 0.29f, 0.46f, 0.2f, 0.38f, 0.12f, 0.45f, 0.1f, 0.53f, 0.18f, 0.54f, 0.29f);
        }

        static void Shell(Sketch k, bool known, Color c)
        {
            k.C(0.38f, 0.84f, 0.12f, 0.62f, 0.08f, 0.38f, 0.26f, 0.18f, 0.5f, 0.11f, 0.74f, 0.18f, 0.92f, 0.38f, 0.88f, 0.62f, 0.62f, 0.84f);
            k.C(0.38f, 0.84f, 0.5f, 0.93f, 0.62f, 0.84f, 0.5f, 0.8f, 0.38f, 0.84f);
            if (!known) return;
            foreach (var (x, y) in new[] { (0.14f, 0.36f), (0.3f, 0.18f), (0.5f, 0.13f), (0.7f, 0.18f), (0.86f, 0.36f) }) k.C(0.5f + (x - 0.5f) * 0.2f, 0.81f, 0.5f + (x - 0.5f) * 0.7f, 0.5f, x, y);
            k.C(0.2f, 0.62f, 0.5f, 0.52f, 0.8f, 0.62f); k.C(0.13f, 0.46f, 0.5f, 0.32f, 0.87f, 0.46f);
            k.Fill(c, -40f, true, 0.38f, 0.82f, 0.14f, 0.61f, 0.1f, 0.38f, 0.27f, 0.2f, 0.5f, 0.13f, 0.73f, 0.2f, 0.9f, 0.38f, 0.86f, 0.61f, 0.62f, 0.82f);
        }

        /// <summary>A trader: the sign on their wagon, hanging from its bracket.</summary>
        public static void Trader(Pencil pen, string id, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known);
            k.L(0.04f, 0.06f, 0.94f, 0.06f); k.L(0.36f, 0.06f, 0.36f, 0.2f); k.L(0.64f, 0.06f, 0.64f, 0.2f);
            k.E(0.5f, 0.56f, 0.4f, 0.4f); k.E(0.5f, 0.56f, 0.355f, 0.355f);
            if (known) { k.C(0.04f, 0.2f, 0.08f, 0.1f, 0.18f, 0.06f); foreach (var (x, y) in new[] { (0.13f, 0.56f), (0.87f, 0.56f), (0.5f, 0.935f) }) k.Dot(x, y, 0.009f); }
            // the picture on it, in a smaller box
            var pic = new Rect2(k.P(0.27f, 0.33f), Vector2.One * 0.46f * k.S);
            var s = In(pen, pic, seed + 40, known);
            switch (id)
            {
                case Market.Grocer: Pumpkin(s, known); break;
                case Market.Jeweller:
                    s.E(0.5f, 0.5f, 0.36f, 0.36f);
                    if (!known) break;
                    s.C(0.26f, 0.46f, 0.32f, 0.3f, 0.46f, 0.23f); s.FillE(PearlPink, 35f, 0.54f, 0.56f, 0.27f, 0.25f);
                    break;
                case Market.Innkeeper:
                    // a mug with a good head on it
                    s.L(0.2f, 0.32f, 0.24f, 0.92f, 0.66f, 0.92f, 0.7f, 0.32f); s.C(0.69f, 0.42f, 0.92f, 0.42f, 0.92f, 0.72f, 0.67f, 0.74f);
                    s.Loop(0.16f, 0.3f, 0.2f, 0.16f, 0.34f, 0.1f, 0.46f, 0.15f, 0.6f, 0.09f, 0.74f, 0.18f, 0.74f, 0.32f, 0.58f, 0.36f, 0.45f, 0.32f, 0.3f, 0.38f);
                    if (known) s.Fill(Straw, -40f, false, 0.21f, 0.38f, 0.45f, 0.35f, 0.69f, 0.38f, 0.65f, 0.9f, 0.25f, 0.9f);
                    break;
                case Market.Merchant:
                    s.E(0.5f, 0.13f, 0.09f, 0.09f); s.L(0.5f, 0.22f, 0.5f, 0.9f); s.L(0.28f, 0.34f, 0.72f, 0.34f);
                    s.C(0.1f, 0.6f, 0.2f, 0.82f, 0.5f, 0.92f, 0.8f, 0.82f, 0.9f, 0.6f); s.L(0.04f, 0.7f, 0.1f, 0.58f, 0.22f, 0.66f); s.L(0.78f, 0.66f, 0.9f, 0.58f, 0.96f, 0.7f);
                    if (known) s.Fill(SeaBlue, -40f, true, 0.12f, 0.64f, 0.22f, 0.83f, 0.5f, 0.93f, 0.78f, 0.83f, 0.88f, 0.64f, 0.7f, 0.78f, 0.5f, 0.82f, 0.3f, 0.78f);
                    break;
                case Market.Apothecary:
                    s.C(0.14f, 0.88f, 0.1f, 0.5f, 0.34f, 0.2f, 0.86f, 0.1f, 0.84f, 0.5f, 0.6f, 0.82f, 0.14f, 0.88f); s.C(0.04f, 0.98f, 0.3f, 0.7f, 0.7f, 0.26f);
                    if (!known) break;
                    s.L(0.38f, 0.6f, 0.36f, 0.4f); s.L(0.38f, 0.6f, 0.58f, 0.64f); s.L(0.54f, 0.44f, 0.53f, 0.26f); s.L(0.54f, 0.44f, 0.72f, 0.46f);
                    s.Fill(LeafGreen, -40f, true, 0.16f, 0.86f, 0.12f, 0.5f, 0.35f, 0.22f, 0.84f, 0.12f, 0.82f, 0.5f, 0.6f, 0.8f);
                    break;
                case Market.Provisioner:
                    // the sun over a mountain: whatever comes from out there
                    s.L(0.06f, 0.84f, 0.34f, 0.42f, 0.46f, 0.58f, 0.62f, 0.34f, 0.94f, 0.84f, 0.06f, 0.84f);
                    s.E(0.3f, 0.22f, 0.12f, 0.12f);
                    if (!known) break;
                    foreach (int i in new[] { 0, 1, 2, 3, 4, 5, 6, 7 }) { var d = Vector2.FromAngle(i * Mathf.Pi / 4f + 0.2f); s.L(0.3f + d.X * 0.16f, 0.22f + d.Y * 0.16f, 0.3f + d.X * 0.22f, 0.22f + d.Y * 0.22f); }
                    s.L(0.54f, 0.46f, 0.6f, 0.52f, 0.66f, 0.46f, 0.7f, 0.5f);
                    s.FillE(Coins, 40f, 0.3f, 0.22f, 0.11f, 0.11f);
                    s.Fill(Palette.Hex("#8f8a96"), -40f, false, 0.06f, 0.84f, 0.34f, 0.42f, 0.46f, 0.58f, 0.62f, 0.34f, 0.94f, 0.84f);
                    break;
                default: Shell(s, known, PearlPink); break;
            }
            if (known) k.Fill(Timber, 12f, false, 0.12f, 0.45f, 0.17f, 0.36f, 0.22f, 0.4f, 0.17f, 0.56f, 0.2f, 0.7f, 0.3f, 0.83f, 0.24f, 0.85f, 0.14f, 0.7f);
        }

        /// <summary>A coin with what a thing is worth written in it. c: its middle, r: in pixels.</summary>
        public static void Price(Pencil pen, Vector2 c, float r, int price, int seed, bool known = true)
        {
            var ring = Pencil.Ellipse(c, r, r, -0.5f, Mathf.Tau - 0.3f);
            if (known) pen.Hatch(Pencil.Ellipse(c, r * 0.92f, r * 0.92f), new Color(Coins, 0.55f), 3.6f, Mathf.DegToRad(-40f), 1.9f, seed + 1);
            pen.Stroke(ring, known ? Lead : Faint, 1.6f, 0.8f, seed);
            string s = price.ToString(System.Globalization.CultureInfo.InvariantCulture);
            float size = r * (s.Length > 2 ? 0.78f : s.Length > 1 ? 1f : 1.15f);
            pen.TextCentred(s, c + new Vector2(0f, size * 0.42f), size, known ? Lead : Faint, 1.8f, seed + 2);
        }

        static bool TradeIcon(Pencil pen, string doodle, Rect2 box, int seed, bool done)
        {
            if (doodle == "clam") { Find(pen, BagItems.BlackPearl, box, seed, done); return true; }
            var k = In(pen, box, seed, done);
            void Coin(float x, float y, float r)
            {
                k.E(x, y, r, r);
                if (!done) return;
                k.E(x, y, r * 0.72f, r * 0.72f); k.FillE(Coins, -40f, x, y, r, r);
            }
            switch (doodle)
            {
                case "coin":
                    Coin(0.5f, 0.5f, 0.34f);
                    if (!done) return true;
                    for (int i = 0; i < 5; i++) { var d = Vector2.FromAngle(Mathf.Tau * i / 5f - Mathf.Pi / 2f) * 0.1f; k.E(0.5f + d.X, 0.5f + d.Y, 0.05f, 0.05f); }
                    k.L(0.86f, 0.18f, 0.94f, 0.1f); k.L(0.76f, 0.1f, 0.79f, 0.01f); k.L(0.92f, 0.3f, 1f, 0.27f);
                    return true;
                case "notice":
                    k.L(0.18f, 0.06f, 0.84f, 0.1f, 0.8f, 0.8f, 0.7f, 0.9f, 0.16f, 0.88f, 0.18f, 0.06f); k.L(0.8f, 0.8f, 0.69f, 0.8f, 0.7f, 0.9f);
                    k.L(0.175f, 0.22f, 0.83f, 0.26f);
                    Coin(0.32f, 0.68f, 0.07f); Coin(0.48f, 0.69f, 0.07f); Coin(0.64f, 0.7f, 0.07f);
                    if (!done) return true;
                    k.L(0.28f, 0.13f, 0.4f, 0.14f); k.L(0.46f, 0.145f, 0.58f, 0.15f); k.L(0.64f, 0.16f, 0.75f, 0.165f);
                    k.L(0.4f, 0.43f, 0.48f, 0.53f, 0.66f, 0.33f);
                    k.Fill(Palette.Hex("#c8452f"), -40f, false, 0.18f, 0.07f, 0.835f, 0.11f, 0.83f, 0.25f, 0.175f, 0.21f);
                    k.Fill(Coins, 40f, false, 0.175f, 0.24f, 0.83f, 0.28f, 0.8f, 0.8f, 0.69f, 0.88f, 0.17f, 0.86f);
                    return true;
                case "purse":
                    k.C(0.38f, 0.32f, 0.16f, 0.5f, 0.1f, 0.74f, 0.24f, 0.9f, 0.5f, 0.93f, 0.76f, 0.9f, 0.9f, 0.74f, 0.84f, 0.5f, 0.62f, 0.32f);
                    k.C(0.38f, 0.32f, 0.5f, 0.36f, 0.62f, 0.32f); k.C(0.38f, 0.32f, 0.28f, 0.16f, 0.38f, 0.2f, 0.45f, 0.11f, 0.52f, 0.19f, 0.6f, 0.11f, 0.64f, 0.19f, 0.73f, 0.16f, 0.62f, 0.32f);
                    if (!done) return true;
                    k.C(0.62f, 0.33f, 0.74f, 0.36f, 0.78f, 0.46f); k.E(0.79f, 0.48f, 0.02f, 0.02f); k.C(0.3f, 0.56f, 0.24f, 0.68f, 0.27f, 0.78f);
                    Coin(0.5f, 0.65f, 0.13f);
                    k.Fill(Timber, -40f, true, 0.38f, 0.34f, 0.18f, 0.5f, 0.12f, 0.74f, 0.25f, 0.88f, 0.5f, 0.91f, 0.35f, 0.75f, 0.35f, 0.56f, 0.5f, 0.49f, 0.5f, 0.38f);
                    k.Fill(Timber, -40f, true, 0.62f, 0.34f, 0.82f, 0.5f, 0.88f, 0.74f, 0.75f, 0.88f, 0.5f, 0.91f, 0.65f, 0.75f, 0.65f, 0.56f, 0.5f, 0.49f, 0.5f, 0.38f);
                    return true;
                case "bottle": case "star_bottle":
                    Flask(k, done, doodle == "star_bottle");
                    return true;
                case "strongpack":
                    // the dwarves' pack: a flap with a clasp, bands round it, a roll on top
                    k.L(0.2f, 0.3f, 0.17f, 0.9f, 0.83f, 0.9f, 0.8f, 0.3f); k.C(0.2f, 0.3f, 0.24f, 0.22f, 0.5f, 0.2f, 0.76f, 0.22f, 0.8f, 0.3f);
                    k.L(0.19f, 0.5f, 0.28f, 0.58f, 0.72f, 0.58f, 0.81f, 0.5f);
                    k.L(0.28f, 0.07f, 0.72f, 0.07f); k.L(0.28f, 0.2f, 0.72f, 0.2f); k.E(0.72f, 0.135f, 0.035f, 0.065f); k.C(0.28f, 0.07f, 0.24f, 0.135f, 0.28f, 0.2f);
                    k.L(0.5f, 0.38f, 0.57f, 0.42f, 0.57f, 0.5f, 0.5f, 0.54f, 0.43f, 0.5f, 0.43f, 0.42f, 0.5f, 0.38f);
                    if (!done) return true;
                    k.L(0.18f, 0.68f, 0.82f, 0.68f); k.L(0.18f, 0.75f, 0.82f, 0.75f);
                    foreach (float x in new[] { 0.28f, 0.42f, 0.58f, 0.72f }) k.E(x, 0.715f, 0.012f, 0.012f);
                    k.L(0.13f, 0.83f, 0.27f, 0.83f, 0.27f, 0.94f, 0.13f, 0.94f, 0.13f, 0.83f); k.L(0.73f, 0.83f, 0.87f, 0.83f, 0.87f, 0.94f, 0.73f, 0.94f, 0.73f, 0.83f);
                    k.C(0.17f, 0.52f, 0.08f, 0.56f, 0.09f, 0.7f, 0.17f, 0.72f); k.C(0.83f, 0.52f, 0.92f, 0.56f, 0.91f, 0.7f, 0.83f, 0.72f);
                    foreach (float x in new[] { 0.38f, 0.6f }) k.L(x, 0.07f, x, 0.2f);
                    k.Fill(Palette.Hex("#4d5f8f"), -40f, true, 0.21f, 0.31f, 0.5f, 0.22f, 0.79f, 0.31f, 0.8f, 0.5f, 0.72f, 0.57f, 0.28f, 0.57f, 0.2f, 0.5f);
                    k.Fill(Palette.Hex("#ff8a3a"), 40f, false, 0.5f, 0.4f, 0.55f, 0.43f, 0.55f, 0.49f, 0.5f, 0.52f, 0.45f, 0.49f, 0.45f, 0.43f);
                    k.Fill(Timber, 40f, false, 0.28f, 0.08f, 0.7f, 0.08f, 0.7f, 0.19f, 0.28f, 0.19f);
                    return true;
                case "wagon":
                    // a trader's wagon under its arched canvas
                    k.C(0.1f, 0.46f, 0.12f, 0.22f, 0.3f, 0.1f, 0.5f, 0.07f, 0.7f, 0.1f, 0.88f, 0.22f, 0.9f, 0.46f);
                    k.C(0.1f, 0.46f, 0.18f, 0.52f, 0.26f, 0.46f, 0.34f, 0.52f, 0.42f, 0.46f, 0.5f, 0.52f, 0.58f, 0.46f, 0.66f, 0.52f, 0.74f, 0.46f, 0.82f, 0.52f, 0.9f, 0.46f);
                    k.L(0.12f, 0.5f, 0.12f, 0.76f, 0.88f, 0.76f, 0.88f, 0.5f); k.L(0.12f, 0.63f, 0.88f, 0.63f);
                    foreach (float x in new[] { 0.28f, 0.72f }) { k.E(x, 0.82f, 0.12f, 0.12f); if (done) { k.E(x, 0.82f, 0.025f, 0.025f); for (int i = 0; i < 4; i++) { var d = Vector2.FromAngle(Mathf.Pi * i / 4f) * 0.11f; k.L(x - d.X, 0.82f - d.Y, x + d.X, 0.82f + d.Y); } } }
                    if (!done) return true;
                    foreach (float x in new[] { 0.26f, 0.42f, 0.58f, 0.74f }) k.C(0.5f + (x - 0.5f) * 0.75f, 0.1f, x, 0.26f, x, 0.46f);
                    foreach (var (a, e) in new[] { (0.1f, 0.26f), (0.42f, 0.58f), (0.74f, 0.9f) }) k.Fill(Palette.Hex("#d9553f"), -40f, false, 0.5f + (a - 0.5f) * 0.75f, 0.14f, 0.5f + (e - 0.5f) * 0.75f, 0.14f, e, 0.28f, e, 0.47f, a, 0.47f, a, 0.28f);
                    k.Fill(Timber, 10f, false, 0.12f, 0.64f, 0.88f, 0.64f, 0.88f, 0.75f, 0.12f, 0.75f);
                    foreach (var (x, c) in new[] { (0.3f, "#f08a2c"), (0.5f, "#8e4a94"), (0.68f, "#e0453a") }) { k.E(x, 0.58f, 0.05f, 0.05f); k.FillE(Palette.Hex(c), -40f, x, 0.58f, 0.05f, 0.05f); }
                    return true;
                case "carriage":
                case "carriage_box":
                case "carriage_song":
                    // a gig on its tall wheel, its shafts ahead; with a whip and reins on the box, or a tune
                    k.C(0.3f, 0.34f, 0.32f, 0.56f, 0.42f, 0.62f, 0.62f, 0.62f, 0.72f, 0.54f, 0.75f, 0.42f); k.L(0.3f, 0.34f, 0.42f, 0.4f, 0.75f, 0.42f);
                    k.C(0.72f, 0.56f, 0.66f, 0.4f, 0.74f, 0.2f, 0.84f, 0.16f); k.L(0.72f, 0.42f, 0.6f, 0.44f);
                    k.E(0.52f, 0.7f, 0.2f, 0.2f); k.E(0.52f, 0.7f, 0.17f, 0.17f); k.E(0.52f, 0.7f, 0.035f, 0.035f);
                    for (int i = 0; i < 5; i++) { var d = Vector2.FromAngle(Mathf.Pi * i / 5f + 0.2f) * 0.165f; k.L(0.52f - d.X, 0.7f - d.Y, 0.52f + d.X, 0.7f + d.Y); }
                    k.C(0.34f, 0.58f, 0.22f, 0.6f, 0.12f, 0.54f, 0.03f, 0.56f); k.C(0.1f, 0.92f, 0.35f, 0.905f, 0.7f, 0.915f, 0.95f, 0.9f);
                    if (!done) return true;
                    if (doodle == "carriage_box") { k.C(0.56f, 0.4f, 0.4f, 0.28f, 0.22f, 0.34f, 0.04f, 0.42f); k.C(0.58f, 0.38f, 0.46f, 0.14f, 0.36f, 0.06f, 0.22f, 0.08f, 0.16f, 0.18f); }
                    else if (doodle == "carriage_song") { k.L(0.4f, 0.28f, 0.4f, 0.08f, 0.48f, 0.11f); k.Dot(0.38f, 0.28f, 0.025f); k.L(0.58f, 0.24f, 0.58f, 0.06f, 0.66f, 0.09f); k.Dot(0.56f, 0.24f, 0.025f); k.L(0.22f, 0.24f, 0.22f, 0.08f); k.Dot(0.2f, 0.24f, 0.025f); }
                    else { k.E(0.27f, 0.4f, 0.035f, 0.05f); k.FillE(Palette.Hex("#f2c14e"), 20f, 0.27f, 0.4f, 0.035f, 0.05f); }
                    k.Fill(Palette.Hex("#3f8f8a"), -40f, true, 0.31f, 0.37f, 0.42f, 0.41f, 0.74f, 0.43f, 0.7f, 0.54f, 0.62f, 0.61f, 0.42f, 0.61f, 0.33f, 0.54f);
                    k.Fill(Palette.Hex("#8a4f34"), 30f, false, 0.72f, 0.42f, 0.68f, 0.4f, 0.75f, 0.21f, 0.83f, 0.17f, 0.78f, 0.42f);
                    return true;
                case "race_wing": case "two_wings":
                {
                    // a wing in the air with its pilot under it, the edge it left; or two of them, one behind
                    void Wing(float x, float y, float z, Color c)
                    {
                        k.L(x, y - 0.1f * z, x + 0.42f * z, y + 0.1f * z, x + 0.14f * z, y + 0.07f * z, x, y + 0.13f * z, x - 0.14f * z, y + 0.07f * z, x - 0.42f * z, y + 0.1f * z, x, y - 0.1f * z);
                        k.L(x, y - 0.1f * z, x, y + 0.13f * z); k.L(x, y + 0.04f * z, x - 0.09f * z, y + 0.3f * z); k.L(x, y + 0.04f * z, x + 0.09f * z, y + 0.3f * z); k.L(x - 0.12f * z, y + 0.3f * z, x + 0.12f * z, y + 0.3f * z);
                        k.E(x, y + 0.22f * z, 0.035f * z, 0.04f * z);
                        if (done) k.Fill(c, 30f, false, x, y - 0.09f * z, x + 0.4f * z, y + 0.095f * z, x + 0.14f * z, y + 0.06f * z, x, y + 0.12f * z, x - 0.14f * z, y + 0.06f * z, x - 0.4f * z, y + 0.095f * z);
                    }
                    if (doodle == "two_wings") { Wing(0.62f, 0.3f, 0.85f, Palette.Hex("#2f7f8f")); Wing(0.25f, 0.62f, 0.5f, Palette.Hex("#c8473a")); k.C(0.06f, 0.95f, 0.3f, 0.9f, 0.6f, 0.94f, 0.95f, 0.88f); return true; }
                    Wing(0.56f, 0.28f, 1f, Palette.Hex("#2f7f8f"));
                    k.L(0.02f, 0.62f, 0.2f, 0.62f, 0.24f, 0.74f, 0.2f, 0.82f, 0.28f, 0.97f); k.L(0.08f, 0.62f, 0.08f, 0.55f); k.L(0.17f, 0.62f, 0.17f, 0.55f);
                    k.C(0.5f, 0.95f, 0.64f, 0.85f, 0.78f, 0.92f, 0.96f, 0.84f);
                    return true;
                }
                case "updrafts":
                    // air that winds upward in three columns, a small wing over them
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 0.2f + 0.3f * i, top = 0.5f - 0.12f * i;
                        for (int s = 0; s < 4; s++) { float y = 0.94f - (0.94f - top) * s / 4f, h = (0.94f - top) / 4f; k.C(x - 0.07f, y, x - 0.03f, y - h * 0.15f, x + 0.05f, y - h * 0.4f, x + 0.07f, y - h * 0.6f); k.C(x + 0.07f, y - h * 0.6f, x, y - h * 0.9f, x - 0.07f, y - h); }
                        k.L(x - 0.035f, top + 0.02f, x, top - 0.05f, x + 0.035f, top + 0.02f);
                    }
                    k.L(0.62f, 0.14f, 0.82f, 0.06f, 0.98f, 0.18f, 0.82f, 0.15f, 0.62f, 0.14f);
                    if (done) k.Fill(Palette.Hex("#f0b93a"), 80f, false, 0.14f, 0.94f, 0.14f, 0.55f, 0.27f, 0.55f, 0.27f, 0.94f);
                    return true;
                case "eagle":
                    // an eagle seen from below, its feathers spread
                    k.C(0.5f, 0.3f, 0.36f, 0.2f, 0.2f, 0.16f, 0.04f, 0.26f); k.C(0.5f, 0.3f, 0.64f, 0.2f, 0.8f, 0.16f, 0.96f, 0.26f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = 0; i < 6; i++) { float x = 0.5f + s * (0.46f - 0.062f * i), y = 0.26f - 0.012f * i; k.L(x, y, x - s * 0.01f, y + 0.2f + 0.012f * i, x - s * 0.06f, y + 0.02f); }
                        k.L(0.5f + s * 0.07f, 0.5f, 0.5f + s * 0.16f, 0.88f, 0.5f + s * 0.04f, 0.84f);
                    }
                    k.C(0.43f, 0.3f, 0.4f, 0.44f, 0.44f, 0.6f, 0.5f, 0.68f, 0.56f, 0.6f, 0.6f, 0.44f, 0.57f, 0.3f); k.E(0.5f, 0.22f, 0.055f, 0.065f); k.L(0.48f, 0.17f, 0.5f, 0.1f, 0.52f, 0.17f);
                    if (!done) return true;
                    k.Fill(Palette.Hex("#8a5a34"), 35f, false, 0.06f, 0.27f, 0.3f, 0.19f, 0.48f, 0.3f, 0.48f, 0.46f, 0.3f, 0.44f, 0.08f, 0.44f); k.Fill(Palette.Hex("#8a5a34"), -35f, false, 0.94f, 0.27f, 0.7f, 0.19f, 0.52f, 0.3f, 0.52f, 0.46f, 0.7f, 0.44f, 0.92f, 0.44f);
                    k.Fill(Palette.Hex("#f2c14e"), 60f, false, 0.48f, 0.17f, 0.5f, 0.1f, 0.52f, 0.17f);
                    return true;
                case "sled": case "sled_first": case "two_sleds":
                {
                    // a sled going down a slope, seen from its side; with a cup beside it; or one behind the other
                    void Sled(float x, float y, float z, Color c)
                    {
                        float X(float a, float b) => x + z * (a * 0.95f - b * 0.3f);
                        float Y(float a, float b) => y + z * (a * 0.3f + b * 0.95f);
                        void Ln(params float[] p) { var q = new float[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = X(p[i], p[i + 1]); q[i + 1] = Y(p[i], p[i + 1]); } k.L(q); }
                        Ln(-0.42f, 0.16f, 0.34f, 0.16f); Ln(0.34f, 0.16f, 0.45f, 0.1f, 0.48f, -0.02f, 0.42f, -0.08f);
                        Ln(-0.38f, 0f, 0.3f, 0f); Ln(-0.38f, 0.045f, 0.3f, 0.045f); Ln(-0.38f, 0f, -0.38f, 0.045f); Ln(0.3f, 0f, 0.3f, 0.045f);
                        foreach (float a in new[] { -0.3f, 0f, 0.24f }) Ln(a, 0.045f, a, 0.16f);
                        Ln(0.42f, -0.08f, 0.2f, -0.14f, -0.02f, -0.02f);
                        if (done) k.Fill(c, 20f, false, X(-0.36f, 0f), Y(-0.36f, 0f), X(0.28f, 0f), Y(0.28f, 0f), X(0.28f, 0.045f), Y(0.28f, 0.045f), X(-0.36f, 0.045f), Y(-0.36f, 0.045f));
                    }
                    if (doodle == "two_sleds") { Sled(0.3f, 0.26f, 0.6f, Palette.Hex("#c8473a")); Sled(0.66f, 0.62f, 0.6f, Palette.Hex("#2f7f8f")); k.L(0.02f, 0.3f, 0.3f, 0.43f, 0.62f, 0.8f, 0.96f, 0.92f); return true; }
                    bool first = doodle == "sled_first";
                    Sled(first ? 0.4f : 0.5f, first ? 0.56f : 0.44f, first ? 0.78f : 1f, Palette.Hex("#c8473a"));
                    if (!first) { k.L(0.02f, 0.5f, 0.4f, 0.68f, 0.98f, 0.86f); k.L(0.03f, 0.34f, 0.12f, 0.37f); k.L(0.05f, 0.22f, 0.17f, 0.26f); k.L(0.02f, 0.44f, 0.08f, 0.46f); return true; }
                    k.L(0.02f, 0.66f, 0.36f, 0.79f, 0.96f, 0.96f);
                    k.L(0.66f, 0.08f, 0.92f, 0.08f); k.C(0.66f, 0.08f, 0.67f, 0.26f, 0.73f, 0.32f, 0.79f, 0.33f); k.C(0.92f, 0.08f, 0.91f, 0.26f, 0.85f, 0.32f, 0.79f, 0.33f);
                    k.L(0.79f, 0.33f, 0.79f, 0.41f); k.L(0.71f, 0.42f, 0.87f, 0.42f); k.C(0.66f, 0.12f, 0.58f, 0.12f, 0.6f, 0.23f, 0.69f, 0.24f); k.C(0.92f, 0.12f, 1f, 0.12f, 0.98f, 0.23f, 0.89f, 0.24f);
                    if (done) k.Fill(Palette.Hex("#f2c14e"), 60f, false, 0.67f, 0.09f, 0.91f, 0.09f, 0.89f, 0.24f, 0.79f, 0.32f, 0.69f, 0.24f);
                    return true;
                }
                case "sled_flags":
                    // two flags on striped sticks, the lines of a sled between them
                    foreach (int s in new[] { -1, 1 })
                    {
                        float x = 0.5f + s * 0.2f;
                        k.L(x, 0.08f, x, 0.8f); k.L(x + 0.02f, 0.1f, x + 0.02f, 0.8f);
                        k.L(x, 0.1f, x + s * 0.27f, 0.2f, x, 0.32f);
                        for (int i = 0; i < 4; i++) k.L(x, 0.4f + 0.1f * i, x + 0.02f, 0.43f + 0.1f * i);
                        k.C(x - 0.09f, 0.82f, x - 0.03f, 0.77f, x + 0.05f, 0.77f, x + 0.11f, 0.82f);
                        if (done) k.Fill(s < 0 ? Palette.Hex("#c8473a") : Palette.Hex("#2f7f8f"), 40f * s, false, x, 0.11f, x + s * 0.25f, 0.2f, x, 0.31f);
                    }
                    k.C(0.4f, 0.97f, 0.42f, 0.8f, 0.5f, 0.66f, 0.52f, 0.5f); k.C(0.52f, 0.97f, 0.53f, 0.82f, 0.58f, 0.66f, 0.57f, 0.5f);
                    return true;
                case "icicles":
                    // a row of icicles under a ledge, a star on the longest
                    k.C(0.04f, 0.2f, 0.26f, 0.12f, 0.66f, 0.1f, 0.96f, 0.19f); k.L(0.04f, 0.2f, 0.06f, 0.29f);
                    float[] ix = { 0.06f, 0.2f, 0.33f, 0.52f, 0.66f, 0.8f, 0.94f }, il = { 0.5f, 0.38f, 0.94f, 0.55f, 0.72f, 0.42f };
                    for (int i = 0; i < 6; i++)
                    {
                        float a = ix[i], z = ix[i + 1], m = (a + z) * 0.5f;
                        k.C(a, 0.29f, a + 0.03f, 0.3f, m - 0.02f, il[i] * 0.8f, m, il[i]); k.C(m, il[i], m + 0.02f, il[i] * 0.8f, z - 0.03f, 0.3f, z, 0.29f);
                        if (done) k.Fill(Palette.Hex("#9cc6dd"), 80f, false, a + 0.02f, 0.29f, z - 0.02f, 0.29f, m, il[i] - 0.05f);
                    }
                    k.L(0.94f, 0.29f, 0.96f, 0.19f);
                    return true;
                case "longbow":
                    // a bow standing on its tip, its string, an arrow across
                    k.C(0.36f, 0.05f, 0.5f, 0.16f, 0.62f, 0.34f, 0.62f, 0.5f, 0.62f, 0.66f, 0.5f, 0.84f, 0.36f, 0.95f); k.C(0.36f, 0.05f, 0.54f, 0.2f, 0.66f, 0.36f, 0.66f, 0.5f, 0.66f, 0.64f, 0.54f, 0.8f, 0.36f, 0.95f);
                    k.L(0.37f, 0.06f, 0.37f, 0.94f); k.L(0.14f, 0.5f, 0.92f, 0.5f); k.L(0.86f, 0.46f, 0.95f, 0.5f, 0.86f, 0.54f);
                    if (!done) return true;
                    for (int i = 0; i < 3; i++) { float x = 0.15f + 0.06f * i; k.L(x + 0.05f, 0.5f, x, 0.44f); k.L(x + 0.05f, 0.5f, x, 0.56f); }
                    k.Fill(Palette.Hex("#2f5a3a"), 20f, false, 0.6f, 0.42f, 0.67f, 0.42f, 0.67f, 0.58f, 0.6f, 0.58f);
                    k.Fill(Palette.Hex("#a8683a"), 60f, false, 0.38f, 0.07f, 0.56f, 0.22f, 0.66f, 0.42f, 0.61f, 0.42f, 0.5f, 0.2f); k.Fill(Palette.Hex("#a8683a"), 60f, false, 0.38f, 0.93f, 0.56f, 0.78f, 0.66f, 0.58f, 0.61f, 0.58f, 0.5f, 0.8f);
                    return true;
                case "arrows":
                    // three arrows, bound together
                    foreach (int s in new[] { -1, 0, 1 })
                    {
                        k.L(0.5f - s * 0.16f, 0.9f, 0.5f + s * 0.22f, 0.1f); float x = 0.5f + s * 0.22f; k.L(x - 0.035f, 0.17f, x + s * 0.01f, 0.05f, x + 0.035f, 0.17f);
                        for (int i = 0; i < 3; i++) { float y = 0.9f - 0.055f * i, m = 0.5f - s * (0.16f - 0.026f * i); k.L(m, y, m - 0.05f, y + 0.05f); k.L(m, y, m + 0.05f, y + 0.05f); }
                    }
                    k.C(0.4f, 0.56f, 0.5f, 0.59f, 0.6f, 0.56f); k.C(0.4f, 0.6f, 0.5f, 0.63f, 0.6f, 0.6f);
                    if (!done) return true;
                    k.C(0.58f, 0.6f, 0.7f, 0.66f, 0.66f, 0.74f); k.C(0.58f, 0.6f, 0.74f, 0.6f, 0.78f, 0.68f);
                    k.Fill(Palette.Hex("#b8382f"), -40f, false, 0.28f, 0.95f, 0.4f, 0.78f, 0.6f, 0.78f, 0.72f, 0.95f); k.Fill(Palette.Hex("#9aa3ad"), 30f, false, 0.46f, 0.17f, 0.5f, 0.05f, 0.54f, 0.17f);
                    return true;
                case "bullseye": case "arrow_coins":
                    // a target on its legs, an arrow in the gold; or with what it paid at its foot
                    k.L(0.3f, 0.68f, 0.2f, 0.97f); k.L(0.66f, 0.68f, 0.76f, 0.97f);
                    k.E(0.48f, 0.42f, 0.36f, 0.36f); k.E(0.48f, 0.42f, 0.24f, 0.24f); k.E(0.48f, 0.42f, 0.11f, 0.11f);
                    k.L(0.49f, 0.41f, 0.9f, 0.1f); k.L(0.84f, 0.15f, 0.85f, 0.05f, 0.92f, 0.0f); k.L(0.84f, 0.15f, 0.93f, 0.17f, 0.99f, 0.11f);
                    if (!done) return true;
                    k.FillE(Palette.Hex("#f2b632"), -40f, 0.48f, 0.42f, 0.11f, 0.11f);
                    k.Fill(Palette.Hex("#cf3d34"), 40f, true, 0.37f, 0.31f, 0.48f, 0.19f, 0.25f, 0.34f, 0.25f, 0.5f, 0.38f, 0.63f, 0.36f, 0.48f);
                    if (doodle == "arrow_coins") foreach (var (x, y) in new[] { (0.4f, 0.93f), (0.52f, 0.93f), (0.46f, 0.87f) }) { k.E(x, y, 0.065f, 0.03f); k.FillE(Palette.Hex("#f2c14e"), -40f, x, y, 0.06f, 0.028f); }
                    return true;
                case "arrow_cup":
                    // a cup with two arrows behind it
                    k.C(0.3f, 0.3f, 0.31f, 0.5f, 0.39f, 0.62f, 0.5f, 0.65f, 0.61f, 0.62f, 0.69f, 0.5f, 0.7f, 0.3f); k.C(0.3f, 0.3f, 0.5f, 0.34f, 0.7f, 0.3f); k.C(0.3f, 0.3f, 0.5f, 0.26f, 0.7f, 0.3f);
                    k.L(0.47f, 0.65f, 0.46f, 0.78f); k.L(0.53f, 0.65f, 0.54f, 0.78f); k.L(0.37f, 0.79f, 0.63f, 0.79f, 0.65f, 0.93f, 0.35f, 0.93f, 0.37f, 0.79f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        k.L(0.5f + s * 0.12f, 0.28f, 0.5f + s * 0.32f, 0.06f); k.L(0.5f + s * 0.25f, 0.07f, 0.5f + s * 0.35f, 0.03f, 0.5f + s * 0.34f, 0.13f);
                        k.L(0.5f - s * 0.21f, 0.58f, 0.5f - s * 0.44f, 0.84f); k.L(0.5f - s * 0.36f, 0.75f, 0.5f - s * 0.46f, 0.74f); k.L(0.5f - s * 0.36f, 0.75f, 0.5f - s * 0.36f, 0.85f); k.L(0.5f - s * 0.4f, 0.8f, 0.5f - s * 0.5f, 0.79f);
                    }
                    if (!done) return true;
                    k.E(0.5f, 0.47f, 0.1f, 0.1f); k.E(0.5f, 0.47f, 0.045f, 0.045f); k.FillE(Palette.Hex("#cf3d34"), 30f, 0.5f, 0.47f, 0.09f, 0.09f);
                    k.Fill(Palette.Hex("#f2c14e"), -40f, true, 0.31f, 0.32f, 0.33f, 0.49f, 0.41f, 0.61f, 0.5f, 0.64f, 0.59f, 0.61f, 0.67f, 0.49f, 0.69f, 0.32f);
                    k.Fill(Palette.Hex("#8a5a34"), 30f, false, 0.37f, 0.8f, 0.63f, 0.8f, 0.64f, 0.92f, 0.36f, 0.92f);
                    return true;
                case "steed":
                    // a horse's head with a plumed brow and a plaited mane
                    k.C(0.16f, 0.93f, 0.24f, 0.66f, 0.36f, 0.5f, 0.28f, 0.48f, 0.2f, 0.56f, 0.13f, 0.52f, 0.12f, 0.44f, 0.24f, 0.32f, 0.36f, 0.2f, 0.45f, 0.17f);
                    k.L(0.45f, 0.17f, 0.47f, 0.06f, 0.54f, 0.16f); k.C(0.54f, 0.16f, 0.7f, 0.22f, 0.8f, 0.4f, 0.84f, 0.62f, 0.86f, 0.93f);
                    k.Dot(0.37f, 0.29f, 0.016f); k.C(0.15f, 0.47f, 0.2f, 0.49f, 0.25f, 0.46f); k.L(0.24f, 0.33f, 0.33f, 0.44f); k.L(0.33f, 0.44f, 0.52f, 0.28f);
                    k.C(0.44f, 0.16f, 0.36f, 0.08f, 0.28f, 0.03f, 0.22f, 0.07f); k.C(0.45f, 0.14f, 0.4f, 0.05f, 0.34f, 0.01f);
                    if (!done) return true;
                    for (int i = 0; i < 5; i++) { float y = 0.24f + i * 0.13f, x = 0.64f + i * 0.045f; k.C(x, y, x - 0.09f, y + 0.07f, x - 0.05f, y + 0.13f); }
                    k.Fill(Palette.Hex("#2f4fa8"), 40f, false, 0.21f, 0.68f, 0.84f, 0.7f, 0.85f, 0.8f, 0.19f, 0.79f);
                    k.Fill(Palette.Hex("#e8b94c"), -40f, false, 0.28f, 0.28f, 0.36f, 0.2f, 0.44f, 0.18f, 0.37f, 0.27f, 0.31f, 0.35f);
                    return true;
                case "prize_horse":
                    // a horse's head, a wreath of laurel round its neck
                    k.C(0.16f, 0.9f, 0.26f, 0.64f, 0.36f, 0.5f, 0.28f, 0.48f, 0.2f, 0.56f, 0.13f, 0.52f, 0.12f, 0.44f, 0.24f, 0.32f, 0.36f, 0.2f, 0.45f, 0.17f);
                    k.L(0.45f, 0.17f, 0.47f, 0.06f, 0.54f, 0.16f); k.C(0.54f, 0.16f, 0.7f, 0.22f, 0.8f, 0.4f, 0.84f, 0.62f, 0.86f, 0.9f);
                    k.Dot(0.37f, 0.29f, 0.016f); k.C(0.15f, 0.47f, 0.2f, 0.49f, 0.25f, 0.46f);
                    k.C(0.22f, 0.72f, 0.4f, 0.86f, 0.62f, 0.82f, 0.84f, 0.64f);
                    for (int i = 0; i < 7; i++) { float t = i / 6f, x = 0.25f + 0.56f * t, y = 0.74f + 0.32f * t * (1f - t) - 0.06f * t; k.L(x, y, x - 0.02f, y - 0.07f, x + 0.05f, y - 0.02f); k.L(x, y, x + 0.03f, y + 0.08f, x + 0.06f, y + 0.01f); }
                    if (!done) return true;
                    for (int i = 0; i < 3; i++) { float y = 0.24f + i * 0.12f, x = 0.64f + i * 0.05f; k.C(x, y, x - 0.09f, y + 0.07f, x - 0.05f, y + 0.13f); }
                    k.L(0.05f, 0.12f, 0.12f, 0.17f); k.L(0.17f, 0.03f, 0.19f, 0.1f); k.L(0.92f, 0.2f, 0.86f, 0.24f);
                    k.Fill(Palette.Hex("#e0a544"), -40f, false, 0.14f, 0.46f, 0.26f, 0.32f, 0.44f, 0.18f, 0.55f, 0.18f, 0.72f, 0.3f, 0.8f, 0.6f, 0.6f, 0.76f, 0.3f, 0.72f, 0.36f, 0.5f);
                    k.Fill(Palette.Hex("#5f9a4b"), 30f, false, 0.22f, 0.7f, 0.5f, 0.78f, 0.84f, 0.6f, 0.86f, 0.7f, 0.55f, 0.9f, 0.24f, 0.8f);
                    return true;
                case "gold_ring":
                    // the ring across a road, its ribbons, and the road through it
                    k.E(0.5f, 0.42f, 0.33f, 0.33f); k.E(0.5f, 0.42f, 0.27f, 0.27f);
                    k.L(0.36f, 0.97f, 0.47f, 0.6f); k.L(0.64f, 0.97f, 0.53f, 0.6f);
                    k.L(0.5f, 0.13f, 0.47f, 0.06f, 0.53f, 0.06f, 0.5f, 0.13f);
                    k.C(0.18f, 0.55f, 0.1f, 0.68f, 0.14f, 0.82f); k.C(0.2f, 0.56f, 0.18f, 0.7f, 0.22f, 0.8f); k.C(0.82f, 0.55f, 0.9f, 0.68f, 0.86f, 0.82f); k.C(0.8f, 0.56f, 0.82f, 0.7f, 0.78f, 0.8f);
                    if (!done) return true;
                    for (int i = 0; i < 9; i++) { var d = Vector2.FromAngle(Mathf.Tau * i / 9f - 0.5f); k.L(0.5f + d.X * 0.38f, 0.42f + d.Y * 0.38f, 0.5f + d.X * 0.45f, 0.42f + d.Y * 0.45f); }
                    k.FillE(Palette.Hex("#f2c14e"), -40f, 0.5f, 0.42f, 0.32f, 0.32f);
                    k.Fill(Palette.Hex("#c9a46a"), 20f, false, 0.38f, 0.95f, 0.62f, 0.95f, 0.53f, 0.63f, 0.47f, 0.63f);
                    return true;
                case "record_cup":
                    // the cup, with a one on it
                    k.C(0.27f, 0.13f, 0.28f, 0.38f, 0.38f, 0.54f, 0.5f, 0.57f, 0.62f, 0.54f, 0.72f, 0.38f, 0.73f, 0.13f); k.C(0.27f, 0.13f, 0.5f, 0.18f, 0.73f, 0.13f); k.C(0.27f, 0.13f, 0.5f, 0.08f, 0.73f, 0.13f);
                    k.C(0.28f, 0.2f, 0.14f, 0.17f, 0.13f, 0.34f, 0.32f, 0.42f); k.C(0.72f, 0.2f, 0.86f, 0.17f, 0.87f, 0.34f, 0.68f, 0.42f);
                    k.L(0.46f, 0.57f, 0.45f, 0.72f); k.L(0.54f, 0.57f, 0.55f, 0.72f);
                    k.L(0.34f, 0.73f, 0.66f, 0.73f, 0.68f, 0.9f, 0.32f, 0.9f, 0.34f, 0.73f);
                    if (!done) return true;
                    k.L(0.46f, 0.3f, 0.51f, 0.25f, 0.51f, 0.46f); k.L(0.4f, 0.81f, 0.6f, 0.81f);
                    k.L(0.1f, 0.06f, 0.16f, 0.1f); k.L(0.9f, 0.06f, 0.84f, 0.1f); k.L(0.5f, 0.0f, 0.5f, 0.05f);
                    k.Fill(Palette.Hex("#f2c14e"), -40f, true, 0.28f, 0.15f, 0.3f, 0.37f, 0.4f, 0.53f, 0.5f, 0.56f, 0.6f, 0.53f, 0.7f, 0.37f, 0.72f, 0.15f, 0.5f, 0.18f);
                    k.Fill(Palette.Hex("#8a5a34"), 30f, false, 0.34f, 0.74f, 0.66f, 0.74f, 0.67f, 0.89f, 0.33f, 0.89f);
                    return true;
                case "on_show":
                    // a gem on its cushion on a plinth, shining
                    k.L(0.5f, 0.14f, 0.36f, 0.27f, 0.5f, 0.47f, 0.64f, 0.27f, 0.5f, 0.14f);
                    k.C(0.29f, 0.53f, 0.5f, 0.46f, 0.71f, 0.53f); k.C(0.29f, 0.53f, 0.5f, 0.61f, 0.71f, 0.53f);
                    k.L(0.25f, 0.61f, 0.75f, 0.61f, 0.73f, 0.68f, 0.27f, 0.68f, 0.25f, 0.61f);
                    k.L(0.34f, 0.69f, 0.36f, 0.88f); k.L(0.66f, 0.69f, 0.64f, 0.88f);
                    k.L(0.25f, 0.89f, 0.75f, 0.89f, 0.78f, 0.96f, 0.22f, 0.96f, 0.25f, 0.89f);
                    if (!done) return true;
                    k.L(0.36f, 0.27f, 0.64f, 0.27f); k.L(0.44f, 0.27f, 0.5f, 0.46f); k.L(0.56f, 0.27f, 0.5f, 0.46f);
                    foreach (float x in new[] { 0.43f, 0.5f, 0.57f }) k.L(x, 0.71f, x, 0.87f);
                    k.L(0.2f, 0.1f, 0.28f, 0.16f); k.L(0.8f, 0.1f, 0.72f, 0.16f); k.L(0.5f, 0.01f, 0.5f, 0.08f); k.L(0.16f, 0.31f, 0.25f, 0.3f); k.L(0.84f, 0.31f, 0.75f, 0.3f);
                    k.Fill(Palette.Hex("#6fb7d6"), -40f, false, 0.5f, 0.15f, 0.37f, 0.27f, 0.5f, 0.45f, 0.63f, 0.27f);
                    k.Fill(Palette.Hex("#c0394f"), 40f, true, 0.31f, 0.53f, 0.5f, 0.48f, 0.69f, 0.53f, 0.5f, 0.59f);
                    return true;
                case "swap":
                    // two parcels changing hands: one goes over, the other comes back under
                    k.L(0.02f, 0.33f, 0.37f, 0.29f, 0.4f, 0.63f, 0.05f, 0.66f, 0.02f, 0.33f);
                    k.L(0.6f, 0.39f, 0.95f, 0.365f, 0.975f, 0.69f, 0.63f, 0.715f, 0.6f, 0.39f);
                    k.C(0.2f, 0.22f, 0.48f, 0.05f, 0.76f, 0.29f);
                    k.L(0.66f, 0.27f, 0.77f, 0.31f, 0.78f, 0.19f);
                    k.C(0.8f, 0.79f, 0.52f, 0.97f, 0.22f, 0.73f);
                    k.L(0.32f, 0.75f, 0.21f, 0.72f, 0.22f, 0.84f);
                    if (!done) return true;
                    k.L(0.2f, 0.31f, 0.22f, 0.64f); k.L(0.035f, 0.49f, 0.385f, 0.46f);
                    k.L(0.78f, 0.38f, 0.8f, 0.7f); k.L(0.615f, 0.55f, 0.965f, 0.53f);
                    k.Fill(Clay, -40f, false, 0.02f, 0.33f, 0.37f, 0.29f, 0.4f, 0.63f, 0.05f, 0.66f);
                    k.Fill(Straw, 40f, false, 0.6f, 0.39f, 0.95f, 0.365f, 0.975f, 0.69f, 0.63f, 0.715f);
                    return true;
                case "basket":
                    k.C(0.1f, 0.5f, 0.5f, 0.57f, 0.9f, 0.5f); k.C(0.1f, 0.5f, 0.2f, 0.88f, 0.5f, 0.94f, 0.8f, 0.88f, 0.9f, 0.5f); k.C(0.14f, 0.5f, 0.2f, 0.14f, 0.5f, 0.05f, 0.8f, 0.14f, 0.86f, 0.5f);
                    k.C(0.2f, 0.51f, 0.22f, 0.36f, 0.36f, 0.34f, 0.42f, 0.46f, 0.42f, 0.54f); k.C(0.42f, 0.46f, 0.48f, 0.32f, 0.6f, 0.34f, 0.63f, 0.44f, 0.62f, 0.54f); k.C(0.62f, 0.44f, 0.72f, 0.36f, 0.8f, 0.43f, 0.8f, 0.51f);
                    if (!done) return true;
                    k.C(0.16f, 0.66f, 0.5f, 0.73f, 0.84f, 0.66f); k.C(0.19f, 0.8f, 0.5f, 0.86f, 0.81f, 0.8f);
                    foreach (float x in new[] { 0.28f, 0.43f, 0.57f, 0.72f }) k.L(x, 0.56f, 0.5f + (x - 0.5f) * 0.7f, 0.9f);
                    k.Fill(Straw, -40f, true, 0.12f, 0.52f, 0.5f, 0.59f, 0.88f, 0.52f, 0.79f, 0.87f, 0.5f, 0.92f, 0.21f, 0.87f);
                    k.Fill(Palette.Hex("#e0453a"), 40f, true, 0.21f, 0.5f, 0.23f, 0.37f, 0.36f, 0.36f, 0.41f, 0.46f, 0.41f, 0.53f); k.Fill(Palette.Hex("#8e4a94"), 40f, true, 0.43f, 0.53f, 0.43f, 0.46f, 0.49f, 0.34f, 0.6f, 0.36f, 0.62f, 0.53f); k.Fill(Palette.Hex("#f08a2c"), 40f, true, 0.63f, 0.52f, 0.64f, 0.44f, 0.72f, 0.38f, 0.79f, 0.5f);
                    return true;
            }
            return false;
        }
    }
}
