"""Starts everything, and stops it cleanly on SIGTERM."""
import asyncio
import fcntl
import os
import secrets
import signal
import socket
import time

from . import tls, web
from .admin import Admin
from .audit import Audit
from .gateway import Gateway
from .log import log
from .store import ALPHABET, Refused, World
from .supervisor import Supervisor
from .ui import Pages

# The longest a join on its way in can put off an idle shutdown.
JOIN_GRACE = 30
# The exit status of a world that can't work; the wake function reads it (deploy/ecs/wake.py).
UNUSABLE = 3
# Tasks without which the world is no use running.
CRITICAL = ("supervisor", "accept", "idle")
TOO_LONG = "This world has been up too long and is restarting"


def admin_token(folder, environment=None, create=True):
    """From VWORLD_ADMIN_TOKEN or a file named by VWORLD_ADMIN_TOKEN_FILE, else one kept in the data folder."""
    environment = os.environ if environment is None else environment
    token = environment.get("VWORLD_ADMIN_TOKEN", "").strip()
    path = environment.get("VWORLD_ADMIN_TOKEN_FILE") or os.path.join(folder, "admin.token")
    if not token and os.path.exists(path):
        with open(path, encoding="utf-8") as file:
            token = file.read().strip()
    if not token and create and not environment.get("VWORLD_ADMIN_TOKEN_FILE"):
        token = secrets.token_urlsafe(32)
        with open(path, "w", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
            file.write(token)
    return token


def wake_secret(settings, name, variable, environment=None):
    """From the settings or their environment variable, else a file named by `variable`."""
    environment = os.environ if environment is None else environment
    secret = settings["wake"][name].strip()
    path = environment.get(variable)
    if not secret and path:
        with open(path, encoding="utf-8") as file:
            secret = file.read().strip()
    return secret


def wake_key(settings, environment=None):
    return wake_secret(settings, "key", "VWORLD_WAKE_KEY_FILE", environment)


def join_code(settings, environment=None):
    """The join code as it is compared, empty if none is set; refuses one the wake endpoint would not take."""
    given = wake_secret(settings, "join_code", "VWORLD_JOIN_CODE_FILE", environment)
    code = given.replace("-", "").replace(" ", "").upper()
    if given and (len(code) != 12 or set(code) - set(ALPHABET)):
        raise SystemExit(f"The join code must be 12 characters of {ALPHABET}")
    return code


def private_folder(path):
    """Makes a folder only this user can open; one another user made first can't be trusted."""
    os.makedirs(path, mode=0o700, exist_ok=True)
    try:
        os.chmod(path, 0o700)
    except PermissionError:
        raise SystemExit(f"{path} belongs to another user") from None


class App:
    def __init__(self, settings):
        self.settings = settings
        self.servers = []
        self.context, self.fingerprint = None, ""
        self.visitors, self.tasks = set(), []
        # Long-lived tasks that have died, and whether we are stopping them on purpose.
        self.dead, self.stopping = [], False
        # The exit status, and what players are told as we stop.
        self.status, self.farewell = 0, "The world is shutting down"

    async def start(self):
        settings, folder = self.settings, self.settings["data_dir"]
        os.umask(0o077)
        os.makedirs(folder, exist_ok=True)
        # Two servers writing one world would undo each other, as when a rolling update overlaps.
        self.lock = open(os.path.join(folder, "lock"), "w")
        try:
            fcntl.flock(self.lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            self.lock.close()
            raise SystemExit(f"Another server is already using {folder}")
        self.stop = asyncio.Event()
        self.world = World.open(folder, settings["world_name"])
        self.audit = Audit(folder)
        if settings["tls"]:
            self.load_certificate()
        else:
            log("tls_off", "warning", note="Tokens and play travel unencrypted")
        token = admin_token(folder)
        if len(token) < 16:
            raise SystemExit("The admin token is missing or shorter than 16 characters")
        if settings["wake"]["url"]:
            settings["wake"]["key"] = wake_key(settings)
            if len(settings["wake"]["key"]) < 16:
                raise SystemExit("wake.url is set but the wake key is missing or shorter than 16 characters")
        settings["wake"]["join_code"] = join_code(settings)
        if bool(settings["wake"]["link"]) != bool(settings["wake"]["join_code"]):
            log("short_links_off", "warning", note="Short links need both wake.link and the join code")
        private_folder(settings["run_dir"])
        self.supervisor = Supervisor(settings, self.world)
        self.supervisor.on_fatal = self._fail
        # When the server started, and what the wait for a first player is counted from.
        self.began = self.idle_from = time.monotonic()
        # For the CLI, whose shell (`ecs execute-command`, say) may not inherit the server's environment.
        with open(os.path.join(settings["run_dir"], "admin.token"), "w", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
            file.write(token)
        self.gateway = Gateway(settings, self.world, self.supervisor)
        self.operations = Admin(self)
        self.gateway.operations = self.operations

        health, admin, ui, listen = settings["health"], settings["admin"], settings["ui"], settings["listen"]
        self.health = await web.serve(health["host"], health["port"], self._health, largest=0)
        self.admin = await web.serve(admin["host"], admin["port"], web.api(self.operations.route, token))
        self.servers = [self.health, self.admin]
        self.pages = None
        if ui["enabled"]:
            self.pages = Pages(self, token)
            self.ui = await web.serve(ui["host"], ui["port"], self.pages.handle, largest=16384)
            self.servers.append(self.ui)
        family = socket.AF_INET6 if ":" in listen["host"] else socket.AF_INET
        self.players = socket.create_server((listen["host"], listen["port"]), family=family)
        self.players.setblocking(False)
        self.running = asyncio.ensure_future(self.supervisor.run())
        self.tasks = [asyncio.ensure_future(task())
                      for task in (self._accept, self._back_up, self._lapse, self._report, self._sleep_when_empty)]
        for task, name in zip([self.running, *self.tasks], ("supervisor", "accept", "backups", "lapse", "report", "idle")):
            task.add_done_callback(lambda task, name=name: self._ended(task, name))
        self.operations.claim(announce=True)
        log("listening", world=self.world.data["name"], players=self.port(self.players), health=self.port(self.health),
            admin=self.port(self.admin), ui=self.port(self.ui) if self.pages else None, fingerprint=self.fingerprint)

    def _ended(self, task, name):
        if task.cancelled() or self.stopping:
            return
        # Backups and the idle watch return at once when they are turned off; the others never should.
        if name in ("backups", "idle") and task.exception() is None:
            return
        # A supervisor that gave up has said why already.
        if name == "supervisor" and self.supervisor.unusable:
            return
        self.dead.append(name)
        log("task_died", "error", task=name, error=repr(task.exception())[:200])
        if name in CRITICAL:
            self._fail()

    def _fail(self):
        """Stops with a failing status, so that whatever runs us knows."""
        self.status, self.gateway.closing = UNUSABLE, True
        self.stop.set()

    def load_certificate(self):
        """Read again after a rotation or restore; new connections use it."""
        self.context, self.fingerprint = tls.load(self.world.folder)

    @staticmethod
    def port(server):
        """The port a server, or the players' bare listening socket, is on."""
        return getattr(server, "sockets", [server])[0].getsockname()[1]

    async def _accept(self):
        """Accepts by hand, so the limits apply before a connection costs a TLS handshake."""
        loop = asyncio.get_running_loop()
        while True:
            try:
                connection, peer = await loop.sock_accept(self.players)
            except OSError as problem:
                log("accept_failed", "error", error=str(problem))
                await asyncio.sleep(0.5)
                continue
            slot = self.gateway.reserve(peer[0])
            if slot is None:
                connection.close()
                continue
            visitor = asyncio.ensure_future(self._visitor(connection, slot))
            self.visitors.add(visitor)
            visitor.add_done_callback(self.visitors.discard)

    async def _visitor(self, connection, slot):
        loop = asyncio.get_running_loop()
        reader = asyncio.StreamReader()
        protocol = asyncio.StreamReaderProtocol(reader)
        secured = {}
        if self.context:
            secured = {"ssl": self.context, "ssl_handshake_timeout": self.settings["limits"]["handshake_seconds"]}
        try:
            try:
                transport, _ = await loop.connect_accepted_socket(lambda: protocol, connection, **secured)
            except (OSError, asyncio.TimeoutError) as problem:
                connection.close()
                log("bad_client", "warning", address=slot.address, error=f"handshake: {problem}"[:200])
                return
            await self.gateway.handle(reader, asyncio.StreamWriter(transport, protocol, reader, loop), slot)
        finally:
            slot.release()

    async def _back_up(self):
        """Makes a backup when the newest is older than the interval, so restarts don't multiply them."""
        every = self.settings["backup"]["every_hours"] * 3600
        while every:
            self._back_up_if_due()
            await asyncio.sleep(min(every, 600))

    def _back_up_if_due(self):
        every, keep = self.settings["backup"]["every_hours"] * 3600, self.settings["backup"]["keep"]
        if not every:
            return
        try:
            times = [os.path.getmtime(self.world.backup_path(name)) for name in self.world.backups()]
            if time.time() - max(times, default=0) >= every:
                log("scheduled_backup", file=self.world.backup(automatic=True))
                self.world.prune_backups(keep)
        except (OSError, Refused) as problem:
            log("backup_failed", "error", error=str(problem))

    def _back_up_if_changed(self):
        if not self.settings["backup"]["every_hours"]:
            return
        try:
            if self.world.changed_since_backup():
                log("shutdown_backup", file=self.world.backup(automatic=True))
                self.world.prune_backups(self.settings["backup"]["keep"])
        except (OSError, Refused) as problem:
            log("backup_failed", "error", error=str(problem))

    async def _sleep_when_empty(self):
        """Stops the server once nobody has played for a while, so a host billed by the second can stop too;
        and at the ceiling, if there is one, whoever seems to be playing."""
        idle = self.settings["idle"]
        if not (idle["minutes"] or idle["max_hours"]):
            return
        while True:
            await asyncio.sleep(0.2)
            if idle["max_hours"] and time.monotonic() - self.began >= idle["max_hours"] * 3600:
                log("max_awake_shutdown", "warning", hours=idle["max_hours"], online=len(self.gateway.online()))
                self.farewell, self.gateway.closing = TOO_LONG, True
                self.stop.set()
                return
            if not idle["minutes"]:
                continue
            if self.gateway.online() or self.gateway.held or self.operations.busy.locked():
                continue
            left = self.gateway.emptied
            since, minutes = (left, idle["minutes"]) if left else (self.idle_from, idle["wake_minutes"])
            overdue = time.monotonic() - since - minutes * 60
            # Only so long for a join on its way in: anyone can knock.
            if overdue < 0 or (self.gateway.joining() and overdue < JOIN_GRACE):
                continue
            log("idle_shutdown", minutes=minutes, reason="the last player left" if left else "nobody joined")
            # At once, so /readyz stops promising a join.
            self.gateway.closing = True
            self.stop.set()
            return

    async def _lapse(self):
        """Tells owners when a request to join has run out."""
        while True:
            await asyncio.sleep(60)
            self.gateway.notify()

    async def _report(self):
        """Keeps the owners and admins who are playing up to date. Looked at often, sent only on a change."""
        while True:
            await asyncio.sleep(0.2)
            try:
                self.gateway.report()
            except Exception as problem:  # one bad record must not stop all later reports
                log("report_failed", "error", error=repr(problem)[:200])

    async def _health(self, request):
        if request.method == "GET" and request.path == "/healthz":
            if self.dead or self.supervisor.broken:
                return web.as_json(503, {"status": "broken"})
            return web.as_json(200, {"status": "ok"})
        if request.method == "GET" and request.path == "/readyz":
            ready = self.supervisor.ready() and not (self.gateway.closing or self.dead or self.supervisor.broken)
            return web.as_json(200 if ready else 503, {"status": "ready" if ready else "not ready"})
        return web.as_json(404, {"error": "no such thing"})

    async def shutdown(self):
        log("stopping")
        self.stopping = True
        # Before closing the doors: an unfinished restart would open them again as it is cancelled.
        await self.gateway.stop_managing()
        self.gateway.closing = True
        for task in self.tasks:
            task.cancel()
        await asyncio.gather(*self.tasks, return_exceptions=True)
        self.players.close()
        await self.gateway.kick_all(self.farewell)
        for visitor in list(self.visitors):
            visitor.cancel()
        await asyncio.gather(*self.visitors, return_exceptions=True)
        self.gateway.game_center.close()
        await self.supervisor.stop()
        await asyncio.wait([self.running], timeout=5)
        self.world.save()
        # The next scheduled look may be days away, or never come.
        self._back_up_if_changed()
        for server in self.servers:
            server.close()
        self.lock.close()
        log("stopped")


async def serve(settings):
    app = App(settings)
    await app.start()
    loop = asyncio.get_running_loop()
    for number in (signal.SIGTERM, signal.SIGINT):
        loop.add_signal_handler(number, app.stop.set)
    await app.stop.wait()
    await app.shutdown()
    return app.status
