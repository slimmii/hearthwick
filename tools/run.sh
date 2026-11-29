#!/usr/bin/env bash
# Runs the game on the desktop's display, also from an SSH / agent shell (it finds the X authority of the GDM session).
#   tools/run.sh                      # the game, title screen
#   tools/run.sh -- --new --hour=18   # flags after "--" go to the game (Scripts/Core/Main.cs lists them)
# RES=1920x1080 changes the window size; GODOT picks the binary (default godot-mono).
cd "$(dirname "$0")/.."
export DISPLAY=${DISPLAY:-:0}
if [ -z "$XAUTHORITY" ] && [ -f "/run/user/$(id -u)/gdm/Xauthority" ]; then export XAUTHORITY="/run/user/$(id -u)/gdm/Xauthority"; fi
exec "${GODOT:-godot-mono}" --path . --resolution "${RES:-1600x900}" "$@"
