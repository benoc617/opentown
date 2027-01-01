# Runbook

How to test, build, run and import. Run everything from the repo root. The `unity` CLI (Homebrew
cask `unity-cli`) needs the editor closed on this project for `test` and `build`.

## Test

While working, the quick ones (about 70 tests, two minutes):

```bash
unity test . --mode PlayMode --non-interactive --no-color -- -testCategory '!Slow'
```

Before a commit, all of them (86 tests, about three and a half minutes):

```bash
unity test . --mode PlayMode --non-interactive --no-color
```

Results go to `test-results.xml` in the project, which git ignores; a temporary folder can be cleaned
mid-run and lose them. Sound is muted in batch mode. The exit code is 0 when all pass; failures are the
`result="Failed"` test cases in the XML. A compile error shows up as no results at all: look for
`error CS` in `Logs/Editor.log`.

Tests that only wait on the simulation (driving, traffic, a shift) run at four times speed: they are
named in `Brisk` at the top of `GameplayTests.cs`. The sixteen that still take four seconds or more
carry `[Category("Slow")]`. A test that waits for a connection uses `Arrive`, which gives up after
fifteen seconds, so a join that never comes fails its test and does not hang the run.

The server's own tests are separate and take about twenty seconds: `make -C Server test`.

### In parallel

```bash
Tools/test_parallel.sh 3                                 # shards; 4 if not given
Tools/test_parallel.sh 3 -- -testCategory '!Slow'        # further arguments go to `unity test`
```

Each shard runs on its own copy of the project in `Builds/test-shards/N`, with its own logs. The first
run clones `Library`; later runs keep it. Delete the folder to start afresh. Tests that open a port
carry `[Category("Network")]` and run in turn in shard 1; the rest are shared out by how long they took
last time. It exits non-zero if a test fails, a shard writes no results, or a test is not run.

On a 12-core Mac with 18 GB, with other work going on, three shards took about 2 min 15 s against six
minutes or more in one editor. Four were no faster. Each editor uses about 1 GB.

## Mac

```bash
unity build . --target StandaloneOSX -o "$PWD/Builds/Mac/OpenTown.app"
```

```bash
open -n Builds/Mac/OpenTown.app --args -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

Add `-host` to open the town to others at once, or `-join <address>` to start in someone else's
(`<address>` is an IP address on your network, or a world server's `opentown://` invite link). The player log is
`~/Library/Logs/DefaultCompany/OpenTown/Player.log`. Saves are JSON files under
`~/Library/Application Support/DefaultCompany/OpenTown/Characters`.

## iPad simulator

```bash
unity build . --target iOS --execute-method Builder.IosSimulator
```

```bash
xcodebuild -project Builds/iOS-Simulator/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -destination 'generic/platform=iOS Simulator' -derivedDataPath /tmp/opentown-ios ARCHS=arm64 ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO build
```

The app is then under `/tmp/opentown-ios/Build/Products/Release-iphonesimulator/`. Install and start
it on a booted simulator. The bundle ID is Unity's placeholder unless `OPENTOWN_BUNDLE_ID` is set (see the next section), in which case launch with yours:

```bash
xcrun simctl install booted /tmp/opentown-ios/Build/Products/Release-iphonesimulator/OpenTown.app
```

```bash
xcrun simctl launch booted com.Unity-Technologies.URP-Blank
```

## iPad or iPhone, a real device

The bundle ID and the Apple team ID are yours, so the build reads them from the environment and
neither is checked in. Set them once in your shell profile:

```bash
export OPENTOWN_BUNDLE_ID=<your.bundle.id> OPENTOWN_APPLE_TEAM=<your team ID> OPENTOWN_LINK_DOMAIN=<your world's domain>
```
`OPENTOWN_LINK_DOMAIN` is optional: with it, a tapped `https://<domain>/j/…` link opens the game
directly. The server must list the app for that domain too (the `AppleAppIds` stack parameter, as
`<team ID>.<bundle id>`), and iOS only checks that when the app is installed, so install after the
domain is serving it.


Prepare each device, in this order: the Developer Mode switch does not exist until the device has
been paired with a Mac that has Xcode.

