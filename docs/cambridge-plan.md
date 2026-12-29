# Bringing Central Square and The Port into OpenTown

Task: plan how Central Square and The Port (Area 4), Cambridge, Massachusetts, join the OpenTown map, by adjacency or by replacing a section. This is a plan only; no code has changed.

**How to read the numbers.** **(M)** = measured for this plan from OpenStreetMap through the Overpass API on 28 December 2026. **(S)** = taken from a named source. **(E)** = my estimate. Polygons I drew by hand around the neighbourhood are approximations of the official boundary, so areas are good to about 5%.

**Short version.** Attach it to the south of the grid, turned 52° clockwise so Massachusetts Avenue runs straight on from the grid's western avenue, with the existing river playing the Charles and the sea front becoming a headland. Place things at half real distance, keep buildings and streets at real size, and keep about one building in five. Join it to Old Town with a subway. Start with 300 m of Mass Ave.

---

## 1. The place in brief

**The Port** is a wedge of dense housing between four edges: Massachusetts Avenue (south), Prospect Street (west), Hampshire Street (north) and the Grand Junction railroad tracks (east) **(S: Wikipedia, citing City of Cambridge)**. **Central Square** is not a neighbourhood but the commercial strip along Mass Ave where The Port, Cambridgeport, Riverside and Mid-Cambridge meet; a state Cultural District since 2012 **(S: Wikipedia)**.

What makes it recognisable:

- **One wide main street** lined with four- to six-storey brick and stone commercial blocks, meeting Prospect, River, Western and Magazine in one sprawling junction.
- **A fan of streets, not a grid.** Mass Ave, Broadway, Harvard and Hampshire all leave at slightly different angles, so blocks are long thin trapezoids.
- **Small wooden houses packed tight**: three-storey "triple-deckers" with stacked porches, on narrow one-way streets.
- **Civic stone**: City Hall with its clock tower, the post office opposite, the Y, the fire station at Lafayette Square, and a church every other block (29 places of worship in the wider box **(M)**).
- **Night life and paint**: music clubs, a dance studio, and a pedestrian alley whose walls are legally covered in graffiti.
- **Pocket parks** with basketball courts, tot lots and community gardens.
- **The Red Line** underneath, and a bus hub on top.

### Measured facts

| Fact | Value | Basis |
|---|---|---|
| The Port, four sides | Mass Ave 748 m, Prospect 957 m, Hampshire 1,154 m, railroad 727 m | M (corner to corner) |
| The Port, area | 75 ha | M (my four-corner polygon) |
| Central Square plus The Port, study polygon | 95 ha, inside a box 1,250 × 1,267 m | M |
| Current OpenTown world | 610 × 620 m = 38 ha, a good part of it water | From `Town.cs` constants |
| Mass Ave bearing | 128° (runs north-west to south-east, 38° off east-west) | M |
| Cross streets (Columbia, Windsor, Norfolk, Portland, Pine, Cherry) | 13° to 25° east of north | M |
| Long streets | Broadway 118°, Harvard 114°, Washington 109°, Main 96°, Hampshire 138° | M |
| Buildings in The Port | 1,030 outlines (386 tagged apartments, 239 houses of some kind, 51 retail, 24 garages) | M |
| Buildings in the Central Square strip | 421 outlines (overlaps The Port slightly) | M |
| Named buildings in the study polygon | 80 | M |
| Traffic-signal nodes | 47 in the study polygon; 45 in The Port and the strip, forming 23 separate signalled junctions | M (nodes within 35 m merged) |
| Road segments in the study polygon | 223 | M |
| Residents of The Port | 7,263 in 2,523 households (2005) | S: Wikipedia citing city data; old |
| Transit | Central station (Red Line, in tunnel); buses 1, 64, 70, 83, 91 | M for the station; S: Wikipedia for routes |
| Bike-share docks in the wider box | 19 | M |

