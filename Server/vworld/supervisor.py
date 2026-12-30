"""Runs the game process: start, watch its heartbeat, restart with backoff, stop."""
import asyncio
import contextlib
import json
import os
import re
import signal
import sys
import time

from .log import log

# This many starts in a row that never got going, and the world is taken to be broken.
FAILED_STARTS = 3
# A game that was up this long is healthy.
HEALTHY_SECONDS = 60
# A line of a stack trace, as Unity, Mono and IL2CPP print them.
TRACE = re.compile(r"\s|\(Filename: |at |0x[0-9a-fA-F]|#\d|[\w.<>`+\[\]/]+ ?(:|::) ?[\w.<>`\[\]]+ ?\(|(UnityEngine|System)\.")
ERRORS = re.compile(r"(?i)error|exception|fatal|crash|fail|abort|segmentation")
# How long the game must be quiet before a count of repeats is written.
QUIET_SECONDS = 5


class Output:
    """The game's output on its way to the log, which may be paid for by the byte: repeats are counted
    rather than written, and there is a limit for each start."""

    def __init__(self, limit):
        self.limit, self.errors = limit, limit // 4
        self.forwarded, self.dropped = 0, 0
        self.head, self.last, self.repeats, self.muted = None, None, 0, False

    def feed(self, line):
        trace = TRACE.match(line)
        if not line.strip() or (trace and self.muted):
            return
        if line in (self.last, self.head):
            self.repeats += 1
            # A message come round again brings its trace with it.
            self.muted = self.muted or line == self.head
            return
        self.flush()
        if not trace:
            self.head = line
        self.last = line
        self._write("game_output", line=line)

    def flush(self):
        if self.repeats:
            repeats, self.repeats = self.repeats, 0
            self._write("game_output_repeated", line=(self.head or self.last)[:200], times=repeats)
        self.muted = False

    def close(self):
        self.flush()
        if self.dropped:
            log("game_output_dropped", "warning", lines=self.dropped)

    def _write(self, event, line, **more):
        if self.forwarded < self.limit:
            self.forwarded += 1
            if self.forwarded == self.limit:
                log(event, line=line, **more)
                log("game_output_capped", "warning", lines=self.limit, note="Only errors are written from here")
                return
        elif self.errors and ERRORS.search(line):
            self.errors -= 1
        else:
            self.dropped += 1
            return
        log(event, line=line, **more)


STANDIN = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "standin", "game.py")


