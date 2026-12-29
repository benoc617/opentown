# OpenTown vworld: design

A server anyone can run that keeps a world going for players on the internet. This is the design;
`docs/vworld-runbook.md` is how to operate it.

**State of play.** The server side (`Server/`) is built and tested against a **stand-in** game, which
has no town. The game's side (section 8) is written, and a macOS build of the game has been run behind
this server on one machine: a second copy joined over TLS with an invite, came back with its token,
and refused the server after its certificate was replaced. There is no Linux server build of the game
yet, so the container has only run the stand-in. Nothing has been run on AWS.

## 1. Goals and non-goals

Goals:

- A group keeps a world: who belongs, who lives where, and their characters.
- Anyone can run one, from a laptop with Docker to EKS or ECS.
- The game keeps working without one.

| Mode | Who runs the town | Needs vworld | Changes |
|---|---|---|---|
| Single player | This device | No | None |
| Direct connection on a local network | A player's device | No | None to how it is used |
| Internet play | A vworld server | Yes | New |

Non-goals, for now: more than four players in a world, many worlds in one process, a public list of
worlds, central accounts, saving the town itself (traffic, coins, fish), voice or text chat.

vworld replaces the old relay for internet play. The relay let a player's own game be reached from
outside; vworld removes the need for a player to host at all.

## 2. Architecture

The simulation *is* the Unity game: physics, townspeople and vehicles all run inside it. A world
that stays up with nobody hosting therefore means running the game on the server, as a Unity
**Dedicated Server** build with no screen. Around it sits a small control plane that owns everything
that is not simulation.

```
 players ──TCP+TLS 47600──▶ gateway ──TCP 47610, loopback──▶ game (Unity, headless)
                              │  ▲                              │
 owner ── CLI ──HTTP 47800──▶ admin                     status file, every second
 owner ── browser ──HTTP 47802▶ pages                           │
         (both loopback)      │                                 │
 load balancer ─HTTP 8080──▶ health ◀────────── supervisor ◀────┘
                              │
                        /data (world.json, characters/, tls/, backups/)
```

| Port | Listens on | Carries | Expose |
|---|---|---|---|
| 47600 | all | The game protocol, inside TLS | To players |
| 8080 | all | `/healthz` (server alive), `/readyz` (game ready). No data | To the load balancer only |
| 47800 | loopback | Admin API | Never |
| 47802 | loopback | Management pages | By port forwarding, or a load balancer with its own sign-in (section 7) |
| 47610 | loopback | Gateway to game, unencrypted | Never |

All of it is one container: the control plane is process 1 and starts the game as a child.

### Why the gateway sits in front of the game

The alternative was to have the game check players itself and ask the control plane about them. The
gateway was chosen because:

- Identity, invites, bans and rate limits live in one small program that is tested without Unity.
- The game port is never exposed. The game only ever reads well-formed `Input` messages and one
  `Admit` written by the gateway.
- Kicking is closing a connection; the game already handles that.
- The game already sends each device its character every two seconds (`Save`). The gateway keeps
  those, so server-side characters need no new game code.

The cost is one extra copy of the traffic inside the container, which is negligible at four players.

### Why Python's standard library

It has nothing to install or keep patched beyond the base image, and the
work is moving bytes and editing a JSON file. The one outside tool is `openssl`, already in the base
image, which makes the certificate and checks a load balancer's signature (the library has no
elliptic-curve verification).

### Joining

1. The device opens TLS to `host:47600` and checks the certificate's fingerprint.
2. It sends `Enter`: game version, who it is, and its token or an invite code.
3. The gateway checks version, map, identity, bans and space, and picks a home.
4. It connects to the game and sends `Admit` (home and character). The game answers `Welcome`.
5. The gateway sends the device `Credential` (and a new token, if an invite was used), then
   `Welcome`. From there the protocol is exactly today's: `Input` up, `State` and sounds down.
6. On leaving, the gateway sends the game one "nothing pressed" input and waits 2.5 seconds, so the
   last change to the character is kept.

A player finds a world by its **address**, given to them with an invite code. There is no directory
of worlds and no lookup by name. An invite also comes as a link that carries the fingerprint:

