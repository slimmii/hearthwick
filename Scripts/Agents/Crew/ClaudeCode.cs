// The Claude Code on this computer (engine-free): what the AI players think with. The game brings nothing of it along: it starts the
// one the player installed, as it is, and signing in is Claude Code's own (`claude auth login`, which opens Anthropic's page in the
// browser and keeps the sign-in itself). The game never sees a code, a token or a password, and must not: Anthropic allows nobody
// else to take or keep those (code.claude.com/docs/en/legal-and-compliance). So never read its output for a code, never offer a field for
// one. Where the browser does not open, one signs in from a terminal.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Agents.Crew
{
    public enum ClaudeState
    {
        /// <summary>Not looked yet, or looking.</summary>
        Looking,
        /// <summary>There is no Claude Code on this computer (that can be found).</summary>
        Missing,
        SignedOut,
        /// <summary>The browser is open for it.</summary>
        SigningIn,
        SignedIn,
    }

    public sealed class ClaudeCode : ICrewClaude
    {
        /// <summary>Where one reads how to install it.</summary>
        public const string SetupPage = "https://code.claude.com/docs/en/setup";
        /// <summary>What one types in a terminal to sign in.</summary>
        public const string LoginCommand = "claude auth login";
        static readonly string[] keys = { "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN" };

        readonly object gate = new();
        readonly Action<string> log;
        readonly string given;
        Process login;
        bool looking;
        /// <summary>The keys in the environment stay out of it: there is a plan signed in, and that is what is to be used.</summary>
        bool withoutKeys;

        public string Exe { get; private set; }
        public ClaudeState State { get; private set; } = ClaudeState.Looking;
        /// <summary>The plan signed in with ("max", "pro"...), or null: it is paid by use (a Console account, a key, a cloud).</summary>
        public string Plan { get; private set; }
        public bool PayPerUse => State == ClaudeState.SignedIn && Plan == null;
        /// <summary>What went wrong the last time (English, of Claude Code's or the system's), or null.</summary>
        public string Trouble { get; private set; }

        /// <summary>exe: the program to use (null: looked for; the environment's HW_CLAUDE goes before).</summary>
        public ClaudeCode(Action<string> log, string exe = null) { this.log = log; given = exe ?? Environment.GetEnvironmentVariable("HW_CLAUDE"); }

        // ---------------------------------------------------------------- finding it

        static bool Windows => OperatingSystem.IsWindows();

        static IEnumerable<string> Places()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var dirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Append(Path.Combine(home, ".local", "bin"));
            dirs = Windows
                ? dirs.Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"))
                : dirs.Concat(new[] { Path.Combine(home, ".claude", "local"), "/opt/homebrew/bin", "/usr/local/bin", Path.Combine(home, ".npm-global", "bin"), Path.Combine(home, ".bun", "bin"), Path.Combine(home, ".volta", "bin") });
            foreach (var d in dirs)
                foreach (var n in Windows ? new[] { "claude.exe", "claude.cmd" } : new[] { "claude" })
                {
                    string p;
                    try { p = Path.Combine(d.Trim('"'), n); } catch (ArgumentException) { continue; }
                    yield return p;
                }
        }

        string Find()
        {
            if (!string.IsNullOrEmpty(given)) return File.Exists(given) ? given : null;
            if (Places().FirstOrDefault(File.Exists) is { } found) return found;
            if (Windows) return null;
            // (a game started from a desktop does not have the PATH of the terminal it was installed in)
            try
            {
                string shell = Environment.GetEnvironmentVariable("SHELL") is { Length: > 0 } s && File.Exists(s) ? s : "/bin/sh";
                var (code, text) = Run(new ProcessStartInfo(shell) { ArgumentList = { "-lc", "command -v claude" } }, 8000);
                string last = text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.StartsWith('/'));
                return code == 0 && File.Exists(last) ? last : null;
            }
            catch (Exception) { return null; }
        }

        // ---------------------------------------------------------------- starting it

        /// <summary>A start of Claude Code with these arguments, in the environment it is to have.</summary>
        public ProcessStartInfo Command(params string[] args)
        {
            var psi = new ProcessStartInfo(Exe) { CreateNoWindow = true };
            foreach (var a in args) psi.ArgumentList.Add(a);
            Environs(psi, withoutKeys);
            return psi;
        }

        void Environs(ProcessStartInfo psi, bool keyless)
        {
            // (a game started from a Claude Code session is none of that session's)
            foreach (var k in new[] { "CLAUDECODE", "CLAUDE_CODE_ENTRYPOINT", "CLAUDE_CODE_SESSION_ID" }) psi.Environment.Remove(k);
            if (keyless) foreach (var k in keys) psi.Environment.Remove(k);
            if (Windows) return;
            // (a claude that is a script needs its node, which lies beside it or with the system's own)
            psi.Environment["PATH"] = string.Join(':', new[] { psi.Environment.TryGetValue("PATH", out var p) ? p : null, Path.GetDirectoryName(Exe), "/opt/homebrew/bin", "/usr/local/bin" }.Where(x => !string.IsNullOrEmpty(x)));
        }

        static (int Code, string Text) Run(ProcessStartInfo psi, int ms)
        {
            psi.RedirectStandardOutput = psi.RedirectStandardError = psi.RedirectStandardInput = true;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            using var p = Process.Start(psi) ?? throw new InvalidOperationException("it did not start");
            p.StandardInput.Close();
            var text = p.StandardOutput.ReadToEndAsync();
            _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(ms)) { try { p.Kill(true); } catch (Exception) { } throw new TimeoutException("it gave no answer"); }
            return (p.ExitCode, text.Wait(2000) ? text.Result : "");
        }

        // ---------------------------------------------------------------- who is signed in

        JsonObject Ask(bool keyless)
        {
            var psi = new ProcessStartInfo(Exe) { ArgumentList = { "auth", "status" } };
            Environs(psi, keyless);
            string text = Run(psi, 30000).Text;
            int from = text.IndexOf('{'), to = text.LastIndexOf('}');
            if (from < 0 || to < from) throw new InvalidOperationException("this Claude Code does not say who is signed in: it may be an old one (claude update)");
            return JsonNode.Parse(text[from..(to + 1)]) as JsonObject;
        }

        /// <summary>Looks (again) whether Claude Code is there and who is signed in. It takes a second or so, off the caller's thread.</summary>
        public Task Look()
        {
            lock (gate)
            {
                if (looking || State == ClaudeState.SigningIn) return Task.CompletedTask;
                looking = true;
            }
            return Task.Run(() =>
            {
                var (state, plan, trouble, keyless, exe) = (ClaudeState.Missing, (string)null, (string)null, false, (string)null);
                try
                {
                    exe = Find();
                    lock (gate) Exe = exe;
                    if (exe != null)
                    {
                        state = ClaudeState.SignedOut;
                        // (a plan goes before a key that happens to lie in the environment: nobody is to pay by use who did not mean to)
                        var st = Ask(true);
                        keyless = (bool?)st?["loggedIn"] == true && PlanOf(st) != null;
                        if (!keyless && keys.Any(k => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(k)))) st = Ask(false);
                        if ((bool?)st?["loggedIn"] == true) { state = ClaudeState.SignedIn; plan = PlanOf(st); }
                    }
                }
                catch (Exception e) { trouble = e.Message; }
                lock (gate)
                {
                    looking = false;
                    if (State == ClaudeState.SigningIn) return;
                    bool news = State != state || Plan != plan || Trouble != trouble;
                    (State, Plan, Trouble, withoutKeys) = (state, plan, trouble, keyless);
                    if (news) log?.Invoke($"Claude Code: {(exe == null ? "not found" : exe)}, {state}{(plan != null ? $" ({plan})" : state == ClaudeState.SignedIn ? " (paid by use)" : "")}{(trouble != null ? ": " + trouble : "")}");
                }
            });
        }

        static string PlanOf(JsonObject st) => (string)st["subscriptionType"] is { Length: > 0 } s ? s : (string)st["authMethod"] == "claude.ai" ? "claude.ai" : null;

        // ---------------------------------------------------------------- signing in

        /// <summary>Has Claude Code open its sign-in page in the browser. console: with a Claude Console account, which is paid by use.</summary>
        public void SignIn(bool console = false)
        {
            lock (gate)
            {
                if (Exe == null || login != null) return;
                var psi = Command(console ? new[] { "auth", "login", "--console" } : new[] { "auth", "login", "--claudeai" });
                // (its stdin stays open and nothing is ever written to it; what it says is not kept)
                psi.RedirectStandardInput = psi.RedirectStandardOutput = psi.RedirectStandardError = true;
                psi.UseShellExecute = false;
                Trouble = null;
                try { login = Process.Start(psi) ?? throw new InvalidOperationException("it did not start"); }
                catch (Exception e) { Trouble = e.Message; return; }
                State = ClaudeState.SigningIn;
                login.OutputDataReceived += (_, _) => { };
                login.ErrorDataReceived += (_, _) => { };
                login.BeginOutputReadLine();
                login.BeginErrorReadLine();
                var p = login;
                _ = Task.Run(async () =>
                {
                    // (asked now and then: to wait for its end is to wait for the end of what it says, and the browser it opened holds on to that)
                    var end = DateTime.UtcNow.AddMinutes(10);
                    bool late = false;
                    try { while (!p.HasExited && !(late = DateTime.UtcNow > end)) await Task.Delay(400); }
                    catch (Exception) { }   // (given up meanwhile)
                    Over(p, late);
                });
            }
            log?.Invoke("signing in to Claude: the browser opens");
        }

        void Over(Process p, bool kill)
        {
            lock (gate)
            {
                if (login != p) return;
                login = null;
                State = ClaudeState.Looking;
            }
            try { if (kill && !p.HasExited) p.Kill(true); } catch (Exception) { }
            p.Dispose();
            _ = Look();
        }

        /// <summary>Gives up signing in (the browser's page then leads nowhere).</summary>
        public void Cancel()
        {
            Process p;
            lock (gate) p = login;
            if (p != null) Over(p, true);
        }
    }
}
