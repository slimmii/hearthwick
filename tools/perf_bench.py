#!/usr/bin/env python3
"""The performance bench (docs/perf-plan.md): the same views measured the same way, so two builds can be compared.

    tools/perf_bench.py [--label NAME] [--port 8771]   # drive a running session through the views
    tools/perf_bench.py --compare baseline NAME        # two runs side by side
    tools/perf_bench.py --server [--label NAME]        # an idle dedicated host's main thread, ms per frame

The views mode starts nothing itself: start a session first, e.g.
    DEV_NAME=perf0 MCP_PORT=8771 tools/dev.sh start --new --save=memory --hour=10 --freeze-time
and give it about 50 s (the lots keep rebuilding after the world is up). Then for each view it teleports the player,
turns the camera, sets the hour (10, frozen; one view at 23), waits, takes world_perf over 300 frames with vsync off
and a screenshot without the UI. It writes dist/perf/<label>/bench.json and dist/perf/<label>/<view>.png, prints a
table and puts vsync back on. Frame times depend on what else runs on the machine (other games share the CPU and the
GPU): compare runs made alone, and trust draw calls, primitives, KB allocated and the GC counts while others run.

--server starts a headless dedicated copy of the game on port 7791 with a copy of dist/server/world.json (in
dist/perf/server/), waits until it is open, reads its main thread's user + system time from /proc over 10 s, prints
ms per frame at its frame rate (30 fps) and stops it again by its PID. It never touches the real server.

Profiling further (the tools are kept in dist/perf/, outside git):
  - a CPU sampling profile: dotnet-trace collect -p <pid> --format speedscope --duration 00:00:20, then
    python3 dist/perf/speedscope_top.py trace.speedscope.json [thread] prints the top frames, inclusive and self;
  - an allocation profile: dotnet-trace collect -p <pid> --profile gc-verbose --duration 00:00:20, then the analyser in
    dist/perf/alloc/ (rename Program.cs.txt and alloc.csproj.txt to .cs / .csproj in a folder outside this repo,
    since the game compiles every .cs under it, and dotnet run -- trace.nettrace) groups what is allocated by caller.
"""
import argparse
import base64
import json
import os
import shutil
import signal
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools"))
from mcp_call import Client  # noqa: E402

FRAMES = 300
SETTLE = 2.0   # seconds after a teleport before measuring (the camera and the streaming of what is near settle)

# name, x, z, camera yaw (degrees), hour. Spawn is WorldLayout.Spawn (2.5, 4.5), where a new game starts: at (0, 0) the
# player stands against a prop of the plaza and the camera is pulled in behind their head.
VIEWS = [
    ("spawn", 2.5, 4.5, 0, 10),
    ("spawn_south", 2.5, 4.5, 180, 10),
    ("spawn_night", 2.5, 4.5, 0, 23),
    ("crowcross", 75, -560, 0, 10),
    ("north_woods", -150, -640, 0, 10),
    ("mountain_foot", 0, -900, 0, 10),
    ("mountain_foot_south", 0, -900, 180, 10),
    ("west_range", -770, 150, 90, 10),
    ("shore", 0, 700, 0, 10),
]


def result(r):
    """A tool's answer: its structured content, or the first text block as JSON."""
    if r.get("isError"):
        raise RuntimeError(json.dumps(r.get("content")))
    if r.get("structuredContent") is not None:
        return r["structuredContent"]
    for b in r.get("content", []):
        if b.get("type") == "text":
            try:
                return json.loads(b["text"])
            except ValueError:
                return b["text"]
    return None


def save_image(r, path):
    for b in r.get("content", []):
        if b.get("type") == "image":
            with open(path, "wb") as f:
                f.write(base64.b64decode(b["data"]))
            return True
    return False


def line(name, p):
    ph = p.get("phases_ms", {})
    return (f"{name:20s} {p['frame_ms']:6.2f} {p['p50_ms']:6.2f} {p['p95_ms']:6.2f} {p['max_ms']:6.1f} "
            f"{ph.get('process', 0):6.2f} {ph.get('draw', 0):5.2f} {ph.get('rest', 0):5.2f} {p['gpu_ms']:5.2f} "
            f"{p['ticks_ms']:5.2f} {int(p['draw_calls']):5d} {p['primitives'] / 1e6:6.2f} {p['alloc_kb_per_frame']:6.1f} "
            f"{p['gc']['gen0']:3d}/{p['gc']['gen1']}/{p['gc']['gen2']} {len(p.get('slow_frames', [])):4d}")


