#!/usr/bin/env bash
# Fetches Xvfb, a screen nobody sees, into tools/xvfb/ (Debian, Ubuntu; no root needed: the package is only unpacked). A server that lets
# players play streamed draws their game on it (Scripts/Stream/PlayStreamedFeature.cs). `sudo apt install xvfb` does as well.
set -euo pipefail
cd "$(dirname "$0")"
command -v Xvfb > /dev/null && { echo "Xvfb is installed: $(command -v Xvfb)"; exit 0; }
[ -x xvfb/usr/bin/Xvfb ] && { echo "already here: $PWD/xvfb/usr/bin/Xvfb"; exit 0; }
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
(cd "$tmp" && apt-get download xvfb)
dpkg -x "$tmp"/xvfb_*.deb xvfb
if ldd xvfb/usr/bin/Xvfb | grep "not found"; then echo "libraries are missing: sudo apt install xvfb"; exit 1; fi
command -v xkbcomp > /dev/null || { echo "xkbcomp is missing: sudo apt install x11-xkb-utils"; exit 1; }
echo "Xvfb is in $PWD/xvfb"