**One-way streets (M, tag `oneway=yes`; directions to be read at import).** Whole length: Western Avenue, River Street, Green, Pearl, Brookline, Inman, Cherry, Pine, Washington, School, Tremont, Elm, Market, Berkshire, Bristol, Lincoln, Hunting, Harding, Essex, Auburn. Part of their length: Windsor, Norfolk, Harvard, Bishop Allen Drive, Main, Magazine, Franklin, Pleasant. Two-way throughout: Mass Ave, Prospect, Broadway, Hampshire, Columbia, Portland. In short: the big streets are two-way, nearly every small one is one-way, and River/Western are a one-way pair to the Charles.

**Parks and open space inside the area (M, by name in OSM):** Sennott Park, Clement G. Morgan Park, Jill Brown-Rhone Park (Lafayette Square), Greene-Rose Heritage Park, Squirrel Brand Park and community garden, Moore Street community garden, Market Street Park, Washington Elms tot lot, a basketball court beside the youth centre, tennis courts.

---

## 2. Three ways to do it

Current world for reference (X runs west to east, Z south to north):

```
Z 430 ┌──────────────┬────┬──────────────────────────┐
      │ lake         │    │        OLD TOWN          │ sea
      │ WEST         │ r  │   ring + plaza (0,300)   │
  190 │ DISTRICT     │ i  ├──────────────────────────┤
      │              │ v  │  5 x 5 GRID              │ marina
      │              │ e  │  homes, park, shops      │ (Z 15)
 -190 └──────────────┴─r──┴──────────────────────────┘
     X -420        -240 -200                    160  190
```

North is taken by Old Town, west by the lake and the far bank, east by the sea and marina. **South is the only open edge**, and it is also the right one: on the real map Central Square lies down Mass Ave from Harvard Square, and Old Town is already our "old square at the top".

### Option A: plain adjacency, true north kept

Hang the district below the grid exactly as it sits on a real map.

```
      │ river │   GRID                  │ sea
 -190 ├───────┴─────────────────────────┤
      │      ╲  Hampshire               │
      │  Prospect ╲   THE PORT   ╲      │
      │ ─ ─ ─ ╲ ─ ─ ─ ─ ─ ─ ─ ─ ─ ╲ rail│
      │  CENTRAL SQ ╲ Mass Ave ╲        │
```

| | |
|---|---|
| Good | The simplest importer (no turning). The map matches any real map. Nothing existing changes, so existing tests stay. |
| Bad | No street lines up with anything. Mass Ave meets the grid at 38°, so the join is an invented wedge of road. Every building, including every shop, sits at an angle, so nothing can be entered until towers can be turned (stage 4). The Charles has no counterpart: River Street and Western Avenue end at nothing. |
| Breaks | Only tests that assume the world's size. |

### Option B: replacement

| Replace | Room | What happens | Verdict |
|---|---|---|---|
| The west district (180 × 620 m) | The Port at one-fifth scale | Too small to recognise; loses the lake, its dock and its fish | No |
| Old Town (about 250 × 250 m) | Central Square's strip only, at 0.6 | Loses the ring, roundabout, halls, café and their signals, all recently fixed; The Port does not fit | No |
| The grid (380 × 380 m of land) | The Port at 0.4 | Everything in the grid has to be re-sited: four homes, park, all eight businesses, auto shop, dealership, taxi rank, delivery addresses, 25 junctions. Sites are compared by fixed coordinates and junctions by number, so most of the 66 tests break at once. Every saved character's home moves. | Only as a far-future "Cambridge is the whole game" |

Replacement throws away working, tested town to gain a real one at a scale too small to enjoy. It also removes the neutral ground where rules are tested.

### Option C (recommended): "Mass Ave runs south"

Four moves that work together.

**1. Turn the real map 52° clockwise.** Mass Ave then runs exactly north to south and becomes the continuation of the grid's western avenue (X = -120). Real geography falls into place by itself:

| Real direction | Becomes | Which in the game is |
|---|---|---|
| Up Mass Ave to Harvard Square | North | The grid, then Old Town |
| Down Mass Ave to MIT and the railroad | South | The new south edge of the world |
| River Street and Western Avenue to the Charles | West | **The existing river** |
| The Port, off the east side of Mass Ave | East | Toward the sea |

