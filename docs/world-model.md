# How the town is defined, and what a map editor or a real-world import would need

An audit of the world as it is built today, the assumptions in it that would get in the way, and a
path to a town that is described by data. Written from the code at commit `f55a525`; the lake, docks,
boats, Old Town signals and prism-building interiors being added now are not described, only where
they would slot in.

## Since this was written

The audit below describes the code as it stood on 27 December 2026. Since then:

- The world runs further south (`Town.South`), and the first imported district stands there: Central
  Square, built by `District.cs` from `Resources/Maps/central.json`. That is a narrow version of
  stages 1, 2 and 8 for one district only; the rest of the town is still built by code.
- `RoadGraph.Link` takes a one-way flag and a street name, so a one-way street now has a surface and
  sidewalks. `OneWay` remains for the roundabout's lanes.
- `Build.Block` builds on any outline that doesn't cross itself; `Build.Prism` still needs a convex one.
- `Tools/osm_import.py` is the importer, for that district's needs only.

`docs/cambridge-plan.md` has the plan and what the first slice did.

## The short version

- The town is **code, not data**. `Town.Create` and its helpers place every road, building and bench
  with literal coordinates, and build the scene objects as they go. Nothing describes the town
  separately from the act of building it.
- The one real exception is the **road graph** (`RoadGraph`): junctions, links and derived sidewalks
  are plain data, and traffic, pedestrians and routing already work from it at any angle. It is the
  model for everything else.
- An editor or an import needs a middle layer: a **description of a town** that the generators
  write and a single builder reads. Most of the work is moving literal coordinates out of the
  builders and loosening four assumptions: axis-aligned buildings, north-south/east-west signals,
  flat ground, and fixed junction numbering.
- The linked Cambridge atlas is usable for **building outlines, heights and water**, less so for
  streets. OpenStreetMap is the better source for a connected street network.

## 1. How the world is defined today

### Ground and water

| Piece | Where | How it is defined |
|---|---|---|
| Land | `Town.Create` | Two flat planes at y = 0, one each side of the river. |
| Sea | `Town.Create`, `Sea.cs` | A tilted slab east of `Town.Shore`, a water plane at `Town.WaterLevel`. `Town.InSea` is a rectangle test. |
| River | `West.Create` | A flat bed and two tilted bank slabs between `West.RiverEast` and `RiverWest`; `West.InRiver` is a rectangle test. |
| World edge | `Town.Create` | Four invisible walls from `Town.WestEdge`, `HalfSize`, `North`. |

Water is a gap between ground planes with a bed below. Drowning only compares a character's height
with `Town.WaterLevel` (`Character.Soak`), so any hole in the ground that goes deep enough is water.
A lake would be a third gap; there is no general "water area" to add one to.

### Roads

`RoadGraph` (`Roads.cs`) holds:

- `Nodes` (junction positions), `Links` (which junctions each leads to) and `Edges` (two-way roads).
- `OneWay(from, to)`, a link in one direction with no sidewalk and no surface of its own. The Old Town
  roundabout uses it.
- `Signal[node]` and `Busy[node]` (a junction where drivers slow for a turn, worked out in `Finish`).
- `Walk`, the sidewalk graph. `Finish` derives it from `Edges`: a point each side of each road end,
  joined along the road and round each junction, with crossings marked `Signalled`.

