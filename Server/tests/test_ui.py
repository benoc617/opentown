import asyncio
import base64
import http.client
import json
import os
import re
import shutil
import subprocess
import tempfile
import time
import unittest
from urllib.parse import urlencode

from vworld import wire
from vworld.ui.auth import LoadBalancerIdentity, Sessions

from .harness import Running, until

ARN = "arn:aws:elasticloadbalancing:us-east-1:000000000000:loadbalancer/app/admin/0123456789abcdef"
KEY_ID = "0f8fad5b-d9cb-469f-a165-70867728950e"


class Browser:
    """Cookies, forms and no following of redirects."""

    def __init__(self, port, headers=()):
        self.port, self.cookies, self.headers = port, {}, dict(headers)
        self.csrf = ""

    def request(self, method, path, form=None, headers=()):
        connection = http.client.HTTPConnection("127.0.0.1", self.port, timeout=30)
        sent = {**self.headers, **dict(headers)}
        if self.cookies:
            sent["Cookie"] = "; ".join(f"{k}={v}" for k, v in self.cookies.items())
        body = None
        if form is not None:
            body, sent["Content-Type"] = urlencode(form), "application/x-www-form-urlencoded"
        try:
            connection.request(method, path, body, sent)
            reply = connection.getresponse()
            text = reply.read().decode("utf-8", "replace")
        finally:
            connection.close()
        self.set_cookies = reply.msg.get_all("Set-Cookie") or []
        for cookie in self.set_cookies:
            name, _, value = cookie.split(";")[0].partition("=")
            if value:
                self.cookies[name] = value
            else:
                self.cookies.pop(name, None)
        found = re.search(r'name="csrf" value="([^"]+)"', text)
        if found:
            self.csrf = found.group(1)
        return reply.status, dict(reply.getheaders()), text


