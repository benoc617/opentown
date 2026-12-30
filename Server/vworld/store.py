"""Everything a world keeps: world.json (members, invites, requests, bans, settings) and one file per character."""
import hashlib
import io
import ipaddress
import json
import math
import os
import re
import secrets
import tarfile
import time
import unicodedata

from . import tls, wire
from .limits import source
from .log import log

SCHEMA = 1
HOMES = 4
ROLES = ("owner", "admin", "member", "guest")
# Letters and digits that can't be mistaken for each other when typed from a message.
ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
ID = re.compile(r"[0-9a-f]{32}\Z")
# cert.pem and key.pem are how backups from before the combined file hold the certificate.
BACKUP = re.compile(r"(characters/[0-9a-f]{32}\.json|world\.json|tls/(server|cert|key)\.pem)\Z")
MAX_DEVICES = 4
MAX_SAVE = 32768
MAX_NAME = 48
MAX_INVITES = 200
# The id of the claim invite; no other can have it, being hex.
CLAIM = "claim"
MAX_REQUESTS, REQUESTS_PER_ADDRESS, REQUEST_SECONDS = 20, 2, 7 * 86400
BACKUP_NAME = re.compile(r"\d{8}-\d{6}-[0-9a-f]{4}(-auto)?\.tar\.gz\Z")
# Limits on what is read out of an archive, far above anything a real world makes.
MAX_WORLD, MAX_FILES = 8 << 20, 5000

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


# Cyrillic and Greek letters that pass for those of "local world".
CONFUSABLES = str.maketrans("\u0430\u0441\u0435\u043e\u0433\u0501\u051d\u04cf\u03b1\u03bf\u03f2", "aceordwlaoc")
# Letters and symbols that draw nothing.
FILLERS = "\u115f\u1160\u2800"


def reserved(name):
    """True for the name the game shows for a player's own town, which no world may take."""
    plain = unicodedata.normalize("NFKC", str(name).casefold().translate(CONFUSABLES))
    # Decomposed, so that accents are marks and can be dropped with the rest of the unseen.
    plain = unicodedata.normalize("NFKD", plain.casefold()).translate(CONFUSABLES)
    seen = (c for c in plain if c.isspace() or (unicodedata.category(c)[0] != "M" and c not in FILLERS
                                                and unicodedata.category(c) not in ("Cc", "Cf", "Cn")))
    return " ".join("".join(seen).split()) == "local world"


def free_name(data):
    """An older file or a backup may hold the reserved name, under which no settings could be saved."""
    if not reserved(data["name"]):
        return False
    log("world_renamed", "warning", was=data["name"], note="The game uses that name for a player's own town")
    data["name"] = "OpenTown world"
    return True


def clean_name(name, longest=24):
    return "".join(letter for letter in str(name) if letter.isprintable()).strip()[:longest]


