// The stream's video made by the graphics card (NVENC, through the game's own video library): a frame goes in as it was read back and
// is out some milliseconds later, a keyframe comes whenever one is asked for, so nothing has to be started again for a new viewer.
// What StreamHost asks of an encoder is IStreamEncoder; the other one is H264Encoder (an ffmpeg process, on the processor).
using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Hearthwick.Stream
{
    public interface IStreamEncoder : IDisposable
    {
        int Width { get; }
        int Height { get; }
        int Written { get; }
        int Dropped { get; }
        bool Running { get; }
        /// <summary>The next frame is a keyframe. False: this one cannot, it has to be started anew for that.</summary>
        bool AskKey();
        /// <summary>A frame captured at ms (RGBA8, or RGBA16F with linear values), rows from the top. False: dropped, it is behind.</summary>
        bool Write(byte[] rgba, double ms);
        /// <summary>Told which of the frames it took it is done with: they may be written over.</summary>
        Action<byte[]> Done { get; set; }
        event Action<byte[], bool, double> Frame;
        event Action<byte[]> ConfigReady;
    }

    public sealed class CardEncoder : IStreamEncoder
    {
        public int Width { get; }
        public int Height { get; }
        public int Written => written;
        public int Dropped => dropped;
        public bool Running => running;
        public event Action<byte[], bool, double> Frame;
        public event Action<byte[]> ConfigReady;
        public Action<byte[]> Done { get; set; }

        readonly BlockingCollection<(byte[] Rgba, double Ms)> input = new(2);
        readonly int fps, kbps, gop;
        volatile bool running = true, key = true;
        int written, dropped;

        public CardEncoder(int width, int height, int fps, int kbps, int gop)
        {
            Width = width; Height = height;
            this.fps = fps; this.kbps = kbps; this.gop = gop;
            new Thread(Loop) { IsBackground = true, Name = "stream-card" }.Start();
        }

        /// <summary>Whether this machine's graphics card encodes (tried once with a small picture).</summary>
        public static bool Works()
        {
            if (!VideoLib.Here) return false;
            var e = VideoLib.hwv_enc_open(320, 192, 60, 1000, 60);
            if (e == IntPtr.Zero) return false;
            var dst = new byte[320 * 192 * 4];
            int n = VideoLib.hwv_enc_frame(e, new byte[320 * 192 * 4], 320 * 4, 1, dst, dst.Length, out _);
            VideoLib.hwv_enc_close(e);
            return n > 0;
        }

        public bool AskKey() { key = true; return true; }

        public bool Write(byte[] rgba, double ms)
        {
            if (!running || rgba == null || (rgba.Length != Width * Height * 4 && rgba.Length != Width * Height * 8)) return false;
            try { if (input.TryAdd((rgba, ms))) return true; }
            catch (InvalidOperationException) { return false; }
            Interlocked.Increment(ref dropped);
            return false;
        }

        void Loop()
        {
            int w = Width & ~1, h = Height & ~1;
            var e = VideoLib.Here ? VideoLib.hwv_enc_open(w, h, fps, kbps, gop) : IntPtr.Zero;
            if (e == IntPtr.Zero) { Console.Error.WriteLine($"[stream] the graphics card opened no encoder for {w} x {h}"); running = false; return; }
            try
            {
                var dst = new byte[Math.Max(1 << 20, w * h * 2)];
                int n = VideoLib.hwv_enc_config(e, dst, dst.Length);
                if (n <= 0 || Avc.Config(dst.AsSpan(0, n)) is not { } config) { Console.Error.WriteLine("[stream] the encoder gave no parameter sets"); return; }
                ConfigReady?.Invoke(config);
                byte[] eight = null;
                foreach (var (rgba, ms) in input.GetConsumingEnumerable())
                {
                    var px = rgba.Length == Width * Height * 8 ? H264Encoder.HalfLinearToSrgb8(rgba, eight ??= new byte[Width * Height * 4]) : rgba;
                    bool ask = key;
                    key = false;
                    n = VideoLib.hwv_enc_frame(e, px, Width * 4, ask ? 1 : 0, dst, dst.Length, out int isKey);
                    Done?.Invoke(rgba);
                    if (n < 0) { Console.Error.WriteLine($"[stream] the encoder failed ({n})"); return; }
                    if (n == 0) continue;
                    Interlocked.Increment(ref written);
                    Frame?.Invoke(Avc.Frame(dst.AsSpan(0, n)), isKey != 0, ms);
                }
            }
            catch (Exception x) { Console.Error.WriteLine("[stream] encoder: " + x.Message); }
            finally { running = false; VideoLib.hwv_enc_close(e); }
        }

        public void Dispose() { running = false; try { input.CompleteAdding(); } catch (ObjectDisposedException) { } }
    }
}
