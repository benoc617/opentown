"""The management pages: sign-in, CSRF, headers, and turning forms into the admin API's calls."""
import asyncio
import hmac
import ipaddress
import os
import secrets
import time
from urllib.parse import parse_qs, quote, urlsplit

from .. import web
from ..limits import Window, source
from ..log import log
from ..store import Refused
from . import pages
from .auth import LoadBalancerIdentity, Sessions

HERE = os.path.dirname(os.path.abspath(__file__))
STATIC = {"/ui.css": "text/css; charset=utf-8", "/ui.js": "text/javascript; charset=utf-8"}
LOCAL_NAMES = ("localhost", "127.0.0.1", "::1")
SIGNIN_TRIES, LOCKED_SECONDS = 5, 900
HEADERS = [
    ("Content-Security-Policy", "default-src 'none'; style-src 'self'; script-src 'self'; img-src 'self'; "
                                "form-action 'self'; base-uri 'none'; frame-ancestors 'none'"),
    ("Cache-Control", "no-store"),
    # Not no-referrer: that makes browsers send `Origin: null` with forms, and the origin is checked.
    ("Referrer-Policy", "same-origin"),
    ("X-Frame-Options", "DENY"),
    ("Cross-Origin-Opener-Policy", "same-origin"),
    ("Cross-Origin-Resource-Policy", "same-origin"),
]


def q(value):
    return quote(value, safe="")


def member(action, *fields):
    return lambda form: ("POST", f"/v1/members/{q(form['id'])}/{action}", {name: form[name] for name in fields})


def plain(method, path, *fields):
    return lambda form: (method, path, {name: form[name] for name in fields if name in form})


# Form name -> (page to return to, what to type or tick to confirm, the API call, what to say afterwards).
ACTIONS = {
    "kick": ("players", None, member("kick"), "Kicked"),
    "ban": ("players", None, member("ban"), "Banned"),
    "unban": ("players", None, member("unban"), "Unbanned"),
    "unlink": ("players", None, member("unlink"), "Game Center sign-in forgotten"),
    "signout": ("players", None, member("signout"), "Signed out everywhere"),
    "role": ("players", None, member("role", "role"), "Role changed"),
    "home": ("players", None, member("home", "home"), "Home changed"),
    "remove": ("players", "yes", lambda f: ("DELETE", f"/v1/members/{q(f['id'])}", {}), "Removed"),
    "ban-address": ("players", None, plain("POST", "/v1/bans", "address"), "Address banned"),
    "unban-address": ("players", None, plain("DELETE", "/v1/bans", "address"), "Address unbanned"),
    "approve": ("players", None, lambda f: ("POST", f"/v1/requests/{q(f['id'])}/approve",
                                             {"role": f["role"], "home": f["home"]}), "Approved"),
    "decline": ("players", None, lambda f: ("POST", f"/v1/requests/{q(f['id'])}/decline", {}), "Declined"),
    "block": ("players", None, lambda f: ("POST", f"/v1/requests/{q(f['id'])}/decline", {"block": True}), "Declined and blocked"),
    "link": ("players", None, lambda f: ("POST", f"/v1/members/{q(f['member'])}/link", {"request": f["id"]}), "Linked"),
    "unblock": ("players", None, plain("DELETE", "/v1/blocks", "game_center"), "Unblocked"),
    "invite": ("invites", None, plain("POST", "/v1/invites", "name", "role", "home", "uses", "hours", "member"), "Invite made"),
    "revoke": ("invites", None, lambda f: ("DELETE", f"/v1/invites/{q(f['id'])}", {}), "Invite revoked"),
    "settings": ("settings", None, plain("POST", "/v1/settings", "name", "access", "characters", "max_players", "walkers", "drivers", "map"),
                 "Settings saved"),
    "save": ("operations", None, plain("POST", "/v1/save"), "Saved"),
    "backup": ("operations", None, plain("POST", "/v1/backups"), "Backed up"),
    "restart-game": ("operations", "yes", plain("POST", "/v1/restart-game"), "Game restarted"),
    "restore": ("operations", "RESTORE", plain("POST", "/v1/restore", "backup"), "Restored"),
    "rotate-certificate": ("operations", "ROTATE", plain("POST", "/v1/rotate-certificate"), "Certificate replaced"),
}


