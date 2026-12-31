#!/usr/bin/env python3
"""An end-to-end play session over MCP (tools/ci.sh --render): starts the game with --mcp on a free port and a memory
save, then walks, talks, builds (a template, a room, furniture, undo), rides a horse, tames a dog, changes the time and saves,
checking each result and keeping screenshots.   DISPLAY=:0 tools/mcp_smoke.py --out /tmp/smoke
"""
import argparse
import math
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

        page = text(call("lot_list"))
        lots, near = list(page["lots"]), [l["distance"] for l in page["lots"]]
        check(len(lots) == 12 and near == sorted(near), f"the lots come a page at a time, nearest first ({near[0]} to {near[-1]} m)")
        while page.get("next"):
            page = text(call("lot_list", page["next"]))
            lots += page["lots"]
        check(len(lots) == page["total"] == len({l["id"] for l in lots}), f"page by page they are all there, each once ({len(lots)} lots)")
        free = text(call("lot_list", {"empty": True, "limit": 200}))["lots"]
        check({l["id"] for l in free} == {l["id"] for l in lots if not l["rooms"]}, f"the empty ones can be asked for ({len(free)})")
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

        # a wild dog, tamed (as E in front of it): it comes along, and waits outside the house the player goes into
        d = text(call("dog_tame", {"fetch": True}))
        check(d["tamed"] and d["owner_here"], f"taming a wild dog ({d['name']})")
        lot = next(x for x in text(call("lot_list", {"name": "rosehip"}))["lots"] if x["id"] == "rosehip")
        # (Rosehip Cottage faces south; its front door is on tile 4 of the wall on grid line 3)
        door = (lot["center"][0] + lot["w"] * 0.75 - 6.75, lot["center"][2] + lot["d"] * 0.75 - 4.5)
        call("player_teleport", {"point": [door[0], door[1] + 7], "facing_deg": 0})
        call("wait", {"seconds": 5})
        d = text(call("dog_list", {"tamed": True}))["nearest"][0]
        check(d["distance"] < 4, f"the dog comes along ({d['distance']} m behind after a teleport)")
        call("input_hold", {"actions": ["move_forward"], "seconds": 1.8})
        call("wait", {"seconds": 2})
        dl = text(call("dog_list", {"tamed": True}))
        d = dl["nearest"][0]
        check(dl["player_indoors"] and d["waiting_outside"] and not d["in_a_room"] and d["pose"] == "Sit", f"indoors, the dog sits down outside the door ({d['distance']} m away)")
        call("get_screenshot", {"max_width": 1280}, "04c_dog_waits.png")
        call("camera_set", {"follow": True, "yaw_deg": 180})
        call("input_hold", {"actions": ["move_forward"], "seconds": 2.2})
        call("wait", {"seconds": 2})
        d = text(call("dog_list", {"tamed": True}))["nearest"][0]
        check(not d["waiting_outside"] and d["distance"] < 4, f"and comes along again when the player comes out ({d['distance']} m)")
        call("camera_set", {"follow": True, "yaw_deg": 0})

        # fishing in the duck pond: cast, pull when the float goes under, the catch goes in the journal and the fish goes back
        def fishing_until(phase, tries=150):
            for _ in range(tries):
                f = text(call("game_state"))["fishing"]
                if f["phase"] == phase:
                    return f
                time.sleep(0.1)
            return text(call("game_state"))["fishing"]

        r = text(call("fish_cast", {"x": -22, "z": 53, "quick": True}))
        check(r["phase"] == "cast", "casting a line into the duck pond")
        f = fishing_until("bite")
        check(f["phase"] == "bite" and f["prompt"] == "PULL!", f"a fish takes the float under ({f['phase']}, {f['last']})")
        call("fish_pull")
        f = fishing_until("show")
        check(f["phase"] == "show" and f["caught"]["species"] == "goldfish", f"pulling in time lands it ({f.get('caught')})")
        call("wait", {"seconds": 1.2})
        call("get_screenshot", {"max_width": 1280}, "04d_catch.png")
        call("fish_pull")
        f = fishing_until("none")
        check(f["phase"] == "none" and f["last"] == "let go" and f["catches"] == 1, "and it goes back in the water")
        j = text(call("journal_get"))
        fish = {e["id"]: e for e in j["fish_entries"]}
        deeds = [e["id"] for e in j["deed_entries"]]
        check("goldfish" in fish and fish["goldfish"]["count"] == 1 and "first_catch" in deeds, f"the catch is in the journal ({list(fish)}, deeds {deeds})")
        animals = [e["id"] for e in j["animal_entries"]]
        check("sheep" in animals and "horse" in animals and j["dogs"] == 1 and "dog_friend" in deeds and "herder" in deeds and "rider" in deeds,
              f"so are the sheep that was led, the horse that was ridden and the dog that was tamed ({animals}, {j['dogs']} dog, deeds {deeds})")
        call("journal_open", {"section": "fish"})
        call("wait", {"seconds": 3})
        call("get_screenshot", {"max_width": 1280}, "04e_journal.png")
        check(text(call("journal_open", {"open": False}))["unseen"] < j["unseen"], "reading the journal's page marks its new entries as seen")

        # the two castles are as solid as they look, their gates above all (World/WallsCheck.cs)
        for castle in ("hold", "nereids"):
            r = text(call(castle, {"check": 12000}))
            w = r["check"]
            check(w["rays"] > 8000 and w["holes"] < w["rays"] / 500 and w["walls"] < w["rays"] / 250,
                  f"{r['name']}: what one sees is what one bumps into ({w['holes']} of {w['rays']} rays find a hole, {w['walls']} an invisible wall; {w['worst_holes'][:3]})")
            call(castle, {"go": "gate"})
            call("input_hold", {"actions": ["move_forward", "sprint"], "seconds": 4})
            g = text(call(castle))
            yaw = math.radians(g["yaw_facing_gate"])
            into = -math.sin(yaw) * (g["position"][0] - g["at"][0]) - math.cos(yaw) * (g["position"][2] - g["at"][1])
            check(-1 < into < 3.2, f"{r['name']}'s gate holds ({into:.1f} m past its threshold after running at it)")

        # the dwarves' city behind Emberhold's gate: knocking opens it, one walks in, carves a home, furnishes it and becomes a dwarf
        call("hold", {"go": "gate"})
        call("hold", {"knock": True})
        for _ in range(30):
            if text(call("hold"))["gate"] == "open":
                break
            call("wait", {"seconds": 1})
        call("input_hold", {"actions": ["move_forward", "sprint"], "seconds": 3})
        h = text(call("halls"))
        check(h["gate"] != "shut" and h["in"] and h["where"] in ("passage", "round hall"), f"a knock opens Emberhold's gate and one walks in ({h['gate']}, {h['where']})")
        h = text(call("halls", {"go": "plaza"}))
        check(h["built"] and h["homes"] >= 20 and h["asleep"] == 0 and h["position"][1] < 0, f"the city lies under the mountain with {h['homes']} homes of the dwarves")
        # (the ceiling is not solid: nobody gets up there)
        w = text(call("halls", {"check": 4000}))["check"]
        check(w["rays"] > 3000 and w["holes"] < w["rays"] / 100, f"its rock and streets are solid ({w['holes']} of {w['rays']} rays find a hole; {w['worst_holes'][:3]})")
        lot = text(call("plot_create", {"halls": {"side": 1, "terrace": 1, "along": 1, "tiles": 6, "deep": 6}}))
        r = call("plot_create", {"halls": {"side": 1, "terrace": 1, "along": 3, "tiles": 6, "deep": 6}})
        check(lot.get("halls") and r.get("isError"), f"rock is carved out, and not twice ({lot.get('name')})")
        call("build_furnish", {"lot": lot["id"]})
        call("resident_add", {"lot": lot["id"]})
        furnished = text(call("lot_get", {"lot": lot["id"]}))
        n = furnished["props"] if isinstance(furnished["props"], int) else len(furnished["props"])
        check(n > 4, f"it furnishes itself ({n} pieces)")
        call("player_teleport", {"lot": lot["id"]})
        call("wait", {"seconds": 2})
        call("get_screenshot", {"max_width": 1280}, "04f_halls.png")
        dwarf = next(d for d in text(call("resident_list"))["residents"] if d["lot"].startswith("halls_"))
        call("become", {"name": dwarf["name"], "teleport": True})
        call("wait", {"seconds": 5})
        me = text(call("player_appearance", {"set": {}}))
        check(me["name"] == dwarf["name"] and str(me.get("kin")).startswith("dwarf"), f"swapping makes one a dwarf ({me['name']}, {me.get('kin')})")

        # the mine under the city: no pickaxe, no ride; Tinna gives one, the lift goes down, and gems come out of the rock
        m = text(call("mine_state", {"go": "cage"}))
        r = call("mine_lift")
        check(m["pickaxe"] is False and r.get("isError"), "the lift takes nobody down without a pickaxe")
        call("mine_state", {"go": "smith"})
        call("wait", {"seconds": 1})
        call("input_tap", {"actions": ["interact"]})
        call("wait", {"seconds": 3})
        check(text(call("mine_state"))["pickaxe"], "the toolsmith gives a pickaxe")
        call("mine_lift", {"go": True})
        m = text(call("mine_state", {"within": 40}))
        check(m["where"] in ("mine", "the mine", "the mine's station", "station") or m["in_the_city"][1] < -20, f"the lift goes down to the mine ({m['where']}, {m['in_the_city'][1]} m)")
        # (walked into, not put into: the threshold is the shaft's)
        call("mine_state", {"go": "station"})
        call("camera_set", {"follow": True, "yaw_deg": 180})
        call("input_hold", {"actions": ["move_forward"], "seconds": 1})
        r = call("mine_lift", {"wait": True})
        m = text(call("mine_state"))
        check(not r.get("isError") and m["in_the_city"][1] > -2, f"one walks back into the cage and rides up ({m['in_the_city']})")
        call("mine_lift", {"go": True})
        call("mine_state", {"go": "gallery"})
        gone = text(call("mine_state"))["blocks_gone"]
        r = call("mine_dig", {"gem": "any", "go": True})
        m = text(call("mine_state"))
        mined = [i for i in text(call("bag_list"))["items"] if i["id"] in ("garnet", "rose_quartz", "amethyst", "topaz", "emerald", "sapphire", "ruby", "diamond", "ember_opal")]
        check(not r.get("isError") and m["blocks_gone"] > gone and mined, f"a gem is dug out of the rock ({m['blocks_gone'] - gone} blocks, {[i['id'] for i in mined]})")
        call("get_screenshot", {"max_width": 1280}, "04g_mine.png")
        # floors stay; the rails come along in a tunnel, and the cart takes one back to the lift, and to the tunnel again
        r = call("mine_dig", {"block": [24, 9, 13]})
        check(r.get("isError"), "nobody digs down through a floor")
        call("mine_dig", {"block": [24, 11, 13], "go": True})
        call("mine_dig", {"ahead": 5})
        dug = text(call("mine_state"))["in_the_city"]
        call("input_tap", {"actions": ["skip"]})
        call("input_hold", {"actions": ["walk"], "seconds": 1.2})
        m = text(call("mine_state"))
        check(m["cart"] == "to the lift", f"the cart takes one along ({m['cart']})")
        call("get_screenshot", {"max_width": 1280}, "04g_cart.png")
        for _ in range(12):
            call("input_hold", {"actions": ["walk"], "seconds": 1})
            m = text(call("mine_state"))
            if not m["cart"]:
                break
        at = m["in_the_city"]
        check(not m["cart"] and at[2] < 1 and abs(at[0] + 30) < 1, f"... to the lift ({at})")
        call("input_tap", {"actions": ["skip"]})
        for _ in range(14):
            call("input_hold", {"actions": ["walk"], "seconds": 1})
            m = text(call("mine_state"))
            if not m["cart"]:
                break
        at = m["in_the_city"]
        check(not m["cart"] and abs(at[0] - dug[0]) + abs(at[2] - dug[2]) < 3, f"... and back to the tunnel ({at}, dug at {dug})")
        # the map opens on a plan of the mine there, with tabs for the streets over it and the valley
        call("input_tap", {"actions": ["map"]})
        time.sleep(1)
        ui = str(text(call("ui_list")))
        r = call("ui_click", {"text": "Lower street"})
        time.sleep(1)
        call("get_screenshot", {"max_width": 1280}, "04h_halls_map.png")
        call("input_tap", {"actions": ["cancel"]})
        time.sleep(0.3)
        shut = str(text(call("ui_list")))
        check("Upper street" in ui and "The valley" in ui and not r.get("isError") and "Upper street" not in shut, "the map shows the dwarves' city, a page a street")
        # at six the bell rings, and half a minute later whoever is below is brought up and the rock is whole again
        call("time_set", {"hour": 23.995, "frozen": False, "time_scale": 4})
        time.sleep(1.5)
        call("time_set", {"hour": 6.05})
        rung = went = None
        for _ in range(60):
            m = text(call("mine_state"))
            rung = rung or m.get("closing_in") is not None
            if m["blocks_gone"] == 0 and not m["in"]:
                went = m
                break
            time.sleep(0.4)
        call("time_set", {"time_scale": 1})
        check(rung and went and went["in_the_city"][1] > -1, "the bell rings at six: the player is brought up, the rock closes")
        t = text(call("trader_list"))
        check("Kaupi" in str(t), "Kaupi buys in the city what grows above it")

        # cooking: a herb from the shop and something to eat, at a fire; the dish makes one faster on foot
        def ran():   # (the best of two ways: something may stand in one)
            best = 0
            for yaw in (90, 270):
                call("player_teleport", {"point": [-150, 130], "facing_deg": yaw})
                call("camera_set", {"yaw_deg": yaw, "follow": True})
                call("wait", {"seconds": 0.5})
                p = text(call("game_state"))["player"]["position"]
                q = text(call("input_hold", {"actions": ["move_forward", "sprint"], "seconds": 2}))["position"]
                best = max(best, ((q[0] - p[0]) ** 2 + (q[2] - p[2]) ** 2) ** 0.5)
            return best
        plain = ran()
        call("bag_put", {"id": "cabbage", "coins": 100})
        call("shop_open", {"shop": "Hearthwick", "go": True, "open": False})
        r = call("shop_buy", {"item": "hares_mint"})
        check(not r.get("isError"), "the shop in Hearthwick sells hare's mint")
        # a bigger bag: the next one up only, and more goes in
        call("bag_put", {"id": "cabbage", "coins": 600})
        check(call("shop_buy", {"item": "bag_rucksack"}).get("isError"), "the shop sells the next bag up, no other")
        had = text(call("bag_list"))
        r = text(call("shop_buy", {"item": "bag_knapsack"}))
        full = text(call("bag_put", {"id": "beans", "count": 40}))
        check(r["spent"] == 600 and r["coins"] == had["coins"] - 600 and r["bag"] == "Canvas knapsack" and full["moved"] == 18,
              f"a canvas knapsack for 600 coins holds 18 beans where 12 went in ({r}, {full['moved']})")
        call("bag_put", {"id": "beans", "count": 18, "take": True})
        for item in ("apple", "cockle"):
            call("bag_put", {"id": item, "count": 1})
        r = text(call("cook", {"go": True, "herb": "hares_mint", "with": ["cabbage", "apple", "cockle"]}, "04h_cooking.png"))
        made = {m["id"]: m["in_bag"] for m in r.get("meals", [])}
        check(made.get("meal_hares_mint_feast") == 3, f"a herb and three sorts of food make three helpings of a feast ({made})")
        r = text(call("meal_eat", {"item": "meal_hares_mint_feast"}))
        check(any(b["boost"] == "walk" and b["stars"] == 3 for b in r["boosts"]), f"eating it does something ({r['boosts']})")
        call("wait", {"seconds": 4})
        fed = ran()
        check(fed > plain * 1.15, f"quick feet: {plain:.1f} m in two seconds, {fed:.1f} m after eating")

        # spring water: a bottle from the shop, filled where a river rises, by day and under the northern lights; in a dish it does a star or two more
        call("shop_open", {"shop": "Hearthwick", "go": True, "open": False})
        check(not call("shop_buy", {"item": "glass_bottle", "count": 2}).get("isError"), "the shop sells glass bottles")
        call("time_set", {"hour": 11})
        r = text(call("spring_fill", {"go": True, "count": 1}))
        check(r["spring_water"] == 1 and r["glass_bottles"] == 1, f"a bottle of spring water ({r})")
        call("time_set", {"hour": 23})
        call("sky_debug", {"aurora": 1})
        r = text(call("spring_fill", {"count": 1}, "04h_spring.png"))
        check(r["star_water"] == 1 and r["glass_bottles"] == 0, f"star-touched under the northern lights ({r})")
        check(call("spring_fill", {}).get("isError"), "no bottle, no water")
        call("sky_debug", {"aurora": -1})
        call("time_set", {"hour": 11})
        call("bag_put", {"id": "hares_mint", "count": 2})
        call("bag_put", {"id": "cabbage", "count": 2})
        call("cook", {"go": True, "herb": "hares_mint", "with": ["cabbage"], "water": "spring_water"})
        r = text(call("cook", {"herb": "hares_mint", "with": ["cabbage"], "water": "star_water"}))
        made = {m["id"]: m["stars"] for m in r.get("meals", [])}
        check(made.get("meal_hares_mint_soup_spring") == 2 and made.get("meal_hares_mint_soup_starlight") == 3, f"spring water a star more, star-touched two ({made})")
        check(text(call("game_state"))["springs"]["glass_bottles"] == 2, "the empty bottles come back")

        # building together: a tower begins as a scaffold and is finished once it is paid for; the fireworks go up at nine
        call("bag_put", {"id": "cabbage", "coins": 60000})
        call("player_teleport", {"point": [40, -60]})
        r = text(call("project_found", {"kind": "clock_tower", "x": 40, "z": -80}))
        check(isinstance(r, dict) and r["project"]["paid"] == 500 and r["project"]["next"], f"the first stone of a clock tower ({r})")
        check(call("project_give", {"coins": 10}).get("isError"), "one gives at the board, not from afar")
        r = text(call("project_give", {"coins": 15500, "go": True}))["project"]
        tower = r["project"]
        ladders = lambda: [l for l in text(call("ladder_list"))["ladders"] if l["name"].startswith(tower)]
        call("project_view", {"project": tower, "share": 0.4, "now": True})
        check(r["paid"] == 16000 and not r["finished"] and len(ladders()) == 3, f"part of the money: three lifts of scaffold ({len(ladders())})")
        call("project_view", {"project": tower, "go": "side"}, "04i_tower_scaffold.png")
        call("get_screenshot", {"max_width": 1280}, "04i_tower_scaffold.png")
        call("project_view", {"project": tower, "share": 0.9})
        r = text(call("project_give", {"coins": 100000, "go": True}))
        check(r["project"]["finished"] and r["project"]["paid"] == 40000, "the last coins finish it, and it takes no more than it needs")
        call("project_view", {"project": tower, "share": 1, "now": True})
        check([l["name"] for l in ladders()] == [tower + ":climb"], "the scaffold is gone, a ladder goes up to the gallery")
        call("project_view", {"project": tower, "go": "gallery"})
        r = text(call("game_state"))["player"]["position"]
        check(r[1] > 14, f"one stands on its gallery ({r[1]:.1f} m)")
        # Hearthwick's own wall: no place to pick, the masons find the line; it goes up part by part, and one walks on top of it
        call("bag_put", {"id": "cabbage", "coins": 9000})
        call("player_teleport", {"point": [300, 300]})
        check(call("project_found", {"kind": "town_wall"}).get("isError"), "a town's own project is begun in that town")
        call("player_teleport", {"point": [2, 14]})
        r = text(call("project_found", {"kind": "town_wall"}))
        check(isinstance(r, dict) and r["project"]["paid"] == 1000 and len(r["project"]["boards"]) >= 3, f"the first stone of the town wall ({str(r)[:200]})")
        wall = r["project"]["project"]
        r = text(call("project_give", {"project": wall, "coins": 6000, "go": True}))["project"]
        check(int(r["steps"].split()[0]) > 8 and r["next_milestone"], f"with every bit more of it stands ({r['steps']})")
        r = text(call("project_view", {"project": wall, "share": 1, "now": True, "go": "walk", "part": "wall0"}))
        here = text(call("game_state"))["player"]["position"]
        check(r["finished"] and here[1] > r["walk"][0][1] - 0.8, f"one stands on its walk ({here[1]:.1f} m)")
        call("get_screenshot", {"max_width": 1280}, "04i_town_wall.png")
        call("player_teleport", {"point": [-75, 104]})
        call("bag_put", {"id": "cabbage", "coins": 2000})
        r = text(call("project_found", {"kind": "fireworks", "x": -80, "z": 62, "check": True}))
        check(not r["can_stand_there"] and "wall" in r["why_not"], f"nothing is put down on the wall's line ({r['why_not']})")
        r = call("project_found", {"kind": "fireworks", "x": -75, "z": 90})
        check(not r.get("isError"), f"beside the wall there is room ({str(text(r))[:120]})")
        call("project_give", {"coins": 900, "project": "fireworks", "go": True})
        r = text(call("project_tonight", {"project": "fireworks"}))
        check(r["fireworks"] == "this evening at nine", f"the fireworks are called for this evening ({r.get('fireworks')})")
        call("time_set", {"hour": 20.98})
        call("wait", {"seconds": 5})
        r = next(p for p in text(call("project_list"))["projects"] if p["kind"] == "fireworks")
        check(r["paid"] == 0 and r["fireworks"].startswith("going up now"), f"at nine they go up, and the pot is empty ({r['fireworks']})")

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
        book = os.path.join(a.out, "save.journal.json")
        check(os.path.exists(book) and "goldfish" in open(book).read(), "the journal is kept in a file of its own next to it")
        # stuck: behind Emberhold's walls one is held up without a floor; pushing on gets one out, and respawn wakes one up in town
        call("player_teleport", {"point": [-844.71, 53.45, -840.75]})
        time.sleep(1)
        held = text(call("climb_state"))["wedged"]
        for _ in range(8):
            call("input_hold", {"actions": ["move_forward"], "seconds": 1})
            st = text(call("climb_state"))
            if st["on_floor"] or st["on_cliff"]:
                break
        check(held and (st["on_floor"] or st["on_cliff"]), "wedged behind a castle's wall, pushing on gets one out")
        # the castle's walls are hollow: who is inside one gets out by pushing, and a whistle fetches a horse out of one
        call("player_teleport", {"point": [-755, -874]})
        call("horse_mount", {"id": "clover"})
        call("horse_mount", {"dismount": True})
        time.sleep(1)
        shut = text(call("climb_state"))["wedged"]
        for _ in range(10):
            call("input_hold", {"actions": ["move_forward"], "seconds": 1})
            st = text(call("climb_state"))
            if not st["wedged"]:
                break
        check(shut and not st["wedged"], "shut in within a castle's wall, pushing on gets one out")
        call("horse_whistle")
        time.sleep(0.5)
        h = next(x for x in text(call("horse_list"))["horses"] if x["id"] == "clover")["position"]
        call("player_teleport", {"point": h})
        time.sleep(1)
        check(not text(call("climb_state"))["wedged"], "a whistle fetches a horse out of a wall")
        s = text(call("respawn"))
        check(bool(s and s.get("woke_up_in")) and text(call("climb_state"))["on_floor"], f"respawn wakes one up in the nearest town ({s and s.get('woke_up_in')})")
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
