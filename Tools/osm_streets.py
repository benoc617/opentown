#!/usr/bin/env python3
"""Works out the junctions and streets of a stretch of town from the OpenStreetMap extract and adds them to
the patch file, so a district can be extended without typing every corner in by hand.

    python3 Tools/osm_streets.py MapData/cambridge/central-slice '<outline>' ['<outline>' ...]

Each outline is a JSON list of (u, l) corners, the same coordinates the patch file uses. Streets inside any
of them are added; junctions the patch already has are reused, and nothing already there is changed. Run
`Tools/osm_import.py` afterwards and look at the preview: this picks streets by rule, and the patch is still
where a wrong choice is put right by hand.
"""
import json, math, re, sys

if len(sys.argv) < 3:
    sys.exit(__doc__)
base = sys.argv[1]
outlines = [json.loads(text) for text in sys.argv[2:]]
osm = json.load(open(base + ".json", encoding="utf-8"))["elements"]
patch = json.load(open(base + ".patch.json", encoding="utf-8"))

MAJOR = {"primary", "secondary", "tertiary"}
MINOR = {"residential", "unclassified", "living_street"}
# Courts and ways inside an estate or a campus: not streets anyone drives along.
LANES = re.compile(r"\b(Place|Court|Way|Terrace|Road|Square|Extension|Park|Alley|Lane)$")
JOIN = 16  # real metres within which two meeting points are one junction


def metres(lat, lon):
    return (lon + 71.1036) * 82255, (lat - 42.3654) * 111132


def along_across(lat, lon):
    x, y = metres(lat, lon)
    return 0.788 * x - 0.616 * y, 0.616 * x + 0.788 * y


ways = [e for e in osm if e["type"] == "way"]
avenue = sorted({along_across(g["lat"], g["lon"]) for w in ways
                 if w["tags"].get("name") == "Massachusetts Avenue" and "highway" in w["tags"] for g in w["geometry"]})


def drift(u):
    for (u0, v0), (u1, v1) in zip(avenue, avenue[1:]):
        if u0 <= u <= u1:
            return v0 + (v1 - v0) * (u - u0) / max(u1 - u0, 1e-6)
    return avenue[0][1] if u < avenue[0][0] else avenue[-1][1]


def ul(point):
    u, v = along_across(*point)
    return u, v - drift(u)


def inside(p, ring):
    hit = False
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        if (az > p[1]) != (bz > p[1]) and p[0] < ax + (bx - ax) * (p[1] - az) / (bz - az):
            hit = not hit
    return hit


def wanted(p):
    return any(inside(p, ring) for ring in outlines)


streets = []
for way in ways:
    tags = way["tags"]
    kind, name = tags.get("highway"), tags.get("name")
    if not name or kind not in MAJOR | MINOR or (kind in MINOR and LANES.search(name)):
        continue
    line = [(round(g["lat"], 6), round(g["lon"], 6)) for g in way["geometry"]]
    if tags.get("oneway") == "-1":
        line.reverse()
    if any(wanted(ul(p)) for p in line):
        streets.append({"name": name, "line": line, "major": kind in MAJOR, "oneway": tags.get("oneway") in ("yes", "-1")})

# A junction is a point two streets of different names share, or where a street hands over to another way.
seen = {}
for street in streets:
    for i, p in enumerate(street["line"]):
        seen.setdefault(p, set()).add((street["name"], i in (0, len(street["line"]) - 1)))
meets = {p for p, users in seen.items() if len({name for name, _ in users}) > 1}

had = {key: tuple(node["ul"]) for key, node in patch["nodes"].items() if "ul" in node}
spots = []  # [(u, l), key or None, major]


def spot(p, major):
    here = ul(p)
    near = min(had.items(), key=lambda entry: math.dist(entry[1], here), default=None)
    if near and math.dist(near[1], here) < JOIN * 1.5:
        found = next((s for s in spots if s[1] == near[0]), None)
        if not found:
            found = [near[1], near[0], major]
            spots.append(found)
        return found
    if not wanted(here):
        return None
    found = next((s for s in spots if math.dist(s[0], here) < JOIN), None)
    if not found:
        found = [here, None, major]
        spots.append(found)
    found[2] = found[2] and major
    return found


