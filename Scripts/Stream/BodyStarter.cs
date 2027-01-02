// Starts the games that draw for who plays streamed, on the server's machine (PlayBody.cs is what such a game does differently). The gateway
// (Shared/PlayGateway.cs) asks for them, of a dedicated host (PlayStreamedFeature.cs) or of a server that only draws (DrawServer.cs). One is
//   * on a screen of its own that nobody sees (Xvfb: HW_XVFB, on the PATH, or fetched into tools/xvfb by tools/get_xvfb.sh); where there is
//     none, in a window on this machine's own screen;
//   * silent here (Godot's Dummy audio driver: the sound is still mixed, and captured for the stream);
//   * with whatever --play-flags="--mcp=8877 ..." says besides (tests);
//   * with a data folder of its own (its settings, a player's kept beside their files; the caches stay, so the next start is quick).
// Linux only: that is where servers run, and where a screen nobody sees is to be had.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Core;

namespace Hearthwick.Stream
{
    /// <summary>Starts the games. (Called off the main thread: everything of the engine's is asked for beforehand.)</summary>
    public sealed class BodyStarter
    {
        public readonly string Dir;
        readonly string exe, project, join, home, settings;
        readonly int seed;
        readonly string[] flags = (Args.Get("play-flags") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

        /// <summary>join, seed: the world of this server (null: it has none, and only draws those of others).</summary>
        public BodyStarter(string dir, string join = null, int seed = 0)
        {
            Dir = dir; this.join = join; this.seed = seed;
            exe = OS.GetExecutablePath();
            project = OS.HasFeature("template") ? null : ProjectSettings.GlobalizePath("res://");
            home = Path.Combine(dir, "home");
            // (where the game will find its user:// under a data folder of its own)
            settings = Path.Combine(home, Path.GetRelativePath(OS.GetDataDir(), OS.GetUserDataDir()), "settings.cfg");
        }

        public static string Xvfb()
        {
            var l = new List<string> { System.Environment.GetEnvironmentVariable("HW_XVFB") };
            l.AddRange((System.Environment.GetEnvironmentVariable("PATH") ?? "").Split(':').Select(d => Path.Combine(d, "Xvfb")));
            if (!OS.HasFeature("template")) l.Add(ProjectSettings.GlobalizePath("res://tools/xvfb/usr/bin/Xvfb"));
            l.Add(Path.Combine(OS.GetExecutablePath().GetBaseDir(), "xvfb/usr/bin/Xvfb"));
            return l.FirstOrDefault(x => !string.IsNullOrEmpty(x) && File.Exists(x));
        }

        static readonly string xvfb = Xvfb();

        public IPlayBody Start(PlayBodySpec s)
        {
            string at = s.World != null ? $"127.0.0.1:{s.World.Port}" : join ?? throw new InvalidOperationException("there is no world here");
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            string theirs = Path.Combine(s.PlayerDir, "settings.cfg");
            if (File.Exists(theirs)) File.Copy(theirs, settings, true);
            else File.WriteAllText(settings, s.UiScale > 0 ? $"[hud]\n\nscale={s.UiScale.ToString(System.Globalization.CultureInfo.InvariantCulture)}\n" : "");
            var screen = xvfb == null ? null : BodyScreen.Open(xvfb);
            try
            {
                var psi = new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                void Add(params string[] a) { foreach (var x in a) psi.ArgumentList.Add(x); }
                if (project != null) Add("--path", project);
                Add("--audio-driver", "Dummy", "--resolution", $"{s.Width}x{s.Height}", "--position", "0,0", "--disable-vsync", "--");
                Add($"--play-body={System.Environment.ProcessId}", $"--stream={s.Port}", "--stream-bind=127.0.0.1", "--stream-tls=0", $"--stream-token={s.Token}",
                    "--stream-fps=60", $"--stream-kbps={s.Kbps}", $"--save={s.SavePath}", $"--join={at}", $"--lang={s.Lang}", $"--world-seed={s.World?.Seed ?? seed}");
                if (s.World != null) Add("--in-own-world");
                Add(flags);
                psi.Environment["XDG_DATA_HOME"] = home;
                // (not on the command line, which everybody on this machine can read)
                if (s.World != null) psi.Environment[PlayBody.OwnerKey] = s.World.Key;
                psi.Environment.Remove("WAYLAND_DISPLAY");
                if (screen != null) { psi.Environment["DISPLAY"] = screen.Name; psi.Environment.Remove("XAUTHORITY"); }
                else
                {
                    // (this machine's own screen, as tools/run.sh finds it)
                    if (!psi.Environment.TryGetValue("DISPLAY", out var d) || string.IsNullOrEmpty(d)) psi.Environment["DISPLAY"] = ":0";
                    string gdm = $"/run/user/{(psi.Environment.TryGetValue("UID", out var u) ? u : Uid())}/gdm/Xauthority";
                    if (!psi.Environment.ContainsKey("XAUTHORITY") && File.Exists(gdm)) psi.Environment["XAUTHORITY"] = gdm;
                }
                return new GameBody(Process.Start(psi), screen, LogFile(), () => { if (File.Exists(settings)) File.Copy(settings, theirs, true); });
            }
            catch (Exception) { screen?.Dispose(); throw; }
        }

        static string Uid()
        {
            try { return File.ReadLines("/proc/self/status").First(l => l.StartsWith("Uid:")).Split('\t')[1]; } catch (Exception) { return "1000"; }
        }

        string LogFile()
        {
            string dir = Path.Combine(Dir, "logs");
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir, "game-*.log").OrderByDescending(f => f).Skip(9)) try { File.Delete(old); } catch (Exception) { }
            return Path.Combine(dir, $"game-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        }
    }

    /// <summary>A screen nobody sees. It goes with this process, however that ends: its keeper reads a pipe from us, and stops it when that closes.</summary>
    sealed class BodyScreen : IDisposable
    {
        public string Name { get; private set; }
        Process keeper;

        public static BodyScreen Open(string xvfb)
        {
            var psi = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
            foreach (var a in new[] { "-c", "\"$0\" \"$@\" 2>/dev/null & p=$!; cat > /dev/null; kill $p", xvfb,
                "-displayfd", "1", "-screen", "0", $"{PlayProtocol.MaxW}x{PlayProtocol.MaxH}x24", "-nolisten", "tcp" }) psi.ArgumentList.Add(a);
            var s = new BodyScreen { keeper = Process.Start(psi) };
            var line = Task.Run(() => s.keeper.StandardOutput.ReadLine());
            if (!line.Wait(8000) || !int.TryParse(line.Result, out int n)) { s.Dispose(); throw new InvalidOperationException("Xvfb opened no screen"); }
            s.Name = ":" + n;
            return s;
        }

        public void Dispose()
        {
            try { keeper?.StandardInput.Close(); } catch (Exception) { }
            keeper = null;
        }
    }

    sealed class GameBody : IPlayBody
    {
        readonly Process p;
        readonly BodyScreen screen;
        readonly Action after;

        public GameBody(Process p, BodyScreen screen, string log, Action after)
        {
            this.p = p; this.screen = screen; this.after = after;
            var f = new StreamWriter(log, true) { AutoFlush = true };
            void Line(object _, DataReceivedEventArgs e) { if (e.Data != null) lock (f) f.WriteLine(e.Data); }
            p.OutputDataReceived += Line;
            p.ErrorDataReceived += Line;
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }

        public bool Alive { get { try { return !p.HasExited; } catch (Exception) { return false; } } }
        public void Kill() { try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { } }
        public void Ended() { screen?.Dispose(); after(); }
    }
}
