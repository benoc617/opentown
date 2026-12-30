"""What each management page shows."""
import time
from urllib.parse import parse_qs

from ..log import LEVELS, tail
from ..store import ROLES, SETTINGS
from .html import join, tag

PAGES = (("", "Overview"), ("players", "Players"), ("invites", "Invites"), ("settings", "Settings"),
         ("operations", "Operations"), ("logs", "Logs"), ("audit", "Audit"))


def document(title, *body):
    head = tag("head", tag("meta", charset="utf-8"), tag("meta", name="viewport", content="width=device-width, initial-scale=1"),
               tag("title", f"{title} · vworld"), tag("link", rel="stylesheet", href="/ui.css"), tag("script", src="/ui.js", defer=True))
    return "<!doctype html>" + tag("html", head, tag("body", *body), lang="en")


def message(title, text):
    return document(title, tag("main", tag("h1", title), tag("p", text), tag("p", tag("a", "Sign in", href="/signin"))))


def hidden(name, value):
    return tag("input", type="hidden", name=name, value=value)


def signin(csrf, error):
    return document("Sign in", tag(
        "main", tag("h1", "OpenTown vworld"), error and tag("p", error, class_="bad"),
        tag("form", hidden("csrf", csrf),
            tag("label", "Admin token", tag("input", type="password", name="token", required=True, autocomplete="current-password")),
            tag("button", "Sign in"), method="post", action="/signin")))


def form(session, action, *children, confirm=None, **attributes):
    """A form that changes something. `confirm` is asked by a script too, where there is one."""
    return tag("form", hidden("csrf", session["csrf"]), *children, method="post", action=action, data_confirm=confirm, **attributes)


def button(session, action, label, confirm=None, **fields):
    return form(session, f"/do/{action}", [hidden(k, v) for k, v in fields.items()], tag("button", label), confirm=confirm, class_="inline")


def field(label, name, value="", **attributes):
    return tag("label", label, tag("input", name=name, value=value, **attributes))


def select(label, name, options, chosen, **attributes):
    """options: (value, shown) pairs."""
    return tag("label", label, tag("select", [tag("option", shown, value=value, selected=str(value) == str(chosen))
                                              for value, shown in options], name=name, **attributes))


def confirm_link(session, member, asked):
    return document("Confirm link", tag(
        "main", tag("h1", "Confirm link"),
        tag("p", f"Let the player asking as {asked['name']} (from {asked['address']}) sign in as the member {member['name']} "
                 f"({member['role']}) with Game Center?"),
        form(session, "/do/link", hidden("id", asked["id"]), hidden("member", member["id"]), hidden("confirm", "yes"),
             tag("button", "Link them")),
        tag("p", tag("a", "Cancel", href="/players"))))


def older(link, name, label):
    """The long form, folded away: only older builds of the game need it."""
    return link and tag("details", tag("summary", "Long link, for older versions of the game"),
                        tag("input", value=link, readonly=True, id=name, aria_label=label),
                        tag("button", "Copy long link", type="button", data_copy=name))


def table(headings, rows):
    if not rows:
        return tag("p", "Nothing yet.", class_="dim")
    return tag("div", tag("table", tag("tr", [tag("th", h) for h in headings]), [tag("tr", [tag("td", c) for c in row]) for row in rows]),
               class_="scroll")


def facts(*pairs):
    return tag("dl", [[tag("dt", name), tag("dd", value)] for name, value in pairs])


def when(seconds):
    return time.strftime("%Y-%m-%d %H:%M UTC", time.gmtime(seconds)) if seconds else "never"


def span(seconds):
    if seconds is None:
        return "not running"
    days, rest = divmod(int(seconds), 86400)
    hours, rest = divmod(rest, 3600)
    return f"{days}d {hours}h" if days else f"{hours}h {rest // 60}m" if hours else f"{rest // 60}m {rest % 60}s"


