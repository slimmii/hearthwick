#!/usr/bin/env python3
"""The AI players of the dedicated server, from a terminal (docs/agents.md). The server runs them itself (Scripts/Agents/CrewFeature.cs): each
thinks with the Claude Code installed on this computer and signed in to your Claude account, and has a body that the server starts. This only
writes down who is to play (dist/agents/crew.json, which the server reads again within a second) and reads what they are at.

    tools/agents.py start [N] [--names=Larkspur,Yarrow:opus] [--model=sonnet] [--brief="build a village together"] [--knows=Godric]
                              [--language=Dutch] [--language=Yarrow:French] [--say-max=100] [--for=2h] [--cap=0.8] [--budget=5] [--context=100000] [--pause=20] [--tell=Teasel:"..."]
    tools/agents.py stop [name...]
    tools/agents.py status
    tools/agents.py log [name] [-f]
    tools/agents.py tokens [name...] [--since=24h]
    tools/agents.py voice [--to=Teasel,Yarrow] ["Go and see what sleeps under the lake."]

They play only while a person is in the game, and go home a few minutes after the last one left (or has done nothing for twenty minutes): so
start says who comes along, not that they are there now. Who was started is there again the next time the server starts, until you stop them.
In your own game you choose them on a page of their own instead (F3).

--model is any model Claude Code knows (sonnet, opus, haiku, or a full id); name:model gives one player a model of its own.
Opus uses the subscription up faster than Sonnet. --knows names the players who know that they are AIs (you): with them the role never drops,
even when they ask. Anybody else who sincerely asks is told. --cap: they take a break once a window of the subscription (five hours, seven days)
is that used, and come back when it resets; where Claude is paid by use, --budget is the most they may cost, in dollars, for as long as the
server runs. --language: what they speak with people, in English words, all of them or (name:language) one; who plays already changes over at
once. --say-max: the most characters they say in one line of the chat (20 to 500; 0: no limit); what is longer they have to say again, shorter. --context: a conversation that grows past that many tokens starts afresh, with what they wrote in their notebook. What you do not
say stays as it was.

voice speaks to them as somebody unseen: only who it is meant for hears it (everybody who plays, without --to), they do not
know whose it is, and they are inclined to do as it says. It reaches a player at their next step, in the
middle of whatever they are at; nothing of it goes through the game. Their answers ("To the voice: ...") are printed. Without words it is
a conversation: a line typed is a line spoken, "Teasel: ..." to one of them.

tokens adds up what they used, by player, by hour and by tool, from tokens.jsonl. Every answer of the model
(a status step is one tool call; an answer can hold several) is a line there with what it read ("in" anew, "read" from the cache, "write" into the cache) and the tools it called;
every turn one with what it wrote ("out", of which "think") and what it would have cost at the API's list price ("cost", in
dollars; on a subscription nobody pays that), and how full the subscription's windows were. (What one answer wrote is not known
by itself, so a turn that was cut off by a stop has no "out".)

State and logs: dist/agents/<name>.{log,json}, tokens.jsonl (--dir: another crew's folder, as the server's --crew-dir; your own game's is
agents/crew in its user folder).
"""
import argparse
import fcntl
import json
import os
import re
import sys
import threading
import time
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
STATE = ROOT / "dist" / "agents"   # (--dir)
LEAST = 60000   # (--context)


def duration(text):
    """'90m', '2h', '1h30m', '45s' or plain seconds -> seconds."""
    if text is None:
        return None
    if re.fullmatch(r"\d+(\.\d+)?", text):
        return float(text)
    parts = re.findall(r"(\d+(?:\.\d+)?)([smhd])", text)
    if not parts or "".join(n + u for n, u in parts) != text:
        raise ValueError(f"not a duration: {text} (like 90m, 2h, 1h30m)")
    return sum(float(n) * {"s": 1, "m": 60, "h": 3600, "d": 86400}[u] for n, u in parts)


# What the voice has said to a player and they have not heard yet: a file each in dist/agents/voice/<name>/, taken away once heard.

def box(name):
    return STATE / "voice" / name


def unheard(name):
    return sorted(box(name).glob("*.txt"))


def speak(name, text):
    d = box(name)
    d.mkdir(parents=True, exist_ok=True)
    f = d / f"{time.time_ns()}.txt"
    tmp = f.with_suffix(".tmp")
    tmp.write_text(text)
    tmp.replace(f)


def pid_alive(pid):
    try:
        os.kill(pid, 0)
        return True
    except (ProcessLookupError, PermissionError):
        return False


