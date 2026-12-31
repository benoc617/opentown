# Seven landmarks: what a modeller needs

Researched 2026-12-31. Reference pictures are in `Builds/reference/landmarks/<name>/` (git-ignored, each with a
`sources.txt`). They are for looking at only: never textures, never committed.

**Reading this.** Dimensions are real metres. The importer scales footprints to two thirds but keeps heights real
(`Tools/osm_import.py`), so heights here go into the game unscaled. "Left" and "right" are as seen by someone
standing outside, facing the front. "Edge n" is the outline side from vertex n to n+1 in
`Assets/Resources/Maps/central.json`. Compass words are real, not game +Z. "Estimate" means scaled from a
photograph, not quoted.

## What is documented

"Photo" means a picture shows that side; "text" a written description only; "none" nothing.

| Building | Front | Left | Right | Rear | Roof | Confidence |
|---|---|---|---|---|---|---|
| Market Central | photo | none | photo | photo | photo, aerial | high |
| Post Office | photo (many) | text | photo (sliver), text | text | aerial | high front, medium elsewhere |
| Central Square Building | partial (ground floor) | photo | none | photo | aerial | medium-high |
| Central Plaza | photo | photo (this is the left face, see section) | photo | photo, distant; which face is uncertain | aerial | high for the tower |
| Saint Mary | photo, clear (owner's) | photo, clear (owner's) | photo, soft (owner's) | none | aerial | medium-high |
| Saint Paul AME | photo, clear (owner's) | none | photo, clear (owner's) | none | aerial | medium for the street fronts |
| Margaret Fuller House | photo, text | photo | none | text | aerial, photo | high front |

For Central Plaza the two photographed faces are Massachusetts Avenue (the front, seen on the left of the corner
view) and Prospect Street (right); its left (north-west) face appears in neither.

---

## 1. Market Central

- **Address:** 425 Massachusetts Avenue (the number on the building; the CTBUH database says 435, OpenStreetMap 9
  Columbia Street).
- **Built:** completed about 2020. **Architect:** CBT Architects, for Twining Properties. Contemporary.
- **Height:** 63.1 m, 19 floors (CTBUH). CBT says 18 storeys; 18 can be counted on the avenue face.
- **Map:** 50.4 m is too short. The city record says 22 storeys and the importer caps at 14.

**Massing** (the map outline joins two buildings):
- West part, on the avenue: a 6-storey brick podium with the tower rising from and behind it.
- The tower is two interlocked slabs: a **dark brick slab** at the north-west, standing slightly forward, and a
  **white panel slab** at the south-east, taller by a crown of tall, finely ribbed white screen (about 2 storeys).
- East part, on Columbia Street: a separate lower building (about 7 storeys, flat pale roof with a row of
  plant), joined across a pedestrian way by a glass canopy.
- Flat roofs. Green terrace on the podium with a slatted timber pergola and thin railing.

**Front (Massachusetts Avenue, south-west):**
- Street level: a double-height base in four brick-piered bays, black metal shopfronts, black sign bands, thin
  canopies.
- Podium above: 4 window floors, 11 windows across in a repeating wide/narrow rhythm, some with a pale fluted
  panel beside them.
- At the right, a 3-bay white strip runs from street to tower without a break. At its 6th-7th level a projecting
  **glass lounge in a dark metal frame** wraps the corner.
- Brick slab above the podium: 12 floors, 4 window columns; grey stone panels between floors in parts, and one
  framed two-window box partway up.
- White slab: 12 floors, 8 columns (mostly medium, one narrow, a wider corner window), deep square reveals.
- Far right, set back: a further 6-storey brick wing.

**Right (south-east, to Lafayette Square):** white grid with corner windows, the glass lounge at its left corner,
a dark frame round a few windows near the top right, the brick slab seen edge-on at the left, the lower brick
wing with pergola below.

**Rear (north-east, to the parking lot):** 7-storey brick block on the left with a pale-framed entrance numbered
425 and a shopfront; the glass lounge band above it; white tower with 8 columns and a dark frame round three
windows near the top left; brick slab 2 columns wide on the right.

**Materials:** mottled purple-brown brick; white metal panels; grey-green glass; black metal at street level.

**Would be missed:** the brick-and-white split, the ribbed white crown, the framed glass lounge.

**Not found:** the north-west face.

Sources:
- https://www.skyscrapercenter.com/building/market-central/35955
- https://cbtarchitects.com/node/321
- https://commons.wikimedia.org/wiki/File:Market_Central_Apartments,_Cambridge,_Massachusetts.jpg
- https://commons.wikimedia.org/wiki/File:Market_Central_Apartments,_rear_view.jpg
- https://commons.wikimedia.org/wiki/File:Market_Central_Cambridge_MA_Jan_2021.jpg

## 2. Post Office (Clifton Merriman Post Office Building)

- **Address:** 770 Massachusetts Avenue. **Built:** 1933, dedicated 1935.
- **Architects:** James D. Leland & Co. with Charles P. Greco; John Baven Co., contractors.
- **Style:** stripped classical with Art Deco detail. **Storeys:** 2 tall ones on a base (plus basement).
- **Height:** about 15 m to the parapet, about 17 m to the crest (estimate). **Map's 7.2 m is under half.**

**Massing:** a two-storey public block along the avenue, with a much larger one-storey workroom wing behind. The
site falls to the rear, and a granite wall surrounds it on three sides. Flat roof with a low parapet; the aerial
shows a long raised roof monitor over the workroom and much plant.

**Front (edge 2, north-east), 11 bays, symmetrical:**
- **Nine wide granite steps** with a landing, up to the three central bays only. Black iron handrails.
- Each side of the steps a block pedestal with a carved roundel, carrying a short fluted stone drum ringed with
  black stars and topped by a **cluster of black lanterns**.
- Four bays each side: one very tall narrow window slot per bay, from base to entablature, between broad plain
  piers. Each slot is a black metal casement with small panes, a black marble spandrel at mid-height bearing a
  small square white-metal ornament.
- Centre three bays: four fluted flat pilasters with Greek-key caps; three square doorways in plain stone frames
  (pale double doors, dark transom); three upper windows like the slots. The middle door is lettered
  `CAMBRIDGE, MA 02139`.
- Frieze above: `UNITED STATES POST OFFICE` incised in the centre. On the architrave below, in gilt:
  `CLIFTON` `MERRIMAN` `BUILDING`.
- **A row of large round medallions** in the frieze, one over each bay: eagles flank the lettering.
- Dentil line, low parapet, and a central crest: a shield between **two seated draped figures** (one holds a
  boat, one a book).
- A flagpole stands left of the steps; a ramp with black iron railing runs along the right.

**Sides:** the front treatment continues for 3 bays on each side of the public block; the entablature stops just
round the rear corner. Behind, 8 bays of basement and ground-floor windows, a belt course above the base and a
plain low cornice. Basement windows have iron grilles.

**Rear (south-west, Green Street):** covered truck loading platform and docks.

**Materials:** very pale grey granite ashlar; black serpentine marble band above the base and in the spandrels;
black metalwork.

**Would be missed:** the steps and lanterns, the tall black slots, the medallions, the crest with its two figures.

**Not found:** photographs of the left side, the rear and the workroom wing (the text above is all there is).

Sources:
- https://npgallery.nps.gov/GetAsset/653a8b82-5a9c-4df4-a30f-f56f50cdc2bb (National Register form; the main source)
- https://en.wikipedia.org/wiki/Clifton_Merriman_Post_Office_Building
- https://commons.wikimedia.org/wiki/Category:Central_Square_Post_Office_(Cambridge,_Massachusetts)

## 3. Central Square Building

- **Address:** 678 Massachusetts Avenue, at Western Avenue. (**Not** 675, which is Central Plaza.)
- **Built:** 1926, Blackall, Clapp and Whittemore (SAH Archipedia, seen only as a search summary). Listings and
  the city record say 1910: unresolved.
- **Style:** Tudor Revival cast stone and pressed metal on a steel frame. **Storeys:** 10. Flat roof.
- **Height:** about 40 m (estimate). Map 36 m.
- **Footprint:** about 13 m on the avenue (edge 3) by 23 m deep (edge 0, the long face to the square). The map
  agrees.

**Long face (left, south-east; edge 0)**, best documented; probably 4 bays (3 whole ones visible):
- Ground: shopfronts, each in a dark frame with a flat segmental head, between stone piers.
- Floors 2-3 together: **one broad, shallow-arched window per bay**, three lights wide (narrow, wide, narrow) and
  two high, in dark metal, with a moulded stone hood.
- Floor 4: two plain windows per bay over a continuous sill course.
- Floors 5-10: **strong unbroken vertical piers**; in each bay two windows side by side divided by a slimmer pier,
  and between floors **dark brown panels stamped with diamond and ring ornament**.
- Top: the piers rise into an ornamented parapet with small pinnacles.

**Front (north-east, the avenue):** expected to repeat the long face at about 2-3 bays. One picture shows a
ground-floor corner with a canted stone pier and dark arched shopfronts; which corner is not certain.

**Rear (south-west, edge 1):** utterly different, and seen from all of Green Street: **plain orange-red brick**,
about 6 columns of simple rectangular windows with one column dark and louvred; cream stone just turning each
corner; small brick blocks at the parapet and a dark flue.

**Right (north-west, edge 2):** against the neighbour at low level; above it, not seen.

**Roof:** flat, dark, crowded with ducts and plant, a penthouse toward the north-west, parapet all round.

**Materials:** tan to buff cast stone, bronze-brown metal, green-grey glass.

**Would be missed:** tall tan shaft with vertical piers, the arched lower windows, the bare brick back.

**Not found:** a clear head-on view of the avenue front or the whole crown; the north-west side.

Sources:
- https://commons.wikimedia.org/wiki/File:Central_Square_(8470317045).jpg (the long face)
- https://commons.wikimedia.org/wiki/File:Central_Square_Historic_District.jpg (the brick back)
- https://sah-archipedia.org/buildings/MA-01-CS15 (refused the fetch; facts from the search summary)
- https://cdash.cambridgema.gov/s/cdash/item/140487 (50 documents including views and plans; the images can't be
  fetched by a script, so look in a browser)

