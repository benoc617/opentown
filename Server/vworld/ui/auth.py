"""Sign-in sessions, and the identity an Application Load Balancer vouches for."""
import base64
import json
import os
import re
import secrets
import subprocess
import tempfile
import time
import urllib.request

# Sessions live in memory: a restart signs everyone out.
MOST_SESSIONS = 20
KEY_ID = re.compile(r"[0-9a-f-]{36}\Z")


class Sessions:
    def __init__(self, idle, lifetime, clock=time.time):
        self.idle, self.lifetime, self.clock = idle, lifetime, clock
        self.all = {}

    def start(self, who, identity=None):
        now = self.clock()
        while len(self.all) >= MOST_SESSIONS:
            del self.all[min(self.all, key=lambda sid: self.all[sid]["seen"])]
        sid = secrets.token_urlsafe(32)
        self.all[sid] = {"who": who, "identity": identity, "csrf": secrets.token_urlsafe(32), "created": now, "seen": now, "flash": None}
        return sid, self.all[sid]

    def get(self, sid):
        session = self.all.get(sid)
        if session is None:
            return None
        now = self.clock()
        if now - session["seen"] > self.idle or now - session["created"] > self.lifetime:
            del self.all[sid]
            return None
        session["seen"] = now
        return session

    def end(self, sid):
        self.all.pop(sid, None)


def _decode(part):
    return base64.urlsafe_b64decode(part + "=" * (-len(part) % 4))


def _der(signature):
    """A JWT's r||s pair in the form openssl reads."""
    numbers = b""
    for value in (signature[:32], signature[32:]):
        value = value.lstrip(b"\0") or b"\0"
        if value[0] & 0x80:
            value = b"\0" + value
        numbers += bytes([2, len(value)]) + value
    return bytes([0x30, len(numbers)]) + numbers


class LoadBalancerIdentity:
    """Checks the `x-amzn-oidc-data` header. openssl does the ES256, which Python's library has none of."""

    def __init__(self, arn, users, folder, fetch=None):
        self.arn, self.users, self.folder = arn, users, folder
        self.fetch = fetch or self._fetch
        self.keys = {}

    def _fetch(self, key_id):
        region = self.arn.split(":")[3]
        with urllib.request.urlopen(f"https://public-keys.auth.elb.{region}.amazonaws.com/{key_id}", timeout=5) as reply:
            return reply.read(4096)

    def verify(self, token):
        """Who the load balancer says this is, or None. Blocks: run it off the event loop."""
        try:
            header_part, claims_part, signature_part = token.split(".")
            header, claims = json.loads(_decode(header_part)), json.loads(_decode(claims_part))
            signature = _decode(signature_part)
            # The signer is what ties the token to our load balancer: every ALB's keys verify.
            if header["alg"] != "ES256" or header["signer"] != self.arn or not KEY_ID.match(header["kid"]) or len(signature) != 64:
                return None
            if float(header.get("exp") or claims["exp"]) < time.time():
                return None
            if not self._signed(header["kid"], f"{header_part}.{claims_part}".encode("ascii"), signature):
                return None
            who = str(claims.get("email") or claims["sub"])
        except (ValueError, KeyError, TypeError, AttributeError, OSError, subprocess.SubprocessError):
            return None
        return who if not self.users or who in self.users else None

    def _signed(self, key_id, data, signature):
        if key_id not in self.keys:
            key = self.fetch(key_id)
            if len(self.keys) >= 8:
                self.keys.clear()
            self.keys[key_id] = key
        with tempfile.TemporaryDirectory(dir=self.folder) as folder:
            paths = {name: os.path.join(folder, name) for name in ("key", "signature", "data")}
            for name, content in (("key", self.keys[key_id]), ("signature", _der(signature)), ("data", data)):
                with open(paths[name], "wb") as file:
                    file.write(content)
            checked = subprocess.run(["openssl", "dgst", "-sha256", "-verify", paths["key"], "-signature", paths["signature"], paths["data"]],
                                     capture_output=True, timeout=10)
        return checked.returncode == 0
