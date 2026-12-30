"""Linking Game Center with an invite, the owner's claim link, and running the world from the game."""
import asyncio
import json
import os
import re
import stat
import time
import unittest
from unittest import mock

from vworld import __main__ as cli
from vworld import log, wire

from . import test_ui
from .harness import until, within
from .test_gamecenter import Signing

WRONG = "That invite code is wrong, used up or out of date"
OWNERS = "Only an owner can do that"
PAGES_ONLY = "An owner can only be changed from the server's pages"
YOURSELF = "You can't do that to yourself"


class Playing(Signing):
    def adjust(self, settings):
        super().adjust(settings)
        settings["limits"].update(joins_per_minute=200, idle_seconds=60)

    async def device_of(self, player):
        """A member's Game Center device that also brings a device code, so it may run the world."""
        code, _ = self.app.world.invite(member=self.app.world.game_center_member(player)["id"])
        return await self.with_code(player, code)

    async def admitted(self, player, name="Sam"):
        device = await (await self.device_of(player)).credential()
        await device.read(wire.WELCOME)
        return device

    async def told(self, device, action, target="", value=""):
        device.writer.write(wire.manage(action, target, value))
        reader = await device.read(wire.TOLD)
        return bool(reader.byte()), reader.text()

    async def roster(self, device, until_true=lambda board: True):
        async def next_match():
            while True:
                board = json.loads((await device.read(wire.ROSTER)).text())
                if until_true(board):
                    return board

        return await within(15, "roster that matches", next_match())

    async def kinds(self, device, seconds=1.5):
        """The kinds of message that arrive in the next while."""
        found, end = set(), time.monotonic() + seconds
        while time.monotonic() < end:
            found.add((await asyncio.wait_for(wire.read_frame(device.reader), 10))[0])
        return found

    def shown(self):
        return {m["name"]: (m["role"], m["home"], m["banned"]) for m in self.app.world.members.values()}


class Linking(Playing):
    async def test_an_invite_after_the_proof_links_the_game_center_id_to_a_new_or_existing_member(self):
        world = self.app.world
        code = await self.invite("Ada", role="admin", home=2)
        await self.refusal(await self.sign_in("T:ada", "Ada"))
        ada = await (await self.with_code("T:ada", code)).credential()
        self.assertEqual((ada.role, bool(ada.token), (await ada.read(wire.WELCOME)).byte()), ("admin", True, 1))
        self.assertEqual(world.game_center_member("T:ada")["id"], ada.player)
        # The invite is spent, and the request made before it is not left to be approved twice.
        self.assertEqual((world.data["invites"], world.requests()), ({}, []))

        old = await self.join("Cy", home=3)
        old.close()
        await self.gone(old)
        again = (await self.api("POST", "/v1/invites", {"member": "Cy"}))[1]["code"]
        cy = await (await self.with_code("T:cy", again)).credential()
        self.assertEqual(cy.player, old.player)
        # A second device, not a replacement.
        self.assertTrue(world.authenticate(old.player, old.token) and world.authenticate(cy.player, cy.token))

        spare = await self.invite("Spare")
        ada.close()
        await self.gone(ada)
        self.assertEqual((await (await self.with_code("T:ada", spare)).credential()).player, ada.player)
        self.assertTrue(world.find_invite(spare))

    async def test_a_wrong_or_used_code_is_refused_and_asks_nothing(self):
        code = await self.invite("Ada")
        await (await self.with_code("T:ada", code)).credential()
        self.assertEqual([await self.refusal(await self.with_code("T:bea", c)) for c in (code, "NOPE")], [WRONG, WRONG])
        self.assertEqual(self.app.world.requests(), [])


