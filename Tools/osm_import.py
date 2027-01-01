#!/usr/bin/env python3
"""Turns an OpenStreetMap extract and a patch file of hand choices into a district the game can build.

    python3 Tools/osm_import.py MapData/cambridge/central-slice

reads <base>.json (Overpass "out body geom") and <base>.patch.json, and writes
Assets/Resources/Maps/<name>.json and <base>.svg (a preview). Positions are scaled; building outlines are
scaled with them so a street wall stays a wall; heights are real.
"""
import json, math, sys, zlib

if len(sys.argv) != 2:
    sys.exit("usage: python3 Tools/osm_import.py <base>   (reads <base>.json and <base>.patch.json; run from the repo root)")
base = sys.argv[1]
name = base.rsplit("/", 1)[-1].split("-")[0]
try:
    osm = json.load(open(base + ".json", encoding="utf-8"))["elements"]
    patch = json.load(open(base + ".patch.json", encoding="utf-8"))
except (OSError, ValueError, KeyError) as problem:
    sys.exit(f"Can't read the extract or its patch file: {problem}")
missing = [key for key in ("scale", "origin", "areas", "coast", "gutters", "nodes", "roads", "alley", "towers", "buildings", "bus_stops", "labels") if key not in patch]
if missing:
    sys.exit(f"{base}.patch.json has no {', '.join(missing)}")
S, X0, Z0 = patch["scale"], patch["origin"]["x"], patch["origin"]["z"]
CLEAR = 9.4  # road centre to the nearest wall: lane, kerb, sidewalk and street furniture
NARROW = 6.6  # the same for a one-lane street with slimmer sidewalks


def metres(lat, lon):
    return (lon + 71.1036) * 82255, (lat - 42.3654) * 111132


def along_across(lat, lon):
    x, y = metres(lat, lon)
    return 0.788 * x - 0.616 * y, 0.616 * x + 0.788 * y


ways = [e for e in osm if e["type"] == "way"]
avenue = sorted({along_across(g["lat"], g["lon"]) for w in ways
                 if w["tags"].get("name") == "Massachusetts Avenue" and "highway" in w["tags"] for g in w["geometry"]})


if len(avenue) < 2:
    sys.exit("The extract has no Massachusetts Avenue to measure from")


def drift(u):
    """How far the real avenue's centre line is off the straight axis at u, so the game's can be straight."""
    for (u0, v0), (u1, v1) in zip(avenue, avenue[1:]):
        if u0 <= u <= u1:
            return v0 + (v1 - v0) * (u - u0) / max(u1 - u0, 1e-6)
    return avenue[0][1] if u < avenue[0][0] else avenue[-1][1]


def warp(gutters, tail=None):
    """A stretch-and-squeeze along one axis: scaled overall, but each street keeps the width the game needs.
    Everything between two streets is squeezed evenly, so buildings that touch still touch."""
    knots = sorted(k for at, real, game in gutters for k in ((at - real, S * at - game), (at, S * at), (at + real, S * at + game)))

    def to_game(value):
        if value <= knots[0][0]:
            return knots[0][1] + S * (value - knots[0][0])
        for (r0, g0), (r1, g1) in zip(knots, knots[1:]):
            if value <= r1:
                return g0 + (g1 - g0) * (value - r0) / (r1 - r0)
        return knots[-1][1] + (tail or S) * (value - knots[-1][0])
    return to_game


along = warp([(g["at"], g["real"], g.get("game", CLEAR)) for g in patch["gutters"]["along"]])
across = warp([(g["at"], g["real"], g.get("game", CLEAR)) for g in patch["gutters"]["across"]], patch["gutters"].get("across_tail"))


def place(u, l):
    return X0 + across(l), Z0 - along(u)


