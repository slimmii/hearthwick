// (docs/streaming.md): the stream's video encoder, an ffmpeg process fed raw RGBA frames on stdin, writing FLV
// on stdout. FLV is used for its framing: every encoded frame is one length-prefixed tag, written as soon as it is encoded
// (-flush_packets 1), so a frame goes out without waiting for the next one (raw Annex B has no frame length). The tags
// carry AVCC NAL units and, first, the avcC decoder configuration: exactly what the browser's WebCodecs VideoDecoder takes.
//   * encoder: h264_nvenc (low latency preset) when this ffmpeg has it, else libx264 ultrafast / zerolatency; baseline
//     profile, no B-frames, constant bitrate, a keyframe every gop frames (and a new encoder = a keyframe at once);
//   * one encoded frame per input frame, in order: the FLV timestamp (frame index / fps) identifies the input frame, so
//     each output carries its frame's capture time (latency measurement);
//   * Write never blocks: a frame is dropped when the encoder still has two waiting.
// Engine-free (System.Diagnostics.Process), so it is tested without Godot.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Hearthwick.Stream
{
    public sealed class H264Encoder : IStreamEncoder
    {
        public int Width { get; }
        public int Height { get; }
        public readonly int Fps;
        public string Codec { get; private set; }
        /// <summary>The avcC record (WebCodecs' description), once the encoder sent it.</summary>
        public byte[] Config { get; private set; }
        /// <summary>(AVCC frame, keyframe, capture time in ms) for every encoded frame, on the reader thread.</summary>
        public event Action<byte[], bool, double> Frame;
        /// <summary>The avcC record arrived (on the reader thread).</summary>
        public event Action<byte[]> ConfigReady;
        public Action<byte[]> Done { get; set; }
        public int Written => written;
        public int Dropped => dropped;
        public bool Running => process != null && !process.HasExited;

        readonly Process process;
        readonly BlockingCollection<(byte[] Rgba, double Ms)> input = new(2);
        readonly Thread writer, reader, errors;
        readonly ConcurrentDictionary<int, double> captureTimes = new();
        byte[] eight, yuv;
        readonly int outW, outH;
        int written, dropped;
        volatile bool disposed;

        public H264Encoder(string ffmpeg, int width, int height, int fps, int kbps, int gop, bool nvenc)
        {
            Width = width; Height = height; Fps = fps;
            // the frames go in as I420 (converted here, in parallel: ffmpeg 4's single-threaded RGB -> YUV could not keep up
            // with 1080p60), cropped to even sizes; BT.709 limited range, written in the stream's VUI
            outW = width & ~1; outH = height & ~1;
            string codec = nvenc
                ? $"-c:v h264_nvenc -preset llhq -zerolatency 1 -delay 0 -rc cbr -b:v {kbps}k -maxrate {kbps}k -bufsize {kbps / 2}k -bf 0 -profile:v baseline"
                : $"-c:v libx264 -preset ultrafast -tune zerolatency -b:v {kbps}k -maxrate {kbps}k -bufsize {kbps / 2}k -bf 0 -profile:v baseline";
            Codec = nvenc ? "h264_nvenc" : "libx264";
            string args = $"-hide_banner -loglevel error -f rawvideo -pix_fmt yuv420p -s {outW}x{outH} -r {fps} -i - -an " +
                          $"{codec} -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -g {gop} -flush_packets 1 -f flv -";
            process = new Process
            {
                StartInfo = new ProcessStartInfo(ffmpeg, args)
                {
                    UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                },
            };
            process.Start();
            writer = new Thread(WriteLoop) { IsBackground = true, Name = "stream-encode-in" };
            reader = new Thread(ReadLoop) { IsBackground = true, Name = "stream-encode-out" };
            errors = new Thread(() =>
            {
                try
                {
                    string line;
                    while ((line = process.StandardError.ReadLine()) != null) Console.Error.WriteLine("[stream] ffmpeg: " + line);
                }
                catch (Exception) { }
            }) { IsBackground = true };
            writer.Start(); reader.Start(); errors.Start();
        }

        /// <summary>(only a new process begins with a keyframe)</summary>
        public bool AskKey() => false;

        /// <summary>Queues a frame captured at ms, rows top-down: RGBA8 (sRGB), or RGBA16F with linear values (an HDR viewport:
        /// converted to sRGB on the encoder's thread); false when it was dropped.</summary>
        public bool Write(byte[] rgba, double ms)
        {
            if (disposed || rgba == null || (rgba.Length != Width * Height * 4 && rgba.Length != Width * Height * 8)) return false;
            if (input.TryAdd((rgba, ms))) return true;
            Interlocked.Increment(ref dropped);
            return false;
        }

        void WriteLoop()
        {
            try
            {
                var stdin = process.StandardInput.BaseStream;
                foreach (var (rgba, ms) in input.GetConsumingEnumerable())
                {
                    captureTimes[written] = ms;
                    var pixels = rgba.Length == Width * Height * 8 ? HalfLinearToSrgb8(rgba, eight ??= new byte[Width * Height * 4]) : rgba;
                    ToI420(pixels, Width, yuv ??= new byte[outW * outH * 3 / 2], outW, outH);
                    Done?.Invoke(rgba);
                    stdin.Write(yuv, 0, yuv.Length);
                    stdin.Flush();
                    written++;
                }
            }
            catch (Exception) { }
        }

        void ReadLoop()
        {
            try
            {
                var flv = new FlvReader(process.StandardOutput.BaseStream);
                while (!disposed && flv.Next() is { } tag)
                {
                    if (tag.IsConfig)
                    {
                        Config = tag.Data;
                        ConfigReady?.Invoke(tag.Data);
                        continue;
                    }
                    int index = (int)Math.Round(tag.TimestampMs * Fps / 1000.0);
                    double ms = captureTimes.TryRemove(index, out double t) ? t : double.NaN;
                    Frame?.Invoke(tag.Data, tag.Key, ms);
                }
            }
            catch (Exception e) when (!disposed) { Console.Error.WriteLine("[stream] encoder output: " + e.Message); }
            catch (Exception) { }
        }

        // half float (linear) -> sRGB byte, for every 16-bit pattern (negative and NaN -> 0, > 1 -> 255)
        static readonly byte[] halfToSrgb = BuildHalfTable();

        static byte[] BuildHalfTable()
        {
            var t = new byte[65536];
            for (int i = 0; i < 65536; i++)
            {
                float v = (float)BitConverter.UInt16BitsToHalf((ushort)i);
                if (!(v > 0f)) continue;
                float srgb = v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;
                t[i] = (byte)Math.Clamp((int)(srgb * 255f + 0.5f), 0, 255);
            }
            return t;
        }

        // RGBA16F (linear) -> RGBA8 (sRGB, alpha 255), rows in parallel.
        internal static byte[] HalfLinearToSrgb8(byte[] half, byte[] dst)
        {
            int pixels = dst.Length / 4;
            int chunk = Math.Max(4096, pixels / Environment.ProcessorCount);
            System.Threading.Tasks.Parallel.For(0, (pixels + chunk - 1) / chunk, c =>
            {
                int start = c * chunk, end = Math.Min(pixels, start + chunk);
                for (int p = start; p < end; p++)
                {
                    int src = p * 8, d = p * 4;
                    dst[d] = halfToSrgb[half[src] | half[src + 1] << 8];
                    dst[d + 1] = halfToSrgb[half[src + 2] | half[src + 3] << 8];
                    dst[d + 2] = halfToSrgb[half[src + 4] | half[src + 5] << 8];
                    dst[d + 3] = 255;
                }
            });
            return dst;
        }

        // RGBA8 (sRGB, stride srcW) -> I420 (w x h, both even), BT.709 limited range; 2 x 2 chroma averaged; row pairs in parallel.
        static void ToI420(byte[] rgba, int srcW, byte[] dst, int w, int h)
        {
            int uOff = w * h, vOff = uOff + w * h / 4, cw = w / 2;
            System.Threading.Tasks.Parallel.For(0, h / 2, cy =>
            {
                for (int cx = 0; cx < cw; cx++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < 2; dy++)
                    {
                        int y = cy * 2 + dy, row = y * srcW * 4, yRow = y * w;
                        for (int dx = 0; dx < 2; dx++)
                        {
                            int x = cx * 2 + dx, i = row + x * 4;
                            int R = rgba[i], G = rgba[i + 1], B = rgba[i + 2];
                            // Y = 16 + 219/255 (0.2126 R + 0.7152 G + 0.0722 B), the weights in 1/256
                            dst[yRow + x] = (byte)((((54 * R + 183 * G + 19 * B) * 219 / 255) >> 8) + 16);
                            r += R; g += G; b += B;
                        }
                    }
                    // Cb = 128 + 224/255 (-0.1146 R - 0.3854 G + 0.5 B), Cr = 128 + 224/255 (0.5 R - 0.4542 G - 0.0458 B): the
                    // weights already x 224, of the 4 pixels' sum (/ 255 / 4)
                    int cb = 128 + (-26 * r - 86 * g + 112 * b) / 1020;
                    int cr = 128 + (112 * r - 102 * g - 10 * b) / 1020;
                    dst[uOff + cy * cw + cx] = (byte)Math.Clamp(cb, 0, 255);
                    dst[vOff + cy * cw + cx] = (byte)Math.Clamp(cr, 0, 255);
                }
            });
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            input.CompleteAdding();
            try { if (!process.HasExited) process.Kill(); } catch (Exception) { }
            process.Dispose();
        }

        /// <summary>Whether this ffmpeg can encode with NVENC on this machine (a one-frame trial encode).</summary>
        public static bool NvencWorks(string ffmpeg)
        {
            try
            {
                using var p = Process.Start(new ProcessStartInfo(ffmpeg, "-hide_banner -loglevel error -f lavfi -i color=black:s=256x144:d=0.1 -c:v h264_nvenc -f null -")
                {
                    UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true,
                });
                if (p == null) return false;
                p.StandardError.ReadToEnd();
                return p.WaitForExit(10000) && p.ExitCode == 0;
            }
            catch (Exception) { return false; }
        }

        /// <summary>The ffmpeg to use: HW_FFMPEG, an ffmpeg on the PATH.</summary>
        public static string FindFfmpeg(string bundled)
        {
            string env = Environment.GetEnvironmentVariable("HW_FFMPEG");
            if (!string.IsNullOrEmpty(env) && File.Exists(env)) return env;
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                if (dir.Length == 0) continue;
                string p = Path.Combine(dir, OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg");
                if (File.Exists(p)) return p;
            }
            return bundled != null && File.Exists(bundled) ? bundled : null;
        }
    }

    /// <summary>The video tags of an FLV stream (H.264): the avcC sequence header and the AVCC frames.</summary>
    public sealed class FlvReader
    {
        public sealed record Tag(bool IsConfig, bool Key, uint TimestampMs, byte[] Data);

        readonly System.IO.Stream input;
        readonly byte[] header = new byte[15];
        bool started;

        public FlvReader(System.IO.Stream input) { this.input = input; }

        /// <summary>The next video tag, or null at the end of the stream.</summary>
        public Tag Next()
        {
            if (!started)
            {
                // "FLV", version, flags, header size (9), then PreviousTagSize0
                if (!Fill(header, 9)) return null;
                if (header[0] != 'F' || header[1] != 'L' || header[2] != 'V') throw new InvalidDataException("not an FLV stream");
                int skip = (header[5] << 24 | header[6] << 16 | header[7] << 8 | header[8]) - 9 + 4;
                if (!Skip(skip)) return null;
                started = true;
            }
            while (true)
            {
                // tag header: type, data size (24), timestamp (24 + 8 extended), stream id (24)
                if (!Fill(header, 11)) return null;
                int type = header[0] & 0x1f;
                int size = header[1] << 16 | header[2] << 8 | header[3];
                uint ts = (uint)(header[7] << 24 | header[4] << 16 | header[5] << 8 | header[6]);
                var data = new byte[size];
                if (!Fill(data, size) || !Skip(4)) return null;
                if (type != 9 || size < 5 || (data[0] & 0x0f) != 7) continue;   // video, AVC
                bool key = (data[0] >> 4) == 1;
                int packetType = data[1];
                var payload = new byte[size - 5];
                Array.Copy(data, 5, payload, 0, payload.Length);
                if (packetType == 0) return new Tag(true, true, ts, payload);
                if (packetType == 1) return new Tag(false, key, ts, payload);
            }
        }

        bool Fill(byte[] buffer, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = input.Read(buffer, read, count - read);
                if (n <= 0) return false;
                read += n;
            }
            return true;
        }

        bool Skip(int count)
        {
            var b = new byte[Math.Max(count, 1)];
            return count <= 0 || Fill(b, count);
        }
    }
}