class Claim(Playing):
    tls = True

    def kept(self):
        with open(os.path.join(self.settings["data_dir"], "claim.txt")) as file:
            return file.read().strip()

    async def test_the_owners_link_lasts_until_there_is_an_owner(self):
        path, claim = os.path.join(self.settings["data_dir"], "claim.txt"), self.app.operations.claim
        link = self.kept()
        self.assertRegex(link, rf"^opentown://YOUR-SERVER-ADDRESS:0/\?fp={self.app.fingerprint}&invite=[A-Z2-9]{{5}}-[A-Z2-9]{{5}}$")
        self.assertEqual(stat.S_IMODE(os.stat(path).st_mode), 0o600)
        code = link.split("invite=")[1]
        self.assertEqual(cli.request(cli.parser().parse_args(["claim"])), ("POST", "/v1/claim", {}))
        self.assertEqual((await self.api("POST", "/v1/claim", {}))[1], {"link": link})
        self.assertEqual((await self.api("GET", "/v1/invites"))[1], {"invites": []})

        await self.api("POST", "/v1/backups", {})
        backup, = self.app.world.backups()
        await self.api("POST", "/v1/rotate-certificate", {})
        rotated = self.kept()
        self.assertIn(self.app.fingerprint, rotated)
        self.assertNotIn(code, rotated)
        self.assertIsNone(self.app.world.find_invite(code))

        olu = await (await self.with_code("T:olu", rotated.split("invite=")[1], "Olu")).credential()
        self.assertEqual((olu.role, bool(olu.token)), ("owner", True))
        self.assertEqual((os.path.exists(path), claim(), "claim" in self.app.world.data), (False, "", False))
        self.assertEqual(await self.api("POST", "/v1/claim", {}), (400, {"error": "This world already has an owner"}))

        # A backup from before the owner brings back an ownerless world, and so a new link.
        await self.api("POST", "/v1/restore", {"backup": backup})
        self.assertNotIn(self.kept().split("invite=")[1], (code, rotated.split("invite=")[1]))

        said = json.dumps(list(log.recent)) + json.dumps(self.app.audit.tail())
        self.assertIn("no_owner", said)
        for secret in (code, rotated.split("invite=")[1], self.kept().split("invite=")[1]):
            self.assertNotIn(secret, said)
            self.assertNotIn(secret.replace("-", ""), said)


