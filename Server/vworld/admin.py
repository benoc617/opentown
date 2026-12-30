"""What an owner can do to a running world. The CLI's API and the management pages both come through here."""
import asyncio
import os
import re
import shutil
from urllib.parse import parse_qs, quote, unquote, urlsplit

from . import tls
from .log import log, tail
from .store import CLAIM, HOMES, Refused, write_atomically
from .web import NotFound

RESTART_SETTINGS = ("map", "walkers", "drivers")


class Admin:
    def __init__(self, app):
        self.app = app
        # One disruptive operation at a time: each disconnects everyone and reopens the doors when done.
        self.busy = asyncio.Lock()

    def _public(self, record, **more):
        """A member or invite as an admin sees it: no secrets, homes numbered from 1."""
        shown = {k: v for k, v in record.items() if k not in ("tokens", "hash")}
        shown["home"] = None if record["home"] is None else record["home"] + 1
        return {**shown, **more}

    def _member(self, member):
        return self._public(member, online=member["id"] in self.app.gateway.visits)

    def link(self, code=""):
        """The link to show: short if the world has a domain for one. With no code, the world's own link."""
        return self._short_link(code) or self._long_link(code)

    def links(self, code=""):
        """For where there is room: older builds of the game only understand the long form."""
        short = self._short_link(code)
        return {"link": short, "long_link": self._long_link(code)} if short else {"link": self._long_link(code)}

    def shareable(self):
        """The world's link for a friend, or empty when all there would be is a placeholder address."""
        known = self.app.settings["public_address"] or self.app.settings["wake"]["url"]
        return self._short_link("") or (self._long_link("") if known else "")

    def _short_link(self, code):
        wake = self.app.settings["wake"]
        base, joined = wake["link"], wake["join_code"]
        if not (base and joined):
            return ""
        return f"{base}{joined[:4]}-{joined[4:8]}-{joined[8:]}" + (f"#{code}" if code else "")

    def _long_link(self, code):
        app = self.app
        url, address = app.settings["wake"]["url"], app.settings["public_address"]
        if not address:
            # With a wake URL the address is only the world's name on a device, which never connects to it.
            host = urlsplit(url).hostname if url else "YOUR-SERVER-ADDRESS"
            host = f"[{host}]" if ":" in host else host
            address = f"{host}:{app.settings['listen']['port']}"
        query = [
            app.fingerprint and f"fp={app.fingerprint}",
            code and f"invite={code}",
            not app.settings["tls"] and "tls=off",
            url and f"wake={quote(url, safe='')}&key={quote(app.settings['wake']['key'], safe='')}",
        ]
        return f"opentown://{address}/?{'&'.join(part for part in query if part)}"

    @property
    def claim_path(self):
        return os.path.join(self.app.world.folder, "claim.txt")

    def claim_links(self):
        """claim() in both forms, or nothing once there is an owner."""
        kept = self.claim()
        return self.links(self._claim_code(kept)) if kept else {}

    @staticmethod
    def _claim_code(link):
        found = re.search(r"(?:invite=|#)([A-Z0-9-]+)", link)
        return found[1] if found else ""

    def claim(self, announce=False):
        """The link that makes its first user the owner, kept in claim.txt while nobody is; else empty.

        The log says where to find it when it is made, or when asked to announce it."""
        world = self.app.world
        try:
            if world.has_owner():
                world.drop_claim()
                if os.path.exists(self.claim_path):
                    os.remove(self.claim_path)
                return ""
            try:
                with open(self.claim_path, encoding="utf-8") as file:
                    kept = file.read().strip()
            except FileNotFoundError:
                kept = ""
            code = self._claim_code(kept)
            # Spent, replaced by a restore, or naming an old certificate, address or join code: make another.
            usable = code and world.find_invite(code) == CLAIM and kept in (self.link(code), self._long_link(code))
            # A long link issued before there was a domain keeps its code and is only written afresh, short.
            if not usable or kept != self.link(code):
                kept = self.link(code if usable else world.claim_invite())
                write_atomically(self.claim_path, kept + "\n")
                announce = True
            if announce:
                log("no_owner", "warning", link_file=self.claim_path,
                    note="The owner's link is there, in `vworld claim`, and on the pages' overview")
            return kept
        except OSError as problem:
            log("claim_failed", "error", error=str(problem))
            return ""

    def restart_needed(self):
        return self.app.supervisor.launched != {k: self.app.world.settings[k] for k in RESTART_SETTINGS}

    def status(self):
        app, world, supervisor = self.app, self.app.world, self.app.supervisor
        status = supervisor.status()
        backups = world.backups()
        newest = max((os.path.getmtime(world.backup_path(name)) for name in backups), default=None)
        disk = shutil.disk_usage(world.folder)
        link = self.links("CODE")
        return {
            "world": world.data["name"], "ready": status is not None, "game": status, "restarts": supervisor.restarts,
            "uptime": supervisor.uptime(), "stand_in": not app.settings["game"]["binary"],
            "online": app.gateway.online(), "settings": world.settings, "homes": HOMES,
            "restart_needed": self.restart_needed(),
            "public_address": app.settings["public_address"], **link,
            "wake_url": app.settings["wake"]["url"], "idle_minutes": app.settings["idle"]["minutes"],
            "tls": app.settings["tls"], "fingerprint": app.fingerprint,
            "certificate_expires": tls.expires(world.folder) if app.settings["tls"] else "",
            "last_backup": None if newest is None else int(newest), "backups": len(backups),
            "disk": {"world": world.size(), "free": disk.free, "total": disk.total}, "bans": world.data["bans"],
            "game_center": bool(app.settings["game_center"]["bundle_ids"]), "waiting": len(world.requests()),
            "game_center_bans": world.data["game_center_bans"],
        }

    async def route(self, method, target, body, who):
        """Does it, and keeps a record of everything that could have changed something."""
        if method == "GET":
            return await self._route(method, target, body)
        detail = {k: v for k, v in body.items() if v not in (None, "")}
        parts = [unquote(part) for part in target.split("/") if part]
        if parts[1:2] == ["members"] and len(parts) > 2:
            member = self.app.world.members.get(parts[2])
            if member:
                detail["player"] = member["name"]
        if parts[1:2] == ["requests"] and len(parts) > 2:
            waiting = self.app.world.data["requests"].get(parts[2])
            if waiting:
                detail["player"] = waiting["name"]
        try:
            code, reply = await self._route(method, target, body)
        except Exception as problem:
            self.app.audit.record(who, f"{method} {target}"[:200], detail=detail, result=f"refused: {problem}"[:200])
            raise
        # Never the invite code or link in the reply.
        if "id" in reply:
            detail["invite"] = reply["id"]
        result = "ok" if code == 200 else str(reply.get("error", code))
        self.app.audit.record(who, f"{method} {target}"[:200], detail=detail, result=result)
        # An owner may have come or gone, or the certificate the link names changed.
        self.claim()
        # A decision, a new role or a restore changes what owners and admins should see.
        self.app.gateway.notify()
        return code, reply

    async def _route(self, method, target, body):
        app, world, gateway = self.app, self.app.world, self.app.gateway
        split = urlsplit(target)
        parts = [unquote(part) for part in split.path.split("/") if part]
        query = {k: v[0] for k, v in parse_qs(split.query).items()}
        if not parts or parts.pop(0) != "v1":
            raise NotFound
        # Homes are numbered from 1 for people and from 0 inside.
        home = body.get("home")
        home = None if home in (None, "", "none") else int(home) - 1
        match = (method, parts[0] if parts else "", len(parts))

        if match == ("GET", "status", 1):
            return 200, self.status()
        if match == ("GET", "members", 1):
            return 200, {"members": [self._member(m) for m in world.members.values()]}
        if match == ("GET", "requests", 1):
            return 200, {"requests": world.requests()}
        if parts[:1] == ["requests"] and method == "POST" and len(parts) == 3:
            if parts[2] == "approve":
                return 200, {"member": self._member(world.approve(parts[1], body.get("role") or "member", home))}
            if parts[2] == "decline":
                world.decline(parts[1], body.get("block") in (True, "yes"))
                return 200, {}
            raise NotFound
        if match == ("DELETE", "blocks", 1):
            world.unblock(body["game_center"])
            return 200, {}
        if match == ("GET", "invites", 1):
            world.prune_invites()
            return 200, {"invites": [self._public(invite, id=number) for number, invite in world.data["invites"].items()]}
        if match == ("GET", "logs", 1):
            return 200, {"logs": tail(query.get("level", "info"))}
        if match == ("GET", "audit", 1):
            return 200, {"audit": app.audit.tail()}
        if match == ("GET", "backups", 1):
            return 200, {"backups": world.backups()}
        if match == ("POST", "claim", 1):
            links = self.claim_links()
            return (200, links) if links else (400, {"error": "This world already has an owner"})
        if match == ("GET", "world-link", 1):
            return 200, self.links()
        if match == ("POST", "invites", 1):
            code, number = world.invite(body.get("name", ""), body.get("role", "member"), home,
                                        body.get("uses", 1), body.get("hours", 168), body.get("member"))
            return 200, {"code": code, "id": number, **self.links(code)}
        if match == ("DELETE", "invites", 2):
            world.revoke(parts[1])
            return 200, {}
        if parts[:1] == ["members"] and method == "DELETE" and len(parts) == 2:
            # Out of the store first, so nothing can get back in while they are being disconnected.
            member = world.remove(parts[1])
            await gateway.kick(member["id"], "You were removed from this world")
            return 200, {}
        if parts[:1] == ["members"] and method == "POST" and len(parts) == 3:
            action, reason = parts[2], str(body.get("reason") or "You were removed by an admin")[:200]
            # Guests have no record, but can be kicked while they are here.
            if action == "kick" and parts[1] in gateway.visits:
                await gateway.kick(parts[1], reason)
                return 200, {}
            member = world.member(parts[1])
            if action == "link":
                world.link(member["id"], body["request"])
            elif action == "role":
                world.set_role(member["id"], body["role"])
            elif action == "home":
                world.set_home(member["id"], home)
            elif action == "ban":
                world.set_banned(member["id"], True)
                await gateway.kick(member["id"], "You are banned from this world")
            elif action == "unban":
                world.set_banned(member["id"], False)
            elif action == "unlink":
                world.unlink(member["id"])
            elif action == "signout":
                world.sign_out(member["id"])
                await gateway.kick(member["id"], "You were signed out of this world")
            elif action == "kick":
                if not await gateway.kick(member["id"], reason):
                    return 400, {"error": f"{member['name']} is not playing"}
            else:
                raise NotFound
            return 200, {"member": self._member(world.member(member["id"]))}
        if match in (("POST", "bans", 1), ("DELETE", "bans", 1)):
            world.ban_address(body["address"], method == "POST")
            for visit in list(gateway.visits.values()):
                if world.address_banned(visit.address):
                    await gateway.kick(visit.member["id"], "You are banned from this world")
            return 200, {"bans": world.data["bans"]}
        if match == ("POST", "settings", 1):
            world.configure(body)
            return 200, {"settings": world.settings, "name": world.data["name"],
                         "note": "Map, walkers and drivers apply after a game restart" if self.restart_needed() else ""}
        if match == ("POST", "backups", 1):
            return 200, {"backup": world.backup()}
        if match == ("POST", "save", 1):
            world.save()
            return 200, {"note": "members and settings written; characters are written as the game reports them"}
        if match == ("POST", "restore", 1):
            if body.get("backup") not in world.backups():
                return 400, {"error": "No such backup"}
            async with self.busy, gateway.closed("The world is being restored from a backup"):
                safety = world.restore(body["backup"])
                if app.settings["tls"]:
                    app.load_certificate()
            return 200, {"note": f"The world as it was is in {safety}"}
        if match == ("POST", "rotate-certificate", 1):
            if not app.settings["tls"]:
                raise Refused("TLS is off")
            async with self.busy, gateway.closed("The world's certificate is changing; ask for a new link"):
                world.backup(automatic=True)
                tls.create(world.folder)
                app.load_certificate()
            return 200, {"fingerprint": app.fingerprint, "note": "Devices refuse the world until they trust the new fingerprint"}
        if match == ("POST", "restart-game", 1):
            async with self.busy, gateway.closed("The world is restarting"):
                await app.supervisor.restart()
            return 200, {}
        if match == ("POST", "shutdown", 1):
            app.stop.set()
            return 200, {}
        log("unknown_request", "warning", method=method, path=split.path[:200])
        raise NotFound
