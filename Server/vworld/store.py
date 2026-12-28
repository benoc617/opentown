"""Everything a world keeps: world.json (members, invites, bans, settings) and one file per character."""
import hashlib
import io
import ipaddress
import json
import os
import re
import secrets
import tarfile
import time

SCHEMA = 1
HOMES = 4
ROLES = ("owner", "admin", "member", "guest")
# Letters and digits that can't be mistaken for each other when typed from a message.
ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
ID = re.compile(r"[0-9a-f]{32}\Z")
BACKUP = re.compile(r"(characters/[0-9a-f]{32}\.json|world\.json|tls/(cert|key)\.pem)\Z")
MAX_SAVE = 32768

SETTINGS = {
    "access": ("invite", "invite", "open"),
    "characters": ("world", "world", "import", "bring"),
    "max_players": (HOMES, range(1, HOMES + 1)),
    "walkers": (60, range(0, 201)),
    "drivers": (14, range(0, 25)),
    "map": ("default", "default"),
}


class Refused(Exception):
    """Something that can't be done, worded for whoever asked."""


def digest(secret):
    return hashlib.sha256(secret.encode("utf-8")).hexdigest()


def tidy_code(code):
    return "".join(letter for letter in code.upper() if letter.isalnum())


def clean_name(name):
    return "".join(letter for letter in str(name) if letter.isprintable()).strip()[:24]


