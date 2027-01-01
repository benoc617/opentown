# OpenTown

Working title. A 3D open-world game, ESRB Teen, somewhere between GTA 3 and
Wobbly Life (see also Lego City Undercover): NPCs, missions, cartoon tools
(zappers, foam bats), cars, trucks, motorcycles, planes and helicopters.
Couch co-op on Apple TV with paired controllers; online multiplayer on the
other platforms. Start small and grow outward.

## Stack

- Unity 6000.7.1f1 (Unity 6.7 LTS), URP, Input System. The repo root is the Unity project.
- Chosen over Swift/SceneKit so PC/Steam and consoles stay possible, and over Godot because Apple TV is a target.
- Installed build support: iOS, tvOS, Mac (IL2CPP), Windows (Mono).
- Keep the game protocol portable. Game Center is, for now, how a player proves who they are to a world server (iOS and macOS); invite codes remain for builds without it.

## Commands

Use the `unity` CLI (Homebrew cask `unity-cli`). Batch commands need the editor closed on this project.

```bash
unity build . --target iOS --execute-method Builder.IosSimulator   # Xcode project in Builds/iOS-Simulator (IosDevice for a real iPad)
unity test . --mode PlayMode   # all gameplay tests, about three and a half minutes; writes test-results.xml (ignored)
unity test . --mode PlayMode -- -testCategory '!Slow'   # the quick ones, about two minutes, while working
Tools/test_parallel.sh 3   # all of them in three editors at once, a little over two minutes; see docs/runbook.md
make -C Server test   # the world server's own tests, about twenty seconds
unity build . --target StandaloneOSX -o "$PWD/Builds/Mac/OpenTown.app"
```

`docs/runbook.md` has the full steps for each of these, plus the iPad simulator and real devices, online play, and re-importing the map.

To look at the running game, drive the editor through the Pipeline package:

```bash
unity open . && unity status --until-ready --project-path "$PWD"
unity command editor set_auto_tick
unity command editor.playmode start
unity command capture game_view -- --source screen --output-path Screenshots/shot.png
unity command editor.playmode stop && unity close "$PWD"
```

The first capture after entering play mode can be flat cyan while shaders compile; capture again.
`unity skill show` prints the CLI's own guide.

## Layout

