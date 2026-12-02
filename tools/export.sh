#!/usr/bin/env bash
# Exports the game for Linux, Windows and macOS and packs what the launcher downloads into dist/release/:
#   Hearthwick-<platform>.{tar.gz,zip} and manifest.json (version, commit, and per platform the file, size, sha256
#   and what to start). The GitHub workflow (.github/workflows/release.yml) runs this and publishes dist/release/.
#   tools/export.sh [version]          # version defaults to dev-<commit>
# GODOT picks the editor binary (default godot-mono). macOS builds are ad-hoc signed by Godot itself (no Apple
# account): a download made by the launcher carries no quarantine flag, so Gatekeeper never stops it.
set -euo pipefail
cd "$(dirname "$0")/.."
GODOT=${GODOT:-godot-mono}
COMMIT=$(git rev-parse --short HEAD)
VERSION=${1:-dev-$COMMIT}
EXP=dist/export
OUT=dist/release
rm -rf "$EXP" "$OUT"
mkdir -p "$OUT"

export_one() { # preset, output file
    mkdir -p "$(dirname "$2")"
    local log="$EXP/export-$1.log"
    if ! "$GODOT" --headless --path . --export-release "$1" "$2" > "$log" 2>&1 || grep -q "^ERROR" "$log" || [ ! -e "$2" ]; then
        grep -E "^(ERROR|WARNING)" -A2 "$log" | head -40
        echo "export $1 failed (see $log)"
        exit 1
    fi
    echo "exported $1"
}

export_one Linux "$EXP/linux/Hearthwick.x86_64"
export_one Windows "$EXP/windows/Hearthwick.exe"
export_one macOS "$EXP/macos/Hearthwick.zip"

# tar keeps the executable bit for Linux; the macOS zip is Godot's own (an app bundle, signed)
tar -czf "$OUT/Hearthwick-linux-x86_64.tar.gz" -C "$EXP/linux" --exclude='*.log' .
(cd "$EXP/windows" && zip -qr -9 "$OLDPWD/$OUT/Hearthwick-windows-x86_64.zip" . -x '*.log')
cp "$EXP/macos/Hearthwick.zip" "$OUT/Hearthwick-macos-universal.zip"

python3 -I - "$OUT" "$VERSION" "$(git rev-parse HEAD)" <<'PY'
import hashlib, json, os, sys, datetime
out, version, commit = sys.argv[1:4]
platforms = {
    "linux-x86_64":    ("Hearthwick-linux-x86_64.tar.gz",  "Hearthwick.x86_64"),
    "windows-x86_64":  ("Hearthwick-windows-x86_64.zip",   "Hearthwick.exe"),
    "macos-universal": ("Hearthwick-macos-universal.zip",  "Hearthwick.app"),
}
files = {}
for key, (name, run) in platforms.items():
    path = os.path.join(out, name)
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    files[key] = {"file": name, "size": os.path.getsize(path), "sha256": h.hexdigest(), "run": run}
manifest = {
    "game": "Hearthwick",
    "version": version,
    "commit": commit,
    "built": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
    "files": files,
}
with open(os.path.join(out, "manifest.json"), "w") as f:
    json.dump(manifest, f, indent=2)
PY
ls -la "$OUT"
