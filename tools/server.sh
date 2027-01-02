#!/usr/bin/env bash
# A dedicated multiplayer server: a world that stays up while nobody hosts it. Players find it in the title screen's
# "Join a game" (it answers games looking on the network) or type <this machine's LAN address>:<port>.
#   tools/server.sh start [flags...]   default: --world=dist/server/world.json --port=7777
#   tools/server.sh stop | restart [flags] | status | log
# By default it is the game itself, headless, with --dedicated (Scripts/Net/DedicatedFeature.cs): it runs the living
# world (the train, the horses, the animals, the villagers) for the players, and takes --name="My village", --bind=addr,
# --world-seed=N (a new world), --agents (docs/agents.md). About 1 GB of memory. With --console it is the light console
# server instead (Server/, ~50 MB, no game: the living world is run by one of the players' games).
# The world file is the server's save (copy a user://save.json there to start from that world); it is written every
# two minutes and on stop. Guests need the UDP port open: sudo ufw allow from 192.168.128.0/23 to any port 7777 proto udp
# --play-streamed lets one player at a time play in pictures this machine draws (docs/streaming.md): needs an NVIDIA card, tools/get_xvfb.sh once,
# and the same port open for TCP: sudo ufw allow from 192.168.128.0/23 to any port 7777 proto tcp
# --draw starts it without a world: it only draws the worlds of others, which run on their own computers (docs/streaming.md, One's own world). The same
# card, Xvfb and TCP port as --play-streamed; takes --name, --bind, --port, --play-flags. (A server with --play-streamed draws those as well.)
# It runs AI players of its own, who think with the Claude Code signed in on this machine and play while somebody is there: tools/agents.py
# says who (nobody, till you do); --no-crew does without, --crew-dir=folder keeps them somewhere else than in dist/agents.
# GODOT picks the game's binary (default godot-mono, on this project; an exported game works too: GODOT=./Hearthwick.x86_64).
set -uo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
mkdir -p dist/server
PIDFILE=dist/server.pid; LOG=dist/server.log
running() { [ -f "$PIDFILE" ] && kill -0 "$(cat "$PIDFILE")" 2>/dev/null; }
case "${1:-start}" in
  start)
    running && { echo "already running (pid $(cat $PIDFILE))"; exit 0; }
    shift || true
    CONSOLE=0; HOW=--dedicated; FLAGS=()
    for a in "$@"; do case "$a" in --console) CONSOLE=1 ;; --draw) HOW=--draw-server ;; *) FLAGS+=("$a") ;; esac; done
    [ $HOW = --draw-server ] || printf '%s\n' "${FLAGS[@]}" | grep -q -- '--world=' || FLAGS+=(--world="$PWD/dist/server/world.json")
    if [ $CONSOLE = 1 ]; then
      dotnet build -nologo -c Release Server > dist/server-build.log 2>&1 || { tail -20 dist/server-build.log; exit 1; }
      setsid nohup dotnet Server/bin/Release/net8.0/hearthwick-server.dll "${FLAGS[@]}" > "$LOG" 2>&1 < /dev/null &
      READY="listening on UDP"
    else
      GAME=${GODOT:-godot-mono}
      # (the server's own AI players: who they are is in dist/agents/crew.json, tools/agents.py)
      [ $HOW = --draw-server ] || printf '%s\n' "${FLAGS[@]}" | grep -q -e '--crew-dir=' -e '--no-crew' || FLAGS+=(--crew-dir="$PWD/dist/agents")
      if [ -z "${GODOT:-}" ]; then
        dotnet build -nologo Hearthwick.csproj > dist/server-build.log 2>&1 || { tail -20 dist/server-build.log; exit 1; }
        setsid nohup "$GAME" --headless --path . -- $HOW "${FLAGS[@]}" > "$LOG" 2>&1 < /dev/null &
      else
        setsid nohup "$GAME" --headless -- $HOW "${FLAGS[@]}" > "$LOG" 2>&1 < /dev/null &
      fi
      READY="is open: "
    fi
    echo $! > "$PIDFILE"
    for i in $(seq 1 240); do
      grep -q "$READY" "$LOG" 2>/dev/null && break
      grep -q "could not open" "$LOG" 2>/dev/null && { tail -5 "$LOG"; "$0" stop > /dev/null; exit 1; }
      running || { tail -20 "$LOG"; rm -f "$PIDFILE"; exit 1; }; sleep 0.25
    done
    grep -E "$READY" "$LOG" | tail -1; echo "started (pid $(cat $PIDFILE))" ;;
  stop)
    if running; then
      kill -TERM "$(cat $PIDFILE)"
      for i in $(seq 1 60); do running || break; sleep 0.25; done
      running && kill -9 "$(cat $PIDFILE)"
      tail -2 "$LOG"; echo stopped
    else echo "not running"; fi
    rm -f "$PIDFILE" ;;
  restart) shift; "$0" stop; "$0" start "$@" ;;
  status) running && echo "running (pid $(cat $PIDFILE))" || echo "not running" ;;
  log) tail -n 60 "$LOG" ;;
esac