def write_atomically(path, data):
    """Beside the old file and swapped in, so a crash can't leave half a file."""
    draft = path + ".new"
    with open(draft, "w", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
        file.write(data)
        file.flush()
        os.fsync(file.fileno())
    os.replace(draft, path)


class World:
    def __init__(self, folder, data):
        self.folder, self.data = folder, data

    @classmethod
    def open(cls, folder, name):
        """Loads the world in a folder, making an empty one the first time."""
        os.makedirs(os.path.join(folder, "characters"), exist_ok=True)
        path = os.path.join(folder, "world.json")
        if not os.path.exists(path):
            world = cls(folder, {
                "schema": SCHEMA, "id": secrets.token_hex(16), "name": name, "created": int(time.time()),
                "settings": {key: rule[0] for key, rule in SETTINGS.items()},
                "members": {}, "invites": {}, "bans": [],
            })
            world.save()
            return world
        with open(path, encoding="utf-8") as file:
            data = json.load(file)
        validate(data)
        return cls(folder, data)

    def save(self):
        write_atomically(os.path.join(self.folder, "world.json"), json.dumps(self.data, indent=1))

    @property
    def settings(self):
        return self.data["settings"]

    @property
    def members(self):
        return self.data["members"]

    def set(self, key, value):
        if key not in SETTINGS:
            raise Refused(f"No such setting: {key}")
        allowed = SETTINGS[key][1:] if isinstance(SETTINGS[key][0], str) else SETTINGS[key][1]
        if isinstance(allowed, range):
            try:
                value = int(value)
            except (TypeError, ValueError):
                raise Refused(f"{key} must be a number") from None
        if value not in allowed:
            raise Refused(f"{value!r} is not allowed for {key}")
        self.settings[key] = value
        self.save()

    # ---- Members and invitations ----

    def member(self, ref):
        """A member by id or by name."""
        if ref in self.members:
            return self.members[ref]
        for member in self.members.values():
            if member["name"].lower() == str(ref).lower():
                return member
        raise Refused(f"No member called {ref}")

    def reserved_homes(self):
        return {m["home"] for m in self.members.values() if m["home"] is not None and not m["banned"]}

    def invite(self, name="", role="member", home=None, uses=1, hours=168, member=None):
        """Returns (code, invite id). With `member`, the code gives that member a new token instead."""
        if member is not None:
            found = self.member(member)
            member, name, role, home, uses = found["id"], found["name"], found["role"], found["home"], 1
        check_role(role)
        check_home(role, home)
        if not 1 <= int(uses) <= 100 or not 0 < float(hours) <= 24 * 90:
            raise Refused("uses must be 1-100 and hours at most 2160")
        code = "".join(secrets.choice(ALPHABET) for _ in range(10))
        number = secrets.token_hex(4)
        self.data["invites"][number] = {
            "hash": digest(code), "name": clean_name(name), "role": role, "home": home, "member": member,
            "uses": int(uses), "expires": int(time.time() + float(hours) * 3600),
        }
        self.save()
        return f"{code[:5]}-{code[5:]}", number

    def find_invite(self, code):
        wanted, now = digest(tidy_code(code)), time.time()
        for number, invite in self.data["invites"].items():
            if secrets.compare_digest(invite["hash"], wanted) and invite["expires"] > now and invite["uses"] > 0:
                return number
        return None

    def invitee(self, number, player_name):
        """Who redeeming an invite would make, without changing anything."""
        invite = self.data["invites"][number]
        if invite["member"]:
            return dict(self.members[invite["member"]])
        taken = {m["name"].lower() for m in self.members.values()}
        # A shared invite is for several people, so each goes by their own name.
        wanted = clean_name((invite["name"] if invite["uses"] == 1 else "") or player_name) or "Newcomer"
        name, count = wanted, 1
        while name.lower() in taken:
            count += 1
            name = f"{wanted} {count}"
        return {"id": secrets.token_hex(16), "name": name, "role": invite["role"], "home": invite["home"],
                "banned": False, "created": int(time.time()), "last_seen": 0, "token": ""}

    def redeem(self, number, member):
        """Spends one use of an invite, stores the member, and returns their new token."""
        invite = self.data["invites"].get(number)
        if invite is None:
            raise Refused("That invite was withdrawn")
        token = secrets.token_urlsafe(32)
        member = dict(self.members.get(member["id"], member), token=digest(token))
        self.members[member["id"]] = member
        invite["uses"] -= 1
        if invite["uses"] <= 0:
            del self.data["invites"][number]
        self.save()
        return token

    def authenticate(self, player_id, token):
        member = self.members.get(player_id)
        if member is None or not member["token"] or not secrets.compare_digest(member["token"], digest(token)):
            return None
        return member

    def revoke(self, number):
        if self.data["invites"].pop(number, None) is None:
            raise Refused("No such invite")
        self.save()

    def set_role(self, ref, role):
        member = self.member(ref)
        check_role(role)
        if role != "owner":
            self.keep_an_owner(member)
        member["role"] = role
        if role == "guest":
            member["home"] = None
        self.save()
        return member

    def set_home(self, ref, home):
        member = self.member(ref)
        check_home(member["role"], home)
        member["home"] = home
        self.save()
        return member

    def set_banned(self, ref, banned):
        member = self.member(ref)
        if banned:
            self.keep_an_owner(member)
        member["banned"] = banned
        self.save()
        return member

    def remove(self, ref):
        member = self.member(ref)
        self.keep_an_owner(member)
        del self.members[member["id"]]
        invites = self.data["invites"]
        for number in [n for n, invite in invites.items() if invite["member"] == member["id"]]:
            del invites[number]
        path = self._character(member["id"])
        if os.path.exists(path):
            os.remove(path)
        self.save()
        return member

    def keep_an_owner(self, member):
        owners = [m for m in self.members.values() if m["role"] == "owner" and not m["banned"]]
        if owners == [member]:
            raise Refused("That is the only owner; make another one first")

    def ban_address(self, address, banned=True):
        try:
            network = str(ipaddress.ip_network(address, strict=False))
        except ValueError:
            raise Refused(f"{address} is not an IP address or range") from None
        bans = set(self.data["bans"])
        (bans.add if banned else bans.discard)(network)
        self.data["bans"] = sorted(bans)
        self.save()

    def address_banned(self, address):
        try:
            ip = ipaddress.ip_address(address)
        except ValueError:
            return False
        ip = getattr(ip, "ipv4_mapped", None) or ip
        return any(ip in ipaddress.ip_network(network) for network in self.data["bans"])

    # ---- Characters ----

    def _character(self, player_id):
        if not ID.match(player_id):
            raise Refused("Bad player id")
        return os.path.join(self.folder, "characters", player_id + ".json")

    def character(self, player_id):
        """The saved record as JSON text, or empty for a newcomer."""
        try:
            with open(self._character(player_id), encoding="utf-8") as file:
                return file.read()
        except FileNotFoundError:
            return ""

    def keep_character(self, player_id, record):
        """Stores what the game says a member's character is now."""
        save = parse_save(record)
        if save is None:
            raise Refused("The game sent a character that can't be read")
        save["Id"] = player_id
        look, member = save.get("Look"), self.members.get(player_id)
        # The game calls a newcomer "Player 2"; the world knows their name.
        if member and isinstance(look, dict) and re.match(r"Player \d+\Z", str(look.get("Name", ""))):
            look["Name"] = member["name"]
        write_atomically(self._character(player_id), json.dumps(save))

    # ---- Backups ----

    def backup(self):
        folder = os.path.join(self.folder, "backups")
        os.makedirs(folder, exist_ok=True)
        name = time.strftime("%Y%m%d-%H%M%S", time.gmtime()) + f"-{secrets.token_hex(2)}.tar.gz"
        buffer = io.BytesIO()
        with tarfile.open(fileobj=buffer, mode="w:gz") as archive:
            for part in ("world.json", "characters", "tls"):
                path = os.path.join(self.folder, part)
                if os.path.exists(path):
                    archive.add(path, arcname=part, filter=lambda info: info if info.isdir() or BACKUP.match(info.name) else None)
        with open(os.path.join(folder, name), "wb", opener=lambda p, f: os.open(p, f, 0o600)) as file:
            file.write(buffer.getvalue())
        return name

    def backups(self):
        folder = os.path.join(self.folder, "backups")
        return sorted(n for n in os.listdir(folder) if n.endswith(".tar.gz")) if os.path.isdir(folder) else []

    def restore(self, name):
        """Puts members and characters back as a backup had them. Nobody may be playing."""
        if name not in self.backups():
            raise Refused(f"No backup called {name}")
        files = {}
        with tarfile.open(os.path.join(self.folder, "backups", name), "r:gz") as archive:
            for info in archive:
                if info.isfile() and BACKUP.match(info.name):
                    files[info.name] = archive.extractfile(info).read().decode("utf-8")
        if "world.json" not in files:
            raise Refused("That backup has no world.json")
        data = json.loads(files["world.json"])
        validate(data)
        characters = os.path.join(self.folder, "characters")
        for old in os.listdir(characters):
            os.remove(os.path.join(characters, old))
        for path, content in files.items():
            target = os.path.join(self.folder, *path.split("/"))
            os.makedirs(os.path.dirname(target), exist_ok=True)
            write_atomically(target, content)
        self.data = data


def parse_save(record):
    """A character record as a dict, or None if it isn't a plausible one."""
    if len(record) > MAX_SAVE:
        return None
    try:
        save = json.loads(record)
    except (ValueError, RecursionError):
        return None
    if not isinstance(save, dict):
        return None
    look = save.get("Look")
    if isinstance(look, dict) and "Name" in look:
        look["Name"] = clean_name(look["Name"])
    return save


def check_role(role):
    if role not in ROLES:
        raise Refused(f"Role must be one of {', '.join(ROLES)}")


def check_home(role, home):
    if home is None:
        return
    if role == "guest":
        raise Refused("Guests can't be given a home")
    if type(home) is not int or not 0 <= home < HOMES:
        raise Refused(f"Home must be 1 to {HOMES}")


def validate(data):
    """Refuses a world.json this version can't safely use. Upgrades of older schemas go here."""
    if not isinstance(data, dict) or data.get("schema") != SCHEMA:
        found = data.get("schema") if isinstance(data, dict) else None
        raise Refused(f"world.json has schema {found}; this server reads {SCHEMA}")
    for key, kind in (("id", str), ("name", str), ("settings", dict), ("members", dict), ("invites", dict), ("bans", list)):
        if not isinstance(data.get(key), kind):
            raise Refused(f"world.json: {key} is missing or the wrong type")
    for key, rule in SETTINGS.items():
        data["settings"].setdefault(key, rule[0])
    for player_id, member in data["members"].items():
        fields = {"id", "name", "role", "home", "banned", "token"}
        if not ID.match(player_id) or not fields <= set(member) or member["id"] != player_id or member["role"] not in ROLES:
            raise Refused(f"world.json: member {player_id} is malformed")
