"""The waiting room: someone who asks to join is held until an owner or admin answers."""
import asyncio
import json
import os
import signal
import time
import unittest
from unittest import mock

from vworld import app as server
from vworld import config, wire
from vworld.gateway import BANNED, DECLINED, NOBODY, STARTING, STILL_WAITING

from .harness import until, within
from .test_manage import Playing

WORLD = "OpenTown world"
WAITING_FOR_OLU = (WORLD, "Waiting for Olu to let you in")


class Room(Playing):
    async def owner(self):
        self.member("T:olu", "Olu", "owner")
        return await self.admitted("T:olu")

    async def ask(self, player="T:bea", name="Bea"):
        device = await self.sign_in(player, name)
        self.assertEqual(await device.wait(), WAITING_FOR_OLU)
        return device

    async def pending(self, device):
        reader = await device.read(wire.PENDING)
        return [(reader.text(), reader.text()) for _ in range(reader.int32())]

    def number(self):
        request, = self.app.world.requests()
        return request["id"]

    async def admin(self, path, body=None):
        code, reply = await self.api("POST", path, body or {})
        self.assertEqual(code, 200, reply)

    async def playing(self, device):
        """Its Credential and Welcome, having been held on this same connection."""
        await device.credential()
        await device.read(wire.WELCOME)
        return device


class Answered(Room):
    async def test_the_owners_yes_lets_the_asker_in_on_the_same_connection_and_from_then_on(self):
        self.member("T:amy", "Amy", "admin")
        await self.admitted("T:amy")
        owner = await self.owner()
        # The owner is named, though the admin got here first.
        bea = await self.ask()
        (request, name), = await self.pending(owner)
        self.assertEqual((name, sum(self.app.gateway.open.values()), sum(self.app.gateway.pending.values())), ("Bea", 3, 0))
        owner.writer.write(wire.decide(request, True))
        await self.playing(bea)
        member = self.app.world.game_center_member("T:bea")
        self.assertEqual((bea.player, bea.role, bea.token, self.app.gateway.held), (member["id"], "member", "", {}))
        bea.press_interact()
        await until(lambda: json.loads(self.app.world.character(bea.player) or "{}").get("Cash") == 1)
        bea.close()
        await self.gone(bea)
        again = await self.playing(await self.sign_in("T:bea", "Bea"))
        self.assertEqual((again.player, wire.WAIT in again.seen), (bea.player, False))

    async def test_an_approval_or_a_link_from_the_admin_api_lets_them_in_too(self):
        await self.owner()
        bea = await self.ask()
        await self.admin(f"/v1/requests/{self.number()}/approve", {"role": "admin", "home": 3})
        await bea.credential()
        self.assertEqual((bea.role, (await bea.read(wire.WELCOME)).byte()), ("admin", 2))

        cy = self.member("T:old", "Cy")
        device = await self.ask("T:cy", "Cy")
        await self.admin(f"/v1/members/{cy['id']}/link", {"request": self.number()})
        await self.playing(device)
        self.assertEqual(device.player, cy["id"])

    async def test_every_no_reaches_the_one_waiting(self):
        owner = await self.owner()
        # The address ban throws the owner out too, so it goes last.
        cases = {
            "declined": (lambda: self.told(owner, "decline", self.number()), DECLINED),
            "blocked": (lambda: self.told(owner, "block", self.number()), BANNED),
            "address banned": (lambda: self.admin("/v1/bans", {"address": "127.0.0.1"}), BANNED),
        }
        said = {}
        for why, (answer, _) in cases.items():
            device = await self.ask(f"T:{why}", why)
            await answer()
            said[why] = await self.refusal(device)
        self.assertEqual(said, {why: expected for why, (_, expected) in cases.items()})
        self.app.world.ban_address("127.0.0.1", False)
        self.assertEqual(await self.refusal(await self.sign_in("T:blocked")), BANNED)

    async def test_a_second_knock_takes_the_place_of_the_first(self):
        await self.owner()
        first = await self.ask()
        second = await self.ask()
        self.assertEqual(await self.refusal(first), STILL_WAITING)
        self.assertEqual((list(self.app.gateway.held), len(self.app.world.requests())), (["T:bea"], 1))
        await self.admin(f"/v1/requests/{self.number()}/approve")
        await self.playing(second)


