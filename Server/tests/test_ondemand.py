"""A world that stops when empty, and hands out links that wake it."""
import asyncio
import contextlib
import hashlib
import io
import json
import os
import shutil
import ssl
import subprocess
import sys
import tarfile
import tempfile
import time
import unittest
from unittest import mock
from urllib.parse import parse_qs, urlsplit

from vworld import __main__ as cli
from vworld import app as server
from vworld import config, log, tls, wire
from vworld.probe import connect

from . import test_ui
from .harness import VERSION, Running, free_port, until, within
from .test_wake import wake

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
URL = "https://abc123.lambda-url.us-east-1.on.aws/?w=1&x=a b"
KEY = "K3y" * 16
LINK = "https://play.example.com/j/"


class Sleeping(Running):
    idle, wake = 2, 4

    def adjust(self, settings):
        settings["idle"].update(minutes=60, wake_minutes=60)

    async def asyncSetUp(self):
        await super().asyncSetUp()
        # Counted from here, so that a slow start doesn't eat into the times the tests rely on.
        self.settings["idle"].update(minutes=self.idle / 60, wake_minutes=self.wake / 60)
        self.app.idle_from = time.monotonic()

    def stopped(self):
        return self.app.stop.is_set()

    async def ready_code(self):
        url = f"http://127.0.0.1:{self.app.port(self.app.health)}/readyz"
        return (await asyncio.get_running_loop().run_in_executor(None, cli.call, url, "GET", None, ""))[0]


class NeverJoined(Sleeping):
    async def test_a_wake_nobody_answers_stops_the_world(self):
        began = time.monotonic()
        # A refused knock puts nothing off.
        await self.refusal(await self.knock(wire.INVITE, secret="NOPE"))
        await asyncio.sleep(2)
        self.assertEqual((self.stopped(), await self.ready_code()), (False, 200))
        await asyncio.wait_for(self.app.stop.wait(), 5)
        self.assertGreater(time.monotonic() - began, 2.5)
        self.assertEqual((await self.ready_code(), self.app.dead, self.app.status), (503, [], 0))
        process = self.app.supervisor.process
        await self.app.shutdown()
        self.assertEqual(process.returncode, 0)
        self.assertIn(("idle_shutdown", "nobody joined"), [(r["event"], r.get("reason")) for r in log.recent])


class JoinedAndLeft(Sleeping):
    idle, wake = 1, 30

    async def test_the_world_stays_while_played_and_stops_a_while_after_the_last_leaves(self):
        ada, bo = await self.join("Ada"), await self.join("Bo")
        ada.press_interact()

        async def keep_alive():
            while True:
                for device in (ada, bo):
                    device.press_interact()
                await asyncio.sleep(0.5)

        playing = asyncio.ensure_future(keep_alive())
        await asyncio.sleep(1.5)
        playing.cancel()
        ada.close()
        await self.gone(ada)
        bo.press_interact()
        await asyncio.sleep(0.5)
        self.assertFalse(self.stopped())
        bo.close()
        await self.gone(bo)
        left = time.monotonic()
        await asyncio.wait_for(self.app.stop.wait(), 8)
        self.assertGreater(time.monotonic() - left, 0.75)
        self.assertEqual(log.tail()[0]["reason"], "the last player left")
        self.assertGreater(json.loads(self.app.world.character(bo.player))["Cash"], 0)


class JoinOnTheWay(Sleeping):
    wake = 3

    async def test_a_join_arriving_just_before_the_deadline_is_waited_for(self):
        code = await self.invite("Ada")
        await asyncio.sleep(2)
        reader, writer, _ = await connect("127.0.0.1", self.app.port(self.app.players), tls=False)
        self.addCleanup(writer.close)
        await asyncio.sleep(2)
        self.assertFalse(self.stopped())
        writer.write(wire.enter(VERSION, "", wire.INVITE, "", code, "Ada", ""))
        async def welcomed():
            while (await wire.read_frame(reader))[0] != wire.WELCOME:
                pass

        await within(5, "welcome", welcomed())
        await asyncio.sleep(1)
        self.assertFalse(self.stopped())

    async def test_a_connection_that_never_says_anything_cannot_hold_it_up_for_long(self):
        with mock.patch.object(server, "JOIN_GRACE", 1):
            _, writer, _ = await connect("127.0.0.1", self.app.port(self.app.players), tls=False)
            self.addCleanup(writer.close)
            await asyncio.wait_for(self.app.stop.wait(), 7)


