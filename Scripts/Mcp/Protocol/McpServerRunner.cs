// PORT-ONLY: the MCP server's start / stop lifecycle and its user settings, engine-free (the original game has no MCP
// server; docs/mcp.md §1). Hearthwick.Mcp.McpHost runs it inside the app (the tool pump on the main thread, the preferences,
// File > MCP Server...); godot/Tests/McpProtocolTest covers it without Godot.
//   * McpServerSettings: the port range and its validation, the preference keys (Hw_Mcp_*, apart from the game's
//     Settings_* keys), a random token, the endpoint URL and the ready-to-paste Claude Code command;
//   * McpServerRunner: one McpServerCore + McpHttpServer at a time; Start reports a port that is taken as a readable
//     error (the listener is cleaned up, nothing keeps running), Stop closes the sessions and the listener so the port is
//     free again, and a new Start (on the same or another port) works without restarting the app.
using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace Hearthwick.Mcp
{
    public static class McpServerSettings
    {
        public const int DefaultPort = 8765, MinPort = 1024, MaxPort = 65535;
        // PlayerPrefs keys (the port's own prefs file; namespaced apart from the game's Settings_* keys)
        public const string PrefPort = "Hw_Mcp_Port", PrefTokenRequired = "Hw_Mcp_TokenRequired", PrefToken = "Hw_Mcp_Token",
            PrefAutostart = "Hw_Mcp_Autostart";
        public const string ServerName = "hearthwick";

        /// <summary>A port typed by the user: a whole number in [MinPort, MaxPort]; error says what is wrong.</summary>
        public static bool TryParsePort(string text, out int port, out string error)
        {
            port = 0;
            error = null;
            text = text?.Trim() ?? "";
            if (text.Length == 0) { error = "Enter a port number."; return false; }
            if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out port))
            {
                error = $"\"{text}\" is not a port number.";
                return false;
            }
            if (port < MinPort || port > MaxPort)
            {
                error = $"The port must be between {MinPort} and {MaxPort}.";
                return false;
            }
            return true;
        }

        /// <summary>A random bearer token (32 hex characters, 128 bits from the OS random generator).</summary>
        public static string GenerateToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

        public static string Url(int port) => $"http://127.0.0.1:{port}/mcp";

        /// <summary>Is this bind address the loopback interface (null / empty counts)?</summary>
        public static bool IsLoopback(string bind) => string.IsNullOrEmpty(bind) || bind == "127.0.0.1" || bind == "localhost" || bind == "::1";

        /// <summary>The Claude Code command that registers this server (with its bearer token when one is set).</summary>
        public static string ClaudeCommand(int port, string token)
        {
            var cmd = $"claude mcp add --transport http {ServerName} {Url(port)}";
            if (!string.IsNullOrEmpty(token)) cmd += $" --header \"Authorization: Bearer {token}\"";
            return cmd;
        }

        /// <summary>Is something listening on 127.0.0.1:port? (A connect attempt; the window and the tests use it.)</summary>
        public static bool IsPortOpen(int port, int timeoutMs = 500)
        {
            try
            {
                using var c = new TcpClient();
                var t = c.ConnectAsync(IPAddress.Loopback, port);
                return t.Wait(timeoutMs) && c.Connected;
            }
            catch (Exception) { return false; }
        }
    }

    public sealed class McpServerRunner
    {
        McpHttpServer server;
        public McpServerCore Core { get; private set; }
        public bool Running => server != null;
        public int Port => server?.Port ?? 0;
        public string Url => server?.Url;
        public string Token => Core?.Token;
        /// <summary>The MCP sessions opened (initialize) and not ended (DELETE) since the server started.</summary>
        public int SessionCount => Core?.SessionCount ?? 0;
        /// <summary>Why the last Start failed (null after a successful one).</summary>
        public string LastError { get; private set; }

        /// <summary>Listens on 127.0.0.1:port with this core (its Token decides whether a bearer token is required).
        /// Returns null, or the error (a port out of range, the port in use): then nothing runs.</summary>
        public string Start(McpServerCore core, int port, string bind = null)
        {
            if (server != null) Stop();
            LastError = null;
            if (port < McpServerSettings.MinPort || port > McpServerSettings.MaxPort)
                return LastError = $"The port must be between {McpServerSettings.MinPort} and {McpServerSettings.MaxPort}.";
            // A bind probe first: a second HttpListener on a port this process already listens on fails, and disposing it
            // then unregisters the first listener's prefix too (the managed HttpListener shares one endpoint per port).
            try
            {
                var probe = new TcpListener(McpServerSettings.IsLoopback(bind) ? IPAddress.Loopback : IPAddress.Any, port);
                probe.Start();
                probe.Stop();
            }
            catch (Exception e)
            {
                return LastError = Describe(port, e);
            }
            var s = new McpHttpServer(core);
            try
            {
                s.Start(port, bind);
            }
            catch (Exception e)
            {
                s.Dispose();
                return LastError = Describe(port, e);
            }
            server = s;
            Core = core;
            return null;
        }

        /// <summary>Closes the listener (the port is free again) and ends every session.</summary>
        public void Stop()
        {
            var s = server;
            server = null;
            s?.Dispose();
            Core?.EndAllSessions();
            Core = null;
        }

        static string Describe(int port, Exception e)
        {
            string m = e.Message ?? "";
            bool inUse = e is HttpListenerException { ErrorCode: 98 or 48 or 10048 or 183 } || e is SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse }
                         || e.InnerException is SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse }
                         || m.Contains("in use", StringComparison.OrdinalIgnoreCase) || m.Contains("already", StringComparison.OrdinalIgnoreCase)
                         || m.Contains("conflict", StringComparison.OrdinalIgnoreCase);
            return inUse
                ? $"Port {port} is already in use (another program, or another copy of the app, is listening on it). Choose another port."
                : $"Could not listen on 127.0.0.1:{port}: {m}";
        }
    }
}