class Pages(Running):
    async def web(self, browser, method, path, form=None, headers=()):
        return await asyncio.get_running_loop().run_in_executor(None, browser.request, method, path, form, headers)

    def browser(self, headers=()):
        return Browser(self.app.port(self.app.ui), headers)

    def token(self):
        with open(os.path.join(self.settings["data_dir"], "admin.token")) as file:
            return file.read()

    async def signed_in(self):
        browser = self.browser()
        await self.web(browser, "GET", "/signin")
        status, _, _ = await self.web(browser, "POST", "/signin", {"csrf": browser.csrf, "token": self.token()})
        self.assertEqual(status, 303)
        await self.web(browser, "GET", "/")
        return browser

    async def do(self, browser, action, **fields):
        """Submits a form and returns the page it lands on."""
        status, headers, _ = await self.web(browser, "POST", f"/do/{action}", {"csrf": browser.csrf, **fields})
        self.assertEqual(status, 303, action)
        return (await self.web(browser, "GET", headers["Location"]))[2]

    async def test_signing_in_gives_a_guarded_session_and_signing_out_ends_it(self):
        browser = self.browser()
        status, headers, _ = await self.web(browser, "GET", "/")
        self.assertEqual((status, headers["Location"]), (303, "/signin"))
        await self.web(browser, "GET", "/signin")
        self.assertEqual((await self.web(browser, "POST", "/signin", {"csrf": browser.csrf, "token": "wrong"}))[0], 401)
        self.assertEqual((await self.web(self.browser(), "POST", "/signin", {"csrf": "x", "token": self.token()}))[0], 403)
        await self.web(browser, "POST", "/signin", {"csrf": browser.csrf, "token": self.token()})
        session = next(c for c in browser.set_cookies if c.startswith("vworld_session="))
        self.assertEqual(session.split("; ")[1:], ["Path=/", "HttpOnly", "SameSite=Strict"])

        for page in ("/", "/players", "/invites", "/settings", "/operations", "/logs", "/audit", "/logs?level=error"):
            status, headers, text = await self.web(browser, "GET", page)
            self.assertEqual(status, 200, page)
            self.assertNotIn(self.token(), text)
            self.assertEqual((headers["Cache-Control"], headers["X-Content-Type-Options"], headers["Referrer-Policy"]),
                             ("no-store", "nosniff", "same-origin"))
            policy = headers["Content-Security-Policy"]
            self.assertIn("default-src 'none'", policy)
            self.assertIn("frame-ancestors 'none'", policy)
            self.assertNotIn("unsafe", policy)
        self.assertEqual((await self.web(browser, "GET", "/ui.js"))[0], 200)

        kept = dict(browser.cookies)
        await self.web(browser, "POST", "/signout", {"csrf": browser.csrf})
        browser.cookies = kept
        self.assertEqual((await self.web(browser, "GET", "/"))[0], 303)

    async def test_forms_from_elsewhere_and_odd_requests_change_nothing(self):
        browser = await self.signed_in()
        good = {"csrf": browser.csrf, "name": "Taken over"}
        origin = f"http://127.0.0.1:{self.app.port(self.app.ui)}"
        for status, method, path, form, headers in (
                (403, "POST", "/do/settings", {"name": "Taken over"}, {}),
                (403, "POST", "/do/settings", {**good, "csrf": "guess"}, {}),
                (403, "POST", "/do/settings", good, {"Origin": "https://evil.example"}),
                (403, "POST", "/do/settings", good, {"Origin": "null"}),
                (421, "GET", "/", None, {"Host": "rebound.example"}),
                (405, "PUT", "/do/settings", good, {}),
                (413, "POST", "/do/settings", {**good, "name": "x" * 20000}, {}),
                (404, "GET", "/do/settings", None, {})):
            self.assertEqual((await self.web(browser, method, path, form, headers))[0], status, (method, path, headers))
        self.assertEqual(self.app.world.data["name"], "OpenTown world")
        self.assertEqual((await self.web(browser, "POST", "/do/settings", good, {"Origin": origin}))[0], 303)
        self.assertEqual(self.app.world.data["name"], "Taken over")

    async def test_sessions_time_out_and_guessing_locks_the_address_out(self):
        browser = await self.signed_in()
        now = [time.time()]
        self.app.pages.sessions.clock = lambda: now[0]
        for wait, status in ((14 * 60, 200), (14 * 60, 200), (16 * 60, 303)):
            now[0] += wait
            self.assertEqual((await self.web(browser, "GET", "/"))[0], status, wait)

        sessions = Sessions(900, 3600, clock=lambda: now[0])
        sid, _ = sessions.start("x")
        for _ in range(6):
            now[0] += 700
            sessions.get(sid)
        self.assertIsNone(sessions.get(sid), "the absolute limit holds however busy the session is")

        guesser = self.browser()
        await self.web(guesser, "GET", "/signin")
        tries = []
        for token in ["wrong"] * 5 + [self.token()]:
            tries.append((await self.web(guesser, "POST", "/signin", {"csrf": guesser.csrf, "token": token}))[0])
            await self.web(guesser, "GET", "/signin")
        self.assertEqual(tries, [401] * 5 + [429])
        self.assertEqual([e["action"] for e in self.app.audit.tail()].count("sign-in failed"), 5)

    async def test_a_hostile_name_is_shown_as_text_everywhere(self):
        name = "\"><script>x()</script>"
        browser = await self.signed_in()
        code, _ = self.app.world.invite(uses=2)
        device = await self.knock(wire.INVITE, secret=code)
        await device.read(wire.WELCOME)
        hostile = dict(self.app.gateway.visits)
        member = next(iter(hostile.values())).member
        member["name"] = name
        await self.do(browser, "role", id=member["id"], role="member")
        await self.do(browser, "settings", name=name)
        for page in ("/", "/players", "/settings", "/logs", "/audit"):
            text = (await self.web(browser, "GET", page))[2]
            self.assertNotIn("<script>x()", text, page)
            self.assertIn("&lt;script&gt;x()", text, page)

    async def test_each_action_does_what_it_says(self):
        browser = await self.signed_in()
        world = self.app.world

        page = await self.do(browser, "invite", name="Ada", role="member", home="2", uses="1", hours="24")
        link = re.search(r'value="(opentown://[^"]+)"', page).group(1).replace("&amp;", "&")
        self.assertRegex(link, r"invite=[A-Z2-9]{5}-[A-Z2-9]{5}&tls=off$")
        self.assertNotIn("opentown://YOUR", (await self.web(browser, "GET", "/invites"))[2].split("Unused")[1])
        ada = await self.knock(wire.INVITE, secret=link.split("invite=")[1].split("&")[0])
        await ada.read(wire.WELCOME)
        player = world.member("Ada")["id"]

        await self.do(browser, "role", id=player, role="admin")
        await self.do(browser, "home", id=player, home="3")
        self.assertEqual((world.member("Ada")["role"], world.member("Ada")["home"]), ("admin", 2))
        await self.do(browser, "kick", id=player)
        self.assertIn("removed by an admin", await self.refusal(ada))
        await self.do(browser, "ban", id=player)
        self.assertTrue(world.member("Ada")["banned"])
        await self.do(browser, "unban", id=player)
        self.assertFalse(world.member("Ada")["banned"])

        await self.do(browser, "invite", name="Gone", uses="1", hours="24", role="member", home="none")
        number, = world.data["invites"]
        await self.do(browser, "revoke", id=number)
        await self.do(browser, "ban-address", address="203.0.113.0/24")
        self.assertEqual((world.data["invites"], world.data["bans"]), ({}, ["203.0.113.0/24"]))
        await self.do(browser, "unban-address", address="203.0.113.0/24")
        self.assertEqual(world.data["bans"], [])

        self.assertIn("9999 is not allowed", await self.do(browser, "settings", name="New", walkers="9999"))
        self.assertEqual(world.data["name"], "OpenTown world")
        self.assertIn("apply after a game restart", await self.do(browser, "settings", name="New", walkers="5", max_players="3"))
        self.assertIn("restart the game to apply", (await self.web(browser, "GET", "/"))[2])
        self.assertEqual((world.data["name"], world.settings["walkers"], world.settings["max_players"]), ("New", 5, 3))
        first = self.app.supervisor.process.pid
        self.assertIn("tick the box", await self.do(browser, "restart-game"))
        self.assertEqual(self.app.supervisor.process.pid, first)
        await self.do(browser, "restart-game", confirm="yes")
        await until(lambda: self.app.supervisor.ready() and self.app.supervisor.process.pid != first)

        await self.do(browser, "save")
        await self.do(browser, "backup")
        backup, = world.backups()
        status, headers, _ = await self.web(browser, "POST", "/download", {"csrf": browser.csrf, "backup": backup})
        self.assertEqual((status, headers["Content-Disposition"]), (200, f'attachment; filename="{backup}"'))
        self.assertEqual((await self.web(browser, "POST", "/download", {"csrf": browser.csrf, "backup": "../world.json"}))[0], 404)

        self.assertIn("tick the box", await self.do(browser, "remove", id=player))
        await self.do(browser, "remove", id=player, confirm="yes")
        self.assertEqual(world.members, {})
        self.assertIn("type RESTORE", await self.do(browser, "restore", backup=backup, confirm="restore"))
        self.assertEqual(self.app.world.members, {})
        await self.do(browser, "restore", backup=backup, confirm="RESTORE")
        self.assertEqual(self.app.world.member("Ada")["id"], player)

        done = [(e["action"], e["who"].split()[0]) for e in self.app.audit.tail()]
        self.assertIn((f"DELETE /v1/members/{player}", "admin"), done)
        with open(self.app.audit.path) as file:
            stored = file.read()
        self.assertNotIn(link.split("invite=")[1].split("&")[0], stored)
        self.assertNotIn(self.token(), stored)


