// What one puts in a garden on the seabed (PropInfos, category "Sea"): the sea floor's own plants (SeaLife/SeaGardenMeshes.cs)
// at a garden's size, in a colour of one's choice, and a lantern of glowing buds to light the way. The fires of a house
// under water burn sea-green (Flame), its stairs are of pale coral stone. The sea room's own furniture is PropMeshes.SeaRoom.cs.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.SeaLife;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        /// <summary>Building for a lot under water (BuildingMesher.Build).</summary>
        [ThreadStatic] public static bool UnderSea;

        static readonly Color SeaStair = Palette.Hex("#dcc6b6");
        static readonly Color ShellLilac = Palette.Hex("#c9a3e6"), ShellPink = Palette.Hex("#f7b5a6"), ShellCream = Palette.Hex("#ffe6cf"),
            SeaPearl = Palette.Hex("#fffaf2"), SpongeY = Palette.Hex("#f2c94c"), SeaCoral = Palette.Hex("#f0755c"),
            SeaCoralPale = Palette.Hex("#f7a48f"), SeaRockC = Palette.Hex("#5f807f"), PaleStone = Palette.Hex("#eadfce");
        static readonly Color SeaFlameO = Palette.Hex("#2fc4b4"), SeaFlameY = Palette.Hex("#c9fff0"), SeaWarm = new(0.45f, 0.95f, 0.85f);
        static Color FlameOuter => UnderSea ? SeaFlameO : FlameO;
        static Color FlameInner => UnderSea ? SeaFlameY : FlameY;

        static Color TintOf(Color[] a, int seed) => a[(int)((uint)(seed * 2654435761u) % (uint)a.Length)];

        static void SeaPlant(MeshBuilder b, Material mat, float scale, float yaw, Color tint, Func<Mesh> plant)
        {
            b.Use(mat);
            b.UvScale = 1f;
            using (b.PushXf(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * scale), Vector3.Zero)))
                SeaGardenMeshes.Into(b, tint, plant);
        }

        static void RegisterSea()
        {
            builders["sea_coral"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.35f, s, Pick(c, TintOf(SeaGardenMeshes.CoralTints, s)), () => SeaGardenMeshes.Branching(s % 2 == 0 ? 1 : 4));
            builders["sea_fan"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.3f, 0f, Pick(c, TintOf(SeaGardenMeshes.FanTints, s)), SeaGardenMeshes.Fan);
            builders["sea_table"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.1f, s, Pick(c, TintOf(SeaGardenMeshes.CoralTints, s)), SeaGardenMeshes.Table);
            builders["sea_tubes"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 1.4f, s, Pick(c, Palette.Hex("#f0cf40")), SeaGardenMeshes.Tubes);
            builders["sea_anemone"] = (b, c, s) => SeaPlant(b, SeaMat.Sway(0.05f, 0.35f), 1.5f, s, Pick(c, TintOf(SeaGardenMeshes.SoftTints, s)), SeaGardenMeshes.Anemone);
            builders["sea_grass"] = (b, c, s) =>
            {
                for (int k = 0; k < 3; k++)
                    using (b.PushXf(new Vector3(0.36f * Mathf.Cos(k * 2.1f + s), 0f, 0.36f * Mathf.Sin(k * 2.1f + s))))
                        SeaPlant(b, SeaMat.Leaf(0.16f, 0.7f), 0.9f + 0.15f * k, k + s, Pick(c, Palette.Hex("#62b060")), SeaGardenMeshes.Grass);
            };
            builders["sea_kelp"] = (b, c, s) => SeaPlant(b, SeaMat.Leaf(0.5f, 5f), 0.72f, s, Pick(c, Palette.Hex("#6f9a44")), () => SeaGardenMeshes.Kelp(s % 2 == 0 ? 70 : 170));
            builders["sea_shell"] = (b, c, s) => SeaPlant(b, SeaMat.Still, 4.2f, s, Pick(c, Palette.Hex("#ffd9c8")), SeaGardenMeshes.Shell);
            builders["sea_lantern"] = (b, c, s) => SeaPlant(b, SeaMat.Leaf(0.06f, 1.4f), 1.5f, s, Pick(c, Palette.Hex("#7ff6ea")), () => SeaGardenMeshes.Lantern(120));
            lights["sea_lantern"] = new PropLight(new Vector3(0, 1.4f, 0), new Color(0.6f, 1f, 0.94f), 2.0f, 7f);
            builders["clam_bed"] = ClamBed;
            builders["pearl_lamp"] = PearlLamp;
            lights["pearl_lamp"] = new PropLight(new Vector3(0, 1.46f, 0), new Color(1f, 0.92f, 0.8f), 1.5f, 5f);
            builders["coral_shelf"] = CoralShelf;
            builders["clam_chest"] = ClamChest;
            builders["rock_table"] = RockTable;
            builders["sponge_pouf"] = SpongePouf;
            builders["sand_dollar_rug"] = SandDollarRug;
            builders["shell_mirror"] = ShellMirror;
            builders["jelly_lantern"] = JellyLantern;
            lights["jelly_lantern"] = new PropLight(new Vector3(0.25f, 1.6f, 0), new Color(0.85f, 0.7f, 1f), 1.6f, 6f);
        }
    }
}
