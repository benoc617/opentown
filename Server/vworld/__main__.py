"""`python -m vworld serve` runs a world; every other command asks a running one."""
import argparse
import asyncio
import json
import os
import sys
import urllib.error
import urllib.request

from . import config
from .app import admin_token, serve
from .log import LEVELS
from .store import ROLES, SETTINGS, Refused


def parser():
    top = argparse.ArgumentParser(prog="vworld", description="OpenTown virtual world server")
    top.add_argument("--config", help="server settings file (or VWORLD_CONFIG)")
    commands = top.add_subparsers(dest="command", required=True)

    def add(name, help, *arguments):
        command = commands.add_parser(name, help=help)
        for flags, options in arguments:
            command.add_argument(*flags, **options)

    def arg(*flags, **options):
        return flags, options

    player = arg("player", help="member name or id")
    add("serve", "run the world")
    add("health", "check the running server", arg("--ready", action="store_true", help="also require the game to be up"))
    add("status", "who is playing and how the game is doing")
    add("members", "everyone who belongs to the world")
    add("requests", "who is asking to join with Game Center")
    add("approve", "let someone who asked join", arg("request"), arg("--role", choices=ROLES, default="member"),
        arg("--home", type=int, help="1 to 4"))
    add("decline", "turn a request down", arg("request"), arg("--block", action="store_true", help="and stop them asking again"))
    add("link", "let an existing member sign in with the Game Center id of a request", player, arg("request"))
    add("unblock", "let a blocked Game Center player ask again", arg("game_center", help="as `status` lists it"))
    add("invite", "make an invite code", arg("name", nargs="?", default=""), arg("--role", choices=ROLES, default="member"),
        arg("--home", type=int, help="1 to 4"), arg("--uses", type=int, default=1), arg("--hours", type=float, default=168),
        arg("--for", dest="member", help="give this existing member a code for another device"))
    add("claim", "print the link that makes its first user the owner, while there is none")
    add("world-link", "print the world's link with no invite, for Game Center players to ask to join with")
    add("invites", "invite codes not yet used up")
    add("revoke", "cancel an invite", arg("invite"))
    add("role", "change a member's role", player, arg("role", choices=ROLES))
    add("home", "assign a home, or `none`", player, arg("home"))
    add("kick", "disconnect a player", player, arg("--reason", default=""))
    add("ban", "ban a member", player)
    add("unban", "lift a member's ban", player)
    add("unlink", "forget a member's Game Center sign-in", player)
    add("signout", "cancel a member's device tokens and disconnect them", player)
    add("ban-address", "ban an IP address or range", arg("address"))
    add("unban-address", "lift an address ban", arg("address"))
    add("remove", "delete a member and their character", player, arg("--yes", action="store_true", help="confirm"))
    add("set", "change a world setting", arg("setting", choices=["name", *SETTINGS]), arg("value"))
    add("save", "write members and settings now")
    add("backup", "make a backup in the data folder")
    add("backups", "list backups")
    add("restore", "put a backup back", arg("backup"), arg("--yes", action="store_true", help="confirm"))
    add("restart-game", "restart the game process")
    add("rotate-certificate", "replace the TLS certificate; every player needs a new link", arg("--yes", action="store_true", help="confirm"))
    add("logs", "recent log lines", arg("--level", choices=LEVELS, default="info"))
    add("audit", "who did what")
    add("shutdown", "stop the server")
    return top


def request(args):
    """The HTTP call each command stands for."""
    name = args.command
    if name in ("approve", "decline"):
        body = {k: v for k, v in vars(args).items() if k in ("role", "home", "block")}
        return "POST", f"/v1/requests/{quote(args.request)}/{name}", body
    if name == "link":
        return "POST", f"/v1/members/{quote(args.player)}/link", {"request": args.request}
    if name == "unblock":
        return "DELETE", "/v1/blocks", {"game_center": args.game_center}
    if name in ("status", "members", "invites", "requests", "backups", "audit", "world-link"):
        return "GET", f"/v1/{name}", None
    if name == "invite":
        return "POST", "/v1/invites", {k: getattr(args, k) for k in ("name", "role", "home", "uses", "hours", "member")}
    if name == "revoke":
        return "DELETE", f"/v1/invites/{quote(args.invite)}", None
    if name in ("role", "home", "kick", "ban", "unban", "unlink", "signout"):
        body = {k: v for k, v in vars(args).items() if k in ("role", "home", "reason")}
        return "POST", f"/v1/members/{quote(args.player)}/{name}", body
    if name == "remove":
        return "DELETE", f"/v1/members/{quote(args.player)}", None
    if name in ("ban-address", "unban-address"):
        return "POST" if name == "ban-address" else "DELETE", "/v1/bans", {"address": args.address}
    if name == "set":
        return "POST", "/v1/settings", {args.setting: args.value}
    if name == "backup":
        return "POST", "/v1/backups", {}
    if name == "logs":
        return "GET", f"/v1/logs?level={args.level}", None
    if name == "restore":
        return "POST", "/v1/restore", {"backup": args.backup}
    return "POST", f"/v1/{name}", {}


def running_token(settings):
    """The token the running server is using."""
    try:
        with open(os.path.join(settings["run_dir"], "admin.token"), encoding="utf-8") as file:
            return file.read()
    except (FileNotFoundError, PermissionError):
        # `ecs execute-command` runs as root, which without capabilities can't read another user's file.
        return admin_token(settings["data_dir"], create=False)


def quote(value):
    return urllib.request.quote(value, safe="")


def call(url, method, body, token):
    data = None if body is None else json.dumps(body).encode()
    asked = urllib.request.Request(url, data=data, method=method, headers={"Authorization": f"Bearer {token}"})
    # Never through a proxy from the environment: the token would go with it.
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    try:
        with opener.open(asked, timeout=60) as reply:
            return reply.status, json.load(reply)
    except urllib.error.HTTPError as problem:
        return problem.code, json.load(problem)


def main(argv=None):
    args = parser().parse_args(argv)
    try:
        settings = config.load(args.config)
        if args.command == "serve":
            asyncio.run(serve(settings))
            return 0
        if args.command == "health":
            url = f"http://127.0.0.1:{settings['health']['port']}/{'readyz' if args.ready else 'healthz'}"
            code, reply = call(url, "GET", None, "")
        else:
            if args.command in ("remove", "restore", "rotate-certificate") and not args.yes:
                print(f"`{args.command}` can't simply be undone; add --yes to confirm", file=sys.stderr)
                return 2
            admin = settings["admin"]
            host = "127.0.0.1" if admin["host"] == "0.0.0.0" else admin["host"]
            method, path, body = request(args)
            code, reply = call(f"http://{host}:{admin['port']}{path}", method, body, running_token(settings))
    except (config.ConfigError, Refused) as problem:
        print(problem, file=sys.stderr)
        return 2
    except (urllib.error.URLError, OSError) as problem:
        print(f"Can't reach the server: {problem}", file=sys.stderr)
        return 1
    print(json.dumps(reply, indent=2))
    return 0 if code == 200 else 1


if __name__ == "__main__":
    sys.exit(main())