class Guards(Room):
    async def test_a_yes_that_can_not_be_honoured_says_why_and_the_member_is_kept(self):
        owner = await self.owner()
        home = self.app.gateway.visits[owner.player].home
        cases = {"full": ({"home": None}, 1, "That world is full"),
                 "home": ({"home": home + 1}, 4, "Your home is in use by Olu")}
        said = {}
        for why, (approval, most, _) in cases.items():
            self.app.world.set("max_players", most)
            device = await self.ask(f"T:{why}", why)
            await self.admin(f"/v1/requests/{self.number()}/approve", approval)
            said[why] = await self.refusal(device)
        self.assertEqual(said, {why: expected for why, (_, _, expected) in cases.items()})
        self.assertEqual([bool(self.app.world.game_center_member(f"T:{why}")) for why in cases], [True, True])

    async def test_a_yes_to_a_world_that_has_gone_quiet_is_not_acted_on(self):
        await self.owner()
        device = await self.ask()
        with mock.patch.object(self.app.supervisor, "status", return_value=None):
            await self.admin(f"/v1/requests/{self.number()}/approve")
            self.assertEqual(await self.refusal(device), STARTING)
        self.assertEqual(len(self.app.gateway.visits), 1)

    async def test_a_game_that_dies_tells_the_one_waiting_that_it_is_restarting(self):
        await self.owner()
        device = await self.ask()
        os.killpg(self.app.supervisor.process.pid, signal.SIGKILL)
        self.assertEqual(await self.refusal(device), "The world is restarting")

    async def test_a_demoted_approver_leaves_nobody_to_wait_for(self):
        self.member("T:amy", "Amy", "admin")
        await self.admitted("T:amy")
        device = await self.sign_in("T:bea", "Bea")
        await device.wait()
        await self.admin(f"/v1/members/{self.app.world.member('Amy')['id']}/role", {"role": "member"})
        self.assertEqual(await self.refusal(device), STILL_WAITING)

    async def test_shutting_down_tells_the_one_waiting(self):
        await self.owner()
        device = await self.ask()
        stopping = asyncio.ensure_future(self.app.shutdown())
        self.assertEqual(await self.refusal(device), "The world is shutting down")
        await stopping

    async def test_an_instruction_still_queued_when_its_sender_is_demoted_is_not_carried_out(self):
        self.member("T:amy", "Amy", "admin")
        self.member("T:pat", "Pat")
        amy = await self.admitted("T:amy")
        pat = self.app.world.member("Pat")
        async with self.app.gateway.orders:
            amy.writer.write(wire.manage("ban", pat["id"]))
            await until(lambda: self.app.gateway.managing)
            self.app.world.set_role("Amy", "member")
        reader = await amy.read(wire.TOLD)
        self.assertEqual((bool(reader.byte()), reader.text(), pat["banned"]),
                         (False, "Only an owner or admin can do that", False))


