"""What a Game Center proof gets and what a token gets, and what a device is told about running the world."""
import asyncio
import json
import time
from unittest import mock

from vworld import __main__ as cli
from vworld import wire
from vworld.gamecenter import GameCenter
from vworld.gateway import NOBODY

from .harness import until, within
from .test_manage import Playing

DEVICE_FIRST = "To run this world from this device, join once with a code for it from the server's own pages"
UNKNOWN = "This world doesn't know this device"


class Identity(Playing):
    async def token_device(self, name):
        """A member joined with a token of their own."""
        world = self.app.world
        code, number = world.invite(member=name)
        token = world.redeem(number, world.invitee(number, name))
        device = await (await self.knock(wire.TOKEN, world.member(name)["id"], token)).credential()
        device.token = token
        # Not read up to Welcome: Pending and Roster come before it.
        return device

    async def leave(self, device):
        device.close()
        await self.gone(device)

    async def test_a_proof_alone_displaces_nobody_as_an_owner(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:pat", "Pat")
        self.app.world.set("max_players", 1)
        pat = await self.admitted("T:pat")
        self.assertEqual(await self.refusal(await self.sign_in("T:olu")), "That world is full")
        await self.token_device("Olu")
        self.assertEqual(await self.refusal(pat), "The owner needed your place")

    async def test_a_token_replaces_an_unproven_visit_by_the_same_member(self):
        self.member("T:olu", "Olu", "owner")
        first = await (await self.sign_in("T:olu")).credential()
        await first.read(wire.WELCOME)
        already = "You are already in this world; try again in a few seconds"
        self.assertEqual(await self.refusal(await self.sign_in("T:olu")), already)
        second = await self.token_device("Olu")
        self.assertEqual(await self.refusal(first), "You signed in to this world on another device")
        await second.read(wire.WELCOME)
        self.assertEqual((list(self.app.gateway.visits), self.app.gateway.visits[second.player].privileged),
                         ([second.player], True))
        again = await self.knock(wire.TOKEN, second.player, second.token)
        self.assertEqual(await self.refusal(again), already)

    async def pending(self, device):
        reader = await device.read(wire.PENDING)
        return [(reader.text(), reader.text()) for _ in range(reader.int32())]

    async def test_a_game_center_proof_alone_plays_but_does_not_run_the_world(self):
        self.member("T:olu", "Olu", "owner")
        self.app.world.ask("T:bea", "Bea", "198.51.100.1")
        bea = self.app.world.requests()[0]["id"]
        olu = await (await self.sign_in("T:olu")).credential()
        self.assertEqual((olu.role, olu.token), ("owner", ""))
        olu.writer.write(wire.decide(bea, True))
        self.assertEqual(await self.told(olu, "set", "name", "x"), (False, DEVICE_FIRST))
        self.assertFalse({wire.PENDING, wire.ROSTER} & (set(olu.seen) | await self.kinds(olu)))
        self.assertEqual(([r["name"] for r in self.app.world.requests()], self.app.world.data["name"]), (["Bea"], "OpenTown world"))

    async def test_a_code_for_a_member_makes_a_second_device_that_runs_the_world(self):
        self.member("T:olu", "Olu", "owner")
        olu = await self.token_device("Olu")
        # Such a code comes from the server's own side; the game has no way to ask for one.
        self.assertEqual(await self.told(olu, "device"), (False, "This world can't do that"))
        code, _ = self.app.world.invite(member=olu.player)

        await self.leave(olu)
        second = await (await self.with_code("T:olu", code)).credential()
        self.assertEqual((second.player, bool(second.token)), (olu.player, True))
        await second.read(wire.ROSTER)
        await self.leave(second)
        for token in (olu.token, second.token):
            device = await (await self.knock(wire.TOKEN, olu.player, token)).credential()
            await device.read(wire.ROSTER)
            await self.leave(device)

    async def test_the_admin_can_sign_a_member_out_and_unlink_their_game_center(self):
        self.member("T:ada", "Ada")
        ada = await self.token_device("Ada")
        self.assertEqual((await self.api("POST", "/v1/members/Ada/signout", {}))[0], 200)
        self.assertEqual(await self.refusal(ada), "You were signed out of this world")
        await self.gone(ada)
        self.assertTrue((await self.refusal(await self.knock(wire.TOKEN, ada.player, ada.token))).startswith(UNKNOWN))
        self.assertEqual((await self.api("POST", "/v1/members/Ada/unlink", {}))[0], 200)
        self.assertEqual((await self.api("POST", "/v1/members/Ada/unlink", {}))[0], 400)
        self.assertEqual(await self.refusal(await self.sign_in("T:ada", "Ada")), NOBODY)
        member = self.app.world.member("Ada")
        self.assertEqual((member["tokens"], member.get("game_center")), ([], None))
        done = [e["action"] for e in self.app.audit.tail()]
        self.assertIn("POST /v1/members/Ada/signout", done)
        self.assertIn("POST /v1/members/Ada/unlink", done)
        self.assertEqual([cli.request(cli.parser().parse_args([command, "Ada"])) for command in ("unlink", "signout")],
                         [("POST", "/v1/members/Ada/unlink", {}), ("POST", "/v1/members/Ada/signout", {})])

    async def test_a_proof_is_good_once(self):
        self.member("T:ada", "Ada")
        proof = self.proof("T:ada")
        first = await (await self.sign_in("T:ada", secret=proof)).credential()
        await self.leave(first)
        self.assertEqual(await self.refusal(await self.sign_in("T:ada", secret=proof)),
                         "That Game Center sign-in has been used; try again")
        with mock.patch("vworld.gamecenter.MOST_USED", 3):
            for _ in range(5):
                await self.app.gateway.game_center.verify("T:ada", self.proof("T:ada"))
        self.assertEqual(len(self.app.gateway.game_center.used), 3)

    async def test_an_invite_still_works_when_the_proof_cannot_be_checked(self):
        game_center = self.app.gateway.game_center
        fetch, bundles = game_center.fetch, game_center.bundle_ids

        def unreachable(url):
            raise OSError("unreachable")

        stale = self.proof("T:x", age=3600)
        cases = {
            "no bundle ids": ([], fetch, self.proof("T:x")),
            "bad signature": (bundles, fetch, self.proof("T:someone-else")),
            "unreachable": (bundles, unreachable, self.proof("T:x")),
            "stale": (bundles, fetch, stale),
        }
        for number, (why, (game_center.bundle_ids, game_center.fetch, proof)) in enumerate(cases.items()):
            game_center.keys.clear()
            code = await self.invite(f"Guest {number}")
            device = await (await self.knock(wire.GAME_CENTER, "T:x", f"{proof}\n{code}")).credential()
            member = self.app.world.members[device.player]
            self.assertEqual((bool(device.token), member.get("game_center"), len(member["tokens"])), (True, None, 1), why)
            await self.leave(device)

        self.assertIn("Game Center", await self.refusal(await self.sign_in("T:x", secret=stale)))
        await self.api("POST", "/v1/settings", {"access": "open"})
        guest = await (await self.sign_in("T:x", secret=stale)).credential()
        self.assertEqual((guest.role, guest.token), ("guest", ""))

    async def test_the_character_setting_is_read_once_for_a_visit(self):
        await self.api("POST", "/v1/settings", {"characters": "bring"})
        ada = await self.join("Ada")
        await self.api("POST", "/v1/settings", {"characters": "world"})
        ada.press_interact()
        await ada.read(wire.SAVE)
        ben = await self.join("Ben")
        ben.press_interact()
        await until(lambda: json.loads(self.app.world.character(ben.player) or "{}").get("Cash") == 1)
        self.assertEqual((ada.characters, ben.characters, wire.SAVE in ben.seen, self.app.world.character(ada.player)),
                         ("bring", "world", False, ""))

    async def test_a_demoted_admin_is_sent_an_empty_roster_once(self):
        self.member("T:amy", "Amy", "admin")
        amy = await self.token_device("Amy")
        await self.roster(amy)
        await self.api("POST", "/v1/members/Amy/role", {"role": "member"})
        async def cleared():
            while (await amy.read(wire.ROSTER)).text():
                pass

        await within(15, "empty roster", cleared())
        await self.api("POST", "/v1/settings", {"name": "Renamed"})
        self.assertNotIn(wire.ROSTER, await self.kinds(amy))
        await self.api("POST", "/v1/members/Amy/role", {"role": "admin"})
        self.assertEqual((await self.roster(amy))["world"], "Renamed")

    async def test_visiting_guests_are_in_the_roster_and_can_be_sent_out(self):
        await self.api("POST", "/v1/settings", {"access": "open"})
        self.member("T:olu", "Olu", "owner")
        olu = await self.token_device("Olu")
        guest = await (await self.knock(wire.NO_CREDENTIAL, name="Vis")).credential()
        board = await self.roster(olu, lambda b: len(b["members"]) == 2)
        self.assertEqual(board["members"][1], {"id": guest.player, "name": "Vis", "role": "guest", "home": 2, "online": True,
                                               "banned": False, "you": False})
        self.assertEqual(await self.told(olu, "kick", guest.player), (True, "Vis was sent out"))
        self.assertIn("removed by an admin", await self.refusal(guest))

    async def test_a_decide_that_is_not_acted_on_is_answered_with_the_list(self):
        self.member("T:olu", "Olu", "owner")
        self.app.world.ask("T:bea", "Bea", "198.51.100.1")
        olu = await self.token_device("Olu")
        waiting = await self.pending(olu)
        self.app.gateway.decisions.limit = 1
        self.app.gateway.decisions.add(olu.player)
        olu.writer.write(wire.decide(waiting[0][0], True))
        self.assertEqual(await self.pending(olu), waiting)
        self.app.gateway.decisions.limit = 10
        olu.writer.write(wire.decide("nothing", True))
        self.assertEqual(await self.pending(olu), waiting)

    async def test_an_admin_cannot_put_anyone_in_an_owners_home(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:amy", "Amy", "admin")
        self.app.world.set_home("Olu", 0)
        self.app.world.ask("T:bea", "Bea", "198.51.100.1")
        bea = self.app.world.requests()[0]["id"]
        amy = await self.token_device("Amy")
        theirs = (False, "That home is an owner's")
        self.assertEqual([await self.told(amy, "home", amy.player, "1"), await self.told(amy, "approve", bea, "1")], [theirs] * 2)
        self.assertEqual(await self.told(amy, "approve", bea, "2"), (True, "Bea was let in"))
        self.assertEqual(self.shown(), {"Olu": ("owner", 0, False), "Amy": ("admin", None, False), "Bea": ("member", 1, False)})

    async def test_a_removed_member_is_out_of_the_store_before_they_are_disconnected(self):
        self.member("T:ada", "Ada")
        ada = await self.token_device("Ada")
        removing = asyncio.ensure_future(self.api("DELETE", "/v1/members/Ada"))
        self.assertEqual(await self.refusal(ada), "You were removed from this world")
        self.assertNotIn(ada.player, self.app.world.members)
        self.assertIn(ada.player, self.app.gateway.visits)
        self.assertTrue((await self.refusal(await self.knock(wire.TOKEN, ada.player, ada.token))).startswith(UNKNOWN))
        self.assertEqual((await removing)[0], 200)

    async def test_the_message_is_neutral_unless_the_game_really_is_restarting(self):
        readers, connect = [], asyncio.open_connection

        async def tapped(host=None, port=None, **options):
            reader, writer = await connect(host, port, **options)
            if port == self.settings["game"]["port"]:
                readers.append(reader)
            return reader, writer

        with mock.patch("asyncio.open_connection", tapped):
            ada = await self.join("Ada")
        # The game lets go of this one player and carries on.
        readers[0].feed_eof()
        self.assertEqual(await self.refusal(ada), "Lost touch with the town")


for name in [n for n in dir(Playing) if n.startswith("test_")]:
    setattr(Identity, name, None)