HEADER = (f"{'view':20s} {'frame':>6s} {'p50':>6s} {'p95':>6s} {'max':>6s} {'proc':>6s} {'draw':>5s} {'rest':>5s} "
          f"{'gpu':>5s} {'ticks':>5s} {'calls':>5s} {'Mprim':>6s} {'KB/fr':>6s} {'gc':>7s} {'slow':>4s}")


def bench(label, port):
    out = os.path.join(ROOT, "dist", "perf", label)
    os.makedirs(out, exist_ok=True)
    c = Client(port)
    call = lambda tool, args=None: c.call(tool, args or {})
    state = result(call("game_state"))
    views = {}
    print(HEADER, flush=True)
    try:
        for name, x, z, yaw, hour in VIEWS:
            call("time_set", {"hour": hour, "frozen": True})
            call("player_teleport", {"point": [x, z]})
            call("camera_set", {"yaw_deg": yaw})
            time.sleep(SETTLE)
            p = result(call("world_perf", {"vsync": False, "frames": FRAMES}))
            p["view"] = {"x": x, "z": z, "yaw": yaw, "hour": hour}
            views[name] = p
            save_image(call("get_screenshot", {"hide_ui": True}), os.path.join(out, f"{name}.png"))
            print(line(name, p), flush=True)
    finally:
        call("world_perf", {"vsync": True, "frames": 1})
        call("time_set", {"hour": 10, "frozen": True})
    doc = {
        "label": label,
        "when": time.strftime("%Y-%m-%d %H:%M:%S"),
        "commit": subprocess.run(["git", "-C", ROOT, "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip(),
        "dirty": bool(subprocess.run(["git", "-C", ROOT, "status", "--porcelain", "--untracked-files=no"], capture_output=True, text=True).stdout.strip()),
        "frames": FRAMES,
        "others_running": others_running(),
        "game": {k: state.get(k) for k in ("version", "seed", "world_seed") if isinstance(state, dict) and k in state},
        "views": views,
    }
    with open(os.path.join(out, "bench.json"), "w") as f:
        json.dump(doc, f, indent=1)
    print(f"written to {out}/bench.json")
    if doc["others_running"] > 1:
        print(f"note: {doc['others_running']} Godot processes were running: frame times are shared with the others")


def others_running():
    """How many Godot processes run on this machine (this session counts as one)."""
    n = 0
    for pid in os.listdir("/proc"):
        if not pid.isdigit():
            continue
        try:
            with open(f"/proc/{pid}/comm") as f:
                if f.read().strip().startswith("godot"):
                    n += 1
        except OSError:
            pass
    return n


def load(label):
    with open(os.path.join(ROOT, "dist", "perf", label, "bench.json")) as f:
        return json.load(f)


def compare(a, b):
    A, B = load(a), load(b)
    keys = [("frame_ms", "frame"), ("p95_ms", "p95"), ("max_ms", "max"), ("process", "proc"), ("draw", "draw"),
            ("gpu_ms", "gpu"), ("ticks_ms", "ticks"), ("draw_calls", "calls"), ("primitives", "Mprim"),
            ("alloc_kb_per_frame", "KB/fr")]

    def get(p, k):
        if k in ("process", "draw"):
            return p.get("phases_ms", {}).get(k, 0)
        v = p.get(k, 0)
        return v / 1e6 if k == "primitives" else v

    print(f"{a} ({A.get('commit')}, {A.get('when')})  ->  {b} ({B.get('commit')}, {B.get('when')})")
    print(f"{'view':20s} " + " ".join(f"{h:>19s}" for _, h in keys))
    for name in A["views"]:
        if name not in B["views"]:
            continue
        pa, pb = A["views"][name], B["views"][name]
        cells = []
        for k, _ in keys:
            va, vb = get(pa, k), get(pb, k)
            pct = f"{(vb - va) / va * 100:+.0f}%" if va else ""
            fmt = "{:.0f}" if k == "draw_calls" else "{:.2f}"
            cells.append(f"{fmt.format(va):>6s}>{fmt.format(vb):>6s} {pct:>5s}")
        print(f"{name:20s} " + " ".join(f"{c:>19s}" for c in cells))


def cpu_ticks(pid):
    """The main thread's user + system time, in clock ticks."""
    with open(f"/proc/{pid}/task/{pid}/stat") as f:
        rest = f.read().rsplit(")", 1)[1].split()
    return int(rest[11]) + int(rest[12])   # utime, stime (fields 14 and 15)


def process_ticks(pid):
    with open(f"/proc/{pid}/stat") as f:
        rest = f.read().rsplit(")", 1)[1].split()
    return int(rest[11]) + int(rest[12])


def server(label, port=7791, seconds=10.0, fps=30):
    src = os.path.join(ROOT, "dist", "server", "world.json")
    work = os.path.join(ROOT, "dist", "perf", "server")
    os.makedirs(work, exist_ok=True)
    world = os.path.join(work, "world.json")
    shutil.copyfile(src, world)
    log_path = os.path.join(work, "server.log")
    env = dict(os.environ)
    env["PATH"] = os.path.expanduser("~/.dotnet") + ":" + env.get("PATH", "")
    env.setdefault("DOTNET_ROOT", os.path.expanduser("~/.dotnet"))
    game = env.get("GODOT", "godot-mono")
    with open(log_path, "w") as log:
        proc = subprocess.Popen([game, "--headless", "--path", ROOT, "--", "--dedicated", f"--world={world}", f"--port={port}"],
                                stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL, cwd=ROOT, start_new_session=True)
    try:
        t0 = time.time()
        while True:
            with open(log_path) as f:
                text = f.read()
            if "is open: players join" in text:
                break
            if "could not open" in text or proc.poll() is not None:
                print(text[-2000:])
                raise SystemExit("the server copy did not come up")
            if time.time() - t0 > 180:
                raise SystemExit("the server copy took over 3 minutes to come up")
            time.sleep(0.25)
        up = time.time() - t0
        time.sleep(15)   # the lots and the living world settle after it opens
        hz = os.sysconf("SC_CLK_TCK")
        m0, p0, w0 = cpu_ticks(proc.pid), process_ticks(proc.pid), time.time()
        time.sleep(seconds)
        m1, p1, w1 = cpu_ticks(proc.pid), process_ticks(proc.pid), time.time()
        wall = w1 - w0
        main_share = (m1 - m0) / hz / wall
        all_share = (p1 - p0) / hz / wall
        res = {
            "label": label,
            "when": time.strftime("%Y-%m-%d %H:%M:%S"),
            "up_after_s": round(up, 1),
            "seconds": round(wall, 1),
            "fps": fps,
            "main_thread_core": round(main_share, 3),
            "main_ms_per_frame": round(main_share * 1000 / fps, 2),
            "process_core": round(all_share, 3),
        }
        print(f"server: main thread {main_share * 100:.0f}% of a core = {res['main_ms_per_frame']:.1f} ms per frame at {fps} fps; "
              f"the whole process {all_share * 100:.0f}% (up after {up:.0f} s)")
        out = os.path.join(ROOT, "dist", "perf", label)
        os.makedirs(out, exist_ok=True)
        with open(os.path.join(out, "server.json"), "w") as f:
            json.dump(res, f, indent=1)
        print(f"written to {out}/server.json")
    finally:
        if proc.poll() is None:
            os.kill(proc.pid, signal.SIGTERM)
            try:
                proc.wait(15)
            except subprocess.TimeoutExpired:
                os.kill(proc.pid, signal.SIGKILL)
                proc.wait()


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--label", default="run", help="the run's name: dist/perf/<label>/")
    ap.add_argument("--port", type=int, default=8771, help="the session's MCP port (never 8767, the stream session)")
    ap.add_argument("--compare", nargs=2, metavar=("A", "B"), help="print two runs side by side")
    ap.add_argument("--server", action="store_true", help="measure an idle dedicated host's main thread")
    args = ap.parse_args()
    if args.compare:
        compare(*args.compare)
    elif args.server:
        server(args.label)
    else:
        if args.port == 8767:
            raise SystemExit("8767 is the stream session, which someone may be playing: use your own session")
        bench(args.label, args.port)


if __name__ == "__main__":
    main()
