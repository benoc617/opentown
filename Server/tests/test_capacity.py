"""Shared invites, and who gets a home when there are not enough to go round."""
import asyncio

from vworld import wire

from .harness import Running


class Capacity(Running):
    def adjust(self, settings):
        settings["limits"].update(idle_seconds=60, joins_per_minute=200, per_address=16)

    async def playing(self, device):
        await device.credential()
        device.home = (await device.read(wire.WELCOME)).byte()
        return device

    def names(self):
        return sorted(m["name"] for m in self.app.world.members.values())

    async def test_a_shared_invite_admits_several_at_once_and_no_more_than_its_uses(self):
        code, _ = self.app.world.invite(uses=3)
        devices = [await self.knock(wire.INVITE, secret=code) for _ in range(3)]
        for device in devices:
            await self.playing(device)
        self.assertEqual((self.names(), self.app.world.data["invites"], dict(self.app.gateway.spending)),
                         (["Sam", "Sam 2", "Sam 3"], {}, {}))
        self.assertEqual(len(self.app.gateway.visits), 3)

        # Two arriving together for one use: only one is let through to spend it.
        single = await self.invite("Ada")
        both = [await self.knock(wire.INVITE, secret=single) for _ in range(2)]
        kinds = sorted([(await asyncio.wait_for(wire.read_frame(d.reader), 10))[0] for d in both])
        self.assertEqual(kinds, [wire.REFUSE, wire.CREDENTIAL])

    async def test_an_owner_always_gets_in(self):
        await self.api("POST", "/v1/settings", {"access": "open"})
        _, number = self.app.world.invite(name="Olu", role="owner")
        token = self.app.world.redeem(number, self.app.world.invitee(number, "Olu"))
        olu = self.app.world.member("Olu")["id"]
        ada = await self.join("Ada")
        guest = await self.playing(await self.knock(wire.NO_CREDENTIAL))
        ben = await self.join("Ben")
        cy = await self.join("Cy")
        # Every home is in use or kept for someone else.
        for name, device in (("Ada", ada), ("Ben", ben), ("Cy", cy)):
            self.app.world.set_home(name, device.home)
        first = await self.playing(await self.knock(wire.TOKEN, olu, token))
        self.assertEqual((await self.refusal(guest), first.home), ("A member needed your place", guest.home))
        first.close()
        await self.gone(first)
        dee = await self.join("Dee")
        again = await self.playing(await self.knock(wire.TOKEN, olu, token))
        self.assertEqual((await self.refusal(dee), again.home), ("The owner needed your place", dee.home))
        self.assertEqual(set(self.app.gateway.visits), {olu, ada.player, ben.player, cy.player})


        # Nor do a home of the owner's own and a limit of one player keep them out.
        for device in (again, ada, ben, cy):
            device.close()
            await self.gone(device)
        for name in ("Ada", "Ben", "Cy"):
            self.app.world.set_home(name, None)
        self.app.world.set_home("Olu", 0)
        await self.api("POST", "/v1/settings", {"max_players": 1})
        eve = await self.join("Eve")
        owner = await self.playing(await self.knock(wire.TOKEN, olu, token))
        self.assertEqual((await self.refusal(eve), owner.home), ("The owner needed your place", 0))

    async def test_joining_while_another_player_is_leaving_waits_for_their_home(self):
        # Long enough that the others can all join while Ada is still leaving.
        self.app.settings["limits"]["drain_seconds"] = 1.5
        ada = await self.join("Ada", home=1)
        await self.api("POST", "/v1/members/Ada/home", {"home": "none"})
        ada.close()
        for name in ("Ben", "Cy", "Di"):
            await self.join(name)
        leaving = self.app.gateway.visits[ada.player]
        self.assertTrue(leaving.leaving)
        eve = await self.join("Eve")
        self.assertEqual((eve.home, leaving.done.is_set()), (ada.home, True))