```
opentown://play.example.com:47600/?fp=<sha-256 of certificate>&invite=ABCDE-FGHJK
```

### TLS

On by default. Without it anyone on the path could read a player's token and become them.

- The server makes its own certificate on first start. No domain name or certificate authority is
  needed.
- Devices **pin** the fingerprint: from the invite link, or else the first one they see.
- TLS 1.2 or later, with forward-secret AEAD ciphers only; an RSA 3072 certificate valid ten years.
  `rotate-certificate` replaces it, after which every device needs to trust the new fingerprint.
- The load balancer passes TCP straight through, so TLS ends in the server.
- `VWORLD_TLS=off` exists for testing and private networks (a VPN). Invite links then end in
  `&tls=off`.
- Losing `/data/tls` changes the fingerprint and every device refuses the world until told to trust
  it again. It is in the backups.

### Version and map

`Session.Version` must be the same on server and device. The server learns its version from the game
it runs, so it is never configured by hand. A mismatch is refused with both numbers in the message.

The map is built into the game, so today the same version means the same map. The game should also
report a **map hash**, and the gateway refuses a device whose hash differs (change 14). Without it a
different map would show as garbled play, because the two ends refer to homes, lifts and coins by
their place in a list.

### Messages

Framing is unchanged: `int32` length, one byte of kind, then .NET `BinaryWriter` fields.

| Kind | Name | Direction | Fields, in order |
|---|---|---|---|
| 1 | Hello | device → player host | Unchanged. Not accepted by a vworld |
| 2 | Welcome | server → device | `byte` home. Unchanged |
| 3 | Refuse | server → device | `string` reason. Unchanged, so kicks and refusals already show |
| 4 to 7 | Input, State, Save, Sound | | Unchanged |
| 8 | Enter | device → gateway | `int32` version; `string` mapHash; `byte` credential (0 none, 1 token, 2 invite); `string` playerId; `string` secret; `string` playerName; `string` save |
| 9 | Admit | gateway → game | `int32` version; `sbyte` home (0 to 3, -1 any); `string` save (empty for a newcomer) |
| 10 | Credential | gateway → device | `string` worldId; `string` worldName; `string` playerId; `string` role; `string` token (empty if unchanged) |

## 3. Identity and access

There are no accounts. A world knows a player by a random id and a secret token that it issued, and
a device keeps both.

- An owner makes an **invite code** (10 characters, single use by default, expires in a week).
- The first join with it creates the member and returns a 256-bit token. The server stores only a
  hash of the token and of each code.
- A new or lost device: `invite --for <member>` makes a code that gives the same member a new token
  and cancels the old one.

A per-device keypair was considered and rejected: it needs signature code on both ends (Python's
standard library has none) and buys little over a token inside pinned TLS.

| Role | Gets |
|---|---|
| owner | Membership. The last owner cannot be removed, demoted or banned |
| admin | Membership |
| member | Membership: a kept character, and a home if assigned |
| guest | May play; nothing is kept; gives up their place when a member needs it |

Admin powers come from holding the **admin token** (that is, from having a shell on the server), not
from the role. `owner` and `admin` are recorded so that in-game administration can use them later.

| Control | How |
|---|---|
| Allow list | The member list itself. `access: invite` (default) admits nobody else |
| Open world | `access: open` also admits anyone, as a guest |
| Ban a member | Disconnects them and refuses their token |
| Ban an address | An IP or range; the only ban that means much against guests |
| Capacity | `max_players`, 1 to 4 |
| Guessing | After 10 failed attempts a minute an address is refused |

Limits on the game port, all in the server settings' `limits`. An address is one IPv4 address or one
IPv6 /64; the first five apply before the TLS handshake.

| Limit | Default |
|---|---|
| Connections waiting to be let in: all, and per address | 32, 4 |
| Connections open: all, and per address | 64, 8 |
| New connections a minute per address | 60 |
| Time for the TLS handshake, then for `Enter` | 10 s each |
| Joins a minute by one member | 20 |
| Size of `Enter`; of each later message | 64 KB; 128 bytes |
| Silence from a player before they are dropped | 10 s |
| Input from one player | 100 KB a second |