- `Assets/Game/` — all game code, assembly `OpenTown`.
  - `Game.cs` starts itself after scene load, builds the town, spawns vehicles, and keeps one player per gamepad (one keyboard player when there are none).
  - `Picture.cs` — sun, sky, reflections, haze, post-processing and the Low/Medium/High quality switch.
  - `Props.cs`, `Landmarks.cs`, `ModelAsset.cs` — places the authored models (planting, street furniture, landmarks; vehicles load theirs in `VehicleModels.cs`). `Resources/Art` is made by `Assets/Editor/Art/`; see `docs/graphics.md`.
  - `Town.cs`, `Build.cs` — the world is generated at runtime. `Build.Wall` builds a wall round door and window gaps; `Build.Prism` makes a column of any convex footprint.
  - `Roads.cs` — `RoadGraph`: junctions, the stretches between them, and sidewalk points either side. Cars, pedestrians and routing all use it, so streets can run at any angle. The 5x5 grid's junctions come first (index `column * 5 + row`), then the district's.
  - `Signals.cs` — traffic lights on mast arms and walk signs for the grid, all on one 48-second clock (`Clock`, `Rate`). A walk sign shows white for 15 seconds, then flashes for the 9 the slowest walker needs before the cross traffic's green.
  - `Streets.cs` — lays the surface, sidewalks and junction discs of every street that is not the grid's own (`Streets.Lay`). `Rails.cs` — the Grand Junction railway from the map's `rails`: ballast, sleepers and rails with no colliders, and at each of the map's `crossings` boards across the street and a raised gate on each approach. Nothing runs on it.
  - `District.cs` — Central Square and The Port, south and south-east of the grid: Massachusetts Avenue from City Hall to Lafayette Square, and the streets behind it and on to Hampshire Street, Kendall Square and Vassar Street. Built from `Resources/Maps/central.json`, which `Tools/osm_import.py` writes from an OpenStreetMap extract and a patch file of hand choices (both in `MapData/cambridge/`). Never edit the JSON by hand: change the patch and run `python3 Tools/osm_import.py MapData/cambridge/central-slice`, which also draws a preview SVG. Its junctions come after the grid's in the road network. The importer also writes `Resources/Maps/coast.json`, the headland's shore (`coast` in the patch), and drops any building that would stand beyond it.
  - `Landmarks.cs` — the real buildings with a model of their own, each one entry in `Known` (asset, and the slots it paints its own colour) and one line in `LandmarkArt.Drawn`; a building's drawing is a file of its own, `Editor/Art/Landmark<Name>.cs`. What each looks like and what is guessed: `docs/landmarks.md`. `Plaza.cs` lays out Lafayette Square's plaza and `CastleStand.cs` the white castle beside the Central Square Building; both are placed by hand, and the plaza is in two parts because the streets take its middle at this scale.
  - `Walls.cs` — wall and ground materials from authored pictures, coloured at run time: brick, clapboard, shingle, stucco, blockwork or curtain glass (`Walls.Style`), each with a window of its era, a shopfront, or left plain (`Walls.Face`). One tile is a bay wide and a storey high; `Build.Block` gives its walls UVs in bays and storeys, `Build.Wall` pieces share one run of courses, and a cube takes a tiling. `Build.Roof` puts a gable, hip or mansard on a near-rectangular outline.
  - `IceCream.cs` — the ice cream shop at 899 Main Street, a room inside 907 Main's own outline: `Shell` replaces the building's one solid block with the parts round the room, `Fit` builds the room, the $5 cone that restores health and the job (`ServiceJob.Parlour`). Its doorway is the open bay in `LandmarkMainStreetHotel.cs`; the two files must agree on where it is. From inside, the shopfront is seen out through because the model has no back faces.
  - `Parking.cs` — the grid's parking lots, and `TownLayout.Parking`, every lot in town (Central Square's too) with its bays; bays a vehicle couldn't stand in are sifted out at start-up.
  - `Heist.cs` — the spy heist's places and its three missions: a den under a manhole by the park, a maze under the records annex by the north shore, and a museum along from it with a diamond sealed in glass. The underground rooms sit 20 m below the town and every way in or out is a spot that sets the player down at the other end; nothing is dug.
  - `Subway.cs` — four stations (Central, Park, Inman, Vassar; the map's own stations run down the avenue and the last of them must stay last). A ride costs `Subway.Fare` and sets the rider down at the station chosen; there is no train or tunnel.
  - `West.cs` — where the river's bank is (`West.Bank(z)`). The river has no far bank: water runs west to the edge of the world. `Bridges.cs` keeps the bridge builder (`Bridges.Span`) for when a far bank comes back; nothing calls it. `Town.Coast` is the land's outline (the grid's three straight shores, then the map's), `Town.Offshore(point)` the distance from it, and `Town.Ground` builds the land as one slab with a sand shelf sloping off every shore.
  - `Water.cs` — `Water.Depth(point)`, which is the same shelf everywhere off the coast; `Dock`s (the marina, one per stretch of river, one on the north shore) and their moorings. Boats (`VehicleSpec.Floats`) go only where the water is at least `Water.Navigable` deep.
  - `Tower.cs` — the one building per block you can enter: shop at street level, floors joined by a zig-zag stairwell and an elevator, glass all round, a hut with a door onto the roof. Another building per block is solid with a roof ladder.
  - `Figure.cs` — the jointed figure every person uses: its skeleton, poses and colours, plus `Appearance`, `Garment` and the `Looks` ranges they index. `FigureMesh.cs` lofts its meshes (a skinned body with the clothes part of it, a head, hair, hats), each with a far version, cached and shared by everyone who looks alike. `-figures x,y,z,facing` (`Measure.cs`) stands a row of people to look at.
  - `Panels.cs`, `PlayerPanels.cs` — a `Panel` is a full-attention list of `Row`s (appearance editor, wardrobe, clothes store, character list). While one is open the player stands still facing the camera.
  - `Saves.cs` — `CharacterSave` and the JSON files under `persistentDataPath/Characters`. `Game.Record` builds a save; `Game.Load` applies one.
  - `Furniture.cs` — `Seat`, and every piece of furniture (bench, chairs, desk, kitchen, bathroom, wardrobe, couch, counters, shelves, racks). Each piece is built on its own origin facing +Z; `TownLayout.Add(seat)` also adds its "Sit" spot.
  - `Items.cs` — the `Item` kinds, their models, and `Inventory` (a hand each side plus a backpack).
  - `Businesses.cs` — `FishMarket`, and `ServiceJob`, the timed counter shift shared by the diner, the café and the grocery store (they differ only in their goods); `ServiceJob.Fit(room, …)` fits it into any room laid out as a tower's street floor is. `Market.cs` — the grocery store, a room in the middle of the Whole Foods building's own rectangle on Prospect Street. `Sea.cs` — fishing areas and their fish. `PlayerFishing.cs` — the fight with a hooked fish: how hard each pulls, and how the reel is wound.
  - `Door.cs`, `Elevator.cs` — moving parts. They live under the layout's `Moving` group, not the town, because the town's meshes are merged and can't move.
  - `Places.cs` — `TownLayout` (what the town contains), interaction `Spot`s, and each player's `Home`.
  - `Routing.cs` — shortest route along the road network, used by the map.
  - `Character.cs` — shared by players and townspeople: health, being thrown, knockouts, riding.
  - `Player.cs` — input, follow camera, cash, ladders, map cursor and destination.
  - `PlayerHud.cs` — the on-screen display. A bar across the top of each view holds health, cash, the status line and the bag, map and menu buttons (`Player.BarBox`, which drawing, clicks and taps all share); what the hands hold sits under its right-hand end and gives way to any panel, list or map.
  - `MapView.cs` — each player's map: an overhead camera turned to their view, with markers on a private layer (27 to 30). It marks, in the player's colour, each vehicle they own and have left away from home (`Player.Left`); like other players' arrows, a mark beyond the small map waits on its rim.
  - `Npc.cs` — townspeople who walk the sidewalks or drive in the right-hand lane. Drivers stop for red and yellow lights; walkers only start a signalled crossing on a walk sign. A hurt one heals a point every three seconds (five minutes from nothing), never once knocked out.
  - `VehicleSpecs.cs` — `VehicleKind`, `Tune`, `VehicleSave`, and `VehicleSpecs`, which holds one `VehicleSpec` per model (price, size, hit points, top speed, acceleration, braking, turning, flags). A new model is an entry there plus a case in `CreateModel`.
  - `VehicleModels.cs` — `Vehicle.CreateModel`: loads each vehicle's model and paints it. The shapes are in `Editor/Art/VehicleArt.cs`.
  - `Vehicle.cs` — arcade ground vehicles, boats and the helicopter: driving, grip, crash damage, wrecks, and striking people on foot.
  - `AutoShop.cs` — the drive-in garage (`Town.AutoSite`): repairs any owned vehicle inside its `Zone`; its panel repaints and sells `Tune` levels.
  - `Sound.cs` — sound effects (`Sfx`), synthesised on first use; `Sound.Play(kind, place)` for events, `Sound.Loop` for engines. Only the first player's camera listens.
  - `Palette.cs` — the colours more than one builder uses (asphalt, paving, grass, steel and so on). Take a shared colour from here; keep one-off colours local.
  - `Net.cs`, `PlayerNet.cs`, `Wire.cs`, `Worlds.cs`, `Waker.cs`, `GameCenter.cs` — online play; see "Online play" below.
  - `TouchPad.cs` — on-screen stick and buttons for a touchscreen: up over down, the two hands side by side above them, Use beside. At a wheel (`TouchPad.Driving`) the stick's two axes are read separately, across as `Move.x` and up and down as `Throttle`, each past a dead zone, so full lock and full throttle go together; the buttons then read Brake and Exit, and at speed Use takes a second tap to bail out (`Player.Ride`). The bag, map and menu are the top bar's buttons and stay live while a panel is open. A tap on the small map (or a click, with the pointer free) opens the map; a finger that lands there and slides is still the stick (`TouchPad.Mini`).
  - `Jobs.cs` — `TaxiService` (fares for whoever drives a taxi) and `DeliveryJob` (timed rounds to `TownLayout.Addresses`; parcels from the post office, pizzas from the diner).
  - `Missions.cs` — `Mission` (title, reward, optional time limit, a list of `Step`s made afresh each run) and `Missions`, which runs one per player from the notice board in the park (`Missions.Board`). Everything on the board opens once the first, the tutorial, is done; finished ids are saved with the character. A new mission is an entry in `Missions.Write`; `Lend` ties a summoned person or vehicle to the mission's life. What a mission stands in the town (fires, drop zones, falling parcels) is a `Scenery`, sent to joined devices as one list of kind, place and size. A step's `Release` gives a rider's hand buttons something to do.
  - `Toys.cs` — the foam bat, zapper and water balloons (`Player.Swing`, `Zap`, `Throw`), the short-lived `Effect`s they leave, and the zapper's `Bolt`. `Player.Aims` is where each toy in hand is pointed, which the HUD marks. Only a toy's sound is sent to joined devices, which draw the bolt, splash or blast themselves on hearing it (`Session.Replay`).
  - `Blast.cs` — the explosion effect: flash, fireball, smoke, wreckage thrown clear and a scorch, all primitives. `Game.Explode` applies the damage; `Game.Upkeep` keeps the town stocked.
  - `Tools/osm_streets.py` adds the junctions and streets inside an outline to the map's patch file from the extract; the district now runs from Inman Square and Hampshire Street to Vassar Street, Galileo Way and Binney Street (those last streets were added to the patch by hand). The grid is joined to Hampshire Street by four blocks on the headland, north of Inman Street (`link_*` junctions in the patch, placed by game coordinates). `Build.Merge` and `Props.Gather` turn the town's parts and its props into a few meshes for each neighbourhood once it is built: anything that must be hidden or moved later belongs under `Moving`.
  - `Demo.cs` — `-demo` (or `OPENTOWN_DEMO=1` on a device): the first player plays by themselves, a minute a lap, for measuring. `Vitals.cs` — what the device says of memory, frame rate, processor and graphics time. `docs/runbook.md`, "Measuring on a device", has the commands, including `Tools/profile_ipad.sh` for Instruments.
  - `Controls.cs` — reads gamepad, keyboard and touch. `Controls.Wind` is turns of the fishing reel; a `Winder` per player turns sticks and the pole hand's key into it, and `TouchPad.Wind` a circling finger.
- `Assets/Editor/Builder.cs` — the build entry points the `unity` CLI calls: `IosSimulator`, `IosDevice`, `LinuxServerArm`, `LinuxServer`, `MacXcode`.
- `Tools/` — `osm_import.py` (the map importer), `roof_colours.py`, `e2e_world.sh` (the game against the real server), `build_gamecenter_plugin.sh` and the Mac entitlements. `MapData/` holds the importer's inputs.
- `Server/` — the world server: `vworld/` (gateway, store, pages), `deploy/ecs/` (the AWS template and wake function), `tests/`.
- `Assets/Tests/` — PlayMode tests that drive real input through `InputTestFixture`.
- `Assets/Scenes/SampleScene.unity` — template scene; the game does not depend on its contents.

## Conventions

- Code-first: the world and UI are built from code, with no hand-edited scenes or prefabs. Art that is the same everywhere (textures, vehicles, props, landmarks) is authored by the editor scripts in `Assets/Editor/Art/` and checked in under `Resources/Art`; change the script and regenerate, never the asset. All of it is our own work: nothing downloaded, traced or branded. Aim toward realism.
- Every gameplay behaviour gets a PlayMode test. Run the suite before saying something works.
- Rebuild the Mac app after gameplay changes so there is something to play.

## Things that have bitten us

- After changing anything in `Editor/Art`, regenerate (menu OpenTown/Regenerate art, or `unity run . -- -executeMethod OpenTown.Art.ArtAssets.All -logFile "$PWD/Logs/art.log"`) and commit the assets with it.
- A shader keyword must be on in a material asset under `Resources`, or a player build lacks the variant. The quality levels only turn pipeline settings down, on a copy: never write to the pipeline asset or `QualitySettings` without putting it back.
- The town under `Town` is merged once built (`Build.Merge`), and its own renderers are destroyed: a part can't be hidden, recoloured or moved afterwards. Keep what changes, and big authored models, under `layout.Moving`, as landmarks are.
- South of `West.JogSouth` the river's bank lies 62 m further west: ask `West.Bank(z)`. The patch file's `clear` keeps buildings off ground where no street of the map runs.
- A town is built before its `Session` exists, so `Game.Dedicated` can't be asked there; use `Props.Unseen`.
- A box with no bevel still needs face normals, and stones lying flush need UVs taken from their position (`Sculpt.Box` with a `unit`), or they flicker.
- Any colour with alpha below 1 uses `Resources/Glass.mat` (transparent URP Lit). Both material assets were made in the editor; `Shader.Find` can't be relied on in a build.
- A `CharacterController` isn't moved by a moving floor. `Elevator` carries its riders with `Character.Carry`, which also resets fall speed, or the ride counts as a long fall.
- Runtime materials must come from `Resources/Paint.mat`. A primitive's built-in default material does not render in URP player builds.
- Place a `Rigidbody` by setting `body.position` and `body.rotation` as well as the transform, or interpolation snaps it back to the origin.
- `CharacterController.minMoveDistance` must be 0, or movement stalls at very high frame rates.
- A vehicle must strike a person before their collider touches it (`Vehicle.Strike` reaches ahead), or the body stops the vehicle dead.
- Avoid `ParticleSystem` until it has its own material asset; smoke is built from primitives for the same reason as `Paint.mat`.
- IMGUI can't clip rotated drawing (the clip turns with it), which is why the map is a camera and not drawn in `OnGUI`.
- Interior floors and partitions must stop at the inside face of outer walls, or they show through outside.
- A ladder's zone must not reach through the wall below roof level (`Ladder.Reaches`), or stairs just inside become a ladder.
- Things that appear later (bought furniture, customers) go under `Moving`, built inactive; anything under the town is merged at start-up.
- The land is whatever lies inside `Town.Coast`. Ask `Water.Depth` or `Town.Offshore` whether a point is on the water, never `x > Town.Shore` or a rectangle. To move a shore of the headland, change `coast` in the patch file and re-import (about three and a half minutes).
- What a real building looks like comes from data, not from the game: the importer joins each outline to the city's property record (wall type, roof type, storeys, year built) and to a roof colour read from the state's aerial photograph by `Tools/roof_colours.py`. Wall colours are still chosen by rule. `docs/texture-sources.md` lists the imagery sources considered and why facade photographs are not used.
- A textured wall needs UVs that count in bays and storeys: only `Build.Block` and whole cubes have them. Walls built from `Build.Wall` pieces (towers, homes) are still flat colour.
- Real north is not +Z: it lies `Town.NorthBearing` (52) degrees clockwise from it, and only the compass knows. "North" in code names still means +Z.
- A street has its own width: `RoadGraph.Link(a, b, oneWay, narrow)`. A narrow one has a single lane down the middle and slimmer sidewalks; ask `roads.Width(edge)` and `roads.LaneOn(from, to)`, never the `HalfWidth`, `WalkOffset` or `Lane` constants, for anything on a particular street.
- A one-way street is `RoadGraph.Link(a, b, oneWay: true)`: it has a surface and sidewalks but only `Links[a]` holds it, so a junction may have a single way out. Count the roads touching a junction, not `Links[node].Count`.
- `Build.Prism` needs a convex outline; real building outlines go through `Build.Block`, which takes any outline that doesn't cross itself.
- The world is no longer square: Z runs from `Town.South` to `Town.North`, and X from `Town.WestEdge` to `Town.HalfSize`. Use `Town.Center`, `Town.Length` and `Town.MapSpan`, not `HalfSize`, for anything that spans it.
- Ground slabs are layered by height: paving, then asphalt, then painted markings (`Town.PavingHeight`, `RoadHeight`, `MarkingHeight`). Asphalt over paving is what stops a sidewalk showing across a street it meets.
- Every junction needs at least two roads, or traffic reaching a dead end has nowhere to go.
- Trim on a building with a ladder (piers, cornice, base course) has no collider and stands out only a few centimetres, for the same reason as the next line.
- A roof slab must not overhang a wall with a ladder, or it blocks the climber's head.
- Tests park their own vehicles with `Parked(kind)`; the only vehicle a new game contains is each player's bicycle (and the river and north shore rowboats). Abandoned cars are not placed when `Game.Deserted` is set: call `game.ParkAbandoned()`.
- `Parking.Sift` runs after the paving is collected and tests bays against this town's colliders only: the town being replaced may still be standing.
- `Game.Launch` turns saving on by setting `Saves.Folder`; tests set it to null in `Setup` so they never see the character list or touch real saves. `Restart()` in the tests turns it on in a temporary folder.
- A new `Style` or `Slot` must go at the end of its enum: saves store them as numbers.
- The auto shop is a safe zone like the workplaces, so a test must damage a vehicle before placing it there.
- A new `VehicleKind` goes at the end of the enum (saves store the number), and tests' `Parked` needs a bay for it.
- A parked vehicle's origin rests about 5 cm below the ground, so a zone that vehicles are tested against must start below y = 0 (`AutoShop.Zone`).
- The manhole only opens for a player with the first heist mission in hand or done; a spot whose label is null is not offered at all.
- Anything a player is busy with (shift, fare, round, mission) tells them through `Player.Instruct(by, title, task, quit, progress, until)` and clears it with `Dismiss(by)`. That one `Briefing` draws both the box at the side and the status line with its clock; never write those strings by hand. Pass `yields: true` for background work, as missions do.
- A player's vehicle is slowed by grass and sand in proportion to the wheels off the paving (`Vehicle.Grip`, `TownLayout.IsPaved`). What counts as paved is collected at start-up from every flat, non-green slab on the ground, so a new lot or path is paved just by being built. Tests set `game.RoughGround = false` in `Setup` because they drive across country.
- Sound is muted in batch mode (`Game.Launch`): a test run would otherwise be heard over a real game on the same machine. Mute the editor too (`AudioListener.volume = 0`) when driving it by script.
- Indoor lamps come from `Build.Lamp` and are switched on only within 70 m of someone playing at this device (`Game.SwitchLamps`).
- A mission step can move its marker (`Follow`), lose the mission (`Failed`), change the pay (`Adjust`) and tidy up if the mission is dropped during it (`Cancel`). A mission's fire is lit with `Missions.Light`, which is what sends it to joined devices (`Zone` and `Parcel` do the same for theirs). A water balloon bursts on a person, a fire, or a vehicle it passes over (`Effect.Fly`); `Missions.Soaked` says where one has.
- While a step's `Release` is offered, a pad's triggers drop and are no longer the throttle (`Player.Ride`): the stick still flies.
- A drop zone's circle must be clear of anything standing over kerb height (the park's middle has a fountain); `AirMailPaysForFiveParcelsDroppedInTheirCircles` checks each one.
- Nothing frees a destroyed object's meshes and textures without a change of scene, which this game never has. A town is built from thousands of meshes that are then merged, so each `Game` frees what is left over once it has started (`Game.Start`, `Tidied`). Without it every new town, and so every join, kept about 220 MB for good.
- A material destroyed while a renderer still uses it is drawn magenta. Joining builds the new town in the same frame the old one is destroyed, so anything a town's helper destroys on the way out must be its own and not a shared static list: each `Picture` takes its town's water materials from `Build.Ripples` when it is made.
- Choosing a destination leaves the map open; only the map button closes it. On a touchscreen the stick doesn't move the map's cursor: two fingers zoom it and one slides it (`Player.MapZoom`, `MapPan`, kept on the device and never sent), and a tap counts when the finger lifts without having moved (`TouchPad.Mapping`). From a joined device only the place pointed at arrives (`Controls.Aim`), never the pointer.
- A mission has a `Giver` ("board", or "spy" for the Chief) and `Needs`, the id of the one that must be done first. `Missions.Notices(player, giver, title)` lists one giver's missions.
- Being below the waterline only drowns where `Water.Depth` says there is water, so rooms can be built underground on dry land. Don't hang `layout.Names` labels down there: they show through the ground to anyone standing above.
- A map tower (`towers` in the patch) may be placed by `xz` and given a `business`; its door is in its east wall, so it belongs on the west side of a street. `garages` puts an auto shop the same way. `layout.AutoShop` is the grid's; `layout.AutoShops` is all of them.
- Hints are worded per device with `Player.Says(keys, pad, touch)`; never name a key in a string a touch or gamepad player will read. Which device that is (`Player.Uses`) starts from the platform (touch on a phone or tablet) and then follows whichever control was used last, so an iPad with a controller paired gets controller hints and no touch buttons once the controller is used.
- `TouchPad.Modal` is set where controls are read, not where the HUD is drawn: it must be right in the same frame a panel opens, and tests do not draw.
- Nothing upright may stand on asphalt: `RoadGraph.OnRoad(point, margin)` says whether a point is on any street, `Props.Dress` skips a lamp, hydrant or bin that would be, and a signal mast at a skewed junction moves out to clear ground. `NoPoleStandsInARoadway` audits all of them.
- Lamps, hydrants and bins are solid posts and each kerb is a low ridge (`Props.Dress`), made even on a world server, where nothing is drawn. Every face of the ridge slopes under ten degrees, so crossing it at speed is a bump and not a crash; keep it that way.
- Nothing solid may have an edge or face exactly at road level where vehicles drive: a fast vehicle's underside catches it and is wrecked. The bridge builder kept in `Bridges.cs` starts each approach below the ground and tucks deck and approaches inside each other for this. Coming down on a surface is forgiven up to `LandingSpeed`. `Vehicle.LastCrash` says what was hit.
- A player's vehicle steers by three rules (`Vehicle.FixedUpdate`): full lock is only there from `FullLockSpeed` up; above the speed where that would throw it sideways harder than `Vehicle.Cornering`, it turns as the tyres allow; and the wheel takes a moment to go over (`WheelOver`) and less to come back. The town's own drivers keep the old, direct steering, since they follow a line and must make their turns.
- Each time a home's garage door comes down, what is left inside is set square in the nearest bay, nose as it was left (`Game.Straighten`).
- A crash is judged by the speed into the surface hit (`Vehicle.OnCollisionEnter`), so driving onto a new collider at the same height is not one.
- `Players[i]` is not the player in home `i`: homes are found by `player.Home`, since players on other devices take whichever is free.
- Signals no longer assume a grid: each signalled junction has a main street (`RoadGraph.Axis`) and `RoadGraph.Main(node, direction)` says which phase a direction is in.
- Tests set `Game.Deserted` so a town starts with nobody in it, and call `game.Populate(n, m)` for the ones about townspeople.
- A new test that mostly waits on the simulation goes in `Brisk` (four times speed); one that still takes four seconds gets `[Category("Slow")]`. Network, wake and Game Center tests stay at real speed: they run on unscaled time.
- A test must never block the main thread waiting on a socket: use `Arrive(gate, …)` and sockets with a `ReceiveTimeout`, or a missing message hangs the whole run.
- In tests, queue one input event per frame (`Hold` and `Tap` do this). Two in one frame overwrite each other's key state.
- `Vitals.cs` reads from the device what the system itself goes by: the memory counted against the game, how much more it may take before the system closes it (iOS and tvOS only), and how hot the device is. The About page shows them and a build logs a `VITALS` line a minute. The functions are in the Game Center plugin's source, so run `Tools/build_gamecenter_plugin.sh` after changing them. Unity's own figure is about half the true one: a Mac at High showed 1.4 GB where Unity counted 0.7.
- Every build writes which commit it came from to `Resources/Stamp.txt` (`Assets/Editor/Stamp.cs`, git-ignored); the About page shows it as "This build". Ask for that when someone reports a bug from a device: the version number is the same in every build.
- Unity 6.7 warns on static state (UAL0010/UAL0013). Mark such types `[AutoStaticsCleanup]` and `partial`.

