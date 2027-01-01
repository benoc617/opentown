#!/bin/bash
# Records the game's demo lap on a connected iPad with Instruments and prints where the time went.
#
#   Tools/profile_ipad.sh "<device name>" [seconds, default 30] [template, default "Game Performance"]
#
# OPENTOWN_BATCHED=1 in this script's own environment is passed on, to profile the town batched as it used to be.
#
# The game must be installed on the iPad, which must be awake and unlocked. Xcode must have been opened
# once with the iPad attached, or `xcrun xctrace list devices` shows it as offline. The trace is kept in
# Builds/traces and opens in Instruments. See docs/runbook.md, "Profiling".
set -u
name="${1:?device name, as xcrun xctrace list devices gives it}"
seconds="${2:-30}"
template="${3:-Game Performance}"
bundle="${OPENTOWN_BUNDLE_ID:?set OPENTOWN_BUNDLE_ID to the bundle id of the installed game}"
cd "$(dirname "$0")/.." || exit 1
mkdir -p Builds/traces
trace="Builds/traces/$(date +%Y%m%d-%H%M%S)-$(git rev-parse --short HEAD).trace"
log="${trace%.trace}.log"

# After an iPad is plugged in again the profiler counts it offline until Xcode has seen it.
if ! xcrun xctrace list devices 2>&1 | sed -n '/^== Devices ==/,/^== Devices Offline/p' | grep -qF "$name"; then
    open -g -a Xcode
    for wait in $(seq 1 12); do
        sleep 10
        xcrun xctrace list devices 2>&1 | sed -n '/^== Devices ==/,/^== Devices Offline/p' | grep -qF "$name" && break
    done
fi

# The demo plays by itself, so every recording is of the same busy minute.
xcrun devicectl device process launch --device "$name" --terminate-existing --console \
    --environment-variables "{\"OPENTOWN_DEMO\":\"1\",\"OPENTOWN_STATS\":\"1\",\"OPENTOWN_BATCHED\":\"${OPENTOWN_BATCHED:-0}\"}" "$bundle" > "$log" 2>&1 &
game=$!
sleep 40
if grep -qa "ERROR" "$log"; then
    grep -a -A2 "ERROR" "$log" | head -4
    echo "The game did not start. Is the iPad awake and unlocked?"
    exit 1
fi
# The recorder has hung on a device newer than this Xcode: give it a minute past its time, then stop it.
xcrun xctrace record --device "$name" --template "$template" --attach OpenTown --time-limit "${seconds}s" --output "$trace" > "${trace%.trace}.record" 2>&1 &
recorder=$!
for tick in $(seq 1 $((seconds + 60))); do kill -0 "$recorder" 2>/dev/null || break; sleep 1; done
if kill -0 "$recorder" 2>/dev/null; then
    kill -9 "$recorder"
    echo "The recorder did not finish and was stopped: there is no trace, only the game's own readout."
fi
tail -2 "${trace%.trace}.record"
# One more of the game's own lines after the profiler has let go: attached, it slows the game.
sleep 65
kill "$game" 2>/dev/null
# Leave the iPad playing normally, not driving itself.
xcrun devicectl device process launch --device "$name" --terminate-existing "$bundle" > /dev/null 2>&1
echo "The game's own readout (the last line is without the profiler attached):"
grep -a "^VITALS" "$log" | tail -3
echo
[ -d "$trace" ] && python3 Tools/profile_summary.py "$trace"
echo
echo "Trace: $trace (open it in Instruments for the timeline)"
