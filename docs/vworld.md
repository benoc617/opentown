# OpenTown vworld: design

A server anyone can run that keeps a world going for players on the internet. This is the design;
`docs/vworld-runbook.md` is how to operate it.

**State of play.** The server (`Server/`) and the game's side of it (section 8) are built. On 2026-12-29
and 30 the AWS template was deployed for real in us-east-1: on-demand mode, ARM64 Fargate, a domain
behind CloudFront. Seen there:

- a cold start of 48 to 53 seconds, and an idle stop after which the task stayed stopped;
- the certificate, distribution and records made in under 8 minutes;
- ECS Exec working with the read-only root filesystem;
- two iPads claiming a world, asking to join and being approved, with real Game Center sign-ins checked by
  the server;
- a full tear-down and rebuild.

**Not yet tried on devices:** the waiting room, "Invite a friend", a tapped short link opening the game,
join-code rotation, restore. **Not yet run at all:** always-on mode, EKS, the copies to S3. Changes made to
the server and template since that deployment are tested only as the tests can: against a **stand-in**
game and fake AWS clients, with the template linted.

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
worlds, accounts of our own, saving the town itself (traffic, coins, fish), voice or text chat.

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
| 8080 | all | `/healthz` (server alive and its long-running tasks too), `/readyz` (the game is ready, nobody is being turned away, and no task has died). No data | To the load balancer only |
| 47800 | loopback | Admin API | Never |
| 47802 | loopback | Management pages | By port forwarding, or a load balancer with its own sign-in (section 7) |
| 47610 | loopback | Gateway to game, unencrypted | Never |

All of it is one container: the control plane is process 1 and starts the game as a child.

### Why the gateway sits in front of the game

The alternative was to have the game check players itself and ask the control plane about them. The
gateway was chosen because:

- Identity, invites, join requests, bans and rate limits live in one small program that is tested without Unity.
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
elliptic-curve verification). Apple's RSA signature is checked in Python: verifying needs only a
modular power.

