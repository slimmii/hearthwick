#!/usr/bin/env bash
# Every check of the game: the build, the engine-free tests (Tests/*/), and with --render a real run (needs the desktop
# display): a screenshot smoke test and an MCP session that walks, rides, builds and saves (tools/mcp_smoke.py).
#   tools/ci.sh            build + engine-free tests
#   tools/ci.sh --render   + the in-game checks (screenshots in dist/ci/<time>/)
set -uo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/.dotnet:$PATH"
OUT=dist/ci/$(date +%Y%m%d_%H%M%S)
mkdir -p "$OUT"
fail=0
step() { local name=$1; shift; printf '%-14s' "$name"; if "$@" > "$OUT/$name.log" 2>&1; then echo "ok"; else echo "FAILED (see $OUT/$name.log)"; fail=1; fi; }

step build bash -c 'dotnet build -nologo Hearthwick.csproj 2>&1 | tee /dev/stderr | grep -q "Build succeeded"'
# the dedicated multiplayer server: it builds without Godot, so the server code stays engine-free
step server bash -c 'dotnet build -nologo -c Release Server 2>&1 | tee /dev/stderr | grep -q "Build succeeded"'
for proj in Tests/*/*.csproj; do
  name=$(basename "$(dirname "$proj")")
  step "$name" bash -c "cd $(dirname "$proj") && dotnet run -c Release"
done
if [ "${1:-}" = "--render" ]; then
  step render bash -c "timeout 120 tools/run.sh -- --new --save=memory --look-seed=5 --hour=11 --screenshot=$OUT/render.png --screenshot-delay=6 --quit 2>&1 | tee /dev/stderr | grep -q 'screenshot' && ! grep -q 'Unhandled exception' $OUT/render.log && test \$(stat -c %s $OUT/render.png) -gt 100000"
  step mcp python3 -I tools/mcp_smoke.py --out "$OUT/mcp"
fi
echo "logs: $OUT"
exit $fail
