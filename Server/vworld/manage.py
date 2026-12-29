"""What an owner or admin may ask for from inside the game, and how the world is described to them."""
import json
from urllib.parse import quote

from .store import HOMES, ROLES, Refused

MOST_MEMBERS = 200
SETTABLE = ("name", "access", "characters", "max_players", "walkers", "drivers")
ON_REQUESTS = ("approve", "decline", "block")
ON_MEMBERS = ("kick", "ban", "unban", "home", "role", "remove")
OWNER_ONLY = ("block", "role", "remove", "set", "save", "backup", "restart-game")
DEVICE_HOURS = 0.25
HOME_NUMBERS = tuple(str(number) for number in range(1, HOMES + 1))
NOT_AN_OWNER = "Only an owner can do that"


def roster(operations, you):
    """The Roster's JSON. The game reads fixed fields, so every one is always there."""
    world, visits = operations.app.world, operations.app.gateway.visits
    order = lambda m: (ROLES.index(m["role"]), m["name"].lower(), m["id"])
    # Guests who are only visiting have no record, but can be sent out.
    visiting = [{"id": i, "name": v.member["name"], "role": "guest", "home": v.home + 1, "online": True, "banned": False,
                 "you": False} for i, v in visits.items() if i not in world.members and not v.leaving]
    members = [{"id": m["id"], "name": m["name"], "role": m["role"], "home": 0 if m["home"] is None else m["home"] + 1,
                "online": m["id"] in visits and not visits[m["id"]].leaving, "banned": bool(m["banned"]),
                "you": m["id"] == you} for m in sorted(world.members.values(), key=order)[:MOST_MEMBERS - len(visiting)]]
    return json.dumps({
        "world": world.data["name"],
        **{key: world.settings[key] for key in SETTABLE[1:]},
        "restart_needed": operations.restart_needed(),
        "members": sorted(members + visiting, key=order),
        "requests": [{"id": r["id"], "name": r["name"]} for r in world.requests()],
    }, ensure_ascii=False, separators=(",", ":"))


def plan(operations, actor, action, target, value):
    """The admin API call an instruction stands for, and what to say once done. Refuses what `actor` may not do.

    The API itself would let an owner be changed, so every rule about who may do what to whom is here."""
    if action == "device" and not target and not value:
        # For the sender only; the code is the answer.
        return "POST", "/v1/invites", {"member": actor["id"], "hours": DEVICE_HOURS, "device": True}, None
    if action not in ON_REQUESTS + ON_MEMBERS + OWNER_ONLY:
        raise Refused("This world can't do that")
    if action in OWNER_ONLY and actor["role"] != "owner":
        raise Refused(NOT_AN_OWNER)
    if action in ON_REQUESTS:
        return _on_request(operations.app.world, actor, action, target, value)
    if action in ON_MEMBERS:
        return _on_member(operations, actor, action, target, value)
    if action == "set":
        if target not in SETTABLE:
            raise Refused("There is no setting like that")
        return "POST", "/v1/settings", {target: value}, "Saved"
    path, said = {"save": ("/v1/save", "Saved"), "backup": ("/v1/backups", "Backed up"),
                  "restart-game": ("/v1/restart-game", "The town is restarting")}[action]
    return "POST", path, {}, said


def _keep_owners_home(world, actor, value):
    if actor["role"] != "owner" and value in HOME_NUMBERS and any(
            m["role"] == "owner" and m["home"] == int(value) - 1 for m in world.members.values()):
        raise Refused("That home is an owner's")


def _on_request(world, actor, action, target, value):
    name = world.request(target)["name"]
    path = f"/v1/requests/{quote(target, safe='')}/"
    if action == "approve":
        if value and value not in HOME_NUMBERS:
            raise Refused(f"There is no home {value[:8]}")
        _keep_owners_home(world, actor, value)
        return "POST", path + "approve", {"role": "member", "home": value}, f"{name} was let in"
    if action == "block":
        return "POST", path + "decline", {"block": True}, f"{name} was turned down and can't ask again"
    return "POST", path + "decline", {}, f"{name} was turned down"


def _on_member(operations, actor, action, target, value):
    # By id only: the API would also take a name.
    member = operations.app.world.members.get(target)
    path = f"/v1/members/{quote(target, safe='')}"
    if member is None:
        guest = operations.app.gateway.visits.get(target)
        if guest and action == "kick":
            return "POST", path + "/kick", {}, f"{guest.member['name']} was sent out"
        raise Refused("That player isn't here any more")
    name = member["name"]
    if member["role"] == "owner":
        raise Refused("An owner can only be changed from the server's pages")
    if actor["role"] != "owner" and member["role"] == "admin" and member["id"] != actor["id"]:
        raise Refused(NOT_AN_OWNER)
    if member["id"] == actor["id"] and action in ("ban", "remove"):
        raise Refused("You can't do that to yourself")
    if action == "remove":
        return "DELETE", path, {}, f"{name} was removed"
    if action == "home":
        if value not in HOME_NUMBERS + ("none",):
            raise Refused(f"There is no home {value[:8]}")
        _keep_owners_home(operations.app.world, actor, value)
        said = f"{name} has no home now" if value == "none" else f"{name} now has home {value}"
        return "POST", path + "/home", {"home": value}, said
    if action == "role":
        if value == "owner":
            raise Refused("Only the server's pages can make an owner")
        if value not in ROLES:
            raise Refused("There is no role like that")
        return "POST", path + "/role", {"role": value}, f"{name} is now {'an' if value == 'admin' else 'a'} {value}"
    said = {"kick": "was sent out", "ban": "is banned", "unban": "may come back"}[action]
    return "POST", f"{path}/{action}", {}, f"{name} {said}"