def write_json(path, data):
    tmp = path.with_name(path.name + ".tmp")
    tmp.write_text(json.dumps(data, indent=2, ensure_ascii=False))
    tmp.replace(path)


def stand(name):
    """How a player stands, as the server wrote it down ({}: never played)."""
    try:
        return json.loads((STATE / f"{name}.json").read_text())
    except (OSError, ValueError):
        return {}


def running():
    """The names of those who have a runner in the server now (at home and stopped they have none)."""
    out = []
    for f in sorted(STATE.glob("*.json")):
        st = stand(f.stem)
        if f.stem != "crew" and "pid" in st and st.get("state") != "stopped" and pid_alive(st["pid"]):
            out.append(f.stem)
    return out


def served():
    """Whether a game has this crew now: it keeps crew.lock locked for as long as it runs."""
    try:
        with open(STATE / "crew.lock", "rb") as f:
            fcntl.flock(f, fcntl.LOCK_SH | fcntl.LOCK_NB)
            return False
    except BlockingIOError:
        return True
    except OSError:
        return False


# ------------------------------------------------------------------------------------------------ commands

def read_crew():
    f = STATE / "crew.json"
    if f.exists():
        try:
            crew = json.loads(f.read_text())
        except ValueError as e:
            sys.exit(f"{f} cannot be read ({e}): put it right, or take it away")
    else:
        crew = {"version": 1}
        # (the names of --knows were kept in a file of their own before the server had the crew)
        old = STATE / "knows.txt"
        if old.exists():
            crew["knows"] = [n.strip() for n in old.read_text().split(",") if n.strip()]
    crew.setdefault("players", [])
    return crew


def seat(crew, name):
    return next((p for p in crew["players"] if p["name"].lower() == name.lower()), None)


def roster():
    """The characters there are to begin with (they are the game's: Scripts/Agents/Crew/CrewText.cs)."""
    src = (ROOT / "Scripts" / "Agents" / "Crew" / "CrewText.cs").read_text()
    return re.findall(r'^ +\("(\w+)", "(.*)"\),$', src, re.M)


def cmd_start(a):
    if a.context is not None and a.context < LEAST:
        sys.exit(f"--context={a.context}: a fresh conversation is some 50000 tokens long already (the game's tools): {LEAST} at the least")
    STATE.mkdir(parents=True, exist_ok=True)
    crew = read_crew()
    people = roster()
    if a.names:
        wanted = [n.strip().partition(":")[::2] for n in a.names.split(",") if n.strip()]
    else:
        # (those of last time first, then the roster's)
        names = [p["name"] for p in crew["players"]]
        names += [n for n, _ in people if n.lower() not in {x.lower() for x in names}]
        wanted = [(n, "") for n in names[:a.count]]
    until = time.time() + duration(a.for_) if a.for_ else None
    for i, (name, model) in enumerate(wanted):
        name = name.strip()
        if not re.fullmatch(r"[^\W_][\w' -]{0,23}", name):
            sys.exit(f"{name}: a name is letters, 24 at the most")
        p = seat(crew, name)
        if p is None:
            persona = next((t for n, t in people if n.lower() == name.lower()), people[i % len(people)][1])
            p = {"name": name, "persona": persona, "model": "sonnet"}
            crew["players"].append(p)
        if model.strip() or a.model:
            p["model"] = model.strip() or a.model
        p.update(on=True, until=until)
        print(f"{p['name']} ({p.get('model', 'sonnet')}) comes along" + (f" until {datetime.fromtimestamp(until):%H:%M}" if until else ""))
    for t in a.tell:
        name, _, text = t.partition(":")
        p = seat(crew, name.strip())
        if p is None or not text.strip():
            sys.exit(f"--tell={t}: NAME:TEXT, of somebody who plays")
        p["told"] = text.strip()
    for key in ("brief", "say_max", "cap", "budget", "pause", "context"):
        if getattr(a, key) is not None:
            crew[key] = getattr(a, key)
    for t in a.language:
        name, colon, own = t.partition(":")
        p = seat(crew, name.strip()) if colon else crew
        if p is None:
            sys.exit(f"--language={t}: NAME:LANGUAGE, of somebody of the crew")
        p["language"] = (own if colon else t).strip()
    if a.knows is not None:
        crew["knows"] = [n.strip() for n in a.knows.split(",") if n.strip()]
    write_json(STATE / "crew.json", crew)
    print("the server has them: they come when somebody is there to play with" if served()
          else f"no server has this crew now ({STATE}): they come once one runs (tools/server.sh start) and somebody is in the game")