def write_atomically(path, data):
    """Beside the old file and swapped in, so a crash can't leave half a file."""
    draft = path + ".new"
    with open(draft, "w", encoding="utf-8", opener=lambda p, f: os.open(p, f, 0o600)) as file:
        file.write(data)
        file.flush()
        os.fsync(file.fileno())
    os.replace(draft, path)
    # The rename itself is only on disk once the folder is.
    folder = os.open(os.path.dirname(path) or ".", os.O_RDONLY)
    try:
        os.fsync(folder)
    finally:
        os.close(folder)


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
                "members": {}, "invites": {}, "bans": [], "requests": {}, "game_center_bans": {},
            })
            world.save()
            return world
        with open(path, encoding="utf-8") as file:
            data = json.load(file)
        validate(data)
        world = cls(folder, data)
        if free_name(data):
            world.save()
        return world

    def save(self):
        write_atomically(os.path.join(self.folder, "world.json"), json.dumps(self.data, indent=1))

    @property
    def settings(self):
        return self.data["settings"]

    @property
    def members(self):
        return self.data["members"]

    def set(self, key, value):
        self.configure({key: value})

    def configure(self, changes):
        """Changes settings and the world's name together: all of them, or none."""
        settings, name = {}, self.data["name"]
        for key, value in changes.items():
            if key == "name":
                name = clean_name(value, MAX_NAME)
                if not name:
                    raise Refused("The world needs a name")
                # Both, as cleaning removes the odd spaces that would have shown it.
                if reserved(name) or reserved(value):
                    raise Refused("That is what the game calls a player's own town; choose another name")
            else:
                settings[key] = setting(key, value)
        self.settings.update(settings)
        self.data["name"] = name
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
        """Returns (code, invite id). With `member`, the code adds a device to that member instead."""
        if member is not None:
            found = self.member(member)
            member, name, role, home, uses = found["id"], found["name"], found["role"], found["home"], 1
        check_role(role)
        check_home(role, home)
        if not 1 <= int(uses) <= 100 or not 0 < float(hours) <= 24 * 90:
            raise Refused("uses must be 1-100 and hours at most 2160")
        self.prune_invites()
        invites = self.data["invites"]
        if len(invites) >= MAX_INVITES:
            raise Refused("Too many unused invites; revoke some first")
        code = "".join(secrets.choice(ALPHABET) for _ in range(10))
        number = secrets.token_hex(4)
        self.data["invites"][number] = {
            "hash": digest(code), "name": clean_name(name), "role": role, "home": home, "member": member,
            "uses": int(uses), "expires": int(time.time() + float(hours) * 3600),
        }
        self.save()
        return f"{code[:5]}-{code[5:]}", number

    def prune_invites(self):
        invites = self.data["invites"]
        for number in [n for n, invite in invites.items() if invite["expires"] <= time.time()]:
            del invites[number]

    def find_invite(self, code):
        wanted, now = digest(tidy_code(code)), time.time()
        for number, invite in self.data["invites"].items():
            if secrets.compare_digest(invite["hash"], wanted) and invite["expires"] > now and invite["uses"] > 0:
                return number
        claim = self.data.get("claim")
        return CLAIM if claim and secrets.compare_digest(claim["hash"], wanted) else None

    def _invite(self, number):
        return self.data.get("claim") if number == CLAIM else self.data["invites"].get(number)

    def invite_for(self, number):
        """The member an invite adds a device to, if it is that kind."""
        return (self._invite(number) or {}).get("member")

    def uses_left(self, number):
        return (self._invite(number) or {}).get("uses", 0)

    # ---- The owner's first way in: an invite that never expires, kept apart from those admins make ----

    def has_owner(self):
        return any(m["role"] == "owner" for m in self.members.values())

    def claim_invite(self):
        """A new code for the owner to be, in place of any before."""
        code = "".join(secrets.choice(ALPHABET) for _ in range(10))
        self.data["claim"] = {"hash": digest(code), "name": "", "role": "owner", "home": None, "member": None, "uses": 1}
        self.save()
        return f"{code[:5]}-{code[5:]}"

    def drop_claim(self):
        if self.data.pop("claim", None):
            self.save()

    def invitee(self, number, player_name):
        """Who redeeming an invite would make, without changing anything."""
        invite = self._invite(number)
        if invite["member"]:
            return dict(self.members[invite["member"]])
        # A shared invite is for several people, so each goes by their own name.
        wanted = (invite["name"] if invite["uses"] == 1 else "") or player_name
        return self._newcomer(wanted, invite["role"], invite["home"])

    def _newcomer(self, wanted, role, home):
        """A member not yet stored, under a name nobody has for now."""
        wanted = clean_name(wanted) or "Newcomer"
        return {"id": secrets.token_hex(16), "name": self._unused(wanted), "wanted": wanted, "role": role, "home": home,
                "banned": False, "created": int(time.time()), "last_seen": 0, "tokens": []}

    def _unused(self, wanted):
        taken = {m["name"].lower() for m in self.members.values()}
        name, count = wanted, 1
        while name.lower() in taken:
            count += 1
            name = f"{wanted} {count}"
        return name

    def redeem(self, number, member, game_center=""):
        """Spends one use of an invite, stores the member and returns a token for the device that spent it."""
        invite = self._invite(number)
        if invite is None:
            raise Refused(wire.INVITE_WITHDRAWN)
        holder = self.game_center_member(game_center) if game_center else None
        if holder and holder["id"] != member["id"]:
            raise Refused("You are already a member; join again")
        token = secrets.token_urlsafe(32)
        stored = self.members.get(member["id"])
        if stored is None:
            # The name is settled here: someone else may have taken it since this one began to join.
            stored = dict(member, name=self._unused(member.get("wanted", member["name"])))
        stored = dict(stored, tokens=[*stored["tokens"], digest(token)][-MAX_DEVICES:])
        stored.pop("wanted", None)
        if game_center:
            # A link already made stays, or a code used on someone else's device would take it over.
            if not stored.get("game_center"):
                stored["game_center"] = game_center
            waiting = self.data["requests"]
            for asked in [n for n, r in waiting.items() if r["game_center"] == game_center]:
                del waiting[asked]
        self.members[stored["id"]] = stored
        invite["uses"] -= 1
        if invite["uses"] <= 0:
            if number == CLAIM:
                del self.data["claim"]
            else:
                del self.data["invites"][number]
        self.save()
        return token

    def authenticate(self, player_id, token):
        member = self.members.get(player_id)
        if member is None:
            return None
        wanted = digest(token)
        return member if any([secrets.compare_digest(kept, wanted) for kept in member["tokens"]]) else None

    def unlink(self, ref):
        member = self.member(ref)
        if not member.pop("game_center", ""):
            raise Refused(f"{member['name']} has no Game Center sign-in")
        self.save()
        return member

    def sign_out(self, ref):
        member = self.member(ref)
        member["tokens"] = []
        self.save()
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

    # ---- Game Center: who may sign in, and who is asking to ----

    def game_center_member(self, game_center):
        return next((m for m in self.members.values() if m.get("game_center") == game_center), None)

    def requests(self):
        """Who is waiting, oldest first."""
        waiting = self.data["requests"]
        for number in [n for n, r in waiting.items() if r["when"] + REQUEST_SECONDS <= time.time()]:
            del waiting[number]
        return sorted(({"id": n, **r} for n, r in waiting.items()), key=lambda r: r["when"])

    def request(self, number):
        for waiting in self.requests():
            if waiting["id"] == number:
                return waiting
        raise Refused("No such request")

    def ask(self, game_center, name, address):
        """Records a request to join. False if that player is already waiting."""
        waiting = self.requests()
        if any(r["game_center"] == game_center for r in waiting):
            return False
        here = sum(source(r["address"]) == source(address) for r in waiting)
        if len(waiting) >= MAX_REQUESTS or here >= REQUESTS_PER_ADDRESS:
            raise Refused("Too many people are waiting to join. Try later")
        self.data["requests"][secrets.token_hex(4)] = {
            "game_center": game_center, "name": clean_name(name) or "Newcomer", "address": address, "when": int(time.time())}
        self.save()
        return True

    def approve(self, number, role="member", home=None):
        waiting = self.request(number)
        check_role(role)
        check_home(role, home)
        member = dict(self._newcomer(waiting["name"], role, home), game_center=waiting["game_center"])
        del member["wanted"]
        self.members[member["id"]] = member
        del self.data["requests"][number]
        self.save()
        return member

    def decline(self, number, block=False):
        waiting = self.request(number)
        if block:
            self.data["game_center_bans"][waiting["game_center"]] = waiting["name"]
        del self.data["requests"][number]
        self.save()
        return waiting

    def link(self, ref, number):
        """Lets an existing member sign in with the Game Center id that asked."""
        member, waiting = self.member(ref), self.request(number)
        member["game_center"] = waiting["game_center"]
        del self.data["requests"][number]
        self.save()
        return member

    def game_center_banned(self, game_center):
        return game_center in self.data["game_center_bans"]

    def unblock(self, game_center):
        if self.data["game_center_bans"].pop(game_center, None) is None:
            raise Refused("That Game Center player isn't blocked")
        self.save()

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
        write_atomically(self._character(player_id), json.dumps(save, allow_nan=False))

    def size(self):
        """Bytes the world takes on disk."""
        total = 0
        for folder, _, files in os.walk(self.folder):
            for name in files:
                try:
                    total += os.path.getsize(os.path.join(folder, name))
                except OSError:
                    pass
        return total

    # ---- Backups ----

    def backup(self, automatic=False):
        folder = os.path.join(self.folder, "backups")
        os.makedirs(folder, mode=0o700, exist_ok=True)
        name = time.strftime("%Y%m%d-%H%M%S", time.gmtime()) + f"-{secrets.token_hex(2)}{'-auto' if automatic else ''}.tar.gz"
        buffer = io.BytesIO()
        with tarfile.open(fileobj=buffer, mode="w:gz") as archive:
            for part in ("world.json", "characters", "tls"):
                path = os.path.join(self.folder, part)
                if os.path.exists(path):
                    archive.add(path, arcname=part, filter=lambda info: info if info.isdir() or BACKUP.match(info.name) else None)
        # Renamed into place, so a copier never picks up half an archive.
        draft = os.path.join(folder, name + ".new")
        with open(draft, "wb", opener=lambda p, f: os.open(p, f, 0o600)) as file:
            file.write(buffer.getvalue())
        os.replace(draft, os.path.join(folder, name))
        return name

    def backups(self):
        """Oldest first."""
        folder = os.path.join(self.folder, "backups")
        return sorted(n for n in os.listdir(folder) if BACKUP_NAME.match(n)) if os.path.isdir(folder) else []

    def backup_path(self, name):
        if name not in self.backups():
            raise Refused(f"No backup called {name}")
        return os.path.join(self.folder, "backups", name)

    def changed_since_backup(self):
        """Whether anything a backup holds differs from the newest one."""
        names = self.backups()
        if not names:
            return True
        now, kept = {}, {}
        for part in ("world.json", "characters", "tls"):
            top = os.path.join(self.folder, part)
            found = [top] if os.path.isfile(top) else [os.path.join(top, n) for n in os.listdir(top)] if os.path.isdir(top) else []
            for path in found:
                name = os.path.relpath(path, self.folder).replace(os.sep, "/")
                if BACKUP.match(name):
                    with open(path, "rb") as file:
                        now[name] = file.read()
        try:
            newest = max((self.backup_path(n) for n in names), key=os.path.getmtime)
            with tarfile.open(newest, "r:gz") as archive:
                for info in archive:
                    if info.isfile() and info.size <= MAX_WORLD:
                        kept[info.name] = archive.extractfile(info).read()
        except (tarfile.TarError, EOFError):
            return True
        return now != kept

    def prune_backups(self, keep):
        """Drops the oldest automatic backups. Ones made by hand are never touched."""
        for name in [n for n in self.backups() if n.endswith("-auto.tar.gz")][:-keep]:
            os.remove(self.backup_path(name))

    def restore(self, name):
        """Puts members and characters back as a backup had them, and returns a backup of how they were.

        Nobody may be playing."""
        path, files = self.backup_path(name), {}
        try:
            with tarfile.open(path, "r:gz") as archive:
                for info in archive:
                    if not (info.isfile() and BACKUP.match(info.name)):
                        continue
                    if info.size > MAX_WORLD or len(files) >= MAX_FILES:
                        raise Refused("That backup is larger than any world")
                    files[info.name] = archive.extractfile(info).read().decode("utf-8")
            if "world.json" not in files:
                raise Refused("That backup has no world.json")
            data = json.loads(files["world.json"])
        except (tarfile.TarError, EOFError, ValueError) as problem:
            raise Refused(f"That backup can't be read: {problem}") from None
        validate(data)
        safety = self.backup(automatic=True)
        parts = [files.pop(f"tls/{name}.pem", None) for name in ("server", "cert", "key")]
        combined, cert, key = parts
        if combined is None and cert and key:
            combined = tls.combine(cert, key)
        for part, content in files.items():
            target = os.path.join(self.folder, *part.split("/"))
            os.makedirs(os.path.dirname(target), exist_ok=True)
            write_atomically(target, content)
        # A certificate without its key would stop the server starting, so that one is left as it is.
        if combined is not None:
            tls.replace(self.folder, combined)
        characters = os.path.join(self.folder, "characters")
        for old in os.listdir(characters):
            if f"characters/{old}" not in files:
                os.remove(os.path.join(characters, old))
        self.data = data
        if free_name(data):
            self.save()
        return safety


