// Ready-made buildings for the village on a new game and for the build menu's "Templates": each is a few model
// operations (rooms, stairs, roof, garden), so they adapt to the lot's size and stay fully editable afterwards.
// Add one: Templates.Add(new Template("id", "Name", (m, seed) => { ... })).
using System;
using System.Linq;
using Hearthwick.Core;

namespace Hearthwick.Building.Model
{
    public sealed class Template : IHasId
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>What it is called on the seabed, where it is built of sea rooms (SeaStyle.Dress); null: not offered there.</summary>
        public string SeaName { get; init; }
        public readonly Action<LotModel, int> Build;
        /// <summary>Built only on a lot in the snow of the north (WorldLayout.Snowy): the igloo.</summary>
        public bool NeedsSnow { get; init; }
        /// <summary>A home in the rock of the dwarves' halls (RockStyle), and built nowhere else.</summary>
        public bool Rock { get; init; }
        public Template(string id, string name, Action<LotModel, int> build) { Id = id; Name = name; Build = build; }
    }

    public static class Templates
    {
        public static readonly Registry<Template> All = new();
        public static void Add(Template t) => All.Add(t);

        /// <summary>Clears the lot and builds the template.</summary>
        public static bool Apply(LotModel m, string id, int seed)
        {
            var t = All.Get(id);
            if (t == null || (id != RandomBuilding.Id && t.Rock != m.Rock)) return false;
            m.Clear();
            t.Build(m, seed);
            if (m.Sea) SeaStyle.Dress(m, seed);
            return !m.Sea || SeaStyle.Under(m);   // (on the seabed it must stay under the waves)
        }

        static Templates()
        {
            Add(new Template("cottage", Loc.N("Cozy Cottage"), (m, s) =>
            {
                int hw = Math.Min(9, m.W - 4), hd = Math.Min(6, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                int living = m.AddRoom(0, new Rect(x0, z0, hw - 3, hd), "living");
                int kitchen = m.AddRoom(0, new Rect(x0 + hw - 3, z0, 3, hd), "kitchen");
                m.AddProp("stairs", 0, x0, z0 + hd - 3, 0);
                m.AddRoom(1, new Rect(x0, z0 + 1, hw - 3, hd - 1), "bedroom");
                m.RoofShape = "gable"; m.RoofMaterial = "thatch"; m.RoofColor = 7;
                Paint(m, "timber", 0);
                Furnisher.FurnishAll(m, s);
                Garden(m, s, z0, x0, hw);
            }) { SeaName = Loc.N("Sea Cottage") });
            Add(new Template("cottage_small", Loc.N("Little House"), (m, s) =>
            {
                int hw = Math.Min(6, m.W - 4), hd = Math.Min(5, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw, hd), "living");
                m.RoofShape = "gable"; m.RoofMaterial = "shingles"; m.RoofColor = 5;
                Paint(m, "planks", 10);
                Furnisher.FurnishAll(m, s);
                Garden(m, s, z0, x0, hw);
            }) { SeaName = Loc.N("Little Sea House") });
            Add(new Template("bakery", Loc.N("Bakery"), (m, s) =>
            {
                int hw = Math.Min(9, m.W - 4), hd = Math.Min(6, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 4, hd), "bakery");
                m.AddRoom(0, new Rect(x0 + hw - 4, z0, 4, hd), "kitchen");
                m.AddProp("stairs", 0, x0 + hw - 1, z0 + hd - 3, 0);
                m.AddRoom(1, new Rect(x0 + 2, z0, hw - 2, hd), "bedroom");
                m.RoofShape = "gable"; m.RoofMaterial = "rooftiles"; m.RoofColor = 0;
                Paint(m, "timber", 2);
                Furnisher.FurnishAll(m, s);
                m.AddProp("market_stall", 0, x0 - 1 >= 0 ? x0 : 0, 0, 0);
                m.AddProp("barrel", 0, x0 + 2, 1, 0);
                m.AddProp("lamp_post", 0, x0 + hw - 1, 1, 0);
                m.AddProp("flowerbed", 0, x0 + 3, 2, 0);
                m.AddProp("flowerbed", 0, x0 + 5, 2, 0);
            }));
            Add(new Template("tavern", Loc.N("Tavern"), (m, s) =>
            {
                int hw = Math.Min(11, m.W - 3), hd = Math.Min(7, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 4, hd), "tavern");
                m.AddRoom(0, new Rect(x0 + hw - 4, z0, 4, hd - 3), "kitchen");
                m.AddRoom(0, new Rect(x0 + hw - 4, z0 + hd - 3, 4, 3), "storage");
                m.AddProp("stairs", 0, x0, z0 + hd - 3, 0);
                m.AddRoom(1, new Rect(x0, z0, (hw - 4) / 2 + 1, hd), "bedroom");
                m.AddRoom(1, new Rect(x0 + (hw - 4) / 2 + 1, z0, hw - ((hw - 4) / 2 + 1), hd), "bedroom");
                m.RoofShape = "hip"; m.RoofMaterial = "slate"; m.RoofColor = 3;
                Paint(m, "stone_timber", 0);
                Furnisher.FurnishAll(m, s);
                m.AddProp("picnic_table", 0, x0 + 1, 0, 0);
                m.AddProp("picnic_table", 0, x0 + 5, 0, 0);
                m.AddProp("banner_pole", 0, x0 + hw - 2, 1, 0, 0);
                m.AddProp("lamp_post", 0, x0 + 4, 1, 0);
                m.AddProp("barrel", 0, x0 + hw - 1, 2, 0);
                m.AddProp("barrel", 0, x0 + hw - 2, 2, 0);
            }));
            Add(new Template("smithy", Loc.N("Smithy"), (m, s) =>
            {
                int hw = Math.Min(8, m.W - 4), hd = Math.Min(6, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 3, hd), "smithy");
                m.AddRoom(0, new Rect(x0 + hw - 3, z0, 3, hd), "storage");
                m.RoofShape = "gable"; m.RoofMaterial = "slate"; m.RoofColor = 8;
                Paint(m, "stone", 9);
                Furnisher.FurnishAll(m, s);
                m.AddProp("anvil", 0, x0 + 1, 1, 0);
                m.AddProp("woodpile", 0, x0 + hw, z0 + 1, 1);
                m.AddProp("woodpile", 0, x0 + hw, z0 + 2, 1);
                m.AddProp("cart", 0, x0 + 3, 0, 0);
                m.AddProp("barrel", 0, x0 + hw - 1, 1, 0);
            }));
            Add(new Template("stable", Loc.N("Stable"), (m, s) =>
            {
                int hw = Math.Min(10, m.W - 4), hd = Math.Min(5, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 3, hd), "stable");
                m.AddRoom(0, new Rect(x0 + hw - 3, z0, 3, hd), "storage");
                m.RoofShape = "gable"; m.RoofMaterial = "shingles"; m.RoofColor = 5;
                Paint(m, "planks", 11);
                Furnisher.FurnishAll(m, s);
                // big doors: every other front edge of the stable is a door
                int stable = m.RoomAt(0, x0, z0);
                for (int x = x0; x < x0 + hw - 3; x += 2) m.SetOpening(new Edge(0, x, z0, false), "door");
                m.AddProp("hay_bale", 0, x0, 1, 0);
                m.AddProp("haystack", 0, x0 + hw - 1, 1, 0);
                m.AddProp("trough", 0, x0 + 2, 1, 0);
                m.AddProp("lamp_post", 0, x0 + 5, 1, 0);
                m.AddProp("signpost", 0, 1, 1, 0);
            }));
            Add(new Template("tower", Loc.N("Watch Tower"), (m, s) =>
            {
                int x0 = m.W / 2 - 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, 4, 4), "storage");
                m.AddProp("stairs", 0, x0, z0 + 1, 0);
                m.AddRoom(1, new Rect(x0, z0, 4, 4), "study");
                m.AddProp("stairs", 1, x0 + 3, z0 + 1, 0);
                m.AddRoom(2, new Rect(x0, z0, 4, 4), "bedroom");
                m.RoofShape = "hip"; m.RoofMaterial = "slate"; m.RoofColor = 2;
                Paint(m, "stone", 9);
                Furnisher.FurnishAll(m, s);
                m.AddProp("banner_pole", 0, x0 - 1, z0, 0, 6);
            }) { SeaName = Loc.N("Sea Tower") });
            Add(new Template("farmhouse", Loc.N("Farmhouse"), (m, s) =>
            {
                int hw = Math.Min(7, m.W - 6), hd = Math.Min(5, m.D - 6);
                int x0 = 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw, hd), "living");
                m.AddRoom(0, new Rect(x0, z0 + hd, 3, 2), "kitchen");
                m.RoofShape = "gable"; m.RoofMaterial = "thatch"; m.RoofColor = 7;
                Paint(m, "plaster", 2);
                Furnisher.FurnishAll(m, s);
                int gx = x0 + hw + 1;
                if (gx + 2 <= m.W) { m.AddProp("veggie_patch", 0, gx, 3, 0); m.AddProp("veggie_patch", 0, gx, 6, 0); }
                m.AddProp("scarecrow", 0, Math.Min(m.W - 1, gx + 2), 5, 0);
                m.AddProp("beehive", 0, m.W - 1, m.D - 1, 0);
                m.AddProp("haystack", 0, m.W - 2, 1, 0);
                m.AddProp("tree_fruit", 0, 0, m.D - 2, 0);
            }));
            Add(new Template("school", Loc.N("Schoolhouse"), (m, s) =>
            {
                // a classroom with rows of desks before the chalkboard, a cloakroom with the stairs up to the teacher's room
                int hw = Math.Min(10, m.W - 4), hd = Math.Min(7, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 3, hd), "classroom");
                m.AddRoom(0, new Rect(x0 + hw - 3, z0, 3, hd), "storage");
                // the back wall stays whole for the chalkboard, facing the pupils from the front door
                for (int x = x0; x < x0 + hw - 3; x++) m.RemoveOpening(new Edge(0, x, z0 + hd, false));
                m.AddProp("stairs", 0, x0 + hw - 1, z0 + hd - 3, 0);
                m.AddRoom(1, new Rect(x0 + hw - 5, z0, 5, hd), "bedroom");
                m.RoofShape = "hip"; m.RoofMaterial = "rooftiles"; m.RoofColor = 1;
                Paint(m, "timber", 1);
                Furnisher.FurnishAll(m, s);
                Garden(m, s, z0, x0, hw);
                // the schoolyard: somewhere to sit at playtime, a board for the notices
                m.AddProp("bench", 0, x0, 1, 0, 4);
                m.AddProp("notice_board", 0, x0 + hw - 2, 1, 0);
            }));
            Add(new Template("practice", Loc.N("Doctor's Practice"), (m, s) =>
            {
                // the consulting room, a kitchen with the stairs, the doctor's bedroom upstairs; herbs in the garden
                int hw = Math.Min(9, m.W - 4), hd = Math.Min(6, m.D - 5);
                int x0 = (m.W - hw) / 2, z0 = 3;
                m.AddRoom(0, new Rect(x0, z0, hw - 4, hd), "infirmary");
                m.AddRoom(0, new Rect(x0 + hw - 4, z0, 4, hd), "kitchen");
                m.AddProp("stairs", 0, x0 + hw - 1, z0 + hd - 3, 0);
                m.AddRoom(1, new Rect(x0 + 2, z0, hw - 2, hd), "bedroom");
                m.RoofShape = "gable"; m.RoofMaterial = "shingles"; m.RoofColor = 4;
                Paint(m, "plaster", 4);
                Furnisher.FurnishAll(m, s);
                Garden(m, s, z0, x0, hw);
                // the herb garden beside the house
                int gx = x0 + hw + 1;
                if (gx + 2 <= m.W) m.AddProp("veggie_patch", 0, gx, z0, 0);
                if (gx + 1 <= m.W) { m.AddProp("planter_box", 0, gx, z0 + 3, 0); m.AddProp("beehive", 0, gx, z0 + 4, 0); }
                if (x0 >= 2) { m.AddProp("planter_box", 0, x0 - 2, z0, 0); m.AddProp("flower_pot", 0, x0 - 2, z0 + 1, 0); }
            }));
            // the igloo, for lots in the snow only (Model/LotModel.Igloo.cs)
            Add(new Template(Igloo.Id, Loc.N("Igloo"), Igloo.Build) { NeedsSnow = true });
            foreach (var t in RockStyle.Templates()) Add(t);
            // not ready-made at all: a new building for every seed (the build menu has it apart, on top)
            Add(new Template(RandomBuilding.Id, Loc.N("Random Building"), RandomBuilding.Build));
        }

        static void Paint(LotModel m, string wall, int color)
        {
            foreach (var r in m.Rooms.Values)
            {
                if (r.Type == "smithy" || r.Type == "stable") continue;
                r.WallStyle = m.LevelOf(r.Id) > 0 && wall.StartsWith("stone") ? "timber" : wall;
                r.WallColor = color;
            }
        }

        /// <summary>A front garden: fence along the lot front with a gap at the door, flowers, a path, a tree.</summary>
        public static void Garden(LotModel m, int seed, int houseZ, int hx, int hw)
        {
            var rnd = new Random(seed);
            // the front door's x (an outside door on the house's front wall)
            int doorX = m.Openings.Where(o => o.Value.Kind == "door" && !o.Key.Vertical && o.Key.Level == 0 && o.Key.Z == houseZ).Select(o => o.Key.X).DefaultIfEmpty(hx + hw / 2).First();
            for (int x = 0; x < m.W; x++)
            {
                if (Math.Abs(x - doorX) <= 0) { m.AddProp("garden_path", 0, x, 0, 0); continue; }
                m.SetFence(new Edge(0, x, 0, false));
            }
            for (int z = 1; z < houseZ; z++) m.AddProp("garden_path", 0, doorX, z, 0);
            for (int x = hx; x < hx + hw; x++)
                if (Math.Abs(x - doorX) > 0 && rnd.NextDouble() < 0.75) m.AddProp("flowerbed", 0, x, houseZ - 1, 0);
            m.AddProp(rnd.NextDouble() < 0.5 ? "tree_fruit" : "tree_small", 0, 0, m.D - 2, 0);
            m.AddProp("bush", 0, m.W - 1, m.D - 1, 0);
            m.AddProp("lamp_post", 0, Math.Max(0, doorX - 1), 1, 0);
            if (m.W - hx - hw > 2) m.AddProp("woodpile", 0, hx + hw + 1, houseZ + 1, 1);
        }
    }
}
