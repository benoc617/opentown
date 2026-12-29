"""A running server and a device to knock on it, shared by the tests."""
import asyncio
import contextlib
import copy
import io
import os
import shutil
import socket
import tempfile
import unittest

from vworld import __main__ as cli
from vworld import config, wire
from vworld.app import App
from vworld.probe import connect

# Session.Version in Assets/Game/Net.cs; test_versions holds the two together.
VERSION = 16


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

    async def credential(self):
        reader = await self.read(wire.CREDENTIAL)
        _, _, self.player, self.role, self.token, self.characters = (reader.text() for _ in range(6))
        return self

    def press_interact(self):
        self.writer.write(wire.frame(wire.INPUT, bytes(36) + (1 << 2).to_bytes(2, "little") + bytes(1)))

    def close(self):
        self.writer.close()


class Running(unittest.IsolatedAsyncioTestCase):
    """A whole server over real sockets, with the stand-in as its game."""

    tls = False

    def adjust(self, settings):
        pass

    async def asyncSetUp(self):
        folder = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, folder, True)
        os.environ["STANDIN_SAVE_EVERY"] = "0.2"
        settings = copy.deepcopy(config.DEFAULTS)
        settings.update(data_dir=os.path.join(folder, "data"), run_dir=os.path.join(folder, "run"), tls=self.tls)
        for section in ("listen", "health", "admin", "ui"):
            settings[section].update(host="127.0.0.1", port=0)
        settings["game"].update(port=free_port(), stop_timeout=3)
        settings["limits"].update(drain_seconds=0.4, failures_per_minute=3)
        settings["backup"]["every_hours"] = 0
        self.adjust(settings)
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

    async def knock(self, credential, player="", secret="", save="", version=VERSION, name="Sam"):
        reader, writer, _ = await connect("127.0.0.1", self.app.port(self.app.players), self.app.fingerprint, self.tls)
        device = Device(reader, writer)
        self.devices.append(device)
        writer.write(wire.enter(version, "", credential, player, secret, name, save))
        return device

    async def join(self, name, **more):
        """Invited, connected and playing."""
        device = await self.knock(wire.INVITE, secret=await self.invite(name, **more))
        await device.credential()
        device.home = (await device.read(wire.WELCOME)).byte()
        return device

    async def refusal(self, device):
        return (await device.read(wire.REFUSE)).text()

    async def gone(self, device):
        await until(lambda: device.player not in self.app.gateway.visits)