class BehindAProxy(Pages):
    def adjust(self, settings):
        settings["ui"].update(trusted_proxies=["127.0.0.0/8"], hosts=["admin.example.com"])

    async def test_only_a_trusted_proxy_can_say_the_browser_used_tls(self):
        headers = {"Host": "admin.example.com", "X-Forwarded-Proto": "https", "X-Forwarded-For": "198.51.100.7"}
        browser = self.browser(headers)
        _, reply, _ = await self.web(browser, "GET", "/signin")
        self.assertIn("; Secure", browser.set_cookies[0])
        self.assertIn("Strict-Transport-Security", reply)
        await self.web(browser, "POST", "/signin", {"csrf": browser.csrf, "token": self.token()})
        self.assertEqual(self.app.audit.tail()[0]["who"], "admin 198.51.100.7")

        self.app.pages.proxies = []
        browser = self.browser(headers)
        _, reply, _ = await self.web(browser, "GET", "/signin")
        self.assertNotIn("Secure", browser.set_cookies[0])
        self.assertNotIn("Strict-Transport-Security", reply)


class Encrypted(Pages):
    tls = True

    async def test_replacing_the_certificate_changes_the_fingerprint_devices_pin(self):
        browser = await self.signed_in()
        before = self.app.fingerprint
        self.assertIn(before, (await self.web(browser, "GET", "/"))[2])
        self.assertIn("type ROTATE", await self.do(browser, "rotate-certificate"))
        await self.do(browser, "rotate-certificate", confirm="ROTATE")
        self.assertNotEqual(self.app.fingerprint, before)
        device = await self.join("Ada")
        self.assertEqual(device.role, "member")


