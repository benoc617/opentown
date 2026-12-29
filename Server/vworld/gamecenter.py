"""Checks Apple's proof of who a Game Center player is (GKLocalPlayer fetchItems(forIdentityVerificationSignature:))."""
import asyncio
import base64
import concurrent.futures
import hashlib
import hmac
import re
import struct
import time
import urllib.request

from .log import log
from .store import Refused

# Not a setting: whoever may choose this host can sign in as anyone. Matched whole, so that no userinfo,
# backslash or odd port can make the fetch go somewhere other than what was checked.
KEY_URL = re.compile(r"https://(?:[A-Za-z0-9-]+\.)+apple\.com(?::443)?/[!-~]*\Z")
FETCH_SECONDS, LARGEST_CERTIFICATE, CACHED_KEYS = 5, 16384, 8
FUTURE_SECONDS = 300
# DER: the rsaEncryption identifier, and what PKCS#1 v1.5 puts before a SHA-256 digest.
RSA_ENCRYPTION = bytes.fromhex("2a864886f70d010101")
SHA256_PREFIX = bytes.fromhex("3031300d060960864801650304020105000420")
UNCHECKED = "Game Center sign-in couldn't be checked; try again"


class _NoRedirects(urllib.request.HTTPRedirectHandler):
    """A redirect could leave apple.com, or https."""

    def redirect_request(self, *arguments):
        return None


def fetch_certificate(url):
    with urllib.request.build_opener(_NoRedirects).open(url, timeout=FETCH_SECONDS) as reply:
        data = reply.read(LARGEST_CERTIFICATE + 1)
    if len(data) > LARGEST_CERTIFICATE:
        raise ValueError("certificate too large")
    return data


def _element(data, at, tag):
    """(contents, end) of the DER element of this tag starting at `at`."""
    if at + 2 > len(data) or data[at] != tag:
        raise ValueError("not the certificate expected")
    length, start = data[at + 1], at + 2
    if length & 0x80:
        count = length & 0x7F
        if not 1 <= count <= 3:
            raise ValueError("bad length")
        length, start = int.from_bytes(data[start:start + count], "big"), start + count
    if start + length > len(data):
        raise ValueError("certificate ends early")
    return data[start:start + length], start + length


def public_key(certificate):
    """(modulus, exponent) from a DER certificate holding an RSA key."""
    tbs = _element(_element(certificate, 0, 0x30)[0], 0, 0x30)[0]
    at = _element(tbs, 0, 0xA0)[1] if tbs[:1] == b"\xa0" else 0
    # Serial number, signature algorithm, issuer, validity, subject.
    for tag in (0x02, 0x30, 0x30, 0x30, 0x30):
        at = _element(tbs, at, tag)[1]
    info = _element(tbs, at, 0x30)[0]
    algorithm, at = _element(info, 0, 0x30)
    if _element(algorithm, 0, 0x06)[0] != RSA_ENCRYPTION:
        raise ValueError("not an RSA key")
    bits = _element(info, at, 0x03)[0]
    numbers = _element(bits[1:], 0, 0x30)[0]
    modulus, at = _element(numbers, 0, 0x02)
    n, e = int.from_bytes(modulus, "big"), int.from_bytes(_element(numbers, at, 0x02)[0], "big")
    if not 2048 <= n.bit_length() <= 8192 or not 3 <= e < 1 << 32:
        raise ValueError("unsuitable RSA key")
    return n, e


def signed_by(key, data, signature):
    """RSASSA-PKCS1-v1_5 with SHA-256."""
    n, e = key
    size = (n.bit_length() + 7) // 8
    number = int.from_bytes(signature, "big")
    if len(signature) != size or number >= n:
        return False
    tail = SHA256_PREFIX + hashlib.sha256(data).digest()
    expected = b"\x00\x01" + b"\xff" * (size - len(tail) - 3) + b"\x00" + tail
    return hmac.compare_digest(pow(number, e, n).to_bytes(size, "big"), expected)


class GameCenter:
    def __init__(self, settings, fetch=fetch_certificate):
        self.bundle_ids, self.max_age = settings["bundle_ids"], settings["max_age_minutes"] * 60
        self.fetch = fetch
        self.keys = {}
        # Its own threads, so slow fetches can't starve other blocking work.
        self.pool = concurrent.futures.ThreadPoolExecutor(4, "game-center")

    async def verify(self, player_id, secret):
        """Returns only if Apple signed this player id, for one of our apps, lately."""
        if not self.bundle_ids:
            raise Refused("This world doesn't take Game Center sign-in")
        url, stamp, salt, signature = self._parts(player_id, secret)
        age = time.time() - stamp / 1000
        if not -FUTURE_SECONDS <= age <= self.max_age:
            raise Refused("That Game Center sign-in is out of date; check the device's clock and try again")
        key = await self._key(url)
        signed = [player_id.encode("utf-8") + bundle.encode("utf-8") + struct.pack(">Q", stamp) + salt
                  for bundle in self.bundle_ids]
        if not any(signed_by(key, data, signature) for data in signed):
            raise Refused(UNCHECKED)

    @staticmethod
    def _parts(player_id, secret):
        try:
            url, stamp, salt, signature = secret.split("\n")
            if not player_id or not player_id.isprintable() or not re.match(r"[0-9]{1,19}\Z", stamp) or not KEY_URL.match(url):
                raise ValueError
            return url, int(stamp), base64.b64decode(salt, validate=True), base64.b64decode(signature, validate=True)
        except ValueError:
            raise Refused(UNCHECKED) from None

    async def _key(self, url):
        key = self.keys.get(url)
        if key is None:
            try:
                key = public_key(await asyncio.get_running_loop().run_in_executor(self.pool, self.fetch, url))
            except Exception as problem:  # the network and a stranger's bytes can fail in many ways
                log("game_center_key_failed", "warning", url=url[:200], error=repr(problem)[:200])
                raise Refused(UNCHECKED) from None
            if len(self.keys) >= CACHED_KEYS:
                del self.keys[next(iter(self.keys))]
            self.keys[url] = key
        return key

    def close(self):
        self.pool.shutdown(wait=False, cancel_futures=True)