# Junctions and roads, as chosen by hand.
nodes, index = [], {}
for key, node in patch["nodes"].items():
    index[key] = len(nodes)
    if "near" in node:
        # A junction the rest of the town already has, found in the game as the nearest one to this point.
        nodes.append({"existing": -2, "x": node["near"][0], "z": node["near"][1], "signal": False, "ax": 0, "az": 1})
        continue
    if "existing" in node:
        nodes.append({"existing": node["existing"], "x": node["xz"][0], "z": node["xz"][1], "signal": False, "ax": 0, "az": 1})
        continue
    x, z = node["xz"] if "xz" in node else place(*node["ul"])
    ax, az = node.get("axis", [0, 1])
    nodes.append({"existing": -1, "x": round(x, 2), "z": round(z, 2), "signal": node.get("signal", False), "ax": ax, "az": az})
roads = [{"a": index[a], "b": index[b], "name": street, "oneWay": "oneway" in rest, "narrow": "narrow" in rest} for a, b, street, *rest in patch["roads"]]
segments = [((nodes[r["a"]]["x"], nodes[r["a"]]["z"]), (nodes[r["b"]]["x"], nodes[r["b"]]["z"]), NARROW if r["narrow"] else CLEAR) for r in roads]
alley = patch["alley"]
alley_ends = [(nodes[index[alley[k]]]["x"], nodes[index[alley[k]]]["z"]) for k in ("from", "to")]
segments.append((alley_ends[0], alley_ends[1], 2.6))
# Streets the rest of the town lays for itself, which buildings here must stand clear of all the same.
segments += [(tuple(a), tuple(b), rest[0] if rest else CLEAR) for a, b, *rest in patch.get("clear", [])]

# The headland's shore, from where it leaves the grid's own round to the river; closed here along those two lines.
coast = [tuple(p["xz"]) if "xz" in p else place(*p["ul"]) for p in patch["coast"]["points"]]
land = coast + [(coast[-1][0], coast[0][1])]


def ashore(p, ring=None):
    hit = False
    ring = ring or land
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        if (az > p[1]) != (bz > p[1]) and p[0] < ax + (bx - ax) * (p[1] - az) / (bz - az):
            hit = not hit
    return hit


# Railway lines, as far as they run over land, and the places streets cross them on the level.
tracks, crossings = [], []
for way in sorted((w for w in ways if w["tags"].get("railway") == "rail"), key=lambda w: w["id"]):
    line = []
    # Walked in short steps, so a long straight stretch is cut where it meets the shore and not at its last corner.
    fine = []
    for g, h in zip(way["geometry"], way["geometry"][1:]):
        steps = max(1, int(math.dist(along_across(g["lat"], g["lon"]), along_across(h["lat"], h["lon"])) / 12))
        fine += [(g["lat"] + (h["lat"] - g["lat"]) * i / steps, g["lon"] + (h["lon"] - g["lon"]) * i / steps) for i in range(steps)]
    fine.append((way["geometry"][-1]["lat"], way["geometry"][-1]["lon"]))
    for g in fine + [None]:
        at = None
        if g:
            u, v = along_across(*g)
            at = place(u, v - drift(u))
        if at and ashore(at):
            line.append(at)
            continue
        if len(line) > 1:
            tracks.append(line)
        line = []
for element in sorted((e for e in osm if e["type"] == "node" and e.get("tags", {}).get("railway") == "level_crossing"), key=lambda e: e["id"]):
    u, v = along_across(element["lat"], element["lon"])
    at = place(u, v - drift(u))
    if ashore(at) and all(math.dist(at, other) > 10 for other in crossings):
        crossings.append(at)
barriers = segments + [(a, b, 3.5) for line in tracks for a, b in zip(line, line[1:])]

stations = []
for station in patch.get("stations", []):
    x, z = place(station["u"], 0)
    stations.append({"name": station["name"], "x": X0 + station["side"] * (CLEAR + 4.5), "z": round(z, 2), "side": station["side"]})
parks = []
for park in patch.get("parks", []):
    x, z = place(*park["ul"])
    parks.append({"name": park["name"], "x": round(x, 1), "z": round(z, 1), "width": park["size"][0], "depth": park["size"][1], "court": park.get("court", False)})

