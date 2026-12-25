// What the minimap shows in the halls (UI/Minimap.cs): not the mountain over one's head but a plan of the city, a sheet for each of
// its three streets, as the homes of one lie under the next. Painted off the main thread from the plan and the lots in the rock, the
// first time somebody is in, and again when rock is claimed or given back; until it is there the minimap keeps what it had.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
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

        /// <summary>The plan for whoever stands here, with the world's corner of its square (north-west) and its side; null out of the halls.</summary>
        public (Texture2D Sheet, Vector2 Corner, float Side)? SheetFor(Vector3 here)
        {
            if (!PlayerIn) return null;
            if (world.Feature<MineFeature>()?.SheetFor(here) is { } below) return below;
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
            int now = hash.ToHashCode();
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
            var floor = new float[SheetPx * SheetPx];
            float On(int px, int py) => px < 0 || py < 0 || px >= SheetPx || py >= SheetPx ? float.NaN : floor[py * SheetPx + px];
            float X(int px) => mid.X - SheetHalf + (px + 0.5f) * m;
            float Z(int py) => mid.Z - SheetHalf + (py + 0.5f) * m;
            for (int py = 0; py < SheetPx; py++)
                for (int px = 0; px < SheetPx; px++)
                {
                    var (cx, cz) = Plan.Local(X(px), Z(py));
                    // (the way in lies higher than any street; in the city what is over this one is left out, and the rock its homes are in is no floor)
                    float y = cz < HP.StairTo ? 90f : HP.Street(street) + 2.5f;
                    float f = MathF.Abs(cx) > HP.Face(street) && cz > HP.BayZ - 2f && cz < HP.BaysEnd + 4f ? float.NaN : Plan.FloorAt(X(px), Plan.Floor + y, Z(py), 0f) - Plan.Floor;
                    floor[py * SheetPx + px] = f;
                }
            var bytes = new byte[SheetPx * SheetPx * 3];
            for (int py = 0; py < SheetPx; py++)
                for (int px = 0; px < SheetPx; px++)
                {
                    var (cx, cz) = Plan.Local(X(px), Z(py));
                    float f = On(px, py), ax = MathF.Abs(cx);
                    Color c;
                    if (float.IsNaN(f))
                    {
                        c = InkRock;
                        float into = ax - HP.Face(street);
                        if (into > 0f && into < HP.Deep * World.WorldLayout.Tile && cz > HP.BayZ && cz < HP.BaysEnd)
                        {
                            c = InkFree;
                            foreach (var h in hollows)
                            {
                                if (h.Terrace != street || h.Side != Math.Sign(cx) || cz < h.Z0 || cz > h.Z1 || into > h.Deep) continue;
                                bool wall = cz < h.Z0 + 0.6f || cz > h.Z1 - 0.6f || into > h.Deep - 0.6f || into < 0.6f;
                                c = wall ? InkEdge : h.Theirs ? InkHome : InkPlot;
                                break;
                            }
                        }
                    }
                    else
                    {
                        bool city = cz > HP.StairTo;
                        c = city && f < HP.Street(street) - 1f ? InkLow : InkFloor;
                        float n1 = On(px + 1, py), n2 = On(px, py + 1), p1 = On(px - 1, py), p2 = On(px, py - 1);
                        bool Off(float n) => float.IsNaN(n) || MathF.Abs(n - f) > 1.2f;
                        if (Off(n1) || Off(n2) || Off(p1) || Off(p2)) c = InkEdge;
                        else if (MathF.Abs(n1 - p1) + MathF.Abs(n2 - p2) > 0.25f && ((int)MathF.Floor(cz / 1.5f) & 1) == 0) c = InkStep;   // (a stair)
                        else if (street == 0 && city && MathF.Abs(ax - HP.RiverX) < HP.RiverHalf && f < 0.05f) c = InkLava;
                    }
                    int o = (py * SheetPx + px) * 3;
                    bytes[o] = (byte)c.R8; bytes[o + 1] = (byte)c.G8; bytes[o + 2] = (byte)c.B8;
                }
            return bytes;
        }
    }
}
