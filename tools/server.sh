#!/usr/bin/env bash
# The dedicated multiplayer server (Server/, the game's own server without the game): a world that stays up while
# nobody hosts it. Players join it with "Join a game" at <this machine's LAN address>:<port>.
#   tools/server.sh start [server flags...]   default: --world=dist/server/world.json --port=7777
#   tools/server.sh stop | restart [flags] | status | log
# The world file is the server's own save (copy a user://save.json there to start from that world); it is written every
# two minutes and on stop. Guests need the UDP port open: sudo ufw allow from 192.168.128.0/23 to any port 7777 proto udp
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
    FLAGS=("$@")
    printf '%s\n' "${FLAGS[@]}" | grep -q -- '--world=' || FLAGS+=(--world=dist/server/world.json)
    dotnet build -nologo -c Release Server > dist/server-build.log 2>&1 || { tail -20 dist/server-build.log; exit 1; }
    setsid nohup dotnet Server/bin/Release/net8.0/hearthwick-server.dll "${FLAGS[@]}" > "$LOG" 2>&1 < /dev/null &
    echo $! > "$PIDFILE"
    for i in $(seq 1 40); do
      grep -q "listening on UDP" "$LOG" 2>/dev/null && break
      running || { tail -20 "$LOG"; rm -f "$PIDFILE"; exit 1; }; sleep 0.25
    done
    grep "listening on UDP" "$LOG"; echo "started (pid $(cat $PIDFILE))" ;;
  stop)
    if running; then
      kill -TERM "$(cat $PIDFILE)"
      for i in $(seq 1 40); do running || break; sleep 0.25; done
      running && kill -9 "$(cat $PIDFILE)"
      tail -2 "$LOG"; echo stopped
    else echo "not running"; fi
    rm -f "$PIDFILE" ;;
  restart) shift; "$0" stop; "$0" start "$@" ;;
  status) running && echo "running (pid $(cat $PIDFILE))" || echo "not running" ;;
  log) tail -n 60 "$LOG" ;;
esac
