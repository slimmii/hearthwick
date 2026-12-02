#!/usr/bin/env bash
# Exports the game for Linux, Windows and macOS and packs what the launcher downloads into dist/release/:
#   Hearthwick-<platform>.zip and manifest.json (version, commit, and per platform the file, size, sha256 and what to
#   start), the launcher (Launcher/) as HearthwickLauncher-<platform>.zip, and tools/install.sh. The GitHub workflow
#   (.github/workflows/release.yml) runs this and publishes dist/release/.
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

export_one() { # preset, output file[, project folder]
    mkdir -p "$(dirname "$2")"
    local log="$EXP/export-${3:-game}-$1.log"
    if ! "$GODOT" --headless --path "${3:-.}" --export-release "$1" "$(realpath -m "$2")" > "$log" 2>&1 || grep -q "^ERROR" "$log" || [ ! -e "$2" ]; then
        grep -E "^(ERROR|WARNING)" -A2 "$log" | head -40
        echo "export $1 failed (see $log)"
        exit 1
    fi
    echo "exported ${3:-game} $1"
}

export_one Linux "$EXP/linux/Hearthwick.x86_64"
export_one Windows "$EXP/windows/Hearthwick.exe"
export_one macOS "$EXP/macos/Hearthwick.zip"
"$GODOT" --headless --path Launcher --import > "$EXP/import-launcher.log" 2>&1 || true
export_one Linux "$EXP/launcher-linux/HearthwickLauncher.x86_64" Launcher
export_one Windows "$EXP/launcher-windows/HearthwickLauncher.exe" Launcher
export_one macOS "$EXP/launcher-macos/HearthwickLauncher.zip" Launcher

# zip everywhere: the launcher unpacks with Godot's zip reader (no tar there). The macOS zips are Godot's own (an app
# bundle, signed).
pack() { (cd "$EXP/$1" && zip -qr -9 "$OLDPWD/$OUT/$2" . -x '*.log'); }
pack linux Hearthwick-linux-x86_64.zip
pack windows Hearthwick-windows-x86_64.zip
cp "$EXP/macos/Hearthwick.zip" "$OUT/Hearthwick-macos-universal.zip"
pack launcher-linux HearthwickLauncher-linux-x86_64.zip
pack launcher-windows HearthwickLauncher-windows-x86_64.zip
cp "$EXP/launcher-macos/HearthwickLauncher.zip" "$OUT/HearthwickLauncher-macos-universal.zip"
cp tools/install.sh tools/install.ps1 "$OUT/"

python3 -I - "$OUT" "$VERSION" "$(git rev-parse HEAD)" <<'PY'
import hashlib, json, os, sys, datetime
out, version, commit = sys.argv[1:4]
platforms = {
    "linux-x86_64":    ("Hearthwick-linux-x86_64.zip",     "Hearthwick.x86_64"),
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