## 4. Central Plaza (One Central Plaza)

- **Address:** 675 Massachusetts Avenue, corner of Prospect Street (OpenStreetMap: 19 Prospect Street).
- **Built:** 1961 (city record, listings) or 1967 (SAH, which credits Eduardo Catalano and Associates).
- **Style:** mid-century modern, concrete grid. **Storeys:** sources say 13 and 15; the photograph shows a
  two-storey base, 12 identical window floors and a blank parapet band.
- **Height:** about 50 m (estimate). Map 46.8 m is about right.

**Massing:** the map outline (61 x 21 m) is longer than the tower. The aerial shows a roughly square tower of
about 26 m a side at the avenue end, with central rooftop plant, and a lower flat-roofed part running north-east
along Prospect Street (listings mention a 5-storey Two Central Plaza; that it is this part is an inference).

**Front (avenue) and Prospect Street faces**, alike:
- Base: glazed shopfronts and bank frontage between square concrete columns; above, a dark recessed band of
  windows with **slanting concrete soffits** where the shaft steps out over it.
- Shaft: a deep egg-crate of **tall narrow dark windows**, about 6 to a structural bay and 3 bays to a face,
  heavier piers marking the bays, thin ledges at each floor, solid corner piers.
- Top: plain concrete band with a few small vertical slots.

