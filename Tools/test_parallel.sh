#!/bin/bash
# The PlayMode suite in several Unity processes at once, each on its own copy of the project.
#   Tools/test_parallel.sh [shards, default 4] [more arguments for `unity test`, such as -- -testCategory '!Slow']
set -u
root=$(cd "$(dirname "$0")/.." && pwd)
shards=4
if [[ ${1:-} =~ ^[1-9][0-9]*$ ]]; then shards=$1; shift; fi
base=$root/Builds/test-shards
mkdir -p "$base"
if ! mkdir "$base/lock" 2>/dev/null; then
    echo "Another run holds $base/lock (remove it if that run is gone)" >&2
    exit 2
fi

pids=()
# Killing `unity` alone would leave its editor running.
reap() { local child; for child in $(pgrep -P "$1"); do reap "$child"; done; kill "$1" 2>/dev/null; }
trap 'rmdir "$base/lock"' EXIT
trap 'for pid in ${pids[@]+"${pids[@]}"}; do reap "$pid"; done; exit 130' INT TERM
started=$(date +%s)

# Writes each shard's filter and the tests it is expected to run.
python3 -I - "$root" "$base" "$shards" "$@" <<'PY' || exit 2
import json, pathlib, re, statistics, sys
import xml.etree.ElementTree as ET
root, base, shards, extra = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]), int(sys.argv[3]), sys.argv[4:]
if any(a in ("--filter", "-testFilter", "--shard", "-o", "--output") for a in extra):
    sys.exit("--filter, --shard and --output are the script's own: run `unity test` for those")
wanted = [c for i, a in enumerate(extra) if a == "-testCategory" for c in extra[i + 1].split(";")]

# A test that opens a port but lacks the category still runs in the sequential shard.
opens_port = re.compile(r"\.Net\.(Host|Join)\(|JoinWorld\(|TcpListener\(|TcpClient\(|Dial\(|Game\.Server = |Panels\.Network\(|keys\.tabKey")
tests = {}
for source in sorted((root / "Assets/Tests").rglob("*.cs")):
    text = re.sub(r"^\s*//.*$", "", source.read_text(encoding="utf-8-sig"), flags=re.M)
    classes = [(m.start(), m.group(1)) for m in re.finditer(r"^    (?:public |internal |partial |static |sealed |abstract )*class (\w+)", text, re.M)]
    found = list(re.finditer(r"((?:^[ \t]*\[.*\]\s*\n)+)[ \t]*(?:public\s+)?[\w<>\[\]]+\s+(\w+)\s*\(", text, re.M))
    for i, m in enumerate(found):
        attributes, name = m.group(1), m.group(2)
        if not re.search(r"[\[,]\s*(UnityTest|Test|TestCase|TestCaseSource|Theory)\b", attributes):
            continue
        owner = [c for at, c in classes if at < m.start()][-1]
        categories = re.findall(r'Category\("(\w+)"\)', attributes)
        body = text[m.end():found[i + 1].start() if i + 1 < len(found) else len(text)]
        body = re.split(r"^        \}", body, flags=re.M)[0]
        network = "Network" in categories
        if not network and opens_port.search(body):
            print(f"note: {name} looks like it opens a port; add [Category(\"Network\")]")
            network = True
        tests[f"{owner}.{name}"] = (categories, network)

def chosen(categories):
    include = [c for c in wanted if not c.startswith("!")]
    exclude = [c[1:] for c in wanted if c.startswith("!")]
    return (not include or any(c in categories for c in include)) and not any(c in categories for c in exclude)

times = {}
for results in (root / "test-results.xml", base / "timings.json"):
    if not results.exists():
        continue
    if results.suffix == ".json":
        times.update(json.loads(results.read_text()))
    else:
        for case in ET.parse(results).iter("test-case"):
            times[case.get("classname").split(".")[-1] + "." + case.get("methodname")] = float(case.get("duration"))
typical = statistics.median(times.values()) if times else 1
cost = lambda key: times.get(key, typical)

# Shard 1 takes every port-opening test, in turn; the rest go to whichever shard has the least to do.
plan = [[] for _ in range(shards)]
load = [0.0] * shards
selected = [k for k, (categories, _) in tests.items() if chosen(categories)]
for key in sorted(selected, key=lambda k: (not tests[k][1], -cost(k), k)):
    to = 0 if tests[key][1] else load.index(min(load))
    plan[to].append(key)
    load[to] += cost(key)

