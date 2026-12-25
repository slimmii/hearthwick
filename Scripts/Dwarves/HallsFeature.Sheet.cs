// What the minimap (UI/Minimap.cs) and the map (UI/MapFeature.Halls.cs) show in the halls: not the mountain over one's head but a plan of the city, a sheet for each of
// its three streets, as the homes of one lie under the next. Painted off the main thread from the plan and the lots in the rock, the
// first time somebody is in, and again when rock is claimed or given back; until it is there the minimap keeps what it had.
// The map's own are larger and lie along the city (MapPlan), with what is where on them (Places).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building;
using Hearthwick.Core;
using Hearthwick.UI;
using HP = Hearthwick.Dwarves.Model.HallsPlan;

namespace Hearthwick.Dwarves
{
    public sealed partial class HallsFeature
    {
        /// <summary>Half of what a sheet shows (metres), where along the city its middle lies, its pixels a side.</summary>
        const float SheetHalf = 170f, SheetZ = 20f;
        const int SheetPx = 680;

        readonly record struct Hollow(int Side, int Terrace, float Z0, float Z1, float Deep, bool Theirs);

        readonly ImageTexture[] sheets = new ImageTexture[HP.Terraces];
        Task<byte[][]> drawing;
        int drawn = -1, drawingOf;

        /// <summary>The street somebody at this height goes by.</summary>
        int StreetAt(float y) => Math.Clamp((int)MathF.Floor((y - Plan.Floor + 1.5f) / HP.Rise), 0, HP.Terraces - 1);

        /// <summary>What is carved out of the rock, and a number that is another when any of it is.</summary>
        List<Hollow> Hollows(out int now)
        {
            var own = new HashSet<string>();
            foreach (var s in Plan.Homes) own.Add(s.Id);
            var hollows = new List<Hollow>();
            var hash = new HashCode();
            foreach (var l in Rooms)
            {
                if (!Plan.Find(l.Site, out int side, out int terrace, out int along)) continue;
                var h = new Hollow(side, terrace, HP.BayZ + along * World.WorldLayout.Tile, HP.BayZ + (along + l.Model.W) * World.WorldLayout.Tile, l.Model.D * World.WorldLayout.Tile, own.Contains(l.Site.Id));
                hollows.Add(h);
                hash.Add(h);
            }
            now = hash.ToHashCode();
            return hollows;
        }

        /// <summary>The plan for whoever stands here, with the world's corner of its square (north-west) and its side; null out of the halls.</summary>
        public (Texture2D Sheet, Vector2 Corner, float Side)? SheetFor(Vector3 here)
        {
            if (!PlayerIn) return null;
            if (world.Feature<MineFeature>()?.SheetFor(here) is { } below) return below;
            var hollows = Hollows(out int now);
            if (drawing is { IsCompleted: true })
            {
                if (drawing.IsCompletedSuccessfully)
                    for (int t = 0; t < sheets.Length; t++)
                    {
                        var img = Image.CreateFromData(SheetPx, SheetPx, false, Image.Format.Rgb8, drawing.Result[t]);
                        if (sheets[t] == null) sheets[t] = ImageTexture.CreateFromImage(img); else sheets[t].Update(img);
                    }
                drawn = drawingOf;
                drawing = null;
            }
            if (drawing == null && (sheets[0] == null || drawn != now))
            {
                drawingOf = now;
                drawing = Task.Run(() => { var all = new byte[HP.Terraces][]; Parallel.For(0, HP.Terraces, t => all[t] = Draw(t, hollows)); return all; });
            }
            var tex = sheets[StreetAt(here.Y)];
            if (tex == null) return null;
            var mid = Plan.ToWorld(0f, SheetZ);
            return (tex, new Vector2(mid.X - SheetHalf, mid.Z - SheetHalf), 2f * SheetHalf);
        }

        static readonly Color InkRock = new("#6f6169"), InkEdge = new("#4a3d42"), InkFree = new("#85767c"), InkFloor = new("#eadfca"), InkLow = new("#b9a994"), InkHome = new("#d9b98c"),
            InkPlot = new("#f2c76a"), InkLava = new("#f0813a"), InkStep = new("#cdb99b");