- While a fish is on, a controller's sticks and a finger away from the buttons only wind (`Player.HoldSticks`, `TouchPad.Reeling`), so Interact is how to give up. Winding is summed, not latched, in `Peer`, and capped where it is read and where it is used.

- A landmark's solid block is the map's, so its height must match the model's roof: give it in the patch file (`buildings.by_name.<name>.height`). A block taller or shorter than the model leaves a helicopter hovering over a roof or sinking into it.
- `Tools/osm_import.py` must give the same map on every run. A set's order changes between runs, so never let one settle a tie.
- Several editors open at once: pass `--project-path "$PWD"` to every `unity command`, or one session's commands reach another's editor.

## Online play

Design and wire format: `docs/vworld.md`. Running a server: `docs/vworld-runbook.md`. This section is only what the code needs you to know.

**Three ways to play together.** Split screen on one device. A town opened to the local network: the host's own game runs it (TCP 47600, UDP beacon 47601). A world server on the internet (`Server/`): a Python gateway checks who may come in and passes players to a headless copy of the game beside it.

**Where things are.** `Net.cs` (`Session`: hosting, following, joining a world), `Wire.cs` (`Link` framing, `Peer`), `PlayerNet.cs` (what a player describes and mirrors), `Worlds.cs` (remembered worlds, link parsing), `Waker.cs` (waking a sleeping world), `GameCenter.cs` and its plugin, `Panels.cs` (`Network`, `World`, `Member`, `Waking`, `Asking`, `Elsewhere`).