The one thing the server calls out to is Apple, over HTTPS (TCP 443), for the Game Center
certificate. The base image has the certificate authorities for it; the ECS security group and the
EKS NetworkPolicy already allow 443 out and nothing is opened beyond that (and DNS, and EFS or the
pod's credentials).

### Joining

1. The device opens TLS to `host:47600` and checks the certificate's fingerprint.
2. It sends `Enter`: game version, who it is, and its Game Center proof, token or invite code.
3. The gateway checks version, map, identity and bans. Someone who has to ask first goes to the
   **waiting room** (below); everyone else goes straight on.
4. It checks space and picks a home.
5. It connects to the game and sends `Admit` (home and character). The game answers `Welcome`.
6. The gateway sends the device `Credential` (with a new token, if an invite or the claim link was
   redeemed), then
   `Welcome`. From there the protocol is exactly today's: `Input` up, `State` and sounds down.
7. On leaving, the gateway sends the game one "nothing pressed" input and waits 2.5 seconds, so the
   last change to the character is kept.

An address ban is looked at again at step 4, so one made while a join is on its way still stops it. A game
that doesn't answer `Admit` within 5 seconds gets the device "The world didn't answer. Try again in a
moment", and nothing is spent.

A member plays from one device at a time: a second is refused "You are already in this world". The one
exception: a connection that came with a token or code (**privileged**, section 3) replaces the same
member's visit that came on a Game Center proof alone, which is told "You signed in to this world on
another device".

### A world that can't work

It says so and stops, with exit status 3, rather than run on:

- the game doesn't become ready within `game.startup_timeout` (120 s);
- the game fails 3 times in a row without staying up 60 seconds (restarts an admin asks for don't count);
- a task the server can't do without dies: accepting connections, watching for an empty world, running
  or watching the game.

`/readyz` also fails when any long-lived task has died. What runs the server decides what follows: an ECS
service or Docker's `restart: unless-stopped` starts it again; on demand the task stays stopped, and the
wake endpoint answers `failed`.

### The waiting room

For a good Game Center proof from someone who is not a member, on an `access: invite` world. The join
request is recorded (section 3), and then:

- **Nobody can answer** (no privileged owner or admin is playing): the device is sent one `Wait`, so it
  learns the world's name, then `Refuse` "Asked to join. Nobody who can let you in is playing right now.
  Try again when they are".
- **Somebody can:** the connection is held. `Wait` says "Waiting for <name> to let you in" (an owner
  before an admin) and is sent again every `wait_beat_seconds` (4), so the device knows the server is
  still there. Owners and admins are sent `Pending` as before.

A held connection ends one of these ways:

| When | The device gets |
|---|---|
| The request is approved or linked to a member, from the game, pages, CLI or API | Admitted on the same connection (steps 4 to 6), as that member signing in with Game Center: an empty token in `Credential` |
| Declined | `Refuse` "The owner said no" |
| Blocked, or its address banned | `Refuse` "You are banned from this world" |
| The last privileged owner or admin leaves, or `wait_minutes` (5) pass | `Refuse` "Still waiting for the owner to say yes. Try again later" |
| The same Game Center id knocks again | The older connection gets that same "Still waiting…" |
| The world restarts, restores or shuts down | `Refuse` with that reason |
| The game crashes or hangs and is restarted | `Refuse` "The world is restarting" |
| It hangs up, or sends anything | Closed |

However it ends without a yes, other than a decline or block, the request stays. Approved later, the
player is simply a member next time.

A player finds a world by its **address**, given to them by its owner. There is no directory
of worlds and no lookup by name. An invite also comes as a link that carries the fingerprint:

```
opentown://play.example.com:47600/?fp=<sha-256 of certificate>&invite=ABCDE-FGHJK
```

The **world link** is the same without the invite, for a Game Center player who will ask to join
(`vworld world-link`, the overview page, and the `Roster`, so an owner can send it from the game). A world with a domain writes short links instead
(section 10).

### TLS

On by default. Without it anyone on the path could read a player's token and become them.

- The server makes its own certificate on first start. No domain name or certificate authority is
  needed.
- Devices **pin** the fingerprint: from the invite link, or else the first one they see.
- TLS 1.2 or later, with forward-secret AEAD ciphers only; an RSA 3072 certificate valid ten years.
  `rotate-certificate` replaces it, after which every device needs to trust the new fingerprint.
- The load balancer passes TCP straight through, so TLS ends in the server.
- `VWORLD_TLS=off` exists for testing and private networks (a VPN). Invite links then end in
  `&tls=off`. A world with a wake URL adds `&wake=…&key=…` (section 10).
- Losing `/data/tls` changes the fingerprint and every device refuses the world until told to trust
  it again. It is in the backups.

### Version and map

`Session.Version` must be the same on server and device. The server learns its version from the game
it runs, so it is never configured by hand. A mismatch is refused with both numbers in the message.

The map is built into the game, so today the same version means the same map. The game should also
report a **map hash** (not done), and the gateway refuses a device whose hash differs. Without it a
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
| 8 | Enter | device → gateway | `int32` version; `string` mapHash; `byte` credential (0 none, 1 token, 2 invite, 3 Game Center); `string` playerId; `string` secret; `string` playerName; `string` save |
| 9 | Admit | gateway → game | `int32` version; `sbyte` home (0 to 3, -1 any); `string` save (empty for a newcomer) |
| 10 | Credential | gateway → device | `string` worldId; `string` worldName; `string` playerId; `string` role; `string` token (empty if unchanged); `string` character mode for this visit (`world`, `import` or `bring`) |
| 11 | Pending | gateway → device | `int32` count; then for each, `string` id, `string` name. To privileged owners and admins (section 3), right after their `Credential`, whenever the list changes, and after a `Decide` that was not acted on |
| 12 | Decide | device → gateway | `string` id; `bool` approve. Handled by the gateway |
| 13 | Manage | device → gateway | `string` action; `string` target; `string` value. Up to 512 bytes. Handled by the gateway |
| 14 | Roster | gateway → device | `string`, the world as JSON (section 7). To privileged owners and admins. Empty once, when the connection stops being entitled to it |
| 15 | Told | gateway → device | `bool` ok; `string` message a player can read. One for every `Manage` from an owner or admin, or from a member who came in on a Game Center proof alone |
| 16 | Wait | gateway → device | `string` worldName; `string` message a player can read. To someone in the waiting room, again every few seconds. The device keeps the connection open |

`Credential` is also sent again, with an empty token, to everyone in a world when it is renamed, so
their screens say where they are.

**Refusals the game acts on.** These texts are part of the protocol: the game matches them, so they must
not change without a version bump. They are constants in `vworld/wire.py`, and a test holds them to
`Net.cs`.

| `Refuse` | The game then |
|---|---|
| "That invite code is wrong, used up or out of date" | Takes the invite out of its link |
| "That invite was withdrawn" | The same |
| Anything beginning "This world doesn't know this device" | Forgets the token it holds for the world |

A code that someone else is spending is refused "Someone is using that code right now; try again", which is
none of these: the code is still good.

**The device's clocks.** It gives a waking world 300 seconds (then "It didn't wake in time") and Game Center
120 seconds to answer. Joining, it waits through 25 seconds of silence for the first sight of the town
(each `Wait` starts that again, so this holds in the waiting room too); once it has seen the town, 6
seconds of silence ends the connection.

When the game lets a player go
without a `Refuse`, the gateway says "Lost touch with the town"; it says "The world is restarting" only
when the game process is going down. A `Save` is passed to the device only when the visit's character
mode is `bring`; the mode is read once, on admission, and a change to the setting applies to later
visits.

## 3. Identity and access

A player is identified by **Apple Game Center** and gets in by **asking to join and being approved**,
or straight away with an **invite code**. **Invite codes and tokens** also serve a device with no Game
Center. A member can have either or both.

### Who someone is, and what they may run

Game Center proves who someone is. Running the world needs something **this server** issued, because a
proof is not bound to any one server.

- A **token** is issued whenever an invite code or the claim link is redeemed, with or without a Game
  Center proof alongside. A member holds up to 4, one a device; a fifth drops the oldest.
- A connection is **privileged** if it came in with a token, or redeemed an invite or the claim link in
  that same `Enter`. Only a privileged owner or admin is sent `Pending` and `Roster`, or has `Decide`
  and `Manage` acted on.
- A connection that got in on a Game Center proof alone displaces nobody as an owner, and gives way to
  the same member's privileged one. It plays as that member, with an empty token in
  `Credential`. Its `Manage` is answered "To run this world from this device, join once with a code
  for it from the server's own pages", and its `Decide` is ignored.
- A **device code** adds a device: `invite --for` from the pages or CLI. The game has no way to ask
  for one: it is needed too seldom to earn a place in the menu.

### Game Center

It is on when the server setting `game_center.bundle_ids` names the game's bundle id (for example
`com.example.opentown`); with none, no proof can be checked.

1. The device sends `Enter` with credential 3: the player's `teamPlayerID` as `playerId`, their
   display name, and as `secret` the four things Apple's
   `fetchItems(forIdentityVerificationSignature:)` gives, joined by newlines: public key URL,
   timestamp (decimal milliseconds), salt (base64), signature (base64). A fifth line may follow: an
   invite code.
2. The server checks that the URL is https on a host ending `.apple.com` (port 443, no redirects, no
   query or fragment), fetches the DER certificate there with certificate checking on (5 s, 16 KB,
   cached by URL), and
   checks an RSASSA-PKCS1-v1_5 SHA-256 signature over `teamPlayerID` (UTF-8), bundle id (UTF-8),
   timestamp (8 bytes, big-endian) and salt. The bundle id is not sent: each configured one is tried.
3. A timestamp older than `game_center.max_age_minutes` (15) or more than 5 minutes ahead is refused.
4. A proof is taken once: its signature is remembered until it would be too old anyway.

A whole check has 8 seconds, and 8 may run at once. A ninth is told "Too many Game Center sign-ins at
once; try again": nothing is wrong with it, so it is not counted against the address and no lesser way in
(below) is taken instead.

**When a proof can't be checked**, for any other reason (no bundle ids, a bad or used or stale signature,
Apple unreachable), an invite code sent with it is redeemed as a plain invite: a token, and no Game
Center link. With no code, an `access: open` world takes the player as a guest; otherwise they are
refused.

The host rule is in the code and cannot be set: whoever may choose that host can sign in as anyone.
The fetch runs on threads of its own, so it holds up nobody else. A failed check counts against the
address's limit on failed attempts; being turned away because too many are running does not.

With a good signature:

| Who | Gets |
|---|---|
| A blocked Game Center id | "You are banned from this world" |
| A member with that id | In (bans, capacity, homes and character as with a token), but not privileged, with an empty token. A device code made for them is redeemed; any other code is left unspent |
| Anyone else, with a good invite code | A member, as the invite says (below), with a token |
| Anyone else, with a wrong or used-up code | "That invite code is wrong, used up or out of date". No request is made, and it counts as a failed attempt |
| Anyone else, `access: open` | In, as a guest |
| Anyone else, `access: invite` | A **join request** is recorded and they wait to be let in (the waiting room, section 2) |

A code sent this way is spent as any invite is (role, home, uses, expiry). A `--for MEMBER` code adds a
device to that member, and gives them the Game Center id if they have none; a link already made stays
until an admin unlinks it. Any request the player had waiting is dropped.

A request is an id, the Game Center id, the name, the address and the time. At most 20 wait, 2 from
one address, each for 7 days.

### Deciding

| Choice | Result |
|---|---|
| Approve | A member (role `member` unless said, a home if given) with that Game Center id and name |
| Decline | The request is dropped; they may ask again |
| Decline and block | The id goes on a list and cannot ask again until lifted |
| Link to a member | An existing member (made by an invite) gets the id and no longer needs their token |

Admins do any of these from the pages (linking asks for confirmation, naming both) or the CLI. In the
game, privileged online owners and admins are sent the waiting list (`Pending`) and can approve (as `member`, no home) or decline
(`Decide`). The gateway handles both itself; neither reaches the game process. A `Decide` from anyone
else, or for an unknown request, is ignored and logged; a member has at most `joins_per_minute` of
them a minute. A privileged owner or admin whose `Decide` was not acted on is sent the list again. Every decision is audited.

### The first owner

While no member is an owner, the server keeps a **claim link**: an invite for the role `owner`, for one
use, that never expires. It is made at start, its full `opentown://` link is in `<data_dir>/claim.txt`
(mode 0600), the overview page shows it and `vworld claim` prints it. With short links (section 10) the
file holds the short form, and `claim` and the page give both. Opened in the game on a device
signed in to Game Center, it links the owner; the file then goes. The log says only that there is no
owner and where to look, never the code. A new one is made if the certificate or public address
changes (with short links: if the join code or domain changes), if `claim.txt` is deleted, or if a restore
brings back a world without an owner. A claim link issued before a domain was added keeps its code. It is
not listed with the other invites.

Ownership is changed **only** from the pages, the admin API or the CLI. The one way a device becomes an
owner is by presenting a code made there (the claim link, or an invite with the role `owner`).

### Invite codes and tokens

- An owner makes an **invite code** (10 characters, single use by default, expires in a week).
- The first join with it creates the member and returns a 256-bit token. The server stores only a
  hash of each token and code.
- Another device: a device code, which gives the same member one more token. The other devices keep
  theirs.
- A lost device: `signout <member>` cancels all their tokens and disconnects them; then make a code.
  `unlink <member>` forgets their Game Center id.
- A code with several uses admits that many at once, each under a name of their own.
- A refused token's message begins "This world doesn't know this device"; the game drops its copy.

A per-device keypair was considered and rejected: it needs signature code on both ends and buys
little over a token inside pinned TLS.

### Roles and controls

| Role | Gets |
|---|---|
| owner | Membership, and running the world from the game. The last owner cannot be removed, demoted or banned |
| admin | Membership, join requests and part of running the world from the game (section 7) |
| member | Membership: a kept character, and a home if assigned |
| guest | May play; nothing is kept; gives up their place when a member needs it |

The rest (ownership, invites, address bans, restores, the certificate, logs) comes from holding the
**admin token** (that is, from having a shell on the server), not from the role.

| Control | How |
|---|---|
| Allow list | The member list itself. `access: invite` (default) admits nobody else |
| Open world | `access: open` also admits anyone, as a guest |
| Ban a member | Disconnects them and refuses their token and Game Center id |
| Block a Game Center id | Refuses it outright, member or not |
| Ban an address | An IP or range; the only ban that means much against guests |
| Capacity | `max_players`, 1 to 4 |
| Guessing | After 10 failed attempts a minute an address is refused, except with a valid token |

Limits on the game port, all in the server settings' `limits`. An address is one IPv4 address or one
IPv6 /64; the first five apply before the TLS handshake.

| Limit | Default |
|---|---|
| Connections waiting to be let in: all, and per address | 32, 4 |
| Connections open: all, and per address | 64, 8 |
| New connections a minute per address | 60 |
| Time for the TLS handshake, then for `Enter` | 10 s each |
| Joins a minute by one member | 20 |
| Size of `Enter`; of `Manage`; of each other later message | 64 KB; 512 bytes; 128 bytes |
| `Manage` and `Decide` together, a minute by one member | 20 (`joins_per_minute`) |
| Silence from a player before they are dropped | 10 s |
| Time held in the waiting room (`wait_minutes`), and between `Wait`s (`wait_beat_seconds`, at most 10) | 5 min, 4 s |
| Messages from one player | 100 KB a second |

Every field of `Enter` has a length limit (the secret: 128 bytes, or 2,048 for Game Center), and
anything malformed closes the connection. Tokens are 256 random bits and invite codes 50; only their
SHA-256 hashes are stored, and they are compared in constant time.

### Threat model