towers = []
for tower in patch["towers"]:
    # On the avenue's west side at u, or anywhere by game coordinates; its door is in its east wall.
    x, z = tower["xz"] if "xz" in tower else (X0 - CLEAR - 9, round(place(tower["u"], 0)[1], 2))
    towers.append({"name": tower["name"], "business": tower.get("business", ""), "x": x, "z": z, "floors": tower["floors"],
                   "r": tower["color"][0], "g": tower["color"][1], "b": tower["color"][2]})
garages = [{"x": g["xz"][0], "z": g["xz"][1]} for g in patch.get("garages", [])]


def nearest_on(a, b, p):
    (ax, az), (bx, bz) = a, b
    dx, dz = bx - ax, bz - az
    t = max(0, min(1, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz)))
    return ax + dx * t, az + dz * t


def samples(ring):
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        steps = max(1, int(math.hypot(bx - ax, bz - az)))
        for i in range(steps):
            yield ax + (bx - ax) * i / steps, az + (bz - az) * i / steps


def intrusion(ring, segment):
    a, b, clear = segment
    worst = (0, None)
    for p in samples(ring):
        q = nearest_on(a, b, p)
        gap = math.hypot(p[0] - q[0], p[1] - q[1])
        if clear - gap > worst[0]:
            worst = (clear - gap, q)
    return worst


def simplify(ring, tolerance=0.5):
    """Drops corners that stand less than the tolerance off the line between their neighbours."""
    ring = list(ring)
    changed = True
    while changed and len(ring) > 4:
        changed = False
        for i in range(len(ring)):
            a, p, b = ring[i - 1], ring[i], ring[(i + 1) % len(ring)]
            q = nearest_on(a, b, p) if a != b else a
            if math.hypot(p[0] - q[0], p[1] - q[1]) < tolerance:
                del ring[i]
                changed = True
                break
    return ring


def area(ring):
    return abs(sum(ax * bz - bx * az for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]))) / 2


def inside(p, ring):
    hit = False
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        if (az > p[1]) != (bz > p[1]) and p[0] < ax + (bx - ax) * (p[1] - az) / (bz - az):
            hit = not hit
    return hit


def overlaps(one, other):
    def shrunk(ring):
        cx, cz = sum(p[0] for p in ring) / len(ring), sum(p[1] for p in ring) / len(ring)
        return [(cx + (x - cx) * 0.9, cz + (z - cz) * 0.9) for x, z in ring]
    one, other = shrunk(one), shrunk(other)
    return any(inside(p, other) for p in samples(one)) or any(inside(p, one) for p in samples(other))


PALETTE = [(0.62, 0.33, 0.27), (0.7, 0.42, 0.32), (0.55, 0.3, 0.28), (0.78, 0.72, 0.62), (0.66, 0.64, 0.6),
           (0.74, 0.55, 0.42), (0.52, 0.44, 0.4), (0.82, 0.78, 0.7)]
special = patch["buildings"]["by_name"]

# The city's own record of each building's outside: wall, roof, storeys and age. Optional; without it the
# importer falls back on OpenStreetMap's tags and then on a rule.
WALLS = (("frame-clap", "siding"), ("alum", "siding"), ("vinyl", "siding"), ("brick", "brick"), ("wood sh", "shingle"), ("wood-sh", "shingle"),
         ("asb", "shingle"), ("ashalt", "shingle"), ("asphalt", "shingle"), ("stucco", "stucco"), ("concr", "stone"), ("stone", "stone"),
         ("precast", "stone"), ("metal-glass", "glass"), ("glass", "glass"))
ROOFS = (("gable", "gable"), ("gambrel", "gable"), ("hip", "hip"), ("mansard", "mansard"), ("flat", "flat"), ("shed", "flat"))
ROOFING = (("slate", "slate"), ("asp", "asphalt"), ("tar", "membrane"), ("rubber", "membrane"), ("roll", "membrane"), ("metal", "metal"), ("tile", "tile"))


def match(table, value):
    value = (value or "").lower()
    return next((kind for prefix, kind in table if value.startswith(prefix)), None)


records = []
try:
    for record in json.load(open(base.rsplit("/", 1)[0] + "/" + patch.get("assessing", "assessing-fy2026.json"), encoding="utf-8")):
        records.append((along_across(float(record["latitude"]), float(record["longitude"])), record))