def _no_constant(name):
    raise ValueError(name)


def _finite(text):
    number = float(text)
    if not math.isfinite(number):
        raise ValueError(text)
    return number


def _whole(text):
    number = int(text)
    if not -1 << 63 <= number < 1 << 63:
        raise ValueError(text)
    return number


def setting(key, value):
    """The value a setting would take, or a refusal."""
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
    return value


def parse_save(record):
    """A character record as a dict, or None if it isn't a plausible one."""
    if len(record) > MAX_SAVE:
        return None
    try:
        # NaN, Infinity and numbers too big to hold are not things the game could read back.
        save = json.loads(record, parse_constant=_no_constant, parse_float=_finite, parse_int=_whole)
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
    # Worlds made before Game Center have neither.
    if isinstance(data, dict):
        data.setdefault("requests", {})
        data.setdefault("game_center_bans", {})
    for key, kind in (("id", str), ("name", str), ("settings", dict), ("members", dict), ("invites", dict), ("bans", list),
                      ("requests", dict), ("game_center_bans", dict)):
        if not isinstance(data.get(key), kind):
            raise Refused(f"world.json: {key} is missing or the wrong type")
    for key, rule in SETTINGS.items():
        data["settings"][key] = setting(key, data["settings"].setdefault(key, rule[0]))
    for player_id, member in data["members"].items():
        fields = {"id", "name", "role", "home", "banned", "tokens"}
        # Worlds made before a member could have several devices hold one token.
        if isinstance(member, dict) and "token" in member:
            old = member.pop("token")
            member.setdefault("tokens", [old] if old else [])
        if (not ID.match(player_id) or not isinstance(member, dict) or not fields <= set(member) or member["id"] != player_id
                or not isinstance(member["tokens"], list) or not all(isinstance(token, str) for token in member["tokens"])
                or member["role"] not in ROLES or not isinstance(member["name"], str) or member["home"] not in (None, *range(HOMES))
                or not isinstance(member.get("game_center", ""), str)):
            raise Refused(f"world.json: member {player_id} is malformed")
    fields = {"hash", "name", "role", "home", "member", "uses"}
    for number, invite in data["invites"].items():
        if not isinstance(invite, dict) or not fields | {"expires"} <= set(invite):
            raise Refused(f"world.json: invite {number} is malformed")
    if "claim" in data and not (isinstance(data["claim"], dict) and fields <= set(data["claim"])):
        raise Refused("world.json: claim is malformed")
    for number, waiting in data["requests"].items():
        fields = {"game_center": str, "name": str, "address": str, "when": int}
        if not isinstance(waiting, dict) or not all(isinstance(waiting.get(k), kind) for k, kind in fields.items()):
            raise Refused(f"world.json: request {number} is malformed")
    if not all(isinstance(name, str) for name in data["game_center_bans"].values()):
        raise Refused("world.json: Game Center bans are malformed")
    try:
        for network in data["bans"]:
            ipaddress.ip_network(network)
    except (ValueError, TypeError):
        raise Refused("world.json: bans are malformed") from None