Every field of `Enter` has a length limit, and anything malformed closes the connection. Tokens are
256 random bits and invite codes 50; only their SHA-256 hashes are stored, and they are compared in
constant time.

### Threat model

| Attacker | Can | Cannot |
|---|---|---|
| Hostile client with no invite | Open a few connections per address; with many addresses, fill the 32 waiting places for seconds at a time | Reach the game, the admin API or the pages; guess codes at a useful rate |
| Hostile member | Play badly within the game's rules; send any legal input | Send anything but `Input` to the game; name another home; alter their stored character (`characters: world`); run script in an admin's browser with their name |
| Hostile member, `characters: bring` or `import` | Arrive with any cash and goods up to the game's limits | Choose the file name it is stored under on the server |
| Hostile network, TLS on, fingerprint known | Delay or drop traffic | Read or change it, or pose as the server |
| Hostile network on a first join by address only | Pose as the server (trust on first use) | The same after the first join, or with an invite link |
| Hostile network, TLS off | Everything: read tokens, play as anyone | |
| Hostile web page in an admin's browser | Send requests to the pages' port | Read a page or change anything: no session cookie goes with them, forms need the session's token and origin, and unknown host names are refused |
| Someone who can reach the pages but has no token | Try five tokens, then wait 15 minutes | Guess a 256-bit token |
| Hostile world admin | See members' addresses and names; edit their characters; give themselves any member's token; see the character a device sends on joining; download backups, with the private key | Reach the device's files or other worlds' tokens (change 11) |
| Compromised game process | Anything the control plane can: it runs as the same user and can read the data and the admin token | Use the task's cloud credentials by their environment variables, which it is not given |

Change 11, which stops a hostile host writing files on a joined device, is in the game as of this
writing.