**Another face** (seen from far off, probably north-east or south-east): the same grid with paler glazing, a
blank service strip, a short row of dark windows just under the parapet, and antennas on the roof.

**Materials:** warm grey-beige precast concrete, bronze-dark glass.

**Would be missed:** the relentless grid and the splayed step between base and shaft.

**Not found:** close views of the rear and left faces; the low wing's walls.

Sources:
- https://commons.wikimedia.org/wiki/File:675massave.jpg
- https://commons.wikimedia.org/wiki/File:Centralsquarecambridgemass.jpg
- https://sah-archipedia.org/buildings/MA-01-CS15 (search summary only)
- https://property.jll.com/listings/central-plaza-i-675-massachusetts-ave-mid-cambridge (seen in search only)

## 5. Saint Mary of the Annunciation

- **Address:** 134 Norfolk Street (some listings say 135), corner of Harvard Street.
- **Built:** cornerstone July 1866; Wikipedia's list of James Murphy's works calls it a Keely & Murphy project.
- **Style:** Victorian Gothic in red brick. **Height:** map 14.4 m; the ridge is probably nearer 18 m (guess).

**Massing** (aerial):
- A long nave running west-north-west to east-south-east, steep grey-green slate gable roof, **front gable to
  Norfolk Street**.
- Lower lean-to side aisle roofs, paler, along both sides.
- Cross gables breaking out on both long sides, two a side.
- A hipped, faceted west end at the rear.
- A small polygonal bay with a **verdigris cap** on the south-south-west side, toward the parking lot.
- **No tower or spire shows** above the roof or in the shadows. Confirm on site.