        byte[] Draw(int street, List<Hollow> hollows)
        {
            const float m = 2f * SheetHalf / SheetPx;
            var mid = Plan.ToWorld(0f, SheetZ);
            return Draw(street, hollows, SheetPx, SheetPx, m, (px, py) => Plan.Local(mid.X - SheetHalf + (px + 0.5f) * m, mid.Z - SheetHalf + (py + 0.5f) * m), 1);
        }

        /// <summary>The floor a street's plan shows at a place (the city's frame, over its floor); NaN: rock.</summary>
        float FloorOn(int street, float cx, float cz)
        {
            var p = Plan.ToWorld(cx, cz);
            // (the way in lies higher than any street; in the city what is over this one is left out, and the rock its homes are in is no floor)
            float y = cz < HP.StairTo ? 90f : HP.Street(street) + 2.5f, ax = MathF.Abs(cx);
            // (all of a flight up from this street, to its top)
            if (street < HP.FlightBay.Length && ax > HP.Face(street) - HP.FlightW && ax < HP.Face(street) - 0.05f && HP.BayZ + (HP.FlightBay[street] + 1) * HP.BayW - cz is > 0f and < HP.FlightTop + HP.FlightRun) y = HP.Street(street) + HP.Rise + 0.5f;
            return ax > HP.Face(street) && cz > HP.BayZ - 2f && cz < HP.BaysEnd + 4f || cz > HP.LandTo && cz < HP.BayZ && ax > HP.HalfAt(cz) ? float.NaN : Plan.FloorAt(p.X, Plan.Floor + y, p.Z, 0f) - Plan.Floor;
        }