So the river already in the game becomes the Charles, and River Street (one-way in) and Western Avenue (one-way out) each get a bridge, as they have in real life. The railroad tracks become the southern edge of the world: an embankment and fence is a far better boundary than an invisible wall, and the real line crosses Mass Ave and Main Street at street level.

**2. Place things at half distance, build them at full size.** Positions are scaled by 0.5; streets, houses and shops stay their real size. That means keeping about every other minor street and one building in five (section 3).

**3. Let the land grow east into the sea.** The Port is wider than the land between river and shore, so south of the marina the coast swings out into a headland. The marina ends up in the crook of a bay. Hampshire Street becomes the shore road. This is the plan's biggest liberty: really it is the edge of another neighbourhood.

**4. A subway.** Central station gets its Red Line. The other end is an invented station under Old Town's plaza. It is the fast way across a world that is about to double in length, and it gives couch co-op players a way to regroup.

```
Z -120 ══╤═══════════ grid's south road ═══════╗
         │                                     ║ sea
  -190 ──┼── grid land ends ───────────────────╝   · · marina bay · ·
   Y ■   │ ■ City Hall                                      ___ B Inman Sq
  PO ■   │                                    ___---‾‾‾‾       (322,-166)
 -300 ═══╪═ Western Ave → bridge      ___---‾‾ Prospect St       │
 -350 ═══A═ River St ← bridge  ---‾‾‾‾      ▒ Sennott Park       │ Hampshire
  river  │ ▓ alley      Whole-food ■                             │ = shore road
         │ ♪ clubs          gardens ▒    THE PORT                │
 -545    L Lafayette Sq ■ fire stn                               │   sea
         │ ╲ Main St          ▒ courts, flats, tot lot           │
 -724    D════════ railroad embankment: world's edge ════════════C (240,-738)
       X -120                                                 240   340
```

A = Mass Ave at Prospect (-120, -350). L = Lafayette Square. Coordinates are from the formula in section 6.

| | |
|---|---|
| Good | A real seam: one avenue simply carries on. The west side of Mass Ave faces east, which is the one way today's `Tower` can already face. The river and its boats gain a reason to go south. Nothing existing moves. |
| Bad | The map is turned, so north is not real north (a compass rose on the map can show true north for people who know the place). Cambridgeport and Riverside shrink from 900 m to an 80 m stub. The sea front and river both need extending, which means water defined by shape and not by "X greater than the shore line" (stage 6). |
| Breaks | Tests that assume the world's bounds or a straight shore; nothing about homes, shops or signals. |

### A variant worth keeping in the pocket: the detached island

Build the district at real orientation and scale, 2 km away, reachable only by subway. No seam, no rotation, full fidelity. It conflicts with "an attached area", and nobody can drive there. But it is a good **staging trick**: the first slice can be built and judged in isolation before the join is made.

---

## 3. Recommendation and scale

**Option C, at 0.5 on positions.**

Why 0.5:

- At full scale the area is 95 ha, two and a half times the entire current world, and Mass Ave alone would be longer than the map is today. Everything that makes the town run (merged meshes, townspeople, 20 state messages a second) was sized for 38 ha.
- At 0.5 the kept cross streets land about 75 m apart **(E)**, close to the grid's 60 m, so driving and walking feel the same either side of the seam.
- The scale is one number in the import settings. Trying 0.67 or 1.0 later is a re-run plus some re-picking of buildings. That is the "grow it and see" experiment the Decisions call for, with a safe starting point.

Resulting size:

| | Today | With the district |
|---|---|---|
| X range | -420 to 190 (610 m) | -420 to about 340 (760 m) |
| Z range | -190 to 430 (620 m) | about -750 to 430 (1,180 m) |
| Bounding box | 38 ha | 90 ha, much of it sea |
| New land | | about 24 ha **(E: a quarter of 95 ha)** |
| The Port itself | | about 445 m wide × 570 m deep |

