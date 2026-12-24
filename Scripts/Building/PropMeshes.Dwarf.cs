// The dwarves' furniture (PropInfo.Rock) among the props: what it looks like is Dwarves/HoldMeshes.Furniture.cs, made with what
// their city is made with.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Dwarves;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static void RegisterDwarf()
        {
            void Add(string id, Action<MeshBuilder, int, int> draw) => builders[id] = (b, c, s) => HoldMeshes.Furnish(b, () => draw(b, c, s));
            Add("dwarf_bed", (b, c, s) => HoldMeshes.DwarfBed(b, c, s, 2.2f));
            Add("dwarf_cot", (b, c, s) => HoldMeshes.DwarfBed(b, c, s, 1.08f));
            Add("dwarf_table", (b, c, s) => HoldMeshes.DwarfTable(b, c, s));
            Add("dwarf_chair", (b, c, s) => HoldMeshes.DwarfChair(b, c, s));
            Add("dwarf_stool", (b, c, s) => HoldMeshes.DwarfStool(b, c, s));
            Add("dwarf_bench", (b, c, s) => HoldMeshes.DwarfBench(b, c, s));
            Add("dwarf_chest", (b, c, s) => HoldMeshes.DwarfChest(b, c, s));
            Add("dwarf_shelf", (b, c, s) => HoldMeshes.DwarfShelf(b, c, s, "books"));
            Add("dwarf_larder", (b, c, s) => HoldMeshes.DwarfShelf(b, c, s, "crocks"));
            Add("dwarf_ingots", (b, c, s) => HoldMeshes.DwarfShelf(b, c, s, "ingots"));
            Add("dwarf_hearth", (b, c, s) => HoldMeshes.DwarfHearth(b, c, s));
            Add("dwarf_stove", (b, c, s) => HoldMeshes.DwarfStove(b, c, s));
            Add("dwarf_hams", (b, c, s) => HoldMeshes.DwarfHams(b, c, s));
            Add("dwarf_counter", (b, c, s) => HoldMeshes.DwarfCounter(b, c, s));
            Add("dwarf_kegs", (b, c, s) => HoldMeshes.DwarfKegs(b, c, s));
            Add("ore_cart", (b, c, s) => HoldMeshes.OreCart(b, c, s));
            Add("dwarf_forge", (b, c, s) => HoldMeshes.DwarfForge(b, c, s));
            Add("dwarf_anvil", (b, c, s) => HoldMeshes.DwarfAnvil(b, c, s));
            Add("dwarf_rack", (b, c, s) => HoldMeshes.DwarfRack(b, c, s));
            Add("crystal_lamp", (b, c, s) => HoldMeshes.CrystalLamp(b, c, s));
            Add("dwarf_rug", (b, c, s) => HoldMeshes.DwarfRug(b, c, s));
            Add("dwarf_banner", (b, c, s) => HoldMeshes.ClanBanner(b, c, s));
            Add("mushroom_tub", (b, c, s) => HoldMeshes.MushroomTub(b, c, s));
            Add("gold_heap", (b, c, s) => HoldMeshes.GoldHeap(b, c, s));
            lights["dwarf_hearth"] = new PropLight(new Vector3(0, 0.75f, -0.35f), new Color(1f, 0.62f, 0.32f), 2.6f, 8f);
            lights["dwarf_stove"] = new PropLight(new Vector3(0, 0.6f, -0.55f), new Color(1f, 0.6f, 0.32f), 1.3f, 4.5f);
            lights["dwarf_forge"] = new PropLight(new Vector3(0.24f, 1.25f, -0.4f), new Color(1f, 0.55f, 0.25f), 2.6f, 7f);
            lights["crystal_lamp"] = new PropLight(new Vector3(0, 1.35f, 0), new Color(0.5f, 0.95f, 0.92f), 1.4f, 5f);
        }
    }
}