def cmd_stop(a):
    crew = read_crew()
    on = [p["name"] for p in crew["players"] if p.get("on")]
    names = [(seat(crew, n) or {"name": n})["name"] for n in a.names] or on
    if not names:
        print("nobody was to play")
        return
    for n in names:
        p = seat(crew, n)
        if p is None:
            print(f"{n}: not in the crew")
        else:
            p["on"] = False
    write_json(STATE / "crew.json", crew)
    # (they say goodbye and write down what they were at; the server cuts that short after a minute and a half)
    left = [n for n in names if n in running()]
    if left and served():
        print(f"{', '.join(left)}: saying goodbye...", flush=True)
        end = time.time() + 100
        while left and time.time() < end:
            time.sleep(0.5)
            still = running()
            for n in [n for n in left if n not in still]:
                print(f"{n}: home")
                left.remove(n)
    for n in names:
        if n not in running() and seat(crew, n):
            print(f"{n}: does not play")


def ago(t):
    if not t:
        return "-"
    s = int(time.time() - t)
    return f"{s}s" if s < 120 else f"{s // 60}m" if s < 7200 else f"{s // 3600}h"


def cmd_status(a):
    mine, crew = running(), read_crew()
    rows = [(p["name"], stand(p["name"])) for p in crew["players"] if p.get("on") or p["name"] in mine
            or time.time() - stand(p["name"]).get("updated", 0) < 86400]
    if not rows:
        print("nobody is to play: tools/agents.py start")
    for name, st in rows:
        on = seat(crew, name).get("on")
        state = st.get("state", "?") if name in mine else "waits for somebody to come" if on else "at home"
        print(f"{name:<9} {st.get('model') or seat(crew, name).get('model', '?'):<8} {state:<32} turns {st.get('turns', 0):<4} steps {st.get('steps', 0):<5} "
              f"context {st.get('context', 0) // 1000}k   last heard {ago(st.get('last_event'))} ago")
        u = st.get("tokens")
        if u:
            print(f"          tokens since the start: {amount(u['in'] + u['write'])} new, {amount(u['read'])} from the cache, {amount(u['out'])} written")
        if st.get("said"):
            print(f"          “{st['said'][:150]}”")
        for f in unheard(name):
            print(f"          (the voice, not heard yet: “{f.read_text()[:120]}”)")
    latest = max(rows, key=lambda r: r[1].get("updated", 0), default=(None, {}))[1].get("usage")
    if latest:
        label = {"five_hour": "five-hour window", "seven_day": "seven-day window", "seven_day_opus": "seven-day Opus window",
                 "seven_day_sonnet": "seven-day Sonnet window"}
        print("\nsubscription used: " + ", ".join(f"{label.get(k, k)} {v * 100:.0f}%" for k, v in latest.items()))
    print("\n" + ("a server has them" if served() else f"no server has this crew now ({STATE})"))


def amount(n):
    return f"{n / 1e6:.1f}M" if n >= 1e6 else f"{n / 1e3:.0f}k" if n >= 1e4 else f"{n / 1e3:.1f}k" if n >= 1e3 else str(round(n))