**Front (ESE end), entrance level:**
- A projecting centre porch with a steep stone-coped gable and carved panel in it.
- A **large pointed-arch doorway** with layered brown stone mouldings and pale blue-green double doors with
  narrow lights and tracery above.
- A small lancet each side, a wall lamp each side of the arch, two dark parish boards (English and Spanish).
- Stepped buttresses with stone caps framing the centre; **a side door, same blue-green, further back each side**.
- Granite steps the full width; a stone base and belt course.

**Materials:** dark red brick, brown sandstone trim, granite steps, slate, copper.

**From the owner's picture** (a wide view of the front and one long side, taken from the street corner; it is the
first to show the building whole, and settles most of what was missing):
- **Front gable:** a tall, steep red-brick gable with **no tower and no rose window**. In the middle, a **group
  of three tall lancets**, the centre one taller and traceried, rising through most of the wall's height above
  the porch. High in the gable, a **small group of three narrow lancets** under one pointed head. A **gilded
  cross** stands on the apex. The gable's raking edges and the eaves are trimmed in **green copper**.
- **Buttresses:** stepped brick buttresses with **brown stone caps** at both front corners and flanking the
  centre, each with two or three set-offs; the corner ones rise almost to the eaves.
- **Entrance:** as described above: a gabled porch standing forward with a carved panel and a small cross on
  its apex, a deep pointed doorway, and a **broad flight of pale granite steps with iron handrails** across the
  front. In this picture the **doors are varnished wood, golden brown**, not blue-green: the pictures
  differ. **The owner has said green**: see below.
- **The long side (to the cross street):** the nave is **two-tiered**. A lower aisle wall in brick, with
  buttresses dividing it into bays and a pointed window in each; a **lean-to aisle roof** of slate above it;
  and above that a **clerestory clad in green copper**, a band of about **seven pointed-arched panels**, each
  holding a pair of lancets. The main slate roof rises steeply behind.
- **Side porch:** near the front on this side, a small **gabled brick porch** with its own slate roof and
  copper trim, a **pair of round-headed wooden doors**, a round carved medallion in its gable, and a short
  window bay of three small lights beside it.
- **Rear part:** beyond a break in the roof, a lower wing with a **steep hipped slate roof and a cross gable**,
  in the same brick, with round-arched windows: the sacristy or chapel end.
- **Colours:** deep red brick, brown stone trim, grey slate, **verdigris green copper** on every edge, flashing
  and the whole clerestory, pale grey granite steps.