**How many buildings to keep (E).** About 1,400 real outlines; a quarter of the land at half scale holds roughly 350 at real size, fewer once game-width roads are drawn. Target **about 250**: some 14 enterable, 40 hand-picked landmarks and street-wall blocks, the rest houses chosen by rule (largest per lot, drop garages and sheds). The current town has on the order of 120 buildings **(E)**, so this triples the count. Mesh merging should cope, but it must be measured in the first slice.

**Signals to keep (E): 12 of the 23**, at Mass Ave with Prospect/River, with Western, with Main (Lafayette Square) and at the railroad; Prospect with Bishop Allen, Harvard, Broadway and Hampshire; Broadway with Columbia, Windsor and Hampshire; Main with Windsor.

---

## 4. Real places and what they do in the game

Only public places are used. **Suggestion:** keep the real names of streets, squares, parks and civic buildings, and invent names for every business (real shop and club names are trademarks). The two public housing developments are people's homes; they appear as unnamed courtyard flats with their playground and courts, never as a mission target.

| Real public place | Where (after turning) | Game function |
|---|---|---|
| City Hall (clock tower) | East side of upper Mass Ave | **Mission board**: the mayor's office hands out missions. Landmark. Clock chimes on the signal clock. |
| Post office, opposite | West side | Second parcel round (`DeliveryJob`); real post office, real job |
| YMCA and YWCA | West and east of Mass Ave | Gym: restores health; later, a sprint or strength boost. No pool (no swimming). |
| The big junction and its plaza | A | Bus hub, food truck pitch, subway entrances, the district's taxi rank |
| Central station | Under Mass Ave at A | **Subway** to Old Town |
| Graffiti alley (a public footpath) | Just east of Mass Ave below A | Walk-through landmark. Paint balloons leave colour on these walls only, and it stays. |
| Music clubs and theatre near Brookline Street | West side, toward Lafayette Square | **Venue job**: load-in round (carry amps from a van before doors), then a door shift (`ServiceJob`) |
| Dance studio in the old hall | Mass Ave | A dance spot: emotes; later a rhythm game |
| Supermarkets on Prospect and Mass Ave | East of A | Second grocery shift |
| Ice cream and cafés near Lafayette Square | L | Café shift, with ice cream as the goods |
| Fire station at Lafayette Square | L, west side | Mission source; home of a future fire engine |
| Library branch | West of Mass Ave | Quiet interior; "overdue books" delivery mission |
| Churches (a dozen in The Port) | Throughout | Spires as landmarks to steer by; none enterable at first |
| Sennott Park and the court by the youth centre | North-centre of The Port | **Basketball**: a hoop game using the balloon throw |
| Clement G. Morgan Park, Greene-Rose Park, tot lots | Centre and south | Benches, townspeople resting, cash pickups |
| Community gardens (Squirrel Brand, Moore Street) | Centre | **Garden job**: beds ripen on a timer like fishing patches restock; sell produce to the grocery |
| Jill Brown-Rhone Park, Lafayette Square | L | Food truck's second pitch; meeting point |
| Bike-share docks (19 real ones) | 6 kept | **Town bikes**: take a free bicycle at any dock, return it at any other |
| Grand Junction tracks | South edge | World boundary; two level crossings with barriers; later, a train |
| River Street and Western Avenue bridges | West of A | One-way pair over the river; start line for a rowboat race |
| Triple-deckers | Every side street | Solid housing first; later, homes (below) |

**Do the four homes move to The Port?** Not yet. The four lots in the grid are fixed coordinates that saves and many tests depend on. Later, The Port offers a better idea than four more boxes: **one triple-decker, a flat per floor**, which a group of friends buys into. That needs homes as data (stage 3) and a turned house (stage 4).

**New functions the area suggests**

