"""The admin API: what an owner can do to a running world."""
from urllib.parse import unquote

from .log import log
from .store import HOMES
from .web import NotFound


class Admin:
    def __init__(self, app):
        self.app = app

    def _public(self, record, **more):
        """A member or invite as an admin sees it: no secrets, homes numbered from 1."""
        shown = {k: v for k, v in record.items() if k not in ("token", "hash")}
        shown["home"] = None if record["home"] is None else record["home"] + 1
        return {**shown, **more}

    def _member(self, member):
        return self._public(member, online=member["id"] in self.app.gateway.visits)

    def _link(self, code):
        app = self.app
        address = app.settings["public_address"] or f"YOUR-SERVER-ADDRESS:{app.settings['listen']['port']}"
        pin = f"fp={app.fingerprint}&" if app.fingerprint else ""
        return f"opentown://{address}/?{pin}invite={code}"

    async def route(self, method, path, body):
        app, world, gateway = self.app, self.app.world, self.app.gateway
        parts = [unquote(part) for part in path.split("?")[0].split("/") if part]
        if not parts or parts.pop(0) != "v1":
            raise NotFound
        # Homes are numbered from 1 for people and from 0 inside.
        home = body.get("home")
        home = None if home in (None, "", "none") else int(home) - 1
        match = (method, parts[0] if parts else "", len(parts))

        if match == ("GET", "status", 1):
            status = app.supervisor.status()
            return 200, {"world": world.data["name"], "ready": status is not None, "game": status, "restarts": app.supervisor.restarts,
                         "online": gateway.online(), "settings": world.settings, "fingerprint": app.fingerprint,
                         "bans": world.data["bans"], "homes": HOMES}
        if match == ("GET", "members", 1):
            return 200, {"members": [self._member(m) for m in world.members.values()]}
        if match == ("GET", "invites", 1):
            return 200, {"invites": [self._public(invite, id=number) for number, invite in world.data["invites"].items()]}
        if match == ("POST", "invites", 1):
            code, number = world.invite(body.get("name", ""), body.get("role", "member"), home,
                                        body.get("uses", 1), body.get("hours", 168), body.get("member"))
            log("admin_invite", invite=number, role=world.data["invites"][number]["role"])
            return 200, {"code": code, "id": number, "link": self._link(code)}
        if match == ("DELETE", "invites", 2):
            world.revoke(parts[1])
            log("admin_revoke", invite=parts[1])
            return 200, {}
        if parts[:1] == ["members"] and method == "DELETE" and len(parts) == 2:
            member = world.member(parts[1])
            world.keep_an_owner(member)
            await gateway.kick(member["id"], "You were removed from this world")
            world.remove(member["id"])
            log("admin_remove", player=member["name"])
            return 200, {}
        if parts[:1] == ["members"] and method == "POST" and len(parts) == 3:
            member, action = world.member(parts[1]), parts[2]
            if action == "role":
                world.set_role(member["id"], body["role"])
            elif action == "home":
                world.set_home(member["id"], home)
            elif action == "ban":
                world.set_banned(member["id"], True)
                await gateway.kick(member["id"], "You are banned from this world")
            elif action == "unban":
                world.set_banned(member["id"], False)
            elif action == "kick":
                if not await gateway.kick(member["id"], body.get("reason") or "You were removed by an admin"):
                    return 400, {"error": f"{member['name']} is not playing"}
            else:
                raise NotFound
            log("admin_member", action=action, player=member["name"])
            return 200, {"member": self._member(world.member(member["id"]))}
        if match in (("POST", "bans", 1), ("DELETE", "bans", 1)):
            world.ban_address(body["address"], method == "POST")
            for visit in list(gateway.visits.values()):
                peer = visit.writer.get_extra_info("peername")
                if peer and world.address_banned(peer[0]):
                    await gateway.kick(visit.member["id"], "You are banned from this world")
            log("admin_address_ban", address=body["address"], banned=method == "POST")
            return 200, {"bans": world.data["bans"]}
        if match == ("POST", "settings", 1):
            for key, value in body.items():
                world.set(key, value)
                log("admin_setting", setting=key, value=value)
            return 200, {"settings": world.settings, "note": "map, walkers and drivers apply after restart-game"}
        if match == ("POST", "backups", 1):
            name = world.backup()
            log("admin_backup", file=name)
            return 200, {"backup": name}
        if match == ("GET", "backups", 1):
            return 200, {"backups": world.backups()}
        if match == ("POST", "restore", 1):
            if body.get("backup") not in world.backups():
                return 400, {"error": "No such backup"}
            gateway.closing = True
            try:
                await gateway.kick_all("The world is being restored from a backup")
                world.restore(body["backup"])
            finally:
                gateway.closing = False
            log("admin_restore", file=body["backup"])
            return 200, {}
        if match == ("POST", "save", 1):
            world.save()
            return 200, {"note": "members and settings written; characters are written as the game reports them"}
        if match == ("POST", "restart-game", 1):
            await gateway.kick_all("The world is restarting")
            await app.supervisor.restart()
            return 200, {}
        if match == ("POST", "shutdown", 1):
            log("admin_shutdown")
            app.stop.set()
            return 200, {}
        raise NotFound
