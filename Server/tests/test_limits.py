import asyncio
import struct

from vworld import wire

from .harness import VERSION, Running, within


class Limits(Running):
    def adjust(self, settings):
        settings["limits"].update(pending_per_address=2, per_address=3, connects_per_minute=12, joins_per_minute=2, handshake_seconds=1)

    async def dial(self):
        reader, writer = await asyncio.open_connection("127.0.0.1", self.app.port(self.app.players))
        self.addCleanup(writer.close)
        return reader, writer

    async def closed(self, reader, seconds=5):
        """Whether the server has hung up, whatever it said first."""
        async def drain():
            while await reader.read(4096):
                pass

        try:
            await within(seconds, "hang-up", drain())
        except ConnectionError:
            pass
        return True

    async def test_idle_crowding_and_malformed_connections_are_cut_off(self):
        waiting = [await self.dial() for _ in range(2)]
        third = await self.dial()
        self.assertTrue(await self.closed(third[0], 0.5), "a third waiting connection from one address")
        for reader, _ in waiting:
            self.assertTrue(await self.closed(reader), "one that says nothing is dropped")
        self.assertEqual((self.app.gateway.pending, self.app.gateway.open), ({}, {}))

        long_secret = wire.enter(VERSION, "", wire.INVITE, "", "x" * 129, "n", "")
        unknown_credential = wire.enter(VERSION, "", 7, "", "", "n", "")
        for bad in (struct.pack("<i", -1), struct.pack("<i", 1 << 20), long_secret, unknown_credential,
                    wire.frame(wire.ENTER, b"\1"), wire.frame(wire.ENTER, struct.pack("<i", VERSION) + b"\xff" * 6)):
            reader, writer = await self.dial()
            writer.write(bad)
            self.assertTrue(await self.closed(reader, 0.9), bad[:12])
        # Nine so far; past twelve in a minute the address is dropped on arrival.
        for _ in range(3):
            (await self.dial())[1].close()
        reader, _ = await self.dial()
        self.assertTrue(await self.closed(reader, 0.5))
        self.assertEqual(self.app.supervisor.ready(), True)

    async def test_one_member_cannot_join_over_and_over(self):
        ada = await self.join("Ada")
        ada.close()
        await self.gone(ada)
        again = await self.knock(wire.TOKEN, ada.player, ada.token)
        await again.read(wire.WELCOME)
        again.close()
        await self.gone(ada)
        self.assertIn("too often", await self.refusal(await self.knock(wire.TOKEN, ada.player, ada.token)))