| Idea | Built from |
|---|---|
| Subway | A train is a sideways `Elevator`: doors, `Character.Carry`, a list of stops. Stations are rooms reached by stairs or the existing elevator. |
| Bus route job | The bus already exists. Like the taxi: stops on a route up Mass Ave to Old Town, a timer per stop, pay per rider. |
| Food truck shift | `ServiceJob` with the counter in a parked van |
| Bike lanes | A painted lane on wide ways; cyclists among the townspeople |
| One-way streets | Needed for real; also a new thing to get wrong in a car |
| Level crossings | Barriers on the signal clock |

**Mission locations** (for the missions work now starting)

1. **Parade permit.** City Hall wants three stamps before the clock strikes: post office, fire station, the Y.
2. **Load-in.** Get the band's gear from a van at the plaza into the club before doors.
3. **Paint the alley.** Cover every panel of the alley with paint balloons before the rain timer.
4. **Garden rescue.** A heat wave: water every bed in two gardens with water balloons.
5. **Last bus.** Drive the night route from the square to Old Town without missing a stop.
6. **Head of the river.** Row from the River Street bridge to the northern bridge against the clock.
7. **Hoops for the block.** Beat three townspeople at the park court.

---

## 5. What the engine needs first

In order, tied to the stages in `docs/world-model.md` section 6. Option C adds to the town and moves nothing, so most existing tests should not change; that is the main reason to prefer it.

| # | Need | Stage | Why this district needs it | Tests likely to move |
|---|---|---|---|---|
| 1 | The town described as data (`TownMap`), with ids taken from OSM and a separate patch file | 1 | The district arrives as data, not code | None; "same town comes out" is the check |
| 2 | Roads drawn per way: own width, one-way with a surface and sidewalks, ways that bend | 2 | Narrow one-way streets; Mass Ave wider. Today `RoadGraph.OneWay` has no surface or sidewalks. | Tests using junction numbers or `Town.Crossing` |
| 3 | Uses as lists | 3 | A second post office, grocery, café and taxi rank | Tests that reach for `Layout.Diner` and similar single fields |
| 4 | Buildings at any angle; solid buildings from any outline | 4 | Everything off Mass Ave is turned 13° to 25° | Tower tests |
| 5 | A small shopfront interior (about 8 × 16 m) beside the 18 m tower | 4 | Real street-wall shops are narrow and deep | New tests only |
| 6 | Signals by approach, more than two phases | 5 | Signals off the grid already work with a main street and a cross street; the square has five arms | Signal-cycle tests |
| 7 | Water and coast as shapes | 6 | The headland, the bay, the river running on south, two more bridges | Water, drowning, boat and fishing tests |
| 8 | Both devices prove they have the same map | 7 | A joining device must build the identical district; send a hash of the map in `Welcome` and raise `Session.Version` | One new test: join with a different map is refused |
| 9 | The import tool | 8 | Section 6 | Its own |
| 10 | World bounds from the map | with 1 | `Town.Center`, `Length`, `MapSpan`, the overhead map camera, upkeep and respawn ranges | Any test asserting the world's extent |
| 11 | Subway, bus route, town bikes | new | Section 4 | New tests |

**Shortcut for the square itself.** The real junction is two junctions about 40 m apart (Prospect/River, then Western) **(E)**. Modelled as two ordinary signalled junctions, it works with today's two-phase signals and item 6 can wait.

**Things most likely to bite**

- A subway platform below ground means a hole in ground that is currently one flat slab, and a place where "below y = 0" is not water. Prototype it early or keep stations at street level at first.
- The current town generators and the imported district must not both claim the strip south of the grid (Z -190 to -150). Check what is there now.
- 250 more buildings and 12 more signals: measure frame time and the size of a state message on the iPad before growing further.
- Townspeople and traffic are spread over the whole road network; a network twice the length needs twice the people or looks empty.

---

## 6. The import, step by step

Done by hand with an agent, offline; the result is committed. Nothing is fetched while the game runs.

