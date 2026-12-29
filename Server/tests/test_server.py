import asyncio
import contextlib
import io
import json
import os
import shutil
import signal
import unittest

from vworld import __main__ as cli
from vworld import wire
from vworld.app import App

from .harness import VERSION, Running, until


class Server(Running):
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
        self.assertIn(f"version {VERSION} and yours is 14",
                      await self.refusal(await self.knock(wire.TOKEN, member.player, member.token, version=14)))
        for _ in range(3):
            self.assertIn("wrong", await self.refusal(await self.knock(wire.INVITE, secret="NOPE")))
        self.assertIn("Too many", await self.refusal(await self.knock(wire.INVITE, secret="NOPE")))
        # Nothing but a good token gets past the limit.
        self.assertIn("Too many", await self.refusal(await self.knock(wire.TOKEN, member.player, "guess")))
        member.close()
        await self.gone(member)
        await (await self.knock(wire.TOKEN, member.player, member.token)).read(wire.WELCOME)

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
        self.app.world.members["f" * 32] = {"id": "f" * 32, "name": "Away", "role": "member", "home": 0, "banned": False, "tokens": []}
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
        self.app.world.members["e" * 32] = {"id": "e" * 32, "name": "Bea Two", "role": "member", "home": None, "banned": False, "tokens": []}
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
        ada.writer.write(wire.admit(VERSION, 0, ""))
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

    async def test_a_backup_is_made_when_one_is_due(self):
        self.app.settings["backup"]["every_hours"] = 24
        task = asyncio.ensure_future(self.app._back_up())
        await until(lambda: self.app.world.backups())
        await asyncio.sleep(0.1)
        task.cancel()
        name, = self.app.world.backups()
        self.assertTrue(name.endswith("-auto.tar.gz"))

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
