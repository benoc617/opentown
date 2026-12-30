"""The public port. Checks who is knocking, then carries their messages to and from the game."""
import asyncio
import collections
import contextlib
import json
import secrets
import time
from urllib.parse import quote

from . import manage, wire
from .gamecenter import Busy, GameCenter
from .limits import Window, source
from .log import log
from .store import HOMES, ID, REQUEST_SECONDS, Refused, clean_name, parse_save

# Above this much unsent data, snapshots are skipped; far above it, the device is dropped.
BEHIND, HOPELESS = 512 * 1024, 4 << 20
# A generous ceiling for one device's Input messages, a few hundred a second.
INPUT_BYTES_PER_SECOND = 100_000
DEVICE_FIRST = "To run this world from this device, join once with a code for it from the server's own pages"
BANNED = "You are banned from this world"
# Said to someone who has asked to join.
DECLINED = "The owner said no"
NOBODY = "Asked to join. Nobody who can let you in is playing right now. Try again when they are"
STILL_WAITING = "Still waiting for the owner to say yes. Try again later"
STARTING = "The world is starting up; try again in a minute"
RESTARTING = "The world is restarting"
NO_ANSWER = "The world didn't answer. Try again in a moment"
ELSEWHERE = "You signed in to this world on another device"
ALREADY = "You are already in this world; try again in a few seconds"
# How long the game has to answer an Admit.
ADMIT_SECONDS = 5
# How often a held connection is looked at.
LOOK_SECONDS = 0.1


class Visit:
    def __init__(self, member, home, address, privileged, characters):
        self.member, self.home, self.address = member, home, address
        # Came with something this server issued, not only a Game Center proof.
        self.privileged = privileged
        # The character setting as it was on the way in; later changes are for later visits.
        self.characters = characters
        # The invite held for this visit until it is redeemed, and whether the game said why it let go.
        self.invite, self.refused = None, False
        self.since = time.time()
        self.leaving = False
        # The world's name as this device was last told it.
        self.named = None
        self.kick = asyncio.Event()
        self.reason = ""
        self.done = asyncio.Event()
        # Set once the device has its Credential; `told` is the last Pending it was sent.
        self.writer, self.told = None, None
        # The last Roster sent, and when.
        self.roster, self.reported = None, 0.0

    def end(self, reason):
        self.reason, self.leaving = reason, True
        self.kick.set()


class Held:
    """Someone in the waiting room: connected, and not yet a member."""

    def __init__(self):
        self.reason = ""
        self.kick = asyncio.Event()
        self.done = asyncio.Event()

    def end(self, reason):
        self.reason = reason
        self.kick.set()


class Slot:
    """One connection's share of the limits, held from accept to close."""

    def __init__(self, gateway, address):
        self.gateway, self.address, self.key = gateway, address, source(address)
        self.waiting = True
        gateway.pending[self.key] = gateway.pending.get(self.key, 0) + 1
        gateway.open[self.key] = gateway.open.get(self.key, 0) + 1

    def greeted(self):
        if self.waiting:
            self.waiting = False
            _count_down(self.gateway.pending, self.key)

    def release(self):
        self.greeted()
        _count_down(self.gateway.open, self.key)


def _count_down(counts, key):
    counts[key] -= 1
    if not counts[key]:
        del counts[key]


