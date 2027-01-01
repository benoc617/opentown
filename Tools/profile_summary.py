#!/usr/bin/env python3
"""Summarises an Instruments trace of the game: where the processor's time went, by thread and by function,
and how busy the graphics chip was.

    python3 Tools/profile_summary.py <file.trace>

Reads the trace through `xcrun xctrace export`. Tools/profile_ipad.sh records one and calls this.
"""
import collections, re, subprocess, sys, xml.etree.ElementTree as ET

if len(sys.argv) != 2:
    sys.exit("usage: python3 Tools/profile_summary.py <file.trace>")
trace = sys.argv[1]


def rows(schema):
    """Each row of a table as {column: element}, with the export's id/ref shorthand followed."""
    out = subprocess.run(["xcrun", "xctrace", "export", "--input", trace, "--xpath", f'/trace-toc/run[@number="1"]/data/table[@schema="{schema}"]'],
                         capture_output=True, text=True).stdout
    if not out.strip():
        return
    seen = {}
    for row in ET.fromstring(out).iter("row"):
        for part in row.iter():
            if "id" in part.attrib:
                seen[part.attrib["id"]] = part
        yield {child.tag: seen.get(child.attrib.get("ref"), child) for child in row}, seen


def plain(name):
    """A function's name without its arguments or the generated suffix IL2CPP gives it."""
    name = re.sub(r"_m[0-9A-F]{40}.*$", "", name)
    return re.sub(r"\(.*$", "", name)[:70]


threads, leaves, ours = collections.Counter(), collections.Counter(), collections.Counter()
first = last = None
for row, seen in rows("time-profile"):
    if "OpenTown" not in row["thread"].attrib.get("fmt", ""):
        continue
    at, weight = int(row["sample-time"].text), int(row["weight"].text) / 1e6
    first, last = at if first is None else min(first, at), at if last is None else max(last, at)
    threads[re.sub(r" \(0x.*$| 0x.*$", "", row["thread"].attrib["fmt"])] += weight
    stack = row.get("tagged-backtrace")
    stack = stack if stack is None or len(stack) else seen.get(stack.attrib.get("ref"))
    frames = [seen.get(frame.attrib.get("ref"), frame).attrib.get("name", "?") for frame in stack.iter("frame")] if stack is not None else []
    if frames:
        leaves[plain(frames[0])] += weight
        # The nearest of the game's own functions to where the time was spent.
        own = next((plain(name) for name in frames if re.match(r"(OpenTown_)?[A-Z][A-Za-z]+_[A-Za-z_]+_m[0-9A-F]{40}", name) and "UnityEngine" not in name), None)
        if own:
            ours[own] += weight
if first is None:
    sys.exit("The trace has no processor samples for OpenTown")
wall = (last - first) / 1e6
print(f"{wall / 1000:.1f} s sampled; the game's threads used {sum(threads.values()):.0f} ms of processor, {sum(threads.values()) / wall * 100:.0f}% of one core\n")
print("By thread (share of one core):")
for name, spent in threads.most_common(8):
    print(f"  {spent / wall * 100:5.1f}%  {name}")
print("\nWhere it was spent (the function on top):")
for name, spent in leaves.most_common(15):
    print(f"  {spent / wall * 100:5.1f}%  {name}")
print("\nBy the game's own function nearest the work:")
for name, spent in ours.most_common(15):
    print(f"  {spent / wall * 100:5.1f}%  {name}")

spans, begin, end = collections.defaultdict(list), None, None
for row, seen in rows("metal-gpu-intervals"):
    if "process" not in row or "OpenTown" not in row["process"].attrib.get("fmt", ""):
        continue
    start, length = int(row["start-time"].text), int(row["duration"].text)
    begin, end = start if begin is None else min(begin, start), start + length if end is None else max(end, start + length)
    spans[row["gpu-channel-name"].attrib.get("fmt", "?") if "gpu-channel-name" in row else "?"].append((start, start + length))
if begin is not None:
    print(f"\nGraphics chip, over {(end - begin) / 1e9:.1f} s (share of the time each stage had work of the game's in hand):")
    for name, pieces in sorted(spans.items(), key=lambda entry: -len(entry[1])):
        # Intervals overlap and nest, so count the time covered, not the sum.
        covered, upto = 0, begin
        for start, stop in sorted(pieces):
            covered, upto = covered + max(0, stop - max(start, upto)), max(upto, stop)
        print(f"  {covered / (end - begin) * 100:5.1f}%  {name}")
else:
    print("\nThe trace has no graphics intervals for OpenTown")
