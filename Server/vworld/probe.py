"""Joins a world the way a device would, to check a deployment without the game.

python -m vworld.probe HOST[:PORT] --invite CODE
It spends the invite, so make one for the test and remove that member afterwards.
"""
import argparse
import asyncio
import hashlib
import ssl
import sys
from urllib.parse import parse_qs, urlsplit

from . import wire

# Session.Version in Assets/Game/Net.cs.
VERSION = 16


def parse_address(address):
    """(host, port, fingerprint, invite, tls) from `host[:port]` or an `opentown://` link."""
    link = urlsplit(address if "://" in address else f"opentown://{address}")
    query = parse_qs(link.query)
    return link.hostname, link.port or 47600, query.get("fp", [""])[0], query.get("invite", [""])[0], query.get("tls") != ["off"]


async def connect(host, port, fingerprint="", tls=True):
    """Opens a connection, pinning the world's certificate when its fingerprint is known."""
    context = None
    if tls:
        # The certificate is self-signed: the fingerprint, not a certificate authority, says who it is.
        context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
        context.check_hostname, context.verify_mode = False, ssl.CERT_NONE
    reader, writer = await asyncio.open_connection(host, port, ssl=context)
    found = hashlib.sha256(writer.get_extra_info("ssl_object").getpeercert(True)).hexdigest() if tls else ""
    if fingerprint and found != fingerprint.lower():
        writer.close()
        raise ConnectionError(f"the server's certificate is {found}, not the expected one")
    return reader, writer, found


async def probe(args):
    host, port, fingerprint, invite, tls = parse_address(args.address)
    invite = args.invite or invite
    reader, writer, found = await connect(host, port, fingerprint, tls and not args.plain)
    print(f"connected to {host}:{port}" + (f", certificate {found}" if found else " without TLS"))
    writer.write(wire.enter(args.version, args.map_hash, wire.INVITE if invite else wire.NO_CREDENTIAL, "", invite.replace("-", ""), "Probe", ""))
    try:
        while True:
            message = await asyncio.wait_for(wire.read_frame(reader), 10)
            if message is None:
                print("the server closed the connection")
                return 1
            kind, body = message
            if kind == wire.REFUSE:
                print(f"refused: {wire.Reader(body).text()}")
                return 1
            if kind == wire.CREDENTIAL:
                fields = wire.Reader(body)
                world, name, player, role = (fields.text() for _ in range(4))
                print(f"joined '{name}' as {role}, player id {player}")
            if kind == wire.WELCOME:
                print(f"given home {body[0] + 1}")
            if kind == wire.STATE:
                print(f"the world is sending state ({len(body)} bytes): OK")
                return 0
    finally:
        writer.close()


def main(argv=None):
    top = argparse.ArgumentParser(prog="vworld.probe", description=__doc__.splitlines()[0])
    top.add_argument("address", help="host[:port] or an opentown:// invite link")
    top.add_argument("--invite", default="")
    top.add_argument("--version", type=int, default=VERSION, help="the game's Session.Version")
    top.add_argument("--map-hash", default="")
    top.add_argument("--plain", action="store_true", help="the server has TLS off")
    try:
        return asyncio.run(probe(top.parse_args(argv)))
    except (OSError, asyncio.TimeoutError) as problem:
        print(f"could not connect: {problem}")
        return 1


if __name__ == "__main__":
    sys.exit(main())