1. **Cut.** Download the Massachusetts extract from Geofabrik, cut the box 42.3605 to 42.3745 N, 71.1075 to 71.0895 W with `osmium`, and commit the cut with its date. Use the Overpass API only for exploring.
2. **Project.** Flat local metres around the Mass Ave and Prospect junction (42.3654 N, 71.1036 W): `x = (lon + 71.1036) × 82,255`, `y = (lat - 42.3654) × 111,132`. Error over 1.2 km is well under a metre **(E)**.
3. **Turn, scale, place.** With s = 0.5: `X = -120 + s × (0.616 x + 0.788 y)`, `Z = -350 + s × (-0.788 x + 0.616 y)`. Checked on four corners: Inman Square lands at (322, -166), Mass Ave at the railroad at (-124, -724).
4. **Clip** to the outline: railroad, Hampshire, a line one block west of Mass Ave, and the top of the City Hall block.
5. **Streets to a junction graph.** Keep named streets of the kept classes; drop every other minor cross street by a list in the patch file; merge junction nodes closer than 15 m; centre each junction on its streets; straighten kinks; record width class and one-way direction from the tags. A script lists every junction with fewer than two roads or an arm shorter than 12 m. Expect this to be most of the work, as it was for Cycle Dash.
6. **Buildings.** Read outlines (ways and relations). Move each by the formula but keep its real size and turn it 52°. Drop garages and sheds, then anything overlapping a road or another kept building, largest first.
7. **Pick and tag by hand.** A table keyed by OSM id gives each chosen building its `use` (shop, workplace, landmark, solid), its entrance edge, height and colour. This is the "which real building becomes the diner" conversation.
8. **Patch file.** Everything done by hand lives apart from the import: suppress, override, add, each keyed to an OSM id. Re-importing replays it and stops loudly if an id has gone.
9. **Cross-check heights** against the Cambridge atlas (building heights, FY2027 parcels) once its terms of use are confirmed. Until then heights come from OSM `building:levels` or a rule.
10. **Preview.** Draw the `TownMap` as an SVG first (seconds, no Unity), then load it in the editor and walk it.
11. **Credit.** Add "Map data © OpenStreetMap contributors, available under the Open Database License" to the game menu and the map legend. My reading, not legal advice: the game needs the credit; the imported map file is a derived database and should be offered under the same licence if the game is distributed.

---

## 7. A first slice

**Three hundred metres of Mass Ave: City Hall to the alley.**

| In | Out, for now |
|---|---|
| Mass Ave continued south from the grid corner (-120, -120) to just below A | The rest of The Port |
| The square as two signalled junctions | Five-way signals |
| River Street and Western Avenue as one-way stubs to two new bridges | The headland and bay |
| About 20 buildings: City Hall and the post office as solid landmarks, a street wall both sides, two west-side shops enterable with today's tower | Turned or narrow interiors |
| The alley as a footpath with coloured walls | Paint that sticks |
| One bus stop pair and one bike dock | Subway |

What it proves:

- The pipeline end to end: cut, project, turn, patch file, `TownMap`, builder.
- That 0.5 feels right on foot, on a bicycle and in a car, before 250 buildings depend on it.
- One-way roads with surfaces and sidewalks, and traffic that obeys them.
- That a joined device builds the same new streets (map hash in `Welcome`).
- Whether a stranger says "that's Central Square".

It needs stages 1 and 2 and a narrow piece of 3; it does not need 4, 5 or 6. Tests: one that the imported district loads with every junction having two roads, one that a driver never enters a one-way street the wrong way, one for the join refusal.

---

## 8. Questions for you

1. **Turned map.** Is north-not-being-north acceptable in exchange for Mass Ave joining the grid and the river being the Charles?
2. **Names.** Real names for streets, parks and civic buildings and invented names for businesses: agreed? Should the district be called Central Square and The Port in the game?
3. **The housing developments.** Unnamed courtyard flats, never a mission target: is that the right level of care, or leave those blocks as park?
4. **Hampshire Street as a sea front.** The biggest invention here. Keep it, or end the district at Broadway and leave the coast alone?
5. **Scale.** Start at 0.5 and re-run larger later, or go straight to 0.67?
6. **Subway.** Old Town as the far end? A third stop on the west bank?
7. **Homes.** Should the shared triple-decker eventually replace the four houses, or sit beside them?
8. **You know the place.** What must be there for it to feel right that a map cannot tell me?