class OffByDefault(Running):
    def adjust(self, settings):
        self.assertEqual(settings["idle"], {"minutes": 0, "wake_minutes": 5, "max_hours": 0})
        settings["idle"]["wake_minutes"] = 0.001

    stopped, ready_code = Sleeping.stopped, Sleeping.ready_code

    async def test_an_always_on_world_never_stops_itself(self):
        await asyncio.sleep(1)
        self.assertEqual((self.stopped(), self.app.dead, await self.ready_code()), (False, [], 200))


class BackedUp(Sleeping):
    """Backups are on from the start, so one is made before anything happens."""

    idle, wake = 1, 30

    def adjust(self, settings):
        super().adjust(settings)
        settings["backup"]["every_hours"] = 24

    def kept(self, name, part):
        with tarfile.open(self.app.world.backup_path(name)) as archive:
            return json.load(archive.extractfile(part))

    async def test_a_session_is_backed_up_when_the_world_sleeps_and_an_unchanged_world_is_not_again(self):
        await until(lambda: self.app.world.backups())
        first = self.app.world.backups()
        ada = await self.join("Ada")
        ada.press_interact()
        await until(lambda: json.loads(self.app.world.character(ada.player) or "{}").get("Cash") == 1)
        ada.close()
        await asyncio.wait_for(self.app.stop.wait(), 8)
        await self.app.shutdown()
        made, = set(self.app.world.backups()) - set(first)
        self.assertEqual(self.kept(made, f"characters/{ada.player}.json")["Cash"], 1)
        self.assertEqual((self.app.world.changed_since_backup(), made.endswith("-auto.tar.gz")), (False, True))
        # Nothing has changed, so an orderly stop adds none; a change of settings does.
        count = len(self.app.world.backups())
        self.app._back_up_if_changed()
        self.assertEqual(len(self.app.world.backups()), count)
        self.app.world.set("walkers", 3)
        self.app._back_up_if_changed()
        self.assertEqual(len(self.app.world.backups()), count + 1)


class Ceiling(Sleeping):
    idle, wake = 60, 60

    async def test_the_ceiling_stops_a_world_that_still_has_players_and_says_why(self):
        ada = await self.join("Ada")
        self.settings["idle"]["max_hours"] = 0.5 / 3600
        self.app.began = time.monotonic()

        async def playing():
            while True:
                ada.press_interact()
                await asyncio.sleep(0.2)

        busy = asyncio.ensure_future(playing())
        await asyncio.wait_for(self.app.stop.wait(), 5)
        self.assertEqual(await self.ready_code(), 503)
        stopping = asyncio.ensure_future(self.app.shutdown())
        self.assertEqual(await self.refusal(ada), "This world has been up too long and is restarting")
        busy.cancel()
        await stopping
        self.assertEqual((self.app.status, log.tail("warning")[0]["event"] == "max_awake_shutdown"
                          or "max_awake_shutdown" in [r["event"] for r in log.recent]), (0, True))