1. Plug it into the Mac, unlock it and tap Trust.
2. Check the Mac sees it as paired (`xcrun devicectl list devices`). If it shows as unpaired, pair it
   and tap Trust again on the device:

```bash
xcrun devicectl manage pair --device <identifier>
```

3. On the device: Settings, Privacy & Security, scroll to the bottom, Developer Mode, on. It restarts;
   unlock it and confirm. Close and reopen Settings if the row isn't there.

It needs iOS or iPadOS 16 or later. Which Apple ID the device is signed in with doesn't matter. Then
export, and build with automatic signing, which registers the device with your account. Build once
per new device (`-destination 'id=<identifier>'`) so each is added to the profile; later builds don't
recompile:

```bash
unity build . --target iOS --execute-method Builder.IosDevice
```

```bash
xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -destination 'id=<identifier>' -derivedDataPath /tmp/opentown-ios-device -allowProvisioningUpdates -allowProvisioningDeviceRegistration build
```

List the connected devices, then install on each by its identifier:

```bash
xcrun devicectl list devices
```

```bash
xcrun devicectl device install app --device <identifier> /tmp/opentown-ios-device/Build/Products/Release-iphoneos/OpenTown.app
```

```bash
xcrun devicectl device process launch --device <identifier> <your.bundle.id>
```

To measure on a device, start the game attached with its statistics readout on. Every five seconds
it logs the frame rate, the worst frame, memory, and how much is in the town; the first line gives the
town's size. The device must be unlocked, and ending the command closes the game:

```bash
xcrun devicectl device process launch --console --terminate-existing --environment-variables '{"OPENTOWN_STATS":"1"}' --device <identifier> <your.bundle.id>
```

On a Mac the same readout is `-stats` on the command line, in `Player.log`. Crash and
memory-pressure reports are listed with `xcrun devicectl device info files --device <identifier>
--domain-type systemCrashLogs`.

First readings, 28 December 2026, iPad mini (A17 Pro) at 2266 x 1488: about 8 seconds to the first
frame; a steady 60 frames a second from the home through The Port to Columbia and Broadway, one
player, 136 townspeople and 33 vehicles; 320 MB in use and flat; one 250 ms hitch in two minutes.

Unity writes the bundle ID and team ID into `ProjectSettings/ProjectSettings.asset` whenever it
exports for iOS. Put the file back before committing:

```bash
git checkout ProjectSettings/ProjectSettings.asset
```

The first time the game looks for or hosts a town, the device asks to use the local network; allow
it on every device or they won't find each other.

## Measuring on a device

Three ways, cheapest first.

**The game's own readout.** The About page (game menu) shows memory in use and to spare, frame rate, and a
"Work" row: milliseconds a frame on the processor's main thread and on the graphics chip, and how many cores
are busy. A frame has 16.7 ms at 60 a second, so those say how much is to spare, which a frame rate pinned at
60 does not. A build also logs the same as a `VITALS` line once a minute. To read it from the Mac:

```bash
xcrun devicectl device process launch --device "<device name>" --terminate-existing --console --environment-variables '{"OPENTOWN_STATS":"1"}' <bundle id>
```

**The demo.** `-demo` on a desktop, or `OPENTOWN_DEMO=1` in the environment on a device, has the first player
play by themselves: walk to a car, drive it flat out across town through the traffic, get out, and start
again somewhere else, a minute a lap over four laps (`Demo.cs`). Nothing is saved. Use it for every
measurement, so two builds or two devices are compared over the same minute.

```bash
Builds/Mac/OpenTown.app/Contents/MacOS/OpenTown -demo -stats -logFile "$PWD/Logs/demo.log"
```

**Instruments.** Records what the system sees, with function names, with no change to the game:

```bash
OPENTOWN_BUNDLE_ID=<bundle id> Tools/profile_ipad.sh "<device name>" 30
```

It starts the demo on the iPad, records 30 seconds with the Game Performance template, and prints the
processor's time by thread and by function and how busy the graphics chip was
(`Tools/profile_summary.py`). The trace is kept in `Builds/traces` and opens in Instruments for the timeline.