class Rosters(Playing):
    async def test_a_renamed_world_tells_everyone_playing_in_it(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:bo", "Bo")
        olu, bo = await self.admitted("T:olu"), await self.admitted("T:bo")
        self.assertEqual(await self.told(olu, "set", "name", "Maple Street"), (True, "Saved"))
        for device in (olu, bo):
            # Who they are again, under the new name, and no new token: nothing else about them has changed.
            reader = await device.read(wire.CREDENTIAL)
            self.assertEqual([reader.text() for _ in range(6)][1::3], ["Maple Street", ""])

    async def test_owners_and_admins_are_shown_the_world_and_every_change_to_it(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:bo", "Bo")
        self.member("T:amy", "Amy", "admin")
        olu = await self.device_of("T:olu")
        first = await self.roster(olu)
        self.assertLess(list(olu.seen).index(wire.PENDING), list(olu.seen).index(wire.ROSTER))
        ids = {m["name"]: m["id"] for m in self.app.world.members.values()}

        def person(name, role, **more):
            return {"id": ids[name], "name": name, "role": role, "home": 0, "online": False, "banned": False, "you": False, **more}

        self.assertEqual(first, {
            "world": "OpenTown world", "link": "", "access": "invite", "characters": "world", "max_players": 4, "walkers": 60,
            "drivers": 28, "restart_needed": False, "requests": [],
            "members": [person("Olu", "owner", online=True, you=True), person("Amy", "admin"), person("Bo", "member")]})

        began = time.monotonic()
        await self.api("POST", "/v1/members/Bo/home", {"home": 3})
        await self.api("POST", "/v1/settings", {"walkers": 5})
        await (await self.sign_in("T:dee", "Dee")).wait()
        board = await self.roster(olu)
        # Held back a second since the last, so the three changes arrive together.
        self.assertGreater(time.monotonic() - began, 0.5)
        self.assertEqual((board["members"][2]["home"], board["walkers"], board["restart_needed"],
                          [r["name"] for r in board["requests"]]), (3, 5, True, ["Dee"]))

        bo = await self.admitted("T:bo")
        await self.roster(olu, lambda b: b["members"][2]["online"])

        def you(board):
            return [(m["name"], m["role"]) for m in board["members"] if m["you"]]

        # A member is sent nothing: the first roster Bo gets is the one that makes them an admin.
        await self.api("POST", "/v1/members/Bo/role", {"role": "admin"})
        self.assertEqual(you(await self.roster(bo)), [("Bo", "admin")])
        await self.api("POST", "/v1/members/Bo/role", {"role": "member"})
        async def cleared():
            while (await bo.read(wire.ROSTER)).text():
                pass

        await within(15, "empty roster", cleared())
        await self.api("POST", "/v1/settings", {"name": "Renamed"})
        # Once the owner has it, anything wrongly sent to Bo has been sent too.
        await self.roster(olu, lambda b: b["world"] == "Renamed")
        await self.api("POST", "/v1/members/Bo/role", {"role": "admin"})
        self.assertEqual(you(await self.roster(bo)), [("Bo", "admin")])


class Managing(Playing):
    async def test_each_role_may_do_only_its_own_things_and_nothing_reaches_the_game(self):
        world = self.app.world
        for name, role in (("Olu", "owner"), ("Oz", "owner"), ("Amy", "admin"), ("Cal", "admin"), ("Bo", "member"), ("Pat", "member")):
            self.member(f"T:{name}", name, role)
        for index, name in enumerate(("Bea", "Dee", "Mal")):
            world.ask(f"T:{name}", name, f"198.51.100.{index}")
        asked = {r["name"]: r["id"] for r in world.requests()}
        ids = {m["name"]: m["id"] for m in world.members.values()}
        to_game, connect = [], asyncio.open_connection

        async def tapped(host=None, port=None, **options):
            reader, writer = await connect(host, port, **options)
            if port == self.settings["game"]["port"]:
                write = writer.write
                writer.write = lambda data: to_game.append(data[4]) or write(data)
            return reader, writer

        with mock.patch("asyncio.open_connection", tapped):
            devices = {name: await self.admitted(f"T:{name}") for name in ("Olu", "Amy", "Pat")}

        cases = [
            ("Amy", "approve", asked["Bea"], "2", True, "Bea was let in"),
            ("Amy", "decline", asked["Dee"], "", True, "Dee was turned down"),
            ("Amy", "approve", asked["Mal"], "9", False, "There is no home 9"),
            ("Amy", "approve", "nothing", "", False, "No such request"),
            *[("Amy", action, target, value, False, OWNERS) for action, target, value in (
                ("block", asked["Mal"], ""), ("role", ids["Bo"], "admin"), ("remove", ids["Bo"], ""), ("set", "name", "x"),
                ("save", "", ""), ("backup", "", ""), ("restart-game", "", ""),
                ("kick", ids["Cal"], ""), ("ban", ids["Cal"], ""), ("unban", ids["Cal"], ""), ("home", ids["Cal"], "1"))],
            *[(who, action, ids[target], "1", False, PAGES_ONLY)
              for who, target in (("Amy", "Olu"), ("Olu", "Oz"), ("Olu", "Olu"))
              for action in ("kick", "ban", "unban", "home", "role", "remove") if who == "Olu" or action not in ("role", "remove")],
            ("Amy", "ban", ids["Amy"], "", False, YOURSELF),
            ("Amy", "home", ids["Amy"], "4", True, "Amy now has home 4"),
            ("Amy", "home", ids["Bo"], "7", False, "There is no home 7"),
            ("Amy", "home", ids["Bo"], "3", True, "Bo now has home 3"),
            ("Amy", "home", ids["Bo"], "none", True, "Bo has no home now"),
            ("Amy", "ban", ids["Bo"], "", True, "Bo is banned"),
            ("Amy", "unban", ids["Bo"], "", True, "Bo may come back"),
            ("Amy", "kick", ids["Bo"], "", False, "Bo is not playing"),
            ("Amy", "kick", "Bo", "", False, "That player isn't here any more"),
            ("Amy", "promote", ids["Bo"], "", False, "This world can't do that"),
            ("Amy", "kick", ids["Pat"], "", True, "Pat was sent out"),
            ("Olu", "role", ids["Bo"], "owner", False, "Only the server's pages can make an owner"),
            ("Olu", "role", ids["Bo"], "boss", False, "There is no role like that"),
            ("Olu", "role", ids["Bo"], "admin", True, "Bo is now an admin"),
            ("Olu", "home", ids["Cal"], "1", True, "Cal now has home 1"),
            ("Olu", "ban", ids["Cal"], "", True, "Cal is banned"),
            ("Olu", "remove", ids["Cal"], "", True, "Cal was removed"),
            ("Olu", "block", asked["Mal"], "", True, "Mal was turned down and can't ask again"),
            ("Olu", "set", "name", "Our town", True, "Saved"),
            ("Olu", "set", "access", "open", True, "Saved"),
            ("Olu", "set", "characters", "import", True, "Saved"),
            ("Olu", "set", "max_players", "3", True, "Saved"),
            ("Olu", "set", "walkers", "999", False, "999 is not allowed for walkers"),
            ("Olu", "set", "walkers", "5", True, "Saved. It takes effect when the town restarts"),
            ("Olu", "set", "drivers", "2", True, "Saved. It takes effect when the town restarts"),
            ("Olu", "set", "map", "default", False, "There is no setting like that"),
            ("Olu", "save", "", "", True, "Saved"),
            ("Olu", "backup", "", "", True, "Backed up"),
        ]
        said = [(*case[:4], *await self.told(devices[case[0]], *case[1:4])) for case in cases]
        self.assertEqual(said, cases)
        self.assertIn("removed by an admin", await self.refusal(devices["Pat"]))
        self.assertEqual(self.shown(), {
            "Olu": ("owner", None, False), "Oz": ("owner", None, False), "Amy": ("admin", 3, False),
            "Bo": ("admin", None, False), "Pat": ("member", None, False), "Bea": ("member", 1, False)})
        self.assertEqual((world.requests(), world.data["game_center_bans"], world.data["name"], world.settings, len(world.backups())),
                         ([], {"T:Mal": "Mal"}, "Our town", {"access": "open", "characters": "import", "max_players": 3,
                                                             "walkers": 5, "drivers": 2, "map": "default"}, 1))

        done = [(e["who"], e["action"], e["result"].split(":")[0]) for e in self.app.audit.tail()]
        for entry in (("game Amy", f"POST /v1/requests/{asked['Bea']}/approve", "ok"), ("game Amy", "manage block", "refused"),
                      ("game Olu", f"DELETE /v1/members/{ids['Cal']}", "ok"), ("game Olu", "POST /v1/settings", "ok"),
                      ("game Olu", "manage home", "refused"), ("game Amy", f"POST /v1/members/{ids['Bo']}/kick", "Bo is not playing")):
            self.assertIn(entry, done)

        first = self.app.supervisor.process.pid
        self.assertEqual(await self.told(devices["Olu"], "restart-game"), (True, "The town is restarting"))
        self.assertIn("restarting", await self.refusal(devices["Olu"]))
        await until(lambda: self.app.supervisor.ready() and self.app.supervisor.process.pid != first)
        self.assertEqual(sorted(set(to_game)), [wire.INPUT, wire.ADMIT])

    async def test_others_are_ignored_demotion_is_immediate_and_instructions_are_limited(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:amy", "Amy", "admin")
        self.member("T:pat", "Pat")
        amy, pat = await self.admitted("T:amy"), await self.admitted("T:pat")
        self.app.gateway.decisions.limit = 3
        pat.writer.write(wire.manage("set", "name", "Mine now"))
        self.assertNotIn(wire.TOLD, await self.kinds(pat))
        self.assertEqual(self.app.world.data["name"], "OpenTown world")
        self.assertIn("manage_ignored", [record["event"] for record in log.tail()])

        # A Decide is counted with them; the longest Manage is taken.
        self.assertEqual(len(wire.manage("kick", "x" * 504)) - 5, wire.MANAGE_BYTES)
        amy.writer.write(wire.decide("nothing", True))
        self.assertEqual([await self.told(amy, "kick", "x" * 504), await self.told(amy, "home", "x", "1")],
                         [(False, "That player isn't here any more")] * 2)
        self.assertEqual(await self.told(amy, "kick", "x"), (False, "Too many changes; wait a minute"))

        self.app.gateway.decisions.limit = 100
        await self.api("POST", "/v1/members/Amy/role", {"role": "member"})
        amy.writer.write(wire.manage("ban", self.app.world.member("Pat")["id"]))
        self.assertNotIn(wire.TOLD, await self.kinds(amy))
        self.assertFalse(self.app.world.member("Pat")["banned"])

        # Only Manage got room to be larger.
        amy.writer.write(wire.frame(wire.MANAGE, bytes(600)))
        pat.writer.write(wire.frame(wire.INPUT, bytes(128)))
        await self.gone(amy)
        await self.gone(pat)


class Pages(test_ui.Pages):
    async def test_the_overview_shows_the_owners_link_as_text_until_there_is_an_owner(self):
        self.app.settings["public_address"] = "\"><script>x()</script>"
        browser = await self.signed_in()
        text = (await self.web(browser, "GET", "/"))[2]
        self.assertNotIn("<script>x()", text)
        self.assertRegex(text, r'value="opentown://&quot;&gt;&lt;script&gt;[^"]*invite=[A-Z2-9]{5}-')
        self.app.world.invite(role="owner")
        number, = self.app.world.data["invites"]
        self.app.world.redeem(number, self.app.world.invitee(number, "Olu"))
        self.assertNotIn("has no owner", (await self.web(browser, "GET", "/"))[2])


for name in [n for n in dir(test_ui.Pages) if n.startswith("test_") and n in vars(test_ui.Pages)]:
    setattr(Pages, name, None)


if __name__ == "__main__":
    unittest.main()