| Attacker | Can | Cannot |
|---|---|---|
| Hostile client with no invite | Open a few connections per address; with many addresses, fill the 32 waiting places for seconds at a time, or the 8 Game Center checks; make the server fetch from an `apple.com` address it chooses | Reach the game, the admin API or the pages; guess codes at a useful rate; make the server fetch from elsewhere |
| Game Center player nobody approved | Leave a request under any name; with several accounts and addresses, fill the 20 places until they lapse or are declined; hold one connection a request open while an owner or admin plays | Get in; approve anyone; ask again once blocked |
| Another server a player joins | Take the Game Center proof the player sent **it** and use it here once, within 15 minutes, to play as them (Apple's signature names no server) | Manage anything, even as an owner; get a token without a code; reuse a proof this server has taken; do so for a player who never joined it |
| Hostile member | Play badly within the game's rules; send any legal input | Manage anything; get anything but `Input` to the game; name another home; alter their stored character (`characters: world`); run script in an admin's browser with their name |
| Hostile admin, in the game, or a stolen or impersonated admin device | Approve or decline anyone waiting, give homes, kick and ban members; read the world link, with its wake key or join code | Act on an owner or another admin; change roles or settings |
| Hostile owner, or a stolen or impersonated owner device | Also open the world to guests, rename it, change its settings, make and unmake admins, ban and remove members with their characters, block, restart the game, make backups until the disk fills (20 a minute) | Make an owner; touch any owner; download, restore or delete backups; change the certificate; act unrecorded (audit log) |
| Someone who gets the claim link (from `claim.txt`, the pages or a message) before the owner uses it | Become the owner | Use it once there is an owner |
| Hostile member, `characters: bring` or `import` | Arrive with any cash and goods up to the game's limits | Choose the file name it is stored under on the server |
| Hostile network, TLS on, fingerprint known | Delay or drop traffic | Read or change it, or pose as the server |
| Hostile network on a first join by address only | Pose as the server (trust on first use), and so collect a Game Center proof | The same after the first join, or with an invite link |
| Whoever can alter a link, or the wake endpoint | Send a device to another host; decide which certificate a device that has never met the world pins | Replace a certificate a device already remembers for the world: the device refuses the server |
| Hostile network, TLS off | Everything: read tokens and proofs, play as anyone | |
| Hostile web page in an admin's browser | Send requests to the pages' port | Read a page or change anything: no session cookie goes with them, forms need the session's token and origin, and unknown host names are refused |
| Someone who can reach the pages but has no token | Try five tokens, then wait 15 minutes | Guess a 256-bit token |
| Hostile world admin | See members' addresses, names and Game Center ids; edit their characters; give themselves any member's token; see the character a device sends on joining; download backups, with the private key | Reach the device's files or other worlds' tokens |
| Compromised game process | Anything the control plane can: it runs as the same user and can read the data and the admin token. It is not given the admin token, wake key, join code or `AWS_` variables, but can read the control plane's (`/proc`) and so use the task's or pod's cloud role | Do more in the cloud than that role allows |

**A held connection is a resource.** Only a fresh Game Center proof with a recorded request gets one,
only while an owner or admin is playing, one a Game Center id. So there are at most as many as there are
requests (20, of which 2 can be recorded from one address), each for at most `wait_minutes`, each counted
in the open connections (64 in all, 8 per address), and dropped at the first byte it sends. It does not
count among the 32 waiting to send `Enter`. It takes no home and never reaches the game. It does keep an
on-demand world awake, but no longer than the owner who must be there.

A hostile host can't choose which file a joined device writes: the game keeps a character only under the
id the device brought.

Not defended: network floods (use the cloud's protection), and anyone with access to the server's
disk or cloud account.

## 4. World state

```
/data
  world.json          settings, members (role, home, ban, token hashes, Game Center id), invites,
                      join requests, address bans, blocked Game Center ids
  characters/<id>.json  one per member, in the game's CharacterSave format
  tls/server.pem      certificate and key, one file so they are replaced together
  admin.token         only when no token is supplied
  claim.txt           the owner's link, only while there is no owner
  audit.jsonl         who did what; rolls over at 1 MB, one old file kept
  refused.jsonl       what was refused to players in the game, apart so it can't push the rest out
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

**Writing.** One process owns the data. Files are written beside the old one and swapped in, and the
folder is synced. Characters holding numbers the game could not read (NaN, infinity, overflow) are
refused. A lock
file stops a second server, which matters when a rolling update would overlap two tasks.

**Schema.** `world.json` carries `schema: 1`. A member's single `token` becomes the list `tokens` when
read, and `cert.pem` with `key.pem` become `server.pem` at start; an older server reads neither. A server refuses a schema it does not know and leaves
the file alone; upgrades of old schemas belong in `store.validate`, which gives a world made before
Game Center its empty requests and block list. Characters carry the game's own
`CharacterSave.Version`.

**Backup.** A backup is `world.json`, characters and certificate in one archive in `backups/`. The
server makes one when the newest is over a day old, and another whenever it shuts down cleanly (idle
sleep, the ceiling, or an orderly stop) if any of those differ from the newest backup.
`backup.every_hours` 0 turns both off. It keeps the last 14 it made itself (`backup.keep`): on demand that
is the last 14 sessions that changed something, not 14 days. Ones made by hand are never pruned. A restore runs with the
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
- **An owner always gets in** with a token or code (on a Game Center proof alone, they are placed as any
  member is): reservations and `max_players` never exclude one. A guest makes way
  first, else the most recently arrived non-owner, who is told why. Only four owners in the four homes
  can fill a world against a fifth.
- A player who is leaving holds their home until the game has let them go (a few seconds); whoever needs
  it waits.
- Assign all four and only those members (and nobody unassigned) can ever join.

Admins number homes 1 to 4; the protocol numbers them 0 to 3.

To have more players than homes, the game must stop treating the two as one:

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
| Overview | The claim link while there is no owner; world, address, link format, the world link, whether Game Center is on, how many wait, game state and uptime, protocol version, players, certificate, last backup, disk | |
| Players | Waiting to join; members with role, home, last seen, online; guests; address bans; blocked Game Center ids | Approve, link, decline, block, unblock; kick, ban, unban, set role and home, new code, sign out, unlink, remove |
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
| `requests` | `GET /v1/requests` |
| `approve <request> --role --home`, `decline <request> [--block]` | `POST /v1/requests/<id>/<action>` |
| `link <member> <request>` | `POST /v1/members/<member>/link` |
| `unblock <game center id>` | `DELETE /v1/blocks` |
| `invite [name] --role --home --uses --hours --for` | `POST /v1/invites` |
| `claim` | `POST /v1/claim` |
| `world-link` | `GET /v1/world-link` |
| `invites`, `revoke <id>` | `GET /v1/invites`, `DELETE /v1/invites/<id>` |
| `role`, `home`, `kick`, `ban`, `unban`, `unlink`, `signout <member>` | `POST /v1/members/<member>/<action>` |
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

**A world may not be named "Local world"**: the game shows that at the foot of the map for a player's own
town, and a world by that name would pass for one. Accents, odd or invisible characters, extra or unusual
spacing, capitals and common Cyrillic or Greek look-alikes don't get round it. The setting is refused at
start, and so is a rename. A world already so called (an old file, or a restored backup) is renamed
"OpenTown world" when loaded, with a `world_renamed` log line.

**The game's output** is forwarded to the log (`game_output`), which on AWS is paid for by the byte. A
repeated line, with the stack trace that comes round with it, is written once and then counted
(`game_output_repeated`). Each start of the game may write `game.output_lines` lines (2,000); after that
only lines that look like errors pass, at most a quarter as many again, and the rest are counted
(`game_output_dropped`, when the game exits).

| Environment | Meaning |
|---|---|
| `VWORLD_CONFIG` | Server settings file |
| `VWORLD_DATA_DIR`, `VWORLD_RUN_DIR` | Where the world is kept; scratch files |
| `VWORLD_WORLD_NAME` | Name given to a new world |
| `VWORLD_PUBLIC_ADDRESS` | `host:port` written into invite links |
| `VWORLD_TLS` | `on` or `off` |
| `VWORLD_GAME_CENTER_BUNDLE_IDS` | Bundle ids whose Game Center sign-ins are taken, comma separated |
| `VWORLD_GAME_BINARY` | The Unity server program; empty runs the stand-in |
| `VWORLD_UI_HOST`, `_ALLOW_REMOTE`, `_HOSTS`, `_TRUSTED_PROXIES` | Where the pages listen and for whom |
| `VWORLD_UI_ALB_MODE`, `_ALB_ARN`, `_ALB_USERS` | Trusting a load balancer's identity |
| `VWORLD_BACKUP_HOURS` | How old the newest backup may get |
| `VWORLD_IDLE_MINUTES` | Stop the server this long after the last player leaves; 0 (the default) never (section 10) |
| `VWORLD_IDLE_WAKE_MINUTES` | The same when nobody has played since it started (5) |
| `VWORLD_IDLE_MAX_HOURS` | The ceiling: stop after this many hours whoever seems to be playing; 0 (the default) never (section 10) |
| `VWORLD_WAKE_URL`, `VWORLD_WAKE_KEY`, `VWORLD_WAKE_KEY_FILE` | The https URL that starts this world, and its key; both go into every long link |
| `VWORLD_LINK_BASE`, `VWORLD_JOIN_CODE`, `VWORLD_JOIN_CODE_FILE` | The start of a short link (`https://play.example.com/j/`) and the join code after it; with both, links are short (section 10) |

### Managing from the game

A privileged owner or admin who is playing is sent a `Roster`, right after `Credential` (and `Pending`)
and then whenever anything in it changes, at most once a second. One who stops being entitled is sent
an empty string, once.

```json
{"world": "name", "link": "https://play.example.com/j/XXXX-XXXX-XXXX", "access": "invite", "characters": "world", "max_players": 4, "walkers": 60, "drivers": 28,
 "restart_needed": false,
 "members": [{"id": "…", "name": "…", "role": "member", "home": 0, "online": true, "banned": false, "you": false}],
 "requests": [{"id": "…", "name": "…"}]}
```

Every field is always there. `home` is 0 for none, else 1 to 4. Members are owners, admins, members
then guests, by name, at most 200. `link` is the world's link with no invite, to send to a friend: the
short form with a domain, else the long one, else (no `public_address` and no wake URL, so only a
placeholder could be written) empty. Guests who are only visiting are listed with role `guest`, and can be
kicked.

The device sends `Manage` and is answered with one `Told`. The gateway does it all with the same code as
the admin API, and checks the role at the time of each message, so a demotion counts at once.

| Action | Target | Value | Admin | Owner |
|---|---|---|---|---|
| `approve` | request id | empty, or home `1`–`4` | Yes | Yes |
| `decline` | request id | | Yes | Yes |
| `block` | request id | | No | Yes |
| `kick` | member or guest id | | Members, guests, self | All but owners |
| `ban`, `unban` | member id | | Members, guests | All but owners |
| `home` | member id | `1`–`4` or `none` | Members, self | All but owners |
| `role` | member id | `admin`, `member`, `guest` | No | All but owners |
| `remove` | member id | | No | All but owners |
| `set` | `name`, `access`, `characters`, `max_players`, `walkers`, `drivers` | the new value | No | Yes |
| `save`, `backup`, `restart-game` | | | No | Yes |

Nobody can act on an owner this way, ban or remove themselves, or make an owner; an admin cannot give
anyone a home assigned to an owner. `Manage` from anyone else is logged and gets no answer (but see
section 3 for a Game Center proof alone). What an owner or admin does, or is refused, is in the audit
log as `game <name>`, refusals kept apart; instructions over the rate limit are answered but not
recorded.

## 8. How the game side is built

`Session.Version` is **18**; the server takes it from the game's heartbeat, and `Server/standin/game.py`
keeps the same contract as the game.

- **As the server's town.** `Builder.LinuxServer` (x86-64) and `Builder.LinuxServerArm` (ARM64) make the two
  Linux builds. The server starts one with `-batchmode -nographics -vworld -config <file>`; the file is
  `ServerConfig` (`Assets/Game/Worlds.cs`): port, bind address, heartbeat file, frame rate, map, walkers and
  drivers. Such a town has no local player and no saves, listens on loopback only, takes `Admit` and never
  `Hello`, and writes its heartbeat once a second.
- **As a player's device.** `Worlds` (`Worlds.cs`) reads links and keeps `Worlds.json`: for each world its
  address, name, token, certificate fingerprint and, for one that sleeps, wake address and key. `Waker`
  asks a sleeping world to wake. `Net.cs` speaks the messages of section 2 over TLS.
- **The game menu** has "World server", "Paste a link", "Invite code" (for a link without one),
  "Join <host>", and "Play in <name>" with a Forget button for each world remembered. Inside a world, an
  owner or admin has "Run <world>", which holds "Invite a friend".

Not done: a map hash in the heartbeat and `Enter`; pausing the town while nobody is connected; more players
than homes (section 5); maps loaded from a file (section 6).

## 9. Sizing and cost on AWS

**Not measured under load.** In a container on a Mac the ARM64 game used about 300 MB and a fifth of one
core with one player. One world with four players is given **2 vCPU, 4 GB**, which the AWS deployment
ran with two. A Unity simulation leans on one core, so clock speed matters more than core count; avoid
burstable (`t3`) instances for long sessions.

Traffic is TCP, long-lived and both ways, so it goes through a **Network Load Balancer**: it passes
TCP through untouched, keeps the player's address, and gives a stable name while the task moves. An
Application Load Balancer only speaks HTTP.

**Estimates**, per month, us-east-1, on all the time, from list prices as recalled rather than looked
up. Check them before committing.

| Item | ECS Fargate | EKS |
|---|---|---|
| Compute | 2 vCPU, 4 GB task: about $72 on x86-64, $58 on ARM64 | One `c6i.large` node: about $62 |
| Cluster | $0 | Control plane: about $73 (nothing extra on a cluster you already pay for) |
| Load balancer and public addresses | about $30 | about $25 |
| Storage and backups | EFS, under $2 | EBS 5 GB, under $1 |
| Logs, image store, secret | under $3 | under $3 |
| Data out | about $0.09/GB after the free allowance | the same |
| **Total before data** | **about $105 x86-64, $91 ARM64** | **about $165 dedicated, $90 shared** |

Data out is perhaps 100 KB/s per player (also unmeasured): four players for four hours a day is
about 170 GB a month, roughly $10. Scaling the service to zero between sessions stops the compute
charge but not the load balancer's. On-demand mode (section 10) has no load balancer.

### On demand

Same region and task size. **Every price here is recalled, not looked up.** Fargate on x86-64 is $0.04048 a
vCPU-hour and $0.004445 a GB-hour ($0.0987 an hour for the task), on ARM64 about $0.03238 and $0.00356
($0.0790). A public IPv4 address is $0.005 an hour, so an hour awake is **$0.104 (x86-64) or $0.084
(ARM64)**. A secret is $0.40 a month; EFS $0.30 a GB-month and its backups $0.05; ECR $0.10 a GB-month;
CloudWatch Logs $0.50 a GB taken in and $0.03 a GB-month kept; Lambda $0.20 a million calls and $0.0000167
a GB-second; data out $0.09 a GB after 100 GB free; a Route 53 hosted zone $0.50 a month.

Billed while asleep:

| Item | A month |
|---|---|
| Two secrets (admin token, wake key) | $0.80 |
| EFS, for a world of under 100 MB, and 35 days of backups | under $0.10 |
| Container image in ECR (size unmeasured; under 1 GB assumed) | under $0.10 |
| Logs kept; S3 copies if turned on | under $0.05 |
| Lambda, function URL, ECS cluster, security groups, load balancer | $0 (no calls, no balancer) |
| With a domain: the join code's secret; the hosted zone | $0.40; $0.50 |
| With a domain: CloudFront and its certificate | $0 within the free 1 TB and 10 million requests |
| **Total asleep** | **about $1, or $2 with a domain** |

A domain's registration is billed apart, by the year, at whatever its ending costs.

Awake time is play, plus for each session the idle minutes after it (10) and the start before it (about 1:
measured at 48 to 53 seconds). For `N` hours of play a week in `S` sessions, hours billed a month are
`4.35 × (N + S × 11 / 60)`.

| Play a week | Billed hours a month | Compute and address, x86-64 / ARM64 | **Total a month, without a domain** |
|---|---|---|---|
| 4 h in 2 sessions | 19 | $2.00 / $1.60 | **about $3 / $2.60** |
| 8 h in 3 sessions | 37 | $3.90 / $3.10 | **about $5 / $4** |
| 20 h in 7 sessions | 93 | $9.70 / $7.80 | **about $11 / $9**, plus data |
| Never asleep | 730 | $76 / $61 | about $77 / $62 |

Data out, at the unmeasured 100 KB/s a player, is 1.44 GB an hour for four: within the free 100 GB up to
about 15 hours of four-player play a week, and roughly $3 more at 20.

**Limits:** four players a world; one world per server process; one server per world.

## 10. On-demand mode

For a world played a few hours a week. The server stops when nobody is playing, and the game starts it
when somebody wants to join. There is no load balancer, so while asleep it costs about $1 a month
(section 9). The always-on mode is unchanged and remains the default.

```
 device ──HTTPS: wake?──▶ wake endpoint ──starts, watches──▶ one task (vworld + game)
    └──────TCP+TLS 47600, to the address the endpoint returned──────▶ ┘
```

- **The server stops itself.** With `idle.minutes` above 0 it shuts down that long after the last
  player leaves, or `idle.wake_minutes` after it started if nobody ever got in: the ordinary clean
  stop, then a backup if anything changed, and exit status 0. A join on its way in holds it off for at most
  30 seconds more; refused knocks put nothing off. Using the pages or CLI is not playing.
- **A ceiling for a world that hangs or miscounts.** With `idle.max_hours` above 0 (the template sets 12,
  `MaxAwakeHours`) it shuts down that long after it started even if it believes players are there, logs
  `max_awake_shutdown`, and tells them "This world has been up too long and is restarting". It is the
  backstop for what the empty check can't see; a player who is really there wakes it again by joining.
- **The host must leave it stopped.** An orchestrator that restarts whatever exits (a service,
  `restart: unless-stopped`) defeats this.
- **Readiness** is what `/readyz` says: the game is up and nobody is being turned away. It turns false
  the moment the server decides to sleep.

### Wake contract

Anyone can implement this for their own host. The game knows nothing else about it.

**Request:** `POST <wake URL>` over HTTPS, with `Authorization: Bearer <key>`, `Content-Type:
application/json` and the body `{"v": 1, "wake": true}`. `"wake": false` asks for the state and starts
nothing. For a short link the URL is `https://<domain>/w` and the bearer is the join code; the wake key is
taken there too.

**Response:** JSON `{"v": 1, "state": S, …}`. Unknown fields are ignored by both sides.

| `state` | With | Meaning |
|---|---|---|
| `asleep` | | Stopped. Only when `wake` was false |
| `starting` | `retry`: 1 to 30 | Asked to start, or still starting: ask again after that many seconds |
| `ready` | `host`, `port`; optional `fp` | A join to that address will be accepted now. `fp` is the SHA-256 of the world's certificate (DER), lower-case hex |
| `failed` | `message`: up to 200 characters a player can read; optional `retry` | It could not be woken |

| HTTP status | When |
|---|---|
| 200 | `asleep`, `starting`, `ready` |
| 401 | `failed`: the key is missing or wrong |
| 429 | `failed` with `retry`: starts are refused for a while |
| 5xx | `failed`: anything else |

The game polls with `wake: true` at the `retry` interval for up to 5 minutes, then connects to
`host:port` and checks the certificate's fingerprint as always. `host` must be a plain host name or
address; the answer is the only place the game takes a woken world's address from (a link's `at=` is not
read). The certificate a device **remembers** for a world is the only one it will accept, whatever a link
or a wake answer says, so the endpoint can send such a device elsewhere but not to a server that passes
for the world. A device that has never met the world pins the link's `fp`, failing that the answer's. A host in
front of the endpoint may answer in its own shape when overloaded (Lambda's throttle does); treat that as a
failure to ask again.

**Links.** A world with a wake URL writes its invite and claim links as

```
opentown://<name>:<port>/?fp=<hex>&invite=<code>&wake=<percent-encoded https URL>&key=<key>
```

`<name>:<port>` is only the world's identity on a device: `public_address` if set, else the wake URL's
host and the play port. The game never connects to it when `wake` is there.

### Short links

With a domain, the same links read:

```
https://play.example.com/j/XXXX-XXXX-XXXX#ABCDE-FGHJK
```

`XXXX-XXXX-XXXX` is the world's **join code**: 12 characters of `ABCDEFGHJKLMNPQRSTUVWXYZ23456789`
(60 bits), a second secret beside the wake key. Wherever it is read, hyphens and spaces are dropped and it
is upper-cased. After `#` is an invite or claim code, or nothing (the world link). A browser never sends
that part to a server. The device takes the host and join code from the link, asks `POST https://<host>/w`,
and gets the address and certificate fingerprint in the answer.

vworld writes this form when `wake.link` and the join code are both set. The CLI, API and pages also give
the long form (`long_link`), which older builds of the game need. A short link assumes TLS; it has no way
to say `tls=off`.

At the domain (CloudFront in front of the same function):

| Request | Answer |
|---|---|
| `POST /w` | The wake contract |
| `GET /j/<code>` | A page with one button, "Open in OpenTown", which goes to `opentown://<host>/j/<code>` plus the page's `#` part. It does not check that the code is this world's |
| `GET /.well-known/apple-app-site-association` | With `AppleAppIds`: those apps may open `/j/*` as universal links. Otherwise 404 |
| Anything else | 404 |

The pages load nothing from elsewhere, allow only their own script and style by hash, and send
`no-referrer`, `nosniff` and `no-store`. Universal links also need the associated-domains entitlement in
the game's build; without it the button does the handing over.

**Fingerprint.** To answer `ready`, the function opens TLS to the task's address on the play port, reads
the certificate and hashes it (2 s at most, on every `ready`, so a replaced certificate shows at once). It
needs no store, no new permission and no help from the task, and the address is the one EC2 gave. If
`PlayerCidr` keeps the function out, `fp` is left out, each `ready` takes 2 s longer, and the game trusts
the first certificate it sees, as for a typed address.

### On AWS

`Server/deploy/ecs/stack.yaml` with `Mode=on-demand`. There is no load balancer, target group,
listener or service. The task's security group admits 47600 from `PlayerCidr`. The wake endpoint is a
Lambda function URL (`deploy/ecs/wake.py`, copied inline into the template). Admin access stays on
Session Manager; the template refuses the admin load balancer in this mode.

The function keeps nothing of its own. Each wake call asks ECS for the family's tasks:

| It finds | It answers |
|---|---|
| A task running, its container health check passing | `ready`, with the task's public address |
| A task not there yet | `starting` |
| A task still stopping | `starting`; a new one waits, since two cannot share the world |
| None, the last having failed in its first 3 minutes, or exited as unable to work (status 3), under 30 s ago | `failed` |
| None, and fewer than `StartsPerHour` tasks begun in the last hour | Runs one, `starting` |
| None, and the cap reached | `failed`, 429 |

**Readiness.** In this mode the task's health check is `vworld health --ready` every 5 seconds, and
the function reads its result from ECS. It needs no route from the function to the world, so it works
with a narrow `PlayerCidr`; a TCP probe from Lambda would not. It lags by up to about 5 seconds each
way, so a device can rarely be told `ready` just as the world goes to sleep; asking again wakes it.

**One task.** Two callers who see the same history send `RunTask` the same `clientToken`, and ECS
starts one. Should two ever start (the token changes every 10 minutes, and every minute for 10 minutes
after ECS has had no room, so that the refusal is not answered again from the token), the world's lock file
makes the second exit.

**The start cap** counts tasks ECS still lists: AWS documents that stopped tasks are returned for at
least an hour, which is the window, so no other store is needed. Tasks started by hand count too.

**Hostname.** The endpoint returns the current address, so no DNS record is needed to play.

**A domain** (parameters `DomainName`, `HostedZoneId`, `AppleAppIds`; on-demand only, and the stack in
us-east-1, where CloudFront takes certificates from; the template refuses otherwise). It adds an ACM
certificate, a CloudFront distribution, A and AAAA alias records, and the join code's secret. An always-on
world has no short links: it has no wake endpoint to put at the name.

| Choice | Why |
|---|---|
| Managed cache policy CachingDisabled (`4135ea2d-…`), origin request policy AllViewerExceptHostHeader (`b689b0a8-…`) | Every request reaches the function, with its `Authorization` header, query and body; a function URL refuses another host name |
| No origin access control | Long links call the function URL directly, so it must stay public; a control would also sign over the `Authorization` header and need a body hash from the caller |
| An origin header, `x-opentown-domain` | Tells the function a request came by the domain. Faking it on the function URL only gets the public pages |
| `VWORLD_WAKE_URL` stays the function URL | Long links stay exactly as issued, and do not depend on the certificate, DNS or CloudFront. They do not survive rebuilding the stack; short links can (runbook) |

### What each secret is worth

| Secret | Lets its holder | Lasts | Revoked by | Can leak from |
|---|---|---|---|---|
| Wake key (long links) | Start the world, and learn its address and fingerprint | Until replaced | Replacing the secret | Chat history and previews, clipboard, a device |
| Join code (short links) | The same | Until replaced | Replacing the secret: every short link changes, long ones don't | The link's path: CloudFront access logs if turned on (the template leaves them off), browser history, chat previews |
| Invite code | Join, with the invite's role and home | One use and a week, unless said | `vworld revoke`; after use, ban or remove the member | After `#`, so no server log: browser history, chat history |
| Claim code | Become the owner | Until used; only while there is no owner | Using it, deleting `claim.txt` and restarting, or replacing the join code | The same, `claim.txt`, the pages |
| Device token | Play as that member, and run the world if owner or admin | Until signed out, or four newer devices | `vworld signout`, ban | The device; it is in no link |

**Claim links get a short form too.** The same one-use code rides after `#` in both forms, and the join
code beside it can do no more than the wake key that the long form carries.

**What a short link changes in the threat model.** A long link pins the certificate itself, so a hostile
or hijacked wake endpoint can send a device elsewhere but cannot pass for the world. A short link has no
fingerprint: a device that has never met the world trusts the one that came over HTTPS from the domain. Whoever controls the domain
(registrar, DNS, the AWS account, or a certificate authority that issues for it wrongly) could then pose as
the world, and collect the invite or Game Center proof the device sends. Keep the long form where that
matters. Without `fp`, a first join is trust on first use.

### A standalone task, not a service

| When this happens | Standalone task (chosen) | Service, set to zero from outside |
|---|---|---|
| The game crashes | vworld restarts it; players rejoin at the same address | The same |
| vworld or the container dies | The task stops and stays stopped; the next join wakes a new one | ECS replaces it unasked, at a new address players must ask the endpoint for anyway |
| It stops because it is empty | Nothing else to do | ECS treats the exit as a failure and starts another until something else sets the count to 0: another function and event rule, and a race |
| Fargate retires the task | As a crash | Replaced |

What is given up: automatic restart, rolling deployments and the deployment circuit breaker, and
`DesiredCount`. **An upgrade** is a stack update with the new `Image`: the next wake runs the newest
task definition. A running task keeps the old one until it stops, so stop it to upgrade at once. A bad
image shows as `failed` on the next wake; deploy the previous tag to go back.

### Who can spend your money

Anyone holding a link can start the world. Treat links as secrets. A join code guards it as the wake key
does: 60 bits, guessed only online, at the rate the function's concurrency allows.

| Guard | Default | Bounds |
|---|---|---|
| Wake key (48 random characters, constant-time check) | | Only link holders start it |
| One task | | Never more than one hour of one task per hour |
| `StartsPerHour` | 6 | How often it can be started |
| `IdleWakeMinutes` | 5 | How long a wake nobody joins lasts |
| `WakeConcurrency` | 2 | The function runs at most twice at once: a function URL then takes about 20 requests a second |

### The worst a day can cost

x86-64 / ARM64, at the defaults, prices as recalled. None of this counts the sleeping charges of section 9.

| What happens | Worst per day | What bounds it |
|---|---|---|
| A leaked short (or long) link, woken whenever the world sleeps and never joined | $1.50 / $1.20: awake 60% of the time | `StartsPerHour` 6 × (1 minute starting + 5 idle); one task. `StartsPerHour=2` makes it about $0.50 |
| A leaked invite, and someone stays connected | $2.50 / $2.00, plus about $0.80 of data for each connected player beyond the free 100 GB a month | One task, 4 players. `MaxAwakeHours` only forces a restart: revoke the invite, ban the member |
| A flood at the function URL, `WakeConcurrency` 2 | About $1.35 of Lambda and its logs | The reserved concurrency (a function URL takes 10 requests a second for each) |
| The same with `WakeConcurrency` 0 | About $0.70 for each unit of the account's Lambda limit: $7 at a limit of 10, **$700 at 1,000** | Only the account's limit |
| A flood through CloudFront, at 1,000 requests a second | About $95 ($1 a million requests, $0.085 a GB), and more in proportion | **Nothing here.** CloudFront charges for every request, throttled ones too; disabling the distribution stops it |
| Log growth from the game | Under $0.05 usually, about $0.70 if every line were the longest allowed | 2,500 lines a start, 6 starts an hour |
| Log growth from refused connections | About 17 MB ($0.01) for each attacking address | 60 connections a minute an address; nothing across many addresses |

If starts took 5 minutes or more, 6 an hour would keep the world up all the time. A link is what a stranger
needs for the first two rows; a flood needs only the URL. A flood also fills the function's places, so
honest wakes fail, and using up the hour's starts keeps honest players out for a while. Set a billing alarm
(runbook section 4).

To cut a leaked key or join code off, replace it (runbook section 4); every link of that form changes. `StartsPerHour=0` turns
waking off.

## 11. Stages

| Stage | Work | State |
|---|---|---|
| Control plane, management pages, image, AWS templates, stand-in | | Done |
| The game as the server's town (`-vworld`) | Both Linux builds | Done; run on AWS (ARM64) |
| Joining from a device, remembered worlds, TLS | | Done; tried with two iPads on AWS |
| Running the world from the game; the waiting room | | Done; the waiting room not tried on devices |
| Sturdier and cheaper | Map hash, pausing an empty town, rejecting NaN input on player hosts | Not done |
| Bigger groups, other towns | Sections 5 and 6 | Not done |

## Known gaps in the server

- On AWS, only on-demand mode with a domain has been run; see the runbook for what is unverified.
- The waiting room has been tried only with the tests' own device, and only for Game Center: a device
  without it needs an invite code.
- Someone waiting is not let in as a guest if the world is opened meanwhile; they get in on their next try.
- A player approved when the world is full, or their home in use, is refused on the held connection with
  that reason, and gets in later as a member.
- On demand: cold starts were 48 to 53 seconds with a small world. The game waits 5 minutes.
- A game that fails to start is reported `failed` only for 30 seconds after the task stops, to whoever
  is asking then.
- On demand: a world that goes to sleep in the seconds after saying `ready` refuses that join.
- On demand: after a hard crash EFS may hold the world's lock a little while, so an immediate wake
  could fail once. Not tried.
- A promoted player gets `Roster` only if privileged, and their `Credential` role is the old one until
  they rejoin.
- An existing member who opens the claim link on their Game Center device stays as they were; make them
  owner from the pages.
- Apple's signature is not bound to this server, so a server a player joins can use that player's proof
  here once, within the time window, and play as them.
- Used proofs are remembered in memory: after a restart a recent one works once more.
- A device that sends the same proof twice is refused the second time. Whether Game Center ever hands a
  game the same signature twice within 15 minutes has not been checked.
- A second device cannot join while the first is playing: one place a member.
- The display name is unverified; it is only what the device says. Check with the person before
  approving, above all as owner.
- The certificate fetched from Apple is trusted for coming over HTTPS from `apple.com`; neither its
  chain nor its dates are checked, though Apple's documentation asks for the chain to be.
- An open world takes unknown Game Center players as guests, so they never appear as requests.
- A device never replaces a certificate it remembers for a world because of a link or a wake answer.
  After `rotate-certificate`, or a rebuilt world without its old `/data/tls`, each device must press
  **Forget** on the world's row in the game menu and join again with a link.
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