- `xcrun xctrace list devices` must show the iPad under Devices, not Devices Offline. It is offline until
  Xcode itself has seen that iPad since it was last plugged in (`open -g -a Xcode` and wait; the first time
  it also fetches the device's support files, which takes a minute). The script does this itself. Installing
  and launching work without it; recording does not.
- Never edit the script while it is running: the shell reads it as it goes.
- The iPad must be awake and unlocked, and on a cable: recording over Wi-Fi has not been tried.
- The profiler slows the game while attached (a first trace showed two cores busy where the game alone
  keeps one), so read shares from it, and absolute times from the game's own readout.
- Other templates: "Time Profiler" for the processor alone, "Metal System Trace" for the graphics chip in
  detail, "Game Memory" for what memory is made of. The summary reads the first two of these tables from
  whichever template recorded them.

Unity's own profiler (time by script, physics and rendering inside the engine) needs a development build
and the editor connected to the device. It is not set up: there is no build entry point for it yet.

## Looking at the running game from the editor

```bash
unity open . && unity status --until-ready --project-path "$PWD"
```

```bash
unity command editor set_auto_tick
```

```bash
unity command editor.playmode start
```

```bash
unity command capture game_view -- --source screen --output-path Screenshots/shot.png
```

```bash
unity command editor.playmode stop && unity close "$PWD"
```

The first capture after entering play mode can be flat cyan while shaders compile; capture again.
`unity command script eval -- --code '...'` runs C# in the editor: set `OpenTown.Saves.Folder = null`
first so nothing touches real saves, and close the character list with `player.Open(null)` or it
covers the screen.

## Online play

Two copies on one Mac: start one with `-host` and one with `-join 127.0.0.1`. Across devices on one
network the host appears in the other's game menu. The game listens on TCP 47600 and announces itself
by UDP broadcast on 47601; macOS asks once whether to accept incoming connections.

Over the internet a town is run by a world server, not by a player: `docs/vworld-runbook.md` covers
setting one up. To join one:

- **On an iPad or iPhone with Game Center:** tap the world's link (`https://<its domain>/j/<code>`).
  The game opens, wakes the world if it is asleep, checks who you are with Game Center, and you wait at
  its door until an owner lets you in. After that it is "Play in <name>" in the game menu.
- **Anywhere, by hand:** copy the link, then game menu → **Paste a link** → **Join <host>**. The
  "World server" row takes typing; "Invite code" is for a code the owner gave you, which builds
  without Game Center (the ordinary Mac build) need.
- **From a command line:** `-join <link>`.
- **If a world's certificate has changed** (its owner rebuilt or re-keyed it), the game refuses it:
  press **Forget** on its row in the game menu, then join again with a link.

While you are in a world, the menu shows "Leave this world" in place of the joining rows, and for an
owner or admin "Run <world>": who is asking to join, members, settings, and "Invite a friend".

To run the game as a world server's town by hand (the server normally does this itself), give it a
config file naming a port, an address to listen on and a heartbeat file:

```bash
Builds/Mac/OpenTown.app/Contents/MacOS/OpenTown -batchmode -nographics -vworld -config /tmp/town.json
```

Raise `Session.Version` in `Net.cs` whenever what is sent changes, including the map: devices and
servers on different versions refuse each other.

A world that sleeps while nobody plays has a wake address in its link. The game asks it to start the
world, shows "Waking the world" with the seconds so far, and goes in by itself when it is up. If it
doesn't wake, the same screen says why and offers another try.

`Tools/e2e_world.sh` checks the whole path on this Mac after a Mac build: a stand-in wake address, the
real server with the real game as its town, a claim over TLS, a return by token, and a refusal after
the certificate is replaced.

### Game Center

A world server knows players by Game Center. That needs a build signed with the Game Center
entitlement, for a bundle id that has an app record in App Store Connect with Game Center on (only you
can make that record), on a device signed in to Game Center. It works: two iPads signed in, and a
server verified both with Apple (December 2026).

The App ID must be an explicit one with Game Center ticked (Certificates, Identifiers & Profiles →
Identifiers); Xcode's wildcard ID can't use it. A build signed under a different team from the one
already on a device won't install over it: delete the old app first (if the device forbids deleting
apps, Screen Time → Content & Privacy Restrictions → Deleting Apps → Allow).