**From the owner's second picture** (the other long side, toward the church's parking area; smaller and softer
than the first, taken at a wide angle, but it shows the side that was missing):
- **It does not simply mirror the street side.** The copper **clerestory is there** on this side too, as a
  band of pointed panels under the main roof, so the two-tiered nave is the same on both sides.
- Near the front a **flight of pale steps with a solid parapet** climbs sideways along the wall to a **side
  door with a green pointed head**, set at the height of the main floor. The first picture's side has a
  gabled porch at ground level instead.
- Further back a **low lean-to or gabled porch roofed in slate with green copper** stands against the aisle
  wall, with a ramp or fenced walk in front of it.
- The **rear wing** is plain from here: a cross gable in brick with one tall pointed window, a lower block
  beyond it with its own slate roof, and a **tall square brick chimney** rising behind.
- The **front gable** reads the same as in the first picture: three tall lancets, a small trio high up, the
  cross on the apex, stepped buttresses with stone caps. **Here the doors look green**, which agrees with the
  earlier web picture and not with the first of the owner's.
- The ground on this side is **open paving** up to the wall: no planting, a railing along the steps.

**Doors: model them GREEN** (the pale blue-green of the earlier pictures), on the owner's word, for the main
doorway and the side doors alike. The varnished wood in the first of the owner's pictures is not to be used.

**Would be missed (revised again):** the copper clerestory on both sides, the three tall lancets, the stepped
buttresses, the gilded cross, the side stair on the parking side and the tall chimney behind.

**Not found:** only the rear wall itself. Both long sides and the front are now covered.

Sources:
- https://cambridgeusa.org/listings/catholic-saint-mary-of-the-annunciation/ (entrance photograph)
- https://en.wikipedia.org/wiki/James_Murphy_(architect)
- https://www.communitypreservation.org/st-mary-annunciation-church-134-norfolk-street (search summary only)
- MassGIS 2025 aerial imagery

## 6. Saint Paul African Methodist Episcopal Church

- **Address:** 37 Bishop Allen Drive (OpenStreetMap 31;37), corner of Columbia Street. 85 Bishop Allen Drive is
  the church's separate Christian Life Center: **don't model that by mistake.**
- **Built:** 1883 as Wood Memorial Church, Thomas W. Silloway (city record: 1890). The congregation bought it in
  1920; renovated 1999.
- **Style:** Victorian Gothic in wood over a brick ground storey.
- **Height:** tower about 17 m, gable ridges about 13 m (estimates). **Map's 7.2 m flat block is far off.**

**Massing:** a raised brick ground storey, white clapboard church above, **two big steep front gables** (one to
each street) and a **square tower in the corner between them**. Steep dark roofs that cross behind the tower
(they read brown in the 2025 aerial). The tower, about 5-6 m square, has a flat cap on a bracketed cornice; no spire.

**Front (Bishop Allen Drive):** gable with **three tall arched windows stepped, centre highest**, above a small
gabled porch on posts; brown verge boards.

**Right (Columbia Street):** a narrow set-back bay with one arched window, then a gable with a **large cross**,
a single arched window and a paired one; small hooded doors and windows in the brick base.

**Tower (both street faces):** three stages divided by **dark brown bands**; a paired arched window in the main
stage; a **thin cross** on each face of the top stage; a little hooded door at the foot.

**Materials:** white painted boards, brown trim, buff-to-brown brick base, dark shingles, stained glass.

**Would be missed:** white corner tower with crosses between two dark-roofed gables.

**From the owner's picture of the corner** (the clearest view so far, taken from across the junction; it
confirms the above and adds):
- The **ground storey is buff brick** on a darker base, about a third of the wall's height, with dark red doors
  under small pointed hoods and squat arched windows trimmed in brown stone or brick.
