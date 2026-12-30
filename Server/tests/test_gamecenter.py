"""Game Center sign-in and requests to join, with a key of our own standing in for Apple's."""
import asyncio
import base64
import json
import os
import shutil
import struct
import subprocess
import tempfile
import time
import unittest
from unittest import mock

from vworld import __main__ as cli
from vworld import config, wire
from vworld.gateway import DECLINED, NOBODY
from vworld.store import Refused, World

from . import test_ui
from .harness import Running, until

BUNDLE = "com.example.opentown"
URL = "https://static.gc.apple.com/public-key/gc-prod-0.cer"
BANNED = "You are banned from this world"


@unittest.skipUnless(shutil.which("openssl"), "openssl is not installed")
class Signing(Running):
    @classmethod
    def setUpClass(cls):
        folder = tempfile.mkdtemp()
        cls.addClassCleanup(shutil.rmtree, folder, True)
        cls.key, certificate = os.path.join(folder, "key.pem"), os.path.join(folder, "cert.der")
        subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-sha256", "-nodes", "-days", "2", "-subj", "/CN=not-apple",
                        "-keyout", cls.key, "-outform", "DER", "-out", certificate], check=True, capture_output=True)
        with open(certificate, "rb") as file:
            cls.certificate = file.read()

    def adjust(self, settings):
        settings["game_center"]["bundle_ids"] = ["com.example.other", BUNDLE]
        settings["limits"]["failures_per_minute"] = 100

    async def asyncSetUp(self):
        await super().asyncSetUp()
        self.fetched = []
        self.app.gateway.game_center.fetch = lambda url: self.fetched.append(url) or self.certificate

    def proof(self, player, bundle=BUNDLE, url=URL, age=0):
        stamp, salt = int((time.time() - age) * 1000), os.urandom(16)
        data = player.encode() + bundle.encode() + struct.pack(">Q", stamp) + salt
        signature = subprocess.run(["openssl", "dgst", "-sha256", "-sign", self.key], input=data, check=True, capture_output=True).stdout
        return "\n".join((url, str(stamp), base64.b64encode(salt).decode(), base64.b64encode(signature).decode()))

    async def sign_in(self, player, name="Sam", secret=None):
        return await self.knock(wire.GAME_CENTER, player, secret or self.proof(player), name=name)

    async def admitted(self, player, name="Sam"):
        """Playing: the device, and what its Credential said."""
        device = await self.sign_in(player, name)
        await device.credential()
        await device.read(wire.WELCOME)
        return device

    async def with_code(self, player, code, name="Sam"):
        return await self.knock(wire.GAME_CENTER, player, f"{self.proof(player)}\n{code}", name=name)

    def member(self, player, name, role="member"):
        self.app.world.ask(player, name, "198.51.100.1")
        return self.app.world.approve(self.app.world.requests()[-1]["id"], role)

    def waiting(self):
        return [(r["game_center"], r["name"]) for r in self.app.world.requests()]

    async def pending(self, device):
        reader = await device.read(wire.PENDING)
        return [(reader.text(), reader.text()) for _ in range(reader.int32())]


