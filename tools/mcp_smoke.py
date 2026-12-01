#!/usr/bin/env python3
"""An end-to-end play session over MCP (tools/ci.sh --render): starts the game with --mcp on a free port and a memory
save, then walks, talks, builds (a template, a room, furniture, undo), rides a horse, changes the time and saves,
checking each result and keeping screenshots.   DISPLAY=:0 tools/mcp_smoke.py --out /tmp/smoke
"""
import argparse
import os
import socket
import subprocess
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mcp_call import Client, show  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
failures = []


def check(ok, what):
    print(("ok   " if ok else "FAIL ") + what, flush=True)
    if not ok:
        failures.append(what)


def free_port():
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    p = s.getsockname()[1]
    s.close()
    return p


def text(result):
    import json
    for b in result.get("content", []):
        if b.get("type") == "text":
            try:
                return json.loads(b["text"])
            except Exception:
                return b["text"]
    return None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="/tmp/hearthwick_smoke")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    port = free_port()
    log = open(os.path.join(a.out, "game.log"), "w")
    game = subprocess.Popen([os.path.join(ROOT, "tools/run.sh"), "--", f"--mcp={port}", f"--save={os.path.join(a.out, 'save.json')}", "--new", "--look-seed=11", "--hour=10"],
                            stdout=log, stderr=subprocess.STDOUT, cwd=ROOT)
    try:
        c = None
        for _ in range(120):
            try:
                c = Client(port)
                break
            except Exception:
                time.sleep(0.5)
        check(c is not None, "the MCP server answers")
        if c is None:
            return
        names = [t["name"] for t in c.tools()]
        check(len(names) > 30 and "build_room" in names and "horse_mount" in names, f"{len(names)} tools including building and horses")

        def call(tool, args=None, shot=None):
            r = c.call(tool, args or {})
            if shot:
                show(r, os.path.join(a.out, shot))
            return r

        s = text(call("game_state"))
        check(s["mode"] == "Play", "a new game is being played")
        start = s["player"]["position"]
        call("get_screenshot", {"max_width": 1280}, "01_start.png")

        r = text(call("input_hold", {"actions": ["move_forward"], "seconds": 1.5}))
        moved = ((r["position"][0] - start[0]) ** 2 + (r["position"][2] - start[2]) ** 2) ** 0.5
        check(moved > 3, f"walking forward moves the player ({moved:.1f} m)")

        lots = text(call("lot_list"))["lots"]
        check(len(lots) >= 10, f"{len(lots)} lots")
        built = [l for l in lots if l["rooms"]]
        check(len(built) >= 4, f"the village starts with houses ({len(built)})")

        call("player_teleport", {"lot": "brookside"})
        s = text(call("game_state"))
        check(s["focus"] is not None and "Brookside" in s["focus"], f"the lot sign is in reach ({s['focus']})")
        call("input_tap", {"actions": ["interact"]})
        s = text(call("game_state"))
        check(s["mode"] == "Build", "pressing E at the sign opens build mode")
        r = text(call("build_template", {"lot": "brookside", "template": "cottage"}))
        check(len(r["lot"]["rooms"]) >= 2 and r["lot"]["props"] > 5, "a cottage template builds rooms and furniture")
        call("get_screenshot", {"max_width": 1280}, "02_build_cottage.png")
        call("build_clear", {"lot": "brookside"})
        r = text(call("build_room", {"lot": "brookside", "rect": {"x": 3, "z": 3, "w": 6, "d": 5}, "type": "bedroom", "furnish": True}))
        check(r["lot"]["doors"] >= 1 and r["lot"]["windows"] >= 1 and r["lot"]["props"] >= 3, "a drawn room gets a door, windows and furniture")
        rid = r["result"]
        r = text(call("build_room", {"lot": "brookside", "rect": {"x": 3, "z": 3, "w": 6, "d": 5}, "level": 1, "type": "study"}))
        check(r["lot"]["top_level"] == 1, "an upper floor")
        r = c.call("build_prop", {"lot": "brookside", "id": "well", "x": 11, "z": 1})
        check(not r.get("isError"), "a well in the garden")
        r = text(call("build_undo", {"lot": "brookside"}))
        check(r["done"], "undo")
        call("build_roof", {"lot": "brookside", "shape": "hip", "material": "slate", "color": 2})
        call("camera_focus", {"lot": "brookside", "yaw_deg": 30, "pitch_deg": 40})
        call("get_screenshot", {"max_width": 1280, "hide_ui": True}, "03_build_room.png")
        call("build_exit")
        check(text(call("game_state"))["mode"] == "Play", "leaving build mode")
        call("camera_set", {"follow": True})

        horses = text(call("horse_list"))["horses"]
        check(len(horses) >= 5, f"{len(horses)} horses")
        call("player_teleport", {"point": [70, 0], "facing_deg": -90})   # on the King's Road, facing east
        call("horse_mount", {"id": "clover"})
        s = text(call("game_state"))
        check(s["player"]["riding"] is not None, "riding Clover")
        p0 = s["player"]["position"]
        r = text(call("input_hold", {"actions": ["move_forward", "sprint"], "seconds": 3}))
        gal = ((r["position"][0] - p0[0]) ** 2 + (r["position"][2] - p0[2]) ** 2) ** 0.5
        check(gal > 12, f"galloping covers ground ({gal:.1f} m)")
        call("get_screenshot", {"max_width": 1280}, "04_riding.png")
        call("horse_mount", {"dismount": True})
        check(text(call("game_state"))["player"]["riding"] is None, "dismounting")

        # a pen on an empty lot, and a sheep led into it on a rope
        r = text(call("build_fence", {"lot": "sunny", "rect": {"x": 3, "z": 3, "w": 6, "d": 5}}))
        check(r["lot"]["pens"] == 1 and r["lot"]["fences"] == 22, "fencing a rectangle makes a pen")
        call("build_fence", {"lot": "sunny", "x": 5, "z": 3, "kind": "gate"})
        g = text(call("gate_set", {"lot": "sunny", "x": 5, "z": 3, "open": True}))
        check(g["open"], "the gate opens")
        call("player_teleport", {"point": [g["at"][0], g["at"][2] - 6], "facing_deg": 180})
        call("camera_set", {"follow": True, "yaw_deg": 180})
        r = text(call("animal_lead", {"kind": "sheep", "fetch": True}))
        check(len(r["leading"]) == 1, "a sheep on a rope")
        call("input_hold", {"actions": ["move_forward"], "seconds": 1.7})
        call("wait", {"seconds": 1.5})
        call("get_screenshot", {"max_width": 1280}, "04b_leading.png")
        r = text(call("animal_lead", {"release": True}))
        check(len(r["moved"]) == 1 and r["moved"][0]["pen"] == "sunny", f"taken off the rope in the pen, the sheep stays there ({r['moved']})")
        call("gate_set", {"lot": "sunny", "x": 5, "z": 3, "open": False})
        call("build_clear", {"lot": "sunny"})
        call("wait", {"seconds": 1})
        h = text(call("herd_state"))
        check(h["moved"][0]["pen"] is None and not h["pens"], "without its fence the sheep is loose")
        call("camera_set", {"follow": True, "yaw_deg": 0})

        call("player_teleport", {"point": [6, -4], "facing_deg": 0})
        call("time_set", {"hour": 21.5, "frozen": True})
        call("camera_set", {"yaw_deg": 200, "pitch_deg": 18, "distance": 9})
        call("get_screenshot", {"max_width": 1280}, "05_night.png")
        call("time_set", {"hour": 10, "frozen": False})

        save = os.path.join(a.out, "save.json")
        if os.path.exists(save):
            os.remove(save)
        r = call("game_save")
        import json as _json
        ok = os.path.exists(save) and _json.load(open(save)).get("game") == "Hearthwick"
        check(not r.get("isError") and ok, "saving writes a save file")
        r = c.call("player_appearance", {"set": {"hair": "braid", "hat": "strawhat"}})
        check(text(r)["hair"] == "braid", "changing the look")
    except Exception as e:
        check(False, f"exception: {e}")
    finally:
        game.terminate()
        try:
            game.wait(10)
        except Exception:
            game.kill()
        log.close()
    print("[smoke] " + ("ALL PASSED" if not failures else f"{len(failures)} FAILED"))
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