def megabytes(count):
    return f"{count / 1e6:.1f} MB" if count < 1e9 else f"{count / 1e9:.1f} GB"


HOME_OPTIONS = [("none", "no home"), *((n, f"home {n}") for n in range(1, 5))]


def overview(app, session, status, query):
    game = status["game"]
    state = "ready" if status["ready"] else "not ready"
    if status["stand_in"]:
        state += " (STAND-IN: there is no town)"
    claim = app.operations.claim_links()
    world = app.operations.links()
    return [
        claim and tag("div", tag("h2", "This world has no owner"),
                      tag("p", "Open this link in the game on a device signed in to Game Center to become the owner. "
                               "Anyone who has it can do the same, so keep it private."),
                      tag("input", value=claim["link"], readonly=True, id="claim", aria_label="Owner link"),
                      tag("button", "Copy link", type="button", data_copy="claim"),
                      older(claim.get("long_link"), "claim-long", "Long owner link"), class_="bad box"),
        status["restart_needed"] and tag("p", "Settings have changed: restart the game to apply them.", class_="bad"),
        facts(("World", status["world"]),
              ("Wake URL", status["wake_url"]) if status["wake_url"]
              else ("Public address", status["public_address"] or "not set"),
              *([("Stops when empty", f"after {status['idle_minutes']} minutes")] if status["idle_minutes"] else []),
              ("Invite link", [tag("code", status["link"]),
                               older(status.get("long_link"), "format-long", "Long invite link format")]),
              ("World link (no invite)", [tag("code", world["link"]),
                                          older(world.get("long_link"), "world-long", "Long world link")]),
              ("Game Center sign-in", "on" if status["game_center"] else "off: no game_center.bundle_ids set"),
              ("Waiting to join", tag("a", status["waiting"], href="/players")),
              ("Game", state), ("Running for", span(status["uptime"])), ("Restarts", status["restarts"]),
              ("Protocol version", game["version"] if game else "unknown"),
              ("Players online", f"{len(status['online'])} of {status['settings']['max_players']}"),
              ("Certificate", tag("code", status["fingerprint"]) if status["tls"] else "TLS is OFF"),
              ("Certificate expires", status["certificate_expires"] or "-"),
              ("Last backup", f"{when(status['last_backup'])} ({status['backups']} kept)"),
              ("Disk", f"world {megabytes(status['disk']['world'])}, {megabytes(status['disk']['free'])} free "
                       f"of {megabytes(status['disk']['total'])}")),
    ]


def waiting(app, session):
    """The people asking to join, each with what can be done about them."""
    cards = []
    members = sorted(((m["id"], m["name"]) for m in app.world.members.values()), key=lambda m: m[1].lower())
    for asked in app.world.requests():
        number = asked["id"]
        cards.append(tag(
            "details", tag("summary", tag("strong", asked["name"]), f" asked {when(asked['when'])}"),
            facts(("Address", asked["address"]), ("Name", "as their device gave it; nothing vouches for it")),
            form(session, "/do/approve", hidden("id", number), select("Role", "role", [(r, r) for r in ROLES], "member"),
                 select("Home", "home", HOME_OPTIONS, "none"), tag("button", "Approve")),
            members and form(session, "/do/link", hidden("id", number),
                             select("This is existing member", "member", [("", "choose a member"), *members], "", required=True),
                             tag("button", "Link")),
            button(session, "decline", "Decline", id=number),
            button(session, "block", "Decline and block", id=number, confirm=f"Block {asked['name']}?"), open=True))
    return cards and [tag("h2", "Waiting to join"), cards]


