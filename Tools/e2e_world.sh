#!/bin/sh
# Joins the real game to the real world server on this machine, over TLS: wake it through a stand-in wake
# address, claim as owner, come back by token, and be refused after the server's certificate changes.
# Needs the Mac build (docs/runbook.md).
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

# Interrupted or not, this device's own list of worlds goes back.
trap 'rm -f "$worlds"; [ -e "$work/Worlds.json.kept" ] && cp "$work/Worlds.json.kept" "$worlds"; kill "${server:-}" "${waker:-}" 2>/dev/null' INT TERM

vworld() { (cd "$root/Server" && python3 -m vworld --config "$work/server.json" "$@"); }
check() { if eval "$2"; then echo "ok    $1"; else echo "FAIL  $1"; failed=1; fi; }
play() { # play <log> <link> <seconds>
    "$game" -batchmode -nographics -logFile "$work/$1" -join "$2" & pid=$!
    sleep "$3"; kill $pid 2>/dev/null; sleep 4; kill -9 $pid 2>/dev/null
}
finish() {
    vworld shutdown >/dev/null 2>&1
    sleep 8; kill "$server" "$waker" 2>/dev/null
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
# A wake address as docs/vworld.md describes it: "starting" the first time it is asked, then where the world is.
python3 - "$((port + 4))" "$port" "$work/wake.log" <<'P' &
import hashlib, http.server, json, ssl, sys
asked = 0
def print_of(port):
    # The world's certificate as a wake address would report it: SHA-256 of what the server shows.
    return hashlib.sha256(ssl.PEM_cert_to_DER_cert(ssl.get_server_certificate(("127.0.0.1", port)))).hexdigest()
class Wake(http.server.BaseHTTPRequestHandler):
    def do_POST(self):
        global asked
        asked += 1
        good = self.headers.get("Authorization") == "Bearer e2e-key"
        answer = {"v": 1, "state": "failed", "message": "bad key"} if not good else {"v": 1, "state": "starting", "retry": 1} if asked == 1 else {"v": 1, "state": "ready", "host": "127.0.0.1", "port": int(sys.argv[2]), "fp": print_of(int(sys.argv[2]))}
        body = json.dumps(answer).encode()
        self.send_response(200 if good else 401)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)
        open(sys.argv[3], "a").write(answer["state"] + "\n")
    def log_message(self, *args): pass
http.server.HTTPServer(("127.0.0.1", int(sys.argv[1])), Wake).serve_forever()
P
waker=$!
(cd "$root/Server" && exec python3 -m vworld --config "$work/server.json" serve > "$work/server.log" 2>&1) & server=$!
for wait in $(seq 1 90); do curl -s -m 2 "http://127.0.0.1:$((port + 1))/readyz" | grep -q ready && break; sleep 1; done
check "the server starts the real game as its town" 'curl -s -m 2 "http://127.0.0.1:$((port + 1))/readyz" | grep -q ready'
[ "$failed" = 0 ] || finish

# The server only hands out https wake addresses, so the stand-in's is added to its link by hand.
link="$(vworld claim | python3 -c 'import json,sys; print(json.load(sys.stdin)["link"])')&wake=http%3A%2F%2F127.0.0.1%3A$((port + 4))%2F&key=e2e-key"
play claim.log "$link" 45
check "the game asks the wake address and waits while the world is starting" 'grep -q starting "$work/wake.log" && grep -q ready "$work/wake.log"'
check "the claim link lets the game in as owner, over TLS" 'grep -q "In the world Test world as owner" "$work/claim.log"'
check "the owner's device is told how the world stands" 'vworld members | grep -q "\"role\": \"owner\""'

play token.log "opentown://127.0.0.1:$port" 40
check "the device comes back with the token it was given" 'grep -q "In the world Test world as owner" "$work/token.log"'

# The same server under another name, as when a world met by its long link is later given a short one: the
# wake address vouches for the certificate, and the certificate brings the device's token with it.
play renamed.log "opentown://localhost:$port/?wake=http%3A%2F%2F127.0.0.1%3A$((port + 4))%2F&key=e2e-key" 40
check "under a new name the same certificate keeps the device its place as owner" 'grep -q "In the world Test world as owner" "$work/renamed.log" && grep -q "helps run" "$work/renamed.log"'

vworld rotate-certificate --yes >/dev/null
play rotated.log "opentown://localhost:$port" 40
check "a changed certificate is refused" 'grep -q "not the one this device met before" "$work/rotated.log" && ! grep -q "In the world" "$work/rotated.log"'
# Being let in is not staying in: the gateway checks every message a device sends against the layout it knows.
check "no device was dropped for what it sent" '! grep -qE "visit_error|Dropping a device" "$work/server.log"'
check "the server logged no errors" '! grep -q "\"level\": \"error\"" "$work/server.log"'
finish
