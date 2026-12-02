#!/usr/bin/env bash
# Play over the local network: runs the game on this machine's desktop display and streams its window to a web page
# that takes your mouse and keyboard, at https://<this machine's LAN address>:8790/?token=<token>. HTTPS with a
# self-signed certificate made at each start (browsers only decode the video on secure pages): the browser warns once
# per start, choose "Advanced > Proceed". Bound to the LAN address.
# Remotely, for testing: https://fungeon.slimmii.be/?token=<token> (Cloudflare Access login, then the tunnel, then Traefik:
# ~/Git/traefik/dynamic/fungeon.yml, which has the LAN address and port 8790 in it; real certificate, no warning).
# The game also runs its MCP server on 127.0.0.1:8767 so Claude Code can play-test the same session.
#
#   tools/stream.sh start      build, then start the game (title screen) in the background
#   tools/stream.sh stop
#   tools/stream.sh restart
#   tools/stream.sh status     running?, viewers, the URL
#   tools/stream.sh url        the URLs with the token
#   tools/stream.sh log        follow the game's log
# Settings (environment): STREAM_PORT (8790), STREAM_BIND (the LAN address of the default route), MCP_PORT (8767),
# RES (1600x900), HW_FFMPEG (an ffmpeg with libx264 / NVENC; else the PATH's).
# STREAM_PUBLIC_HOST (fungeon.slimmii.be; empty: not printed). Extra game flags go after start / restart, e.g. a lower
# bitrate for a slow upload: tools/stream.sh restart --stream-kbps=4000
# Firewall, once, for Traefik's container: sudo ufw allow from 172.23.0.0/16 to 192.168.129.18 port 8790 proto tcp
# If another device cannot connect, the firewall may block the port: sudo ufw allow from 192.168.128.0/23 to any port 8790 proto tcp
set -euo pipefail
cd "$(dirname "$0")/.."
ROOT=$(pwd)
STREAM_PORT=${STREAM_PORT:-8790}
STREAM_BIND=${STREAM_BIND:-$(ip -4 route get 1.1.1.1 2>/dev/null | sed -n 's/.* src \([0-9.]*\).*/\1/p')}
MCP_PORT=${MCP_PORT:-8767}
STREAM_PUBLIC_HOST=${STREAM_PUBLIC_HOST-fungeon.slimmii.be}
mkdir -p dist
PIDFILE=dist/stream.pid
LOG=dist/stream.log
TOKENFILE=.stream-token

token() {
  if [ ! -s "$TOKENFILE" ]; then python3 -c 'import secrets; print(secrets.token_hex(12))' > "$TOKENFILE"; chmod 600 "$TOKENFILE"; fi
  cat "$TOKENFILE"
}

urls() {
  echo "play: https://$STREAM_BIND:$STREAM_PORT/?token=$(token)"
  if [ -n "$STREAM_PUBLIC_HOST" ]; then echo "remote: https://$STREAM_PUBLIC_HOST/?token=$(token)"; fi
}

running() { [ -f "$PIDFILE" ] && kill -0 "$(cat "$PIDFILE")" 2>/dev/null; }

find_ffmpeg() {
  if [ -n "${HW_FFMPEG:-}" ] && [ -x "$HW_FFMPEG" ]; then echo "$HW_FFMPEG"; return; fi
  if command -v ffmpeg >/dev/null 2>&1; then command -v ffmpeg; return; fi
  # a local ffmpeg tool already on this machine (only the binary is used: no game data)
  for f in "$HOME/.local/share/Steam/steamapps/common/Dungeon Alchemist/Dungeon Alchemist_Data/StreamingAssets/FFmpegOut/Linux/ffmpeg"; do
    if [ -x "$f" ]; then echo "$f"; return; fi
  done
  echo ""
}

case "${1:-status}" in
  start)
    if running; then echo "already running (pid $(cat $PIDFILE))"; exit 0; fi
    export PATH="$HOME/.dotnet:$PATH"
    echo "building..."
    dotnet build -nologo -v q Hearthwick.csproj 2>&1 | grep -E "error|Build succeeded" | sort -u || true
    FF=$(find_ffmpeg)
    if [ -z "$FF" ]; then echo "warning: no ffmpeg found (set HW_FFMPEG or install ffmpeg): the stream will have no video"; else export HW_FFMPEG="$FF"; fi
    TOKEN=$(token)
    setsid nohup tools/run.sh -- --stream="$STREAM_PORT" --stream-bind="$STREAM_BIND" --stream-token="$TOKEN" \
      --mcp="$MCP_PORT" "${@:2}" > "$LOG" 2>&1 < /dev/null &
    echo $! > "$PIDFILE"
    for i in $(seq 1 40); do
      if grep -q "\[stream\] streaming on" "$LOG" 2>/dev/null; then break; fi
      if ! running; then echo "the game exited, see $LOG:"; tail -20 "$LOG"; exit 1; fi
      sleep 0.5
    done
    echo "started (pid $(cat $PIDFILE)), log: $ROOT/$LOG"
    urls
    echo "MCP:  http://127.0.0.1:$MCP_PORT/mcp"
    ;;
  stop)
    if running; then
      kill "$(cat $PIDFILE)" 2>/dev/null || true
      for i in $(seq 1 20); do running || break; sleep 0.25; done
      running && kill -9 "$(cat $PIDFILE)" 2>/dev/null || true
      echo "stopped"
    else echo "not running"; fi
    rm -f "$PIDFILE"
    ;;
  restart) "$0" stop; shift; "$0" start "$@" ;;
  status)
    if running; then
      echo "running (pid $(cat $PIDFILE))"
      grep -E "\[stream\] (viewer|[0-9]+ viewer)" "$LOG" | tail -3 || true
      urls
    else echo "not running"; fi
    ;;
  url) urls ;;
  log) tail -f "$LOG" ;;
  *) echo "usage: $0 start|stop|restart|status|url|log"; exit 2 ;;
esac