def players(app, session, status, query):
    online = {player["id"]: player for player in status["online"]}
    cards = []
    for person in sorted(app.world.members.values(), key=lambda m: (m["id"] not in online, m["name"].lower())):
        pid, here = person["id"], online.get(person["id"])
        home = "none" if person["home"] is None else person["home"] + 1
        summary = [tag("strong", person["name"]), f" {person['role']}, {'no home' if home == 'none' else f'home {home}'}",
                   here and tag("span", " online", class_="good"), person["banned"] and tag("span", " banned", class_="bad")]
        cards.append(tag("details", tag("summary", summary),
                         facts(("Last seen", "now" if here else when(person.get("last_seen"))),
                               ("Address", here["address"] if here else "-")),
                         here and button(session, "kick", "Kick", id=pid),
                         button(session, "unban", "Unban", id=pid) if person["banned"]
                         else button(session, "ban", "Ban", id=pid, confirm=f"Ban {person['name']}?"),
                         form(session, "/do/role", hidden("id", pid), select("Role", "role", [(r, r) for r in ROLES], person["role"]),
                              tag("button", "Set role")),
                         form(session, "/do/home", hidden("id", pid), select("Home", "home", HOME_OPTIONS, home),
                              tag("button", "Set home")),
                         form(session, "/do/invite", hidden("member", pid), tag("button", "New code for another device")),
                         person["tokens"] and button(session, "signout", "Sign out all devices", id=pid,
                                                     confirm=f"Sign {person['name']} out of every device?"),
                         person.get("game_center") and button(session, "unlink", "Unlink Game Center", id=pid,
                                                              confirm=f"Forget {person['name']}'s Game Center sign-in?"),
                         form(session, "/do/remove", hidden("id", pid),
                              tag("label", tag("input", type="checkbox", name="confirm", value="yes", required=True),
                                  " Delete this member and their character"),
                              tag("button", "Remove", class_="danger"))))
    guests = [[g["name"], g["home"], span(g["seconds"]), g["address"], button(session, "kick", "Kick", id=g["id"])]
              for g in status["online"] if g["id"] not in app.world.members]
    bans = [[address, button(session, "unban-address", "Lift", address=address)] for address in status["bans"]]
    blocked = [[name, tag("code", key), button(session, "unblock", "Lift", game_center=key)]
               for key, name in status["game_center_bans"].items()]
    return [
        waiting(app, session),
        tag("h2", "Members"), cards or tag("p", "Nobody yet. Make an invite.", class_="dim"),
        guests and [tag("h2", "Guests online"), table(("Name", "Home", "Here for", "Address", ""), guests)],
        tag("h2", "Banned addresses"), table(("Address or range", ""), bans),
        form(session, "/do/ban-address", field("Ban an address or range", "address", required=True, placeholder="203.0.113.7"),
             tag("button", "Ban address")),
        blocked and [tag("h2", "Blocked Game Center players"), table(("Name", "Id", ""), blocked)],
    ]


def invites(app, session, status, query):
    app.world.prune_invites()
    rows = [[i["name"] or "(their own name)", i["role"], "none" if i["home"] is None else i["home"] + 1, i["uses"],
             when(i["expires"]), button(session, "revoke", "Revoke", id=number)]
            for number, i in app.world.data["invites"].items()]
    return [
        tag("h2", "New invite"),
        form(session, "/do/invite", field("Name (optional)", "name", maxlength=24),
             select("Role", "role", [(r, r) for r in ROLES], "member"), select("Home", "home", HOME_OPTIONS, "none"),
             field("Uses", "uses", 1, type="number", min=1, max=100),
             field("Expires after (hours)", "hours", 168, type="number", min=1, max=2160), tag("button", "Make invite")),
        tag("h2", "Unused"), table(("Name", "Role", "Home", "Uses left", "Expires", ""), rows),
        tag("p", "Codes are stored only as hashes, so a link can be copied only when it is made. "
                 "Lost one? Revoke it and make another.", class_="dim"),
    ]


