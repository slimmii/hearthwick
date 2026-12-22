// (docs/streaming.md): streams the app's window to a browser and takes the browser's mouse and keyboard.
// Started with --stream[=port] (default 8790):
//   --stream-bind=<address>  127.0.0.1 by default; another address (0.0.0.0: every interface) turns on HTTPS and a token
//   --stream-tls[=0|1]       HTTPS with a self-signed certificate (browsers only decode video on secure pages, or localhost)
//   --stream-token=<token>   required as ?token= (made up and printed when the stream is reachable from other machines)
//   --stream-fps=<n> (60), --stream-kbps=<n> (8000), --stream-encoder=nvenc|x264 (nvenc when this ffmpeg has it)
// A node on the SceneTree root (it outlives File > New / Open). While a viewer is connected, every frame the window's
// picture (the root viewport's texture) is read back asynchronously (RenderingDevice.TextureGetDataAsync, as the cinematic
// recording) and given to the encoder (H264Encoder, ffmpeg -> FLV); its frames go to every viewer (StreamServer, a
// WebSocket); the viewer decodes them with WebCodecs. The viewers' input is applied on the main thread (StreamInput).
// Without viewers nothing is captured or encoded. A new viewer or a window resize restarts the encoder (a keyframe at
// once); a viewer that fell behind waits for the next keyframe (every 2 s).
// Additions:
//   * pointer lock: while the game wants mouse look (GameInput.WantsPointerLock) the viewers are told {"type":"pointer",
//     "lock":true}; the page locks the browser's pointer on the next click and sends raw movement ("rel"); the desktop's own
//     pointer is not grabbed while a viewer is connected (GameInput.RemoteViewing);
//   * audio: an AudioEffectCapture on the Master bus; its frames, mixed down to mono 24 kHz int16, go to every viewer
//     ([0x80][rate][samples], about 0.4 Mbit/s), only while a viewer is connected.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text.Json.Nodes;
using Godot;

namespace Hearthwick.Stream
{
    public sealed partial class StreamHost : Node
    {
        public const int DefaultPort = 8791;

        public static StreamHost Current { get; private set; }

        StreamServer server;
        H264Encoder encoder;
        readonly StreamInput input = new();
        string ffmpeg, encoderChoice;
        bool nvenc, ffmpegSearched;
        int fps = 60, kbps = 8000;
        int inFlight;
        double lastRestart = -1e9;
        volatile bool keyframeWanted;
        bool hadViewers;
        bool? sentLock;
        double lockResend;
        AudioEffectCapture audioCapture;
        int audioBusEffect = -1;
        double resamplePos;
        const int AudioRate = 24000;
        int captured, requested, skippedBusy, skippedTime;
        double budget;
        readonly Stopwatch statsClock = Stopwatch.StartNew();

        public int Viewers => server?.ClientCount ?? 0;
        public int FramesCaptured => captured;
        public H264Encoder Encoder => encoder;
        public string Url { get; private set; }

        /// <summary>Main._Ready of the first scene: --stream[=port] starts it.</summary>
        public static void StartOnLaunch(SceneTree tree, IReadOnlyDictionary<string, string> args)
        {
            if (Current != null || !args.TryGetValue("stream", out var portArg)) return;
            int port = DefaultPort;
            if (portArg.Length > 0 && !int.TryParse(portArg, out port)) { GD.PrintErr($"[stream] --stream={portArg}: not a port number"); return; }
            // Always: the pause menu pauses the tree, and the stream (frames and the viewers' input, Resume included)
            // has to keep going through it.
            var host = new StreamHost { Name = "StreamHost", ProcessMode = ProcessModeEnum.Always };
            if (host.Start(port, args)) { tree.Root.CallDeferred(Node.MethodName.AddChild, host); Current = host; }
            else host.Free();
        }

