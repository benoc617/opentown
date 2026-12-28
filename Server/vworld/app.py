"""Starts everything, and stops it cleanly on SIGTERM."""
import asyncio
import fcntl
import hashlib
import os
import secrets
import signal
import ssl
import subprocess

from . import web
from .admin import Admin
from .gateway import Gateway
from .log import log
from .store import World
from .supervisor import Supervisor


def certificate(folder):
    """The world's own TLS certificate, made once. Devices remember its fingerprint."""
    tls = os.path.join(folder, "tls")
    cert, key = os.path.join(tls, "cert.pem"), os.path.join(tls, "key.pem")
    if not os.path.exists(cert) or not os.path.exists(key):
        os.makedirs(tls, mode=0o700, exist_ok=True)
        subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-days", "3650", "-subj", "/CN=opentown-world",
                        "-keyout", key, "-out", cert], check=True, capture_output=True)
        os.chmod(key, 0o600)
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version = ssl.TLSVersion.TLSv1_2
    context.load_cert_chain(cert, key)
    with open(cert, encoding="ascii") as file:
        return context, hashlib.sha256(ssl.PEM_cert_to_DER_cert(file.read())).hexdigest()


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


class App:
    def __init__(self, settings):
        self.settings = settings
        self.servers = []
        self.fingerprint = ""

    async def start(self):
        settings, folder = self.settings, self.settings["data_dir"]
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
        context = None
        if settings["tls"]:
            context, self.fingerprint = certificate(folder)
        else:
            log("tls_off", "warning", note="Tokens and play travel unencrypted")
        token = admin_token(folder)
        if not token:
            raise SystemExit("The admin token file is missing or empty")
        self.supervisor = Supervisor(settings, self.world)
        # For the CLI, whose shell (`ecs execute-command`, say) may not inherit the server's environment.
        with open(os.path.join(settings["run_dir"], "admin.token"), "w", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
            file.write(token)
        self.gateway = Gateway(settings, self.world, self.supervisor)

        health, admin, listen = settings["health"], settings["admin"], settings["listen"]
        self.health = await web.serve(health["host"], health["port"], self._health)
        self.admin = await web.serve(admin["host"], admin["port"], Admin(self).route, token)
        tls = {"ssl": context, "ssl_handshake_timeout": settings["limits"]["handshake_seconds"]} if context else {}
        self.players = await asyncio.start_server(self.gateway.handle, listen["host"], listen["port"], **tls)
        self.servers = [self.health, self.admin, self.players]
        self.running = asyncio.ensure_future(self.supervisor.run())
        log("listening", world=self.world.data["name"], players=self.port(self.players), health=self.port(self.health),
            admin=self.port(self.admin), fingerprint=self.fingerprint)

    @staticmethod
    def port(server):
        return server.sockets[0].getsockname()[1]

    async def _health(self, method, path, body):
        if path == "/healthz":
            return 200, {"status": "ok"}
        if path == "/readyz":
            ready = self.supervisor.ready() and not self.gateway.closing
            return (200 if ready else 503), {"status": "ready" if ready else "not ready"}
        raise web.NotFound

    async def shutdown(self):
        log("stopping")
        self.gateway.closing = True
        self.players.close()
        await self.gateway.kick_all("The world is shutting down")
        await self.supervisor.stop()
        await asyncio.wait([self.running], timeout=5)
        self.world.save()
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
