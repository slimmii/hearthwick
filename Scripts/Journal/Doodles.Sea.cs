// The drawings of the journal's chapter about the sea: its creatures (JournalBook.SeaLife), the sunken places
// (SeaLife/Model/SeaPlaces.cs) and the icons of the deeds done down there. Drawn the way Doodles.cs says.
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Journal
{
    public static partial class Doodles
    {
        static readonly Color SeaBlue = Palette.Hex("#3b97b3"), Weed = Palette.Hex("#5f9a55"), StoneGrey = Palette.Hex("#8f9c98"), Timber = Palette.Hex("#9a6640"), Glow = Palette.Hex("#f2c14e");

        static void Bubbles(Sketch k, params float[] xyr) { for (int i = 0; i + 2 < xyr.Length; i += 3) k.E(xyr[i], xyr[i + 1], xyr[i + 2], xyr[i + 2]); }

        /// <summary>The sea floor under a thing: a line of sand, a tuft of weed at each end.</summary>
        static void Floor(Sketch k, float y, bool known)
        {
            k.C(0.04f, y, 0.22f, y + 0.025f, 0.42f, y + 0.005f, 0.64f, y + 0.03f, 0.96f, y + 0.005f);
            if (!known) return;
            var was = k.Ink; k.Ink = new Color(Weed.Darkened(0.15f), 0.9f);
            k.C(0.07f, y, 0.04f, y - 0.07f, 0.08f, y - 0.13f); k.C(0.1f, y, 0.12f, y - 0.06f, 0.1f, y - 0.1f);
            k.C(0.92f, y, 0.95f, y - 0.06f, 0.91f, y - 0.12f); k.C(0.89f, y, 0.87f, y - 0.05f, 0.885f, y - 0.085f);
            k.Ink = was;
        }

        /// <summary>A creature of the sea or a sunken place ("sea:marigold").</summary>
        public static void Sea(Pencil pen, string id, Rect2 box, int seed, bool known = true)
        {
            var k = In(pen, box, seed, known);
            switch (id)
            {
                case "turtle":
                {
                    // from the side, swimming up to the right: the shell, the long front flipper down, the head
                    k.C(0.2f, 0.56f, 0.28f, 0.4f, 0.46f, 0.31f, 0.62f, 0.36f, 0.72f, 0.5f);
                    k.C(0.2f, 0.56f, 0.4f, 0.62f, 0.6f, 0.59f, 0.72f, 0.5f);
                    k.C(0.7f, 0.46f, 0.76f, 0.36f, 0.86f, 0.34f, 0.92f, 0.41f, 0.88f, 0.48f, 0.78f, 0.5f, 0.72f, 0.5f);
                    k.C(0.62f, 0.57f, 0.6f, 0.72f, 0.48f, 0.86f, 0.42f, 0.87f, 0.46f, 0.74f, 0.5f, 0.6f);
                    k.C(0.24f, 0.57f, 0.14f, 0.62f, 0.07f, 0.72f, 0.16f, 0.72f, 0.29f, 0.6f);
                    if (!known) break;
                    k.Dot(0.855f, 0.4f, 0.013f); k.C(0.91f, 0.43f, 0.875f, 0.45f, 0.85f, 0.445f);
                    k.L(0.36f, 0.37f, 0.4f, 0.48f, 0.34f, 0.585f); k.L(0.5f, 0.32f, 0.54f, 0.46f, 0.5f, 0.6f); k.L(0.28f, 0.47f, 0.4f, 0.48f, 0.54f, 0.46f, 0.68f, 0.45f);
                    Bubbles(k, 0.93f, 0.24f, 0.018f, 0.88f, 0.17f, 0.012f, 0.95f, 0.12f, 0.022f);
                    k.Fill(Palette.Hex("#a8743c"), -40f, true, 0.2f, 0.56f, 0.28f, 0.4f, 0.46f, 0.31f, 0.62f, 0.36f, 0.72f, 0.5f, 0.6f, 0.59f, 0.4f, 0.62f);
                    var skin = Palette.Hex("#5f9a6a");
                    k.Fill(skin, 50f, true, 0.7f, 0.46f, 0.76f, 0.36f, 0.86f, 0.34f, 0.92f, 0.41f, 0.88f, 0.48f, 0.78f, 0.5f);
                    k.Fill(skin, 50f, true, 0.62f, 0.57f, 0.6f, 0.72f, 0.48f, 0.86f, 0.42f, 0.87f, 0.46f, 0.74f, 0.5f, 0.6f);
                    k.Fill(skin, 50f, true, 0.24f, 0.57f, 0.14f, 0.62f, 0.07f, 0.72f, 0.16f, 0.72f, 0.29f, 0.6f);
                    break;
                }
                case "seahorse":
                {
                    // the snout to the right, the belly out, the tail curled up on itself
                    k.C(0.5f, 0.12f, 0.42f, 0.17f, 0.41f, 0.28f, 0.36f, 0.4f, 0.37f, 0.55f, 0.45f, 0.68f, 0.5f, 0.78f, 0.46f, 0.88f, 0.36f, 0.88f, 0.34f, 0.8f, 0.4f, 0.77f, 0.42f, 0.82f);
                    k.C(0.5f, 0.12f, 0.6f, 0.13f, 0.63f, 0.2f, 0.78f, 0.235f, 0.79f, 0.275f, 0.64f, 0.28f, 0.55f, 0.32f, 0.6f, 0.42f, 0.61f, 0.54f, 0.56f, 0.66f, 0.57f, 0.8f, 0.5f, 0.93f, 0.36f, 0.95f, 0.27f, 0.86f, 0.29f, 0.76f);
                    k.L(0.46f, 0.14f, 0.45f, 0.06f, 0.5f, 0.1f, 0.54f, 0.04f, 0.56f, 0.12f);
                    k.C(0.37f, 0.42f, 0.26f, 0.4f, 0.25f, 0.52f, 0.37f, 0.54f);
                    if (!known) break;
                    k.Dot(0.565f, 0.2f, 0.015f);
                    for (int i = 0; i < 5; i++) k.C(0.385f + 0.012f * i, 0.4f + 0.07f * i, 0.48f, 0.425f + 0.07f * i, 0.59f - 0.005f * i, 0.4f + 0.07f * i);
                    k.L(0.29f, 0.42f, 0.36f, 0.46f); k.L(0.27f, 0.47f, 0.36f, 0.49f);
                    k.Fill(Glow, -40f, true, 0.5f, 0.12f, 0.41f, 0.28f, 0.36f, 0.42f, 0.38f, 0.57f, 0.5f, 0.76f, 0.57f, 0.76f, 0.56f, 0.64f, 0.61f, 0.52f, 0.59f, 0.4f, 0.55f, 0.31f, 0.64f, 0.27f, 0.62f, 0.17f);
                    k.Fill(Palette.Hex("#e8894e"), 20f, true, 0.37f, 0.42f, 0.26f, 0.4f, 0.25f, 0.52f, 0.37f, 0.54f);
                    Bubbles(k, 0.86f, 0.17f, 0.016f, 0.9f, 0.1f, 0.022f);
                    break;
                }
                case "octopus":
                {
                    // a round head, arms every way, one of them up: hello
                    k.C(0.34f, 0.5f, 0.27f, 0.36f, 0.32f, 0.19f, 0.5f, 0.12f, 0.66f, 0.2f, 0.7f, 0.36f, 0.64f, 0.5f);
                    k.C(0.35f, 0.5f, 0.24f, 0.56f, 0.18f, 0.68f, 0.1f, 0.72f, 0.06f, 0.66f, 0.1f, 0.62f);
                    k.C(0.4f, 0.54f, 0.32f, 0.66f, 0.3f, 0.8f, 0.2f, 0.86f, 0.15f, 0.8f);
                    k.C(0.46f, 0.55f, 0.44f, 0.7f, 0.46f, 0.84f, 0.38f, 0.92f, 0.33f, 0.87f);
                    k.C(0.54f, 0.55f, 0.56f, 0.7f, 0.54f, 0.84f, 0.62f, 0.92f, 0.67f, 0.86f);
                    k.C(0.6f, 0.54f, 0.68f, 0.66f, 0.72f, 0.78f, 0.82f, 0.82f, 0.86f, 0.75f);
                    k.C(0.64f, 0.5f, 0.76f, 0.5f, 0.86f, 0.4f, 0.86f, 0.26f, 0.79f, 0.2f, 0.75f, 0.26f);
                    if (!known) break;
                    k.E(0.42f, 0.37f, 0.04f, 0.048f); k.E(0.57f, 0.37f, 0.04f, 0.048f); k.Dot(0.43f, 0.375f, 0.018f); k.Dot(0.575f, 0.375f, 0.018f);
                    k.C(0.46f, 0.46f, 0.5f, 0.48f, 0.54f, 0.46f);
                    foreach (var (x, y) in new[] { (0.2f, 0.69f), (0.33f, 0.74f), (0.47f, 0.75f), (0.57f, 0.75f), (0.7f, 0.69f), (0.84f, 0.35f) }) k.E(x, y, 0.011f, 0.011f);
                    k.L(0.93f, 0.2f, 0.97f, 0.16f); k.L(0.94f, 0.28f, 0.99f, 0.28f);
                    k.Fill(Palette.Hex("#e0704a"), -40f, true, 0.34f, 0.5f, 0.27f, 0.36f, 0.32f, 0.19f, 0.5f, 0.12f, 0.66f, 0.2f, 0.7f, 0.36f, 0.64f, 0.5f, 0.5f, 0.56f);
                    break;
                }
                case "jellyfish":
                {
                    k.C(0.2f, 0.42f, 0.22f, 0.24f, 0.36f, 0.12f, 0.5f, 0.1f, 0.64f, 0.12f, 0.78f, 0.24f, 0.8f, 0.42f);
                    k.C(0.2f, 0.42f, 0.28f, 0.47f, 0.35f, 0.42f, 0.43f, 0.47f, 0.5f, 0.42f, 0.57f, 0.47f, 0.65f, 0.42f, 0.72f, 0.47f, 0.8f, 0.42f);
                    foreach (var (x, l) in new[] { (0.28f, 0.8f), (0.4f, 0.93f), (0.6f, 0.9f), (0.72f, 0.78f) }) k.C(x, 0.46f, x - 0.035f, Mathf.Lerp(0.46f, l, 0.33f), x + 0.035f, Mathf.Lerp(0.46f, l, 0.67f), x - 0.015f, l);
                    if (!known) break;
                    k.C(0.46f, 0.45f, 0.43f, 0.55f, 0.49f, 0.62f, 0.45f, 0.72f); k.C(0.54f, 0.45f, 0.57f, 0.54f, 0.51f, 0.63f, 0.56f, 0.74f);
                    k.C(0.36f, 0.4f, 0.37f, 0.27f, 0.46f, 0.18f); k.C(0.64f, 0.4f, 0.63f, 0.27f, 0.54f, 0.18f);
                    k.Dot(0.43f, 0.33f, 0.012f); k.Dot(0.57f, 0.33f, 0.012f); k.C(0.47f, 0.365f, 0.5f, 0.38f, 0.53f, 0.365f);
                    k.Fill(Palette.Hex("#e58fd0"), -40f, true, 0.2f, 0.42f, 0.22f, 0.24f, 0.36f, 0.12f, 0.5f, 0.1f, 0.64f, 0.12f, 0.78f, 0.24f, 0.8f, 0.42f, 0.5f, 0.43f);
                    k.L(0.1f, 0.2f, 0.14f, 0.23f); k.L(0.16f, 0.1f, 0.19f, 0.14f); k.L(0.9f, 0.2f, 0.86f, 0.23f); k.L(0.84f, 0.1f, 0.81f, 0.14f);
                    break;
                }
                case "ray":
                {
                    // from above, gliding up the page
                    k.C(0.43f, 0.24f, 0.28f, 0.3f, 0.14f, 0.44f, 0.04f, 0.62f, 0.2f, 0.58f, 0.36f, 0.64f, 0.46f, 0.72f);
                    k.C(0.57f, 0.24f, 0.72f, 0.3f, 0.86f, 0.44f, 0.96f, 0.62f, 0.8f, 0.58f, 0.64f, 0.64f, 0.54f, 0.72f);
                    k.C(0.43f, 0.24f, 0.39f, 0.16f, 0.42f, 0.1f, 0.46f, 0.18f, 0.5f, 0.22f, 0.54f, 0.18f, 0.58f, 0.1f, 0.61f, 0.16f, 0.57f, 0.24f);
                    k.C(0.46f, 0.72f, 0.5f, 0.76f, 0.54f, 0.72f); k.C(0.5f, 0.75f, 0.52f, 0.85f, 0.47f, 0.96f);
                    if (!known) break;
                    k.Dot(0.43f, 0.27f, 0.012f); k.Dot(0.57f, 0.27f, 0.012f);
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.L(0.5f + s * 0.05f, 0.4f + i * 0.045f, 0.5f + s * 0.1f, 0.385f + i * 0.045f);
                    k.Fill(Palette.Hex("#4a6f9a"), -40f, true, 0.43f, 0.24f, 0.28f, 0.3f, 0.14f, 0.44f, 0.04f, 0.62f, 0.2f, 0.58f, 0.36f, 0.64f, 0.5f, 0.75f, 0.64f, 0.64f, 0.8f, 0.58f, 0.96f, 0.62f, 0.86f, 0.44f, 0.72f, 0.3f, 0.57f, 0.24f);
                    break;
                }
                case "whale":
                {
                    k.C(0.06f, 0.5f, 0.1f, 0.34f, 0.28f, 0.28f, 0.48f, 0.32f, 0.66f, 0.42f, 0.8f, 0.44f, 0.87f, 0.36f);
                    k.C(0.06f, 0.5f, 0.12f, 0.64f, 0.3f, 0.7f, 0.5f, 0.66f, 0.68f, 0.54f, 0.82f, 0.5f, 0.89f, 0.44f);
                    k.C(0.87f, 0.36f, 0.79f, 0.27f, 0.78f, 0.21f, 0.87f, 0.24f, 0.91f, 0.3f, 0.95f, 0.24f, 0.99f, 0.26f, 0.97f, 0.36f, 0.89f, 0.44f);
                    k.C(0.33f, 0.6f, 0.36f, 0.76f, 0.46f, 0.84f, 0.48f, 0.76f, 0.43f, 0.62f);
                    if (!known) break;
                    k.C(0.07f, 0.52f, 0.18f, 0.5f, 0.26f, 0.53f); k.Dot(0.28f, 0.47f, 0.013f);
                    for (int i = 0; i < 4; i++) k.C(0.1f + i * 0.045f, 0.56f + i * 0.012f, 0.16f + i * 0.05f, 0.61f + i * 0.012f, 0.24f + i * 0.055f, 0.63f + i * 0.01f);
                    k.C(0.57f, 0.36f, 0.62f, 0.31f, 0.65f, 0.41f);
                    // (it sings)
                    k.L(0.1f, 0.2f, 0.1f, 0.09f, 0.17f, 0.07f, 0.17f, 0.18f); k.Dot(0.085f, 0.2f, 0.017f); k.Dot(0.155f, 0.18f, 0.017f);
                    k.L(0.3f, 0.16f, 0.3f, 0.05f, 0.34f, 0.08f); k.Dot(0.285f, 0.16f, 0.017f);
                    k.Fill(Palette.Hex("#4f7f9c"), -40f, true, 0.06f, 0.5f, 0.1f, 0.34f, 0.28f, 0.28f, 0.48f, 0.32f, 0.66f, 0.42f, 0.8f, 0.44f, 0.87f, 0.38f, 0.89f, 0.44f, 0.82f, 0.5f, 0.68f, 0.53f, 0.45f, 0.54f, 0.26f, 0.53f);
                    k.Fill(Palette.Hex("#4f7f9c"), 60f, true, 0.33f, 0.6f, 0.36f, 0.76f, 0.46f, 0.84f, 0.48f, 0.76f, 0.43f, 0.62f);
                    break;
                }
                case "sea:marigold":
                case "sea:grey_heron":
                {
                    bool deep = id == "sea:grey_heron";
                    // the hull, leaning; what is left of the masts
                    if (!deep)
                    {
                        k.C(0.12f, 0.44f, 0.16f, 0.64f, 0.26f, 0.82f, 0.7f, 0.83f, 0.84f, 0.66f, 0.92f, 0.36f);
                        k.C(0.12f, 0.44f, 0.3f, 0.56f, 0.56f, 0.57f, 0.76f, 0.5f, 0.92f, 0.36f);
                        k.L(0.42f, 0.56f, 0.36f, 0.12f); k.L(0.46f, 0.565f, 0.395f, 0.11f, 0.36f, 0.12f);
                        k.L(0.22f, 0.27f, 0.54f, 0.2f); k.L(0.9f, 0.4f, 1f, 0.24f);
                    }
                    else
                    {
                        k.C(0.08f, 0.5f, 0.13f, 0.68f, 0.24f, 0.83f, 0.44f, 0.84f); k.L(0.08f, 0.5f, 0.46f, 0.6f, 0.42f, 0.67f, 0.48f, 0.74f, 0.44f, 0.84f);
                        k.L(0.6f, 0.84f, 0.64f, 0.75f, 0.58f, 0.68f, 0.64f, 0.58f, 0.95f, 0.42f); k.C(0.6f, 0.84f, 0.78f, 0.82f, 0.9f, 0.66f, 0.95f, 0.42f);
                        k.L(0.28f, 0.55f, 0.36f, 0.22f); k.L(0.32f, 0.56f, 0.395f, 0.23f, 0.36f, 0.22f);
                        for (int i = 0; i < 2; i++) k.C(0.49f + i * 0.05f, 0.84f, 0.475f + i * 0.05f, 0.75f, 0.5f + i * 0.05f, 0.66f);
                    }
                    Floor(k, 0.85f, known);
                    if (!known) break;
                    if (!deep)
                    {
                        // a hole in her side, the planks, a scrap of sail
                        k.L(0.5f, 0.66f, 0.56f, 0.62f, 0.63f, 0.65f, 0.67f, 0.72f, 0.6f, 0.77f, 0.52f, 0.75f, 0.5f, 0.66f);
                        k.C(0.15f, 0.56f, 0.3f, 0.66f, 0.49f, 0.67f); k.C(0.2f, 0.7f, 0.34f, 0.76f, 0.51f, 0.75f); k.C(0.66f, 0.66f, 0.78f, 0.62f, 0.87f, 0.52f);
                        k.C(0.25f, 0.27f, 0.27f, 0.4f, 0.33f, 0.36f, 0.38f, 0.43f);
                        k.Fill(Palette.Hex("#3a3236"), 60f, false, 0.5f, 0.66f, 0.56f, 0.62f, 0.63f, 0.65f, 0.67f, 0.72f, 0.6f, 0.77f, 0.52f, 0.75f);
                        k.Fill(Timber, -30f, true, 0.12f, 0.44f, 0.16f, 0.64f, 0.26f, 0.82f, 0.7f, 0.83f, 0.84f, 0.66f, 0.92f, 0.36f, 0.76f, 0.5f, 0.56f, 0.57f, 0.3f, 0.56f);
                        Bubbles(k, 0.64f, 0.48f, 0.016f, 0.67f, 0.39f, 0.022f, 0.63f, 0.31f, 0.014f);
                    }
                    else
                    {
                        // a chest by her side, lit by what lives down there
                        k.L(0.16f, 0.62f, 0.4f, 0.69f); k.L(0.19f, 0.73f, 0.42f, 0.77f); k.L(0.68f, 0.68f, 0.91f, 0.56f); k.L(0.69f, 0.77f, 0.86f, 0.69f);
                        k.L(0.7f, 0.9f, 0.7f, 0.97f, 0.82f, 0.97f, 0.82f, 0.9f, 0.7f, 0.9f); k.C(0.7f, 0.9f, 0.71f, 0.86f, 0.81f, 0.86f, 0.82f, 0.9f); k.Dot(0.76f, 0.92f, 0.009f);
                        k.Fill(Glow, -40f, false, 0.7f, 0.87f, 0.82f, 0.87f, 0.82f, 0.97f, 0.7f, 0.97f);
                        k.Fill(Timber.Darkened(0.2f), -30f, false, 0.08f, 0.5f, 0.46f, 0.6f, 0.44f, 0.83f, 0.24f, 0.83f, 0.13f, 0.68f);
                        k.Fill(Timber.Darkened(0.2f), -30f, false, 0.64f, 0.58f, 0.95f, 0.42f, 0.9f, 0.66f, 0.78f, 0.82f, 0.6f, 0.84f);
                        Bubbles(k, 0.52f, 0.5f, 0.016f, 0.55f, 0.4f, 0.022f, 0.51f, 0.31f, 0.014f);
                    }
                    break;
                }
                case "sea:underholm":
                {
                    // the chapel with its bell, a house on either side, the fountain's column before it
                    k.L(0.32f, 0.84f, 0.32f, 0.42f, 0.5f, 0.2f, 0.68f, 0.42f, 0.68f, 0.84f);
                    k.L(0.42f, 0.84f, 0.42f, 0.68f); k.C(0.42f, 0.68f, 0.5f, 0.56f, 0.58f, 0.68f); k.L(0.58f, 0.68f, 0.58f, 0.84f);
                    k.E(0.5f, 0.44f, 0.06f, 0.06f);
                    k.L(0.04f, 0.84f, 0.04f, 0.6f, 0.12f, 0.5f, 0.17f, 0.56f, 0.22f, 0.5f, 0.28f, 0.58f, 0.28f, 0.84f);
                    k.L(0.73f, 0.84f, 0.73f, 0.56f, 0.82f, 0.62f, 0.88f, 0.54f, 0.96f, 0.64f, 0.96f, 0.84f);
                    Floor(k, 0.85f, known);
                    if (!known) break;
                    k.L(0.45f, 0.2f, 0.45f, 0.08f, 0.55f, 0.08f, 0.55f, 0.2f); k.C(0.475f, 0.18f, 0.48f, 0.12f, 0.5f, 0.11f, 0.52f, 0.12f, 0.525f, 0.18f, 0.475f, 0.18f);
                    k.L(0.1f, 0.66f, 0.2f, 0.66f, 0.2f, 0.75f, 0.1f, 0.75f, 0.1f, 0.66f); k.L(0.8f, 0.68f, 0.89f, 0.68f, 0.89f, 0.77f, 0.8f, 0.77f, 0.8f, 0.68f);
                    for (int i = 0; i < 4; i++) { float a = Mathf.Pi * 0.25f * i; k.L(0.5f - Mathf.Cos(a) * 0.06f, 0.44f - Mathf.Sin(a) * 0.06f, 0.5f + Mathf.Cos(a) * 0.06f, 0.44f + Mathf.Sin(a) * 0.06f); }
                    k.Fill(StoneGrey, -40f, false, 0.32f, 0.84f, 0.32f, 0.42f, 0.5f, 0.2f, 0.68f, 0.42f, 0.68f, 0.84f);
                    k.Fill(Weed, 50f, false, 0.04f, 0.84f, 0.04f, 0.6f, 0.12f, 0.5f, 0.17f, 0.56f, 0.22f, 0.5f, 0.28f, 0.58f, 0.28f, 0.84f);
                    k.Fill(SeaBlue, 50f, false, 0.73f, 0.84f, 0.73f, 0.56f, 0.82f, 0.62f, 0.88f, 0.54f, 0.96f, 0.64f, 0.96f, 0.84f);
                    k.Fill(Glow, 10f, false, 0.42f, 0.84f, 0.42f, 0.68f, 0.5f, 0.57f, 0.58f, 0.68f, 0.58f, 0.84f);
                    k.FillE(Palette.Hex("#d9553f"), 20f, 0.5f, 0.44f, 0.055f, 0.055f);
                    break;
                }
                case "sea:lighthouse":
                {
                    k.L(0.34f, 0.85f, 0.41f, 0.24f); k.L(0.66f, 0.85f, 0.6f, 0.3f);
                    k.L(0.41f, 0.24f, 0.45f, 0.17f, 0.49f, 0.26f, 0.54f, 0.2f, 0.6f, 0.3f);
                    k.L(0.44f, 0.85f, 0.44f, 0.75f); k.C(0.44f, 0.75f, 0.5f, 0.68f, 0.56f, 0.75f); k.L(0.56f, 0.75f, 0.56f, 0.85f);
                    Floor(k, 0.86f, known);
                    if (!known) break;
                    k.C(0.385f, 0.44f, 0.5f, 0.47f, 0.615f, 0.44f); k.C(0.365f, 0.62f, 0.5f, 0.655f, 0.635f, 0.62f);
                    k.L(0.47f, 0.4f, 0.47f, 0.34f, 0.53f, 0.34f, 0.53f, 0.4f, 0.47f, 0.4f); k.L(0.5f, 0.59f, 0.5f, 0.52f, 0.56f, 0.52f, 0.56f, 0.59f, 0.5f, 0.59f);
                    var was = k.Ink; k.Ink = new Color(Glow.Darkened(0.15f), 0.95f);
                    k.L(0.31f, 0.2f, 0.12f, 0.13f); k.L(0.31f, 0.28f, 0.1f, 0.3f); k.L(0.69f, 0.2f, 0.88f, 0.13f); k.L(0.69f, 0.28f, 0.9f, 0.3f);
                    k.Ink = new Color(SeaBlue, 0.85f);
                    k.C(0.04f, 0.07f, 0.16f, 0.03f, 0.28f, 0.07f, 0.4f, 0.03f, 0.52f, 0.07f, 0.64f, 0.03f, 0.76f, 0.07f, 0.88f, 0.03f, 0.96f, 0.06f);
                    k.Ink = was;
                    k.Fill(Palette.Hex("#d9553f"), -40f, false, 0.385f, 0.44f, 0.615f, 0.44f, 0.635f, 0.62f, 0.365f, 0.62f);
                    k.Fill(StoneGrey, -40f, false, 0.365f, 0.63f, 0.635f, 0.63f, 0.66f, 0.85f, 0.34f, 0.85f);
                    k.Fill(Glow, 20f, false, 0.47f, 0.4f, 0.47f, 0.34f, 0.53f, 0.34f, 0.53f, 0.4f);
                    break;
                }
                case "sea:grotto":
                {
                    // a heap of rocks with a way in, and what shines in there
                    k.C(0.05f, 0.85f, 0.07f, 0.66f, 0.2f, 0.58f, 0.2f, 0.4f, 0.36f, 0.32f, 0.42f, 0.18f, 0.6f, 0.17f, 0.68f, 0.31f, 0.82f, 0.4f, 0.82f, 0.58f, 0.94f, 0.67f, 0.95f, 0.85f);
                    k.C(0.26f, 0.85f, 0.28f, 0.62f, 0.4f, 0.47f, 0.52f, 0.45f, 0.66f, 0.5f, 0.74f, 0.64f, 0.75f, 0.85f);
                    k.L(0.45f, 0.85f, 0.43f, 0.64f, 0.5f, 0.54f, 0.56f, 0.65f, 0.55f, 0.85f);
                    Floor(k, 0.86f, known);
                    if (!known) break;
                    k.L(0.5f, 0.54f, 0.495f, 0.85f);
                    k.L(0.35f, 0.85f, 0.31f, 0.73f, 0.35f, 0.67f, 0.41f, 0.74f, 0.42f, 0.85f); k.L(0.6f, 0.85f, 0.61f, 0.76f, 0.67f, 0.69f, 0.7f, 0.76f, 0.67f, 0.85f);
                    k.C(0.2f, 0.58f, 0.27f, 0.6f, 0.3f, 0.57f); k.C(0.36f, 0.32f, 0.4f, 0.37f, 0.47f, 0.36f); k.C(0.82f, 0.58f, 0.77f, 0.6f, 0.75f, 0.57f);
                    k.Fill(Palette.Hex("#5f7688"), -40f, true, 0.06f, 0.84f, 0.07f, 0.66f, 0.2f, 0.58f, 0.2f, 0.4f, 0.36f, 0.32f, 0.42f, 0.18f, 0.6f, 0.17f, 0.68f, 0.31f, 0.82f, 0.4f, 0.82f, 0.58f, 0.94f, 0.67f, 0.94f, 0.84f, 0.77f, 0.84f, 0.75f, 0.64f, 0.66f, 0.49f, 0.52f, 0.44f, 0.39f, 0.46f, 0.27f, 0.62f, 0.24f, 0.84f);
                    k.Fill(Palette.Hex("#4fd0c6"), 70f, false, 0.45f, 0.85f, 0.43f, 0.64f, 0.5f, 0.54f, 0.56f, 0.65f, 0.55f, 0.85f);
                    k.Fill(Palette.Hex("#b07fe8"), 70f, false, 0.35f, 0.85f, 0.31f, 0.73f, 0.35f, 0.67f, 0.41f, 0.74f, 0.42f, 0.85f);
                    k.Fill(Palette.Hex("#f08fc8"), 70f, false, 0.6f, 0.85f, 0.61f, 0.76f, 0.67f, 0.69f, 0.7f, 0.76f, 0.67f, 0.85f);
                    break;
                }
            }
        }

        /// <summary>The icons of the sea's deeds; false when it is none of them.</summary>
        static bool SeaIcon(Pencil pen, string doodle, Rect2 box, int seed, bool done)
        {
            switch (doodle)
            {
                case "wreck": Sea(pen, "sea:marigold", box, seed, done); return true;
                case "seahorse": Sea(pen, "seahorse", box, seed, done); return true;
            }
            var k = In(pen, box, seed, done);
            switch (doodle)
            {
                case "sea_bell":
                    k.L(0.2f, 0.14f, 0.8f, 0.14f); k.L(0.5f, 0.14f, 0.5f, 0.22f);
                    k.C(0.5f, 0.22f, 0.36f, 0.25f, 0.33f, 0.45f, 0.29f, 0.64f, 0.2f, 0.74f);
                    k.C(0.5f, 0.22f, 0.64f, 0.25f, 0.67f, 0.45f, 0.71f, 0.64f, 0.8f, 0.74f);
                    k.C(0.2f, 0.74f, 0.5f, 0.8f, 0.8f, 0.74f);
                    k.E(0.5f, 0.83f, 0.05f, 0.05f);
                    if (!done) return true;
                    k.C(0.32f, 0.6f, 0.5f, 0.64f, 0.68f, 0.6f);
                    k.C(0.13f, 0.5f, 0.08f, 0.6f, 0.12f, 0.7f); k.C(0.87f, 0.5f, 0.92f, 0.6f, 0.88f, 0.7f);
                    Bubbles(k, 0.84f, 0.36f, 0.02f, 0.9f, 0.26f, 0.028f);
                    k.Fill(Palette.Hex("#5f9a86"), -40f, true, 0.5f, 0.22f, 0.36f, 0.26f, 0.33f, 0.45f, 0.29f, 0.64f, 0.2f, 0.74f, 0.5f, 0.79f, 0.8f, 0.74f, 0.71f, 0.64f, 0.67f, 0.45f, 0.64f, 0.26f);
                    return true;
                case "trench":
                    k.C(0.06f, 0.16f, 0.14f, 0.1f, 0.22f, 0.16f, 0.3f, 0.1f, 0.38f, 0.16f, 0.46f, 0.1f, 0.54f, 0.16f, 0.62f, 0.1f, 0.7f, 0.16f, 0.78f, 0.1f, 0.86f, 0.16f, 0.94f, 0.1f);
                    k.L(0.04f, 0.4f, 0.26f, 0.42f, 0.32f, 0.58f, 0.36f, 0.62f, 0.4f, 0.9f, 0.6f, 0.9f, 0.63f, 0.66f, 0.7f, 0.58f, 0.74f, 0.4f, 0.96f, 0.38f);
                    k.L(0.5f, 0.24f, 0.5f, 0.78f); k.L(0.44f, 0.69f, 0.5f, 0.79f, 0.56f, 0.69f);
                    if (!done) return true;
                    k.Fill(Palette.Hex("#b79a6a"), -40f, false, 0.04f, 0.42f, 0.26f, 0.43f, 0.32f, 0.58f, 0.36f, 0.62f, 0.39f, 0.94f, 0.04f, 0.94f);
                    k.Fill(Palette.Hex("#b79a6a"), -40f, false, 0.96f, 0.4f, 0.74f, 0.42f, 0.7f, 0.58f, 0.63f, 0.66f, 0.61f, 0.94f, 0.96f, 0.94f);
                    k.Fill(SeaBlue, 20f, false, 0.28f, 0.42f, 0.72f, 0.42f, 0.63f, 0.64f, 0.59f, 0.88f, 0.41f, 0.88f, 0.37f, 0.62f);
                    return true;
                case "sea_chart":
                    // a chart with a coast, a compass rose and crosses, all five
                    k.L(0.08f, 0.2f, 0.34f, 0.14f, 0.64f, 0.2f, 0.92f, 0.14f, 0.92f, 0.8f, 0.64f, 0.86f, 0.34f, 0.8f, 0.08f, 0.86f, 0.08f, 0.2f);
                    k.L(0.34f, 0.14f, 0.34f, 0.8f); k.L(0.64f, 0.2f, 0.64f, 0.86f);
                    if (!done) return true;
                    k.C(0.1f, 0.36f, 0.24f, 0.33f, 0.36f, 0.4f, 0.52f, 0.34f, 0.68f, 0.38f, 0.8f, 0.3f, 0.9f, 0.32f);
                    var was = k.Ink; k.Ink = new Color(Palette.Hex("#c8452f"), 0.95f);
                    foreach (var (x, y) in new[] { (0.2f, 0.5f), (0.3f, 0.7f), (0.48f, 0.52f), (0.56f, 0.72f), (0.8f, 0.48f) }) { k.L(x - 0.035f, y - 0.035f, x + 0.035f, y + 0.035f); k.L(x + 0.035f, y - 0.035f, x - 0.035f, y + 0.035f); }
                    k.Ink = was;
                    k.L(0.79f, 0.6f, 0.765f, 0.69f, 0.79f, 0.77f, 0.815f, 0.69f, 0.79f, 0.6f); k.L(0.72f, 0.69f, 0.86f, 0.69f);
                    k.Fill(Glow, -40f, false, 0.08f, 0.2f, 0.34f, 0.14f, 0.64f, 0.2f, 0.92f, 0.14f, 0.91f, 0.31f, 0.8f, 0.3f, 0.68f, 0.38f, 0.52f, 0.34f, 0.36f, 0.4f, 0.24f, 0.33f, 0.09f, 0.36f);
                    k.Fill(SeaBlue, 10f, false, 0.09f, 0.37f, 0.24f, 0.34f, 0.36f, 0.41f, 0.52f, 0.35f, 0.68f, 0.39f, 0.9f, 0.33f, 0.91f, 0.79f, 0.64f, 0.85f, 0.34f, 0.79f, 0.09f, 0.85f);
                    return true;
            }
            return false;
        }
    }
}