Not defended: network floods (use the cloud's protection), and anyone with access to the server's
disk or cloud account.

## 4. World state

```
/data
  world.json          settings, members (role, home, ban, token hash), invites, address bans
  characters/<id>.json  one per member, in the game's CharacterSave format
  tls/cert.pem, key.pem
  admin.token         only when no token is supplied
  audit.jsonl         who did what; rolls over at 1 MB, one old file kept
  backups/*.tar.gz
  lock                stops a second server using the same data
```

**Kept:** membership, homes, and each character: looks, clothes, cash, items, finished missions, home
furnishings and vehicles. **Not kept:** the town itself (traffic, coins, fish stocks, wrecks), which
starts afresh with the game. The game has no time of day to keep; its only clock drives traffic
lights. As today, a member's furnishings and vehicles leave the town when they do.

Characters are held by the server (`characters: world`, the default) so nobody can edit their own
cash between visits. The other choices:

| `characters` | First visit | Later visits | Device's own save |
|---|---|---|---|
| `world` | A newcomer | The server's copy | Untouched |
| `import` | What the device brought | The server's copy | Untouched |
| `bring` | What the device brought | What the device brings | Updated, as with a player host today |

The game reports a character every two seconds, so a crash of the game loses up to that.

**Writing.** One process owns the data. Files are written beside the old one and swapped in. A lock
file stops a second server, which matters when a rolling update would overlap two tasks.

**Schema.** `world.json` carries `schema: 1`. A server refuses a schema it does not know and leaves
the file alone; upgrades of old schemas belong in `store.validate`. Characters carry the game's own
`CharacterSave.Version`.

**Backup.** A backup is `world.json`, characters and certificate in one archive in `backups/`. The
server makes one when the newest is over a day old (`backup.every_hours`, 0 for never) and keeps the
last 14 it made itself (`backup.keep`); ones made by hand are never pruned. A restore runs with the
server up: everyone is disconnected, the world as it was is backed up first, then the archive is put
back. Backups on the same disk do not survive losing the disk: the AWS templates have the volume's
own backups and an optional copy to S3 (runbook). A backup contains the certificate's private key;
treat it as a secret.

## 5. Homes and capacity

The game has four fixed homes, and a player is always in one. So four players at once, however many
members a world has.

- A member **assigned** a home always gets it. Unassigned players are never put in an assigned home.
- Several members may be assigned the same home; only one can be on at a time.
- A guest in the way of a member is disconnected.
- Assign all four and only those members (and nobody unassigned) can ever join.

Admins number homes 1 to 4; the protocol numbers them 0 to 3.

To have more players than homes (change 16), the game must stop treating the two as one:

| Today | Needed |
|---|---|
| `Player.Index` is `Home.Index`, and picks colour, shirt, marina slip and door | A player number separate from an optional home |
| `AddPlayer` fails without a free home | Shared homes, or a lodging for the homeless |
| `State` identifies a player as `1 + Index` | A wider player number (protocol change) |
| Map arrows and homes are sized by `MaxPlayers` | Separate limits for players and homes |
| Gateway picks one of `HOMES` | Capacity separate from homes |

Server load grows with players too: each gets their own view of the town described 20 times a second.

## 6. Maps

A world names its map in `world.json` (`settings.map`). Only `default` exists: the town built by
code plus `Resources/Maps/central.json`.

The direction in `docs/world-model.md` is a `TownMap` file that a single builder reads. When that
exists, a world's map is a file in `/data/maps/<name>.json`:

1. The control plane passes its path to the game in the game config.
2. The game reports its name and hash in the status file.
3. A device whose `Enter` hash differs is sent the file (a new message, a few hundred kilobytes) and
   builds that town. A device whose game cannot build it (older version) is refused.

Until then, a device without the server's map is refused: update the game. Saves will need to record
which map their homes and vehicles belong to once there is more than one.

## 7. Admin interface

Two ways in, both loopback only, both calling the same code (`vworld/admin.py`). Every action that
could change something is written to the audit log with who did it: `api <address>` or
`admin <address>` (or the load balancer's identity and the address).

### Management pages (port 47802)

| Page | Shows | Does |
|---|---|---|
| Overview | World, address, link format, game state and uptime, protocol version, players, certificate, last backup, disk | |
| Players | Members with role, home, last seen, online; guests; address bans | Kick, ban, unban, set role and home, new code, remove |
| Invites | Unused invites | Create (role, home, uses, expiry), revoke; the full link is shown once |
| Settings | Name, access, character mode, capacity, walkers, drivers, map | Saves them; says when the game needs a restart |
| Operations | Backups | Save, restart game, back up, download, restore (type `RESTORE`), replace certificate (type `ROTATE`) |
| Logs | The last 2,000 log lines, by level | |
| Audit | Recent actions | |

Plain HTML that works without JavaScript; one script adds a confirm prompt and a copy button.

**Signing in.** The admin token is exchanged for a session cookie (`HttpOnly`, `SameSite=Strict`,
`Secure` when a trusted proxy says the browser used TLS). Sessions are held in memory, end after 15
idle minutes or 8 hours, and are dropped by a restart. Five wrong tokens lock an address out for 15
minutes. Every form carries a per-session CSRF token, and a form sent from another origin or to an
unexpected host name is refused. Pages are sent with a Content-Security-Policy that allows only the
server's own script and style, no framing and no caching, and all output is escaped.

**Reaching them on AWS**, in order of preference:

1. **No exposure (recommended).** Forward a port through Session Manager (`ECS Exec`) or
   `kubectl port-forward`. Access is then governed by IAM, and nothing new listens to the network.
2. **An Application Load Balancer** with TLS, an allow-listed range and Cognito (or OIDC) sign-in,
   made by the ECS template when given a certificate. With `ui.alb_mode: require` the server checks
   the load balancer's signed `x-amzn-oidc-data` header (signature, signer ARN, expiry, and
   `alb_users` if set) and **still asks for the admin token**. With `accept`, which needs
   `alb_users`, that identity is the sign-in. Connections from loopback never need the header: they
   already came through a shell or a forwarded port.

Behind a load balancer the server's own settings are `ui.host 0.0.0.0`, `ui.allow_remote`,
`ui.hosts`, `ui.trusted_proxies` and `ui.alb_*`. The server will not bind either port beyond loopback
without `allow_remote`.

### CLI and API (port 47800)

`vworld <command>` inside the container (`kubectl exec`, `ecs execute-command`, `docker exec`) calls
the API on loopback with `Authorization: Bearer <admin token>`.

| CLI | API |
|---|---|
| `status` | `GET /v1/status` |
| `members` | `GET /v1/members` |
| `invite [name] --role --home --uses --hours --for` | `POST /v1/invites` |
| `invites`, `revoke <id>` | `GET /v1/invites`, `DELETE /v1/invites/<id>` |
| `role`, `home`, `kick`, `ban`, `unban <member>` | `POST /v1/members/<member>/<action>` |
| `remove <member> --yes` | `DELETE /v1/members/<member>` |
| `ban-address`, `unban-address` | `POST`, `DELETE /v1/bans` |
| `set <setting> <value>`, including `name` | `POST /v1/settings` |
| `save` | `POST /v1/save` |
| `backup`, `backups`, `restore <file> --yes` | `POST`, `GET /v1/backups`, `POST /v1/restore` |
| `rotate-certificate --yes` | `POST /v1/rotate-certificate` |
| `logs [--level]`, `audit` | `GET /v1/logs`, `GET /v1/audit` |
| `restart-game`, `shutdown` | `POST /v1/restart-game`, `POST /v1/shutdown` |

`health` asks the health port instead. Under an orchestrator `shutdown` only restarts; to stop a
world, scale it to zero.

**The admin token** comes from `VWORLD_ADMIN_TOKEN` (how ECS and Kubernetes inject a secret), or a
file named by `VWORLD_ADMIN_TOKEN_FILE`, or one made in `/data/admin.token`. It must be at least 16
characters and is never logged. Changing it takes a restart. Treat it, and shell access to the
container, as full control.

**Configuration** is in two places. Server settings (ports, TLS, game binary, limits, pages, backups)
are read at start from `VWORLD_CONFIG` and the environment; `vworld/config.py` lists them all. World
settings (name, access, characters, capacity, traffic) live in `world.json`.

| Environment | Meaning |
|---|---|
| `VWORLD_CONFIG` | Server settings file |
| `VWORLD_DATA_DIR`, `VWORLD_RUN_DIR` | Where the world is kept; scratch files |
| `VWORLD_WORLD_NAME` | Name given to a new world |
| `VWORLD_PUBLIC_ADDRESS` | `host:port` written into invite links |
| `VWORLD_TLS` | `on` or `off` |
| `VWORLD_GAME_BINARY` | The Unity server program; empty runs the stand-in |
| `VWORLD_UI_HOST`, `_ALLOW_REMOTE`, `_HOSTS`, `_TRUSTED_PROXIES` | Where the pages listen and for whom |
| `VWORLD_UI_ALB_MODE`, `_ALB_ARN`, `_ALB_USERS` | Trusting a load balancer's identity |
| `VWORLD_BACKUP_HOURS` | How old the newest backup may get |

## 8. Game-side changes

Written when `Session.Version` was 6; it was 13 when this work began and is 14 with these changes. The
server takes the number from the game's heartbeat. **A** is needed for a real town to run under the
server, **B** for a player to join it.

The contract the game must keep is what `Server/standin/game.py` does.

### A: run headless

**1. A server build.** (Required.) In `Assets/Editor/Builder.cs` add `LinuxServer()`:
`BuildPipeline.BuildPlayer` with `target = BuildTarget.StandaloneLinux64`,
`subtarget = (int)StandaloneBuildSubtarget.Server`, the enabled scenes, and
`locationPathName = "Server/gameserver/OpenTownServer.x86_64"`; exit 0 or 1 as `Ios` does. Use the
Mono scripting backend, which cross-builds from a Mac.

**2. Flags and config.** (Required.) New `Assets/Game/VWorld.cs`, a serialisable class read with
`JsonUtility`: `int port; string bind; string status; int frameRate; string map; int walkers; int
drivers`. The server is started as
`OpenTownServer.x86_64 -batchmode -nographics -logFile - -vworld -config <path>`. In `Game.Launch`,
when `-vworld` is present: load the file into a static `Game.Server`; set `Saves.Folder = null`
(the server never reads or writes local characters), `Joining = null`, `Session.Port = port`,
`Application.targetFrameRate = frameRate` (in place of the fixed 60), and ignore `-host` and `-join`.

**3. No local player.** (Required.) When `Game.Server` is set:
- `Awake`: skip `SyncPlayers()` and the `Notice` line (`Mine` is null); call
  `Populate(walkers, drivers)`; spawn the moorings as now; call `Net.Host(true)`.
- `Update`: skip `SyncPlayers()`, `CaptureMouse()` and the autosave.
- `AddPlayer(Peer remote, int? home = null)`: with a home given, use `Layout.Homes[home]` only if it
  is free, else return null.
- Search for other uses of `Mine` and `Players[0]` that assume somebody is local.

**4. Hosting.** (Required.) In `Session.Host`: listen on `Game.Server.bind` (not `IPAddress.Any`) and
make no beacon. In `Serve`: skip the announcement block when `beacon` is null (it reads
`game.Mine.Look.Name`, which would throw). If the port cannot be opened, log and
`Application.Quit(1)` so the control plane sees it.

**5. Admit.** (Required.) Add `Enter = 8, Admit = 9, Credential = 10` and raise `Session.Version` to
14. In `Serve`, when `Game.Server` is set, accept **only** `Admit` from
a new peer: read `int32 version`, `sbyte home`, `string save`. As `Admit()` does now, but call
`game.AddPlayer(peer, home < 0 ? null : home)`, refuse with "That game is full" or the version
message, and load the save only if not empty. A player host must ignore `Admit`, or a device on the
local network could choose its home.

**6. Heartbeat.** (Required.) Once a second (`Time.unscaledTime`), write to `status`:
`{"version": Session.Version, "map": "default", "mapHash": "", "players": <count>}`. Write
`status + ".new"` then move it into place. The control plane treats the game as ready while this file
is fresh, and kills a game that stops writing it for 15 seconds or has not written it within 120.

**7. No sound or screen.** (Required: verify.) Skip local playback in `Sound.Play`, `Sound.Loop` when
`Game.Server` is set, but still raise `Sound.Shared`, which is how devices hear. Check in the first
server build that cameras, `MapView`, static batching, `Resources` materials and the Input System
behave with `-nographics`; this has not been tried.

### B: let a player join

**8. Speak vworld.** (Required.) In `Session`, a second way of joining, alongside `Hello`:
- After connecting (TLS, change 10), send `Enter` with the fields in section 2: version, map hash or
  empty, then either `1, playerId, token` or `2, "", inviteCode`, or `0, "", ""`; the character's
  name; `game.Record(Mine)` as built in `Game.Join`.
- In `Follow`, handle `Credential`: if the token is not empty, **save it at once** (change 9). The
  invite is spent by then.
- `Refuse`, `Welcome`, `State`, `Sound` and `Save` work as now.

**9. Remember worlds, and a way in.** (Required.)
- `persistentDataPath/Worlds.json`: a list of `{address, worldId, playerId, token, fingerprint,
  name}`.
- In `Panels.Network`, in place of the relay's rows: "World server" (address, `host` or `host:port`,
  default port 47600, **limit 128** — load balancer names are long), "Invite code", "Join world", and
  a row per remembered world.