def cmd_tokens(a):
    since = 0 if a.since == "all" else time.time() - duration(a.since)
    wanted = {n.lower() for n in a.names}
    rows = []
    try:
        for line in (STATE / "tokens.jsonl").open():
            try:
                r = json.loads(line)
            except ValueError:
                continue   # (a line cut off by a power cut, say)
            if r["t"] >= since and (not wanted or r["name"].lower() in wanted):
                rows.append(r)
    except FileNotFoundError:
        pass
    if not rows:
        sys.exit(f"nothing logged {'yet' if a.since == 'all' else 'in the last ' + a.since} ({STATE / 'tokens.jsonl'})")

    def table(title, key, order):
        sums = {}
        for r in rows:
            s = sums.setdefault(key(r), dict(answers=0, turns=0, new=0, read=0, out=0, cost=0.0))
            if "call" in r:
                s["answers"] += 1
                s["new"] += r["in"] + r["write"]
                s["read"] += r["read"]
            else:
                s["turns"] += 1
                s["out"] += r["out"]
                s["cost"] += r["cost"]
        print(f"{title:<20} {'answers':>7} {'new':>8} {'cached':>8} {'written':>8} {'list price':>11}")
        for k in sorted(sums, key=order(sums)):
            s = sums[k]
            print(f"{k:<20} {s['answers']:>7} {amount(s['new']):>8} {amount(s['read']):>8} "
                  + (f"{amount(s['out']):>8} {s['cost']:>10.2f}$" if s["turns"] else f"{'-':>8} {'-':>11}   (no turn finished yet)"))
        return sums

    # How long each played: the time between two of their lines, but not the hours they were away.
    played, last = {}, {}
    for r in rows:
        gap = r["t"] - last.get(r["name"], r["t"])
        played[r["name"]] = played.get(r["name"], 0) + (gap if gap < 600 else 0)
        last[r["name"]] = r["t"]
    by = table("player", lambda r: r["name"], lambda s: lambda k: k)
    print()
    for n in sorted(by):
        h = played[n] / 3600
        if h > 0.05:
            s = by[n]
            print(f"{n}: {h:.1f} h played, an hour: {s['answers'] / h:.0f} answers, {amount((s['new'] + s['read']) / h)} read"
                  + (f", {amount(s['out'] / h)} written, {s['cost'] / h:.2f}$" if s["turns"] else ""))
    print()
    table("hour", lambda r: f"{datetime.fromtimestamp(r['t']):%Y-%m-%d %H}:00", lambda s: lambda k: k)

    # By tool: how often it was called, what the answers that called it read (shared out, where one called several), and how much its answer puts into the conversation (what the next step has to take in anew).
    tools, before = {}, {}
    for r in rows:
        if "call" not in r:
            continue
        prev = before.get(r["name"])
        if prev and prev["conv"] == r["conv"]:
            for t in prev["tools"]:
                tools[t][2] += 1 / len(prev["tools"])
                tools[t][3] += r["write"] / len(prev["tools"])
        for t in r["tools"]:
            x = tools.setdefault(t, [0, 0, 0, 0])
            x[0] += 1
            x[1] += (r["in"] + r["write"] + r["read"]) / len(r["tools"])
        before[r["name"]] = r
    total = sum(r["in"] + r["write"] + r["read"] for r in rows if "call" in r) or 1
    print(f"\n{'tool':<24} {'calls':>7} {'read for them':>14} {'share':>6} {'its answer adds':>16}")
    for t, x in sorted(tools.items(), key=lambda kv: -kv[1][1])[: a.top]:
        print(f"{t:<24} {x[0]:>7} {amount(x[1]):>14} {x[1] / total * 100:>5.1f}% {amount(x[3] / x[2]) if x[2] else '-':>16}")


def cmd_log(a):
    files = [STATE / f"{a.name}.log"] if a.name else sorted(STATE.glob("*.log"))
    files = [str(f) for f in files if f.exists()]
    if not files:
        sys.exit("no logs yet")
    os.execvp("tail", ["tail", "-n", str(a.lines)] + (["-F"] if a.follow else []) + files)


class Answers:
    """What players answer the voice from now on, read from the end of their logs."""

    def __init__(self, names):
        self.at = {n: (STATE / f"{n}.log").stat().st_size if (STATE / f"{n}.log").exists() else 0 for n in names}

    def new(self):
        """-> [(name, "heard" or what they answered)] since the last time."""
        out = []
        for n, at in self.at.items():
            f = STATE / f"{n}.log"
            if not f.exists() or f.stat().st_size <= at:
                continue
            with open(f, "rb") as log:
                log.seek(at)
                data = log.read()
            data = data[:data.rfind(b"\n") + 1]   # (a line half written waits)
            self.at[n] = at + len(data)
            for line in data.decode(errors="replace").splitlines():
                m = re.match(r"\d\d:\d\d:\d\d ✧ (heard|answers: )(.*)", line)
                if m:
                    out.append((n, "heard" if m[1] == "heard" else m[2]))
        return out