class Pages:
    def __init__(self, app, token, fetch_key=None):
        self.app, self.token, self.settings = app, token, app.settings["ui"]
        self.sessions = Sessions(self.settings["idle_minutes"] * 60, self.settings["session_hours"] * 3600)
        self.failures = Window(SIGNIN_TRIES, LOCKED_SECONDS)
        self.proxies = [ipaddress.ip_network(network) for network in self.settings["trusted_proxies"]]
        self.balancer = None
        if self.settings["alb_mode"] != "off":
            self.balancer = LoadBalancerIdentity(self.settings["alb_arn"], self.settings["alb_users"], app.settings["run_dir"], fetch_key)
        self.static = {}
        for path in STATIC:
            with open(os.path.join(HERE, path[1:]), "rb") as file:
                self.static[path] = file.read()

    # ---- What a request is ----

    def _trusted(self, address):
        try:
            ip = ipaddress.ip_address(address)
        except ValueError:
            return False
        ip = getattr(ip, "ipv4_mapped", None) or ip
        return any(ip in network for network in self.proxies)

    @staticmethod
    def _inside(address):
        try:
            return ipaddress.ip_address(address).is_loopback
        except ValueError:
            return False

    def _client(self, request):
        """The address to count against, and whether the browser reached us over TLS. Only a proxy we trust can say."""
        if not self._trusted(request.address):
            return request.address, False
        forwarded = request.headers.get("x-forwarded-for", "").rsplit(",", 1)[-1].strip()
        return forwarded or request.address, request.headers.get("x-forwarded-proto") == "https"

    def _known_host(self, host):
        """Refuses names we weren't expecting, which is how a hostile page reaches a local server (DNS rebinding)."""
        try:
            name = urlsplit(f"//{host}").hostname or ""
        except ValueError:
            return False
        if self.settings["hosts"]:
            # Load balancer names come in mixed case; `name` is already lower.
            return name in (host.lower() for host in self.settings["hosts"]) or name in LOCAL_NAMES
        return self.settings["allow_remote"] or name in LOCAL_NAMES

    @staticmethod
    def _cookies(request):
        pairs = (piece.strip().partition("=") for piece in request.headers.get("cookie", "").split(";"))
        return {name: value for name, _, value in pairs}

    @staticmethod
    def _cookie(name, value, secure, age=None):
        rest = "" if age is None else f"; Max-Age={age}"
        return ("Set-Cookie", f"{name}={value}; Path=/; HttpOnly; SameSite=Strict{'; Secure' if secure else ''}{rest}")

    @staticmethod
    def _form(request):
        if not request.headers.get("content-type", "").startswith("application/x-www-form-urlencoded"):
            raise web.BadRequest(400, "not a form")
        try:
            fields = parse_qs(request.body.decode("utf-8"), keep_blank_values=True, max_num_fields=40)
        except ValueError:
            raise web.BadRequest(400, "unreadable form") from None
        return {name: values[0] for name, values in fields.items()}

    @staticmethod
    def _same(given, expected):
        return bool(expected) and hmac.compare_digest(given.encode("utf-8"), expected.encode("utf-8"))

    # ---- Answering ----

    async def handle(self, request):
        address, secure = self._client(request)
        reply = await self._answer(request, address, secure)
        reply.headers += HEADERS
        if secure:
            reply.headers.append(("Strict-Transport-Security", "max-age=31536000"))
        return reply

    @staticmethod
    def _redirect(to, *headers):
        return web.Response(303, headers=[("Location", to), *headers])

    @staticmethod
    def _page(code, body, headers=()):
        return web.Response(code, body.encode("utf-8"), "text/html; charset=utf-8", headers)

    async def _answer(self, request, address, secure):
        if not self._known_host(request.headers.get("host", "")):
            return self._page(421, pages.message("Unknown host name", "Add it to ui.hosts to use it."))
        if request.method not in ("GET", "POST"):
            return web.Response(405, headers=[("Allow", "GET, POST")])
        if request.method == "GET" and request.path in STATIC:
            return web.Response(200, self.static[request.path], STATIC[request.path])

        identity = None
        # A loopback connection came by port forwarding or a shell in the container, not through the load balancer.
        if self.balancer and not self._inside(request.address):
            token = request.headers.get("x-amzn-oidc-data", "")
            if token:
                identity = await asyncio.get_running_loop().run_in_executor(None, self.balancer.verify, token)
            if identity is None:
                log("ui_identity_refused", "warning", address=address)
                return self._page(403, pages.message("Not allowed", "Come in through the load balancer, signed in as an admin."))

        cookies = self._cookies(request)
        sid = cookies.get("vworld_session", "")
        session = self.sessions.get(sid)
        if session and session["identity"] != identity:
            self.sessions.end(sid)
            session = None
        if request.method == "POST":
            form = self._form(request)
            origin = request.headers.get("origin")
            if origin is not None and urlsplit(origin).netloc != request.headers.get("host", ""):
                return self._page(403, pages.message("Refused", "That form came from somewhere else."))
            if request.path == "/signin":
                return self._sign_in(form, cookies, address, secure, identity)
            if session is None or not self._same(form.get("csrf", ""), session["csrf"]):
                return self._page(403, pages.message("Refused", "Your session has ended or the form is stale. Reload and sign in."))
            return await self._act(request.path, form, sid, session, address, secure)

        cookie = []
        if session is None and identity and self.settings["alb_mode"] == "accept":
            sid, session = self.sessions.start(f"{identity} {address}", identity)
            self.app.audit.record(session["who"], "signed in by load balancer")
            cookie = [self._cookie("vworld_session", sid, secure)]
        if request.path == "/signin":
            if session:
                return self._redirect("/", *cookie)
            return self._signin_page(secure)
        if session is None:
            return self._redirect("/signin")
        body = pages.render(request.path, request.query, self.app, session)
        if body is None:
            return self._page(404, pages.message("Not found", "No such page."), cookie)
        return self._page(200, body, cookie)

    def _signin_page(self, secure, error="", code=200):
        # There is no session to hold a CSRF token yet, so the form and a cookie must agree instead.
        pre = secrets.token_urlsafe(32)
        return self._page(code, pages.signin(pre, error), [self._cookie("vworld_pre", pre, secure, 600)])

    def _sign_in(self, form, cookies, address, secure, identity):
        if not self._same(form.get("csrf", ""), cookies.get("vworld_pre", "")):
            return self._signin_page(secure, "The form was stale; try again.", 403)
        key = source(address)
        if self.failures.over(key):
            return self._signin_page(secure, "Too many failed attempts; wait 15 minutes.", 429)
        if not self._same(form.get("token", "").strip(), self.token):
            self.failures.add(key)
            self.app.audit.record(address, "sign-in failed")
            if self.failures.over(key):
                log("ui_locked", "warning", address=address, seconds=LOCKED_SECONDS)
            return self._signin_page(secure, "That is not the admin token.", 401)
        self.failures.forget(key)
        sid, session = self.sessions.start(f"{identity or 'admin'} {address}", identity)
        self.app.audit.record(session["who"], "signed in")
        return self._redirect("/", self._cookie("vworld_session", sid, secure), self._cookie("vworld_pre", "", secure, 0))

    async def _act(self, path, form, sid, session, address, secure):
        if path == "/signout":
            self.sessions.end(sid)
            self.app.audit.record(session["who"], "signed out")
            return self._redirect("/signin", self._cookie("vworld_session", "", secure, 0))
        if path == "/download":
            return self._download(form, session)
        action = ACTIONS.get(path[len("/do/"):]) if path.startswith("/do/") else None
        if action is None:
            return self._page(404, pages.message("Not found", "No such action."))
        back, confirm, call, done = action
        if path == "/do/link" and form.get("confirm") != "yes":
            return self._confirm_link(form, session)
        if confirm and form.get("confirm", "").strip() != confirm:
            session["flash"] = (False, "Not done: " + ("tick the box" if confirm == "yes" else f"type {confirm}") + " to confirm.", "")
            return self._redirect(f"/{back}")
        try:
            method, target, body = call(form)
            code, reply = await self.app.operations.route(method, target, body, session["who"])
            if code == 200:
                note = reply.get("note", "")
                session["flash"] = (True, f"{done}. {note}" if note else f"{done}.", reply.get("link", ""),
                                    reply.get("long_link", ""))
            else:
                session["flash"] = (False, reply.get("error", "Not done."), "")
        except web.NotFound:
            session["flash"] = (False, "No such thing.", "")
        except (Refused, ValueError, TypeError, KeyError) as problem:
            session["flash"] = (False, str(problem), "")
        return self._redirect(f"/{back}")

    def _confirm_link(self, form, session):
        """Linking hands a member to whoever asked, so both are named before it is done."""
        try:
            member = self.app.world.member(form.get("member", ""))
            asked = self.app.world.request(form.get("id", ""))
        except Refused as problem:
            session["flash"] = (False, str(problem) if form.get("member") else "Choose a member to link.", "")
            return self._redirect("/players")
        return self._page(200, pages.confirm_link(session, member, asked))

    def _download(self, form, session):
        name = form.get("backup", "")
        try:
            with open(self.app.world.backup_path(name), "rb") as file:
                data = file.read()
        except (Refused, OSError):
            return self._page(404, pages.message("Not found", "No such backup."))
        self.app.audit.record(session["who"], "downloaded backup", file=name)
        return web.Response(200, data, "application/gzip", [("Content-Disposition", f'attachment; filename="{name}"')])
