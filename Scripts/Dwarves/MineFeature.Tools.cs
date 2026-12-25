// The mine for the MCP (tests, and the agents: Agents/AgentMode.cs) and for the minimap: a plan of the level one stands on.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Dwarves.Model;
using Hearthwick.Mcp;
using MP = Hearthwick.Dwarves.Model.MinePlan;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Dwarves
{
    public sealed partial class MineFeature
    {
        // ---------------------------------------------------------------- the minimap

        /// <summary>Half of what the sheet shows (metres), its middle in the city's frame, its pixels a side.</summary>
        const float SheetHalf = 46f, SheetX = -30f, SheetZ = 24f;
        const int SheetPx = 368;
        ImageTexture sheet;
        Task<byte[]> drawing;
        (int, int) drawn = (-1, -1), drawingOf;

        /// <summary>The level somebody stands on, drawn (HallsFeature.SheetFor); null: not down there.</summary>
        public (Texture2D Sheet, Vector2 Corner, float Side)? SheetFor(Vector3 here)
        {
            if (!PlayerIn || unseen) return null;
            int level = Math.Clamp((int)MathF.Floor((Local(here).Y - MP.Y0) / MP.B + 0.35f), 0, MP.NY - 1);
            if (drawing is { IsCompleted: true })
            {
                if (drawing.IsCompletedSuccessfully)
                {
                    var img = Image.CreateFromData(SheetPx, SheetPx, false, Image.Format.Rgb8, drawing.Result);
                    if (sheet == null) sheet = ImageTexture.CreateFromImage(img); else sheet.Update(img);
                }
                drawn = drawingOf; drawing = null;
            }
            if (drawing == null && drawn != (plan.Revision, level))
            {
                drawingOf = (plan.Revision, level);
                var now = new MP(plan);
                drawing = Task.Run(() => Draw(now, level));
            }
            if (sheet == null) return null;
            var mid = At(SheetX, 0f, SheetZ);
            return (sheet, new Vector2(mid.X - SheetHalf, mid.Z - SheetHalf), 2f * SheetHalf);
        }

        byte[] Draw(MP p, int level)
        {
            Color rock = new("#5d5058"), edge = new("#3d3238"), floor = new("#eadfca"), low = new("#b9a994"), lift = new("#f2c76a");
            var bytes = new byte[SheetPx * SheetPx * 3];
            const float m = 2f * SheetHalf / SheetPx;
            var mid = At(SheetX, 0f, SheetZ);
            // 0 rock, 1 floor, 2 lower down, 3 the lift
            int Kind(float x, float z)
            {
                if (MathF.Abs(x - MP.LiftX) < MP.ShaftHalf && MathF.Abs(z - MP.LiftZ) < MP.ShaftHalf) return 3;
                if (z < MP.Z0) return x > MP.StationX0 && x < MP.StationX1 && z > MP.StationZ0 ? level >= MP.Level - 1 ? 1 : 0 : 0;
                var (i, _, k) = MP.CellAt(x, 0f, z);
                if (!MP.Inside(i, level, k) || !p.Air(i, level, k)) return 0;
                return level == 0 || p.Solid(i, level - 1, k) ? 1 : 2;
            }
            for (int py = 0; py < SheetPx; py++)
                for (int px = 0; px < SheetPx; px++)
                {
                    Vector3 Q(float dx, float dy) => Local(new Vector3(mid.X - SheetHalf + (px + 0.5f + dx) * m, 0f, mid.Z - SheetHalf + (py + 0.5f + dy) * m));
                    var q = Q(0f, 0f);
                    int kind = Kind(q.X, q.Z);
                    var c = kind switch { 1 => floor, 2 => low, 3 => lift, _ => rock };
                    if (kind != 0) { Vector3 a = Q(1.6f, 0f), b = Q(0f, 1.6f), d = Q(-1.6f, 0f), e = Q(0f, -1.6f); if (Kind(a.X, a.Z) == 0 || Kind(b.X, b.Z) == 0 || Kind(d.X, d.Z) == 0 || Kind(e.X, e.Z) == 0) c = edge; }
                    int o = (py * SheetPx + px) * 3;
                    bytes[o] = (byte)c.R8; bytes[o + 1] = (byte)c.G8; bytes[o + 2] = (byte)c.B8;
                }
            return bytes;
        }

        // ---- the map's (UI/MapFeature.Halls.cs): the level one stands on, and faintly behind it all that is hollow over and under it

        /// <summary>What the page shows: along the hall, across it.</summary>
        static readonly Rect2 Page = new(-16f, -64f, 82f, 68f);
        const float PagePx = 11f;
        ImageTexture page;
        Task<Image> paging;
        (int, int) paged = (-1, -1), pagingOf;

        /// <summary>How far under the city's floor the player is.</summary>
        public float Depth => Math.Max(0f, -Local(world.Player.Here).Y);

        public (Texture2D Sheet, Rect2 Shows)? MapPlan()
        {
            if (plan == null) return null;
            int level = PlayerIn ? Math.Clamp((int)MathF.Floor((Local(world.Player.Here).Y - MP.Y0) / MP.B + 0.35f), 0, MP.NY - 1) : MP.Level;
            bool photo = halls.Pictured && Built;
            var key = (plan.Revision, photo ? level + 100 : level);
            if (paging is { IsCompleted: true })
            {
                if (paging.IsCompletedSuccessfully) page = ImageTexture.CreateFromImage(paging.Result); else GD.PushError("the mine's map: " + paging.Exception);
                paged = pagingOf; paging = null;
            }
            if (paging == null && (page == null || paged != key))
            {
                pagingOf = key;
                var now = new MP(plan);
                int w = (int)(Page.Size.X * PagePx), h = (int)(Page.Size.Y * PagePx);
                paging = photo ? Picture(now, level) : Task.Run(() => HallsFeature.PageImage(DrawPage(now, level, w, h), w, h));
            }
            return page == null ? null : (page, Page);
        }

        const float PicturePx = 20f;

        /// <summary>The page as a picture (MapPicture): the rock cut open just under the ceilings of the level.</summary>
        async Task<Image> Picture(MP p, int level)
        {
            const float cut = 2f * MP.B - 0.35f;
            float floor = MP.Y0 + level * MP.B;
            var photo = await halls.Photograph(Page, PicturePx, floor + cut, cut + level * MP.B + 0.5f);
            return await Task.Run(() =>
            {
                var pic = new MapPicture(Page) { Cut = cut };
                Parallel.For(0, pic.H, j =>
                {
                    for (int i = 0; i < pic.W; i++)
                    {
                        var at = pic.At(i, j);
                        int c = j * pic.W + i;
                        pic.Floor[c] = float.NaN;
                        float z = at.X, x = at.Y;
                        if (MathF.Abs(x - MP.LiftX) < MP.ShaftHalf && MathF.Abs(z - MP.LiftZ) < MP.ShaftHalf || z < MP.Z0 && x > MP.StationX0 && x < MP.StationX1 && z > MP.StationZ0)
                        {
                            if (level >= MP.Level - 1) pic.Floor[c] = 0f; else pic.Tint[c] = 1.6f;
                            continue;
                        }
                        var (a, _, k) = MP.CellAt(x, 0f, z);
                        if (z < MP.Z0 || !MP.Inside(a, level, k)) continue;
                        if (p.Air(a, level, k))
                        {
                            int under = level;
                            while (under > 0 && p.Air(a, under - 1, k)) under--;
                            pic.Floor[c] = (under - level) * MP.B;
                            pic.Light[c] = 1f - 0.5f * Mathf.SmoothStep(0.5f, 5f, (level - under) * MP.B);
                            continue;
                        }
                        // (hollow on another level: the rock over it lighter; dashed: as far as the pickaxe gets)
                        for (int l = 0; l < MP.NY; l++) if (p.Air(a, l, k)) { pic.Tint[c] = 1.6f; break; }
                        const float lo = MP.X0 + MP.B, hi = MP.X0 + (MP.NX - 1) * MP.B, near = MP.Z0 + MP.B, far = MP.Z0 + (MP.NZ - 1) * MP.B;
                        bool onX = (MathF.Abs(x - lo) < 0.13f || MathF.Abs(x - hi) < 0.13f) && z > near && z < far, onZ = (MathF.Abs(z - near) < 0.13f || MathF.Abs(z - far) < 0.13f) && x > lo && x < hi;
                        if (onX && Mathf.PosMod(z, 2f) < 1.2f || onZ && Mathf.PosMod(x, 2f) < 1.2f) pic.Tint[c] = 2.4f;
                    }
                });
                int w = photo.GetWidth(), h = photo.GetHeight();
                return HallsFeature.PageImage(pic.Lay(photo.GetData(), null, null, PicturePx, w, h), w, h);
            });
        }

        static byte[] DrawPage(MP p, int level, int w, int h)
        {
            Color rock = new("#5d5058"), edge = new("#3d3238"), floor = new("#eadfca"), low = new("#b9a994"), lift = new("#f2c76a"), other = new("#7d6f75");
            // (what is hollow anywhere over or under a column)
            var any = new bool[MP.NX * MP.NZ];
            for (int k = 0; k < MP.NZ; k++) for (int i = 0; i < MP.NX; i++) for (int j = 0; j < MP.NY && !any[k * MP.NX + i]; j++) any[k * MP.NX + i] = p.Air(i, j, k);
            bool station = level >= MP.Level - 1;
            // 0 rock, 1 hollow on another level, 2 lower down, 3 floor, 4 the lift
            int Kind(int px, int py)
            {
                float z = Page.Position.X + (px + 0.5f) / PagePx, x = Page.End.Y - (py + 0.5f) / PagePx;
                if (MathF.Abs(x - MP.LiftX) < MP.ShaftHalf && MathF.Abs(z - MP.LiftZ) < MP.ShaftHalf) return 4;
                if (z < MP.Z0) return x > MP.StationX0 && x < MP.StationX1 && z > MP.StationZ0 ? station ? 3 : 1 : 0;
                var (i, _, k) = MP.CellAt(x, 0f, z);
                if (!MP.Inside(i, level, k)) return 0;
                if (!p.Air(i, level, k)) return any[k * MP.NX + i] ? 1 : 0;
                return level == 0 || p.Solid(i, level - 1, k) ? 3 : 2;
            }
            var kinds = new int[w * h];
            Parallel.For(0, h, py => { for (int px = 0; px < w; px++) kinds[py * w + px] = Kind(px, py); });
            var bytes = new byte[w * h * 3];
            Parallel.For(0, h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    int kind = kinds[py * w + px];
                    var c = kind switch { 1 => other, 2 => low, 3 => floor, 4 => lift, _ => rock };
                    float z = Page.Position.X + (px + 0.5f) / PagePx, x = Page.End.Y - (py + 0.5f) / PagePx;
                    if (kind == 0)
                    {
                        c = rock.Lerp(edge, 0.8f * HallsFeature.Strata(x, z));
                        // (dashed: as far as the pickaxe gets, the outermost blocks stay)
                        const float lo = MP.X0 + MP.B, hi = MP.X0 + (MP.NX - 1) * MP.B, near = MP.Z0 + MP.B, far = MP.Z0 + (MP.NZ - 1) * MP.B;
                        bool onX = (MathF.Abs(x - lo) < 0.14f || MathF.Abs(x - hi) < 0.14f) && z > near && z < far, onZ = (MathF.Abs(z - near) < 0.14f || MathF.Abs(z - far) < 0.14f) && x > lo && x < hi;
                        if (onX && Mathf.PosMod(z, 2f) < 1.2f || onZ && Mathf.PosMod(x, 2f) < 1.2f) c = low;
                    }
                    if (kind > 1)
                        foreach (var (dx, dy) in new[] { (2, 0), (-2, 0), (0, 2), (0, -2) })
                            if (px + dx >= 0 && px + dx < w && py + dy >= 0 && py + dy < h && kinds[(py + dy) * w + px + dx] < 2) { c = edge; break; }
                    int q = (py * w + px) * 3;
                    bytes[q] = (byte)c.R8; bytes[q + 1] = (byte)c.G8; bytes[q + 2] = (byte)c.B8;
                }
            });
            return bytes;
        }

        // ---------------------------------------------------------------- MCP

        public string StateKey => "mine";
        public JsonNode McpState() => plan == null ? null : new JsonObject
        {
            ["in"] = PlayerIn, ["pickaxe"] = HasPick, ["lift"] = LiftState, ["riding"] = riding, ["target"] = target < 0 ? null : BlockJson(target), ["dug"] = Dug, ["cart"] = CartState, ["gems"] = GemsFound, ["closing_in"] = Closing ? Math.Round(closeIn, 1) : null,
        };

        JsonNode BlockJson(int at)
        {
            var (i, j, k) = MP.Cell(at);
            var o = new JsonObject { ["block"] = new JsonArray(i, j, k), ["stone"] = plan.StoneAt(at).ToString().ToLowerInvariant(), ["blows"] = MP.Blows(plan.StoneAt(at)) - hits.GetValueOrDefault(at) };
            if (plan.GemAt(at) is >= 0 and int g) o["gem"] = MP.Gems[g].Item;
            if (plan.Fixed(at)) o["stays"] = true;
            return o;
        }

        bool Open(int at) { var (i, j, k) = MP.Cell(at); return plan.Air(i + 1, j, k) || plan.Air(i - 1, j, k) || plan.Air(i, j + 1, k) || plan.Air(i, j - 1, k) || plan.Air(i, j, k + 1) || plan.Air(i, j, k - 1); }

        // ---- for who finds their way about (Agents/)

        /// <summary>Is a point of the world in the mine: below the city's floor, in the shaft, the station or the rock?</summary>
        public bool Holds(Vector3 at) { if (plan == null || halls?.Plan == null) return false; var p = Local(at); return p.Y < -1f && MP.Holds(p.X, p.Y, p.Z, 0.5f); }
        public bool LiftIsAt(int end) => !Running && liftAt == end;
        /// <summary>In the cage at an end, or beside the bell there.</summary>
        public Vector3 LiftSpot(int end, bool cage) => At(cage ? MP.LiftX : MP.LiftX - MP.ShaftHalf - 1.15f, end == 0 ? 0f : MP.StationY, cage ? MP.LiftZ : MP.LiftZ + MP.ShaftHalf + 2.5f);
        public Vector3 PlaceOf(string spot) => Spot(spot).At;
        /// <summary>The way between two points down there (the world), null: none but by digging.</summary>
        public List<Vector3> Way(Vector3 from, Vector3 to)
        {
            Vector3 a = Local(from), b = Local(to);
            return plan.Way((a.X, a.Y, a.Z), (b.X, b.Y, b.Z))?.Select(p => At(p.X, p.Y, p.Z)).ToList();
        }
        /// <summary>What is underfoot (what an agent is told).</summary>
        public string GroundHere
        {
            get
            {
                var p = Local(world.Player.GlobalPosition);
                var (i, j, k) = MP.CellAt(p.X, p.Y - 0.5f, p.Z);
                return p.Z < MP.Z0 || !MP.Inside(i, j, k) ? "the paving of the mine's station" : $"the floor of the mine ({plan.StoneAt(MP.At(i, j, k)).ToString().ToLowerInvariant()})";
            }
        }

        static readonly string[] Spots = { "yard", "smith", "overseer", "stall", "cage", "station", "gallery", "crossing", "lower", "deep" };

        (Vector3 At, float Yaw) Spot(string go)
        {
            float into = halls.Plan.Yaw + Mathf.Pi;
            Vector3 P(float x, float y, float z) => At(x, y + 0.12f, z);
            return go switch
            {
                "smith" => (P(MP.SmithX - 0.8f, 0f, MP.SmithZ + 3.4f), into + Mathf.Pi), "overseer" => (P(MP.OverseerX, 0f, MP.OverseerZ + 1.9f), into + Mathf.Pi), "stall" => (P(MP.DealerX, 0f, MP.DealerZ + 3.3f), into + Mathf.Pi),
                "cage" => (P(MP.LiftX, liftAt == 0 ? 0f : MP.StationY, MP.LiftZ), into), "station" => (P(MP.LiftX, MP.StationY, -2.4f), into), "gallery" => (P(MP.LiftX, MP.StationY, MP.Z0 + 5f), into),
                "crossing" => (P(MP.LiftX, MP.StationY, MP.Z0 + 11.5f * MP.B), into), "lower" => (P(MP.RampX, MP.FloorY(1), MP.Ramps[0].Z1 + 1.4f), into), "deep" => (P(MP.RampX, MP.FloorY(2), MP.Ramps[1].Z1 + 1.4f), into), _ => (P(MP.LiftX, 0f, 6f), into + Mathf.Pi),
            };
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.Add("mine_state", "The mine under the Halls of Emberhold: where one is in it, the lift, the pickaxe, which block the pickaxe would hit, and the gems one can see near by (their block and stone, how far, the way there). " +
                "Gruvar minds the lift and lets nobody down without a pickaxe; Tinna, at the forge beside it, gives one. At six in the morning a bell rings: half a minute later (closing_in) whoever is below is brought up, and the rock closes, with new gems in it. go: puts the player at a place (for tests). pickaxe: gives (true) or takes one away. renew: the rock closes, with new gems.", S.Object(
                    ("go", S.Str("where to put the player", Spots)), ("pickaxe", S.Bool("Give one, or take it away.")), ("renew", S.Bool("Close the rock now.")), ("within", S.Num("Gems within so many metres (default 12).", 1, 60))), async (c, a) =>
                {
                    if (plan == null) return McpToolResult.Json(new JsonObject { ["found"] = false, ["why"] = HallsPlan.Why });
                    if (a.OptBool("pickaxe") is bool give) { if (give && !HasPick) Bag.Put(BagItems.Pickaxe); else if (!give) Bag.Take(BagItems.Pickaxe); }
                    if (a.Bool("renew", false)) { plan.Renew(plan.Epoch); Changed(); }
                    if (a.Str("go", "") is { Length: > 0 } go)
                    {
                        if (Array.IndexOf(Spots, go) < 0) throw new McpToolException($"no place '{go}': {string.Join(", ", Spots)}");
                        var (at, yaw) = Spot(go);
                        c.W.Player.Teleport(at, yaw);
                        c.W.Cam.Yaw = yaw; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                        for (int i = 0; i < 3000 && !(halls.Solid && Solid && Built); i++) await c.Frames(1);
                        await c.Frames(10);
                    }
                    var s = (JsonObject)McpState();
                    var me = Local(c.W.Player.GlobalPosition);
                    s["where"] = halls.PlayerIn ? halls.Where(c.W.Player.GlobalPosition) : null;
                    s["in_the_city"] = new JsonArray(Math.Round(me.X, 2), Math.Round(me.Y, 2), Math.Round(me.Z, 2));
                    s["built"] = Built; s["day"] = plan.Epoch; s["blocks_gone"] = plan.Taken;
                    if (PlayerIn)
                    {
                        var (ci, cj, ck) = MP.CellAt(me.X, me.Y + 0.3f, me.Z);
                        s["cell"] = new JsonArray(ci, cj, ck);
                        float within = (float)a.Num("within", 12);
                        var chest = me + Vector3.Up * Chest;
                        var list = new List<(float Off, int At)>();
                        for (int at = 0; at < MP.Count; at++) if (plan.GemAt(at) >= 0 && plan.Breakable(at) && Open(at) && Off(at, chest) is var off && off < within) list.Add((off, at));
                        s["gems_in_sight"] = new JsonArray(list.OrderBy(x => x.Off).Take(20).Select(x =>
                        {
                            var o = (JsonObject)BlockJson(x.At);
                            var w = city * FaceAt(x.At, Facing(x.At, chest));
                            o["metres"] = Math.Round(x.Off, 1); o["in_reach"] = x.Off < Reach; o["position"] = McpCtx.V3(w);
                            return (JsonNode)o;
                        }).ToArray());
                    }
                    return McpToolResult.Json(s);
                }, mutates: true);

            r.Add("mine_lift", "The mine's lift, as the interact key does it: pulls the lever for whoever stands in the cage, rings the bell for whoever stands by one. go: puts the player in the cage first (for tests). wait (default true): until it has come to a stop.", S.Object(
                ("go", S.Bool("Into the cage first.")), ("wait", S.Bool("Wait until it stops."))), async (c, a) =>
            {
                if (plan == null || !halls.PlayerIn && !a.Bool("go", false)) throw new McpToolException("the mine is under the Halls of Emberhold: go there first");
                if (a.Bool("go", false)) { var (at, yaw) = Spot("cage"); c.W.Player.Teleport(at, yaw); c.W.Cam.Yaw = yaw; c.W.Cam.Snap(); for (int i = 0; i < 3000 && !(halls.Solid && Solid); i++) await c.Frames(1); await c.Frames(4); }
                if (Running) throw new McpToolException("it is on its way: " + LiftState);
                var me = Local(c.W.Player.GlobalPosition);
                if (InCage(me)) { if (Pull() is string why) throw new McpToolException(why); }
                else
                {
                    int end = me.Y > MP.StationY * 0.5f ? 0 : 1;
                    if (new Vector2(me.X - MP.LiftX, me.Z - MP.LiftZ).Length() > 7f) throw new McpToolException("walk to the lift first" + (PlayerIn ? ", or ride the cart back to it: input_tap skip" : ""));
                    if (liftAt == end) throw new McpToolException("it is here: walk into the cage, then mine_lift again");
                    Ring(end);
                }
                if (a.Bool("wait", true)) { await c.Frames(3); await c.WaitUntil(() => !Running, 20, "the lift"); }
                await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true);

            r.Add("mine_dig", "Swings the pickaxe in the mine till a block is out: block ([i, j, k], from mine_state) or gem (the nearest of a kind in reach, or 'any'), within reach of where one stands; or ahead: so many blocks, straight on the way one faces, walking after them. " +
                "A block takes two (greystone) to five (emberstone) blows of 0.6 s. go: puts the player beside the block first (for tests).", S.Object(
                    ("block", S.Arr("Which block.", S.Int("cell"))), ("gem", S.Str("A gem's id, or 'any'.")), ("ahead", S.Int("So many blocks straight on.")), ("go", S.Bool("Stand beside it first."))), async (c, a) =>
            {
                if (!PlayerIn) throw new McpToolException("not in the mine (mine_state, mine_lift)");
                if (!HasPick) throw new McpToolException("no pickaxe: Tinna, the toolsmith of the dwarves' city, gives one");
                int dug = Dug, gems = GemsFound;
                try
                {
                    if (a.Int("ahead", 0) is > 0 and int n)
                    {
                        driven = true;
                        c.W.Cam.Yaw = c.W.Player.Facing; c.W.Cam.Pitch = 0.3f;
                        ulong end = Time.GetTicksMsec() + (ulong)Math.Min(100000, 6000 + n * 6000);
                        while (Dug - dug < n && Time.GetTicksMsec() < end && PlayerIn)
                        {
                            if (target < 0 && !swinging) GameInput.Hold(GameInput.Forward, 0.12);
                            await c.Frames(1);
                        }
                    }
                    else
                    {
                        var chest = Local(c.W.Player.GlobalPosition) + Vector3.Up * Chest;
                        int at = -1;
                        if (a.Str("gem", "") is { Length: > 0 } gem)
                        {
                            float best = a.Bool("go", false) ? 999f : Reach;
                            for (int q = 0; q < MP.Count; q++) if (plan.GemAt(q) is >= 0 and int g && (gem == "any" || MP.Gems[g].Item == gem) && plan.Breakable(q) && Open(q) && Off(q, chest) is var off && off < best) { best = off; at = q; }
                            if (at < 0) throw new McpToolException("no such gem in reach: mine_state lists those in sight");
                        }
                        else
                        {
                            var cell = a.Arr("block")?.Select(v => (int)v).ToArray();
                            if (cell is not { Length: 3 } || !MP.Inside(cell[0], cell[1], cell[2])) throw new McpToolException("say which block ([i, j, k]), a gem, or ahead");
                            at = MP.At(cell[0], cell[1], cell[2]);
                        }
                        if (!plan.Breakable(at)) throw new McpToolException(plan.Fixed(at) ? "that one stays where it is" : "there is no rock there");
                        if (a.Bool("go", false)) { Beside(at); await c.Frames(12); chest = Local(c.W.Player.GlobalPosition) + Vector3.Up * Chest; }
                        if (Off(at, chest) >= Reach + 0.4f) throw new McpToolException($"out of reach ({Off(at, chest):0.0} m): walk nearer");
                        told = at;
                        ulong end = Time.GetTicksMsec() + 9000;
                        while (plan.Breakable(at) && Time.GetTicksMsec() < end && PlayerIn) await c.Frames(1);
                    }
                }
                finally { told = -1; driven = false; }
                await c.Frames(2);
                var s = (JsonObject)McpState();
                s["broken"] = Dug - dug; s["gems_got"] = GemsFound - gems; s["bag"] = new JsonObject(Bag.Bag.Entries.Where(e => BagItems.All.Get(e.Id) is { Mined: true }).Select(e => KeyValuePair.Create(e.Id, (JsonNode)e.Count)));
                return McpToolResult.Json(s);
            }, mutates: true);
        }

        /// <summary>Stands the player on a floor next to a block, looking at it.</summary>
        void Beside(int at)
        {
            var (i, j, k) = MP.Cell(at);
            foreach (int dj in new[] { 0, -1, 1 })
                foreach (var (di, dk) in new[] { (0, -1), (1, 0), (-1, 0), (0, 1) })
                {
                    int a = i + di, b = j + dj, c = k + dk;
                    if (!MP.Inside(a, b, c) || !plan.Air(a, b, c) || b > 0 && plan.Air(a, b - 1, c)) continue;
                    var p = At(MP.X0 + (a + 0.5f) * MP.B, MP.Y0 + b * MP.B + 0.1f, MP.Z0 + (c + 0.5f) * MP.B);
                    var to = city.Basis * new Vector3(-di, 0f, -dk);
                    float yaw = Mathf.Atan2(-to.X, -to.Z);
                    world.Player.Teleport(p, yaw);
                    world.Cam.Yaw = yaw; world.Cam.Snap();
                    return;
                }
            throw new McpToolException("nowhere to stand beside it");
        }
    }
}