pattern = lambda key: r"\." + key.replace(".", r"\.") + r"(\(|$)"
# Shard 1 is "all the others", so a test this script failed to find still runs, and shows up as unexpected.
filters = [";".join("!" + pattern(k) for keys in plan[1:] for k in keys)] + [";".join(map(pattern, keys)) for keys in plan[1:]]
(base / "plan.json").write_text(json.dumps({"plan": plan, "filters": filters}))
print(f"{len(selected)} tests in {shards} shards, expected seconds: " + " ".join(f"{s:.0f}" for s in load))
PY

for ((n = 1; n <= shards; n++)); do
    dir=$base/$n
    rm -f "$dir/test-results.xml" "$dir/exit"
    # An empty shard must not run: an empty filter would run the whole suite.
    filter=$(python3 -I -c 'import json,sys; p=json.load(open(sys.argv[1])); i=int(sys.argv[2])-1; print(p["filters"][i] if p["plan"][i] else "SKIP")' "$base/plan.json" "$n")
    [[ $filter == SKIP ]] && continue
    mkdir -p "$dir"
    for part in Assets Packages ProjectSettings; do
        rsync -a --delete --exclude 'InitTestScene*' "$root/$part/" "$dir/$part/" || exit 2
    done
    # Kept between runs: Unity reimports only what changed.
    if [[ ! -d $dir/Library && -d $root/Library ]]; then
        cp -c -R "$root/Library" "$dir/Library" || exit 2
    fi
    /usr/bin/find "$dir/Assets" -maxdepth 1 -name 'InitTestScene*' -delete
    (
        unity test "$dir" --mode PlayMode --non-interactive --no-color -o "$dir/test-results.xml" ${filter:+--filter "$filter"} "$@" > "$dir/test.log" 2>&1
        echo $? > "$dir/exit"
    ) &
    pids+=($!)
done
wait

python3 -I - "$base" $(($(date +%s) - started)) <<'PY'
import collections, json, pathlib, sys
import xml.etree.ElementTree as ET
base, wall = pathlib.Path(sys.argv[1]), int(sys.argv[2])
plan = json.loads((base / "plan.json").read_text())["plan"]
seen, ran, failures, problems, passed = collections.Counter(), set(), [], [], 0
timings = json.loads((base / "timings.json").read_text()) if (base / "timings.json").exists() else {}
for n, keys in enumerate(plan, 1):
    if not keys:
        continue
    folder = base / str(n)
    results = folder / "test-results.xml"
    code = (folder / "exit").read_text().strip() if (folder / "exit").exists() else "?"
    if not results.exists():
        problems.append(f"shard {n} produced no results (exit {code}); see {folder}/test.log and {folder}/Logs/Editor.log")
        continue
    run = ET.parse(results).getroot()
    for case in run.iter("test-case"):
        key = case.get("classname").split(".")[-1] + "." + case.get("methodname")
        seen[case.get("fullname")] += 1
        ran.add(key)
        timings[key] = float(case.get("duration"))
        if case.get("result") == "Passed":
            passed += 1
        elif case.get("result") != "Skipped":
            failures.append((n, key, (case.findtext("failure/message") or case.get("result")).strip()))
    print(f"shard {n}: {run.get('total')} tests, {float(run.get('duration')):.0f} s of testing, exit {code}")
    if code != "0" and run.get("failed") == "0":
        problems.append(f"shard {n} exited {code}; see {folder}/test.log")
(base / "timings.json").write_text(json.dumps(timings))

expected = {key for keys in plan for key in keys}
for label, keys in (("did not run", expected - ran), ("ran but was not expected", ran - expected),
                    ("ran more than once", {name for name, count in seen.items() if count > 1})):
    problems += [f"{key} {label}" for key in sorted(keys)]
for n, key, message in failures:
    print(f"\nFAILED (shard {n}) {key}\n    " + message.replace("\n", "\n    "))
for problem in problems:
    print(f"PROBLEM: {problem}")
print(f"\n{sum(seen.values())} total, {passed} passed, {len(failures)} failed, {len(expected)} in the suite; {wall // 60} min {wall % 60} s")
sys.exit(1 if failures or problems else 0)
PY