class Supervisor:
    def __init__(self, settings, world):
        self.game, self.world = settings["game"], world
        run = settings["run_dir"]
        os.makedirs(run, exist_ok=True)
        self.config_path = os.path.join(run, "game.json")
        self.status_path = os.path.join(run, "status.json")
        self.process = None
        self.started, self.restarts, self.backoff = 0.0, 0, 1
        # The settings the running game was started with.
        self.launched = {}
        self.stopping, self.was_ready = False, False
        # Set while we are ending the game ourselves; `broken` once nobody is watching it.
        self.ending, self.broken = False, False
        self.wake = None
        # Why the world can't work, once it can't; `on_fatal` is then called.
        self.unusable, self.on_fatal = "", lambda: None
        self.failed_starts, self.ready_at, self.asked, self.never_ready = 0, None, False, False

    def command(self):
        if self.game["binary"]:
            return [self.game["binary"], "-batchmode", "-nographics", "-logFile", "-", "-vworld", "-config", self.config_path]
        return [sys.executable, STANDIN, "-vworld", "-config", self.config_path]

    def status(self):
        """What the game last reported, or None if it has gone quiet or never started."""
        try:
            written = os.path.getmtime(self.status_path)
            with open(self.status_path, encoding="utf-8") as file:
                status = json.load(file)
        except (OSError, ValueError):
            return None
        fresh = time.time() - written < self.game["heartbeat_timeout"]
        alive = self.process is not None and self.process.returncode is None
        return status if fresh and alive and isinstance(status, dict) and isinstance(status.get("version"), int) else None

    def uptime(self):
        """Seconds the game process has been running, or None."""
        alive = self.process is not None and self.process.returncode is None
        return int(time.monotonic() - self.started) if alive else None

    def ready(self):
        return self.status() is not None

    async def run(self):
        self.wake = asyncio.Event()
        while not self.stopping:
            try:
                await self._once()
            except OSError as problem:
                log("game_start_failed", "error", error=str(problem))
            if self.stopping:
                break
            healthy = self.ready_at is not None and time.monotonic() - self.ready_at >= HEALTHY_SECONDS
            # A restart an admin asked for says nothing about the game.
            self.failed_starts = 0 if healthy or self.asked else self.failed_starts + 1
            if self.never_ready or self.failed_starts >= FAILED_STARTS:
                self._give_up("the game never became ready" if self.never_ready else f"the game failed {FAILED_STARTS} times in a row")
            if self.unusable:
                return
            # A game that ran for a minute is taken to be healthy again.
            if time.monotonic() - self.started > 60:
                self.backoff = 1
            log("game_restart_wait", "warning", seconds=self.backoff)
            self.wake.clear()
            try:
                await asyncio.wait_for(self.wake.wait(), self.backoff)
            except asyncio.TimeoutError:
                pass
            self.backoff, self.restarts = min(self.backoff * 2, 60), self.restarts + 1

    def _give_up(self, why):
        if not self.unusable:
            self.unusable = why
            log("world_unusable", "error", reason=why)
            self.on_fatal()

    async def _once(self):
        # Before anything that can fail, so a start that never ran is not judged by the last one.
        self.ready_at, self.asked, self.never_ready = None, False, False
        if os.path.exists(self.status_path):
            os.remove(self.status_path)
        self.launched = {k: self.world.settings[k] for k in ("map", "walkers", "drivers")}
        with open(self.config_path, "w", encoding="utf-8") as file:
            json.dump({"port": self.game["port"], "bind": "127.0.0.1", "status": self.status_path,
                       "frameRate": self.game["frame_rate"], **self.launched}, file)
        self.started, self.was_ready, self.ending = time.monotonic(), False, False
        if not self.game["binary"]:
            log("standin_game", "warning", note="No real town: set game.binary to the Unity server build")
        # The admin token and any cloud credentials are the control plane's alone.
        secret = ("VWORLD_ADMIN", "VWORLD_WAKE", "VWORLD_JOIN", "VWORLD_LINK", "AWS_")
        environment = {k: v for k, v in os.environ.items() if not k.startswith(secret)}
        self.process = await asyncio.create_subprocess_exec(
            *self.command(), env=environment, stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT,
            start_new_session=True, limit=1 << 20)
        log("game_started", pid=self.process.pid)
        # A stop asked for while it was starting found nothing to stop.
        if self.stopping:
            self._signal(signal.SIGTERM)
        relay = asyncio.ensure_future(self._relay(self.process.stdout))
        watch = asyncio.ensure_future(self._watch(self.process))
        watch.add_done_callback(self._watched)
        code = await self.process.wait()
        watch.cancel()
        await asyncio.wait([relay], timeout=2)
        relay.cancel()
        await asyncio.gather(relay, return_exceptions=True)
        log("game_exited", "info" if self.stopping else "error", code=code)

    def _watched(self, task):
        if not task.cancelled() and task.exception():
            self.broken = True
            log("task_died", "error", task="game watch", error=repr(task.exception())[:200])
            self.on_fatal()

    async def going_down(self):
        """Whether the game is being restarted or has died. Its sockets close before it is reaped, so wait a moment."""
        process = self.process
        if self.stopping or self.ending or process is None:
            return True
        with contextlib.suppress(asyncio.TimeoutError):
            await asyncio.wait_for(process.wait(), 1)
            return True
        return False

    async def _relay(self, stream):
        output = Output(self.game["output_lines"])
        try:
            while True:
                try:
                    line = await asyncio.wait_for(stream.readline(), QUIET_SECONDS)
                except asyncio.TimeoutError:
                    output.flush()
                    continue
                except ValueError:
                    continue
                if not line:
                    return
                output.feed(line.decode("utf-8", "replace").rstrip()[:4000])
        finally:
            output.close()

    async def _watch(self, process):
        while process.returncode is None:
            await asyncio.sleep(1)
            if self.ready():
                if not self.was_ready:
                    self.was_ready, self.ready_at = True, time.monotonic()
                    log("game_ready")
                continue
            limit = self.game["heartbeat_timeout"] if self.was_ready else self.game["startup_timeout"]
            since = time.time() - os.path.getmtime(self.status_path) if self.was_ready and os.path.exists(self.status_path) else time.monotonic() - self.started
            if since > limit:
                log("game_hung", "error", seconds=round(since))
                self.ending, self.never_ready = True, not self.was_ready
                self._signal(signal.SIGKILL)
                return

    def _signal(self, which):
        if self.process is not None and self.process.returncode is None:
            try:
                os.killpg(self.process.pid, which)
            except ProcessLookupError:
                pass

    async def restart(self):
        self.backoff, self.asked = 1, True
        if self.wake:
            self.wake.set()
        await self._end()

    async def stop(self):
        self.stopping = True
        if self.wake:
            self.wake.set()
        await self._end()

    async def _end(self):
        process = self.process
        if process is None or process.returncode is not None:
            return
        self.ending = True
        self._signal(signal.SIGTERM)
        try:
            await asyncio.wait_for(process.wait(), self.game["stop_timeout"])
        except asyncio.TimeoutError:
            log("game_kill", "warning")
            self._signal(signal.SIGKILL)
            await process.wait()