class SignIn(Signing):
    async def test_a_known_member_is_admitted_with_no_token_and_the_key_is_fetched_once(self):
        ada = self.member("T:ada", "Ada", "admin")
        for _ in range(2):
            device = await self.admitted("T:ada", "Whatever the device says")
            self.assertEqual((device.player, device.role, device.token), (ada["id"], "admin", ""))
            device.close()
            await self.gone(device)
        self.assertEqual(self.fetched, [URL])
        self.app.world.set_banned("Ada", True)
        self.assertEqual(await self.refusal(await self.sign_in("T:ada")), BANNED)

    async def test_a_stranger_makes_one_request_and_is_told_to_wait(self):
        self.assertEqual([await self.refusal(await self.sign_in("T:new", "  Bea\n")) for _ in range(2)], [NOBODY] * 2)
        self.assertEqual(self.waiting(), [("T:new", "Bea")])
        await self.api("POST", "/v1/settings", {"access": "open"})
        guest = await self.admitted("T:other")
        self.assertEqual((guest.role, guest.token, len(self.waiting())), ("guest", "", 1))

    async def test_anything_but_apples_fresh_signature_for_our_app_is_refused(self):
        good = self.proof("T:new")
        head, _, signature = good.rpartition("\n")
        cases = {
            "another player's": self.proof("T:someone-else"),
            "bad signature": f"{head}\n{base64.b64encode(bytes(len(base64.b64decode(signature)))).decode()}",
            "wrong bundle id": self.proof("T:new", bundle="com.example.wrong"),
            "stale": self.proof("T:new", age=16 * 60),
            "from the future": self.proof("T:new", age=-6 * 60),
            "not Apple": self.proof("T:new", url="https://example.com/key.cer"),
            "lookalike": self.proof("T:new", url="https://apple.com.example.com/key.cer"),
            "userinfo": self.proof("T:new", url="https://example.com\\@static.gc.apple.com/key.cer"),
            "not https": self.proof("T:new", url="http://static.gc.apple.com/key.cer"),
            "a query": self.proof("T:new", url=URL + "?1"),
            "a fragment": self.proof("T:new", url=URL + "#1"),
            "not four parts": "nonsense",
        }
        refused = {why: await self.refusal(await self.sign_in("T:new", secret=secret)) for why, secret in cases.items()}
        self.assertEqual({why: "Game Center" in text for why, text in refused.items()}, dict.fromkeys(cases, True), refused)
        self.assertEqual((self.waiting(), self.fetched), ([], [URL]))

        self.app.gateway.game_center.bundle_ids = []
        self.assertEqual(await self.refusal(await self.sign_in("T:new", secret=good)), "This world doesn't take Game Center sign-in")

    async def test_failures_lock_the_address_out(self):
        self.app.gateway.failures.limit = 2
        self.app.gateway.game_center.fetch = mock.Mock(side_effect=OSError("unreachable"))
        said = [await self.refusal(await self.sign_in("T:new")) for _ in range(3)]
        self.assertEqual([text.split(";")[0] for text in said],
                         ["Game Center sign-in couldn't be checked"] * 2 + ["Too many failed attempts"])


