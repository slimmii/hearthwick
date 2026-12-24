#!/usr/bin/env bash
# Shoots a film in the game (Scripts/World/FilmFeature.cs: what a shots file says):
#   tools/film.sh SHOTS.json OUTDIR [game flags...]      RES=2560x1440 FPS=60
# writes OUTDIR/NAME.mp4 (nearly lossless, with the game's own sound) for every shot in the file.
set -uo pipefail
SHOTS=$(realpath "$1"); OUT=$(realpath -m "$2"); shift 2
cd "$(dirname "$0")/.."
FPS=${FPS:-60}; mkdir -p "$OUT"; TMP=$(mktemp -d "$OUT/.raw.XXXX"); trap 'rm -rf "$TMP" override.cfg' EXIT
RES=${RES:-2560x1440}
printf '[editor]\nmovie_writer/mjpeg_quality=0.96\nmovie_writer/video_quality=0.96\n[display]\nwindow/size/viewport_width=%s\nwindow/size/viewport_height=%s\n' "${RES%x*}" "${RES#*x}" > override.cfg
RES=$RES timeout "${LIMIT:-1500}" tools/run.sh --write-movie "$TMP/film.avi" --fixed-fps "$FPS" -- --new --save=memory --mcp="${MCP_PORT:-8791}" --film="$SHOTS" "$@" > "$OUT/log.txt" 2>&1
grep -E "\[film\]|Exception|SCRIPT ERROR|wrote|Movie" "$OUT/log.txt" | head -60
ls -la "$TMP" | tail -2
# STRIP=dir: no films but a strip of stills of each shot (every EVERY seconds), for trying shots out at a low FPS
export FPS TMP OUT STRIP=${STRIP:-} EVERY=${EVERY:-1}
cut() {
  local from len; from=$(python3 -c "print($2/$FPS)"); len=$(python3 -c "print(($3-$2)/$FPS)")
  if [ -n "$STRIP" ]; then ffmpeg -nostdin -v fatal -y -ss "$from" -t "$len" -i "$TMP/film.avi" -an -vf "fps=1/$EVERY,scale=384:-1,tile=5x3" -frames:v 1 "$OUT/$1.png"
  else nice ffmpeg -nostdin -v error -y -ss "$from" -t "$len" -i "$TMP/film.avi" -c:v libx264 -preset fast -crf 12 -pix_fmt yuv420p -c:a aac -b:a 320k "$OUT/$1.mp4"; fi
}
export -f cut
grep -E "^\[film\] shot" "$OUT/log.txt" | sed 's/^.film. shot //' | xargs -P 3 -L 1 bash -c 'cut "$0" "$1" "$2"'
ls "$OUT"