class Unanswered(Room):
    async def test_with_nobody_to_let_them_in_they_learn_the_world_and_are_refused(self):
        self.member("T:olu", "Olu", "owner")
        self.member("T:pat", "Pat")

        async def nobody():
            pass

        cases = {
            "nobody playing": nobody,
            "only a member": lambda: self.admitted("T:pat"),
            # Without a token or code the owner may not run the world, so cannot answer.
            "an owner on Game Center alone": lambda: self.playing_alone("T:olu"),
        }
        said = {}
        for why, arrive in cases.items():
            await arrive()
            device = await self.sign_in("T:bea", "Bea")
            said[why] = (await device.wait())[0], await self.refusal(device)
        self.assertEqual(said, dict.fromkeys(cases, (WORLD, NOBODY)))
        self.assertEqual(([r["name"] for r in self.app.world.requests()], self.app.gateway.held), (["Bea"], {}))

    async def playing_alone(self, player):
        await self.playing(await self.sign_in(player))

    async def test_a_waiting_device_keeps_hearing_that_the_server_is_there(self):
        self.app.gateway.limits["wait_beat_seconds"] = 0.3
        await self.owner()
        device = await self.ask()
        began = time.monotonic()
        self.assertEqual([await within(2, "another Wait", device.wait()) for _ in range(2)], [WAITING_FOR_OLU] * 2)
        self.assertGreater(time.monotonic() - began, 0.4)

    async def test_waiting_ends_at_the_time_limit_or_when_the_owner_leaves_and_the_request_stays(self):
        owner = await self.owner()
        self.app.gateway.limits["wait_minutes"] = 0.5 / 60
        began = time.monotonic()
        self.assertEqual(await self.refusal(await self.ask()), STILL_WAITING)
        self.assertGreater(time.monotonic() - began, 0.4)
        self.app.gateway.limits["wait_minutes"] = 5
        device = await self.ask()
        owner.close()
        self.assertEqual(await self.refusal(device), STILL_WAITING)
        self.assertEqual([r["name"] for r in self.app.world.requests()], ["Bea"])

    async def test_hanging_up_or_speaking_leaves_the_request_to_be_approved_later(self):
        await self.owner()
        (await self.ask()).close()
        await until(lambda: not self.app.gateway.held)
        chatty = await self.ask()
        chatty.press_interact()

        async def dropped():
            while await wire.read_frame(chatty.reader):
                pass

        await within(5, "the connection to close", dropped())
        await self.admin(f"/v1/requests/{self.number()}/approve")
        later = await self.playing(await self.sign_in("T:bea", "Bea"))
        self.assertNotIn(wire.WAIT, later.seen)

    async def test_a_restart_tells_the_one_waiting_why(self):
        owner = await self.owner()
        device = await self.ask()
        self.assertEqual(await self.told(owner, "restart-game"), (True, "The town is restarting"))
        self.assertEqual(await self.refusal(device), "The world is restarting")


class Awake(Room):
    def adjust(self, settings):
        super().adjust(settings)
        settings["idle"].update(minutes=60, wake_minutes=60)

    async def test_the_world_does_not_go_to_sleep_under_a_waiting_player(self):
        # A held connection also counts as a join on its way in, which would hide whether waiting counts.
        patch = mock.patch.object(server, "JOIN_GRACE", 0)
        patch.start()
        self.addCleanup(patch.stop)
        # Counted from here, with room for a slow machine to sign two devices in.
        self.settings["idle"].update(minutes=3 / 60, wake_minutes=3 / 60)
        self.app.idle_from = time.monotonic()
        owner = await self.owner()
        device = await self.ask()
        # An owner is there whenever someone waits, so hide the players to see the waiting count by itself.
        self.app.gateway.online = lambda: []
        await asyncio.sleep(4)
        self.assertFalse(self.app.stop.is_set())
        device.close()
        owner.close()
        await within(8, "idle shutdown", self.app.stop.wait())


class Invitation(Room):
    async def test_the_roster_carries_the_link_to_send_a_friend(self):
        owner = await self.owner()
        settings = self.app.settings

        async def shown(link_is):
            return (await self.roster(owner, lambda board: link_is(board["link"])))["link"]

        async def world_link():
            return (await self.api("GET", "/v1/world-link"))[1]["link"]

        self.assertEqual(json.loads(wire.Reader(owner.seen[wire.ROSTER]).text())["link"], "")
        settings["public_address"] = "play.example.com:47600"
        self.assertEqual(await shown(bool), await world_link())
        self.assertEqual(await world_link(), "opentown://play.example.com:47600/?tls=off")
        settings["wake"].update(link="https://play.example.com/j/", join_code="ABCD2345WXYZ")
        short = await shown(lambda link: link.startswith("https"))
        self.assertEqual((short, short), ("https://play.example.com/j/ABCD-2345-WXYZ", await world_link()))


class Settings(unittest.TestCase):
    def test_the_waiting_limits_have_defaults_and_bounds(self):
        limits = config.load(environment={})["limits"]
        self.assertEqual((limits["wait_minutes"], limits["wait_beat_seconds"]), (5, 4))
        for bad in ({"wait_minutes": 0}, {"wait_beat_seconds": 0}, {"wait_beat_seconds": 11}):
            settings = config.load(environment={})
            settings["limits"].update(bad)
            with self.assertRaises(config.ConfigError, msg=bad):
                config._check(settings)


# Only the helpers are wanted from the tests this borrows.
for name in [n for n in dir(Playing) if n.startswith("test_")]:
    setattr(Room, name, None)