### Answers (28 December 2026)

| # | Question | Decision | What follows |
|---|---|---|---|
| 1 | Turned map | Rotate the whole world, so Cambridge keeps true north | Proposed way: leave every coordinate where it is and turn the game's idea of north by 52 degrees (compass, map "N", any street called North). The existing town has no real north to lose, so this costs a constant, not a rebuild. Mass Ave still joins the grid's western avenue. |
| 2 | Names | Real names throughout, businesses included | Other people's trade names are fine for a private build; they would need a pass before any public release. Keep them in map data, not code, so that pass is a data edit. |
| 3 | Housing developments | Named (Newtowne Court, Washington Elms), treated as homes | Never a mission target. Candidates for player flats, see 7. |
| 4 | Hampshire Street | Keep the sea front | The coast bulges east into a headland. |
| 5 | Scale | Two-thirds of real distance | Supersedes the 0.5 figures in section 3: the district is a third longer each way than stated there, about 1.8 times the land. Sizes need recalculating before the first slice. |
| 6 | Subway | Three stops: Central, Old Town, west bank | |
| 7 | Homes | Flats in The Port replace the four houses eventually | Breaks saves and many tests when it happens, so it is its own later stage; until then the houses stay. |
| 8 | Must-haves for the first build | Graffiti alley, City Hall and its lawn, music venues, parks with basketball | The first slice (City Hall to the graffiti alley) already covers two; a venue on that stretch makes three. |

### First slice built (28 December 2026)

What went in, and where it departs from sections 6 and 7:

- **Built:** Mass Ave from the grid's south-west corner to Norfolk Street; Inman, Prospect and Norfolk Streets across to Bishop Allen Drive; signals at Inman and Prospect; Western Avenue and River Street as a one-way loop to the bank, joined there by a stand-in for Memorial Drive; 52 of the 60 real outlines in the strip; City Hall with lawn, clock tower and notice board; Modica Way as a painted footpath; two bus stops and two bike docks as props; 65 real names.
- **Buildings are scaled with their positions**, not kept at real size: at two-thirds spacing, real-size buildings overlap their neighbours and a street wall cannot survive. Heights are real.
- **Blocks are squeezed, streets are not.** Each kept street has the game's width; everything between two streets is squeezed evenly to fit (`gutters` in the patch file). This is what keeps party walls touching.
- **The extract came from the Overpass API**, not a Geofabrik cut, and is committed as `MapData/cambridge/central-slice.json`.
- **Not done:** bridges at the ends of Western Avenue and River Street; the other one-way streets (Inman, Norfolk and Bishop Allen are two-way here); narrow or turned interiors (the two enterable shops are today's square tower, standing where the Cantab Lounge and Chipotle are); a venue job; basketball; the subway; a map hash on joining (the map ships in the build, so `Session.Version` covers it for now); the `TownMap` data model for the rest of the town.

### Second slice built (29 December 2026)

- **Built:** Mass Ave on to Sidney Street and Lafayette Square with the fire station; Main, Columbia, Cherry and Washington Streets; Harvard Street, Broadway and Market Street; Inman, Prospect and Norfolk carried through to Broadway; Elm and Windsor Streets, so every corner of Broadway and Columbia has buildings. 563 of 657 real outlines, 36 junctions, signals at seven of them. Sennott Park and Clement Morgan Park with basketball. A subway with stations at Central, Old Town and the west bank.
- **The coast moved.** The Port now stands on a headland east of the old shore, south of the marina. Hampshire Street is not built, so it is not yet a sea front.
- **Beyond Bishop Allen Drive the streets are placed where they really are and buildings are pushed or dropped to fit**, since The Port's grid runs at an angle to Mass Ave and the block-squeezing used along the avenue only works square to it.
- **The subway is a paid hop between stations**: no tunnel, platform or train.
- **Buildings have drawn facades** (brick, clapboard or blockwork with windows; shopfronts along the avenue). Which building gets which is a rule in the importer, not a record of the real building.
- **Still not done:** Hampshire Street and the blocks beyond Market Street; bridges for Western Avenue and River Street; the remaining one-way streets; narrow shop interiors; a venue job; playable basketball beyond a single shot; a map hash on joining.

### Third pass (29 December 2026)

Western Avenue and River Street have their bridges and a road on the far bank; Inman, Norfolk, Washington and Cherry Streets and the western part of Bishop Allen Drive are one-way. Walls of towers, homes and Old Town's halls, and the roads, sidewalks and grass, are textured. Population raised to 110 walkers and 26 drivers. Still open: Hampshire Street and beyond; the other one-way streets (Pleasant, Essex, Temple, Pine, School); narrow shop interiors; a venue job; a train to see.

### Joined up, and a note on scale (29 December 2026)

Harvard Street and Broadway now run on north to the grid's south side, and Essex Street is in. 610 of 657 outlines stand: the importer now tries a building at 85%, 72% and 60% of its size before dropping it, which brought back 51, among them the corner blocks at Columbia and Broadway.

**Why buildings were being lost.** A game street is 19 m from wall to wall. The real ones here are 12 to 14 m, which at two-thirds scale is about 9 m. Every street therefore takes 10 m more than it should from the blocks beside it, and every extra cross street (Temple, Pearl, Douglass, Pleasant, Brookline are still missing) takes another 19 m from a block that may only be 50 m long.

**What would fix it properly**, in order of preference:
1. Narrow streets: a one-way residential street needs one lane and two sidewalks, about 11 m. This needs per-road widths in the road network, drawing and traffic (stage 2 of `docs/world-model.md`).
2. Full scale for this district: blocks and buildings at real size. The district grows by half in each direction (Mass Ave would run to about Z = -1,250 and Market Street to about X = 560), and walking it takes half as long again.
3. Both.

### Narrow streets (29 December 2026)

Each road now has its own width. The one-way residential streets (Inman, Temple, Essex, Norfolk, Douglass, Washington, Cherry, Pleasant, Pearl, Brookline, Green) are 6 m of asphalt with one lane down the middle and 2.2 m sidewalks: 13 m from wall to wall where a main street takes 19. With that room, the five missing cross streets are in, Green Street runs behind the avenue on the river side, and 613 of 658 outlines stand. Pearl Street leaves from the alley's junction and Pleasant from Inman's, where the real ones are a few metres off; Douglass and Brookline share a junction for the same reason.

### Real appearance (29 December 2026)

460 of the 613 buildings are now matched to the city's property record, which sets their wall material (344 clapboard or vinyl, 143 brick, 92 shingle, the rest stone or stucco), storeys, roof type and era. 164 have pitched roofs; the rest are flat, either truly or because their outline is too crooked to carry one. Every roof takes its colour from the state's 2025 aerial photograph. Wall colour is still a rule: no source gives it that can be shipped. See `docs/texture-sources.md`.

---

## Sources

| Source | Used for | Reached? |
|---|---|---|
| OpenStreetMap via Overpass API, 28 Dec 2026 | Every (M) figure | Yes |
| Wikipedia, "The Port, Cambridge" and "Central Square (Cambridge)" | Boundary, 2005 population, bus routes, Cultural District | Yes |
| Cambridge atlas (burhanazeem.github.io/open-cambridge) | Confirmed it loads and carries Cambridge GIS FY2027 parcels | Page reached; its data was not extracted, and units and terms remain unconfirmed |
| City of Cambridge neighbourhood pages | Official boundary and statistics | **Not reached**: the two addresses tried returned "not found". The boundary here is the city's as quoted by Wikipedia. |

Not verified from any source, stated from general knowledge and marked (E) where used: road widths, the spacing of the square's two junctions, typical triple-decker size, which side streets are worth keeping, and which side of Broadway Sennott Park fronts.