- Accept an `opentown://` link in the address row and in `-join`, taking host, port, `fp` and
  `invite` from it.

**10. TLS in `Link`.** (Required for the internet; test with `VWORLD_TLS=off` first.) Wrap the socket
in `SslStream`, with a validation callback that compares the SHA-256 of the certificate's raw bytes
with the remembered or invited fingerprint, and remembers it the first time. `Link.Receive` uses
`socket.Available` and `DataAvailable`, which mean nothing under TLS: keep one `ReadAsync` pending,
collect it each frame when complete, and treat a zero-length read as closed. Check `SslStream` on
iOS early.

**11. Never trust a file name from the network.** (Required, and worth doing now regardless of
vworld.) In `Session.Keep` and `Saves`, accept a save `Id` only if it is 32 hex digits, and in `Keep`
only if it is the `Id` this device brought or one it made.

**12. No saves mid-shift.** (Required.) In `Session.Late`, do not send `Save` while
`peer.Player.Job != null`: borrowed goods would be stored in the world. `Game.Save` already does this
for local players.

### Later

| # | Change |
|---|---|
| 13 | `ReadInput`: reject NaN and infinity. The gateway already does; player hosts would benefit |
| 14 | Map hash: SHA-256 of `central.json` (line endings normalised), in the status file and `Enter` |
| 15 | Pause traffic and townspeople while nobody is connected, to save CPU |
| 16 | More players than homes (section 5) |
| 17 | Load a map from a file and send it to joining devices (section 6) |
| 18 | In-game admin for owners and admins |
| 19 | PlayMode tests: admit into a chosen home, refuse a taken one, join by `Enter` against the stand-in |

