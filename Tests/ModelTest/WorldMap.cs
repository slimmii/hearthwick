// Draws the generated world as a PNG (one pixel per 4 m) for looking at a seed without starting the game: the ground
// shaded by height (white under the snow of the north), water, roads, the railway (bridges in red), lots, plazas, fields, set pieces and stations.
using System;
using System.IO;
using System.IO.Compression;
using Hearthwick.World;

static class WorldMap
{
    public static void Save(Heightfield hf, string path, int size = 512)
    {
        float scale = 2 * WorldLayout.HalfSize / size;
        int rows = (int)MathF.Round((WorldLayout.MaxZ - WorldLayout.MinZ) / scale);
        var px = new byte[size * rows * 3];
        void Put(int x, int y, (int R, int G, int B) c)
        {
            if (x < 0 || y < 0 || x >= size || y >= rows) return;
            int o = (y * size + x) * 3; px[o] = (byte)c.R; px[o + 1] = (byte)c.G; px[o + 2] = (byte)c.B;
        }
        (int, int) ToPx(P2 p) => ((int)((p.X + WorldLayout.HalfSize) / scale), (int)((p.Z - WorldLayout.MinZ) / scale));
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = -WorldLayout.HalfSize + (x + 0.5f) * scale, wz = WorldLayout.MinZ + (y + 0.5f) * scale;
                float h = hf.Height(wx, wz);
                var p = new P2(wx, wz);
                (int, int, int) c;
                float water = hf.WaterAt(wx, wz);
                if (!float.IsNaN(water))
                {
                    // the water by its depth (the seabed: WorldLayout.Seabed.cs), shaded by the ground under it, and the
                    // storm at the world's end as a grey veil over it
                    float d = Math.Clamp((water - h) / 75f, 0f, 1f);
                    d = MathF.Sqrt(d);
                    var n = hf.Normal(wx, wz);
                    float shade = 0.8f + 0.4f * (n.X * -0.5f + n.Y * 0.7f + n.Z * -0.5f);
                    float r = (90 - 75 * d) * shade, g = (165 - 125 * d) * shade, b = (210 - 120 * d) * shade;
                    float storm = WorldLayout.Storm(wx, wz) * 0.75f;
                    r += (150 - r) * storm; g += (150 - g) * storm; b += (155 - b) * storm;
                    c = ((int)Math.Clamp(r, 0, 255), (int)Math.Clamp(g, 0, 255), (int)Math.Clamp(b, 0, 255));
                }
                else
                {
                    float t = Math.Clamp(h / 60f, 0, 1);
                    // cliffs (ground too steep to walk: it has to be climbed) in dark grey
                    bool cliff = hf.Steepness(wx, wz) > 48f;
                    c = ((int)(110 + 120 * t), (int)(170 + 40 * t - 60 * t * t), (int)(90 + 120 * t * t));
                    // the snowy north
                    float snow = WorldLayout.Snow(wx, wz);
                    c = ((int)(c.Item1 + (236 - c.Item1) * snow), (int)(c.Item2 + (240 - c.Item2) * snow), (int)(c.Item3 + (246 - c.Item3) * snow));
                    var n = hf.Normal(wx, wz);
                    float shade = 0.75f + 0.5f * (n.X * -0.5f + n.Y * 0.7f + n.Z * -0.5f);
                    c = ((int)Math.Clamp(c.Item1 * shade, 0, 255), (int)Math.Clamp(c.Item2 * shade, 0, 255), (int)Math.Clamp(c.Item3 * shade, 0, 255));
                    if (cliff) c = ((int)(c.Item1 * 0.45f), (int)(c.Item2 * 0.45f), (int)(c.Item3 * 0.5f));
                    if (WorldLayout.FieldAt(p, 0) != null) c = (220, 200, 110);
                    if (WorldLayout.SiteAt(p, 0) != null) c = (180, 120, 200);
                    if (WorldLayout.RoadEdgeDist(p) < 0.5f) c = (150, 100, 60);
                    if (WorldLayout.PlazaEdgeDist(p, out _) < 0) c = (200, 200, 200);
                    if (WorldLayout.NearLot(p, 0.01f)) c = (200, 60, 50);
                }
                Put(x, y, c);
            }
        var rail = WorldLayout.Rail;
        for (float s = 0; s < rail.Length; s += 1f)
        {
            var (x, y) = ToPx(rail.At(s));
            Put(x, y, hf.OnRailBridge(s) ? (230, 30, 30) : (20, 20, 20));
        }
        foreach (var st in rail.Stations)
        {
            var (x, y) = ToPx(st.PlatformCenter);
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Put(x + dx, y + dy, (255, 255, 255));
        }
        foreach (var pk in WorldLayout.Peaks)
        {
            var (x, y) = ToPx(pk.At);
            for (int d = -3; d <= 3; d++) { Put(x + d, y, (220, 40, 40)); Put(x, y + d, (220, 40, 40)); }
        }
        if (Hearthwick.Sledding.Model.SledRun.Current is { } run)
            for (float s = 0f; s < run.Length; s += 1f) { var (x, y) = ToPx(run.At(s)); Put(x, y, (230, 60, 160)); }
        WritePng(path, size, rows, px);
        Console.WriteLine($"map: {path}");
    }

    static void WritePng(string path, int w, int h, byte[] rgb)
    {
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, w); BE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 2;
        Chunk(fs, "IHDR", ihdr);
        var raw = new MemoryStream();
        for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgb, y * w * 3, w * 3); }
        var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.Fastest, true)) { raw.Position = 0; raw.CopyTo(zs); }
        Chunk(fs, "IDAT", z.ToArray());
        Chunk(fs, "IEND", Array.Empty<byte>());
    }

    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
        Array.Copy(data, 0, td, 4, data.Length);
        s.Write(td);
        var crc = new byte[4]; BE(crc, 0, (int)Crc(td)); s.Write(crc);
    }

    static uint[] table;
    static uint Crc(byte[] d)
    {
        if (table == null)
        {
            table = new uint[256];
            for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320u ^ (c >> 1) : c >> 1; table[n] = c; }
        }
        uint r = 0xffffffffu;
        foreach (var b in d) r = table[(r ^ b) & 0xff] ^ (r >> 8);
        return r ^ 0xffffffffu;
    }
}