**Protocol rules.**
- `Session.Version` (27) goes up whenever what is sent changes, including the map. The server's stand-in and a server test read it from `Net.cs`.
- Anything a player sees that the host decides is written in a `Describe` and read in the matching `Mirror`, in the same order. `Mirror` throws if a state has bytes left over, so a field added on one side fails the join test. New HUD state goes in `Player.DescribeHud`.
- Everything read from the network is hostile: `ReadInput` rejects numbers that aren't and clamps the rest; `Link.Limit` and a per-call budget bound what is buffered; each peer's `Describe` is isolated in `Late`; text a server sends to be shown goes through `Session.Short` and is drawn as plain text.
- Three refusal texts are matched by the game and must not change on the server without a version bump: the two that mean a spent invite, and the one that begins "This world doesn't know this device".

**Whose town it is.** `Game.Dedicated` is a world server's town: no local player (`Mine` is null, so guard it), no saves, no beacon, loopback only, one log line per message, and it accepts `Admit` but never `Hello`. A player's own town is the reverse and must ignore `Admit`, or a device on the network could choose its home.

**Identity and trust.**
- Game Center says who a player is. Running a world from a device also needs a token that server issued (the claim link or an invite). A device that got in on Game Center alone can play but sees "not from this device yet".
- A device pins a world's certificate by its SHA-256 and never replaces it because of a link or a wake reply (`Session.Approach`). A world whose certificate really changed must be forgotten with its row's Forget button and joined again.
- Where a join connects, and the fingerprint a wake reply reports, travel beside the link as values the game sets (`Game.Woken`), never inside it. A wake reply's host must be a plain host name (`Worlds.Bare`).
- Tokens, Game Center proofs and invites are sent only over TLS, or to this same machine, judged by the host actually dialled.
- The same certificate under another name is the same server: a device keeps its token when a world it knows by one link is met by another (`Session.Begin`).
- A joined device writes its own save only when the host leaves characters with their players (a town on the network, or a world in `bring` mode), after `Checked()`, with a `.before-visit` copy.

