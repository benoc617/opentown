"""A world that can't work says so, and what an audit found unguarded."""
import asyncio
import json
import os
import shutil
import signal
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

from vworld import app as server
from vworld import config, gateway, log, supervisor, wire
from vworld.gamecenter import MOST_CHECKS
from vworld.probe import connect
from vworld.store import Refused, World, reserved

from .harness import VERSION, Running, free_port, until, within
from .test_gamecenter import Signing

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


class Program(unittest.TestCase):
    def test_a_game_that_never_gets_going_ends_the_server_with_a_failing_status(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        cases = {"never ready": ("exec sleep 30", 1, 1), "crashes at start": ("exit 1", 30, 3)}
        found = {}
        for why, (body, timeout, _) in cases.items():
            game, path = os.path.join(folder, "game.sh"), os.path.join(folder, "server.json")
            with open(game, "w", encoding="utf-8") as file:
                file.write(f"#!/bin/sh\n{body}\n")
            os.chmod(game, 0o700)
            with open(path, "w", encoding="utf-8") as file:
                json.dump({"data_dir": os.path.join(folder, why), "run_dir": os.path.join(folder, "run"), "tls": False,
                           "listen": {"host": "127.0.0.1", "port": 0}, "health": {"host": "127.0.0.1", "port": 0},
                           "admin": {"port": 0}, "ui": {"enabled": False},
                           "game": {"binary": game, "port": free_port(), "startup_timeout": timeout}}, file)
            ran = subprocess.run([sys.executable, "-m", "vworld", "--config", path, "serve"], cwd=ROOT,
                                 capture_output=True, text=True, timeout=40)
            events = [json.loads(line)["event"] for line in ran.stdout.splitlines()]
            found[why] = ran.returncode, events.count("game_started"), "world_unusable" in events, events[-1]
        self.assertEqual(found, {why: (server.UNUSABLE, starts, True, "stopped") for why, (_, _, starts) in cases.items()})


class Dying(Running):
    async def ready_code(self):
        reader, writer = await asyncio.open_connection("127.0.0.1", self.app.port(self.app.health))
        writer.write(b"GET /readyz HTTP/1.1\r\n\r\n")
        reply = await within(5, "reply", reader.read())
        writer.close()
        return int(reply.split()[1])

    async def test_a_dead_task_fails_readiness_and_a_critical_one_stops_the_server(self):
        broken = asyncio.get_running_loop().create_future()
        broken.set_exception(ValueError("broken"))
        critical = {"report": False, "backups": False, "lapse": False, "accept": True, "idle": True, "supervisor": True}
        found = {}
        for name in critical:
            self.app.dead.clear()
            self.app.stop.clear()
            self.app.status, self.app.gateway.closing = 0, False
            self.assertEqual(await self.ready_code(), 200)
            self.app._ended(broken, name)
            self.assertEqual(await self.ready_code(), 503, name)
            found[name] = self.app.stop.is_set() and self.app.status == server.UNUSABLE
        self.assertEqual(found, critical)

    async def test_a_game_watch_that_dies_stops_the_server_too(self):
        with mock.patch.object(self.app.supervisor, "ready", side_effect=ValueError("broken")):
            await within(5, "the server to give up", self.app.stop.wait())
        self.assertEqual((self.app.status, await self.ready_code()), (server.UNUSABLE, 503))

    async def test_restarts_an_admin_asks_for_are_not_failures(self):
        for _ in range(supervisor.FAILED_STARTS + 1):
            process = self.app.supervisor.process
            await self.api("POST", "/v1/restart-game", {})
            await until(lambda: self.app.supervisor.process is not process)
        await until(self.app.supervisor.ready)
        self.assertEqual((self.app.stop.is_set(), self.app.supervisor.unusable), (False, ""))


class Admission(Running):
    async def test_an_address_banned_while_its_join_is_on_the_way_is_not_let_in(self):
        code = await self.invite("Ada")
        device = await self.knock_later()
        self.app.world.ban_address("127.0.0.1")
        device.writer.write(wire.enter(VERSION, "", wire.INVITE, "", code, "Ada", ""))
        self.assertEqual(await self.refusal(device), gateway.BANNED)
        self.assertTrue(self.app.world.find_invite(code))

    async def knock_later(self):
        from .harness import Device

        reader, writer, _ = await connect("127.0.0.1", self.app.port(self.app.players), tls=False)
        device = Device(reader, writer)
        self.devices.append(device)
        await until(lambda: self.app.gateway.pending)
        return device

    async def test_a_game_that_does_not_answer_gives_the_device_a_reason(self):
        async def silent(reader, writer):
            await reader.read()
            writer.close()

        hung = await asyncio.start_server(silent, "127.0.0.1", 0)
        self.addCleanup(hung.close)
        self.app.gateway.game_port = hung.sockets[0].getsockname()[1]
        code = await self.invite("Ada")
        with mock.patch.object(gateway, "ADMIT_SECONDS", 0.3):
            said = await self.refusal(await self.knock(wire.INVITE, secret=code))
        self.assertEqual(said, "The world didn't answer. Try again in a moment")
        self.assertTrue(self.app.world.find_invite(code))


class Busy(Signing):
    async def test_busy_game_center_checks_say_so_and_take_no_lesser_way_in(self):
        self.app.world.set("access", "open")
        code = await self.invite("Ada")
        self.app.gateway.game_center.checking = MOST_CHECKS
        said = [await self.refusal(await self.with_code("T:ada", code)), await self.refusal(await self.sign_in("T:ada"))]
        self.assertEqual(said, ["Too many Game Center sign-ins at once; try again"] * 2)
        self.assertEqual((self.app.gateway.visits, bool(self.app.world.find_invite(code))), ({}, True))

    async def test_the_doors_shut_while_apple_is_asked_stay_shut(self):
        self.member("T:ada", "Ada")

        def fetch(url):
            self.app.gateway.closing = True
            return self.certificate

        self.app.gateway.game_center.fetch = fetch
        self.assertEqual(await self.refusal(await self.sign_in("T:ada")), gateway.STARTING)
        self.app.gateway.closing = False


class Texts(unittest.TestCase):
    def test_the_refusals_the_game_acts_on_are_as_it_matches_them(self):
        pinned = ("That invite code is wrong, used up or out of date", "That invite was withdrawn",
                  "This world doesn't know this device")
        self.assertEqual((wire.INVITE_WRONG, wire.INVITE_WITHDRAWN, wire.DEVICE_UNKNOWN), pinned)
        self.assertEqual([text for text in pinned if wire.INVITE_BUSY.startswith(text)], [])
        source = os.path.join(ROOT, "..", "Assets", "Game", "Net.cs")
        if os.path.exists(source):
            with open(source, encoding="utf-8") as file:
                game = file.read()
            self.assertEqual([text for text in pinned if f'"{text}"' not in game], [])


class Names(unittest.TestCase):
    def test_the_reserved_name_is_seen_through_disguises(self):
        disguised = ["Local world", " lOCAL   WORLD ", "Local\u00a0world", "Local\u2003\tworld", "Lo\u200bcal wor\u200dld",
                     "Lo\u0301cal w\u00f6rld", "\uff2c\uff4f\uff43\uff41\uff4c world", "L\u043e\u0441\u0430l w\u043erld",
                     "\u041bocal world".replace("\u041b", "L"), "Loc\u03b1l w\u03bfrld", "Local world\u3164", "Local\u2800 world"]
        fine = ["Local worlds", "Localworld", "Our local world", "\u041c\u0438\u0440", "OpenTown world"]
        self.assertEqual([name for name in disguised if not reserved(name)] + [name for name in fine if reserved(name)], [])
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        world = World.open(folder, "Test")
        for name in disguised:
            with self.assertRaises(Refused, msg=ascii(name)):
                world.set("name", name)
            with self.assertRaises(config.ConfigError, msg=ascii(name)):
                config.load(environment={"VWORLD_WORLD_NAME": name})

    def test_a_world_already_so_called_loads_and_restores_under_another_name(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        world = World.open(folder, "Test")
        world.data["name"] = "Local world"
        world.save()
        backup = world.backup()
        loaded = World.open(folder, "x")
        loaded.set("walkers", 5)
        self.assertEqual((loaded.data["name"], World.open(folder, "x").data["name"]), ("OpenTown world",) * 2)
        loaded.restore(backup)
        self.assertEqual((loaded.data["name"], World.open(folder, "x").data["name"]), ("OpenTown world",) * 2)
        self.assertEqual([r["was"] for r in log.recent if r["event"] == "world_renamed"][-2:], ["Local world"] * 2)


class Flood(Running):
    def adjust(self, settings):
        settings["game"]["output_lines"] = 20

    async def asyncSetUp(self):
        os.environ["STANDIN_FLOOD"] = "200"
        self.addCleanup(os.environ.pop, "STANDIN_FLOOD", None)
        log.recent.clear()
        await super().asyncSetUp()

    async def test_repeats_are_counted_and_each_start_has_a_limit(self):
        await self.api("POST", "/v1/shutdown", {})
        await self.app.shutdown()
        written = [r for r in log.recent if r["event"].startswith("game_output")]
        lines = [r.get("line") for r in written if r["event"] == "game_output"]
        warning = ["WARNING: Shader Unsupported", "UnityEngine.Debug:LogWarning (object)", "  at Town.Build ()",
                   "(Filename: a.cs Line: 1)"]
        # Twenty lines: the warning once with its trace, the count, then what fits; after that only the error.
        self.assertEqual(lines, warning + [f"loading {n}" for n in range(15)] + ["NullReferenceException: at the end"])
        self.assertEqual([(r["event"], r.get("times"), r["lines"] if "lines" in r else None) for r in written
                          if r["event"] != "game_output"],
                         [("game_output_repeated", 199, None), ("game_output_capped", None, 20),
                          ("game_output_dropped", None, 186)])


class Errors(unittest.TestCase):
    def test_errors_past_the_limit_are_limited_too(self):
        output = supervisor.Output(8)
        log.recent.clear()
        for number in range(30):
            output.feed(f"error {number}")
        output.close()
        self.assertEqual([r.get("line", r.get("lines")) for r in log.recent if r["event"] != "game_output_capped"],
                         [f"error {n}" for n in range(10)] + [20])


if __name__ == "__main__":
    unittest.main()