class Requests(Signing):
    async def test_the_admin_can_approve_decline_block_and_link(self):
        await self.invite("Cy")
        self.app.world.members["c" * 32] = {"id": "c" * 32, "name": "Cy", "role": "member", "home": None, "banned": False, "tokens": []}
        numbers = {}
        for index, name in enumerate(("Ada", "Bea", "Mal", "Cy")):
            self.app.world.ask(f"T:{name}", name, f"198.51.100.{index}")
            numbers[name] = self.app.world.requests()[-1]["id"]
        listed = (await self.api("GET", "/v1/requests"))[1]["requests"]
        self.assertEqual(sorted(r["name"] for r in listed), ["Ada", "Bea", "Cy", "Mal"])

        approved = (await self.api("POST", f"/v1/requests/{numbers['Ada']}/approve", {"role": "owner", "home": 2}))[1]["member"]
        await self.api("POST", f"/v1/requests/{numbers['Bea']}/decline", {})
        await self.api("POST", f"/v1/requests/{numbers['Mal']}/decline", {"block": True})
        await self.api("POST", f"/v1/members/{'c' * 32}/link", {"request": numbers["Cy"]})
        self.assertEqual({k: approved[k] for k in ("name", "role", "home", "game_center")},
                         {"name": "Ada", "role": "owner", "home": 2, "game_center": "T:Ada"})
        self.assertEqual((self.waiting(), self.app.world.data["game_center_bans"]), ([], {"T:Mal": "Mal"}))
        self.assertEqual((await self.admitted("T:Cy")).player, "c" * 32)
        self.assertEqual(await self.refusal(await self.sign_in("T:Mal")), BANNED)
        self.assertEqual(await self.refusal(await self.sign_in("T:Bea", "Bea")), NOBODY)

        self.assertEqual((await self.api("DELETE", "/v1/blocks", {"game_center": "T:Mal"}))[0], 200)
        self.assertEqual(await self.refusal(await self.sign_in("T:Mal")), NOBODY)
        self.assertEqual((await self.api("POST", "/v1/requests/nothing/approve", {}))[0], 400)
        done = [(e["action"].split("/")[-1], e["detail"].get("player")) for e in self.app.audit.tail()]
        for entry in (("approve", "Ada"), ("decline", "Bea"), ("decline", "Mal"), ("link", "Cy"), ("blocks", None)):
            self.assertIn(entry, done)

    async def test_owners_are_told_who_is_waiting_and_can_decide_from_the_game(self):
        self.member("T:owner", "Olu", "owner")
        self.member("T:plain", "Pat")
        code, _ = self.app.world.invite(member="Olu")
        to_game, connect = [], asyncio.open_connection

        async def tapped(host=None, port=None, **options):
            reader, writer = await connect(host, port, **options)
            if port == self.settings["game"]["port"]:
                write = writer.write
                writer.write = lambda data: to_game.append(data[4]) or write(data)
            return reader, writer

        with mock.patch("asyncio.open_connection", tapped):
            owner = await self.with_code("T:owner", code)
            self.assertEqual(await self.pending(owner), [])
            await owner.read(wire.WELCOME)
            plain = await self.admitted("T:plain")

        asker = await self.sign_in("T:bea", "Bea")
        await asker.wait()
        (bea, name), = await self.pending(owner)
        self.assertEqual(name, "Bea")
        plain.writer.write(wire.decide(bea, True))
        # The Input behind it arriving shows the Decide was dealt with.
        plain.press_interact()
        await until(lambda: json.loads(self.app.world.character(plain.player) or "{}").get("Cash") == 1)
        self.assertEqual((self.waiting(), wire.PENDING in plain.seen), ([("T:bea", "Bea")], False))

        owner.writer.write(wire.decide("nothing", True) + wire.decide(bea, True))
        # The one for nobody is answered with the list as it stands.
        self.assertEqual([await self.pending(owner), await self.pending(owner)], [[(bea, "Bea")], []])
        made = self.app.world.game_center_member("T:bea")
        self.assertEqual((made["role"], made["home"]), ("member", None))
        self.assertIn(("game Olu", f"POST /v1/requests/{bea}/approve"), [(e["who"], e["action"]) for e in self.app.audit.tail()])

        dee_device = await self.sign_in("T:dee", "Dee")
        await dee_device.wait()
        (dee, _), = await self.pending(owner)
        owner.writer.write(wire.decide(dee, False))
        self.assertEqual(await self.refusal(dee_device), DECLINED)
        self.assertEqual(await self.pending(owner), [])
        self.assertEqual((self.waiting(), self.app.world.data["game_center_bans"]), ([], {}))

        await (await self.sign_in("T:eve", "Eve")).wait()
        await self.pending(owner)
        for request in self.app.world.data["requests"].values():
            request["when"] -= 8 * 86400
        self.app.gateway.notify()
        self.assertEqual(await self.pending(owner), [])
        # Neither Pending nor Decide ever reached the game.
        self.assertEqual(sorted(set(to_game)), [wire.INPUT, wire.ADMIT])