        bool Start(int port, IReadOnlyDictionary<string, string> args)
        {
            encoderChoice = args.TryGetValue("stream-encoder", out var e) ? e : "";
            if (args.TryGetValue("stream-fps", out var f) && int.TryParse(f, out int fv)) fps = Math.Clamp(fv, 5, 120);
            if (args.TryGetValue("stream-kbps", out var k) && int.TryParse(k, out int kv)) kbps = Math.Clamp(kv, 500, 100000);
            var bind = IPAddress.Loopback;
            if (args.TryGetValue("stream-bind", out var b) && b.Length > 0 && !IPAddress.TryParse(b, out bind)) { GD.PrintErr($"[stream] --stream-bind={b}: not an address"); return false; }
            bool local = IPAddress.IsLoopback(bind);
            bool tls = args.TryGetValue("stream-tls", out var t) ? t != "0" : !local;
            string token = args.TryGetValue("stream-token", out var tok) && tok.Length > 0 ? tok : (local ? null : Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12)).ToLowerInvariant());
            // the page, read for every request when it is a file on disk (an edited page needs only a browser reload)
            string pageText = Godot.FileAccess.GetFileAsString("res://Scripts/Stream/viewer.html");
            string pageFile = ProjectSettings.GlobalizePath("res://Scripts/Stream/viewer.html");
            Func<string> page = () =>
            {
                try { if (System.IO.File.Exists(pageFile)) return System.IO.File.ReadAllText(pageFile); } catch (Exception) { }
                return pageText;
            };
            server = new StreamServer();
            try { server.Start(bind, port, tls, token, page); }
            catch (Exception ex) { GD.PrintErr($"[stream] cannot listen on {bind}:{port}: {ex.Message}"); server = null; return false; }
            server.KeyframeWanted += () => keyframeWanted = true;
            server.Joined += c => GD.Print($"[stream] viewer {c.Id} connected from {c.Address}");
            server.Left += c => GD.Print($"[stream] viewer {c.Id} left ({c.Sent} frames sent, {c.Skipped} skipped)");
            string hostName = local ? "localhost" : (bind.Equals(IPAddress.Any) ? Dns.GetHostName() : bind.ToString());
            Url = $"{(tls ? "https" : "http")}://{hostName}:{server.Port}/{(token != null ? "?token=" + token : "")}";
            GD.Print($"[stream] streaming on {Url} ({fps} fps, {kbps} kbps)");
            return true;
        }

        public override void _ExitTree()
        {
            StopAudio();
            Hearthwick.Core.GameInput.RemoteViewing = false;
            input.Detach();
            encoder?.Dispose();
            server?.Dispose();
            if (Current == this) Current = null;
        }

        public override void _Process(double delta)
        {
            if (server == null) return;
            var root = GetTree().Root;
            while (server.Inbox.TryDequeue(out var msg))
            {
                if (msg.Message.Contains("\"stats\"", StringComparison.Ordinal)) { GD.Print($"[stream] viewer {msg.Client} stats {msg.Message}"); continue; }
                input.Handle(msg.Message, root);
            }
            if (server.ClientCount == 0)
            {
                if (hadViewers) { input.Detach(); hadViewers = false; StopAudio(); Hearthwick.Core.GameInput.RemoteViewing = false; sentLock = null; }
                if (encoder != null) { encoder.Dispose(); encoder = null; }
                return;
            }
            hadViewers = true;
            Hearthwick.Core.GameInput.RemoteViewing = true;
            SendPointerState(delta);
            PumpAudio();
            if (!FindEncoder()) return;
            var size = Pixels(root);
            double now = server.NowMs;
            bool resized = encoder != null && (encoder.Width != size.X || encoder.Height != size.Y);
            if (encoder == null || resized || (keyframeWanted && now - lastRestart > 500) || !encoder.Running)
            {
                keyframeWanted = false;
                lastRestart = now;
                StartEncoder(size.X, size.Y);
            }
            // the frame budget: fps captures per second of process time (frame times jitter, so no minimum interval)
            budget = Math.Min(budget + delta * fps, 2.0);
            if (budget < 1.0) skippedTime++;
            else if (inFlight >= 4) skippedBusy++;
            else { budget -= 1.0; Capture(root, now); }
            if (statsClock.Elapsed.TotalSeconds >= 10)
            {
                statsClock.Restart();
                GD.Print($"[stream] {server.ClientCount} viewer(s), app {Engine.GetFramesPerSecond():0} fps, {requested} requested ({skippedBusy} busy, {skippedTime} early), {captured} frames captured, {encoder?.Written} encoded, {encoder?.Dropped} dropped by the encoder");
            }
        }

        // The ffmpeg (once, on the first viewer: the game's StreamingAssets path is known by then) and whether it has NVENC.
        bool FindEncoder()
        {
            if (ffmpegSearched) return ffmpeg != null;
            ffmpegSearched = true;
            ffmpeg = H264Encoder.FindFfmpeg(null);
            if (ffmpeg == null) { GD.PrintErr("[stream] no ffmpeg found (HW_FFMPEG or the PATH): no video"); return false; }
            nvenc = encoderChoice != "x264" && H264Encoder.NvencWorks(ffmpeg);
            if (encoderChoice == "nvenc" && !nvenc) GD.PrintErr("[stream] --stream-encoder=nvenc: this ffmpeg cannot encode with NVENC, using libx264");
            GD.Print($"[stream] encoder {(nvenc ? "h264_nvenc" : "libx264")} (ffmpeg {ffmpeg})");
            return true;
        }

        void StartEncoder(int w, int h)
        {
            encoder?.Dispose();
            var enc = new H264Encoder(ffmpeg, w, h, fps, kbps, gop: fps * 2, nvenc);   // a keyframe every 2 s: a lagging viewer's restart point
            enc.ConfigReady += avcc => server.SetHello(w & ~1, h & ~1, CodecString(avcc), avcc);
            enc.Frame += (frame, key, ms) => server.Broadcast(frame, key, ms);
            encoder = enc;
        }

        /// <summary>The window's size in pixels (its visible rect counts in the interface's units: UI/UiScale.cs).</summary>
        static Vector2I Pixels(Viewport root) => root is Window w ? w.Size : (Vector2I)root.GetVisibleRect().Size;

        void Capture(Viewport root, double now)
        {
            var rd = RenderingServer.GetRenderingDevice();
            var rid = RenderingServer.TextureGetRdTexture(root.GetTexture().GetRid());
            if (rd == null || !rid.IsValid) return;
                        var enc = encoder;
            inFlight++;
            requested++;
            rd.TextureGetDataAsync(rid, 0, Callable.From<byte[]>(data =>
            {
                inFlight--;
                captured++;
                if (enc == encoder) enc?.Write(data, now);   // (RGBA16F of the HDR window: converted on the encoder's thread)
            }));
        }

        // The cursor lock of the first-person / fly views (and horde mode), to the viewers: on a change, and every second for
        // viewers that joined since.
        void SendPointerState(double delta)
        {
            bool locked = Hearthwick.Core.GameInput.WantsPointerLock;
            lockResend -= delta;
            if (sentLock == locked && lockResend > 0) return;
            sentLock = locked;
            lockResend = 1.0;
            server.BroadcastText(locked ? "{\"type\":\"pointer\",\"lock\":true}" : "{\"type\":\"pointer\",\"lock\":false}");
        }

        void PumpAudio()
        {
            if (audioCapture == null)
            {
                audioCapture = new AudioEffectCapture { BufferLength = 0.5f };
                AudioServer.AddBusEffect(0, audioCapture);
                audioBusEffect = AudioServer.GetBusEffectCount(0) - 1;
                resamplePos = 0;
                GD.Print($"[stream] audio: capturing the Master bus at {AudioServer.GetMixRate():0} Hz -> {AudioRate} Hz mono");
            }
            int n = audioCapture.GetFramesAvailable();
            if (n <= 0) return;
            var frames = audioCapture.GetBuffer(n);
            double step = AudioServer.GetMixRate() / AudioRate;
            int count = (int)Math.Max(0, Math.Floor((frames.Length - 1 - resamplePos) / step) + 1);
            if (count <= 0) { resamplePos -= frames.Length; return; }
            var msg = new byte[5 + count * 2];
            msg[0] = 0x80;
            BitConverter.TryWriteBytes(msg.AsSpan(1, 4), (uint)AudioRate);
            double pos = resamplePos;
            for (int i = 0; i < count; i++, pos += step)
            {
                int a = (int)pos;
                float f = (float)(pos - a);
                var x = frames[Math.Min(a, frames.Length - 1)];
                var y = frames[Math.Min(a + 1, frames.Length - 1)];
                float v = ((x.X + x.Y) * (1f - f) + (y.X + y.Y) * f) * 0.5f;
                short sv = (short)Math.Clamp((int)(v * 32767f), -32768, 32767);
                msg[5 + i * 2] = (byte)(sv & 0xff);
                msg[6 + i * 2] = (byte)((sv >> 8) & 0xff);
            }
            resamplePos = pos - frames.Length;
            server.BroadcastAudio(msg);
        }

        void StopAudio()
        {
            if (audioCapture == null) return;
            for (int i = AudioServer.GetBusEffectCount(0) - 1; i >= 0; i--)
                if (AudioServer.GetBusEffect(0, i) == audioCapture) AudioServer.RemoveBusEffect(0, i);
            audioCapture = null;
            audioBusEffect = -1;
        }

        // avc1.PPCCLL from the avcC record (profile, constraint flags, level).
        static string CodecString(byte[] avcc) => avcc.Length >= 4 ? $"avc1.{avcc[1]:X2}{avcc[2]:X2}{avcc[3]:X2}" : "avc1.42E01F";
    }
}
