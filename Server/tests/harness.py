"""A running server and a device to knock on it, shared by the tests."""
import asyncio
import contextlib
import copy
import io
import os
import shutil
import socket
import sys
import tempfile
import unittest

from vworld import __main__ as cli
from vworld import config, wire
from vworld.app import App
from vworld.probe import connect

from . import DEADLINE

# Session.Version in Assets/Game/Net.cs; test_versions holds the two together.
VERSION = 27


def free_port():
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


async def within(seconds, waiting_for, awaitable):
    """One deadline for a whole wait: the server sends state for ever, so a timeout per message never ends."""
    try:
        return await asyncio.wait_for(awaitable, seconds)
    except asyncio.TimeoutError:
        raise AssertionError(f"no {waiting_for} within {seconds} s") from None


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

    async def read(self, wanted, seconds=15):
        return await within(seconds, f"message {wanted}", self._read(wanted))

    async def _read(self, wanted):
        while True:
            message = await wire.read_frame(self.reader)
            if message is None:
                raise AssertionError(f"closed before message {wanted}")
            kind, body = message
            self.seen.setdefault(kind, body)
            if kind == wire.REFUSE:
                # The server waits a second for a refused device to hang up.
                self.close()
            if kind == wanted:
                return wire.Reader(body)

    async def wait(self):
        """The next Wait: the world's name and what the device is to show."""
        reader = await self.read(wire.WAIT)
        return reader.text(), reader.text()

    async def credential(self):
        reader = await self.read(wire.CREDENTIAL)
        _, _, self.player, self.role, self.token, self.characters = (reader.text() for _ in range(6))
        return self

    def press_interact(self):
        self.writer.write(wire.frame(wire.INPUT, bytes(wire.INPUT_FLOATS * 4) + (1 << 2).to_bytes(2, "little") + bytes(1)))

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
        os.environ["STANDIN_SAVE_EVERY"] = "0.05"
        settings = copy.deepcopy(config.DEFAULTS)
        settings.update(data_dir=os.path.join(folder, "data"), run_dir=os.path.join(folder, "run"), tls=self.tls)
        for section in ("listen", "health", "admin", "ui"):
            settings[section].update(host="127.0.0.1", port=0)
        settings["game"].update(port=free_port(), stop_timeout=3)
        # A leaver's last save must beat the drain: the stand-in saves within 0.05 s, leaving 0.15 s for a busy machine.
        settings["limits"].update(drain_seconds=0.2, failures_per_minute=3)
        settings["backup"]["every_hours"] = 0
        self.adjust(settings)
        self.settings = settings
        with contextlib.redirect_stdout(io.StringIO()):
            self.app = App(settings)
            await self.app.start()
            await self.game_ready()
        self.output = contextlib.redirect_stdout(io.StringIO())
        self.output.__enter__()
        self.devices = []
        asyncio.get_running_loop().call_later(DEADLINE * 0.9, self.say_where)

    async def game_ready(self):
        failed = None

        def ready():
            nonlocal failed
            process = self.app.supervisor.process
            # Another process may take a free port before the game binds it, so the next launch gets another.
            if process and process.returncode is not None and process is not failed:
                failed = process
                self.settings["game"]["port"] = self.app.gateway.game_port = free_port()
            return self.app.supervisor.ready()

        await until(ready)

    def say_where(self):
        """The watchdog's traceback shows only the event loop, not which line of which test is waiting."""
        print(f"\n{self.id()} is still running", file=sys.__stderr__)
        here = os.path.dirname(os.path.abspath(__file__))
        for task in asyncio.all_tasks():
            code = getattr(task.get_coro(), "cr_code", None)
            if code and code.co_filename.startswith(here):
                task.print_stack(file=sys.__stderr__)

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