Who reads it: `Npc` (drivers follow `Links`, walkers follow `Walk`), `Routing.Route` (the map's
route), `Signals` (where to put lights), `OldTown.Create` (draws a road surface for every edge after
the grid's).

Road **surfaces** are drawn two different ways. The grid's are long strips laid along
`Town.RoadLines` in `Town.Create`, independent of the graph. Old Town's and the west district's are
drawn per edge by `OldTown.Create`. Width, sidewalk offset and lane offset are the constants
`RoadGraph.HalfWidth`, `WalkOffset` and `Lane` for every road.

### Blocks and buildings

`Town.Create` contains a local function `Block(center)` that puts four 18 m buildings at ±12 m from
a block's centre. Which building is which is decided by position: the north-east one is an enterable
`Tower`, the south-west one gets a roof ladder, and a building whose position **equals** a named
constant (`Town.FishMarketSite`, `DinerSite`, `GrocerySite`, `ClothesSite`, `AutoSite`) becomes that
business.

| Kind | Built by | "Open" means | Inside |
|---|---|---|---|
| Solid block | `Town.Block`, `Town.Facade`, `Town.Windows` | Never; one box with trim. Some have a roof ladder. | Nothing |
| Tower | `Tower.Create` | Always: a door on its +X face, floors, stairs, an elevator, a roof door. | Shop floor fitted by its `Tower.Business`; offices above |
| Business | `Tower.Business` plus `FishMarket.Fit`, `ServiceJob.Fit`, `Tower.FitClothes` | As Tower | Counters, stock, job spots |
| Home | `Home.Create` (`Places.cs`) | Front and garage doors open only for its owner | Rooms, fittings bought later |
| Old Town prism / round / L | `OldTown.Building` | Never | Nothing |
| Auto shop | `AutoShop.Create` | Open-sided; a `Zone` volume | Props |
| Vehicle store | `Town.Dealership` | Open lot | Display vehicles |

So "open" is not a property of a building. It is which class built it. There is no way to say "this
footprint is a shop" without it being an 18 m square `Tower`.

Interiors are built in the same pass as the shell, in the building's own coordinates, from
`Furniture` pieces. `Tower` and `Home` use `Build.Wall`, which only builds walls along X or Z.

### What the builders leave behind: `TownLayout`

Builders register what the game needs to find later (`Places.cs`):

| List | Used for |
|---|---|
| `Spots` | Anything a player can interact with: a position, a label and an action, or a list of options |
| `Seats` | Places to sit; `TownLayout.Add(seat)` also adds its spot |
| `SafeZones`, `Homes` | Volumes where nothing takes damage (`Game.IsSafe`) |
| `Landmarks` | Places the map cursor steps through |
| `Icons` | Symbols on the map |
| `Doors`, `Elevators`, `Ladders` | Moving or climbable parts |
| `Towers`, `Shops`, `CashSpots`, `Displays` | Towers, their centres, coins, vehicles for sale |
| `FishMarket`, `Diner`, `Grocery`, `Cafe`, `AutoShop`, `ClothesCounter`, `Sea` | One named field per special place |
| `Footprints` | Written by several builders, **read by nothing**. The map is an overhead camera on the real scene (`MapView`), so it no longer needs them. |

`Spots` are closures: the label and action are C# functions created by whoever built the place. That
is convenient in code and is the main thing a data description cannot hold directly.

### Static and moving

Everything under the `Town` object is merged into a few meshes at the end of `Town.Create`
(`StaticBatchingUtility.Combine`) and can never move or appear later. Doors, elevators, signal lamps,
bought furniture and customers live under `TownLayout.Moving`.

## 2. Assumptions that would block an editor or an import

| Assumption | Where | Why it blocks |
|---|---|---|
| Coordinates are literals, compared by equality | `Town.RoadLines`, `ParkCenter`, the `*Site` constants, `OldTown.Plaza`, `West.Columns` | A building's role comes from `at == FishMarketSite`. Move anything and roles silently vanish. |
| Buildings are axis-aligned | `Build.Wall`, `Tower`, `Home.Construct` | Real streets and footprints are at every angle. `Home` is already built under a rotated root, which shows the way; `Tower` is not. |
| A Tower is an 18 m square with its door on +X | `Tower.Half`, `Tower.Create` | Any enterable building must be that shape and face east. |
| Signals know two directions | `Signals.Light(alongZ)`, `RoadGraph.WalkLink.CrossesNorthSouth`, `Npc.Drive` (`northSouth`) | A junction of diagonal streets cannot be given phases. This is why the Old Town plaza is a roundabout. |
| Signal hardware is placed at ±x, ±z of a junction | `Signals.Create` | Only right-angle crossings. |
| Junction numbering carries meaning | Grid node = `column * 5 + row`; Old Town's follow, then the west district's | `Npc.DriverRoad`, `West.Roads` and several tests address junctions by number. |
| One road width, one sidewalk offset | `RoadGraph.HalfWidth`, `WalkOffset`, `Lane` | No lanes, alleys or avenues. |
| Grid roads are drawn from `RoadLines`, not from the graph | `Town.Create` | Two sources of truth for where a road is. |
| Ground is flat at y = 0, water is a gap | `Town.Create`, `West.Create` | No hills; every new water body needs the ground re-cut by hand. |
| Nothing solid may sit exactly at road level | `West.Bridge`, noted in `CLAUDE.md` | Generated geometry will hit this constantly; it needs solving once, in the builder. |
| Four homes, on one block | `Game.MaxPlayers`, `Town.Create` | Fine as a rule, but the lots are literals. |
| Special places are single named fields | `TownLayout.Diner`, `Cafe`, … | One diner per town. `Session.Describe` in `Net.cs` lists the three jobs by name. |
| Both devices build the identical town | `Net.cs`: `Session.Describe` / `Mirror` walk `layout.Homes`, `Elevators`, `Sea.Areas`, the jobs and `Game.CashIds` **by position in the list** | A joined device with a different town reads garbage. Today this holds only because the town is the same code. |
| Saves hold no world | `Saves.cs` | Correct for one fixed town. With several maps a save needs to say which. |
| Tests use literal places | `GameplayTests.cs`: about 25 references to `Town.*`, `OldTown.*`, `West.*` constants and 15 literal positions | They pin the current town, not the rules. |

## 3. A proposed data model

One serialisable description, `TownMap`, that says what is where and nothing about how to draw it.
JSON-friendly so it can be saved, sent to a joining device, edited and imported.

| Part | Holds |
|---|---|
| `bounds` | The playable rectangle |
| `nodes` | Junctions: id, position, control (`none`, `signal`, `roundabout`) |
| `ways` | Roads: from and to node, width, lanes, one-way, sidewalks yes/no, bridge yes/no |
| `areas` | Polygons with a kind: `water` (with depth), `park`, `sand`, `paving` |
| `buildings` | Footprint polygon, height, colour, `use`, optional `interior` template, optional entrance edge |
| `props` | Placed things by kind: bench, tree, palm, dock, fountain, ladder |
| `places` | Named points: home lots, spawn points, landmarks |

`use` is the answer to "is it open": `solid`, `shop`, `workplace:diner`, `workplace:cafe`, `home:2`,
`special:autoshop`, and so on. An `interior` names a template (`tower`, `counter-shop`, `house`)
rather than listing walls; the interior stays code, chosen by data.

A small example:

```json
{
  "bounds": { "min": [-420, -190], "max": [190, 430] },
  "nodes": [
    { "id": "n1", "at": [-120, 0], "control": "signal" },
    { "id": "n2", "at": [-300, 0], "control": "none" }
  ],
  "ways": [
    { "from": "n1", "to": "n2", "width": 10, "sidewalks": true, "bridge": true }
  ],
  "areas": [
    { "kind": "water", "depth": 2.2, "outline": [[-240, -190], [-200, -190], [-200, 430], [-240, 430]] },
    { "kind": "park", "outline": [[-55, -55], [-5, -55], [-5, -5], [-55, -5]] }
  ],
  "buildings": [
    { "outline": [[33, 33], [51, 33], [51, 51], [33, 51]], "height": 16,
      "use": "workplace:diner", "interior": "tower", "entrance": 1 },
    { "outline": [[9, 33], [27, 33], [27, 51], [9, 51]], "height": 12, "use": "solid" }
  ],
  "props": [ { "kind": "bench", "at": [-30, -21], "facing": 180 } ],
  "places": [ { "kind": "home", "slot": 0, "at": [-99.5, -16.5], "facing": 0 } ]
}
```

How the existing code maps onto it:

- **Generators emit, they do not build.** `Town.Create`'s grid loop, `OldTown.Roads` /
  `OldTown.Create` and `West.Roads` / `West.Create` each become a function that adds nodes, ways,
  areas, buildings and props to a `TownMap`. The current town becomes one call:
  `TownMap.Default()`.
- **One builder reads it.** `TownBuilder.Build(map)` cuts the ground round the water areas, draws
  every way's surface from the graph (retiring the `RoadLines` strips), fills `RoadGraph`, builds each
  building by `use`, places props, and fills `TownLayout` as now.
- **Spots stay code.** The builder attaches them when it instantiates a `use`; the map only says
  which use goes where.
- **`TownLayout` loses its single named fields** in favour of lists (`Workplaces`, say), so a map can
  have two cafés or none.

The lake, docks and boats being added now are a good first customer: a `water` area, `dock` props,
and boat spawn `places`.

## 4. What an OpenStreetMap import would involve

| OSM | Becomes |
|---|---|
| `highway=residential`, `tertiary`, `secondary`, … | `ways`, with width from the class or the `lanes` / `width` tags |
| `oneway=yes`, `junction=roundabout` | One-way ways; a roundabout control |
| `highway=traffic_signals` on a node | `control: signal` |
| `bridge=yes` | `bridge: true` |
| `building=*` with `height` or `building:levels` | `buildings`: outline and height (levels × about 3.5 m when height is missing, a default when both are) |
| `shop=*`, `amenity=cafe` / `restaurant` / `fast_food`, `shop=clothes`, `shop=car_repair` | `use` (café, diner, clothes, auto shop, plain shop) |
| `natural=water`, `waterway=riverbank`, coastline | `water` areas |
| `leisure=park`, `landuse=grass`, `natural=beach` | `park`, `sand` |
| `amenity=bench`, `natural=tree` | `props` |

The steps, in order of how much work they are:

1. **Fetch and project.** Download a bounding box (the Overpass API returns JSON). Convert latitude
   and longitude to metres from the box's centre; at city scale a simple equirectangular projection
   is accurate to well under a metre.
2. **Make a junction graph.** OSM ways are polylines that share nodes. Split them where they cross,
   keep nodes used by more than one way as junctions, and either keep the bends as nodes or
   straighten gentle ones. Merge junctions closer together than a road's width, or the sidewalk
   logic in `RoadGraph.Finish` produces nonsense.
3. **Clean footprints.** Drop tiny sheds, simplify outlines to a handful of corners, and resolve
   overlaps with roads (OSM buildings are often closer to the centre line than a 10 m road allows).
4. **Decide what is open.** A tagged shop can map to a use. For the rest, a rule: say one building in
   ten, preferring those on a road, becomes an enterable shop. This needs the Tower generalised first
   (section 6, step 4), or only near-square, axis-aligned footprints qualify.
5. **Place the game's own needs.** Four home lots, a vehicle store, an auto shop and the jobs must
   exist somewhere. The importer either converts suitable buildings or reports what is missing.

Things to expect:

- **Scale.** The world today is about 610 m by 620 m with 68 block buildings (52 on the grid, 16
  across the river), 18 in Old Town, four homes and 53 junctions. One square kilometre of a real city is typically several hundred to a couple
  of thousand buildings and a few hundred junctions.
- **Performance.** Every part is a Unity primitive merged once at start-up. That is fine for a few
  thousand parts; a real neighbourhood with trim on every building is tens of thousands, slow to
  build on a phone. The builder would need to generate one mesh per building (as `Build.Prism`
  already does) and skip the trim past some distance, and probably build in chunks. `Npc`,
  `RoadGraph.NearestWalk` and `NearestRoad` are linear scans that would need an index.
- **Licence.** OSM data is under the ODbL. Shipping a map made from it requires visible credit
  ("© OpenStreetMap contributors") and, if the derived map data is distributed, offering it under
  the same licence. That is the map file, not the game's code or art.

### The Cambridge atlas

I opened <https://burhanazeem.github.io/open-cambridge/Cambridge.html>. It is one HTML page with its
data embedded as a compressed block. Unpacked, it holds:

| Set | Count | Each record |
|---|---|---|
| Buildings | 18,234 | A parcel id, a height, a type, the outline as polygon rings, and two more fields I did not identify |
| Parcels | 12,920 | Id, zoning and land-use fields, an outline |
| Water bodies | 50 | Outline |
| Streets | 2,494 | A name, a position, two angles, a length and a class |

Coordinates are integers in a local flat grid, not latitude and longitude. I did not confirm the
units: the page's legend gives heights in feet, and the scale of the numbers suggests the plan
coordinates are a fraction of a foot. The page credits Cambridge GIS (building footprints, street
centre lines, water bodies, FY2027 parcels) and the project's repository is MIT-licensed. I did not
check the City's own terms for the underlying data; that needs doing before shipping anything made
from it.

Is it usable? **For buildings and water, yes, and well**: real outlines with real heights, already
in flat coordinates, is exactly the `buildings` and `areas` input, and better than OSM's patchy
height tags. **For streets, not directly**: the records look like one entry per named segment
(position, direction, length), with no shared nodes, so they do not form a connected network. The
junction graph would have to be rebuilt by intersecting segments, or taken from OSM or the City's
centre-line dataset instead. It is also all of Cambridge, about 18,000 buildings, so an import would
take a neighbourhood-sized window, not the whole thing.

## 5. What a map editor would need

Two ways to build one:

- **In the Unity editor.** A window that loads a `TownMap`, draws it with handles, and saves the
  file. Much less to build, since Unity supplies picking, undo and the file dialogs. Only you can use
  it.
- **In the game.** Players can use it, including on iPad, but it needs its own camera, selection,
  undo, and saving, all in the game's own UI code.

The minimum that is worth having, in either:

1. Overhead view of the map with pan and zoom.
2. Roads: add a junction, drag one, join two, delete; set a junction's control.
3. Buildings: draw a rectangle (polygons later), set height and use.
4. Areas: draw water and park outlines.
5. Props and places: drop benches, trees and docks; place the four home lots.
6. Check: every junction has two roads, homes exist, required uses exist, nothing overlaps a road.
7. Play from here: build the map and start walking in it.

Item 6 matters as much as the drawing tools. The game has rules ("every junction needs at least two
roads") that today are kept by hand.

## 6. A staged path

Smallest useful step first. Each stage leaves the game playable and the tests passing.

| Stage | What changes | Unlocks | Invasiveness | Tests |
|---|---|---|---|---|
| 1. Describe, then build | Add `TownMap`. `Town`, `OldTown` and `West` emit it; a builder reads it. Same town comes out. Remove the unused `Footprints`. | A map that can be saved, diffed and sent | Medium: `Town.cs`, `OldTown.cs`, `West.cs` rewritten, little else | None should change; that is the check that it worked |
| 2. Roads from the graph only | Draw every road surface per way; drop the `RoadLines` strips. Per-way width. Stop addressing junctions by number. | Roads anywhere, of any width | Medium: `Npc.DriverRoad`, `West.Roads`, crossings | Tests using junction numbers or `Town.Crossing` |
| 3. Uses as data | `use` on each building decides what is built; `TownLayout` gets lists in place of single fields. | Any number of any business, anywhere | Medium: `Tower.Create`, `Businesses.cs`, `Net.cs` (`Describe` / `Mirror` loop over a list) | Tests that reach for `Layout.Diner` and friends |
| 4. Buildings at any angle and shape | Build a Tower under a rotated root, as `Home` does; choose the entrance edge; solid buildings from any polygon via `Build.Prism`. | Real footprints; enterable Old Town buildings | Larger: `Tower.cs`, `Build.Wall` callers | Tower tests |
| 5. Signals by approach | Phases keyed to which roads meet, not to compass direction; hardware placed along each arm. | Signals on diagonal junctions | Medium: `Signals.cs`, `Npc`, `RoadGraph.WalkLink` | The signal-cycle tests |
| 6. Water and ground as areas | Ground built round `water` polygons; `InSea` / `InRiver` become "which area is this point in". | Lakes and ponds without hand-cutting | Medium: `Town.Create`, `West.Create`, `Sea.cs` | Water and fishing tests |
| 7. Load a map from a file; send it on joining | The game starts from a `TownMap` file; a host sends it (or its hash) in the `Welcome` message. | Several towns; safe online play across them | Small once 1 to 3 are done | A new one: join with a different map |
| 8. Importer | A tool that turns an OSM extract or the Cambridge data into a `TownMap`. | Real places | Self-contained; quality depends on 4 to 6 | Its own |
| 9. Editor | See section 5. | Hand-made towns | Self-contained | Its own |

**Online play.** Today a joined device rebuilds the town from the same code and the host refers to
homes, elevators, fishing areas and coins by their place in a list. From stage 7 the host must send
the `TownMap` (or prove both have the same one) before the first state message, and the client must
build exactly that. A few hundred kilobytes of JSON once at joining is fine over the existing TCP
link. Until then, two devices on different versions of the game can already disagree; a version
number in `Hello` would catch that cheaply now.

**Saves.** A character save should record which town its home upgrades and parked vehicles belong
to once there is more than one.

## 7. Open questions for you

1. **Editor in Unity or in the game?** The first is a few days' work on top of stage 1 to 3; the
   second is a feature in its own right.
2. **Is a real place the goal, or a believable one?** A faithful import (every building where it
   really is) pushes hard on scale and performance. "A town shaped like a few blocks of Cambridge"
   lets the importer simplify freely.
3. **How big?** Everything about performance follows from this. Staying near today's size, with a
   real street pattern, is far easier than a square kilometre.
4. **What decides which buildings are open?** Tags from the source, a rule, or hand-picking in the
   editor.
5. **One town per game, or a choice?** A choice needs stage 7 and affects saves and online play.
6. **Hills?** Nothing here assumes them. Real terrain would touch vehicles, characters, roads and
   every builder, and is a separate project.
7. **Do the tests pin this town or the rules?** I would move them to a small purpose-built test map
   during stage 1 to 3, so the real town can change without breaking them.

## Decisions (27 December 2026)

Answers to the open questions above, from the project owner:

- **Source.** OpenStreetMap is the main source for a real area. Its licence (ODbL) needs an attribution line in the game.
- **How an area comes in.** Mostly by hand, not an automatic converter: a person works with an agent to pick the area, then to choose which real buildings become the shops, homes and workplaces the game needs. The data model should make that hand-work easy to record and redo.
- **Fidelity.** Aim above "believable": streets and building outlines should be recognisably the real place. Fidelity gives way where the game needs something to work (door positions, simplified junctions, interiors).
- **Size.** Unknown. Start by attaching an imported area to the existing map and grow it to find the practical limit.
- **Ground.** Flat, except for water depth. Elevation is a far-future goal.
- **Editor.** A far-future goal. For now it matters only as a check on the data model: nothing should be expressible only in code.

## Prior art: games and tools built on real map data

Read on the web on 27 December 2026. Nothing was run or tried, and these projects change quickly.

### Cycle Dash

[dash.dfeldman.org](https://dash.dfeldman.org/index.html) is a browser game: ride a bike through real cities, with
deliveries, tours and free riding. The page credits OpenStreetMap (ODbL) and AWS Terrain Tiles for elevation,
and says the first load is slow because a whole city streams in. It links to no source or blog. The source
turned up by search at [dfeldman/cityengine](https://github.com/dfeldman/cityengine); everything below comes
from that repository's `README.md`, `DIRECTION.md`, `CREDITS.md` and `docs/`. GitHub reports **no licence**
for it, so borrow ideas, not code. Its author describes it as entirely AI-written.

**Pipeline.** All offline, before the game ships (`npm run bake`); the running game calls no map service.

- OSM comes from a local Geofabrik extract cut with `osmium`, with Overpass only as a fallback. Public
  Overpass cost them hours of rate-limit errors; the local cut takes a minute or two (`OSM-DATA.md`).
- Streets are split at every shared node into a graph, and only the largest connected piece is kept.
- A tag layer borrowed from streets-gl (MIT) reads heights, levels and colours. Buildings are drawn from
  seven invented facade styles, seeded by OSM id, so a re-bake changes nothing.
- The map is 200 m tiles of JSON with whole-centimetre coordinates and baked heights (`MAP-FORMAT.md`).
- Hand fixes are **patches**: suppress, override or add, keyed to stable OSM-derived ids, applied after the
  bake. Area-wide style (trees, crowd, traffic) comes from drawn **zones**, not code.
- The renderer streams tiles with levels of detail, and uses smaller memory budgets on phones.

**What the author found hard.**

- **Intersections.** Called "the single biggest issue for real players": kinks, off-centre crossings, divided
  streets that split and rejoin, clusters of nodes standing for one junction (`INTERSECTIONS.md`). It took
  merging, re-centring, smoothing and named hand corrections. A later audit of San Francisco still listed
  hundreds of junction clusters and width jumps (`JUNCTION-AUDIT.md`).
- **Silent loss.** Sixty-nine landmarks had stopped appearing because the bake replaced the outlines their
  ids named, and every step reported success (`PIPELINE.md`).
- **Hand-modelling buildings does not scale.** The new direction is a few typical styles per neighbourhood,
  with each building assigned to one, and custom models only for landmarks (`DIRECTION.md`).
- **Draw calls and memory**, not the data, limit speed: desktop frames are bound by mesh count, and iPhones
  needed a much reduced tier (`PERFORMANCE.md`, `README.md`).
- **Courtyard blocks and rivers** are OSM *relations*; an early bake that read only ways lost them (`README.md`).

The same repository has a partly finished C++ and Godot port (`port/`), a sign that the author is moving
beyond the browser renderer. I did not find a stated reason.

### Neon Gamewall's real-city list

[neongamewall.com/real-city-games](https://neongamewall.com/real-city-games) is a curated list of 47 free browser
games set in real places, by many makers. It is a directory, not a tool, and describes no shared pipeline. Many
use OSM; a few use national terrain scans or live data; several say which parts are invented. Three worth
knowing:

- [Bike Around NYC](https://tympanus.net/codrops/discover/ride-a-bike-through-new-york/): OSM, Overture and NYC
  Open Data merged into one map database, offered under ODbL; gaps are guessed; shop names are invented.
  No build pipeline or repository is described.
- [Sorpasso](https://neongamewall.com/game/sorpasso): the player types two cities and drives the real route
  (OpenStreetMap, OSRM, OpenFreeMap) through generated scenery.
- [Earth (Modded)](https://neongamewall.com/game/earth-modded): the player types an address and lands there after
  12 to 25 seconds; one visit loaded about 123 MB. How it builds the place is not described.

That is the whole "pick your city" flow seen: a text box, a list of matching names, then a wait. It suits
games that accept whatever the data gives. OpenTown's hand-curated areas are a different thing.

### Tools

| Tool | What it does | Use to OpenTown |
|---|---|---|
| [osmium-tool](https://osmcode.org/osmium-tool/) (GPL-3) | Cuts and filters OSM extracts on the command line. | **Yes**, to make a fixed, repeatable source file for an area. A build tool, so it does not ship. |
| Overpass API | Queries OSM for a box, returns JSON. | **Yes** for one neighbourhood; cache the reply. |
| [OSMnx](https://osmnx.readthedocs.io/en/stable/getting-started.html) | Python: street graphs, simplification, merging of junction clusters and divided roads. | **Likely**, in the import script, for the hardest step. |
| [osm2streets](https://github.com/a-b-street/osm2streets) (Apache-2.0) | From A/B Street: OSM to detailed street geometry, merging dual carriageways and needless junctions. Says its API is not stable. | **Maybe**. Richer than we need; good to compare against. |
| [streets-gl](https://github.com/StrandedKitty/streets-gl) (MIT) | Web renderer of OSM in 3D. | **Reference only**: its reading of building tags is worth copying, with credit. |
| [Overture buildings](https://docs.overturemaps.org/guides/buildings/) (ODbL) | OSM footprints conflated with other sources and ML roofprints. | **Later**, if OSM has holes where we look. |
| [OSM2World](https://osm2world.org/) | OSM to textured 3D models (glTF, OBJ). | **No**: it makes meshes, not data our builder or junction graph can use. |
| [Blosm](https://github.com/vvoovv/blosm) (GPL) | Imports OSM and terrain into Blender. | **No**, except to preview an area. |
| [PMTiles](https://docs.protomaps.com/pmtiles/) | One-file tile archive read in pieces over HTTP. | **No**: a single neighbourhood does not need it. |

### What this suggests for OpenTown

Worth adopting:

- **Import offline, commit the result.** Keep the raw OSM cut and its date, and never query at run time.
- **Keep hand work separate from the import.** An area is the imported `TownMap` plus a patch file
  (suppress, override, add) and the `use` choices, all keyed to OSM ids. Then "redo" means re-import and
  re-apply. Design this into stage 1's model, before the stage 8 importer.
- **Fail loudly when a patch or a chosen shop no longer matches anything.**
- **Treat junction clean-up as the main work of stage 8**, not one step of it: merge node clusters, centre
  each junction on its streets, forbid short kinks, and have a script list the bad ones. Drawing road and
  lane paths from the same geometry (stage 2) avoids their paint-versus-path mismatch.
- **One small test area** (their 500 m `sf-mini` bakes in seconds), then grow, counting meshes and load time.
- **Style by neighbourhood, chosen by seed**, with custom building code only for a few landmarks.
- **Zones** as an `areas` kind, for trees, crowd and traffic density.

To avoid:

- Reading only OSM ways; courtyard buildings and rivers need relations.
- Numbering roads or junctions by import order. Use ids made from OSM ids.
- Building each facade from many separate objects; mesh count is what ran out for them.
- A player-typed "any city" feature. It conflicts with hand-picked homes, shops and jobs, and nothing read
  here shows it working well for a game with rules.