def cmd_voice(a):
    mine = running()
    known = {n.lower(): n for n in [*(p["name"] for p in read_crew()["players"]), *mine]}

    def to(names):
        """The players of these names (none: all who play)."""
        out = []
        for n in names:
            if n.lower() not in known:
                sys.exit(f"{n}: no player of that name (there are {', '.join(sorted(known.values())) or 'none'})")
            out.append(known[n.lower()])
        return out or list(running())

    def utter(names, text):
        playing = running()
        for n in names:
            speak(n, text)
            if n not in playing:
                print(f"{n} does not play now: they will hear it when they start")
            elif stand(n).get("state", "").startswith("resting"):
                print(f"{n} rests: they will hear it when they are back")

    def show(answers):
        got = answers.new()
        for n, what in got:
            print(f"  {n} hears it" if what == "heard" else f"  {n}: {what}", flush=True)
        return [n for n, what in got if what != "heard"]

    names = to([n.strip() for n in (a.to or "").split(",") if n.strip()])
    text = " ".join(a.text).strip()
    if text:
        if not names:
            sys.exit("nobody plays now; --to=<name> leaves it for when they start")
        answers = Answers(names)
        utter(names, text)
        left = {n for n in names if n in mine}
        end = time.time() + a.wait
        try:
            while left and time.time() < end:
                time.sleep(0.5)
                left -= set(show(answers))
        except KeyboardInterrupt:
            pass
        if left and a.wait:
            print(f"no answer yet from {', '.join(sorted(left))}: tools/agents.py log -f")
        return
    if not mine:
        sys.exit("nobody plays now")
    print(f"You are the voice; {', '.join(names)} will hear you. \"Teasel: ...\" is for one of them. Ctrl+D ends it.")
    answers = Answers(list(mine))
    done = threading.Event()

    def listen():
        while not done.wait(0.5):
            show(answers)
    threading.Thread(target=listen, daemon=True).start()
    try:
        for line in sys.stdin:
            one, colon, rest = line.strip().partition(":")
            if colon and one.strip().lower() in known and rest.strip():
                utter([known[one.strip().lower()]], rest.strip())
            elif line.strip():
                utter(names, line.strip())
    except KeyboardInterrupt:
        pass
    done.set()


def main():
    ap = argparse.ArgumentParser(description="A crew of Claude players for Hearthwick (see the top of this file).")
    sub = ap.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("start", help="start players")
    s.add_argument("count", nargs="?", type=int, default=3, help="how many (3)")
    s.add_argument("--names", help="comma-separated names (letters), each with a model of its own if you like (Teasel:opus); default from the roster")
    s.add_argument("--model", help="Claude model: sonnet (who is new), opus, haiku or a full id")
    s.add_argument("--brief", help="an extra instruction for every player, e.g. 'meet at the Hearthwick plaza at dusk'")
    s.add_argument("--tell", action="append", default=[], metavar="NAME:TEXT", help="something that happened to one player, told to them alone whenever they start")
    s.add_argument("--knows", help="players (comma-separated) who know the crew are AIs and want them never to drop the role; kept for next time")
    s.add_argument("--pause", type=float, help="seconds between turns (20)")
    s.add_argument("--language", action="append", default=[], metavar="[NAME:]LANGUAGE", help="what they speak with people, in English words ('Dutch'), or what one of them does ('Yarrow:French'; 'Yarrow:': as the others)")
    s.add_argument("--say-max", type=int, help="the most characters they say in one line of the chat (0: no limit)")
    s.add_argument("--budget", type=float, help="the most they may cost, in dollars, where Claude is paid by use (5)")
    s.add_argument("--for", dest="for_", help="stop by themselves after this long (90m, 2h, ...)")
    s.add_argument("--cap", type=float, help="take a break when a subscription window is this used (0.8)")
    s.add_argument("--context", type=int, help="start a conversation afresh past this many tokens (100000)")
    st = sub.add_parser("stop", help="stop players (all by default) and send them home")
    st.add_argument("names", nargs="*")
    sub.add_parser("status", help="who plays, what they are doing, how much of the subscription is used")
    tk = sub.add_parser("tokens", help="the tokens they used, by player, hour and tool")
    tk.add_argument("names", nargs="*")
    tk.add_argument("--since", default="24h", help="how far back (24h; 90m, 7d, all)")
    tk.add_argument("--top", type=int, default=20, help="how many tools to list (20)")
    lg = sub.add_parser("log", help="the players' logs")
    lg.add_argument("name", nargs="?")
    lg.add_argument("-f", "--follow", action="store_true")
    lg.add_argument("-n", "--lines", type=int, default=40)
    vc = sub.add_parser("voice", help="speak to players as a voice of unknown origin that only they hear")
    vc.add_argument("text", nargs="*", help="what it says (none: a conversation, a line at a time)")
    vc.add_argument("--to", help="who hears it, comma-separated (all who play)")
    vc.add_argument("--wait", type=float, default=150, help="seconds to wait for their answers (150; 0: do not)")
    for p in (s, st, tk, lg, vc, sub.choices["status"]):
        p.add_argument("--dir", help="the crew's folder (dist/agents)")
    a = ap.parse_args()
    global STATE
    if a.dir:
        STATE = Path(a.dir).resolve()
    {"start": cmd_start, "stop": cmd_stop, "status": cmd_status, "log": cmd_log, "tokens": cmd_tokens, "voice": cmd_voice}[a.cmd](a)


if __name__ == "__main__":
    main()