class Pages(test_ui.Pages):
    async def test_requests_are_answered_from_the_pages_with_names_shown_as_text(self):
        browser, world = await self.signed_in(), self.app.world
        hostile = "\"><script>x()</script>"
        for index, name in enumerate((hostile, "Bea", "Mal")):
            world.ask(f"T:{index}", name, f"198.51.100.{index}")
        numbers = {r["game_center"]: r["id"] for r in world.requests()}
        for page in ("/players", "/"):
            text = (await self.web(browser, "GET", page))[2]
            self.assertNotIn("<script>x()", text, page)
        self.assertIn('<a href="/players">3</a>', text)
        self.assertEqual((await self.web(browser, "POST", "/do/approve", {"id": numbers["T:0"]}))[0], 403)

        await self.do(browser, "approve", id=numbers["T:0"], role="admin", home="3")
        await self.do(browser, "block", id=numbers["T:2"])
        self.assertIn('<option value="" selected>choose a member</option>', (await self.web(browser, "GET", "/players"))[2])
        member = world.game_center_member("T:0")
        self.assertEqual((member["role"], member["home"]), ("admin", 2))
        self.assertIn("Choose a member", await self.do(browser, "link", id=numbers["T:1"], member=""))
        status, _, asked = await self.web(browser, "POST", "/do/link",
                                          {"csrf": browser.csrf, "id": numbers["T:1"], "member": member["id"]})
        self.assertEqual((status, member["game_center"], len(world.requests())), (200, "T:0", 1))
        self.assertIn("asking as Bea", asked)
        self.assertIn("&lt;script&gt;x()", asked)
        self.assertNotIn("<script>x()", asked)
        page = await self.do(browser, "link", id=numbers["T:1"], member=member["id"], confirm="yes")
        self.assertIn("Blocked Game Center players", page)
        self.assertNotIn("<script>x()", page)
        self.assertIn("&lt;script&gt;x()", page)
        self.assertEqual((member["game_center"], world.requests()), ("T:1", []))
        await self.do(browser, "unblock", game_center="T:2")
        world.ask("T:4", "Dee", "198.51.100.4")
        await self.do(browser, "decline", id=world.requests()[0]["id"])
        self.assertEqual((world.requests(), world.data["game_center_bans"]), ([], {}))


for name in [n for n in dir(test_ui.Pages) if n.startswith("test_") and n in vars(test_ui.Pages)]:
    setattr(Pages, name, None)


class Kept(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = folder.name
        self.world = World.open(self.folder, "Test")

    def test_requests_are_limited_and_lapse(self):
        # One IPv6 /64 is one address.
        self.assertEqual([self.world.ask("a", "A", "2001:db8::1"), self.world.ask("a", "A", "2001:db8::1")], [True, False])
        self.world.ask("b", "B", "2001:db8::2")
        with self.assertRaisesRegex(Refused, "Too many people"):
            self.world.ask("c", "C", "2001:db8::3")
        for index in range(18):
            self.world.ask(f"d{index}", "D", f"203.0.113.{index}")
        with self.assertRaisesRegex(Refused, "Too many people"):
            self.world.ask("e", "E", "203.0.113.200")
        for request in self.world.data["requests"].values():
            request["when"] -= 7 * 86400
        self.assertEqual(self.world.requests(), [])

    def test_requests_and_blocks_survive_a_restart_and_a_backup_and_old_worlds_gain_them(self):
        for player in ("a", "b"):
            self.world.ask(player, player.upper(), "203.0.113.1")
        self.world.decline(self.world.requests()[1]["id"], block=True)
        kept = json.loads(json.dumps(self.world.data))
        self.assertEqual(World.open(self.folder, "x").data, kept)
        backup = self.world.backup()
        self.world.decline(self.world.requests()[0]["id"])
        self.world.unblock("b")
        self.world.restore(backup)
        self.assertEqual(self.world.data, kept)

        del kept["requests"], kept["game_center_bans"]
        with open(os.path.join(self.folder, "world.json"), "w") as file:
            json.dump(kept, file)
        old = World.open(self.folder, "x")
        self.assertEqual((old.data["requests"], old.data["game_center_bans"]), ({}, {}))


class Commands(unittest.TestCase):
    def test_the_setting_and_the_commands(self):
        settings = config.load(None, {"VWORLD_GAME_CENTER_BUNDLE_IDS": "com.example.a, com.example.b"})
        self.assertEqual(settings["game_center"], {"bundle_ids": ["com.example.a", "com.example.b"], "max_age_minutes": 15})
        asked = [cli.request(cli.parser().parse_args(line.split())) for line in (
            "requests", "approve ab12 --role owner --home 1", "decline ab12 --block", "link Ada ab12", "unblock T:x")]
        self.assertEqual(asked, [
            ("GET", "/v1/requests", None),
            ("POST", "/v1/requests/ab12/approve", {"role": "owner", "home": 1}),
            ("POST", "/v1/requests/ab12/decline", {"block": True}),
            ("POST", "/v1/members/Ada/link", {"request": "ab12"}),
            ("DELETE", "/v1/blocks", {"game_center": "T:x"}),
        ])