class Program(unittest.TestCase):
    def test_serve_exits_cleanly_with_the_world_saved_when_it_sleeps(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        path = os.path.join(folder, "server.json")
        with open(path, "w", encoding="utf-8") as file:
            json.dump({"data_dir": os.path.join(folder, "data"), "run_dir": os.path.join(folder, "run"), "tls": False,
                       "listen": {"host": "127.0.0.1", "port": 0}, "health": {"host": "127.0.0.1", "port": 0},
                       "admin": {"port": 0}, "ui": {"enabled": False}, "game": {"port": free_port()},
                       "idle": {"minutes": 0.02, "wake_minutes": 0.03}}, file)
        ran = subprocess.run([sys.executable, "-m", "vworld", "--config", path, "serve"], cwd=ROOT, capture_output=True,
                             text=True, timeout=60)
        events = [json.loads(line)["event"] for line in ran.stdout.splitlines()]
        self.assertEqual((ran.returncode, events[-1], "idle_shutdown" in events), (0, "stopped", True), ran.stderr)
        self.assertTrue(os.path.exists(os.path.join(folder, "data", "world.json")))


class WakeLinks(test_ui.Pages):
    """Without a short link's settings, every link is the long one and nothing mentions another."""
    tls = True

    def adjust(self, settings):
        super().adjust(settings)
        settings["wake"]["url"] = URL
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        path = os.path.join(folder, "wake.key")
        with open(path, "w", encoding="utf-8") as file:
            file.write(KEY + "\n")
        patch = mock.patch.dict(os.environ, {"VWORLD_WAKE_KEY_FILE": path})
        patch.start()
        self.addCleanup(patch.stop)

    def check(self, link, code):
        parts = urlsplit(link)
        self.assertEqual((parts.scheme, parts.netloc, parse_qs(parts.query)),
                         ("opentown", "abc123.lambda-url.us-east-1.on.aws:0",
                          {"fp": [self.app.fingerprint], "invite": [code], "wake": [URL], "key": [KEY]}))
        self.assertIn("&wake=https%3A%2F%2Fabc123", link)

    async def test_every_link_carries_the_wake_url_and_key_and_the_key_is_not_logged(self):
        with open(os.path.join(self.settings["data_dir"], "claim.txt")) as file:
            claim = file.read().strip()
        self.check(claim, parse_qs(urlsplit(claim).query)["invite"][0])
        self.assertEqual((await self.api("POST", "/v1/claim", {}))[1], {"link": claim})
        made = (await self.api("POST", "/v1/invites", {"name": "Ada"}))[1]
        self.check(made["link"], made["code"])
        self.assertEqual(sorted(made), ["code", "id", "link"])
        self.assertNotIn("long_link", (await self.api("GET", "/v1/status"))[1])
        world = (await self.api("GET", "/v1/world-link"))[1]
        self.assertEqual(world, {"link": claim.replace(f"invite={parse_qs(urlsplit(claim).query)['invite'][0]}&", "")})

        printed = io.StringIO()
        path = os.path.join(self.settings["data_dir"], "cli.json")
        with open(path, "w") as file:
            json.dump({"run_dir": self.settings["run_dir"], "admin": {"port": self.app.port(self.app.admin)}}, file)

        def run():
            with contextlib.redirect_stdout(printed):
                return cli.main(["--config", path, "invite", "Bo"])

        self.assertEqual(await asyncio.get_running_loop().run_in_executor(None, run), 0)
        reply = json.loads(printed.getvalue()[printed.getvalue().index("{\n"):])
        self.check(reply["link"], reply["code"])

        browser = await self.signed_in()
        overview = (await self.web(browser, "GET", "/"))[2].replace("&amp;", "&")
        for shown in (claim, "invite=CODE&wake=", "Wake URL", world["link"]):
            self.assertIn(shown, overview)
        self.assertNotIn("older versions", overview)
        await self.web(browser, "GET", "/invites")
        await self.web(browser, "POST", "/do/invite", {"csrf": browser.csrf, "name": "Cy", "role": "member", "home": "none",
                                                       "uses": "1", "hours": "1"})
        self.assertIn(f"&key={KEY}", (await self.web(browser, "GET", "/invites"))[2].replace("&amp;", "&"))

        self.app.settings["public_address"] = "play.example.com:47600"
        self.assertTrue(self.app.operations.link("X").startswith("opentown://play.example.com:47600/?fp="))
        self.assertNotIn(KEY, json.dumps(list(log.recent)) + json.dumps(self.app.audit.tail()))
        # The game is not told it either.
        started = []
        real = asyncio.create_subprocess_exec

        async def spy(*command, **options):
            started.append(options["env"])
            return await real(*command, **options)

        secrets = {name: f"{name}-{KEY}" for name in (
            "VWORLD_WAKE_KEY", "VWORLD_WAKE_KEY_FILE", "VWORLD_JOIN_CODE", "VWORLD_JOIN_CODE_FILE", "VWORLD_LINK_BASE")}
        with mock.patch.dict(os.environ, secrets), mock.patch("asyncio.create_subprocess_exec", spy):
            await self.api("POST", "/v1/restart-game", {})
            await until(lambda: started)
        self.assertEqual(sorted(set(secrets) & set(started[0])), [])
        self.assertNotIn(KEY, started[0].values())


class ShortLinks(WakeLinks):
    def adjust(self, settings):
        super().adjust(settings)
        settings["wake"].update(link=LINK, join_code="ABCD-2345-WXYZ")

    def claim_file(self):
        with open(os.path.join(self.settings["data_dir"], "claim.txt")) as file:
            return file.read().strip()

    async def command(self, *words):
        printed = io.StringIO()
        path = os.path.join(self.settings["data_dir"], "cli.json")
        with open(path, "w") as file:
            json.dump({"run_dir": self.settings["run_dir"], "admin": {"port": self.app.port(self.app.admin)}}, file)

        def run():
            with contextlib.redirect_stdout(printed):
                return cli.main(["--config", path, *words])

        self.assertEqual(await asyncio.get_running_loop().run_in_executor(None, run), 0)
        return json.loads(printed.getvalue()[printed.getvalue().index("{\n"):])

    async def test_every_link_carries_the_wake_url_and_key_and_the_key_is_not_logged(self):
        short = LINK + "ABCD-2345-WXYZ"
        claim = self.claim_file()
        self.assertRegex(claim, rf"^{short}#[A-Z2-9]{{5}}-[A-Z2-9]{{5}}$")
        code = claim.partition("#")[2]
        reply = (await self.api("POST", "/v1/claim", {}))[1]
        self.assertEqual(reply["link"], claim)
        self.check(reply["long_link"], code)
        for made in ((await self.api("POST", "/v1/invites", {"name": "Ada"}))[1], await self.command("invite", "Bo")):
            self.assertEqual(made["link"], f"{short}#{made['code']}")
            self.check(made["long_link"], made["code"])
        world = await self.command("world-link")
        self.assertEqual((world["link"], "invite=" in world["long_link"], f"&key={KEY}" in world["long_link"]),
                         (short, False, True))
        self.assertEqual((await self.command("status"))["link"], short + "#CODE")

        browser = await self.signed_in()
        overview = (await self.web(browser, "GET", "/"))[2].replace("&amp;", "&")
        for shown in (f'value="{claim}"', reply["long_link"], short + "#CODE", world["long_link"], "older versions"):
            self.assertIn(shown, overview)
        await self.web(browser, "GET", "/invites")
        page = (await self.do(browser, "invite", name="Cy", role="member", home="none", uses="1", hours="1")).replace("&amp;", "&")
        for shown in (f'value="{short}#', "invite=", "older versions"):
            self.assertIn(shown, page)
        self.assertNotIn("ABCD", json.dumps(list(log.recent)) + json.dumps(self.app.audit.tail()))

    async def test_a_claim_link_issued_long_keeps_its_code_and_a_new_join_code_replaces_it(self):
        short = self.claim_file()
        code = short.partition("#")[2]
        with open(os.path.join(self.settings["data_dir"], "claim.txt"), "w") as file:
            file.write(self.app.operations.links(code)["long_link"] + "\n")
        self.assertEqual((self.app.operations.claim(), self.claim_file()), (short, short))
        self.app.settings["wake"]["join_code"] = "Z" * 12
        replaced = self.app.operations.claim()
        self.assertTrue(replaced.startswith(LINK + "ZZZZ-ZZZZ-ZZZZ#"))
        self.assertNotIn(code, replaced)
        self.assertIsNone(self.app.world.find_invite(code))

    async def test_the_wake_function_reads_the_fingerprint_the_game_pins(self):
        port = self.app.port(self.app.players)
        # In a serial run the log still holds earlier tests' warnings.
        before = log.tail("warning")
        seen = await asyncio.get_running_loop().run_in_executor(None, wake.fingerprint, "127.0.0.1", port)
        with open(tls.path(self.settings["data_dir"])) as file:
            der = ssl.PEM_cert_to_DER_cert(tls.CERTIFICATE.search(file.read())[0])
        self.assertEqual((seen, seen), (hashlib.sha256(der).hexdigest(), self.app.fingerprint))
        await asyncio.sleep(0.3)
        # A look at the certificate is not a bad client.
        self.assertEqual([r for r in log.tail("warning") if r not in before and r["event"] in ("bad_client", "refused")], [])


# Only the harness is wanted from the pages' tests.
for name in [n for n in dir(test_ui.Pages) if n.startswith("test_") and n in vars(test_ui.Pages)]:
    setattr(WakeLinks, name, None)


class Settings(unittest.TestCase):
    def test_a_world_may_not_be_named_as_the_game_names_a_players_own_town(self):
        with self.assertRaises(config.ConfigError):
            config.load(environment={"VWORLD_WORLD_NAME": " local World "})
        self.assertEqual(config.load(environment={"VWORLD_WORLD_NAME": "Local worlds"})["world_name"], "Local worlds")

    def test_idle_and_wake_settings_come_from_the_environment_and_are_checked(self):
        loaded = config.load(environment={"VWORLD_IDLE_MINUTES": "10", "VWORLD_IDLE_WAKE_MINUTES": "7",
                                          "VWORLD_WAKE_URL": "https://wake.example.com/", "VWORLD_WAKE_KEY": KEY})
        self.assertEqual((loaded["idle"], loaded["wake"]),
                         ({"minutes": 10, "wake_minutes": 7, "max_hours": 0},
                          {"url": "https://wake.example.com/", "key": KEY, "link": "", "join_code": ""}))
        self.assertEqual(server.wake_key(loaded, {}), KEY)
        self.assertEqual(config.load(environment={"VWORLD_IDLE_MAX_HOURS": "12"})["idle"]["max_hours"], 12)
        for bad in ({"VWORLD_IDLE_WAKE_MINUTES": "0"}, {"VWORLD_IDLE_MINUTES": "-1"}, {"VWORLD_IDLE_MAX_HOURS": "-1"},
                    {"VWORLD_WAKE_URL": "http://wake.example.com/"}, {"VWORLD_WAKE_URL": "wake.example.com"}):
            with self.assertRaises(config.ConfigError, msg=bad):
                config.load(environment=bad)

    def test_the_short_link_settings_come_from_the_environment_or_a_file_and_are_checked(self):
        loaded = config.load(environment={"VWORLD_LINK_BASE": LINK, "VWORLD_JOIN_CODE": "abcd-2345 wxyz"})
        self.assertEqual((loaded["wake"]["link"], server.join_code(loaded, {})), (LINK, "ABCD2345WXYZ"))
        with tempfile.NamedTemporaryFile("w") as file:
            file.write("ABCD2345WXYZ\n")
            file.flush()
            self.assertEqual(server.join_code(config.load(environment={}), {"VWORLD_JOIN_CODE_FILE": file.name}),
                             "ABCD2345WXYZ")
        for bad in ("http://play.example.com/j/", "https://play.example.com/j", "https:///j/", LINK + "?a=/", LINK + "#/"):
            with self.assertRaises(config.ConfigError, msg=bad):
                config.load(environment={"VWORLD_LINK_BASE": bad})
        for bad in ("ABCD2345WXY", "ABCD2345WXYZA", "ABCD2345WXY0"):
            with self.assertRaisesRegex(SystemExit, "join code", msg=bad):
                server.join_code(config.load(environment={"VWORLD_JOIN_CODE": bad}), {})

    def test_a_wake_url_without_a_key_stops_the_server_from_starting(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        settings = config.load(environment={"VWORLD_WAKE_URL": "https://wake.example.com/", "VWORLD_DATA_DIR": folder,
                                            "VWORLD_RUN_DIR": os.path.join(folder, "run"), "VWORLD_TLS": "off"})
        with contextlib.redirect_stdout(io.StringIO()), self.assertRaisesRegex(SystemExit, "wake key"):
            asyncio.run(server.App(settings).start())


if __name__ == "__main__":
    unittest.main()
