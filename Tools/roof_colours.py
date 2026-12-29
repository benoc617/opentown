#!/usr/bin/env python3
"""Reads each building's roof colour off the state's aerial photograph.

    python3 Tools/roof_colours.py MapData/cambridge/central-slice <cache folder>

For every building outline in <base>.json it takes the middle colour of the pixels inside the outline, leaving
out the darkest quarter (shadow), and writes <base folder>/roof-colours.json keyed by OpenStreetMap way id.
Tiles are fetched once into the cache folder, which should be outside the repository. Needs macOS `sips` to
decode them. Imagery: MassGIS 2025 aerial imagery, published with no restrictions on use.
"""
import json, math, os, statistics, struct, subprocess, sys, urllib.request

TILES = "https://tiles.arcgis.com/tiles/hGdibHYSPO59RG1h/arcgis/rest/services/Massachusetts_Aerial_Imagery_2025/MapServer/tile/{z}/{y}/{x}"
ZOOM, SIZE = 18, 256

if len(sys.argv) != 3:
    sys.exit("usage: python3 Tools/roof_colours.py <base> <cache folder>")
base, cache = sys.argv[1], sys.argv[2]
os.makedirs(cache, exist_ok=True)


def pixel(lat, lon):
    """Where a place falls on the whole map at this zoom, in pixels."""
    scale = 2 ** ZOOM * SIZE
    return (lon + 180) / 360 * scale, (1 - math.asinh(math.tan(math.radians(lat))) / math.pi) / 2 * scale


loaded = {}


def tile(x, y):
    """One tile as rows of (r, g, b), top row first; None if it can't be had."""
    if (x, y) not in loaded:
        jpg, bmp = f"{cache}/{ZOOM}-{x}-{y}.jpg", f"{cache}/{ZOOM}-{x}-{y}.bmp"
        try:
            if not os.path.exists(bmp):
                if not os.path.exists(jpg):
                    request = urllib.request.Request(TILES.format(z=ZOOM, x=x, y=y), headers={"User-Agent": "tile-sampler/1.0"})
                    open(jpg, "wb").write(urllib.request.urlopen(request, timeout=30).read())
                subprocess.run(["sips", "-s", "format", "bmp", jpg, "--out", bmp], check=True, capture_output=True)
            data = open(bmp, "rb").read()
            start, width, height, depth = struct.unpack_from("<I", data, 10)[0], *struct.unpack_from("<ii", data, 18), struct.unpack_from("<H", data, 28)[0] // 8
            stride = (width * depth + 3) // 4 * 4
            rows = [[(data[start + r * stride + c * depth + 2], data[start + r * stride + c * depth + 1], data[start + r * stride + c * depth]) for c in range(width)] for r in range(abs(height))]
            loaded[(x, y)] = rows[::-1] if height > 0 else rows
        except (OSError, subprocess.CalledProcessError, struct.error) as problem:
            print(f"  no tile {x},{y}: {problem}")
            loaded[(x, y)] = None
    return loaded[(x, y)]


def inside(p, ring):
    hit = False
    for (ax, ay), (bx, by) in zip(ring, ring[1:] + ring[:1]):
        if (ay > p[1]) != (by > p[1]) and p[0] < ax + (bx - ax) * (p[1] - ay) / (by - ay):
            hit = not hit
    return hit


colours = {}
for way in json.load(open(base + ".json", encoding="utf-8"))["elements"]:
    if way["type"] != "way" or "building" not in way.get("tags", {}):
        continue
    ring = [pixel(g["lat"], g["lon"]) for g in way["geometry"][:-1]]
    if len(ring) < 3:
        continue
    seen = []
    for py in range(int(min(p[1] for p in ring)), int(max(p[1] for p in ring)) + 1):
        for px in range(int(min(p[0] for p in ring)), int(max(p[0] for p in ring)) + 1):
            if inside((px + 0.5, py + 0.5), ring):
                rows = tile(px // SIZE, py // SIZE)
                if rows:
                    seen.append(rows[py % SIZE][px % SIZE])
    if len(seen) < 12:
        continue
    lit = sorted(seen, key=sum)[len(seen) // 4:]
    colours[str(way["id"])] = [round(statistics.median(c[i] for c in lit) / 255, 3) for i in range(3)]

out = base.rsplit("/", 1)[0] + "/roof-colours.json"
json.dump({"source": "MassGIS 2025 aerial imagery (no restrictions on use), sampled at zoom 18", "colours": colours}, open(out, "w", encoding="utf-8"), indent=0)
print(f"{len(colours)} roof colours written to {out}")