- Above it the walls are **white and finely ribbed** (narrow clapboard or shingle), not smooth.
- The **tower** stands forward of both gables and is taller than their ridges by about a storey. Its three
  stages are parted by **two brown bands**; the lowest white stage has one tall pointed window with brown
  tracery on each street face, the top stage a **thin cross** on each face, and the cap is a shallow hipped
  roof on a deep cornice with **a row of brown brackets**.
- The **Bishop Allen gable** (left of the tower) has brown verge boards with a small kick at the eaves, a
  **group of three pointed windows, the middle one tallest**, and below it a **porch with a tiled lean-to roof
  on four columns** standing on the brick storey.
- The **Columbia gable** (right) carries a **large plain cross** high in the gable, with two tall pointed
  windows below at the main level, the left one narrower and set in the recessed bay beside the tower.
- Roofs are **dark grey-brown shingle**, steep, with the two ridges at the same height.
- A small **notice board** stands on the lawn at the corner, inside a low fence.

**Not found:** left side and rear. The two web pictures are small graphics, one of which was published mirrored
(flipped back in the saved copy); the owner's picture is the one to model the street fronts from.

Sources:
- https://st-paul-ame.org/ and https://st-paul-ame.org/st-paul-history/
- https://cambridgehistoricalcommission.blog/2023/02/ (lists a c.1985 photograph by Christopher Hail and older
  views worth opening in a browser)
- https://bahistory.org/HistorySilloway.html (search summary only)

## 7. Margaret Fuller House

- **Address:** 69-71 Cherry Street. **National Historic Landmark.**
- **Built:** 1806 (National Register; also given as 1807 and 1810), for Timothy Fuller.
- **Style:** Federal. **Storeys:** 3 on a raised brick basement, wood frame.
- **Height:** about 11 m to the eaves (estimate); map 10.8 m is good.
- **Size:** front about 13 m (edge 5), about 10 m deep.

**Massing:** a plain tall box under a **low hip roof** with a small chimney, and a two-storey rear ell set back
from the side wall. A north ell and a full-width front porch are gone; don't add them.

**Front (Cherry Street, east), 5 bays:**
- Central door under a **small flat-roofed porch on two slim round columns**, up wooden steps with rails.
- Two tall double-hung windows each side at ground level, five on the second floor, five **shorter** ones on the
  top floor, tight under the eaves. Six-over-six panes, slender white frames.
- Plain cornice, white corner boards, a downpipe at the left corner.
- A tall rusty metal sculpture stands by the porch; a clipped hedge in front.

**Left (south, on the side street):** 2 window columns on 3 floors; then the set-back ell with 1 column on 2
floors. Two small grated basement windows.

**Rear:** altered, per the Register. **Right:** nothing seen.

**Materials:** painted clapboard (**ochre yellow** with white trim in 2008; grey and blue before), red-painted
brick basement, pale grey roof.

**Would be missed:** yellow three-storey box, shrinking top windows, the little columned porch.

**Not found:** north side and rear; whether it is still yellow.

Sources:
- https://npgallery.nps.gov/NRHP/GetAsset/NHLS/71000686_text (National Register form)
- https://en.wikipedia.org/wiki/Margaret_Fuller_House
- https://commons.wikimedia.org/wiki/File:MargaretFullerHouseJuly2008.jpg
- https://commons.wikimedia.org/wiki/File:Margaret_Fuller_House_(Cambridge,_MA).JPG

---

## Photographs worth taking

In order of need:
1. **Saint Mary:** only the rear wall; the front and both long sides are covered by the owner's two views.
2. **Saint Paul:** the left side and rear; the street fronts are covered by the owner's corner view.
3. **Central Square Building:** the avenue front to the parapet, and the crown.
4. **Margaret Fuller House:** north side, rear, current colour.
5. **Post Office:** rear and left side. **Central Plaza:** north-east and north-west faces.
6. **Market Central:** only the north-west face.

Aerial imagery: MassGIS 2025, as used by `Tools/roof_colours.py`. No street-level imagery service was used.
