// The MCP server's HTTP listener (System.Net.HttpListener, no other dependency): bound to 127.0.0.1 only, one background
// thread accepting requests, each request handled on the thread pool by McpServerCore (whose tools/call waits for the
// tool on the Godot main thread). Engine-free; started by Hearthwick.Mcp.McpHost when the app runs with --mcp (docs/mcp.md).
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Mcp
{
    public sealed class McpHttpServer : IDisposable
    {
        readonly McpServerCore core;
        HttpListener listener;
        Thread thread;
        volatile bool running;
        public int Port { get; private set; }
        /// <summary>The address it listens on: null for the loopback interface, else an address of this machine or "*"
        /// for all of them (the agent gateway on the network; only with a token: docs/agents.md).</summary>
        public string Bind { get; private set; }
        public string Url => $"http://{(McpServerSettings.IsLoopback(Bind) ? "127.0.0.1" : Bind == "*" ? "0.0.0.0" : Bind)}:{Port}{core.EndpointPath}";

        public McpHttpServer(McpServerCore core) { this.core = core; }

        /// <summary>Starts listening on 127.0.0.1:port, or on bind (throws when the port is taken).</summary>
        public void Start(int port, string bind = null)
        {
            Port = port;
            Bind = bind;
            core.Port = port;
            listener = new HttpListener();
            bool loopback = McpServerSettings.IsLoopback(bind);
            // by default only the loopback address: nothing on the network can reach the game
            listener.Prefixes.Add(loopback ? $"http://127.0.0.1:{port}/" : $"http://{(bind == "*" ? "+" : bind)}:{port}/");
            listener.IgnoreWriteExceptions = true;
            listener.Start();
            // the managed listener matches requests by their Host name: clients configured with http://localhost:<port>
            // need that prefix too (it resolves to the loopback interface; skipped when it cannot be bound)
            if (loopback)
            {
                try { listener.Prefixes.Add($"http://localhost:{port}/"); }
                catch (Exception e) { core.Log?.Invoke("localhost prefix not available: " + e.Message); }
            }
            running = true;
            thread = new Thread(Loop) { IsBackground = true, Name = "mcp-http" };
            thread.Start();
        }

        void Loop()
        {
            while (running)
            {
                HttpListenerContext ctx;
                try { ctx = listener.GetContext(); }
                catch (Exception) { if (!running) return; continue; }
                _ = Task.Run(() => Serve(ctx));
            }
        }

        async Task Serve(HttpListenerContext ctx)
        {
            try
            {
                var req = new McpHttpRequest { Method = ctx.Request.HttpMethod, Path = ctx.Request.RawUrl ?? "/" };
                foreach (string key in ctx.Request.Headers.AllKeys)
                    if (key != null) req.Headers[key] = ctx.Request.Headers[key];
                // HttpListener answers the Host itself; pass the one the client sent (DNS rebinding check)
                if (!req.Headers.ContainsKey("host") && ctx.Request.UserHostName != null) req.Headers["host"] = ctx.Request.UserHostName;
                using (var reader = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding ?? Encoding.UTF8))
                    req.Body = await reader.ReadToEndAsync();
                var resp = await core.HandleAsync(req);
                ctx.Response.StatusCode = resp.Status;
                foreach (var kv in resp.Headers) ctx.Response.Headers[kv.Key] = kv.Value;
                if (resp.ContentType != null) ctx.Response.ContentType = resp.ContentType;
                var bytes = Encoding.UTF8.GetBytes(resp.Body ?? "");
                ctx.Response.ContentLength64 = bytes.Length;
                if (bytes.Length > 0) await ctx.Response.OutputStream.WriteAsync(bytes);
            }
            catch (Exception e)
            {
                core.Log?.Invoke("http error: " + e.Message);
                try { ctx.Response.StatusCode = 500; } catch { }
            }
            finally
            {
                try { ctx.Response.Close(); } catch { }
            }
        }

        /// <summary>Stops listening: the port is free once this returns (the accept thread ends; requests in flight are
        /// aborted). The server can then be started again (PORT-ONLY: File > MCP Server... starts and stops it at run time).</summary>
        public void Dispose()
        {
            running = false;
            var l = listener;
            listener = null;
            try { l?.Stop(); } catch { }
            try { l?.Close(); } catch { }
            var t = thread;
            thread = null;
            if (t != null && t != Thread.CurrentThread) t.Join(2000);
        }
    }
}