**Joining a world.** A link is long (`opentown://host:port/?fp=…&invite=…&wake=…&key=…`) or short (`https://<domain>/j/<code>#<invite>`); `Worlds.Expand` turns the short form into the long one wherever a link comes in. `Game.JoinWorld` is the one way in and runs one join at a time: wake it if it sleeps (`Waker`, behind `Panels.Waking`), ask Game Center (`Panels.Asking`), then `Join`. Someone not yet a member is held at the door (`Wait`, kind 16; `Session.Held`, drawn by `Game.OnGUI` with a Cancel) and goes in on the same connection when an owner says yes; a held device must send nothing. A link that arrives while playing elsewhere is put to the player (`Panels.Elsewhere`).

**Running a world from the game.** `Session.Board` is the world as the server describes it, `Session.Ask` sends an instruction and `Session.Reply` is the answer. The menus are game menu → Run <world> (`Panels.World`, `Panels.Member`). Settings there are turned first and sent on select. Nothing sent this way can make or unmake an owner. A world can't be named "Local world": the map's foot shows that for a player's own town.

**Menus.** A `Row` may carry its own `Button` (Forget, Clear) pressed with right or a tap on it. Long panels scroll (`Player.Slots`), and the choice stays on its row by label (`Panel.Held`) when rows arrive above it.

