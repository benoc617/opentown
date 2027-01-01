"""Hostile input, limits and crashes: what must hold when something goes wrong."""
import asyncio
import base64
import hashlib
import io
import json
import os
import re
import shutil
import stat
import subprocess
import tarfile
import tempfile
import threading
import time
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from unittest import mock

from vworld import audit, config, gamecenter, gateway, probe, tls, wire
from vworld.store import Refused, World, write_atomically

from standin import game as standin

from . import harness
from .harness import Running, until

SERVER = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def der(tag, contents):
    length = len(contents)
    if length >= 128:
        size = (length.bit_length() + 7) // 8
        return bytes([tag, 0x80 | size]) + length.to_bytes(size, "big") + contents
    return bytes([tag, length]) + contents


def number(value):
    return der(0x02, value.to_bytes(value.bit_length() // 8 + 1, "big"))


MODULUS = (1 << 2047) + 12345


def certificate(n=MODULUS, e=65537, algorithm=gamecenter.RSA_ENCRYPTION):
    key = der(0x30, number(n) + number(e))
    info = der(0x30, der(0x30, der(0x06, algorithm)) + der(0x03, b"\0" + key))
    tbs = der(0x30, number(1) + der(0x30, b"") * 4 + info)
    return der(0x30, tbs)


def cube_root(value):
    low, high = 0, 1 << (value.bit_length() // 3 + 2)
    while low < high:
        middle = (low + high) // 2
        if middle ** 3 < value:
            low = middle + 1
        else:
            high = middle
    return low


class Certificates(unittest.TestCase):
    def test_hostile_certificates_and_forged_signatures_are_refused(self):
        self.assertEqual(gamecenter.public_key(certificate()), (MODULUS, 65537))
        hostile = {
            "empty": b"",
            "indefinite length": b"\x30\x80" + certificate()[4:],
            "length of four bytes": b"\x30\x84\xff\xff\xff\xff",
            "longer than the data": b"\x30\x83\xff\xff\xff\x00",
            "wrong outer type": b"\x31" + certificate()[1:],
            "not an RSA key": certificate(algorithm=bytes.fromhex("2a8648ce3d0201")),
            "even exponent": certificate(e=65536),
            "exponent one": certificate(e=1),
            "huge exponent": certificate(e=(1 << 32) + 1),
            "even modulus": certificate(n=MODULUS + 1),
            "modulus one": certificate(n=1),
        }
        for why, data in hostile.items():
            with self.assertRaises(ValueError, msg=why):
                gamecenter.public_key(data)

        # Bleichenbacher's forgery: for e=3 a cube root gives the right start, with rubbish after the digest.
        start = b"\x00\x01\xff\x00" + gamecenter.SHA256_PREFIX + hashlib.sha256(b"data").digest()
        forged = cube_root(int.from_bytes(start + bytes(256 - len(start)), "big")) ** 3
        self.assertEqual(forged.to_bytes(256, "big")[:len(start)], start)
        signature = cube_root(int.from_bytes(start + bytes(256 - len(start)), "big")).to_bytes(256, "big")
        self.assertFalse(gamecenter.signed_by(((1 << 2048) - 1, 3), b"data", signature))


class Fetching(unittest.TestCase):
    """The fetch itself, pointed at this machine; the rule about which addresses may be asked is elsewhere."""

    def setUp(self):
        class Handler(BaseHTTPRequestHandler):
            def do_GET(handler):
                if handler.path == "/moved":
                    handler.send_response(302)
                    handler.send_header("Location", "/key")
                    handler.end_headers()
                    return
                handler.send_response(200)
                handler.end_headers()
                if handler.path == "/slow":
                    try:
                        for _ in range(40):
                            handler.wfile.write(b"x")
                            time.sleep(0.05)
                    except OSError:
                        pass
                    return
                handler.wfile.write(bytes(gamecenter.LARGEST_CERTIFICATE + 1) if handler.path == "/big" else b"key")

            def log_message(handler, *arguments):
                pass

        server = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        threading.Thread(target=server.serve_forever, daemon=True).start()
        self.addCleanup(server.server_close)
        self.addCleanup(server.shutdown)
        self.url = f"http://127.0.0.1:{server.server_address[1]}"
        patch = mock.patch.dict(os.environ, {"no_proxy": "*"})
        patch.start()
        self.addCleanup(patch.stop)

    def test_redirects_large_replies_and_slow_ones_are_refused(self):
        self.assertEqual(gamecenter.fetch_certificate(self.url + "/key"), b"key")
        with mock.patch.object(gamecenter, "FETCH_SECONDS", 0.3):
            for path, problem in (("/moved", "302"), ("/big", "too large"), ("/slow", "too slow")):
                with self.assertRaisesRegex(Exception, problem, msg=path):
                    gamecenter.fetch_certificate(self.url + path)


class Checking(unittest.IsolatedAsyncioTestCase):
    async def test_a_check_has_an_overall_limit_and_only_so_many_run_at_once(self):
        release = threading.Event()
        self.addCleanup(release.set)
        checker = gamecenter.GameCenter({"bundle_ids": ["com.example.opentown"], "max_age_minutes": 15},
                                        lambda url: release.wait(5) and b"")
        self.addCleanup(checker.close)
        proof = "\n".join(("https://static.gc.apple.com/key.cer", str(int(time.time() * 1000)), "", ""))
        with mock.patch.object(gamecenter, "CHECK_SECONDS", 0.3), mock.patch.object(gamecenter, "MOST_CHECKS", 2):
            said = await asyncio.gather(*(checker.verify("T:x", proof) for _ in range(3)), return_exceptions=True)
        self.assertEqual([(type(problem), str(problem).split(";")[0]) for problem in said],
                         [(Refused, "Game Center sign-in couldn't be checked")] * 2
                         + [(gamecenter.Busy, "Too many Game Center sign-ins at once")])
        self.assertEqual(checker.checking, 0)


class Files(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = folder.name
        self.world = World.open(self.folder, "Test")
        _, number = self.world.invite(name="Ada")
        self.world.redeem(number, self.world.invitee(number, "Ada"))
        self.player = self.world.member("Ada")["id"]

    def test_numbers_the_game_could_not_read_are_never_stored(self):
        self.world.keep_character(self.player, '{"Cash": 7}')
        for value in ("NaN", "Infinity", "1e999", "-1e999", "1" + "0" * 400, str(1 << 63)):
            with self.assertRaises(Refused, msg=value[:20]):
                self.world.keep_character(self.player, f'{{"Cash": [{value}]}}')
        self.assertEqual(json.loads(self.world.character(self.player)), {"Cash": 7, "Id": self.player})

    def test_a_write_reaches_the_folder_as_well_as_the_file(self):
        synced, fsync = [], os.fsync
        with mock.patch("os.fsync", lambda fd: synced.append(stat.S_ISDIR(os.fstat(fd).st_mode)) or fsync(fd)):
            write_atomically(os.path.join(self.folder, "file"), "x")
        self.assertEqual(synced, [False, True])

    def test_restoring_takes_only_plain_files_where_they_belong(self):
        with open(os.path.join(self.folder, "world.json"), "rb") as file:
            world = file.read()

        def archive(name, *members):
            os.makedirs(os.path.join(self.folder, "backups"), exist_ok=True)
            with tarfile.open(os.path.join(self.folder, "backups", name), "w:gz") as out:
                for path, content, kind in members:
                    info = tarfile.TarInfo(path)
                    info.type, info.size = kind, len(content) if kind == tarfile.REGTYPE else 0
                    info.linkname = "/etc/hosts" if kind == tarfile.SYMTYPE else ""
                    out.addfile(info, io.BytesIO(content) if info.size else None)
            return name

        character = f"characters/{self.player}.json"
        outside = os.path.join(os.path.dirname(self.folder), "escaped")
        self.world.restore(archive("20200101-000000-abcd.tar.gz", ("world.json", world, tarfile.REGTYPE),
                                   (character, b"", tarfile.SYMTYPE), ("../escaped", b"x", tarfile.REGTYPE),
                                   (outside, b"x", tarfile.REGTYPE), ("characters/../../escaped", b"x", tarfile.REGTYPE),
                                   ("tls/server.pem", b"not a certificate", tarfile.REGTYPE)))
        self.assertEqual((os.listdir(os.path.join(self.folder, "characters")), os.path.exists(outside),
                          os.path.exists(os.path.join(self.folder, "tls"))), ([], False, False))
        big = archive("20200102-000000-abcd.tar.gz", ("world.json", bytes((8 << 20) + 1), tarfile.REGTYPE))
        with self.assertRaisesRegex(Refused, "larger than any world"):
            self.world.restore(big)

    @unittest.skipUnless(shutil.which("openssl"), "openssl is not installed")
    def test_a_half_replaced_certificate_still_starts(self):
        _, first = tls.load(self.folder)
        with open(tls.path(self.folder) + ".new", "w") as file:
            file.write("-----BEGIN CERT")
        self.assertEqual(tls.load(self.folder)[1], first)

        # The two files of an older server, stopped after it replaced the key and before the certificate.
        def split():
            with open(tls.path(self.folder)) as file:
                text = file.read()
            certificate = tls.CERTIFICATE.search(text)[0] + "\n"
            return certificate, text.replace(certificate, "")

        old_certificate, _ = split()
        tls.create(self.folder)
        second = tls.load(self.folder)[1]
        new_certificate, new_key = split()
        os.remove(tls.path(self.folder))
        for name, text in (("cert.pem", old_certificate), ("cert.pem.new", new_certificate), ("key.pem", new_key)):
            with open(os.path.join(self.folder, "tls", name), "w") as file:
                file.write(text)
        self.assertEqual(tls.load(self.folder)[1], second)
        self.assertTrue(tls.expires(self.folder))

        backup = self.world.backup()
        tls.create(self.folder)
        self.world.restore(backup)
        self.assertEqual(tls.load(self.folder)[1], second)

    def test_refused_instructions_cannot_push_actions_out_of_the_audit_log(self):
        record = audit.Audit(self.folder)
        with mock.patch.object(audit, "LARGEST", 2000), mock.patch("sys.stdout", io.StringIO()):
            record.record("game Olu", "POST /v1/settings", result="ok")
            for _ in range(500):
                record.record("game Olu", "manage block", result="refused: no")
        actions = [e["action"] for e in record.tail()]
        self.assertIn("POST /v1/settings", actions)
        self.assertIn("manage block", actions)


class Versions(unittest.TestCase):
    def test_the_stand_in_probe_and_tests_speak_the_games_version(self):
        source = os.path.join(SERVER, "..", "Assets", "Game", "Net.cs")
        if not os.path.exists(source):
            self.skipTest("the game's source is not here")
        with open(source, encoding="utf-8") as file:
            text = file.read()
        version = int(re.search(r"public const int Version = (\d+);", text)[1])
        # The gateway checks every Input against a layout of its own, which a new field in the game's must match.
        floats = re.search(r"foreach \(var value in new\[\] \{([^}]*)\}\)\s*writer\.Write\(float\.IsFinite", text)[1].count(",") + 1
        self.assertEqual((standin.VERSION, probe.VERSION, harness.VERSION, wire.INPUT_FLOATS), (version,) * 3 + (floats,))


class Images(unittest.TestCase):
    def test_the_stand_in_is_never_built_over_the_real_games_image(self):
        if not os.path.exists(os.path.join(SERVER, "Makefile")):
            self.skipTest("the Makefile is not here")

        def said(target):
            return subprocess.run(["make", "-n", target], cwd=SERVER, check=True, capture_output=True, text=True).stdout

        with open(os.path.join(SERVER, "compose.yaml"), encoding="utf-8") as file:
            compose = file.read()
        self.assertIn('image: "opentown-vworld:${VWORLD_TAG:-local}"', compose)
        self.assertIn('target: "${VWORLD_TARGET:-standin}"', compose)
        self.assertIn("-t opentown-vworld:unity", said("build-real"))
        self.assertNotIn("VWORLD_", said("run"))
        self.assertIn("VWORLD_TARGET=unity VWORLD_TAG=unity", said("run-real"))


class Template(unittest.TestCase):
    def test_a_restarting_game_keeps_its_task_and_the_copier_cannot_read_or_write_the_world(self):
        path = os.path.join(SERVER, "deploy", "ecs", "stack.yaml")
        if not os.path.exists(path):
            self.skipTest("the templates are not here")
        with open(path, encoding="utf-8") as file:
            stack = file.read()
        self.assertNotIn("/readyz", stack)
        self.assertEqual(stack.count("s3:GetObject"), 1)
        self.assertRegex(stack, r'HasRestore\n.*"s3:GetObject"')
        self.assertIn("ReadOnly: !If [HasRestore, false, true]", stack)


class Game(Running):
    def adjust(self, settings):
        settings["limits"].update(pending=2, pending_per_address=10, connections=3, per_address=10, idle_seconds=60)

    async def dial(self):
        reader, writer = await asyncio.open_connection("127.0.0.1", self.app.port(self.app.players))
        self.addCleanup(writer.close)
        return reader, writer

    async def hung_up(self, reader):
        try:
            return await asyncio.wait_for(reader.read(1), 0.5) == b""
        except asyncio.TimeoutError:
            return False
        except ConnectionError:
            return True

    async def health(self):
        reader, writer = await asyncio.open_connection("127.0.0.1", self.app.port(self.app.health))
        writer.write(b"GET /healthz HTTP/1.1\r\n\r\n")
        reply = await asyncio.wait_for(reader.read(), 5)
        writer.close()
        return int(reply.split()[1])

    async def test_there_are_caps_on_connections_waiting_and_open(self):
        waiting = [await self.dial() for _ in range(2)]
        self.assertTrue(await self.hung_up((await self.dial())[0]), "a third waiting")
        for _, writer in waiting:
            writer.close()
        await until(lambda: not self.app.gateway.pending)
        for name in ("Ada", "Ben", "Cy"):
            await self.join(name)
        self.assertTrue(await self.hung_up((await self.dial())[0]), "a fourth open")

    async def test_a_banned_address_is_dropped_on_arrival(self):
        self.assertEqual((await self.api("POST", "/v1/bans", {"address": "127.0.0.0/8"}))[0], 200)
        self.assertTrue(await self.hung_up((await self.dial())[0]))

    async def test_another_version_is_told_both_numbers_before_the_rest_is_read(self):
        reader, writer = await self.dial()
        writer.write(wire.frame(wire.ENTER, (99).to_bytes(4, "little") + b"a layout nobody here knows"))
        kind, body = await asyncio.wait_for(wire.read_frame(reader), 5)
        self.assertEqual((kind, wire.Reader(body).text()),
                         (wire.REFUSE, f"This world runs game version {harness.VERSION} and yours is 99"))

    async def test_health_fails_once_a_long_lived_task_has_died(self):
        self.assertEqual(await self.health(), 200)
        ready = self.app.supervisor.ready
        with mock.patch.object(self.app.supervisor, "ready", side_effect=ValueError("broken")):
            await until(lambda: self.app.supervisor.broken)
        self.assertEqual(await self.health(), 503)
        self.app.supervisor.broken = False

        with mock.patch.object(self.app.supervisor, "_once", side_effect=ValueError("broken")):
            await self.app.supervisor.restart()
            await until(lambda: self.app.dead == ["supervisor"])
        self.assertEqual(await self.health(), 503)
        self.app.dead.clear()

        with mock.patch.object(self.app.gateway, "reserve", side_effect=ValueError("broken")):
            await self.dial()
            await until(lambda: self.app.dead == ["accept"])
        self.assertEqual((await self.health(), ready is not None), (503, True))


class SlowDevice(Running):
    def adjust(self, settings):
        settings["limits"].update(idle_seconds=60)

    async def asyncSetUp(self):
        os.environ["STANDIN_STATE_BYTES"] = "100000"
        self.addCleanup(os.environ.pop, "STANDIN_STATE_BYTES", None)
        await super().asyncSetUp()

    async def test_a_device_that_never_reads_is_not_buffered_without_end(self):
        ada = await self.join("Ada")
        transport = self.app.gateway.visits[ada.player].writer.transport
        with mock.patch.object(gateway, "BEHIND", 1 << 20):
            await until(lambda: transport.get_write_buffer_size() > 1 << 20)
            await asyncio.sleep(1)
            # Snapshots are skipped, so it stays just over the mark.
            self.assertLess(transport.get_write_buffer_size(), (1 << 20) + 200000)
            self.assertIn(ada.player, self.app.gateway.visits)
            with mock.patch.object(gateway, "HOPELESS", 1 << 19):
                await until(lambda: ada.player not in self.app.gateway.visits)