# A street is often several ways end to end, so each is walked as one line from junction to junction,
# whichever way its pieces were drawn. A side street keeps the direction it was drawn in.
links = {}
for name in sorted({street["name"] for street in streets}):
    pieces = [street for street in streets if street["name"] == name]
    major = any(street["major"] for street in pieces)
    onward = {}
    for street in pieces:
        for a, b in zip(street["line"], street["line"][1:]):
            onward.setdefault(a, set()).add(b)
            if major or not street["oneway"]:
                onward.setdefault(b, set()).add(a)
    for start in [p for p in onward if p in meets]:
        first = spot(start, major)
        if not first:
            continue
        for step in onward[start]:
            before, here, walked = start, step, 0
            while here not in meets or spot(here, major) is None or spot(here, major) is first:
                ahead = [p for p in onward.get(here, ()) if p != before]
                if len(ahead) != 1 or walked > 400:
                    here = None
                    break
                before, here, walked = here, ahead[0], walked + 1
            if here is None:
                continue
            last = spot(here, major)
            if frozenset((id(first), id(last))) not in {frozenset(key) for key in links}:
                links[(id(first), id(last))] = (first, last, {"name": name, "major": major, "oneway": not major})

have = {frozenset(road[:2]) for road in patch["roads"]}
links = [link for link in links.values() if not (link[0][1] and link[1][1] and frozenset((link[0][1], link[1][1])) in have)]
# A street that leads nowhere would strand whatever drove down it.
while True:
    ends = {}
    for a, b, _ in links:
        for s in (a, b):
            ends[id(s)] = ends.get(id(s), 0) + 1
    stubs = [link for link in links if any(not s[1] and ends[id(s)] < 2 for s in link[:2])]
    if not stubs:
        break
    links = [link for link in links if link not in stubs]

used, names = {}, {}
for a, b, street in links:
    for s in (a, b):
        names.setdefault(id(s), set()).add(street["name"])
for a, b, street in links:
    for s in (a, b):
        if s[1] is None:
            tag = "_".join(sorted(re.sub(r"[^a-z]", "", n.lower().replace(" street", "").replace(" avenue", "")) for n in names[id(s)]))[:40]
            used[tag] = used.get(tag, 0) + 1
            s[1] = f"{tag}_{used[tag]}" if used[tag] > 1 or tag in patch["nodes"] else tag
            patch["nodes"][s[1]] = {"ul": [round(s[0][0]), round(s[0][1])], **({"signal": True} if s[2] and len(names[id(s)]) > 1 else {})}
    # A side street is one lane with slim sidewalks, as the patch already has them: at this scale two lanes
    # would leave no room for the houses along it.
    patch["roads"].append([a[1], b[1], street["name"]] + ([] if street["major"] else ["oneway", "narrow"]) + (["oneway"] if street["major"] and street["oneway"] else []))

# Every junction needs a way in and a way out, or traffic piles up in it or never reaches it. Where the
# one-way side streets leave one without, the last of them to arrive is turned round.
for _ in range(len(patch["roads"])):
    out, into = {}, {}
    for road in patch["roads"]:
        one = "oneway" in road
        out.setdefault(road[0], []).append(road)
        into.setdefault(road[1], []).append(road)
        if not one:
            out.setdefault(road[1], []).append(road)
            into.setdefault(road[0], []).append(road)
    stuck = next((key for key in patch["nodes"] if key not in had and (not out.get(key) or not into.get(key)) and (out.get(key) or into.get(key))), None)
    if stuck is None:
        break
    road = next(r for r in (into.get(stuck) or []) + (out.get(stuck) or []) if "oneway" in r and "narrow" in r)
    road[0], road[1] = road[1], road[0]

json.dump(patch, open(base + ".patch.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(f"{len(links)} stretches of {len({street['name'] for _, _, street in links})} streets added, at {sum(1 for key in patch['nodes'] if key not in had)} new junctions")
