"""One JSON object per line on stdout, for `docker logs`, CloudWatch and friends."""
import json
import sys
import time


def log(event, level="info", **fields):
    record = {"ts": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()), "level": level, "event": event, **fields}
    sys.stdout.write(json.dumps(record, default=str) + "\n")
    sys.stdout.flush()