except OSError:
    print("No assessing records beside the extract: wall and roof kinds will come from a rule")


# Roof colours read off the state's aerial photograph by Tools/roof_colours.py, keyed by way id. Optional.
try:
    tones = json.load(open(base.rsplit("/", 1)[0] + "/roof-colours.json", encoding="utf-8"))["colours"]
except OSError:
    tones = {}


def assessed(points, middle):
    """What the city records for the building on this outline: the commonest answer among its records."""
    mine = [record for at, record in records if inside(at, points)]
    if not mine:
        near = min(records, key=lambda entry: math.hypot(entry[0][0] - middle[0], entry[0][1] - middle[1]), default=None)
        mine = [near[1]] if near and math.hypot(near[0][0] - middle[0], near[0][1] - middle[1]) < 12 else []

    def commonest(values):
        values = [value for value in values if value]
        # In the records' own order: a set's order changes from run to run, and so did a tie.
        return max(dict.fromkeys(values), key=values.count) if values else None

    def number(key):
        values = [float(record[key]) for record in mine if record.get(key, "").replace(".", "").isdigit()]
        return max(values) if values else None
    return {"wall": commonest(match(WALLS, record.get("exterior_walltype")) for record in mine),
            "roof": commonest(match(ROOFS, record.get("exterior_rooftype")) for record in mine),
            "roofing": commonest(match(ROOFING, record.get("exterior_roofmaterial")) for record in mine),
            "storeys": number("exterior_numstories"), "year": number("condition_yearbuilt")} if mine else {}


TINTS = {"brick": [(0.62, 0.33, 0.27), (0.7, 0.42, 0.32), (0.55, 0.3, 0.28), (0.74, 0.55, 0.42), (0.52, 0.34, 0.3), (0.66, 0.36, 0.26)],
         "siding": [(0.9, 0.88, 0.8), (0.72, 0.78, 0.82), (0.74, 0.8, 0.7), (0.92, 0.86, 0.62), (0.94, 0.94, 0.92), (0.62, 0.66, 0.74), (0.82, 0.7, 0.62), (0.58, 0.64, 0.58)],
         "shingle": [(0.45, 0.36, 0.28), (0.55, 0.5, 0.42), (0.35, 0.4, 0.36), (0.6, 0.56, 0.5), (0.5, 0.3, 0.25), (0.4, 0.44, 0.5)],
         "stucco": [(0.88, 0.84, 0.74), (0.8, 0.76, 0.7), (0.9, 0.88, 0.82)],
         "stone": [(0.78, 0.72, 0.62), (0.66, 0.64, 0.6), (0.82, 0.78, 0.7), (0.6, 0.6, 0.62)],
         "glass": [(0.5, 0.6, 0.65), (0.42, 0.5, 0.56)]}
