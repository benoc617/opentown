# Runbook

How to test, build, run and import. Run everything from the repo root. The `unity` CLI (Homebrew
cask `unity-cli`) needs the editor closed on this project for `test` and `build`.

## Test

```bash
unity test . --mode PlayMode --non-interactive --no-color -o /tmp/opentown-tests.xml
```

About six minutes for the 77 tests. Sound is muted in batch mode. The exit code is 0 when all pass; failures are the
`result="Failed"` test cases in the XML. A compile error shows up as no results at all: look for
`error CS` in `Logs/Editor.log`. A test run that is interrupted can leave `Assets/InitTestScene*.unity`
behind; delete it.

## Mac

```bash
unity build . --target StandaloneOSX -o "$PWD/Builds/Mac/OpenTown.app"
```

```bash
open -n Builds/Mac/OpenTown.app --args -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

Add `-host` to open the town to others at once, or `-join <address>` to start in someone else's
(`<address>` is an IP address, or `CODE@relay-host` to go through a relay). The player log is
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
export OPENTOWN_BUNDLE_ID=<your.bundle.id> OPENTOWN_APPLE_TEAM=<your team ID>
```

On each device: turn on Developer Mode (Settings, Privacy & Security, Developer Mode; it restarts),
plug it into the Mac and tap Trust. It needs iOS or iPadOS 16 or later. Then export, and build with
automatic signing, which registers the connected devices with your account:

```bash
unity build . --target iOS --execute-method Builder.IosDevice
```

```bash
xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -destination 'generic/platform=iOS' -derivedDataPath /tmp/opentown-ios-device -allowProvisioningUpdates build
```

List the connected devices, then install on each by its identifier:

```bash
xcrun devicectl list devices
```

```bash
xcrun devicectl device install app --device <identifier> /tmp/opentown-ios-device/Build/Products/Release-iphoneos/OpenTown.app
```

Unity writes the bundle ID and team ID into `ProjectSettings/ProjectSettings.asset` whenever it
exports for iOS. Put the file back before committing:

```bash
git checkout ProjectSettings/ProjectSettings.asset
```

The first time the game looks for or hosts a town, the device asks to use the local network; allow
it on every device or they won't find each other.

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

Across networks, run the relay somewhere both sides can reach and put its address in the game menu's
Relay row:

```bash
python3 Tools/relay.py --port 47700
```

It is not deployed anywhere yet. Raise `Session.Version` in `Net.cs` whenever what is sent changes,
including the map: devices on different versions refuse each other.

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

The extract itself (`central-slice.json`, fetched 28 December 2026, widened to take in The Port) came from the Overpass API at
`https://overpass-api.de/api/interpreter` with this query; refreshing it means sending the same query
again and saving the answer under the same name:

```
[out:json][timeout:120][bbox:42.3575,-71.1100,42.3725,-71.0905];
(way[highway~"^(primary|secondary|tertiary|residential|unclassified|pedestrian|living_street)$"];
 way[building]; way[leisure~"^(park|pitch|playground)$"]; way[amenity=parking]; node[amenity][name]; node[shop][name];
 node[railway=station]; node[railway=subway_entrance];);
out body geom;
```

Buildings mapped as relations are not fetched or read yet.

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
