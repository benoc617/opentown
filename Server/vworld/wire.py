"""The game's wire format (Assets/Game/Net.cs): int32 length, byte kind, then .NET BinaryWriter fields."""
import asyncio
import math
import struct

HELLO, WELCOME, REFUSE, INPUT, STATE, SAVE, SOUND = 1, 2, 3, 4, 5, 6, 7
# Added for vworld: client to server, server to game, server to client.
ENTER, ADMIT, CREDENTIAL = 8, 9, 10
# Join requests, between the gateway and an owner's or admin's device; never the game.
PENDING, DECIDE = 11, 12
# Running the world from the game, also between the gateway and an owner's or admin's device.
MANAGE, ROSTER, TOLD = 13, 14, 15
# Gateway to someone who has asked to join: known and waiting, stay connected.
WAIT = 16
# The largest Manage; the other messages a device sends once in are far smaller.
MANAGE_BYTES = 512

# The game matches these Refuse texts (Net.cs): changing one needs a protocol version bump.
INVITE_WRONG = "That invite code is wrong, used up or out of date"
INVITE_WITHDRAWN = "That invite was withdrawn"
# The game drops its token on a refusal that begins this way.
DEVICE_UNKNOWN = "This world doesn't know this device"
# Not matched, and must not be mistaken for one that is: the invite is still good.
INVITE_BUSY = "Someone is using that code right now; try again"

NO_CREDENTIAL, TOKEN, INVITE, GAME_CENTER = 0, 1, 2, 3
LARGEST = 4 << 20
# Ten floats, two bytes of buttons and the device: an Input with nothing held.
INPUT_FLOATS = 10
NEUTRAL_INPUT = bytes(INPUT_FLOATS * 4) + bytes(2) + bytes(1)


class BadMessage(Exception):
    pass


def text(value):
    data = value.encode("utf-8")
    length, prefix = len(data), bytearray()
    while length >= 0x80:
        prefix.append(length & 0x7F | 0x80)
        length >>= 7
    prefix.append(length)
    return bytes(prefix) + data


def frame(kind, body=b""):
    return struct.pack("<iB", len(body) + 1, kind) + body


class Reader:
    def __init__(self, data):
        self.data, self.at = data, 0

    def take(self, count):
        if count < 0 or self.at + count > len(self.data):
            raise BadMessage("message ends early")
        piece = self.data[self.at:self.at + count]
        self.at += count
        return piece

    def unpack(self, layout):
        return struct.unpack("<" + layout, self.take(struct.calcsize("<" + layout)))

    def int32(self):
        return self.unpack("i")[0]

    def byte(self):
        return self.take(1)[0]

    def sbyte(self):
        return self.unpack("b")[0]

    def text(self, longest=LARGEST):
        length = 0
        for shift in range(0, 35, 7):
            piece = self.byte()
            length |= (piece & 0x7F) << shift
            if piece < 0x80:
                break
        else:
            raise BadMessage("string length too long")
        if length > longest:
            raise BadMessage("string too long")
        try:
            return self.take(length).decode("utf-8")
        except UnicodeDecodeError as problem:
            raise BadMessage("string is not UTF-8") from problem


async def read_frame(stream, largest=LARGEST):
    """The next (kind, body), or None when the other end has closed."""
    try:
        length = struct.unpack("<i", await stream.readexactly(4))[0]
        if not 1 <= length <= largest:
            raise BadMessage("bad message length")
        data = await stream.readexactly(length)
    except (asyncio.IncompleteReadError, ConnectionError, OSError):
        return None
    return data[0], data[1:]


def check_input(body):
    """Input the game can safely read: the right size and no NaN or infinity to poison its physics."""
    reader = Reader(body)
    floats = list(reader.unpack(f"{INPUT_FLOATS}f"))
    held = reader.unpack("H")[0]
    if held & 1 << 11:
        floats += reader.unpack("3f")
    if held & 1 << 12:
        reader.take(2)
    reader.byte()
    if reader.at != len(body) or not all(math.isfinite(value) for value in floats):
        raise BadMessage("bad input")


def enter(version, map_hash, credential, player_id, secret, name, save):
    return frame(ENTER, struct.pack("<i", version) + text(map_hash) + bytes([credential])
                 + text(player_id) + text(secret) + text(name) + text(save))


def read_enter(body):
    reader = Reader(body)
    message = dict(version=reader.int32(), map_hash=reader.text(128), credential=reader.byte())
    # Game Center's proof is a URL, a salt and a signature.
    longest = 2048 if message["credential"] == GAME_CENTER else 128
    message.update(player_id=reader.text(64), secret=reader.text(longest), name=reader.text(256), save=reader.text())
    if reader.at != len(body) or message["credential"] not in (NO_CREDENTIAL, TOKEN, INVITE, GAME_CENTER):
        raise BadMessage("bad Enter")
    return message


def admit(version, home, save):
    return frame(ADMIT, struct.pack("<ib", version, home) + text(save))


def credential(world_id, world_name, player_id, role, token, characters):
    return frame(CREDENTIAL, b"".join(map(text, (world_id, world_name, player_id, role, token, characters))))


def pending(requests):
    return frame(PENDING, struct.pack("<i", len(requests)) + b"".join(text(r["id"]) + text(r["name"]) for r in requests))


def decide(request_id, approve):
    return frame(DECIDE, text(request_id) + bytes([approve]))


def read_decide(body):
    reader = Reader(body)
    request_id, approve = reader.text(64), reader.byte()
    if reader.at != len(body) or approve > 1:
        raise BadMessage("bad Decide")
    return request_id, bool(approve)


def manage(action, target="", value=""):
    return frame(MANAGE, text(action) + text(target) + text(value))


def read_manage(body):
    reader = Reader(body)
    fields = reader.text(MANAGE_BYTES), reader.text(MANAGE_BYTES), reader.text(MANAGE_BYTES)
    if reader.at != len(body):
        raise BadMessage("bad Manage")
    return fields


def roster(document):
    return frame(ROSTER, text(document))


def told(ok, message):
    return frame(TOLD, bytes([ok]) + text(message))


def wait(world_name, message):
    return frame(WAIT, text(world_name) + text(message))


def refuse(reason):
    return frame(REFUSE, text(reason))
