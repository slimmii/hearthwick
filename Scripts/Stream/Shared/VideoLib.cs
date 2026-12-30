// The game's own video library (Native/video, built by tools/build_video_lib.sh; a shared library beside the game's
// assemblies) and what is done with it: VideoDecoder turns the frames of a stream into pictures (the "play streamed" client), CardEncoder
// has the graphics card make the stream (the side that draws). Both are small wrappers: a call that goes wrong says so and never throws.
// Engine-free, so it is tested without Godot (Tests/StreamTest).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Hearthwick.Stream
{
    public static class VideoLib
    {
        const string Name = "hwvideo";

        [DllImport(Name)] static extern int hwv_version();
        [DllImport(Name)] static extern void hwv_quiet();
        [DllImport(Name)] internal static extern IntPtr hwv_dec_open(byte[] config, int n, int threads);
        [DllImport(Name)] internal static extern int hwv_dec_send(IntPtr d, ref byte data, int n, int[] info);
        [DllImport(Name)] internal static extern int hwv_dec_copy(IntPtr d, byte[] y, int ny, byte[] u, int nu, byte[] v, int nv);
        [DllImport(Name)] internal static extern void hwv_dec_close(IntPtr d);
        [DllImport(Name)] internal static extern IntPtr hwv_enc_open(int w, int h, int fps, int kbps, int gop);
        [DllImport(Name)] internal static extern int hwv_enc_config(IntPtr e, byte[] dst, int cap);
        [DllImport(Name)] internal static extern int hwv_enc_frame(IntPtr e, byte[] rgba, int stride, int key, byte[] dst, int cap, out int isKey);
        [DllImport(Name)] internal static extern void hwv_enc_close(IntPtr e);

        /// <summary>Where the library may lie besides the usual places (the game run from the project: Native/video/lib).</summary>
        public static readonly List<string> Folders = new();
        /// <summary>Why there is no video library here (null: there is one).</summary>
        public static string Problem { get { Load(); return problem; } }
        public static bool Here => Problem == null;

        static string problem;
        static bool loaded;
        static readonly object gate = new();

        static string FileName => OperatingSystem.IsWindows() ? "hwvideo.dll" : OperatingSystem.IsMacOS() ? "libhwvideo.dylib" : "libhwvideo.so";
        static string Platform => (OperatingSystem.IsWindows() ? "win-" : OperatingSystem.IsMacOS() ? "osx-" : "linux-") + RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

        static void Load()
        {
            lock (gate)
            {
                if (loaded) return;
                loaded = true;
                var me = Assembly.GetExecutingAssembly();
                try { NativeLibrary.SetDllImportResolver(me, (name, _, _) => name == Name ? Find(me) : IntPtr.Zero); }
                catch (InvalidOperationException) { }   // (one is set already)
                try
                {
                    int v = hwv_version();
                    if (v != 1) problem = $"the video library is version {v}, not 1";
                    else hwv_quiet();
                }
                catch (Exception e) { problem = $"no video library ({FileName} for {Platform}): {e.Message}"; }
            }
        }

        static IntPtr Find(Assembly me)
        {
            var places = new List<string>();
            try { if (me.Location is { Length: > 0 } at) places.Add(Path.GetDirectoryName(at)); } catch (Exception) { }
            places.Add(AppContext.BaseDirectory);
            places.AddRange(Folders);
            foreach (var p in places)
                foreach (var f in new[] { Path.Combine(p, FileName), Path.Combine(p, Platform, FileName) })
                    if (File.Exists(f) && NativeLibrary.TryLoad(f, out var h)) return h;
            return NativeLibrary.TryLoad(FileName, me, null, out var usual) ? usual : IntPtr.Zero;
        }
    }

    /// <summary>A picture out of a stream: its three planes (brightness; colour at half the size) and how to read them.</summary>
    public sealed class Picture
    {
        public int Width, Height;
        public byte[] Y = Array.Empty<byte>(), U = Array.Empty<byte>(), V = Array.Empty<byte>();
        /// <summary>The colours are BT.601's (else BT.709's); they use the full range of a byte (else 16 to 235).</summary>
        public bool Bt601, Full;
        /// <summary>When it was drawn, on the clock of who drew it (ms).</summary>
        public double DrawnMs;

        public void Fit(int w, int h)
        {
            Width = w; Height = h;
            int c = (w + 1) / 2 * ((h + 1) / 2);
            if (Y.Length != w * h) Y = new byte[w * h];
            if (U.Length != c) { U = new byte[c]; V = new byte[c]; }
        }
    }

    public sealed class VideoDecoder : IDisposable
    {
        IntPtr d;
        readonly int[] info = new int[4];

        /// <summary>avcc: the stream's configuration (the hello's description).</summary>
        public VideoDecoder(byte[] avcc, int threads = 4)
        {
            if (VideoLib.Here) d = VideoLib.hwv_dec_open(avcc, avcc.Length, threads);
        }

        public bool Works => d != IntPtr.Zero;

        /// <summary>A frame in (AVCC). 1: a picture came out of it, to be taken with Take; 0: none yet; less: the frame was no good.</summary>
        public int Send(ReadOnlySpan<byte> frame)
        {
            if (d == IntPtr.Zero || frame.Length == 0) return -1;
            return VideoLib.hwv_dec_send(d, ref MemoryMarshal.GetReference(frame), frame.Length, info);
        }

        public bool Take(Picture into)
        {
            if (d == IntPtr.Zero || info[0] <= 0) return false;
            into.Fit(info[0], info[1]);
            into.Bt601 = info[2] != 0; into.Full = info[3] != 0;
            return VideoLib.hwv_dec_copy(d, into.Y, into.Y.Length, into.U, into.U.Length, into.V, into.V.Length) == 0;
        }

        public void Dispose()
        {
            if (d != IntPtr.Zero) VideoLib.hwv_dec_close(d);
            d = IntPtr.Zero;
        }
    }

    /// <summary>H.264 as it comes out of an encoder (Annex B: start codes) and as it goes over the stream (AVCC: lengths, the
    /// parameter sets apart in an avcC record), which is what browsers and the decoder take.</summary>
    public static class Avc
    {
        /// <summary>The NAL units in an Annex B buffer: where each begins and how long it is.</summary>
        public static List<(int At, int Length)> Units(ReadOnlySpan<byte> b)
        {
            var l = new List<(int, int)>();
            int start = -1;
            for (int i = 0; i + 2 < b.Length; i++)
            {
                if (b[i] != 0 || b[i + 1] != 0 || b[i + 2] != 1) continue;
                if (start >= 0) l.Add((start, Trim(b, start, i)));
                start = i + 3;
                i += 2;
            }
            if (start >= 0) l.Add((start, Trim(b, start, b.Length)));
            return l;
        }

        // (the zeros before a start code belong to it)
        static int Trim(ReadOnlySpan<byte> b, int from, int to)
        {
            while (to > from && b[to - 1] == 0) to--;
            return to - from;
        }

        /// <summary>A frame with lengths in place of start codes, without parameter sets and delimiters.</summary>
        public static byte[] Frame(ReadOnlySpan<byte> annexB)
        {
            var units = Units(annexB);
            int n = 0;
            foreach (var (at, len) in units) if (len > 0 && Wanted(annexB[at])) n += len + 4;
            var r = new byte[n];
            int o = 0;
            foreach (var (at, len) in units)
            {
                if (len <= 0 || !Wanted(annexB[at])) continue;
                r[o] = (byte)(len >> 24); r[o + 1] = (byte)(len >> 16); r[o + 2] = (byte)(len >> 8); r[o + 3] = (byte)len;
                annexB.Slice(at, len).CopyTo(r.AsSpan(o + 4));
                o += len + 4;
            }
            return r;
        }

        static bool Wanted(byte head) => (head & 0x1f) is not (7 or 8 or 9 or 12);   // (12: padding, to keep the rate up when nothing moves)

        /// <summary>The avcC record of an encoder's parameter sets, or null.</summary>
        public static byte[] Config(ReadOnlySpan<byte> annexB)
        {
            byte[] sps = null, pps = null;
            foreach (var (at, len) in Units(annexB))
            {
                if (len < 4 && (len == 0 || (annexB[at] & 0x1f) != 8)) continue;
                if ((annexB[at] & 0x1f) == 7) sps ??= annexB.Slice(at, len).ToArray();
                if ((annexB[at] & 0x1f) == 8) pps ??= annexB.Slice(at, len).ToArray();
            }
            if (sps == null || pps == null) return null;
            using var m = new MemoryStream();
            m.Write(new byte[] { 1, sps[1], sps[2], sps[3], 0xff, 0xe1, (byte)(sps.Length >> 8), (byte)sps.Length });
            m.Write(sps);
            m.Write(new byte[] { 1, (byte)(pps.Length >> 8), (byte)pps.Length });
            m.Write(pps);
            // (the High profile says what its colours are like once more: 4:2:0, eight bits)
            if (sps[1] is 100 or 110 or 122 or 144) m.Write(new byte[] { 0xfd, 0xf8, 0xf8, 0 });
            return m.ToArray();
        }
    }
}