class Gateway:
    def __init__(self, settings, world, supervisor):
        self.limits, self.game_port = settings["limits"], settings["game"]["port"]
        self.world, self.supervisor = world, supervisor
        self.visits = {}
        # The waiting room, by Game Center id.
        self.held = {}
        # Connections by address: those not yet let in, and all of them.
        self.pending, self.open = {}, {}
        self.connects = Window(self.limits["connects_per_minute"], 60)
        self.failures = Window(self.limits["failures_per_minute"], 60)
        self.joins = Window(self.limits["joins_per_minute"], 60)
        self.rejections = Window(1, 60)
        self.decisions = Window(self.limits["joins_per_minute"], 60)
        self.game_center = GameCenter(settings["game_center"])
        # The admin operations, so a Decide is done and audited like any other; set by the app.
        self.operations = None
        # Uses of each invite held by joins still on their way in.
        self.spending = collections.Counter()
        self.closing = False
        # Connections being let in or playing, and when the last player to get in left.
        self.arriving, self.emptied = 0, None
        # Instructions from the game, carried out one at a time in the order they came.
        self.orders, self.managing = asyncio.Lock(), set()

    def online(self):
        return [{"id": v.member["id"], "name": v.member["name"], "role": v.member["role"], "home": v.home + 1,
                 "seconds": int(time.time() - v.since), "address": v.address} for v in self.visits.values()]

    def joining(self):
        """Whether anyone is on the way in."""
        return bool(self.pending or self.arriving)

    async def kick(self, player_id, reason):
        visit = self.visits.get(player_id)
        if visit:
            visit.end(reason)
            await visit.done.wait()
        return bool(visit)

    async def kick_all(self, reason):
        visits = [*self.visits.values(), *self.held.values()]
        for visit in visits:
            visit.end(reason)
        await asyncio.gather(*(visit.done.wait() for visit in visits))

    @contextlib.asynccontextmanager
    async def closed(self, reason):
        """Everyone out, and nobody in until the block is done."""
        self.closing = True
        try:
            await self.kick_all(reason)
            yield
        finally:
            self.closing = False

    def reserve(self, address):
        """A Slot for a new connection, or None to drop it before spending a TLS handshake on it."""
        key, limits = source(address), self.limits
        if (self.world.address_banned(address) or not self.connects.take(key)
                or sum(self.pending.values()) >= limits["pending"] or self.pending.get(key, 0) >= limits["pending_per_address"]
                or sum(self.open.values()) >= limits["connections"] or self.open.get(key, 0) >= limits["per_address"]):
            # Once a minute for each address, so a flood can't flood the log too.
            if self.rejections.take(key):
                log("connection_rejected", "warning", address=address)
            return None
        return Slot(self, address)

    async def handle(self, reader, writer, slot):
        address = slot.address
        try:
            try:
                joined = await asyncio.wait_for(self._greet(reader, address), self.limits["handshake_seconds"])
            finally:
                slot.greeted()
            if joined:
                self.arriving += 1
                try:
                    await self._play(joined, reader, writer, address)
                finally:
                    self.arriving -= 1
        except Refused as refusal:
            log("refused", "warning", address=address, reason=str(refusal))
            writer.write(wire.refuse(str(refusal)))
        except (wire.BadMessage, asyncio.TimeoutError) as problem:
            log("bad_client", "warning", address=address, error=str(problem) or "too slow")
        except (ConnectionError, OSError) as problem:
            log("connection_lost", address=address, error=str(problem))
        except Exception as problem:  # a bug in one visit must not go unrecorded
            log("visit_failed", "error", address=address, error=repr(problem))
        finally:
            writer.close()
            # A device that stops reading would otherwise hold its unsent data, and the connection, forever.
            asyncio.get_running_loop().call_later(5, writer.transport.abort)

    async def _greet(self, reader, address):
        message = await wire.read_frame(reader, self.limits["max_handshake_bytes"])
        if message is None:
            return None
        if message[0] != wire.ENTER:
            raise Refused("This is an OpenTown world server; join it from the server row of the game menu")
        # Before reading the rest, whose layout may be another version's.
        self._check_version(wire.Reader(message[1]).int32(), self.supervisor.status())
        return wire.read_enter(message[1])

    @staticmethod
    def _check_version(version, status):
        if status and version != status["version"]:
            raise Refused(f"This world runs game version {status['version']} and yours is {version}")

    def _throttle(self, address):
        if self.failures.over(source(address)):
            raise Refused("Too many failed attempts; wait a minute")

    def _free(self, number):
        """Whether an invite has a use nobody else on the way in is holding."""
        return self.spending[number] < self.world.uses_left(number)

    def _spendable(self, code, address):
        """The invite a code is for, or a refusal that counts against whoever guessed."""
        number = self.world.find_invite(code)
        if number is None:
            self.failures.add(source(address))
            raise Refused(wire.INVITE_WRONG)
        if not self._free(number):
            raise Refused(wire.INVITE_BUSY)
        return number

    def _identify(self, hello, address):
        """Who this is, and the invite they are spending if any."""
        credential = hello["credential"]
        # A good token gets in however many others have guessed badly from the same address.
        if credential == wire.TOKEN:
            member = self.world.authenticate(hello["player_id"], hello["secret"])
            if member is not None:
                return member, None
        self._throttle(address)
        if credential == wire.TOKEN:
            self.failures.add(source(address))
            raise Refused(f"{wire.DEVICE_UNKNOWN}; ask for a new invite")
        if credential == wire.INVITE:
            number = self._spendable(hello["secret"], address)
            return self.world.invitee(number, hello["name"]), number
        if credential == wire.GAME_CENTER:
            return self._signed_in(hello, address)
        if credential == wire.NO_CREDENTIAL and self.world.settings["access"] == "open":
            return self._guest(hello), None
        raise Refused("This world is invite only")

    @staticmethod
    def _guest(hello):
        return {"id": secrets.token_hex(16), "name": clean_name(hello["name"]) or "Guest", "role": "guest",
                "home": None, "banned": False}

    def _signed_in(self, hello, address):
        """The member or guest a verified Game Center player is, with the invite that makes them one or adds
        this device if any; else records a request to join and returns no member."""
        game_center = hello["player_id"]
        if self.world.game_center_banned(game_center):
            raise Refused(BANNED)
        member = self.world.game_center_member(game_center)
        if member:
            # Only a code made for this member is spent; any other is left for whoever it is for.
            number = self.world.find_invite(hello["invite"]) if hello["invite"] else None
            mine = number is not None and self.world.invite_for(number) == member["id"] and self._free(number)
            return member, number if mine else None
        if hello["invite"]:
            number = self._spendable(hello["invite"], address)
            return self.world.invitee(number, hello["name"]), number
        if self.world.settings["access"] == "open":
            return self._guest(hello), None
        if self.world.ask(game_center, hello["name"], address):
            log("join_request", address=address, player=clean_name(hello["name"]))
            self.notify()
        return None, None

    async def _verify(self, hello, address):
        """The Enter to go on with: as it came if the proof holds, else as though none had been offered."""
        # An invite code may follow the four lines of proof.
        proof, code = hello["secret"], ""
        if proof.count("\n") == 4:
            proof, _, code = proof.rpartition("\n")
        self._throttle(address)
        try:
            await self.game_center.verify(hello["player_id"], proof)
        except Busy:
            # Nothing is wrong with the proof, so no lesser way in is taken instead.
            raise
        except Refused as refusal:
            if self.game_center.bundle_ids:
                self.failures.add(source(address))
            if code:
                return dict(hello, credential=wire.INVITE, secret=code, player_id="")
            if self.world.settings["access"] == "open":
                return dict(hello, credential=wire.NO_CREDENTIAL, secret="", player_id="")
            raise
        return dict(hello, secret=proof, invite=code)

    def _helps_run(self, visit):
        member = self.world.members.get(visit.member["id"])
        return bool(member) and member["role"] in ("owner", "admin") and not member["banned"]

    def _decides(self, visit):
        return visit.privileged and self._helps_run(visit)

    def _host(self):
        """The name of who is playing that can let someone in (owners first, longest there first), or None."""
        present = [v for v in self.visits.values()
                   if v.writer and not v.leaving and not v.writer.is_closing() and self._decides(v)]
        host = min(present, key=lambda v: (self._role(v) != "owner", v.since), default=None)
        return host and self.world.members[host.member["id"]]["name"]

    async def _wait(self, hello, reader, writer, address):
        """Holds someone who has asked to join until they are a member, and returns that; None if they hang up."""
        game_center = hello["player_id"]
        asked = next(r for r in self.world.requests() if r["game_center"] == game_center)
        game = self.supervisor.process
        if self._host() is None:
            # So the device learns which world it asked.
            writer.write(wire.wait(self.world.data["name"], "Asked to join"))
            raise Refused(NOBODY)
        if game_center in self.held:
            self.held[game_center].end(STILL_WAITING)
        held = self.held[game_center] = Held()
        # A waiting device sends nothing, so this finishes only if it hangs up or misbehaves.
        heard = asyncio.ensure_future(reader.read(1))
        kicked = asyncio.ensure_future(held.kick.wait())
        deadline, beat = time.monotonic() + self.limits["wait_minutes"] * 60, 0
        try:
            while True:
                if held.kick.is_set():
                    raise Refused(held.reason)
                if self.supervisor.process is not game or game.returncode is not None:
                    raise Refused(RESTARTING)
                if heard.done():
                    if heard.result():
                        raise wire.BadMessage("sent something while waiting")
                    return None
                if self.world.game_center_banned(game_center) or self.world.address_banned(address):
                    raise Refused(BANNED)
                # Looked for rather than signalled: the game, pages, CLI and API all answer by changing the world.
                member = self.world.game_center_member(game_center)
                if member:
                    return member
                if not any(r["game_center"] == game_center for r in self.world.requests()):
                    raise Refused(STILL_WAITING if asked["when"] + REQUEST_SECONDS <= time.time() else DECLINED)
                host, now = self._host(), time.monotonic()
                if host is None or now >= deadline:
                    raise Refused(STILL_WAITING)
                if now >= beat:
                    writer.write(wire.wait(self.world.data["name"], f"Waiting for {host} to let you in"))
                    beat = now + self.limits["wait_beat_seconds"]
                await asyncio.wait([heard, kicked], timeout=LOOK_SECONDS, return_when=asyncio.FIRST_COMPLETED)
        finally:
            heard.cancel()
            kicked.cancel()
            # The reader takes one waiter at a time, so this one must be gone before play reads from it.
            await asyncio.gather(heard, kicked, return_exceptions=True)
            if self.held.get(game_center) is held:
                del self.held[game_center]
            held.done.set()

    def notify(self):
        """Sends online owners and admins the list of who is waiting, if they don't have it as it is now."""
        message = wire.pending(self.world.requests())
        for visit in self.visits.values():
            if visit.writer and not visit.leaving and not visit.writer.is_closing() and visit.told != message and self._decides(visit):
                visit.writer.write(message)
                visit.told = message

    def report(self):
        """Sends each owner and admin the world as it now is, if it changed, at most once a second."""
        now = time.monotonic()
        for visit in self.visits.values():
            if not visit.writer or visit.leaving or visit.writer.is_closing():
                continue
            if visit.named != self.world.data["name"]:
                # A renamed world tells everyone in it at once, with no new token, so their screens say where they are.
                visit.named = self.world.data["name"]
                visit.writer.write(wire.credential(self.world.data["id"], visit.named, visit.member["id"], visit.member["role"], "", visit.characters))
            if not self._decides(visit):
                if visit.roster is not None:
                    # An empty one clears the menu on the device.
                    visit.writer.write(wire.roster(""))
                    visit.roster, visit.told = None, None
                continue
            if visit.roster and (now - visit.reported < 1 or visit.writer.transport.get_write_buffer_size() > BEHIND):
                continue
            message = wire.roster(manage.roster(self.operations, visit.member["id"]))
            if message != visit.roster:
                visit.writer.write(message)
                visit.roster, visit.reported = message, now

    @staticmethod
    def _tell(visit, ok, message):
        if not visit.writer.is_closing():
            visit.writer.write(wire.told(ok, message))

    def _manage(self, visit, action, target, value):
        member = visit.member
        unproven = not visit.privileged and member["id"] in self.world.members
        if not unproven and not self._decides(visit):
            if self.rejections.take(member["id"]):
                log("manage_ignored", "warning", player=member["name"], reason="not an owner or admin")
        elif not self.decisions.take(member["id"]):
            self._tell(visit, False, "Too many changes; wait a minute")
        elif unproven:
            if self._helps_run(visit):
                self.operations.app.audit.record(f"game {member['name']}", f"manage {action[:32]}",
                                                 result="refused: no device code")
            self._tell(visit, False, DEVICE_FIRST)
        else:
            # Apart from the connection, which some instructions close.
            task = asyncio.ensure_future(self._carry_out(visit, action, target, value))
            self.managing.add(task)
            task.add_done_callback(self.managing.discard)

    async def _carry_out(self, visit, action, target, value):
        async with self.orders:
            actor = self.world.members.get(visit.member["id"])
            who = f"game {(actor or visit.member)['name']}"
            try:
                # Again, since it may have waited behind the one that demoted them.
                if not self._decides(visit):
                    raise Refused("Only an owner or admin can do that")
                method, path, body, said = manage.plan(self.operations, actor, action, target, value)
            except Refused as refusal:
                self.operations.app.audit.record(who, f"manage {action[:32]}", detail={"target": target[:64], "value": value[:64]},
                                                 result=f"refused: {refusal}"[:200])
                self._tell(visit, False, str(refusal))
                return
            # These disconnect whoever asked, so they are answered first.
            leaving = action == "restart-game" or (action == "kick" and target == actor["id"])
            if leaving:
                self._tell(visit, True, said)
            ok = False
            try:
                code, reply = await self.operations.route(method, path, body, who)
                ok = code == 200
                if not ok:
                    said = reply.get("error", "That didn't work")
                elif action == "set" and target in ("walkers", "drivers") and reply.get("note"):
                    said = "Saved. It takes effect when the town restarts"
            except Refused as refusal:
                said = str(refusal)
            except Exception as problem:  # they are owed an answer whatever went wrong
                log("manage_failed", "error", player=actor["name"], action=action, error=repr(problem)[:200])
                said = "That didn't work"
            if not leaving:
                self._tell(visit, ok, said)

    async def stop_managing(self):
        for task in self.managing:
            task.cancel()
        await asyncio.gather(*self.managing, return_exceptions=True)

    async def _decide(self, visit, request_id, approve):
        member = visit.member
        allowed = self.decisions.take(member["id"])
        if allowed and self._decides(visit):
            try:
                self.world.request(request_id)
                action = "approve" if approve else "decline"
                await self.operations.route("POST", f"/v1/requests/{quote(request_id, safe='')}/{action}", {},
                                            f"game {member['name']}")
                return
            except (Refused, OSError) as problem:
                reason = str(problem)
        else:
            reason = "not an owner or admin" if allowed else "too many"
        # Once a minute when over the limit, so a flood can't flood the log too.
        if allowed or self.rejections.take(member["id"]):
            log("decide_ignored", "warning", player=member["name"], reason=reason)
        # The device has already taken it off its list, so send the list as it is.
        if self._decides(visit) and not visit.writer.is_closing() and visit.writer.transport.get_write_buffer_size() <= BEHIND:
            visit.told = wire.pending(self.world.requests())
            visit.writer.write(visit.told)

    def _role(self, visit):
        return self.world.members.get(visit.member["id"], visit.member)["role"]

    def _place(self, member, privileged):
        """Picks a home, and anyone who has to make way. No awaiting here, so two can't take one place."""
        # Newest first. Someone leaving holds their home until they are gone, so it is picked last and waited for.
        playing = sorted((v for v in self.visits.values() if not v.leaving), key=lambda v: -v.since)
        held = {v.home: v for v in playing}
        leaving = {v.home for v in self.visits.values() if v.leaving}
        reserved = self.world.reserved_homes()
        # A proof alone could be replayed by another server, so it puts nobody else out.
        owner, assigned = member["role"] == "owner" and privileged, member["home"]
        home = displaced = None
        if assigned is not None:
            holder = held.get(assigned)
            if holder is None:
                home = assigned
            elif self._role(holder) == "guest" or (owner and self._role(holder) != "owner"):
                home, displaced = assigned, holder
            elif not owner:
                raise Refused(f"Your home is in use by {holder.member['name']}")
        if home is None:
            free = sorted((h for h in range(HOMES) if h not in held and (owner or h not in reserved)),
                          key=lambda h: (h in reserved, h in leaving))
            home = free[0] if free else None
        if displaced is None and (home is None or len(playing) >= self.world.settings["max_players"]):
            victims = [v for v in playing if self._role(v) == "guest"]
            if owner:
                victims = victims or [v for v in playing if self._role(v) != "owner"]
            if victims and member["role"] != "guest":
                displaced = victims[0]
                if home is None or (home != assigned and home in reserved):
                    home = displaced.home
            elif not owner or home is None:
                # Owners are never kept out for want of a place while there is a home to give.
                raise Refused("That world is full")
        return home, displaced

    def _open_to(self, hello):
        """The game's status, if this device can be let into it now."""
        status = self.supervisor.status()
        if status is None or self.closing:
            raise Refused(STARTING)
        self._check_version(hello["version"], status)
        if status.get("mapHash") and hello["map_hash"] != status["mapHash"]:
            raise Refused("Your copy of the game has a different map from this world")
        return status

    async def _play(self, hello, reader, writer, address):
        status = self._open_to(hello)
        if hello["credential"] == wire.GAME_CENTER:
            hello = await self._verify(hello, address)
            # A restore may have shut the doors while Apple was being asked.
            if self.closing:
                raise Refused(STARTING)
        member, invite = self._identify(hello, address)
        if member is None:
            member = await self._wait(hello, reader, writer, address)
            if member is None:
                return
            # The game may have restarted meanwhile.
            status = self._open_to(hello)
        # Banned since the connection was accepted, perhaps.
        if member["banned"] or self.world.address_banned(address):
            raise Refused(BANNED)
        privileged = hello["credential"] == wire.TOKEN or invite is not None
        there = self.visits.get(member["id"])
        replacing = there is not None and privileged and not there.privileged
        if there is not None and not replacing:
            raise Refused(ALREADY)
        if not self.joins.take(member["id"]):
            raise Refused("Joining too often; wait a minute")
        if replacing:
            there.end(ELSEWHERE)
            await there.done.wait()
            # All of it may have changed meanwhile.
            status = self._open_to(hello)
            member, invite = self._identify(hello, address)
            if member is None or member["id"] in self.visits:
                raise Refused(ALREADY)
            if member["banned"] or self.world.address_banned(address):
                raise Refused(BANNED)
        home, displaced = self._place(member, privileged)
        in_the_way = [v for v in self.visits.values() if v.home == home or v is displaced]
        visit = Visit(member, home, address, privileged, self.world.settings["characters"])
        self.visits[member["id"]] = visit
        if invite:
            visit.invite = invite
            self.spending[invite] += 1
        try:
            if displaced:
                displaced.end("A member needed your place" if self._role(displaced) == "guest" else "The owner needed your place")
            for other in in_the_way:
                await other.done.wait()
            if visit.kick.is_set():
                raise Refused(visit.reason)
            await self._carry(visit, hello, status["version"], reader, writer)
        finally:
            self._let_go(visit)
            del self.visits[member["id"]]
            if visit.writer:
                self.emptied = time.monotonic()
            visit.done.set()

    def _let_go(self, visit):
        if visit.invite:
            self.spending[visit.invite] -= 1
            if not self.spending[visit.invite]:
                del self.spending[visit.invite]
            visit.invite = None

    def _save_for(self, visit, hello):
        """The character the game should put in the home."""
        policy, member = visit.characters, visit.member
        stored = self.world.character(member["id"]) if member["role"] != "guest" else ""
        if policy != "bring" and stored:
            return stored
        brought = parse_save(hello["save"]) if policy != "world" and hello["save"] else None
        if brought is None:
            return ""
        # The id becomes a file name on whichever device keeps it.
        if policy == "import" or not ID.match(str(brought.get("Id", ""))):
            brought["Id"] = member["id"]
        return json.dumps(brought)

    async def _carry(self, visit, hello, version, reader, writer):
        member, invite = visit.member, visit.invite
        try:
            game_reader, game_writer = await asyncio.open_connection("127.0.0.1", self.game_port)
        except OSError:
            raise Refused(f"{RESTARTING}; try again in a minute") from None
        try:
            game_writer.write(wire.admit(version, visit.home, self._save_for(visit, hello)))
            try:
                answer = await asyncio.wait_for(wire.read_frame(game_reader), ADMIT_SECONDS)
            except (asyncio.TimeoutError, OSError):
                raise Refused(NO_ANSWER) from None
            if answer is None or answer[0] not in (wire.WELCOME, wire.REFUSE):
                raise Refused(NO_ANSWER)
            if answer[0] == wire.REFUSE:
                raise Refused(wire.Reader(answer[1]).text())
            # Removed, banned or displaced while the game was answering: nothing is spent.
            if visit.kick.is_set():
                raise Refused(visit.reason)

            game_center = hello["player_id"] if hello["credential"] == wire.GAME_CENTER else ""
            token = self.world.redeem(invite, member, game_center) if invite else ""
            self._let_go(visit)
            if member["id"] in self.world.members:
                visit.member = member = self.world.members[member["id"]]
                member["last_seen"] = int(time.time())
                self.world.save()
            writer.write(wire.credential(self.world.data["id"], self.world.data["name"], member["id"], member["role"], token, visit.characters))
            visit.writer, visit.named = writer, self.world.data["name"]
            if invite:
                # An owner may have just arrived.
                self.operations.claim()
            self.notify()
            self.report()
            writer.write(wire.frame(*answer))
            log("joined", player=member["name"], id=member["id"], role=member["role"], home=visit.home + 1)

            down = asyncio.ensure_future(self._downstream(visit, game_reader, writer))
            up = asyncio.ensure_future(self._upstream(visit, reader, game_writer))
            kicked = asyncio.ensure_future(visit.kick.wait())
            try:
                finished, _ = await asyncio.wait([down, up, kicked], return_when=asyncio.FIRST_COMPLETED)
                visit.leaving = True
                for task in finished:
                    if task.exception():
                        log("visit_error", "warning", player=member["name"], error=str(task.exception()))
                up.cancel()
                await asyncio.gather(up, return_exceptions=True)
                if down in finished:
                    if not visit.refused:
                        restarting = await self.supervisor.going_down()
                        await self._dismiss(reader, writer, RESTARTING if restarting else "Lost touch with the town")
                    return
                if kicked in finished:
                    await self._dismiss(reader, writer, visit.reason)
                writer.close()
                # The game reports characters every two seconds: stand the player still and wait for the last one.
                game_writer.write(wire.frame(wire.INPUT, wire.NEUTRAL_INPUT))
                await asyncio.wait([down], timeout=self.limits["drain_seconds"])
            finally:
                for task in (down, up, kicked):
                    task.cancel()
                await asyncio.gather(down, up, kicked, return_exceptions=True)
                log("left", player=member["name"], id=member["id"], reason=visit.reason or "disconnected")
        finally:
            game_writer.close()
            # Long enough for the game to notice and free the home before anyone else is put in it.
            await asyncio.sleep(0.25)

    async def _dismiss(self, reader, writer, reason):
        writer.write(wire.refuse(reason))
        # Closing with unread input resets the connection and can lose the reason, so read until they hang up.
        async def swallow():
            while await reader.read(4096):
                pass
        try:
            await asyncio.wait_for(swallow(), 1)
        except (asyncio.TimeoutError, ConnectionError, OSError):
            pass

    async def _upstream(self, visit, reader, game_writer):
        """Only well-formed Input ever reaches the game. Decide and Manage stop here."""
        second, spent = time.monotonic(), 0
        while True:
            message = await asyncio.wait_for(wire.read_frame(reader, wire.MANAGE_BYTES + 1), self.limits["idle_seconds"])
            if message is None:
                return
            kind, body = message
            if kind != wire.MANAGE and len(body) >= 128:
                raise wire.BadMessage("bad message length")
            if time.monotonic() - second >= 1:
                second, spent = time.monotonic(), 0
            spent += len(body)
            if spent > INPUT_BYTES_PER_SECOND:
                raise wire.BadMessage("sending too fast")
            if kind == wire.DECIDE:
                await self._decide(visit, *wire.read_decide(body))
                continue
            if kind == wire.MANAGE:
                self._manage(visit, *wire.read_manage(body))
                continue
            if kind != wire.INPUT:
                raise wire.BadMessage(f"unexpected message {kind}")
            wire.check_input(body)
            game_writer.write(wire.frame(kind, body))
            await game_writer.drain()

    async def _downstream(self, visit, game_reader, writer):
        member = visit.member
        while True:
            message = await wire.read_frame(game_reader)
            if message is None:
                return
            kind, body = message
            if kind == wire.REFUSE:
                visit.refused = True
            if kind == wire.SAVE and visit.characters != "bring":
                # The world keeps this character, so the device is never sent a copy.
                if member["id"] in self.world.members and member["role"] != "guest":
                    try:
                        self.world.keep_character(member["id"], wire.Reader(body).text())
                    except (Refused, OSError) as problem:
                        log("save_failed", "error", player=member["name"], error=str(problem))
                continue
            if writer.is_closing():
                continue
            behind = writer.transport.get_write_buffer_size()
            if behind > HOPELESS:
                raise ConnectionError("device is not keeping up")
            if kind == wire.STATE and behind > BEHIND:
                continue
            writer.write(wire.frame(kind, body))
