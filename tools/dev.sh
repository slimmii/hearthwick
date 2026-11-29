#!/usr/bin/env bash
# A local test session with the MCP server on 127.0.0.1:8768 (MCP_PORT), apart from the stream session's 8767 so tests
# never drive the game someone is playing (tools/mcp_call.py uses 8768 by default):
#   tools/dev.sh start [game flags...]   default flags: --new --save=memory --hour=10
#   tools/dev.sh stop | restart [flags] | log
set -uo pipefail
cd "$(dirname "$0")/.."
mkdir -p dist
# DEV_NAME runs several sessions side by side (each with its own MCP_PORT): DEV_NAME=chars MCP_PORT=8771 tools/dev.sh start
NAME=${DEV_NAME:+-$DEV_NAME}
PIDFILE=dist/dev$NAME.pid; LOG=dist/dev$NAME.log
running() { [ -f "$PIDFILE" ] && kill -0 "$(cat "$PIDFILE")" 2>/dev/null; }
case "${1:-start}" in
  start)
    running && { echo "already running (pid $(cat $PIDFILE))"; exit 0; }
    shift || true
    FLAGS=("$@"); [ ${#FLAGS[@]} -eq 0 ] && FLAGS=(--new --save=memory --hour=10)
    setsid nohup tools/run.sh -- --mcp="${MCP_PORT:-8768}" "${FLAGS[@]}" > "$LOG" 2>&1 < /dev/null &
    echo $! > "$PIDFILE"
    for i in $(seq 1 60); do
      grep -q "MCP server listening" "$LOG" 2>/dev/null && break
      if grep -q "\[mcp\] could not start" "$LOG" 2>/dev/null; then grep "could not start" "$LOG"; kill "$(cat $PIDFILE)"; rm -f "$PIDFILE"; exit 1; fi
      running || { tail -20 "$LOG"; exit 1; }; sleep 0.5
    done
    sleep 1.5; echo "started (pid $(cat $PIDFILE))" ;;
  stop) running && { kill "$(cat $PIDFILE)"; sleep 1; running && kill -9 "$(cat $PIDFILE)"; echo stopped; } || echo "not running"; rm -f "$PIDFILE" ;;
  restart) shift; "$0" stop; "$0" start "$@" ;;
  log) tail -n 60 "$LOG" ;;
esac
