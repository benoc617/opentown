"""STAND-IN for the headless OpenTown game. It is not the game: it has no town, and no real device can play on it.

It keeps the same contract the control plane relies on (docs/vworld.md, "Game-side changes"): read the
config, write the heartbeat file, answer Admit on the loopback port, send State and Save, obey SIGTERM.
"""
import asyncio
import json
import os
import signal
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from vworld import wire  # noqa: E402

VERSION = int(os.environ.get("STANDIN_VERSION", "24"))
SAVE_EVERY = float(os.environ.get("STANDIN_SAVE_EVERY", "2"))
# Tests of a slow device want more than a real stand-in sends.
STATE_BYTES = int(os.environ.get("STANDIN_STATE_BYTES", "8"))
# Tests of the log's limits: this many of one warning with its trace, then as many different lines.
FLOOD = int(os.environ.get("STANDIN_FLOOD", "0"))
# Tests of a slow start.
START_DELAY = float(os.environ.get("STANDIN_START_DELAY", "0"))
homes = {}


async def play(reader, writer):
    home = None
    try:
        message = await wire.read_frame(reader)
        if message is None or message[0] != wire.ADMIT:
            return
        fields = wire.Reader(message[1])
        version, wanted, save = fields.int32(), fields.sbyte(), fields.text()
        free = [h for h in range(4) if h not in homes and wanted in (-1, h)]
        if version != VERSION or not free:
            writer.write(wire.refuse("That game is full" if version == VERSION else "Different version"))
            return
        home = free[0]
        record = json.loads(save) if save else {"Id": None, "Look": {"Name": f"Player {home + 1}"}, "Cash": 0}
        homes[home] = record
        writer.write(wire.frame(wire.WELCOME, bytes([home])))
        await asyncio.gather(listen(reader, record, writer), tell(writer, record))
    except (ConnectionError, asyncio.CancelledError, wire.BadMessage):
        pass
    finally:
        if home is not None:
            del homes[home]
        writer.close()


async def listen(reader, record, writer):
    while message := await wire.read_frame(reader):
        # Each press of Interact earns a dollar, so tests can see a character change.
        if message[0] == wire.INPUT and message[1][wire.INPUT_FLOATS * 4] & 1 << 2:
            record["Cash"] = record.get("Cash", 0) + 1
    writer.close()


async def tell(writer, record):
    sent, since = None, SAVE_EVERY
    while not writer.is_closing():
        writer.write(wire.frame(wire.STATE, bytes(STATE_BYTES)))
        since += 0.05
        text = json.dumps(record)
        if since >= SAVE_EVERY and text != sent:
            sent, since = text, 0
            writer.write(wire.frame(wire.SAVE, wire.text(text)))
        await asyncio.sleep(0.05)


async def heartbeat(path, stop):
    parent = os.getppid()
    # A server that was killed can't send SIGTERM.
    while os.getppid() == parent:
        with open(path + ".new", "w", encoding="utf-8") as file:
            json.dump({"version": VERSION, "map": "default", "mapHash": "", "players": len(homes)}, file)
        os.replace(path + ".new", path)
        await asyncio.sleep(1)
    stop.set()


async def main():
    with open(sys.argv[sys.argv.index("-config") + 1], encoding="utf-8") as file:
        config = json.load(file)
    stop = asyncio.Event()
    asyncio.get_running_loop().add_signal_handler(signal.SIGTERM, stop.set)
    await asyncio.sleep(START_DELAY)
    if FLOOD:
        for _ in range(FLOOD):
            print("WARNING: Shader Unsupported\nUnityEngine.Debug:LogWarning (object)\n  at Town.Build ()\n(Filename: a.cs Line: 1)\n")
        for number in range(FLOOD):
            print(f"loading {number}")
        print("NullReferenceException: at the end", flush=True)
    server = await asyncio.start_server(play, config["bind"], config["port"])
    print("STAND-IN game listening: there is no town here", flush=True)
    beat = asyncio.ensure_future(heartbeat(config["status"], stop))
    await stop.wait()
    beat.cancel()
    server.close()


if __name__ == "__main__":
    asyncio.run(main())
