"""A world that stops when empty, and hands out links that wake it."""
import asyncio
import contextlib
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from unittest import mock
from urllib.parse import parse_qs, urlsplit

from vworld import __main__ as cli
from vworld import app as server
from vworld import config, log, wire
from vworld.probe import connect

from . import test_ui
from .harness import Running, free_port, until, within

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
URL = "https://abc123.lambda-url.us-east-1.on.aws/?w=1&x=a b"
KEY = "K3y" * 16


class Sleeping(Running):
    idle, wake = 2, 4

    def adjust(self, settings):
        settings["idle"] = {"minutes": self.idle / 60, "wake_minutes": self.wake / 60}

    def stopped(self):
        return self.app.stop.is_set()

    async def ready_code(self):
        url = f"http://127.0.0.1:{self.app.port(self.app.health)}/readyz"
        return (await asyncio.get_running_loop().run_in_executor(None, cli.call, url, "GET", None, ""))[0]


class NeverJoined(Sleeping):
    async def test_a_wake_nobody_answers_stops_the_world_with_a_backup(self):
        began = time.monotonic()
        self.app.settings["backup"]["every_hours"] = 24
        # A refused knock puts nothing off.
        await self.refusal(await self.knock(wire.INVITE, secret="NOPE"))
        await asyncio.sleep(2)
        self.assertEqual((self.stopped(), await self.ready_code()), (False, 200))
        await asyncio.wait_for(self.app.stop.wait(), 5)
        self.assertGreater(time.monotonic() - began, 2.5)
        self.assertEqual((await self.ready_code(), self.app.dead), (503, []))
        self.assertEqual(self.app.world.backups(), [])
        process = self.app.supervisor.process
        await self.app.shutdown()
        self.assertEqual((process.returncode, len(self.app.world.backups())), (0, 1))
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
        writer.write(wire.enter(16, "", wire.INVITE, "", code, "Ada", ""))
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


class OffByDefault(Sleeping):
    def adjust(self, settings):
        self.assertEqual(settings["idle"], {"minutes": 0, "wake_minutes": 5})
        settings["idle"]["wake_minutes"] = 0.001

    async def test_an_always_on_world_never_stops_itself(self):
        await asyncio.sleep(1)
        self.assertEqual((self.stopped(), self.app.dead, await self.ready_code()), (False, [], 200))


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
        for shown in (claim, "invite=CODE&wake=", "Wake URL"):
            self.assertIn(shown, overview)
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

        with mock.patch.dict(os.environ, {"VWORLD_WAKE_KEY": KEY}), mock.patch("asyncio.create_subprocess_exec", spy):
            await self.api("POST", "/v1/restart-game", {})
            await until(lambda: started)
        self.assertNotIn(KEY, started[0].values())


# Only the harness is wanted from the pages' tests.
for name in [n for n in dir(test_ui.Pages) if n.startswith("test_") and n in vars(test_ui.Pages)]:
    setattr(WakeLinks, name, None)


class Settings(unittest.TestCase):
    def test_idle_and_wake_settings_come_from_the_environment_and_are_checked(self):
        loaded = config.load(environment={"VWORLD_IDLE_MINUTES": "10", "VWORLD_IDLE_WAKE_MINUTES": "7",
                                          "VWORLD_WAKE_URL": "https://wake.example.com/", "VWORLD_WAKE_KEY": KEY})
        self.assertEqual((loaded["idle"], loaded["wake"]),
                         ({"minutes": 10, "wake_minutes": 7}, {"url": "https://wake.example.com/", "key": KEY}))
        self.assertEqual(server.wake_key(loaded, {}), KEY)
        for bad in ({"VWORLD_IDLE_WAKE_MINUTES": "0"}, {"VWORLD_IDLE_MINUTES": "-1"},
                    {"VWORLD_WAKE_URL": "http://wake.example.com/"}, {"VWORLD_WAKE_URL": "wake.example.com"}):
            with self.assertRaises(config.ConfigError, msg=bad):
                config.load(environment=bad)

    def test_a_wake_url_without_a_key_stops_the_server_from_starting(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        settings = config.load(environment={"VWORLD_WAKE_URL": "https://wake.example.com/", "VWORLD_DATA_DIR": folder,
                                            "VWORLD_RUN_DIR": os.path.join(folder, "run"), "VWORLD_TLS": "off"})
        with contextlib.redirect_stdout(io.StringIO()), self.assertRaisesRegex(SystemExit, "wake key"):
            asyncio.run(server.App(settings).start())


if __name__ == "__main__":
    unittest.main()