**Testing.** PlayMode tests can't do TLS and have no Game Center: `GameCenter.Fake` and `Waker.Ask` stand in, and a test plays the server's part over a socket, waiting with `Arrive`. `Tools/e2e_world.sh` joins the Mac build to the real server over TLS through a stand-in wake address; run it after changing `Net.cs`, `Wire.cs`, `Worlds.cs`, `Waker.cs` or the server's gateway. The server's own tests: `make -C Server test` (about 20 seconds).

**Builds.** `Builder.LinuxServerArm` (ARM64, IL2CPP) and `Builder.LinuxServer` (x86-64, Mono) make the headless game for the server image; only ARM64 can be run on this Mac (x86-64 Mono aborts under Docker's emulation). `Builder.MacXcode` makes a signed Mac app for Game Center. Device builds read `OPENTOWN_APPLE_TEAM`, `OPENTOWN_BUNDLE_ID` and, for links that open the game directly, `OPENTOWN_LINK_DOMAIN`; none is checked in. Game Center works only in a build signed with its entitlement for a bundle id that has an app record in App Store Connect; the ordinary Mac build isn't, and joins by invite. After changing `Assets/Plugins/iOS/OpenTownGameCenter.mm`, run `Tools/build_gamecenter_plugin.sh`.

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move / steer | W A S D | Left stick; triggers accelerate and reverse |
| Look | Mouse or arrow keys | Right stick |
| Jump / brake / climb | Space | A |
| Descend (helicopter) | Left Shift | B |
| Enter, exit, bail out, interact | Enter / Return | Y |
| Use the left / right hand (cast, hook a fish, hand over); on Air mail, drop a parcel from the helicopter | Q / R | LT / RT (on foot, and while there is a parcel to drop) |
| Reel in a hooked fish (Enter / Y / Use lets it go) | Tap the pole hand's Q / R over and over | Circle either stick |
| Inventory dialog: move things between hands and backpack; Close row or the same button to leave | I | D-pad up |
| Step through a list (elevator floors, computer) | Space / Shift | A / B |
| Map (then move, Space/A next place, Enter/Y go, Shift/B clear) | M; mouse to point, click to go, right-click to clear | Select |
| Auto shop menu (stopped inside, in your own vehicle) | I | D-pad up |
| Sit (bench, chair, couch); again to stand | Enter | Y |
| Panels (mirror, wardrobe, clothes store, characters) | W / S choose, A / D change, Enter select; or click a row | Stick, Y |
| Game menu: let others join, join a town on the network or a world, run a world you own, display, credits, save and quit (no save row on a phone or tablet, which saves by itself) | Tab, or click the cog (top right) when the pointer is free | Start |
| Free or recapture the mouse pointer | Esc, then click | |

## Status

Playable on Mac, and installed on real iPads (see `docs/runbook.md`, which also has the first measurements: 60 fps on an iPad mini A17 Pro with one player): a 16-block grid with sidewalks, traffic lights and walk signs, roof ladders and, in each block, a building to go inside (shop, upper floors, stairs, elevator, roof door, real glass); townspeople on foot and in traffic; health, knockouts, wrecks and explosions; cash pickups; a GPS-style map (view direction up, compass, icons for homes, shops and workplaces, road routing to a chosen destination); a sea on the east edge; split-screen for up to four gamepads.

South of the grid, Massachusetts Avenue runs on into Central Square and The Port (Cambridge, Massachusetts), at two-thirds of real distances, on a headland east of the old shore: 612 real building outlines with drawn brick, clapboard and blockwork walls, shopfronts along the avenue, cornices and dark roofs; City Hall with a second notice board on its lawn; Bishop Allen Drive, Harvard Street, Broadway and Market Street across; Inman, Temple, Prospect, Essex, Norfolk, Douglass, Elm, Columbia, Windsor and Cherry Streets through them; Pleasant, Pearl, Brookline and Green Streets on the river side; Harvard Street and Broadway carried on north to join the grid, so there are three ways in; Main Street and the fire station at Lafayette Square; the painted alley (Modica Way); Sennott Park and Clement Morgan Park, each with a basketball court to shoot at; parking lots with marked bays; and names floating over landmarks, parks, stations, the two shops that can be entered, and the junctions of main streets (set by `labels` in the map's patch file; side streets and businesses are deliberately not labelled). The compass is turned so north is real north. The subway runs between Central, the park, Inman (where Hampshire Street leaves the map) and Vassar Street for $2 a ride. Western Avenue and River Street run down to the river as a one-way pair and turn back along Franklin Street: there are no bridges and no far bank for now. Inman, Norfolk, Washington and Cherry Streets and part of Bishop Allen Drive are one-way as they really are. The town has 110 walkers and 52 drivers (a world server starts with 60 and 28; its owner sets both).

The land is one coast. North of the grid, behind the buildings on Hampshire Street's far side, and west of the river's bank there is only water; Old Town, the west district, the lake and all five bridges are gone. South-east the map runs on past Albany Street to Vassar Street, along Galileo Way and up Binney Street to Cardinal Medeiros Avenue: the Metropolitan Storage Warehouse, Technology Square, One Kendall Square and the lab building at 325 Binney Street. The Grand Junction railway runs through it, crossing Massachusetts Avenue, Main Street, Broadway and Binney Street on the level with gates and lamps; no train runs. Bigelow and Clinton Streets run between the avenue and Harvard Street either side of City Hall's block, Technology Square's road joins Broadway to Main Street past its garage, and Cardinal Medeiros Avenue runs on past Binney Street to a turning loop at the shore (the loop is invented: a street can't end in a dead end). A second repair garage stands at Broadway and Prospect Street (the filling station's site) with a second clothes store beside it. A second toy shop is the enterable building on the avenue's west side in Central Square, south of Prospect Street.

The notice board also offers "Something under the street": the manhole on the sidewalk north of the park leads down to a den where the Chief hands out two more missions. "The right tool" ($300) sends the player through a maze under the records annex by the north shore for a screwdriver, and out by a vent only the screwdriver opens. "The diamond" ($1,500) is in the museum beside it, sealed in glass: the way in is up the ladder at the back and down through the roof vent.

Each player has a two-storey home (living room, kitchen, half bath; bedroom and bathroom upstairs) with a garage, a roof helipad and a bicycle stand. It starts with only a mattress, kitchen cabinets and bathrooms; the computer upstairs sells a refrigerator, couch, TV and second garage spot (`Upgrade`). Nothing takes damage on a home lot. Doors open as a player approaches; a home's front and garage doors open only for its owner. The mattress, and the refrigerator once bought, restore health. Players start with only a bicycle, which can't be destroyed. A crash on a bicycle or motorcycle throws the rider off and hurts them.

Any vehicle left in a player's garage becomes theirs and is repaired. Owned vehicles come back home 20 seconds after being destroyed: garage (or driveway), roof pad for a helicopter. The vehicle store sells a bicycle for $100, scooter $600, motorcycle $1,000, car $3,000, pickup $4,000, sport bike $4,000, van $4,500, truck $5,000, sports car $8,000, bus $9,000 and helicopter $10,000, and delivers to the buyer's home, which holds one garage vehicle, one helicopter on the roof and one bicycle. Parking another vehicle in the garage makes that one the player's instead.

The auto shop (south-east of the park, spanner icon) mends any vehicle you own as soon as it is inside. Stopped there in your own vehicle, I (D-pad up) opens its menu: free repaints in eleven colours, and up to three levels each of engine (top speed), transmission (acceleration), brakes and steering, 8% a level, priced at a tenth of the vehicle's price times the level. Paint and upgrades are saved with the character and survive the vehicle being destroyed.

A vehicle you own is called "your Car" in its prompts. In the auto shop in someone else's vehicle, a line explains that it only works on ones you own.

Boats: a rowboat ($500) and a speedboat ($6,000) are sold at the marina on the sea front (sail icon) and delivered to the buyer's own slip there. A free rowboat waits at each river dock and at the north shore's pier. Boats are boarded from a dock, stop at the shallows. There is no swimming. The bus is too long for a garage and lives on the driveway.

Water over a person's neck or a vehicle's wheels drains health.

Players carry one item in each hand and stowable items in a 20-slot backpack. Anything picked up goes to a free hand; each hand has its own action button; the inventory screen moves things between hands and backpack. With a fishing pole in hand, Use casts from the shore into one of the bright patches (`FishingArea`); press it again on the bite to hook a fish, then wind it in before the line runs out or 30 seconds pass: tap that key over and over, circle either stick, or circle a finger on the screen. A prize (tuna, pike, catfish) is further out and makes runs, so it needs about four turns a second where an ordinary fish needs two; a fish that gets away stays in its patch. Each patch holds five fish and restocks four minutes after it is emptied. The fish market (tower nearest the sea) buys fish at $20 and sells a pole for $1. The diner (tower north of the homes) and the café (first block east of the grid on the way to Hampshire Street, with coffee, cake and sandwiches) run a timed shift: take an order at the counter, fetch the item, hand it over with the action for the hand holding it, and get $15 an order at the end. Starting a shift stows what you hold and shuts the backpack; the grocery store (a room in the Whole Foods building on Prospect Street, door on its lot side) runs the same job with apples, bread and milk. Pay is totalled at the end (about $300 for a good shift). A customer kept waiting 25 seconds, or handed the wrong dish, flashes red and leaves, and the time left in the shift is halved. Both are damage-free inside. The ice cream shop in 907 Main (899 Main Street, through the open doorway on Main Street) sells a cone for $5 that restores health, and runs the same kind of shift: each customer wants one of three flavours and one to three scoops, scooped one at a time at that flavour's tub (a cone is one `Item` per flavour and count).

Everyone is a figure with their own height, build, skin, hair and eye colour and clothes in four layers (hat, top, bottom, shoes; a dress covers top and bottom). Townspeople get random looks. The clothes store (tower north-east of the park) sells twelve kinds of garment in eight colours; what you buy is worn at once and kept in the bedroom wardrobe, which changes one layer at a time. The bathroom mirror edits appearance (including one of eight hairstyles) and name. The wardrobe also keeps up to five saved outfits. Text is typed on a keyboard, with the device's own keyboard on a touchscreen, and otherwise a letter at a time (`Panels.Letters`). "Switch character" in the game menu puts the current character away and offers the saved ones.

A save is one character: looks, clothes, cash, what they carry, home upgrades and vehicles. A joining player picks a saved character, makes a new one in the mirror's editor, or deletes one after a warning. The game writes a character's file within two seconds of any change and on quitting; the town is not saved.

Benches in the park and along the shore, chairs at desks and diner tables, and the couch can be sat on; from the home's desk chair the computer's list is in reach. Townspeople passing a free bench in their own block sometimes rest on it (`Game.RestChance`, `RestTime`). Each vehicle for sale has its price floating over it.

Online: from the game menu a town can be opened to others on the same network, who see it listed in their own menu (or type its address) and join with their current character. Over the internet a town belongs to a world server. A player taps or pastes the world's link; the game wakes the world if it is asleep, Game Center says who they are, and they wait at its door until an owner or admin, who sees a box on screen and answers from the game menu, lets them in. After that the world is listed by name in the menu ("Play in <name>", with a Forget button). An owner or admin has "Run <world>" in the menu: who is asking, members' homes and roles, bans, the world's settings and name, and "Invite a friend", which copies the world's link. The foot of the small map names the world being played in, or says "Local world". Builds without Game Center join with an invite code made on the server. Up to four players in all, each in their own home. Launching with `-host` opens the town at once and `-join <address or link>` starts in someone else's. On a touchscreen (iPad, iPhone) a stick, look-drag and labelled buttons replace the keys, and panel rows and the map take taps.

More work: driving a taxi (one waits at the rank by the vehicle store; they are also for sale) finds fares waiting at a kerb, marked on the map, and pays $20 plus 15 cents a metre on arrival. A parcel round from the post office or a pizza round from the diner gives four deliveries and four minutes: $30 a door and a bonus for time left. The sea gives fish ($20) and now and then tuna ($80); the river trout ($30) and pike ($60); the north shore bass ($35) and catfish ($70).

With a fare aboard each crash takes $8 off what they pay, and at the fourth they get out (`TaxiService.Dock`, `Patience`). Every fare has a clock set from the length of the road at 12 m/s plus 6 seconds: a late pickup loses the fare, a late drop-off loses the pay, and each second to spare is a $1 tip (`TaxiService.Pace`, `Grace`, `TipRate`).

Missions come from the notice board at the park's south-west corner (pink "!" on the map): Walking around: tutorial ($100, a tour of four shops), which opens all the others; Gone fishing ($150, three fish sold at the market), River pilot ($250, a boat up the river from the southern dock to the north one), Water fight ($300, soak three challengers in the park) and The number 9 ($400, a four-stop bus route in three and a half minutes). Nine more follow: Lost and found ($400, a suitcase found on the subway and carried to the café), Special delivery ($700, three pizzas to a roof party in four minutes), Fare dodger ($600, chase a runner from the taxi rank and zap them), Car wash ($500, a water balloon on each of five muddy cars), The big catch ($1,000, a tuna, a pike and a catfish in any order, which the market won't buy meanwhile: `Player.Reserved`), Fire drill ($800, the fire engine to three burning bins), Roof to roof ($900, a helicopter set down on three roofs) and Rush hour ($800, a councillor driven from City Hall to Inman Square, less $100 a crash), and Air mail ($1,200, six minutes: five parcels collected from a roof and dropped from a helicopter into 8 m circles by the sea, in Sennott Park, in the park, by the river and on the north shore; there are no spares, so one miss loses it). The board also quits the one in hand.

The toy shop (south-west block, star icon) sells a foam bat ($30), a zapper ($150) and water balloons ($5 each). Each is used with its hand's action button: the bat knocks down whoever is in reach, the zapper stuns the first person in a line 25 m ahead (or rattles a vehicle), and a balloon bursts where it lands. None works on a home lot or inside a workplace.

Parking lots lie outside the grid's two outer avenues (five), besides Central Square's. Abandoned cars, pickups, vans, SUVs and taxis stand in them: one in each lot with a usable bay, and another for every 16 bays (58 in all). Anyone may drive one off, and garaging it makes it theirs. A lot gets another, out of players' sight, when one is destroyed or taken home, or driven off and left 100 m from every player (which removes it).

Nobody dies on screen. A hurt townsperson flashes yellow, then red when badly hurt, falls over at zero health, vanishes after 90 seconds and is replaced out of sight. A knocked-out player wakes at home a few seconds later and pays a hospital fee.

A wrecked vehicle smokes and flashes red for 20 seconds, then explodes, hurting and throwing everything within 10 m. Wrecked traffic is replaced out of sight. `Game.FuseTime`, `VanishAfter` and `RespawnDelay` set these timings.

While driving, the HUD shows speed in mph and a bar for the vehicle's condition. The game menu has a Display row that makes the HUD more see-through (20% to 100%, kept between runs) and an "About and credits" page with the licence, the map-data credit and a link to the project page. Each hand and the backpack has a small picture beside its key. HUD boxes are drawn on the game's own opaque backing (`Build.Backing`), so 100% is truly solid. Vehicles no longer carry a floating condition bar; the driver's dashboard shows it. Signal masts are solid. Taxi pickups and drop-offs are each at least 180 m apart, and a delivery round's doors at least 130 m from the start and from each other, with five minutes for the round.

`README.md` and `LICENSE` (MIT) are for people arriving from GitHub; `MapData/LICENSE.md` covers the OpenStreetMap data (ODbL). `Server/` holds OpenTown vworld, the self-hosted world server (Python standard library, management pages on loopback, a Docker image, ECS and EKS files): see `docs/vworld.md` and `docs/vworld-runbook.md`. On AWS it runs always-on behind a load balancer or, cheaper, on demand: it stops itself when empty and a small wake function starts it for the next player. It was deployed on demand in December 2026 with a domain in front, and two iPads claimed a world, asked to join and were approved there; what has and hasn't been tried since is tracked in `docs/vworld-runbook.md`, not here.

Deferred ideas live in `TODO.md`. `docs/cambridge-plan.md` is the plan for attaching Central Square and The Port (Cambridge, Massachusetts) south of the grid. `docs/world-model.md` is the audit of how the town is defined and the agreed direction toward a data-driven map and an OpenStreetMap import.

A hundred and eleven real buildings are modelled by hand, each with a plainer version for distance (twelve round Kendall and Vassar Street: the Metropolitan Storage Warehouse, the lab building at 325 Binney Street, the One Kendall Square garage, 399 Binney and the complex's eight numbered buildings; 38 along the avenue, 40 named ones across the district, the church at Central Square and six neighbours, and 14 at corners where main streets meet). The first ten: City Hall, the Lafayette Square fire station, Market Central, the post office, the Central Square Building, Central Plaza, Saint Mary of the Annunciation, Saint Paul AME Church, the Margaret Fuller House and 907 Main at Columbia Street. Lafayette Square has its plaza, the white castle stands by Western Avenue, and three crosswalks at Inman Street are painted as rainbows.

Not done yet: tvOS and Windows builds, missions with a story or characters, planes, music, real art, a map hash on joining, more players than homes. Product name and company name are placeholders. The Apple team ID, bundle ID and the world's domain are not checked in: set `OPENTOWN_APPLE_TEAM`, `OPENTOWN_BUNDLE_ID` and `OPENTOWN_LINK_DOMAIN` before building for a real device, and put `ProjectSettings.asset` back afterwards (see `docs/runbook.md`).

## Only the user can

Accept Unity or Apple terms, activate licences, sign in to accounts, and approve large downloads.