# The subclasses are only for their own test.
for suite in (BehindAProxy, Encrypted):
    for name in [n for n in dir(Pages) if n.startswith("test_")]:
        setattr(suite, name, None)
# Left bound, the loader would find that class a second time under this name.
del suite


def encode(data):
    return base64.urlsafe_b64encode(data).decode()


@unittest.skipUnless(shutil.which("openssl"), "openssl is not installed")
class Balancer(Pages):
    """An ALB's header, signed here with a key of our own."""

    @classmethod
    def setUpClass(cls):
        cls.folder = tempfile.mkdtemp()
        cls.addClassCleanup(shutil.rmtree, cls.folder, True)
        cls.key = os.path.join(cls.folder, "key.pem")
        subprocess.run(["openssl", "ecparam", "-genkey", "-name", "prime256v1", "-noout", "-out", cls.key], check=True, capture_output=True)
        cls.public = subprocess.run(["openssl", "ec", "-in", cls.key, "-pubout"], check=True, capture_output=True).stdout

    def adjust(self, settings):
        settings["ui"].update(alb_mode="require", alb_arn=ARN, alb_users=["owner@example.com"])

    def signed(self, signer=ARN, email="owner@example.com", expires=60):
        header = {"alg": "ES256", "kid": KEY_ID, "signer": signer, "exp": int(time.time() + expires)}
        data = f"{encode(json.dumps(header).encode())}.{encode(json.dumps({'email': email, 'sub': 'abc'}).encode())}"
        der = subprocess.run(["openssl", "dgst", "-sha256", "-sign", self.key], input=data.encode(), check=True, capture_output=True).stdout
        # openssl writes DER; a JWT carries the two numbers bare.
        numbers, at = b"", 2
        for _ in range(2):
            length = der[at + 1]
            numbers += der[at + 2:at + 2 + length].lstrip(b"\0").rjust(32, b"\0")
            at += 2 + length
        return f"{data}.{encode(numbers)}"

    async def test_only_our_load_balancers_signature_for_a_listed_user_gets_in(self):
        identity = LoadBalancerIdentity(ARN, ["owner@example.com"], self.folder, lambda _: self.public)
        good = self.signed()
        head, claims, signature = good.split(".")
        forged = f"{head}.{encode(json.dumps({'email': 'owner@example.com', 'sub': 'x'}).encode())}.{signature}"
        self.assertEqual([identity.verify(token) for token in (
            good, forged, self.signed(signer=ARN + "0"), self.signed(email="other@example.com"), self.signed(expires=-1), "a.b.c", "")],
            ["owner@example.com", None, None, None, None, None, None])

        self.assertEqual((await self.web(self.browser(), "GET", "/signin"))[0], 200, "port forwarding needs no load balancer")
        # From here the test's own connections count as coming from outside.
        self.app.pages._inside = lambda address: False
        self.app.pages.balancer.fetch = lambda _: self.public
        self.assertEqual((await self.web(self.browser(), "GET", "/signin"))[0], 403)
        browser = self.browser({"x-amzn-oidc-data": good})
        status, headers, _ = await self.web(browser, "GET", "/")
        self.assertEqual((status, headers["Location"]), (303, "/signin"), "the server's own sign-in is still wanted")

        self.app.pages.settings["alb_mode"] = "accept"
        self.assertEqual((await self.web(browser, "GET", "/"))[0], 200)
        self.assertEqual(self.app.audit.tail()[0]["who"].split()[0], "owner@example.com")
        self.assertEqual((await self.web(browser, "POST", "/do/save", {}))[0], 403)


for name in [n for n in dir(Pages) if n.startswith("test_")]:
    setattr(Balancer, name, None)