## 9. Sizing and cost on AWS

**Unmeasured.** Nobody has run the game headless. A first guess for one world with four players:
**2 vCPU, 4 GB**. A Unity simulation leans on one core, so clock speed matters more than core count;
avoid burstable (`t3`) instances for long sessions. Measure after stage 1 and adjust.

Traffic is TCP, long-lived and both ways, so it goes through a **Network Load Balancer**: it passes
TCP through untouched, keeps the player's address, and gives a stable name while the task moves. An
Application Load Balancer only speaks HTTP.

**Estimates**, per month, us-east-1, on all the time, from list prices as recalled rather than looked
up. Check them before committing.

| Item | ECS Fargate | EKS |
|---|---|---|
| Compute | 2 vCPU, 4 GB task: about $72 | One `c6i.large` node: about $62 |
| Cluster | $0 | Control plane: about $73 (nothing extra on a cluster you already pay for) |
| Load balancer and public addresses | about $30 | about $25 |
| Storage and backups | EFS, under $2 | EBS 5 GB, under $1 |
| Logs, image store, secret | under $3 | under $3 |
| Data out | about $0.09/GB after the free allowance | the same |
| **Total before data** | **about $105** | **about $165 dedicated, $90 shared** |

Data out is perhaps 100 KB/s per player (also unmeasured): four players for four hours a day is
about 170 GB a month, roughly $10. Scaling the service to zero between sessions stops the compute
charge but not the load balancer's.

