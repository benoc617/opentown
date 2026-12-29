#!/bin/sh
# Joins the real game to the real world server on this machine, over TLS: claim as owner, come back by
# token, and be refused after the server's certificate changes. Needs the Mac build (docs/runbook.md).
# Usage: Tools/e2e_world.sh   (exit status 0 when every step passed)
set -u
root="$(cd "$(dirname "$0")/.." && pwd)"
game="$root/Builds/Mac/OpenTown.app/Contents/MacOS/OpenTown"
work="$(mktemp -d)"
worlds="$HOME/Library/Application Support/DefaultCompany/OpenTown/Worlds.json"
port=47690
failed=0
[ -x "$game" ] || { echo "Build the Mac app first"; exit 2; }
# This device's own list of worlds is put back as it was afterwards.
[ -e "$worlds" ] && cp "$worlds" "$work/Worlds.json.kept"
rm -f "$worlds"

vworld() { (cd "$root/Server" && python3 -m vworld --config "$work/server.json" "$@"); }
check() { if eval "$2"; then echo "ok    $1"; else echo "FAIL  $1"; failed=1; fi; }
play() { # play <log> <link> <seconds>
    "$game" -batchmode -nographics -logFile "$work/$1" -join "$2" & pid=$!
    sleep "$3"; kill $pid 2>/dev/null; sleep 4; kill -9 $pid 2>/dev/null
}
finish() {
    vworld shutdown >/dev/null 2>&1
    sleep 8; kill "$server" 2>/dev/null
    rm -f "$worlds"; [ -e "$work/Worlds.json.kept" ] && cp "$work/Worlds.json.kept" "$worlds"
    [ "$failed" = 0 ] && rm -rf "$work" || echo "Logs kept in $work"
    exit "$failed"
}

mkdir -p "$work/data" "$work/run"
cat > "$work/server.json" <<J
{"data_dir": "$work/data", "run_dir": "$work/run", "world_name": "Test world", "public_address": "127.0.0.1:$port",
 "listen": {"host": "127.0.0.1", "port": $port}, "health": {"host": "127.0.0.1", "port": $((port + 1))},
 "admin": {"host": "127.0.0.1", "port": $((port + 2))}, "ui": {"enabled": false},
 "game": {"binary": "$game", "port": $((port + 3))}}
J
(cd "$root/Server" && exec python3 -m vworld --config "$work/server.json" serve > "$work/server.log" 2>&1) & server=$!
for wait in $(seq 1 90); do curl -s -m 2 "http://127.0.0.1:$((port + 1))/readyz" | grep -q ready && break; sleep 1; done
check "the server starts the real game as its town" 'curl -s -m 2 "http://127.0.0.1:$((port + 1))/readyz" | grep -q ready'
[ "$failed" = 0 ] || finish

link="$(vworld claim | python3 -c 'import json,sys; print(json.load(sys.stdin)["link"])')"
play claim.log "$link" 45
check "the claim link lets the game in as owner, over TLS" 'grep -q "In the world Test world as owner" "$work/claim.log"'
check "the owner's device is told how the world stands" 'vworld members | grep -q "\"role\": \"owner\""'

play token.log "opentown://127.0.0.1:$port" 40
check "the device comes back with the token it was given" 'grep -q "In the world Test world as owner" "$work/token.log"'

vworld rotate-certificate --yes >/dev/null
play rotated.log "opentown://127.0.0.1:$port" 40
check "a changed certificate is refused" 'grep -q "not the one this device met before" "$work/rotated.log" && ! grep -q "In the world" "$work/rotated.log"'
check "the server logged no errors" '! grep -q "\"level\": \"error\"" "$work/server.log"'
finish