SHAPES = {"gabled": "gable", "gambrel": "gable", "hipped": "hip", "mansard": "mansard", "flat": "flat"}
HOMES = ("house", "residential", "detached", "apartments", "semidetached_house", "terrace", "dormitory")
SIDING = [(0.9, 0.88, 0.8), (0.72, 0.78, 0.82), (0.74, 0.8, 0.7), (0.92, 0.86, 0.62), (0.94, 0.94, 0.92), (0.62, 0.66, 0.74), (0.82, 0.7, 0.62)]
found = []
for way in ways:
    tags = way["tags"]
    # A domestic garage or a shed is left out; a car park tagged as a garage is a building like any other.
    if "building" not in tags or (tags["building"] in ("garage", "garages", "shed", "roof", "carport") and tags.get("parking") != "multi-storey"):
        continue
    points = [along_across(g["lat"], g["lon"]) for g in way["geometry"][:-1]]
    if len(points) < 3:
        continue
    uc, vc = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
    lc = vc - drift(uc)
    if not any(inside((uc, lc), outline) for outline in patch["areas"]["outlines"]):
        continue
    x, z = place(uc, lc)
    ring = simplify([(px - x, pz - z) for px, pz in (place(u, v - vc + lc) for u, v in points)])
    if len(ring) < 3 or area(ring) < 30:
        continue
    levels = tags.get("building:levels")
    seed = zlib.crc32(str(way["id"]).encode())
    home = tags["building"] in HOMES or (tags["building"] == "yes" and abs(lc) > 45 and area(ring) < 260)
    city = assessed(points, (uc, vc))
    storeys = city.get("storeys") or (float(levels) if levels and levels.replace(".", "").isdigit() else None)
    height = min(storeys, 14) * 3.6 if storeys else (10.8 if home else (7.2, 10.8, 14.4)[seed % 3])
    choice = special.get(tags.get("name")) or special.get("#" + str(way["id"]), {})
    height = choice.get("height", height)
    use = "home" if home else "shop" if abs(lc) < 45 else "work"
    style = "stone" if "color" in choice or "kind" in choice else city.get("wall") or ("siding" if home and seed % 4 else "brick" if seed // 3 % len(PALETTE) in (0, 1, 2, 5, 6) or home else "stone")
    tint = TINTS[style][seed // 5 % len(TINTS[style])]
    roof = city.get("roof") or SHAPES.get(tags.get("roof:shape"), "flat")
    year = city.get("year") or 0
    era = "old" if 0 < year < 1930 else "new" if year > 1985 else "mid"
    found.append({"id": way["id"], "name": choice.get("label", tags.get("name", "")), "kind": choice.get("kind", ""), "x": x, "z": z, "ring": ring, "height": height,
                  "color": choice.get("color", tint), "area": area(ring), "use": use, "style": style,
                  "roof": roof, "roofing": city.get("roofing") or ("membrane" if roof == "flat" else "asphalt"), "era": era, "sourced": bool(city), "tone": tones.get(str(way["id"]), [-1, -1, -1])})

kept, dropped = [], 0
reserved = [[(t["x"] + dx, t["z"] + dz) for dx, dz in ((-9.6, -9.6), (9.6, -9.6), (9.6, 9.6), (-9.6, 9.6))] for t in towers + garages]
reserved += [[(t["x"] + dx, t["z"] + dz) for dx, dz in ((-5, -5), (5, -5), (5, 5), (-5, 5))] for t in stations]
reserved += [[(t["x"] + dx * t["width"] / 2, t["z"] + dz * t["depth"] / 2) for dx, dz in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for t in parks]
def settle(building, ring):
    """Moves a building clear of the streets. Returns where it ends up, or why it can't stay."""
    x, z, moved = building["x"], building["z"], 0
    for _ in range(8):
        for segment in barriers:
            deep, q = intrusion([(x + px, z + pz) for px, pz in ring], segment)
            if deep <= 0:
                continue
            away = (x - q[0], z - q[1])
            size = math.hypot(*away) or 1
            x, z, moved = x + away[0] / size * (deep + 0.05), z + away[1] / size * (deep + 0.05), moved + deep
    world = [(x + px, z + pz) for px, pz in ring]
    if moved > 14:
        return None, "moved"
    if any(intrusion(world, segment)[0] > 0.3 for segment in barriers):
        return None, "road"
    if not all(ashore(p) for p in world) or any(intrusion(world, (a, b, 2))[0] > 0 for a, b in zip(coast, coast[1:])):
        return None, "sea"
    if any(overlaps(world, other) for other in reserved + [k["world"] for k in kept]):
        return None, "overlap"
    return (x, z, world), ""


shrunk = 0
for building in sorted(found, key=lambda b: (not b["name"], -b["area"])):
    # The game's streets are wider than the real ones, so a building squeezed out by one is tried a little
    # smaller before it is given up: better a slimmer corner block than a gap.
    for scale in (1, 0.85, 0.72, 0.6):
        ring = [(px * scale, pz * scale) for px, pz in building["ring"]]
        placed, why = settle(building, ring)
        if placed:
            break
    if not placed:
        dropped += 1
        print(f"  dropped {building['id']} {building['name'] or '(unnamed)'}: {why}, {building['area']:.0f} m2 at ({building['x']:.0f}, {building['z']:.0f})")
        continue
    shrunk += scale < 1
    building.update(x=placed[0], z=placed[1], world=placed[2], ring=ring)
    kept.append(building)

def box(ring):
    """The tightest rectangle round an outline: its middle, half its length and width, and the long side's bearing."""
    best = None
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        length = math.hypot(bx - ax, bz - az)
        if length < 0.5:
            continue
        dx, dz = (bx - ax) / length, (bz - az) / length
        along = [px * dx + pz * dz for px, pz in ring]
        across = [-px * dz + pz * dx for px, pz in ring]
        size = (max(along) - min(along)) * (max(across) - min(across))
        if best is None or size < best[0]:
            best = (size, dx, dz, (max(along) + min(along)) / 2, (max(across) + min(across)) / 2, (max(along) - min(along)) / 2, (max(across) - min(across)) / 2)
    size, dx, dz, mid, side, half, wide = best
    if wide > half:
        dx, dz, mid, side, half, wide = -dz, dx, side, -mid, wide, half
    return size, [round(mid * dx - side * dz, 2), round(mid * dz + side * dx, 2), round(half, 2), round(wide, 2), round(math.degrees(math.atan2(dz, dx)), 1)]


# A pitched roof is only built on an outline that fills nearly all of its rectangle; an L or a T would leave
# roof hanging over nothing, so it stays flat.
pitched = 0
for building in kept:
    size, building["box"] = box(building["ring"])
    if building["roof"] != "flat" and (area(building["ring"]) / size < 0.88 or building["box"][3] < 2.5):
        building["roof"] = "flat"
    pitched += building["roof"] != "flat"

# Parking lots: paved areas with a row of bays marked down each long side where the lot is wide enough.
lots = []
for way in ways:
    if way["tags"].get("amenity") != "parking" or "building" in way["tags"] or len(way.get("geometry", [])) < 4:
        continue
    points = [along_across(g["lat"], g["lon"]) for g in way["geometry"][:-1]]
    uc, vc = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
    lc = vc - drift(uc)
    if not any(inside((uc, lc), outline) for outline in patch["areas"]["outlines"]):
        continue
    x, z = place(uc, lc)
    ring = simplify([(px - x, pz - z) for px, pz in (place(u, v - vc + lc) for u, v in points)])
    if len(ring) < 3 or area(ring) < 40:
        continue
    _, (cx, cz, half, wide, bearing) = box(ring)
    dx, dz = math.cos(math.radians(bearing)), math.sin(math.radians(bearing))
    lines = []
    if wide >= 5:
        for step in range(int(half * 2 / 2.6)):
            t = -half + 1.3 + step * 2.6
            for side in (-1, 1):
                ends = [(cx + dx * t - dz * a, cz + dz * t + dx * a) for a in (side * (wide - 0.3), side * (wide - 5))]
                if all(inside(end, ring) for end in ends):
                    lines += [round(c, 2) for end in ends for c in end]
    lots.append({"x": round(x, 2), "z": round(z, 2), "outline": [round(c, 2) for p in ring for c in p], "lines": lines})

# Named places: buildings by their own name, businesses by the point OpenStreetMap gives them, set on the frontage.
places = [{"x": round(b["x"], 1), "z": round(b["z"], 1), "y": round(b["height"] + 1.5, 1), "text": b["name"]} for b in kept if b["name"] in patch["labels"]["landmarks"]]
docks = []
for element in osm:
    tags = element.get("tags", {})
    if element["type"] != "node" or tags.get("amenity") != "bicycle_rental":
        continue
    u, v = along_across(element["lat"], element["lon"])
    l = v - drift(u)
    if -345 <= u <= 470 and abs(l) <= 34:
        side = 1 if l > 0 else -1
        docks.append({"x": X0 + side * 8.8, "z": round(place(u, l)[1], 1), "side": side})

stops = [{"x": X0 + stop["side"] * 8.8, "z": round(place(stop["u"], 0)[1], 1), "side": stop["side"]} for stop in patch["bus_stops"]]
out = {
    "name": name,
    "majors": patch["labels"]["major_streets"],
    "credit": "Map data \u00a9 OpenStreetMap contributors, available under the Open Database License",
    "nodes": nodes, "roads": roads, "towers": towers, "places": places, "docks": docks, "stops": stops, "stations": stations, "parks": parks, "lots": lots, "garages": garages,
    "rails": [{"line": [round(c, 2) for p in line for c in p]} for line in tracks],
    "crossings": [{"x": round(x, 2), "z": round(z, 2)} for x, z in crossings],
    "alley": {"name": alley["name"], "a": index[alley["from"]], "b": index[alley["to"]]},
    "buildings": [{"id": b["id"], "name": b["name"], "kind": b["kind"], "x": round(b["x"], 2), "z": round(b["z"], 2), "height": b["height"], "use": b["use"], "style": b["style"], "era": b["era"], "roof": b["roof"], "roofing": b["roofing"], "box": b["box"], "tr": b["tone"][0], "tg": b["tone"][1], "tb": b["tone"][2],
                   "r": b["color"][0], "g": b["color"][1], "b": b["color"][2],
                   "outline": [round(c, 2) for p in b["ring"] for c in p]} for b in kept],
}
json.dump(out, open(f"Assets/Resources/Maps/{name}.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
json.dump({"coast": [round(c, 2) for p in coast for c in p]}, open("Assets/Resources/Maps/coast.json", "w", encoding="utf-8"))

# Preview: north of the game's world at the top, one unit a metre.
xs = [p[0] for b in kept for p in b["world"]] + [n["x"] for n in nodes]
zs = [p[1] for b in kept for p in b["world"]] + [n["z"] for n in nodes]
xs += [p[0] for p in coast]
zs += [p[1] for p in coast]
left, right, bottom, top = min(xs) - 15, max(xs) + 15, min(zs) - 15, max(zs) + 15
svg = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{left} {-top} {right - left} {top - bottom}" width="{(right - left) * 4}" height="{(top - bottom) * 4}"><rect x="{left}" y="{-top}" width="100%" height="100%" fill="#6a9"/>']
for a, b, clear in segments:
    svg.append(f'<line x1="{a[0]}" y1="{-a[1]}" x2="{b[0]}" y2="{-b[1]}" stroke="{"#bbb" if clear > 5 else "#e9c"}" stroke-width="{16.5 if clear > 8 else 11.4 if clear > 5 else 5}" stroke-linecap="round"/>')
for a, b, clear in segments[:-1]:
    svg.append(f'<line x1="{a[0]}" y1="{-a[1]}" x2="{b[0]}" y2="{-b[1]}" stroke="#444" stroke-width="{10 if clear > 8 else 6}" stroke-linecap="round"/>')
for b in kept:
    fill = "#%02x%02x%02x" % tuple(int(c * 255) for c in b["color"])
    svg.append(f'<polygon points="{" ".join(f"{x:.1f},{-z:.1f}" for x, z in b["world"])}" fill="{fill}" stroke="#222" stroke-width="0.3"/>')
svg.append(f'<polyline points="{" ".join(f"{x:.1f},{-z:.1f}" for x, z in coast)}" fill="none" stroke="#fd0" stroke-width="2"/>')
for line in tracks:
    svg.append(f'<polyline points="{" ".join(f"{x:.1f},{-z:.1f}" for x, z in line)}" fill="none" stroke="#f33" stroke-width="1.5"/>')
for t in towers:
    svg.append(f'<rect x="{t["x"] - 9}" y="{-t["z"] - 9}" width="18" height="18" fill="#39f" stroke="#fff"/>')
for p in places:
    svg.append(f'<text x="{p["x"]}" y="{-p["z"]}" font-size="2.6" fill="#fff">{p["text"].replace("&", "&amp;").replace("<", "&lt;")}</text>')
open(base + ".svg", "w", encoding="utf-8").write("\n".join(svg) + "</svg>")
print(f"{sum(b['sourced'] for b in kept)} buildings matched to a city record; {pitched} with pitched roofs")
print(f"{len(lots)} parking lots")
print(f"{len(kept)} buildings kept ({shrunk} of them shrunk to fit), {dropped} dropped of {len(found)} in the area; {len(places)} named places; {len(nodes)} junctions, {len(roads)} roads")
