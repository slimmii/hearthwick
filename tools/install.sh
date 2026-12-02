#!/bin/sh
# Installs the Hearthwick launcher on macOS or Linux, from Terminal:
#   curl -fsSL https://github.com/slimmii/hearthwick-releases/releases/latest/download/install.sh | sh
# A file curl downloads carries no quarantine flag, so macOS starts the (ad-hoc signed) launcher without asking.
# Run it again to update the launcher itself; the launcher keeps the game up to date.
set -eu
BASE=https://github.com/slimmii/hearthwick-releases/releases/latest/download
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

case "$(uname -s)" in
Darwin)
    echo "Downloading the Hearthwick launcher..."
    curl -fL --progress-bar -o "$tmp/launcher.zip" "$BASE/HearthwickLauncher-macos-universal.zip"
    ditto -x -k "$tmp/launcher.zip" "$tmp/x"
    app=$(find "$tmp/x" -maxdepth 1 -name '*.app' | head -n 1)
    [ -n "$app" ] || { echo "no app in the download"; exit 1; }
    dest="$HOME/Applications"
    mkdir -p "$dest"
    rm -rf "$dest/Hearthwick Launcher.app"
    mv "$app" "$dest/Hearthwick Launcher.app"
    xattr -dr com.apple.quarantine "$dest/Hearthwick Launcher.app" 2>/dev/null || true
    echo "Installed in $dest/Hearthwick Launcher.app (Launchpad and Spotlight find it as Hearthwick Launcher)."
    open "$dest/Hearthwick Launcher.app"
    ;;
Linux)
    echo "Downloading the Hearthwick launcher..."
    curl -fL --progress-bar -o "$tmp/launcher.zip" "$BASE/HearthwickLauncher-linux-x86_64.zip"
    dest="${XDG_DATA_HOME:-$HOME/.local/share}/hearthwick-launcher"
    mkdir -p "$dest"
    if command -v unzip > /dev/null; then unzip -oq "$tmp/launcher.zip" -d "$dest"
    else python3 -m zipfile -e "$tmp/launcher.zip" "$dest"; fi
    chmod +x "$dest/HearthwickLauncher.x86_64"
    apps="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
    mkdir -p "$apps"
    cat > "$apps/hearthwick-launcher.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Hearthwick
Comment=A cozy medieval village builder
Exec="$dest/HearthwickLauncher.x86_64"
Terminal=false
Categories=Game;
EOF
    echo "Installed in $dest (your applications menu lists it as Hearthwick)."
    nohup "$dest/HearthwickLauncher.x86_64" > /dev/null 2>&1 &
    ;;
*)
    echo "This script is for macOS and Linux. On Windows, in PowerShell:"
    echo "  irm $BASE/install.ps1 | iex"
    exit 1
    ;;
esac
