"""One JSON object per line on stdout, for `docker logs`, CloudWatch and friends."""
import collections
import json
import sys
import time

LEVELS = ("info", "warning", "error")
# What the management pages show; the full history is wherever stdout goes.
recent = collections.deque(maxlen=2000)


def stamp():
    return time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())


def log(event, level="info", **fields):
    record = {"ts": stamp(), "level": level, "event": event, **fields}
    recent.append(record)
    sys.stdout.write(json.dumps(record, default=str) + "\n")
    sys.stdout.flush()


def tail(level="info", count=200):
    """The newest records at this level or worse, newest first."""
    wanted = LEVELS[LEVELS.index(level):] if level in LEVELS else LEVELS
    return [record for record in reversed(recent) if record["level"] in wanted][:count]
