#!/usr/bin/env python3
"""A relay for OpenTown games that can't reach each other directly.

Run it on a machine both sides can reach:  python3 relay.py [--port 47700]

A host keeps one control connection open and names its town with a code. Each
player who asks for that code is paired with a fresh connection from the host,
and from then on the relay only copies bytes between the two. It never reads
or keeps what the game sends.
"""
import argparse
import asyncio
import itertools

ROOMS = {}      # code -> the host's control connection
WAITING = {}    # visit id -> (reader, writer) of a player waiting for the host
IDS = itertools.count(1)
MAX_ROOMS, MAX_LINE, PAIR_TIMEOUT = 200, 128, 15


async def copy(reader, writer):
    try:
        while data := await reader.read(65536):
            writer.write(data)
            await writer.drain()
    except (ConnectionError, asyncio.CancelledError):
        pass
    finally:
        writer.close()


async def handle(reader, writer):
    try:
        line = await asyncio.wait_for(reader.readline(), 10)
    except (asyncio.TimeoutError, ValueError, ConnectionError):
        writer.close()
        return
    words = line[:MAX_LINE].decode("ascii", "ignore").split()
    command, value = (words + ["", ""])[:2]

    if command == "HOST" and value.isalnum() and value not in ROOMS and len(ROOMS) < MAX_ROOMS:
        ROOMS[value] = writer
        writer.write(b"OK\n")
        try:
            # The control connection stays open for as long as the town does; anything it sends is a keep-alive.
            while await reader.readline():
                pass
        except (ConnectionError, ValueError):
            pass
        finally:
            ROOMS.pop(value, None)
            writer.close()
    elif command == "JOIN" and value in ROOMS:
        visit = str(next(IDS))
        paired = asyncio.get_running_loop().create_future()
        WAITING[visit] = (reader, writer, paired)
        try:
            ROOMS[value].write(f"CLIENT {visit}\n".encode())
            await asyncio.wait_for(paired, PAIR_TIMEOUT)
        except (asyncio.TimeoutError, ConnectionError):
            writer.write(b"NO\n")
            writer.close()
        finally:
            WAITING.pop(visit, None)
    elif command == "ACCEPT" and value in WAITING:
        other_reader, other_writer, paired = WAITING.pop(value)
        other_writer.write(b"OK\n")
        paired.set_result(True)
        await asyncio.gather(copy(reader, other_writer), copy(other_reader, writer))
    else:
        writer.write(b"NO\n")
        writer.close()


async def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=47700)
    port = parser.parse_args().port
    server = await asyncio.start_server(handle, "0.0.0.0", port, limit=MAX_LINE * 4)
    print(f"OpenTown relay listening on port {port}", flush=True)
    async with server:
        await server.serve_forever()


if __name__ == "__main__":
    asyncio.run(main())