**Limits:** four players a world; one world per server process; one server per world.

## 10. Stages

| Stage | Work | Usable afterwards |
|---|---|---|
| 0. Done | Control plane, management pages, image, AWS templates, stand-in | Deploy it, make invites, check it end to end with the probe. No play |
| 1 | Changes 1 to 7; build the image with `--target unity` | A real town runs unattended in the cloud. Measure CPU, memory, traffic |
| 2 | Changes 8, 9, 11, 12, with TLS off | Friends on a VPN play in a persistent world |
| 3 | Change 10 | Play over the public internet |
| 4 | Changes 13 to 15, 19 | Sturdier and cheaper |
| 5 | Changes 16 to 18 | Bigger groups, other towns, in-game administration |

## Known gaps in the server

- Never run on AWS; see the runbook for what that leaves unverified.
- A player's link pins a certificate, and the game keeps the fingerprint it first saw for an address.
  After `rotate-certificate` (or losing `/data/tls`) each member needs a new invite link: a link with
  an invite replaces the remembered fingerprint and token; one without is refused.
- Changing the admin token needs a restart. There is one token, so the audit log tells admins apart
  only by address, or by identity behind a load balancer.
- A stolen `world.json` allows offline guessing of the 50-bit codes of unexpired invites.
- A distributed flood can still fill the 32 waiting places; there is no protection below that.
- The game process runs as the same user as the control plane and can read its data.
- Backups are not encrypted by the server; rely on the volume's and bucket's encryption.
- The pages have no TLS of their own: use port forwarding, or a load balancer that terminates TLS.
  Cookies on `localhost` are shared between ports, so another local web server is sent the session
  cookie.
- The image still has Python's Debian base: a shell and core tools, though no package manager.
- No metrics beyond logs and `status`. Log and audit pages hold only recent entries.
- `characters: bring` trusts the device, limited only by the game's own checks.
