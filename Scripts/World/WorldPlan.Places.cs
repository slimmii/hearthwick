// The authored part of the world plan: composed groups of props and where they go (the village's side yards, alleys,
// back gardens and plaza corners; the ranch, Riverbend, the lake; every field's dressing and border; fence runs and
// hedgerows along the roads; wayside shrines and milestones; the pig pens and the generated pastures; the creatures'
// yards). Positions are world metres; a group's yaw turns its front (local -Z) toward a road or a house. See WorldPlan.cs
// for the rules every item obeys.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public sealed partial class WorldPlan
    {
        public readonly record struct Item(string Id, float X, float Z, float Yaw = 0f, float Scale = 1f, float Lift = 0f);

        static readonly Dictionary<string, Item[]> Groups = new()
        {
            ["supplies"] = new Item[] { new("crate_stack", 0, 0), new("barrel", 1.25f, 0.15f), new("sacks", -1.25f, 0.2f, 20), new("crate", 0.55f, 1.0f, 15) },
            ["barrels"] = new Item[] { new("barrel_group", 0, 0), new("crate", -2.0f, 0.15f, 10), new("sacks", 2.0f, 0.3f, -15) },
            ["cart_stop"] = new Item[] { new("cart", 0, 0), new("barrel", 2.1f, 0.9f), new("sacks", -0.3f, 1.4f, 30), new("crate", 2.2f, -0.5f, 12) },
            ["woodshed"] = new Item[] { new("woodpile", -0.65f, 0.2f, 90), new("woodpile", 0.65f, 0.2f, 90), new("chopping_block", 0.2f, -1.5f), new("wheelbarrow", -1.9f, -1.0f, 35) },
            ["laundry"] = new Item[] { new("laundry_line", 0, 0), new("washtub", -1.4f, -1.0f), new("basket", 1.5f, -0.9f, 0) },
            ["garden"] = new Item[]
            {
                new("veggie_patch", 0, 0), new("scarecrow", 2.7f, 0.9f, -20), new("wheelbarrow", -2.7f, 0.6f, 80),
                new("fence", -1.5f, 2.35f), new("fence", 0f, 2.35f), new("fence", 1.5f, 2.35f),
                new("fence", -2.35f, 1.3f, 90), new("fence", -2.35f, -0.2f, 90), new("fence", 2.35f, -0.2f, 90),
            },
            ["flowers"] = new Item[] { new("flower_pot", 0, 0), new("flower_pot", 0.7f, 0.25f), new("planter_box", -1.0f, 0.1f) },
            ["pots"] = new Item[] { new("flower_pot", 0, 0), new("flower_pot", 0.65f, -0.1f), new("flower_pot", 0.25f, 0.6f) },
            ["hay"] = new Item[] { new("haystack", 0, 0), new("hay_bale", 1.6f, 0.3f, 20), new("hay_bale", 1.55f, 0.35f, 28, 1f, 0.72f), new("hay_bale", -1.55f, 0.45f, -10) },
            ["coop"] = new Item[] { new("chicken_coop", 0, 0), new("sacks", -2.2f, 0.4f), new("hay_bale", 2.2f, 0.7f, 90) },
            ["bees"] = new Item[] { new("beehive", -1.2f, 0), new("beehive", 0, 0.15f), new("beehive", 1.2f, 0), new("flowerbed", 0, 1.7f) },
            ["picnic"] = new Item[] { new("picnic_table", 0, 0), new("basket", 1.7f, 0.7f) },
            ["market"] = new Item[] { new("tent", 0, 0), new("crate_stack", 2.7f, 0.7f, 10), new("barrel", -2.6f, 0.6f), new("basket", -2.4f, -1.0f) },
            ["pumpkins"] = new Item[] { new("pumpkin_pile", 0, 0), new("basket", 0.95f, 0.25f), new("wheelbarrow", -1.15f, 0.35f, 30) },
            ["smith"] = new Item[] { new("woodpile", 0, 0), new("barrel", 1.15f, 0.2f), new("crate", -1.1f, 0.2f, 10), new("sacks", 0.2f, 1.05f) },
            ["tavern"] = new Item[] { new("barrel_group", 0, 0), new("barrel", 2.15f, 0.4f), new("crate_stack", -2.2f, 0.2f, -10), new("basket", 0.4f, -1.0f) },
            ["stooks"] = new Item[] { new("wheat_stook", 0, 0), new("wheat_stook", 1.5f, 0.5f, 40), new("wheat_stook", -1.4f, 0.6f, 80), new("wheat_stook", 0.2f, 1.6f, 15) },
            ["fishing"] = new Item[] { new("stool", 0, 0), new("fishing_gear", 0.7f, 0.1f) },
            ["bench"] = new Item[] { new("bench", 0, 0), new("flower_pot", 1.6f, 0.1f), new("flower_pot", -1.6f, 0.1f) },
            ["trough"] = new Item[] { new("trough", 0, 0), new("hay_bale", 2.1f, 0.3f, 15), new("sacks", -2.0f, 0.3f) },
        };

        void Places()
        {
            Village();
            Ranch();
            Riverbend();
            Lakeside();
            GeneratedTowns();
            Fields();
            Countryside();
            Livestock();
            Roadsides();
            Mountains();
        }

        // ------------------------------------------------------------------ the village

        /// <summary>The mountains: nothing is built there, but goats live on the ledges (Cliffs.Herds, Ambient/Goat.cs).</summary>
        void Mountains()
        {
            foreach (var h in Cliffs.Herds(hf)) Yard("goats", h.At, h.Radius, h.Count);
        }

        void Village()
        {
            // the plaza's corners (outside its circle, between the roads and the houses)
            foreach (var (x, z, g) in new[] { (8.2f, -10.4f, "pots"), (-8.4f, -10.2f, "supplies"), (8.4f, 10.4f, "pots"), (-8.4f, 10.4f, "barrels") })
            {
                var at = new P2(x, z);
                Group(g, at, YawToward(at, P2Zero), PlanRules.Plaza);
            }
            Put("notice_board", new P2(10.8f, 5.6f), YawToward(new P2(10.8f, 5.6f), P2Zero), PlanRules.Plaza);
            Put("crate", new P2(-12.4f, -3.6f), 20, PlanRules.Plaza);

            // side yards between the first houses and the lanes (their fronts toward the lanes)
            Group("woodshed", new P2(-6.6f, -20.5f), -90);
            Group("flowers", new P2(-6.4f, -28.0f), -90);
            Group("cart_stop", new P2(6.6f, -19.5f), 90);
            Group("supplies", new P2(6.4f, -27.5f), 90);
            Group("tavern", new P2(-7.0f, 16.5f), -90);
            Group("picnic", new P2(-7.0f, 25.0f), -90);
            Group("smith", new P2(6.6f, 15.5f), 90);
            Group("barrels", new P2(6.6f, 24.0f), 90);
            // alleys between neighbouring lots
            Group("laundry", new P2(-39.0f, -21.0f), 90);
            Group("supplies", new P2(38.8f, -17.5f), 90);
            Group("pumpkins", new P2(38.8f, -25.5f), 90);
            Put("barrel", new P2(-41.3f, 17.5f), 0);
            Put("crate", new P2(-41.3f, 19.0f), 25);
            Put("sacks", new P2(-41.3f, 26.0f), 70);
            Group("woodshed", new P2(39.5f, 16.0f), -90);
            Group("flowers", new P2(39.5f, 25.5f), 90);
            // the outer sides of the row
            Group("hay", new P2(-73.0f, -20.0f), -90);
            Group("cart_stop", new P2(-74.0f, 21.0f), -90);
            Group("bees", new P2(75.0f, -21.0f), 90);
            Group("garden", new P2(74.5f, 21.0f), 90);
            // back gardens behind the north row
            Group("garden", new P2(-23.0f, -37.5f), 180);
            Group("coop", new P2(-55.0f, -36.5f), 180);
            Yard("chickens", new P2(-55.0f, -41.0f), 6f, 5);
            Group("laundry", new P2(-39.0f, -46.0f), 0);
            Group("stooks", new P2(23.0f, -37.5f), 180);
            Group("cart_stop", new P2(33.0f, -41.0f), 180);
            Group("hay", new P2(8.8f, -46.0f), 90);
            Group("woodshed", new P2(-8.8f, -42.0f), -90);
            // behind the south row
            Group("tavern", new P2(-25.0f, 38.5f), 0);
            Group("smith", new P2(23.0f, 36.0f), 0);
            Group("laundry", new P2(-56.0f, 37.5f), 0);
            Group("bees", new P2(56.0f, 37.0f), 0);
            Group("hay", new P2(-40.0f, 41.0f), 0);
            Group("coop", new P2(-10.0f, 47.0f), -90);
            var pond = WorldLayout.FindSite("duck_pond").Center;
            Yard("pondducks", pond, 3.4f, 4);
            Put("bench", pond + new P2(0.5f, -6.6f), 180, PlanRules.Site);
            Yard("chickens", new P2(-14.0f, 50.0f), 5.5f, 4);
            // along the lanes, a little farther out
            Group("bench", new P2(4.6f, -40.0f), 90);
            Group("flowers", new P2(-4.8f, -52.0f), -90);
            Group("cart_stop", new P2(-4.8f, 40.0f), -90);
            Group("pumpkins", new P2(5.0f, 52.0f), 90);
            Group("bench", new P2(-4.6f, 58.0f), -90);
            // picket fences behind the two rows of houses (with gates: the villagers' lines and every ~16 m)
            foreach (float z in new[] { -33.9f, 35.3f })
                foreach (var (x0, x1) in new[] { (-67f, -4f), (4f, 70f) })
                    for (float x = x0; x < x1; x += 16f)
                        Line(LineKind.Fence, new[] { new P2(x, z), new P2(Math.Min(x + 12.5f, x1), z) });

            // roadside stalls where the King's Road enters the village
            Group("market", new P2(85.0f, 8.5f), 0);
            Group("market", new P2(-79.0f, -7.5f), 180);
            Group("bench", new P2(90.0f, -5.5f), 180);
            Group("bench", new P2(-90.0f, 5.5f), 0);
        }

        static readonly P2 P2Zero = new(0, 0);

        // ------------------------------------------------------------------ the ranch, Riverbend, the lake

        void Ranch()
        {
            Group("coop", new P2(-168.5f, 21.0f), -90);
            Yard("chickens", new P2(-166.0f, 26.0f), 5f, 5);
            Group("hay", new P2(-170.0f, 37.0f), 0);
            Group("woodshed", new P2(-211.0f, 20.0f), 90);
            Group("cart_stop", new P2(-208.0f, 38.0f), 20);
            Group("trough", new P2(-180.0f, 54.0f), -30, PlanRules.Paddock);
            Put("hay_bale", new P2(-201.0f, 56.0f), 30, PlanRules.Paddock);
            Put("haystack", new P2(-208.0f, 96.0f), 0, PlanRules.Paddock);
        }

        void Riverbend()
        {
            Group("coop", new P2(-78.5f, -186.0f), 90);
            Yard("chickens", new P2(-81.0f, -181.0f), 5f, 4);
            Group("garden", new P2(-62.0f, -168.0f), 180);
            Group("woodshed", new P2(-62.0f, -203.5f), 0);
            Group("cart_stop", new P2(-44.0f, -181.0f), 90);
            Group("barrels", new P2(-44.5f, -192.0f), 90);
        }

        void Lakeside()
        {
            // things on the beach by the dock: find the shore on the line from the dock site to the lake's centre
            var site = WorldLayout.FindSite("dock").Center;
            var dir = (WorldLayout.LakeCenter - site) * (1f / (WorldLayout.LakeCenter - site).Length);
            var side = new P2(-dir.Z, dir.X);
            var shore = site;
            for (float t = -14f; t < 40f; t += 0.25f)
            {
                var p = site + dir * t;
                if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) { shore = p; break; }
            }
            float yawLake = YawToward(new P2(0, 0), dir);
            // walk a point inland until it is dry ground (the shore curves)
            P2 Beach(P2 p, float extra)
            {
                for (int i = 0; i < 60 && !(Dry(p.X, p.Z) && hf.Height(p.X, p.Z) > hf.LakeLevel + 0.3f); i++) p -= dir * 0.25f;
                return p - dir * extra;
            }
            Put("rowboat", Beach(shore + side * 4.5f, 0.9f), yawLake + 75, PlanRules.Site | PlanRules.Shore);
            Group("fishing", Beach(shore - side * 3.5f, 0.6f), yawLake, PlanRules.Site | PlanRules.Shore);
            Group("barrels", shore - dir * 6.5f + side * 4.0f, yawLake + 160, PlanRules.Site);
            Group("picnic", shore - dir * 7.5f - side * 5.5f, yawLake + 20, PlanRules.Site);
            Yard("ducks", WorldLayout.LakeCenter + new P2(-45, -40), 22f, 6);
            Yard("ducks", WorldLayout.LakeCenter + new P2(30, 25), 25f, 5);
            Yard("ducks", WorldLayout.SpringPond, 9f, 3);
            Yard("ducks", new P2(-44, 318), 20f, 4);
        }

        // ------------------------------------------------------------------ fields

        void Fields()
        {
            foreach (var f in WorldLayout.Fields)
            {
                // which side faces the nearest road: the gate goes there
                var sides = new[] { (new P2(0, -f.D * 0.5f), new P2(1, 0)), (new P2(f.W * 0.5f, 0), new P2(0, 1)), (new P2(0, f.D * 0.5f), new P2(-1, 0)), (new P2(-f.W * 0.5f, 0), new P2(0, -1)) };
                int gate = 0; float best = float.MaxValue;
                for (int i = 0; i < 4; i++)
                {
                    var mid = WorldLayout.FieldWorld(sides[i].Item1, f);
                    foreach (var road in WorldLayout.Roads)
                    {
                        float d = WorldLayout.PolyDist(mid, road.Points, out _);
                        if (d < best) { best = d; gate = i; }
                    }
                }
                // the scarecrow stands in the field; things gathered at the gate
                Put("scarecrow", WorldLayout.FieldWorld(new P2(f.W * 0.18f, -f.D * 0.12f), f), f.YawDeg + 180, PlanRules.Field);
                var gm = sides[gate].Item1;
                var outDir = gm * (1f / gm.Length);
                var along = sides[gate].Item2;
                float yawOut = YawToward(new P2(0, 0), FieldWorldDir(outDir, f)) ;
                var gateAt = WorldLayout.FieldWorld(gm + outDir * 3.4f + along * 7f, f);
                string g = f.Crop switch { "wheat" or "barley" => "stooks", "pumpkin" => "pumpkins", "cabbage" or "veg" => "cart_stop", "lavender" => "bees", _ => "hay" };
                Group(g, gateAt, yawOut + 180);
                if (f.Crop is "wheat" or "barley")
                    Group("hay", WorldLayout.FieldWorld(gm + outDir * 3.6f - along * 8f, f), yawOut + 180);
                // the border, with a 4 m gate in the middle of the road side
                if (f.Border == "none") continue;
                var kind = f.Border switch { "hedge" => LineKind.Hedge, "wall" => LineKind.Wall, _ => LineKind.Fence };
                float m = 0.9f;
                var c = new[] { new P2(-f.W * 0.5f - m, -f.D * 0.5f - m), new P2(f.W * 0.5f + m, -f.D * 0.5f - m), new P2(f.W * 0.5f + m, f.D * 0.5f + m), new P2(-f.W * 0.5f - m, f.D * 0.5f + m) };
                for (int i = 0; i < 4; i++)
                {
                    var a = c[i]; var b = c[(i + 1) % 4];
                    if (i == gate)
                    {
                        var mid = (a + b) * 0.5f;
                        var dir = (b - a) * (1f / (b - a).Length);
                        Line(kind, new[] { WorldLayout.FieldWorld(a, f), WorldLayout.FieldWorld(mid - dir * 2.2f, f) }, PlanRules.Field);
                        Line(kind, new[] { WorldLayout.FieldWorld(mid + dir * 2.2f, f), WorldLayout.FieldWorld(b, f) }, PlanRules.Field);
                    }
                    else Line(kind, new[] { WorldLayout.FieldWorld(a, f), WorldLayout.FieldWorld(b, f) }, PlanRules.Field);
                }
            }
        }

        static P2 FieldWorldDir(P2 localDir, FieldSite f) => WorldLayout.FieldWorld(localDir, f) - f.Center;

        // ------------------------------------------------------------------ countryside set pieces

        void Countryside()
        {
            // the windmill's yard (the mill itself is drawn by WorldDecor)
            var wm = WorldLayout.FindSite("windmill").Center;
            Group("supplies", wm + new P2(5.5f, 4.5f), 200, PlanRules.Site);
            Put("cart", wm + new P2(-6.0f, 4.0f), 120, PlanRules.Site);
            Put("sacks", wm + new P2(-4.2f, 6.2f), 30, PlanRules.Site);
            Put("sacks", wm + new P2(2.5f, 6.5f), -20, PlanRules.Site);

            // the barn by the east fields (drawn by WorldDecor) with its yard
            var barn = WorldLayout.FindSite("barn").Center;
            Group("hay", barn + new P2(-7.0f, 5.5f), 160, PlanRules.Site);
            Put("cart", barn + new P2(6.5f, 6.0f), 200, PlanRules.Site);
            Group("trough", barn + new P2(7.0f, -5.5f), 90, PlanRules.Site);
            Yard("chickens", barn + new P2(-1.0f, 8.0f), 4.5f, 4);

            // the camp in the woods
            var camp = WorldLayout.FindSite("camp").Center;
            Put("campfire", camp, 0, PlanRules.Site);
            for (int i = 0; i < 3; i++)
            {
                float a = i * MathF.Tau / 3 + 0.5f;
                var p = camp + new P2(MathF.Cos(a) * 2.6f, MathF.Sin(a) * 2.6f);
                Put("log_bench", p, YawToward(p, camp), PlanRules.Site);
            }
            Put("camp_tent", camp + new P2(-4.5f, -3.5f), YawToward(camp + new P2(-4.5f, -3.5f), camp), PlanRules.Site);
            Put("woodpile", camp + new P2(4.6f, -3.0f), 40, PlanRules.Site);
            Put("chopping_block", camp + new P2(5.5f, 0.2f), 0, PlanRules.Site);
            Put("crate", camp + new P2(-1.5f, -5.2f), 15, PlanRules.Site);
            Put("lantern_stand", camp + new P2(-2.5f, -1.0f), 0, PlanRules.Site);

            // the picnic spot by the river
            var pic = WorldLayout.FindSite("picnic").Center;
            Group("picnic", pic, 95, PlanRules.Site);

            // the shepherd's hut and the sheep's pasture; the cows' pasture with its fence
            var hut = WorldLayout.FindSite("shepherd_hut").Center;
            Put("trough", hut + new P2(-4.0f, 3.5f), 40, PlanRules.Site);
            Put("hay_bale", hut + new P2(3.5f, 3.0f), 10, PlanRules.Site);
            Put("woodpile", hut + new P2(3.6f, -1.5f), 90, PlanRules.Site);
            var past = WorldLayout.FindSite("pasture");
            Yard("sheep", past.Center, past.Radius - 4f, 11);
            for (int arc = 0; arc < 3; arc++)
            {
                var pts = new List<P2>();
                float a0 = arc * MathF.Tau / 3 + 0.4f;
                for (int k = 0; k <= 10; k++)
                {
                    float a = a0 + k * 0.09f;
                    pts.Add(past.Center + new P2(MathF.Cos(a), MathF.Sin(a)) * (past.Radius + 0.5f));
                }
                Line(LineKind.Wall, pts, PlanRules.Site);
            }
            var cows = WorldLayout.FindSite("cow_pasture");
            Yard("cows", cows.Center, cows.Radius - 3f, 5);
            {
                var pts = new List<P2>();
                for (int k = 0; k <= 48; k++)
                {
                    float a = -MathF.PI * 0.5f + 0.32f + k * (MathF.Tau - 0.64f) / 48f;   // a gate at the north (-z)
                    pts.Add(cows.Center + new P2(MathF.Cos(a), MathF.Sin(a)) * (cows.Radius - 0.5f));
                }
                Line(LineKind.Fence, pts, PlanRules.Site);
                Group("trough", cows.Center + new P2(6.5f, 4.0f), 60, PlanRules.Site);
            }

            // somewhere to fish on the river, near the bridge
            {
                var willow = WorldLayout.Rivers[0].Points;
                float len = WorldLayout.PolyLength(willow);
                for (float s = 0; s < len; s += 3f)
                {
                    var p = WorldLayout.PolyAt(willow, s);
                    if ((p - new P2(-100, -14)).Length > 3f) continue;
                    var q = WorldLayout.PolyAt(willow, s + 1f);
                    var d = q - p; var n = new P2(d.Z, -d.X) * (1f / d.Length);
                    var spot = p + n * (WorldLayout.RiverHalfWidth + 2.6f);
                    Group("fishing", spot, YawToward(spot, p), PlanRules.Shore);
                    break;
                }
            }

            // wayside shrines and signposts
            Put("shrine", new P2(-262f, 10.5f), 180, PlanRules.Roadside);
            Put("shrine", new P2(300f, 2.0f), 180, PlanRules.Roadside);
            Put("shrine", new P2(7.0f, -126f), 90, PlanRules.Roadside);
            Put("signpost", new P2(-51.5f, -166f), -60, PlanRules.Roadside);
            Put("signpost", new P2(8.5f, 128f), 90, PlanRules.Roadside);
        }

        // ------------------------------------------------------------------ livestock: the pig pens and the generated pastures

        /// <summary>Fences and fills the pig pens and the pastures that WorldLayout.Gen.cs (Livestock) set out (the authored
        /// pasture and cow pasture are dressed in Countryside).</summary>
        void Livestock()
        {
            foreach (var s in WorldLayout.Sites)
            {
                if (s.Kind == "pig_pen") PigPen(s);
                else if (s.Kind == "pasture" && s.Id != "pasture") Pasture(s, sheep: true);
                else if (s.Kind == "cow_pasture" && s.Id != "cow_pasture") Pasture(s, sheep: false);
            }
        }

        /// <summary>A pig pen: a picket fence round a 9 x 7.5 m yard with a gate toward the road, the sty in a back corner, a
        /// mud wallow, a feeding trough, feed by the gate; a sow and her piglets live in it.</summary>
        void PigPen(SceneSite s)
        {
            var c = s.Center;
            float yaw = s.Yaw * 180f / MathF.PI;
            var rnd = new Random(WorldGen.Seed * 7 + (int)(c.X * 13f) + (int)(c.Z * 7f));
            const float hx = 4.5f, hz = 3.75f;   // whole fence pieces (1.5 m) on every side
            P2 L(float x, float z) => Local(c, yaw, x, z);
            // the fence first, one run from the gate (a piece left out of the front) all the way round; then what is inside
            Line(LineKind.Fence, new[] { L(0, -hz), L(-hx, -hz), L(-hx, hz), L(hx, hz), L(hx, -hz), L(1.5f, -hz) }, PlanRules.Site);
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            Put("pig_sty", L(side * (hx - 1.6f), hz - 1.35f), yaw, PlanRules.Site, force: true);
            var mud = L(-side * 1.7f, 1.0f);
            Put("mud_wallow", mud, rnd.Next(360), PlanRules.Site, force: true);
            Put("feed_trough", L(side * 2.4f, -hz + 0.9f), yaw + 90f, PlanRules.Site, force: true);
            Put("sacks", L(-1.4f, -hz - 1.6f), yaw + 15f, PlanRules.Site);
            if (rnd.NextDouble() < 0.6) Put("hay_bale", L(3.0f, -hz - 1.75f), yaw + 80f, PlanRules.Site);
            Yard("pigs", c, 2.9f, 3 + rnd.Next(3)).Spot = mud;
        }

        /// <summary>A generated pasture: a ring of stone wall (sheep, mostly) or fence with a gate toward the road, a water
        /// trough and hay inside, and the flock or the herd (sized to the pasture).</summary>
        void Pasture(SceneSite s, bool sheep)
        {
            var c = s.Center;
            float R = s.Radius;
            var rnd = new Random(WorldGen.Seed * 11 + (int)(c.X * 13f) + (int)(c.Z * 7f));
            var kind = sheep && rnd.NextDouble() < 0.6 ? LineKind.Wall : LineKind.Fence;
            // the gate is where the site faces (its yaw: toward the road); a piece about every 1.5 m of the ring
            float gateAng = MathF.Atan2(-MathF.Cos(s.Yaw), -MathF.Sin(s.Yaw));
            float ring = R - 0.6f, gap = 2.4f / ring;
            int n = Math.Max(8, (int)MathF.Round((MathF.Tau - 2f * gap) * ring / 1.5f));
            var pts = new List<P2>();
            for (int k = 0; k <= n; k++)
            {
                float a = gateAng + gap + k * (MathF.Tau - 2f * gap) / n;
                pts.Add(c + new P2(MathF.Cos(a), MathF.Sin(a)) * ring);
            }
            Line(kind, pts, PlanRules.Site);
            // a trough on one side of the gate, hay on the other
            float off = (rnd.NextDouble() < 0.5 ? 1f : -1f) * (0.45f + (float)rnd.NextDouble() * 0.5f);
            var tp = c + new P2(MathF.Cos(gateAng + off), MathF.Sin(gateAng + off)) * (R - 3.2f);
            Put("trough", tp, YawToward(tp, c), PlanRules.Site, force: true);
            var hp = c + new P2(MathF.Cos(gateAng - off), MathF.Sin(gateAng - off)) * (R - 3.6f);
            if (sheep) { Put("hay_bale", hp, YawToward(hp, c) + 10f, PlanRules.Site, force: true); Put("hay_bale", hp + (c - hp).Normalized * 1.3f, YawToward(hp, c) - 25f, PlanRules.Site, force: true); }
            else Put("haystack", hp, rnd.Next(360), PlanRules.Site, force: true);
            if (sheep) Yard("sheep", c, R - 4f, Math.Clamp((int)(R * 0.45f), 6, 10));
            else Yard("cows", c, R - 3.5f, Math.Clamp((int)(R * 0.3f), 3, 6));
        }

        // ------------------------------------------------------------------ fences and hedgerows along the roads, milestones

        void Roadsides()
        {
            var king = WorldLayout.Roads[0];
            RoadLines(king, 82f, 7);
            RoadLines(WorldLayout.Roads[1], 92f, 11);     // Mill Lane, past the north lots
            RoadLines(WorldLayout.Roads[2], 92f, 13);     // Meadow Lane
            RoadLines(WorldLayout.Roads[3], 0f, 17);      // Lakeside Path
            // milestones along the King's Road
            Milestones(king, 40f, 95f, 100f);
            // the country roads between the towns: hedgerows and fences, milestones
            int salt = 30;
            foreach (var road in WorldLayout.Roads)
            {
                if (road.Street || WorldLayout.Roads.IndexOf(road) < 5 || road.Name.EndsWith("Station Road")) continue;
                RoadLines(road, 0f, salt++);
                Milestones(road, 60f, 140f, 0f);
            }
        }

        void Milestones(Road road, float first, float every, float clearOfHome)
        {
            float len = WorldLayout.PolyLength(road.Points);
            for (float s = first; s < len - 20f; s += every)
            {
                var p = WorldLayout.PolyAt(road.Points, s);
                if (p.Length < clearOfHome || WorldLayout.TownAt(p, 20f) != null) continue;
                var d = WorldLayout.PolyDir(road.Points, s);
                var n = new P2(d.Z, -d.X);
                var at = p + n * (road.Width * 0.5f + 1.5f);
                Put("milestone", at, YawToward(at, p), PlanRules.Roadside);
            }
        }

        /// <summary>Stretches of fence, hedge or wall on both sides of a road, beyond `from` metres of the plaza, with gaps.</summary>
        void RoadLines(Road road, float from, int seed)
        {
            var rnd = new Random(WorldGen.Seed * 3 + seed);
            float len = WorldLayout.PolyLength(road.Points);
            float off = road.Width * 0.5f + 2.3f;
            foreach (int side in new[] { -1, 1 })
            {
                float s = rnd.Next(4, 20);
                while (s < len - 4f)
                {
                    float run = 18f + (float)rnd.NextDouble() * 34f;
                    double roll = rnd.NextDouble();
                    var kind = roll < 0.42 ? LineKind.Fence : roll < 0.74 ? LineKind.Hedge : roll < 0.9 ? LineKind.Wall : (LineKind?)null;
                    if (kind is LineKind k)
                    {
                        var pts = new List<P2>();
                        for (float t = s; t <= Math.Min(len, s + run); t += 3f)
                        {
                            var p = WorldLayout.PolyAt(road.Points, t);
                            var q = WorldLayout.PolyAt(road.Points, Math.Min(len, t + 1f));
                            if (t + 1f > len) q = p + (p - WorldLayout.PolyAt(road.Points, t - 1f));
                            var d = q - p; float dl = d.Length; if (dl < 1e-3f) continue;
                            var n = new P2(-d.Z / dl, d.X / dl) * side;
                            var at = p + n * off;
                            if (at.Length < from || WorldLayout.TownAt(at, 12f) is Town tn && !(tn.Authored && from > 0)) { if (pts.Count > 1) Line(k, pts); pts.Clear(); continue; }
                            pts.Add(at);
                        }
                        if (pts.Count > 1) Line(k, pts);
                    }
                    s += run + 5f + (float)rnd.NextDouble() * 14f;
                }
            }
        }
    
        // ------------------------------------------------------------------ the generated towns

        static readonly string[] SideGroups = { "woodshed", "supplies", "barrels", "flowers", "laundry", "cart_stop", "pots", "pumpkins" };
        static readonly string[] BackGroups = { "garden", "coop", "laundry", "hay", "bees", "woodshed", "stooks", "garden" };
        static readonly string[] PlazaGroups = { "pots", "supplies", "barrels", "flowers" };

        void GeneratedTowns()
        {
            foreach (var t in WorldLayout.Towns)
            {
                if (t.Authored) continue;
                var rnd = new Random(t.Seed + 77);
                // the plaza's corners (between the streets), a notice board
                for (int k = 0; k < 4; k++)
                {
                    float a = MathF.PI * 0.25f + k * MathF.PI * 0.5f;
                    var at = t.Center + new P2(MathF.Cos(a), MathF.Sin(a)) * (t.PlazaRadius + 1.8f);
                    Group(PlazaGroups[(k + rnd.Next(4)) % 4], at, YawToward(at, t.Center), PlanRules.Plaza);
                }
                {
                    float a = MathF.PI * 0.25f + rnd.Next(4) * MathF.PI * 0.5f + 0.35f;
                    var at = t.Center + new P2(MathF.Cos(a), MathF.Sin(a)) * (t.PlazaRadius + 0.6f);
                    Put("notice_board", at, YawToward(at, t.Center), PlanRules.Plaza);
                }
                foreach (var lot in t.Lots)
                {
                    var front = WorldLayout.FrontDir(lot.Turns);
                    var (ex, ez) = WorldLayout.LotExtent(lot);
                    float depth = (lot.Turns & 1) == 0 ? ez : ex, width = (lot.Turns & 1) == 0 ? ex : ez;
                    var along = front.Right;
                    float faceStreet = YawToward(lot.Center, lot.Center + front);
                    // a side yard next to the lot (facing the street), every other lot
                    if (rnd.NextDouble() < 0.6)
                    {
                        int sideSign = rnd.NextDouble() < 0.5 ? 1 : -1;
                        var at = lot.Center + along * (sideSign * (width * 0.5f + 2.4f)) + front * (depth * 0.15f);
                        Group(SideGroups[rnd.Next(SideGroups.Length)], at, faceStreet + 90f * sideSign);
                    }
                    // the back garden
                    var back = lot.Center - front * (depth * 0.5f + 3.6f) + along * (((float)rnd.NextDouble() - 0.5f) * width * 0.4f);
                    string g = BackGroups[rnd.Next(BackGroups.Length)];
                    if (Group(g, back, faceStreet + 180f) > 0 && g == "coop") Yard("chickens", back - front * 3.5f, 5f, 3 + rnd.Next(3));
                    // a picket fence along the back
                    if (rnd.NextDouble() < 0.7)
                    {
                        var b0 = lot.Center - front * (depth * 0.5f + 1.6f) - along * (width * 0.5f);
                        var b1 = lot.Center - front * (depth * 0.5f + 1.6f) + along * (width * 0.5f);
                        Line(LineKind.Fence, new[] { b0, b1 });
                    }
                }
                // a bench and a cart where the streets leave town
                foreach (var gate in t.Gates)
                {
                    var dir = (gate - t.Center).Normalized;
                    var side = dir.Right * (rnd.NextDouble() < 0.5 ? 1f : -1f);
                    var at = gate - dir * 6f + side * 4.6f;
                    Group(rnd.NextDouble() < 0.5 ? "bench" : "cart_stop", at, YawToward(at, at - side));
                }
                if (t.Port) PortDressing(t, rnd);
            }
        }

        void PortDressing(Town t, Random rnd)
        {
            var harbour = WorldLayout.Sites.Find(s => s.Kind == "harbour" && s.Id.EndsWith(t.Id));
            if (harbour == null) return;
            var c = harbour.Center;
            // things on the quay either side of the pier (inland of the water)
            foreach (int sx in new[] { -1, 1 })
            {
                var at = c + new P2(sx * 7.5f, -4.5f);
                Group(rnd.NextDouble() < 0.5 ? "barrels" : "supplies", at, 0, PlanRules.Site | PlanRules.Shore);
                Group("fishing", c + new P2(sx * 11.5f, -1.5f), 180, PlanRules.Site | PlanRules.Shore);
            }
            Put("rowboat", c + new P2(-14f, -0.5f), 100, PlanRules.Site | PlanRules.Shore);
            Put("rowboat", c + new P2(15f, 0.5f), 70, PlanRules.Site | PlanRules.Shore);
            Put("lantern_stand", c + new P2(-3.2f, -6.5f), 0, PlanRules.Site);
            Put("lantern_stand", c + new P2(3.2f, -6.5f), 0, PlanRules.Site);
        }
    }
}
