#!/usr/bin/env python3
"""Calls the running game's MCP tools from the command line (stdlib only; docs/mcp.md).

    tools/mcp_call.py --list                                  # the tools
    tools/mcp_call.py game_state
    tools/mcp_call.py get_screenshot '{"hide_ui": true}' --out shot.png
    tools/mcp_call.py build_template '{"lot": "brookside", "template": "cottage"}'
    tools/mcp_call.py --script steps.json                     # [["tool", {args}], ...] in one session

Images in a result are written to --out (or <tool>.png); the text is printed. --port: default 8768 (tools/dev.sh) or
HW_MCP_PORT; the stream session (tools/stream.sh, someone may be playing it) is 8767.
"""
import argparse
import base64
import json
import os
import sys
import urllib.request


class Client:
    def __init__(self, port, token=None):
        self.url = f"http://127.0.0.1:{port}/mcp"
        self.sid = None
        self.token = token
        self.n = 0
        r, h = self._post({"jsonrpc": "2.0", "id": self._id(), "method": "initialize",
                           "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "mcp_call", "version": "1"}}})
        self.sid = h.get("Mcp-Session-Id")
        self.instructions = (r or {}).get("result", {}).get("instructions", "")
        self._post({"jsonrpc": "2.0", "method": "notifications/initialized"})

    def _id(self):
        self.n += 1
        return self.n

    def _post(self, msg, timeout=600):
        data = json.dumps(msg).encode()
        req = urllib.request.Request(self.url, data=data, method="POST")
        req.add_header("Content-Type", "application/json")
        req.add_header("Accept", "application/json, text/event-stream")
        if self.sid:
            req.add_header("Mcp-Session-Id", self.sid)
            req.add_header("MCP-Protocol-Version", "2025-06-18")
        if self.token:
            req.add_header("Authorization", "Bearer " + self.token)
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            body = resp.read().decode()
            return (json.loads(body) if body else None), dict(resp.headers)

    def call(self, tool, args=None):
        r, _ = self._post({"jsonrpc": "2.0", "id": self._id(), "method": "tools/call", "params": {"name": tool, "arguments": args or {}}})
        if "error" in r:
            raise RuntimeError(json.dumps(r["error"]))
        return r["result"]

    def close(self):
        """Ends the session (the agent gateway sends that session's player home)."""
        if not self.sid:
            return
        req = urllib.request.Request(self.url, method="DELETE")
        req.add_header("Mcp-Session-Id", self.sid)
        if self.token:
            req.add_header("Authorization", "Bearer " + self.token)
        try:
            urllib.request.urlopen(req, timeout=10).read()
        except Exception:
            pass

    def tools(self):
        r, _ = self._post({"jsonrpc": "2.0", "id": self._id(), "method": "tools/list"})
        return r["result"]["tools"]


def show(result, out):
    for block in result.get("content", []):
        if block.get("type") == "image":
            with open(out, "wb") as f:
                f.write(base64.b64decode(block["data"]))
            print(f"[image saved to {out}]")
        elif block.get("type") == "text":
            print(block["text"])
    if result.get("isError"):
        print("(isError)", file=sys.stderr)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("tool", nargs="?")
    ap.add_argument("args", nargs="?", default="{}")
    ap.add_argument("--port", type=int, default=int(os.environ.get("HW_MCP_PORT", "8768")))
    ap.add_argument("--token", default=os.environ.get("HW_MCP_TOKEN"))
    ap.add_argument("--out")
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--script")
    ap.add_argument("--keep", action="store_true", help="do not end the session at the end (an agent gateway keeps the player)")
    a = ap.parse_args()
    c = Client(a.port, a.token)
    try:
        run(c, a, ap)
    finally:
        if not a.keep:
            c.close()


def run(c, a, ap):
    if a.list:
        for t in c.tools():
            print(f"{t['name']}: {t['description'][:110]}")
        return
    if a.script:
        steps = json.load(open(a.script))
        for i, step in enumerate(steps):
            tool, args = step[0], (step[1] if len(step) > 1 else {})
            out = step[2] if len(step) > 2 else f"step{i:02d}_{tool}.png"
            print(f"--- {tool} {json.dumps(args)}")
            show(c.call(tool, args), out)
        return
    if not a.tool:
        ap.error("tool name required")
    show(c.call(a.tool, json.loads(a.args)), a.out or f"{a.tool}.png")


if __name__ == "__main__":
    main()