def settings(app, session, status, query):
    now = status["settings"]

    def choices(key):
        return [(v, v) for v in SETTINGS[key][1:]] if isinstance(SETTINGS[key][0], str) else [(v, v) for v in SETTINGS[key][1]]

    def number(label, key):
        allowed = SETTINGS[key][1]
        return field(label, key, now[key], type="number", min=allowed.start, max=allowed.stop - 1)

    return [form(
        session, "/do/settings", field("World name", "name", status["world"], required=True, maxlength=48),
        select("Who may join", "access", choices("access"), now["access"]),
        select("Characters: kept by the world, imported once, or brought by the device", "characters", choices("characters"),
               now["characters"]),
        number("Players at once", "max_players"),
        tag("p", "The next three need a game restart.", class_="dim"),
        number("Walkers", "walkers"), number("Drivers", "drivers"), select("Map", "map", choices("map"), now["map"]),
        tag("button", "Save settings"))]


def operations(app, session, status, query):
    names = app.world.backups()[::-1]
    rows = [[name, form(session, "/download", hidden("backup", name), tag("button", "Download"), class_="inline")] for name in names]
    restore = names and form(
        session, "/do/restore", select("Restore", "backup", [(n, n) for n in names], names[0]),
        field("Type RESTORE to confirm. Everyone is disconnected.", "confirm", required=True, autocomplete="off"),
        tag("button", "Restore", class_="danger"))
    return [
        tag("h2", "Game"),
        button(session, "save", "Save now"),
        form(session, "/do/restart-game",
             tag("label", tag("input", type="checkbox", name="confirm", value="yes", required=True), " Disconnect everyone"),
             tag("button", "Restart game")),
        tag("h2", "Backups"), button(session, "backup", "Back up now"),
        table(("File", ""), rows),
        tag("p", "A backup holds the server's private key. Treat it as a password.", class_="dim"),
        restore,
        status["tls"] and [tag("h2", "Certificate"), form(
            session, "/do/rotate-certificate",
            field("Type ROTATE to confirm. Every player needs a new link.", "confirm", required=True, autocomplete="off"),
            tag("button", "Replace certificate", class_="danger"))],
    ]


def logs(app, session, status, query):
    level = parse_qs(query).get("level", ["info"])[0]
    level = level if level in LEVELS else "info"
    rows = []
    for record in tail(level):
        rest = ", ".join(f"{k}={v}" for k, v in record.items() if k not in ("ts", "level", "event"))
        rows.append([record["ts"], tag("span", record["level"], class_=record["level"]), record["event"], rest])
    return [tag("form", select("Level and worse", "level", [(v, v) for v in LEVELS], level), tag("button", "Show"),
                method="get", action="/logs"),
            table(("Time", "Level", "Event", "Details"), rows)]


def audit(app, session, status, query):
    rows = [[e.get("ts"), e.get("who"), e.get("action"),
             ", ".join(f"{k}={v}" for k, v in e.items() if k not in ("ts", "who", "action"))] for e in app.audit.tail()]
    return [table(("Time", "Who", "Did", "Details"), rows)]


RENDER = {"/": overview, "/players": players, "/invites": invites, "/settings": settings, "/operations": operations,
          "/logs": logs, "/audit": audit}


def render(path, query, app, session):
    """The whole document for a page, or None if there is no such page."""
    make = RENDER.get(path)
    if make is None:
        return None
    body = make(app, session, app.operations.status(), query)
    flash, session["flash"] = session["flash"], None
    notice = None
    if flash:
        good, text, link, *long = flash
        notice = tag("div", tag("p", text), link and [
            tag("p", "Send this privately. It is shown only once."),
            tag("input", value=link, readonly=True, id="link", aria_label="Invite link"),
            tag("button", "Copy link", type="button", data_copy="link"),
            older(long and long[0], "long", "Long invite link")], class_="good box" if good else "bad box")
    title = dict((f"/{key}", name) for key, name in PAGES)[path]
    nav = tag("nav", [tag("a", name, href=f"/{key}", aria_current="page" if f"/{key}" == path else None) for key, name in PAGES],
              form(session, "/signout", tag("button", "Sign out"), class_="inline"))
    return document(title, nav, tag("main", tag("h1", title), notice, join([body])))