        /// <summary>A street painted, so many metres a pixel: at tells where a pixel is in the city's frame, line is how many pixels an edge is wide.</summary>
        byte[] Draw(int street, List<Hollow> hollows, int w, int h, float m, Func<int, int, (float X, float Z)> at, int line)
        {
            var floor = new float[w * h];
            float On(int px, int py) => px < 0 || py < 0 || px >= w || py >= h ? float.NaN : floor[py * w + px];
            Parallel.For(0, h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    var (cx, cz) = at(px, py);
                    floor[py * w + px] = FloorOn(street, cx, cz);
                }
            });
            var bytes = new byte[w * h * 3];
            Parallel.For(0, h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    var (cx, cz) = at(px, py);
                    float f = On(px, py), ax = MathF.Abs(cx);
                    Color c;
                    if (float.IsNaN(f))
                    {
                        c = line > 1 ? InkRock.Lerp(InkEdge, Strata(cx, cz)) : InkRock;
                        float into = ax - HP.Face(street);
                        if (into > 0f && into < HP.Deep * World.WorldLayout.Tile && cz > HP.BayZ && cz < HP.BaysEnd)
                        {
                            c = InkFree;
                            foreach (var o in hollows)
                            {
                                if (o.Terrace != street || o.Side != Math.Sign(cx) || cz < o.Z0 || cz > o.Z1 || into > o.Deep) continue;
                                bool wall = cz < o.Z0 + 0.6f || cz > o.Z1 - 0.6f || into > o.Deep - 0.6f || into < 0.6f;
                                c = wall ? InkEdge : o.Theirs ? InkHome : InkPlot;
                                break;
                            }
                        }
                    }
                    else
                    {
                        bool city = cz > HP.StairTo;
                        c = f < HP.Street(street) - 1f && (city || cz > HP.LandTo && ax > HP.StairHalf + 0.6f) ? InkLow : InkFloor;
                        float n1 = On(px + line, py), n2 = On(px, py + line), p1 = On(px - line, py), p2 = On(px, py - line);
                        bool Off(float n) => float.IsNaN(n) || MathF.Abs(n - f) > 1.2f;
                        if (Off(n1) || Off(n2) || Off(p1) || Off(p2)) c = InkEdge;
                        else if (MathF.Abs(n1 - p1) + MathF.Abs(n2 - p2) > 0.5f * m * line && ((int)MathF.Floor(cz / 1.5f) & 1) == 0) c = InkStep;   // (a stair)
                        else if (street == 0 && city && MathF.Abs(ax - HP.RiverX) < HP.RiverHalf && f < 0.05f) c = InkLava;
                    }
                    int q = (py * w + px) * 3;
                    bytes[q] = (byte)c.R8; bytes[q + 1] = (byte)c.G8; bytes[q + 2] = (byte)c.B8;
                }
            });
            return bytes;
        }

        // ---------------------------------------------------------------- the map's

        /// <summary>The beds of the rock, drawn on the map as the valley's height lines are: how much ink there is at a point (the city's frame).</summary>
        internal static float Strata(float x, float z)
        {
            float v = World.Noise.Fbm(x / 58f, z / 58f, 911, 3) * 15f, off = MathF.Abs(v - MathF.Round(v));
            float gx = World.Noise.Fbm((x + 0.5f) / 58f, z / 58f, 911, 3) * 15f - v, gz = World.Noise.Fbm(x / 58f, (z + 0.5f) / 58f, 911, 3) * 15f - v;
            float metres = off / MathF.Max(2f * MathF.Sqrt(gx * gx + gz * gz), 0.02f);
            return 0.42f * (1f - Mathf.SmoothStep(0.08f, 0.32f, metres));
        }

        /// <summary>The map's pages in here: the three streets, and the mine under them.</summary>
        public const int MinePage = HP.Terraces;
        /// <summary>What a street's page shows (the city's frame): along the hall from the tunnel to the far wall, and as far to either side.</summary>
        public static readonly Rect2 CityPage = new(-58f, -62f, 194f, 124f);
        const float PagePx = 6f;

        readonly ImageTexture[] pages = new ImageTexture[HP.Terraces];
        readonly int[] paged = new int[HP.Terraces];
        Task<Image> paging;
        int pagingStreet, pagingOf;

        /// <summary>The page somebody is on, -1: they are not in the halls.</summary>
        public int PageOf(Vector3 at)
        {
            if (!In(at, 0.5f)) return -1;
            if (world.Feature<MineFeature>()?.Holds(at) == true) return MinePage;
            return Plan.Local(at.X, at.Z).Z < HP.StairTo ? 0 : StreetAt(at.Y);
        }
        /// <summary>Is somebody to be seen on a page? (The way in is on every street's.)</summary>
        public bool OnPage(int page, Vector3 at) => PageOf(at) is int p && (p == page || p == 0 && page != MinePage && Plan.Local(at.X, at.Z).Z < HP.StairTo);

        /// <summary>A page's plan and what it shows of the city's frame (X along the hall, Y across it), its upper left corner being where one is
        /// nearest the gate and farthest to the right. Null while it is painted for the first time.</summary>
        public (Texture2D Sheet, Rect2 Shows)? MapPlan(int page)
        {
            if (page == MinePage) return world.Feature<MineFeature>()?.MapPlan();
            // (a picture is another one when something is furnished too; the drawing knows the rock alone)
            bool photo = Pictured;
            var hollows = Hollows(out int now);
            if (photo)
            {
                var hash = new HashCode();
                hash.Add(now); hash.Add(true);
                foreach (var l in Rooms) if (Plan.Find(l.Site, out _, out int t, out _) && t == page) { hash.Add(l.Revision); hash.Add(l.Asleep); }
                now = hash.ToHashCode();
            }
            if (paging is { IsCompleted: true })
            {
                if (paging.IsCompletedSuccessfully) pages[pagingStreet] = ImageTexture.CreateFromImage(paging.Result); else GD.PushError("the halls' map: " + paging.Exception);
                paged[pagingStreet] = pagingOf;
                paging = null;
            }
            if (paging == null && (pages[page] == null || paged[page] != now))
            {
                pagingStreet = page; pagingOf = now;
                if (photo) paging = Picture(page, hollows, Rooms.Where(l => Plan.Find(l.Site, out _, out int t, out _) && t == page && !l.Asleep).SelectMany(Carving).ToList());
                else
                {
                    int w = (int)(CityPage.Size.X * PagePx), h = (int)(CityPage.Size.Y * PagePx);
                    paging = Task.Run(() => PageImage(Draw(page, hollows, w, h, 1f / PagePx, (px, py) => (CityPage.End.Y - (py + 0.5f) / PagePx, CityPage.Position.X + (px + 0.5f) / PagePx), 2), w, h));
                }
            }
            return pages[page] == null ? null : (pages[page], CityPage);
        }

        // ---- as a picture

        const float PicturePx = 10f, CutOver = 2.5f;
        /// <summary>The whole city from high up, for what is not cut: the grand stair, the two founders.</summary>
        byte[] tall;
        readonly float[][] floors = new float[HP.Terraces][];

        static bool Tall(Vector2 at) => at.X < HP.StairTo || MathF.Abs(at.X - HP.FounderZ) < 8f && MathF.Abs(MathF.Abs(at.Y) - HP.FounderX) < 7f;

        /// <summary>A home's rooms and the walls between them (the city's frame, X along the hall): Rock again where Height is NaN.</summary>
        IEnumerable<(Vector2 A, Vector2 B, float Height)> Carving(LotNode l)
        {
            const float t = World.WorldLayout.Tile, half = 0.19f;
            Vector2 P(float x, float z) { var w = l.LocalToWorld(new Vector3(x, 0f, z)); var (cx, cz) = Plan.Local(w.X, w.Z); return new Vector2(cz, cx); }
            var m = l.Model;
            for (int z = 0; z < m.D; z++) for (int x = 0; x < m.W; x++) if (m.RoomAt(0, x, z) != 0) yield return (P(x * t, z * t), P((x + 1) * t, (z + 1) * t), 0.25f);
            foreach (var e in m.Walls(0))
            {
                bool door = m.Openings.TryGetValue(e, out var o) && o.Kind == "door";
                foreach (var (a, b) in door ? new[] { (-half, 0.3f), (t - 0.3f, t + half) } : new[] { (-half, t + half) })
                    yield return e.Vertical ? (P(e.X * t - half, e.Z * t + a), P(e.X * t + half, e.Z * t + b), float.NaN) : (P(e.X * t + a, e.Z * t - half), P(e.X * t + b, e.Z * t + half), float.NaN);
            }
        }

        async Task<Image> Picture(int street, List<Hollow> hollows, List<(Vector2 A, Vector2 B, float Height)> homes)
        {
            tall ??= (await Photograph(CityPage, PicturePx, HP.Top - 7f, HP.Top - 5f)).GetData();
            var photo = await Photograph(CityPage, PicturePx, HP.Street(street) + CutOver, HP.Street(street) + CutOver + 2f);
            return await Task.Run(() =>
            {
                var pic = new MapPicture(CityPage) { Cut = CutOver };
                floors[street] ??= Floors(street, pic);
                Array.Copy(floors[street], pic.Floor, pic.Floor.Length);
                foreach (var (a, b, y) in homes) if (!float.IsNaN(y)) pic.Fill(a, b, HP.Street(street) + y);
                foreach (var (a, b, y) in homes) if (float.IsNaN(y)) pic.Fill(a, b, y);
                var walls = new MapPicture(CityPage);
                foreach (var (a, b, y) in homes) walls.Fill(a, b, float.IsNaN(y) ? 1f : 2f);
                foreach (var (a, b, y) in homes) if (float.IsNaN(y)) walls.Fill(a, b, 1f);
                Parallel.For(0, pic.H, j =>
                {
                    for (int i = 0; i < pic.W; i++)
                    {
                        var at = pic.At(i, j);
                        int c = j * pic.W + i;
                        float ax = MathF.Abs(at.Y), into = ax - HP.Face(street), under = HP.Street(street) - pic.Floor[c];
                        // (one's own street stands out from what lies under it)
                        if (!float.IsNaN(under) && (at.X > HP.StairTo || ax > HP.StairHalf + 0.6f && at.X > HP.LandTo)) pic.Light[c] = 1f - 0.62f * Mathf.SmoothStep(1f, 13f, under);
                        // (the molten metal shines as brightly from up there)
                        if (at.X > -14f && at.X < HP.End && MathF.Abs(ax - HP.RiverX) < HP.RiverHalf + 0.1f && pic.Floor[c] < 1.5f || new Vector2(at.X - 126.6f, at.Y).Length() < 6f) pic.Light[c] = MathF.Max(pic.Light[c], 0.88f);
                        // rock one may carve: lighter, a dashed line round it
                        const float deep = HP.Deep * World.WorldLayout.Tile;
                        if (into > 0f && into < deep && at.X > HP.BayZ && at.X < HP.BaysEnd)
                        {
                            float edge = MathF.Min(deep - into, MathF.Min(at.X - HP.BayZ, HP.BaysEnd - at.X));
                            // (the walls of a home dark, its floor in a light of its own)
                            if (walls.Floor[c] == 1f) pic.Tint[c] = 0.3f;
                            else if (walls.Floor[c] == 2f) pic.Light[c] = 1.05f;
                            else pic.Tint[c] = edge < 0.25f && Mathf.PosMod(at.X + into, 2f) < 1.2f ? 1.9f : 1.28f;
                        }
                    }
                });
                int w = photo.GetWidth(), h = photo.GetHeight();
                return PageImage(pic.Lay(photo.GetData(), tall, Tall, PicturePx, w, h), w, h);
            });
        }

        /// <summary>The floors a street's page shows, cell by cell; NaN: rock.</summary>
        float[] Floors(int street, MapPicture pic)
        {
            var f = new float[pic.W * pic.H];
            Parallel.For(0, pic.H, j => { for (int i = 0; i < pic.W; i++) { var at = pic.At(i, j); f[j * pic.W + i] = FloorOn(street, at.Y, at.X); } });
            return f;
        }

        /// <summary>A page ready to be handed to the renderer (off the main thread: its smaller versions take a while).</summary>
        internal static Image PageImage(byte[] rgb, int w, int h)
        {
            var img = Image.CreateFromData(w, h, false, Image.Format.Rgb8, rgb);
            img.Convert(Image.Format.Rgba8);
            img.GenerateMipmaps();
            return img;
        }

        /// <summary>Something on a page: where (the city's frame, X along the hall, Y across it), what it is called; its sign, or a flight's
        /// arrow (Up: 1 up, -1 down), or, Room larger than nothing, a home whose name goes within its walls (Own: carved by a player).</summary>
        public readonly record struct Place(Vector2 At, string Label, MapSign? Sign = null, string Id = null, int Up = 0, Vector2 Room = default, bool Own = false);

        public IEnumerable<Place> Places(int page)
        {
            var mine = world.Feature<MineFeature>();
            if (page == MinePage) { if (mine != null) foreach (var p in mine.PlacesBelow()) yield return p; yield break; }
            if (page == 0)
            {
                yield return new Place(new Vector2(HP.PlazaZ, 0f), Loc.T("The First Anvil"));
                yield return new Place(new Vector2(HP.End - 12f, 0f), Loc.T("The Great Forge"));
                if (mine != null) foreach (var p in mine.PlacesAbove()) yield return p;
            }
            if (page == 1) yield return new Place(new Vector2(HP.SpanZ, 0f), Loc.T("The bridge"));
            yield return new Place(new Vector2((HP.LandTo + HP.StairTo) * 0.5f, 0f), Loc.T("The grand stair"));
            for (int t = 0; t < HP.FlightBay.Length; t++)
                if (page == t || page == t + 1)
                    foreach (int side in new[] { 1, -1 })
                        yield return new Place(new Vector2(HP.BayZ + (HP.FlightBay[t] + 1) * HP.BayW - HP.FlightTop - HP.FlightRun * 0.5f, side * (HP.Face(t) - HP.FlightW * 0.5f)), null, Up: page == t ? 1 : -1);
            var own = new HashSet<string>();
            foreach (var s in Plan.Homes) own.Add(s.Id);
            foreach (var l in Rooms)
            {
                if (!Plan.Find(l.Site, out int side, out int terrace, out int along) || terrace != page) continue;
                float w = l.Model.W * World.WorldLayout.Tile, d = l.Model.D * World.WorldLayout.Tile;
                yield return new Place(new Vector2(HP.BayZ + along * World.WorldLayout.Tile + w * 0.5f, side * (HP.Face(terrace) + d * 0.5f)), l.Site.Name, Id: l.Site.Id, Room: new Vector2(w, d), Own: !own.Contains(l.Site.Id));
            }
        }

        /// <summary>The page a mark of the city is on, by its Id; -1: it is none of the city's.</summary>
        public int PageOfMark(string id)
        {
            for (int p = 0; PlayerIn && id != null && p <= MinePage; p++) foreach (var x in Places(p)) if (x.Id == id) return p;
            return -1;
        }
    }
}
