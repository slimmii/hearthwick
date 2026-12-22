#!/usr/bin/env bash
# Films the walkers of --gait-gallery (Scripts/Ambient/GaitGallery.cs) frame by frame, however slow the machine is:
#   tools/gait_film.sh OUT "horse@2.2,horse@14" [seconds] [game flags...]
# writes OUT.mp4 (30 frames a second) and OUT.png (a strip of STRIP=12 frames, EVERY=2 frames apart, from START=2 s on).
set -uo pipefail
OUT=$(realpath -m "$1"); WHO=$2; SECS=${3:-5}; shift; shift; shift || true
cd "$(dirname "$0")/.."
TMP=$(mktemp -d)
timeout 240 tools/run.sh --write-movie "$TMP/film.avi" --fixed-fps 30 -- --new --save=memory --look-seed=5 --hour=11 --freeze-time --disable=vegetation,decor,ambient,dogs \
  --gait-gallery="$WHO" --gait-gallery-quit="$SECS" "$@" > "$TMP/log" 2>&1
grep -E "Exception|SCRIPT ERROR" "$TMP/log" | head -5
# (the start of the film is the world being made: the gallery is its last SECS seconds)
ffmpeg -v error -y -sseof "-$SECS" -i "$TMP/film.avi" -an -c:v libx264 -crf 20 -pix_fmt yuv420p "$OUT.mp4"
E=${EVERY:-2}; N=${STRIP:-12}
ffmpeg -v error -y -ss "${START:-2}" -i "$OUT.mp4" -vf "select=not(mod(n\,$E)),${CROP:+crop=$CROP,}scale=${W:-480}:-1,tile=${COLS:-4}x$(( (N + ${COLS:-4} - 1) / ${COLS:-4} ))" -frames:v 1 -vsync 0 "$OUT.png"
rm -rf "$TMP"
ls -la "$OUT.mp4" "$OUT.png"
