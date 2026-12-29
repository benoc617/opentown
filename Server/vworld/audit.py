"""Who did what to the world, one JSON object per line in the data folder."""
import json
import os

from .log import log, stamp

LARGEST = 1 << 20


class Audit:
    def __init__(self, folder):
        self.path = os.path.join(folder, "audit.jsonl")
        # Refusals from the game are kept apart: anyone playing can make them, as many as they like.
        self.refused = os.path.join(folder, "refused.jsonl")

    def record(self, who, action, **detail):
        entry = {"ts": stamp(), "who": who, "action": action, **detail}
        log("audit", who=who, action=action, **detail)
        path = self.refused if who.startswith("game ") and detail.get("result", "ok") != "ok" else self.path
        try:
            if os.path.exists(path) and os.path.getsize(path) > LARGEST:
                os.replace(path, path + ".1")
            with open(path, "a", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
                file.write(json.dumps(entry, default=str) + "\n")
        except OSError as problem:
            log("audit_failed", "error", error=str(problem))

    def tail(self, count=200):
        """Newest first: the latest actions, and the latest refusals among them."""
        entries = self._read(self.path, count) + self._read(self.refused, count // 4)
        return sorted(entries, key=lambda entry: entry.get("ts", ""), reverse=True)

    @staticmethod
    def _read(path, count):
        lines = []
        for part in (path + ".1", path):
            try:
                with open(part, encoding="utf-8") as file:
                    lines += file.readlines()
            except OSError:
                pass
        entries = []
        for line in reversed(lines[-count:]):
            try:
                entries.append(json.loads(line))
            except ValueError:
                pass
        return entries