- iPad and iPhone: the device build above adds GameKit and the entitlement itself.
- Mac: the ordinary Mac build is unsigned and has no Game Center; an invite code still gets it in. A
  signed one comes from an Xcode project:

```bash
OPENTOWN_BUNDLE_ID=YOUR.BUNDLE.ID unity build . --target StandaloneOSX --execute-method Builder.MacXcode
```

```bash
xcodebuild -project Builds/Mac-Xcode/OpenTown.xcodeproj -scheme OpenTown -configuration Release -derivedDataPath Builds/Mac-Xcode/derived -allowProvisioningUpdates DEVELOPMENT_TEAM=YOUR_TEAM CODE_SIGN_STYLE=Automatic CODE_SIGN_ENTITLEMENTS="$PWD/Tools/OpenTown-mac.entitlements" build
```

```bash
git checkout ProjectSettings/ProjectSettings.asset
```

The Mac steps are untested. After changing `Assets/Plugins/iOS/OpenTownGameCenter.mm`, rebuild the Mac
plugin with `Tools/build_gamecenter_plugin.sh`.

## Re-importing Central Square

`Assets/Resources/Maps/central.json` is generated. To change the district, edit
`MapData/cambridge/central-slice.patch.json` (junctions, streets, which buildings are special, where
the enterable shops stand) and run:

```bash
python3 Tools/osm_import.py MapData/cambridge/central-slice
```

It prints what it kept and dropped and writes a preview to `MapData/cambridge/central-slice.svg`.
Then run the tests: `CentralSquareIsBuiltFromTheMapSouthOfTheGrid` pins the building count and the
junction order.

The extract itself (`central-slice.json`, fetched 1 January 2027, widened to take in Kendall Square, Vassar Street and the railway) came from the Overpass API at
`https://overpass-api.de/api/interpreter` with this query; refreshing it means sending the same query
again and saving the answer under the same name:

```
[out:json][timeout:120][bbox:42.3560,-71.1100,42.3760,-71.0830];
(way[highway~"^(primary|secondary|tertiary|residential|unclassified|pedestrian|living_street)$"];
 way[building]; way[leisure~"^(park|pitch|playground)$"]; way[amenity=parking]; node[amenity][name]; node[shop][name];
 node[railway=station]; node[railway=subway_entrance]; way[railway=rail]; node[railway=level_crossing];);
out body geom;
```

Buildings mapped as relations are not fetched or read yet.

To take in more streets, `Tools/osm_streets.py` works out the junctions and stretches inside an outline from
the extract and adds them to the patch file, reusing the junctions already there:

```bash
python3 Tools/osm_streets.py MapData/cambridge/central-slice '[[470,-160],[840,-160],[840,104],[470,104]]'
```

It chooses by rule (main streets two-way, side streets one lane and one way, courts and estate roads left
out), so look at the preview afterwards and put right by hand what it got wrong.

Two more inputs sit beside the extract. Both are optional: without them the importer falls back on
OpenStreetMap's tags and then on rules.

The city's building records (not kept in the repository). This asks for building characteristics
only, never owners:

```bash
curl -s -G "https://data.cambridgema.gov/resource/waa7-ibdu.json" --data-urlencode '$select=address,latitude,longitude,exterior_style,exterior_walltype,exterior_rooftype,exterior_roofmaterial,exterior_numstories,exterior_wallheight,condition_yearbuilt' --data-urlencode '$where=latitude > 42.3575 AND latitude < 42.3725 AND longitude > -71.1100 AND longitude < -71.0905 AND exterior_walltype IS NOT NULL' --data-urlencode '$limit=50000' -o MapData/cambridge/assessing-fy2026.json
```

Roof colours from the state's aerial imagery (kept, as `roof-colours.json`). The second argument is
a folder outside the repository for the tiles it downloads, about 5 MB:

```bash
python3 Tools/roof_colours.py MapData/cambridge/central-slice /tmp/opentown-aerial
```
