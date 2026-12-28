"""The whole server over real sockets, with the stand-in as its game."""
import asyncio
import contextlib
import copy
import io
import json
import os
import shutil
import signal
import socket
import tempfile
import unittest

from vworld import __main__ as cli
from vworld import config, wire
from vworld.app import App
from vworld.probe import connect


def free_port():
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


async def until(condition, seconds=15):
    for _ in range(int(seconds / 0.05)):
        if condition():
            return
        await asyncio.sleep(0.05)
    raise AssertionError("timed out waiting")


class Device:
    """What a joined copy of the game does on the wire."""

    def __init__(self, reader, writer):
        self.reader, self.writer = reader, writer
        self.seen = {}

    async def read(self, wanted):
        while True:
            message = await asyncio.wait_for(wire.read_frame(self.reader), 10)
            if message is None:
                raise AssertionError(f"closed before message {wanted}")
            kind, body = message
            self.seen.setdefault(kind, body)
            if kind == wanted:
                return wire.Reader(body)

    def press_interact(self):
        self.writer.write(wire.frame(wire.INPUT, bytes(36) + (1 << 2).to_bytes(2, "little") + bytes(1)))

    def close(self):
        self.writer.close()


class Server(unittest.IsolatedAsyncioTestCase):
    tls = False

    async def asyncSetUp(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        os.environ["STANDIN_SAVE_EVERY"] = "0.2"
        settings = copy.deepcopy(config.DEFAULTS)
        settings.update(data_dir=os.path.join(folder, "data"), run_dir=os.path.join(folder, "run"), tls=self.tls)
        for section in ("listen", "health", "admin"):
            settings[section].update(host="127.0.0.1", port=0)
        settings["game"].update(port=free_port(), stop_timeout=3)
        settings["limits"].update(drain_seconds=0.4, failures_per_minute=3)
        self.settings = settings
        with contextlib.redirect_stdout(io.StringIO()):
            self.app = App(settings)
            await self.app.start()
            await until(self.app.supervisor.ready)
        self.output = contextlib.redirect_stdout(io.StringIO())
        self.output.__enter__()
        self.devices = []

    async def asyncTearDown(self):
        for device in self.devices:
            device.close()
        await self.app.shutdown()
        self.output.__exit__(None, None, None)

    async def api(self, method, path, body=None, token=None):
        with open(os.path.join(self.settings["data_dir"], "admin.token")) as file:
            token = token or file.read()
        url = f"http://127.0.0.1:{self.app.port(self.app.admin)}{path}"
        return await asyncio.get_running_loop().run_in_executor(None, cli.call, url, method, body, token)

    async def invite(self, name, **more):
        code, reply = await self.api("POST", "/v1/invites", {"name": name, **more})
        self.assertEqual(code, 200, reply)
        return reply["code"].replace("-", "")

    async def knock(self, credential, player="", secret="", save="", version=7):
        reader, writer, _ = await connect("127.0.0.1", self.app.port(self.app.players), self.app.fingerprint, self.tls)
        device = Device(reader, writer)
        self.devices.append(device)
        writer.write(wire.enter(version, "", credential, player, secret, "Sam", save))
        return device

    async def join(self, name, **more):
        """Invited, connected and playing."""
        device = await self.knock(wire.INVITE, secret=await self.invite(name, **more))
        credential = await device.read(wire.CREDENTIAL)
        _, _, device.player, device.role, device.token = (credential.text() for _ in range(5))
        device.home = (await device.read(wire.WELCOME)).byte()
        return device

    async def refusal(self, device):
        return (await device.read(wire.REFUSE)).text()

    async def gone(self, device):
        await until(lambda: device.player not in self.app.gateway.visits)

    async def test_join_play_leave_and_return_keeps_the_character_on_the_server(self):
        first = await self.join("Ada", role="owner", home=3, save="ignored")
        self.assertEqual((first.role, first.home), ("owner", 2))
        first.press_interact()
        await first.read(wire.STATE)
        first.close()
        await self.gone(first)
        record = json.loads(self.app.world.character(first.player))
        self.assertEqual(record, {"Id": first.player, "Look": {"Name": "Ada"}, "Cash": 1})

        cheat = json.dumps({"Id": "0" * 32, "Cash": 999999})
        again = await self.knock(wire.TOKEN, first.player, first.token, cheat)
        self.assertEqual((await again.read(wire.WELCOME)).byte(), 2)
        again.press_interact()
        await until(lambda: json.loads(self.app.world.character(first.player))["Cash"] == 2)
        self.assertNotIn(wire.SAVE, again.seen)

    async def test_strangers_wrong_versions_and_guessers_are_turned_away(self):
        member = await self.join("Ada")
        self.assertIn("already in this world", await self.refusal(await self.knock(wire.TOKEN, member.player, member.token)))
        self.assertIn("invite only", await self.refusal(await self.knock(wire.NO_CREDENTIAL)))
        self.assertIn("version 7", await self.refusal(await self.knock(wire.TOKEN, member.player, member.token, version=6)))
        for _ in range(3):
            self.assertIn("wrong", await self.refusal(await self.knock(wire.INVITE, secret="NOPE")))
        self.assertIn("Too many", await self.refusal(await self.knock(wire.INVITE, secret="NOPE")))

    async def test_an_open_world_takes_guests_who_make_way_for_members(self):
        await self.api("POST", "/v1/settings", {"access": "open", "max_players": 2})
        guests = []
        for _ in range(2):
            guest = await self.knock(wire.NO_CREDENTIAL)
            await guest.read(wire.WELCOME)
            guests.append(guest)
        self.assertIn("full", await self.refusal(await self.knock(wire.NO_CREDENTIAL)))
        member = await self.join("Ada")
        self.assertIn("needed your place", await self.refusal(guests[1]))
        self.assertEqual(member.home, 2)
        # Only the member's character is kept, never a guest's.
        self.assertLessEqual(set(os.listdir(os.path.join(self.settings["data_dir"], "characters"))), {member.player + ".json"})

    async def test_assigned_homes_are_kept_for_their_members(self):
        await self.invite("Kept", home=1)
        self.app.world.members["f" * 32] = {"id": "f" * 32, "name": "Away", "role": "member", "home": 0, "banned": False, "token": "x"}
        first = await self.join("Ada")
        flatmate = await self.join("Ben", home=3)
        self.assertEqual((first.home, flatmate.home), (1, 2))
        code = await self.invite("Cy", home=3)
        self.assertIn("in use by Ben", await self.refusal(await self.knock(wire.INVITE, secret=code)))
        # The refusal spent nothing.
        self.assertTrue(self.app.world.find_invite(code))

    async def test_admin_kick_ban_and_the_api_needing_its_token(self):
        ada = await self.join("Ada")
        self.assertEqual((await self.api("GET", "/v1/members", token="wrong"))[0], 401)
        code, status = await self.api("GET", "/v1/status")
        self.assertEqual((code, status["ready"], [p["name"] for p in status["online"]]), (200, True, ["Ada"]))
        self.assertNotIn("token", (await self.api("GET", "/v1/members"))[1]["members"][0])

        await self.invite("Bea Two")
        self.assertEqual((await self.api("POST", "/v1/invites", {"member": "Ada"}))[0], 200)
        self.assertEqual((await self.api("POST", "/v1/members/Ada/kick", {"reason": "bedtime"}))[0], 200)
        self.assertEqual(await self.refusal(ada), "bedtime")
        await self.api("POST", "/v1/members/Ada/ban", {})
        self.assertIn("banned", await self.refusal(await self.knock(wire.TOKEN, ada.player, ada.token)))
        self.assertEqual((await self.api("POST", "/v1/members/Nobody/kick", {}))[0], 400)
        self.assertEqual((await self.api("GET", "/v1/nothing"))[0], 404)

        # Names with spaces work, and removing a member takes the codes made for them.
        self.app.world.members["e" * 32] = {"id": "e" * 32, "name": "Bea Two", "role": "member", "home": None, "banned": False, "token": "x"}
        self.assertEqual((await self.api("POST", "/v1/members/Bea%20Two/ban", {}))[0], 200)
        self.assertEqual((await self.api("DELETE", "/v1/members/Ada"))[0], 200)
        await self.invite("Di", home=4)
        invites = (await self.api("GET", "/v1/invites"))[1]["invites"]
        self.assertEqual([(i["name"], i["home"], "hash" in i) for i in invites], [("Bea Two", None, False), ("Di", 4, False)])

    async def test_the_cli_finds_the_running_servers_token(self):
        path = os.path.join(self.settings["data_dir"], "server.json")
        with open(path, "w") as file:
            json.dump({"run_dir": self.settings["run_dir"], "admin": {"port": self.app.port(self.app.admin)}}, file)
        printed = io.StringIO()

        def run():
            with contextlib.redirect_stdout(printed):
                return cli.main(["--config", path, "members"])

        self.assertEqual(await asyncio.get_running_loop().run_in_executor(None, run), 0)
        self.assertIn('"members"', printed.getvalue())

    async def test_only_input_reaches_the_game(self):
        ada = await self.join("Ada")
        ada.writer.write(wire.admit(7, 0, ""))
        await self.gone(ada)

    async def test_a_crashed_or_hung_game_is_restarted_and_health_says_so(self):
        async def ready():
            url = f"http://127.0.0.1:{self.app.port(self.app.health)}/readyz"
            return (await asyncio.get_running_loop().run_in_executor(None, cli.call, url, "GET", None, ""))[0]

        ada = await self.join("Ada")
        first = self.app.supervisor.process.pid
        os.kill(first, signal.SIGKILL)
        self.assertIn("restarting", await self.refusal(ada))
        self.assertEqual(await ready(), 503)
        await until(lambda: self.app.supervisor.ready())
        self.assertNotEqual(self.app.supervisor.process.pid, first)
        self.assertEqual(await ready(), 200)

        second = self.app.supervisor.process.pid
        self.app.supervisor.game["heartbeat_timeout"] = 3
        os.kill(second, signal.SIGSTOP)
        await until(lambda: self.app.supervisor.ready() and self.app.supervisor.process.pid != second, 30)

    async def test_shutdown_tells_players_and_stops_the_game(self):
        ada = await self.join("Ada")
        process = self.app.supervisor.process
        await self.api("POST", "/v1/shutdown", {})
        await asyncio.wait_for(self.app.stop.wait(), 5)
        told = asyncio.ensure_future(self.refusal(ada))
        await self.app.shutdown()
        self.assertIn("shutting down", await told)
        self.assertEqual(process.returncode, 0)

    async def test_a_second_server_cannot_share_the_world(self):
        with self.assertRaises(SystemExit):
            await App(self.settings).start()


@unittest.skipUnless(shutil.which("openssl"), "openssl is not installed")
class Encrypted(Server):
    tls = True


# The encrypted run repeats only what TLS could change.
for name in [n for n in dir(Server) if n.startswith("test_")]:
    if name not in ("test_join_play_leave_and_return_keeps_the_character_on_the_server", "test_admin_kick_ban_and_the_api_needing_its_token"):
        setattr(Encrypted, name, None)

if __name__ == "__main__":
    unittest.main()
