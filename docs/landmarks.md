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
| 8. White castle (25 Central Square) | photo (many) | none (against the neighbour) | photo | none | aerial | high |
| 9. Lafayette Square plaza | a list of things, not faces: photo | photo | photo | photo | aerial, plan | high layout, medium furniture |
| 10. 907 Main and its block | photo, clear (owner's, day and night) | photo, oblique (owner's; Columbia Street) | photo (owner's; east end) | photo (patio only) | aerial, rendering | high for the corner and both street fronts |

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

## 8. The white castle (former White Tower, 25 Central Square)

- **Which building:** this is it, with no real doubt: a tiny white-brick castle with a corner tower, built in 1932 as a
  **White Tower** hamburger stand (not White Castle, the chain it imitated). The old photograph shows the name on it.
  Later a falafel shop for many years; approved in 2024 to become an ice cream and coffee shop (not checked on site).
- **Address:** 25 Central Square (the short stretch by Western Avenue and River Street, just beside the Central Square
  Building). OpenStreetMap way 1260648991. About 420 square feet (39 m2).
- **Not in the game's map.** `Tools/osm_import.py` skips outlines under 30 square game units, and this one scales to
  about 17. Unscaled by the importer's rules it would stand at about x -151.8 to -147.7, z -357 to -352. That is partly
  inside Western Avenue's clearance (walls no nearer than x -148.6), and the Central Square Building's face is at
  x -146.6, so it has to be **placed by hand** and something has to give by about 2 m.
- **Size (estimate from photographs):** about 6 x 6.4 m, back right corner cut off. Wings about 3.7 m to the tips of
  the battlements, tower about 6 m.

**Massing:** a **square tower about 2.7 m a side on the front right corner**, with a low wing to its left along the
pavement and another behind it along the right side. Flat roof. Every top edge is crenellated.

**Front (Western Avenue side, facing real south):**
- Left wing: one large window (two lights over two low sliding ones), a projecting **sill of dark green glazed
  tile**, a sign board above it, a thin green band, then the battlements.
- Tower: a narrow door with a transom light (a grey glass door now; a wooden many-paned one before 2019), and high
  up **two tall slit windows**, each with a small sloped green sill.
- Slightly projecting **corner piers** with stepped tops frame the tower; each carries a **dark green diamond** of
  tiles in a basket pattern, just above door-head height plus a storey.

**Right (the alley side):** the tower face repeats (two slits, two diamonds, a sign board, a window with a low hatch);
behind it the rear wing has one more such window. A small boulder sits at the back corner.

**Left:** against the one-storey restaurant next door. **Rear:** not seen (a small service yard).

**Roof:** flat, with a tall metal duct and round fan cowl behind the front wing.

**Materials and fittings:** white glazed brick (it was covered in white enamel panels for some decades from the 1930s);
**dark green** brick plinth, sills, band and diamonds; grey pyramid caps on the battlements since the 2018-19
restoration; **white gooseneck lamps** with cone shades reaching out over the signs and round the tower top.

**Lettering (leave off the model):** boards over the front window and on the tower's right face; lit window signs.

**Would be missed:** the little tower with slits, the battlements, the green diamonds, the white lamps.

**Not found:** the rear; the present tenant's signs.

Sources:
- https://commons.wikimedia.org/wiki/Category:White_Tower_(Cambridge,_Massachusetts) (two public-domain photographs)
- http://www.praarch.com/25-central-square (restoration, old and new photographs)
- https://www.roadarch.com/eateries/wt2.html
- https://www.cambridgeday.com/2024/06/06/ice-cream-and-coffee-until-3-a-m-wins-approval-for-central-square-as-aleppo-palace-replacement/
- MassGIS 2025 aerial imagery; OpenStreetMap

## 9. Lafayette Square plaza (Jill Brown-Rhone Park)

- **Opened:** June 2008 (works finished that summer), by closing the last piece of Main Street into Massachusetts
  Avenue and taking a gas station. Traffic now goes round by a short "Sidney Street Extension" on the east side, which
  is the game's Main Street segment from (-120, -688) to (-88, -677). **Plaza designer: not found.**
- **Shape:** a long triangle, about 75 m along Massachusetts Avenue (south-west side), about 45 m along the north side
  and 20 m on the east. The north-west tip is sharp, the south-east end rounded.
- **Borders:** south-west, Massachusetts Avenue (across it the fire station and the Salvation Army). North, a wide
  pavement, then the one-storey shops at 401-403 Massachusetts Avenue (map outline 168) with an **empty billboard
  frame on the roof**, and Market Central's paved way and glass canopy. East and north-east, the curve of Columbia
  Street and the extension, with 907 Main across.
- **The map has nothing here:** no `parks` or `lots` entry.

**Ground:** large **pale grey paving slabs** crossed by **broad red brick bands** that run diagonally, following the old
street lines; red brick strips along the kerbs.

**What stands in it.** Positions are game x, z, from OpenStreetMap points and the aerial, through the importer's own
transform (so before any shifting a building gets). Expect errors of a metre or two.

| Thing | How many and what | Where (x, z) |
|---|---|---|
| North planters | 4 raised granite boxes with rounded corners, about 5 x 3 m, seat height, a young upright tree in each | (-109.6,-633) (-106.8,-637.6) (-104,-642) (-101,-647) |
| Winding bed | long wavy planting bed with a curved granite seat wall: shrubs, flowers, tall tan grasses | from (-110,-652) to (-110,-673) |
| Kidney bed | smaller curved bed with one spreading spring-flowering tree | about (-104,-670) |
| East planter | long oval granite planter at the Columbia Street edge | (-102,-666) |
| Conifer | one small blue-grey spruce in the winding bed | about (-109,-663) |
| Other trees | young deciduous, in square pits or beds | (-109,-654) (-102.6,-664) (-100.6,-668) (-105.5,-671) |
| Fence | black iron rail on a low granite wall with **brick piers with granite caps**, about 7, along the avenue side of the winding bed | (-110.5,-655) to (-110.4,-673) |
| Bollards | plain round granite posts, waist high, about 2.4 m apart: a row on the avenue kerb, more round the Columbia Street curve | avenue row (-112.4,-633) to (-112.5,-647) |
| Tables, square | about 7 black metal, 1.2 m, 3-4 slatted chairs | between the planters and mid-plaza: x -108 to -102, z -652 to -642 |
| Chess tables | 4 small black two-seaters | (-109,-638) (-106,-644) (-104,-648) (-107,-651) |
| Benches | 2 black slatted metal with backs | (-106,-656) (-102,-667) |
| Stone blocks | pale grey blocks and short stair-shaped stoops (the seats of the 2024 shade piece) | two rows, about (-105,-647) and (-108,-649) |
| Art: frames | two tall **orange-red open steel frames**, about 2.5-3 m; maker not identified | (-106,-658) |
| Art: mosaic | *Brain Terrain*, Heidi Whitman, 2007: glass tile panel about 1.2 x 0.9 m set in the paving | (-105.7,-665) |
| Drinking fountain | one black bubbler with a bottle filler | (-103,-665.5) |
| Hydrant | one (blue in a photograph) | (-104,-662) |
| Bins | about 4 | (-112,-646) (-100,-651) (-103,-666) |
| Lamps | black posts with one or two hanging lantern heads on arms; flower baskets and pink-red banners. About 6; positions estimated | along the avenue and north-east edges |
| Bike share | two 15-dock stations of blue bikes at the north-west end | (-116,-626) (-126,-627) |
| Bike racks | black hoops | (-112,-641), and across the streets |

Not there: no lawn, fountain jet, kiosk, flagpole or bus shelter (the bus shelter is on the avenue south-east of the
junction, by Sidney Street).

**Temporary:** *Sun Block* (Gabriel Cira and Matthew Okazaki, 2024, put back in 2025): a pole cube about 6 m high with
a red mesh top and grey mesh sides over the grey stoops. The 2025 aerial and older photographs don't show the cube.
Ask before modelling it.

**Would be missed:** the striped paving, the wavy stone walls and planting, the brick piers, the orange frames.

**Not found:** the designer, plant and tree species, exact lamp positions, what the orange frames are, whether the
Sun Block is still up.

Sources:
- https://www.cambridgema.gov/~/media/files/cdd/transportation/projects/lafayette/lafayette_evaluation_20091021.pdf (plan, page 6; before and after, page 8)
- https://commons.wikimedia.org/wiki/File:Lafayette_Square_by_Chris_Rycroft.jpg
- https://www.cambridgeday.com/2024/07/21/functional-art-cools-at-a-central-square-park-warms-with-narrative-at-cambridge-library/
- The Cambridge Arts Council's *Brain Terrain* page and the city's 2007/2008 annual report (seen as search summaries)
- MassGIS 2025 aerial imagery; OpenStreetMap

## 10. 907 Main (the hotel) and its block

- **Which is which:** the hotel and the ice cream shop are **one building**: OpenStreetMap way 29513564, numbers
  897-907 Main Street, map outline 16 "907 Main". Toscanini's is 899, near the **east** end of the Main Street front.
- **Built:** 1870 or 1871 (also given as 1869), the Whitney, Lucretia and Henry Building. Flats from 1928. Converted
  to a hotel 2019-2020 (Gensler; Boyes-Watson architects of record), with a new set-back top floor and a rear addition
  in metal panels.
- **Storeys:** ground floor, two brick floors, a mansard floor, and a set-back roof storey.
- **Height (estimate):** about 4.2 m shopfront, mansard cornice about 15 m, roof storey about 19 m. Map 18 m is right.
- **Size:** Main Street front 33.5 m, Columbia Street front 31 m: an L with a courtyard behind.

**The map has it on the wrong side of Columbia Street.** Really, Columbia leaves Main and runs **north-west** past the
building's west face before turning north-north-east: about (-88,-677), (-98,-658), (-95,-652), (-53,-640) in game
terms. The patch joins `main_columbia` to `ba_columbia` with one straight line, which cuts through the site, so the
importer shrank the building to 85% and pushed it to Market Central's side. A junction or bend at about `ul` (377, 35)
should put it right. Outline 16's edges: **edge 0 = Main Street (south), edge 1 = the rounded corner, edge 2 =
Columbia Street (west)**, edges 3-6 the courtyard side and east end.

**Main Street front, left (west) to right (east):**
- **Rounded corner:** curved brick with one narrow window a floor, a curved green cornice and a curved dormer: it reads
  as a turret without a cone.
- Then: **bay, window, window, bay, bay, window, window, bay**. Each "bay" is a three-sided projecting oriel in **dark
  green** woodwork running through both brick floors and ending in a three-light dormer in the mansard. Each "window"
  is a tall two-over-two with a stone lintel and sill, with a small dormer above.
- **Ground floor:** a continuous **dark green timber shopfront** under a bracketed cornice: black many-paned windows
  between flat pilasters, a small upright lamp on each. The hotel's double door is near the left, with two tall black
  planters. A second door with a pink-lit surround toward the right is probably the ice cream shop.
- **Roof:** a light metal railing round the edge of the mansard (terrace), the set-back storey behind with dark glazing
  and a louvred screen on top.

**Columbia Street front:** from a design rendering: the same recipe (brick, green oriels, mansard, dark shopfront),
about three oriels with single windows between, ending at the parking entrance. The terrace is widest at this corner,
and a plain tall beige box stands behind it.

**East end and rear:** brick. In the angle of the L, a **patio** inside a plain timber fence about 2.5 m high: a
painted shipping container as a bar, strings of bulbs, metal tables, mushroom heaters.

**Materials:** orange-red brick, dark grey-green paintwork, dark grey slate-like mansard, buff stone lintels.

**Signs (positions only, leave off):** tall numerals on the brick between the first two single windows with a name
board under them; a small board on the shopfront cornice; lettering on the shop glass.

**The block, in order.**

| Where | Building | Map |
|---|---|---|
| Corner of Main and Columbia | 907 Main, as above | outline 16 |
| Along Main, going east | a gap about 15 m wide: parking lot behind a fence | open |
| then | 877 Main: one storey, flat white roof, about 9 m wide and deep on the lot | outline 106 |
| then, to Bishop Allen Drive | 875 Main (flats); and the corner beyond | 875 is dropped by the importer ("moved") |
| Up Columbia from the hotel | parking entrance, about 10 m | open |
| then, to Bishop Allen Drive | 20-26 Columbia Street: three-storey flats, flat roof | dropped ("moved") |

Across Columbia Street: the one-storey shops of outline 168 (billboard frame on the roof) and Market Central's lower
east building, with orange-brown and white panels. Across Bishop Allen Drive to the north is Saint Paul AME (section 6).

**Before the renovation** (2011-2012 photographs): upper floors painted cream, a yellow stucco shopfront and teal
awnings. Don't model that.

**From the owner's picture** (the Main Street front at night, seen from across the junction, with the corner at
the left and the street running away to the right; the first real view of the building as it stands):
- **Four storeys to the eye:** a shopfront storey, two storeys of red brick, then a **black top storey** that
  reads as the mansard, with a recessed **roof terrace behind a railing** above it, lit along its length.
- **The trim looks black** in this light (it is dark green; see the day view below): the shopfront, every oriel, the cornice bands and the top
  storey are all one very dark colour against the brick. Model the trim as near-black with a green cast.
- **The corner looked like a round brick tower** from this angle (the day view shows a bowed face between
  two oriels): a full curved bay rising all four storeys, brick on
  the middle two with one tall window a floor, capped by a round black top storey with a window.
- **Oriels on Main Street: three,** each three-sided, black, two storeys tall, hung off the brick floors, with
  a window in each face. One sits beside the corner tower, the others at about the half and three-quarter
  points. Between them the brick wall has single tall sash windows, one over one.
- **Black cornice bands** run the whole length above the shopfront and again above the brick, each stepping
  out round the oriels.
- **Street level:** a continuous dark shopfront of **tall glazed bays divided by slim piers**, each bay full
  height in small panes, with a wall lamp on most piers. The **entrance is near the corner**, a recessed
  doorway with a lit surround and a planter each side. The far right end has a **separate, paler shopfront**
  with café seating and railings outside: the ice cream shop.
- **Signs** (positions only, nothing to copy): a small hanging board on the brick at first-floor level near the
  middle, a narrow fascia band over the shopfront, and one over the far shop.
- **Street:** young trees in the sidewalk, a tall single-arm lamp, a post box and a bin near the far shop,
  bike hoops, brick paving bands at the kerb. Across the side street stands a newer block of five or six
  storeys in grey and red panels.
- Fairy lights in the windows are seasonal and are left out.

**From the owner's second picture** (the corner by day, looking up, Columbia Street side on the left and Main
Street on the right; sharp and well lit, and it **overrides the night view wherever they differ**):
- **Trim colour: a very dark grey-green,** clearly green in daylight and near-black in shade. This settles
  it: dark green, as the research first said, not black.
- **The corner is a bowed brick face,** gently curved and about one window wide, not a full round tower. It
  has **one tall window a floor** on the two brick storeys (six-over-six panes, brick segmental heads, stone
  sills), a curved green cornice band below and above, and at the top a **curved mansard face with one
  dormer window** in a flat-topped green surround.
- **An oriel stands hard against the corner on each side,** one on Main Street and one on Columbia Street:
  three-sided, green, two storeys tall, panelled below each window, carried on a moulded base and running up
  into a matching **dormer bay in the mansard**. So each oriel reads as a three-storey green tower.
- **The mansard** is steep and clad in **dark grey-green shingles**, with a deep bracketed cornice under it
  and a second moulded band above. Its dormers stand over the oriels and over some plain bays.
- **Roof terrace:** a light **metal railing with glass or mesh panels** all round the roof edge, with **globe
  lamps on posts** at intervals; a small set-back block shows at the far left.
- **Columbia Street side (left), seen for the first time:** the same scheme. Red brick, at least **three more
  oriels** along it with paired tall sash windows between, the mansard and dormers continuing. At street
  level this side is **mostly plain brick**, with small windows and wall lamps, and a **shopfront with a
  yellow board at its far end**; two white pipes (a fire connection) stand out of the wall near the corner.
- **Street level at the corner:** the green shopfront wraps the corner on a **pale granite base**: tall
  windows in small panes (four wide, four high) between panelled green piers, a paired wall lamp on each
  pier, a plain green fascia above. The **entrance is on Main Street just past the corner**, recessed, with
  two tall dark planters.
- **Brick:** warm orange-red, visibly old and patched, in ordinary running bond.

**From the owner's third picture** (the east half of the Main Street front and the lot beside it, by day. It is
a street-level capture from a mapping service, which the project does not otherwise use: the owner allowed it
**for this building only**):
- **The east end is a plain brick wall,** four storeys, with no cornice return to speak of: the green bands
  and the mansard simply stop at the corner. An **oriel stands at the very east end of the Main Street front**,
  so the front ends with a green bay, as it begins with one at the corner.
- **Main Street oriels, confirmed: three,** each running up into a dormer bay, with one or two plain sash
  windows in the brick between them, and smaller plain dormers between the dormer bays.
- **Street level, east half:** the dark green shopfront carries on to the end. The **ice cream shop takes
  the last four or five bays**, with its **own door at the very east end** under a small number plate, and a
  restaurant's bays between it and the hotel entrance. Wall lamps on the piers throughout; one bright pink
  post inside the shop's glass.
- **Roof terrace:** a white open frame (a pergola) stands on it toward the west, behind the railing.
- **Beside the building, to the east:** an **open parking lot** behind a low black chain-link fence, then a
  **one-storey building whose side wall is painted with a purple mural** (a swirling pattern; paint ours as an
  original abstract in the same colours), and beyond it the **blank brick side of an older four-storey block**.
- **Sidewalk:** two mature street trees in pits, a bench, a row of **red bike hoops**, two bins, white
  flexible posts along a bike lane, a signal mast with its arm over the street, and a **black lamp post with
  a pair of hanging flower baskets** at the lot's entrance.
- **Behind, to the west:** a tall pale tower with a grid of square windows shows over the roof: Market Central.

**Would be missed:** the bowed brick corner between two green oriel towers, the shingled mansard with its
dormers, the bracketed cornice, the railed roof terrace with globe lamps.

**Not found:** photographs of the Columbia Street front as built, the east end, and the fronts of 875, 877 and 20-26
Columbia. Which part is the metal-clad addition.

Sources:
- https://bostonrealestatetimes.com/nauset-completes-907-main-boutique-hotel-in-central-square/
- https://www.cambridgeday.com/2019/08/26/roster-for-boutique-hotels-opening-in-2020-has-rooftop-dining-courtyard-bakery-toscis/
- https://www.larkhotels.com/massachusetts/cambridge/lark-hotels-907-main/gallery
- https://hlblighting.com/project/907-main-hotel/
- https://commons.wikimedia.org/wiki/File:Toscanini%27s,_Cambridge_MA.jpg
- MassGIS 2025 aerial imagery; OpenStreetMap

---

## Photographs worth taking

In order of need:
1. **Saint Mary:** only the rear wall; the front and both long sides are covered by the owner's two views.
2. **Saint Paul:** the left side and rear; the street fronts are covered by the owner's corner view.
3. **Central Square Building:** the avenue front to the parapet, and the crown.
4. **Margaret Fuller House:** north side, rear, current colour.
5. **Post Office:** rear and left side. **Central Plaza:** north-east and north-west faces.
6. **Market Central:** only the north-west face.

For sections 8-10, in order of need:
1. **907 Main:** the whole Columbia Street front, then 877, 875 and 20-26 Columbia.
2. **The plaza:** the orange frames, a lamp post close up, the whole paving from a high window, and whether the shade
   cube is still there.
3. **The white castle:** its back, and today's front.

Aerial imagery: MassGIS 2025, as used by `Tools/roof_colours.py`. No street-level imagery service was used.

## Kendall Square and Vassar Street

Twelve buildings, `Editor/Art/LandmarkKendall*.cs`, modelled from Street View reference pictures the owner
allowed (reference only, none kept in the repository). All heights are judged by eye.

- **Metropolitan Storage Warehouse** (`KendallStorageWarehouse`): battlements, corner tower and arcade. The painted
  lettering is left off. The railway side's glass slabs and the west end are guessed; rooftop plant is invented.
- **325 Binney Street** (`KendallLabBuilding`): the louvred volumes' depths are approximate, the rooftop plant and the
  panel pattern on the railway side are invented, and it carries no sign.
- **One Kendall Square garage** (`KendallGarage`): south and east as seen; west guessed, north not seen.
- **399 Binney** (`KendallBinney399`): east face, north end and rooftop plant partly guessed.
- **One Kendall Square 100, 200, 300, 400** (`KendallMill100` to `400`): 100 and 200 are red brick; 300 is a white
  concrete frame and 400 a low black metal loading dock. Courtyard faces continue each building's own windows.
- **One Kendall Square 500, 600, 700, 1400** (`KendallMill500` to `1400`): pale painted concrete daylight factories.
  Their far ends, the court between 500 and 700 and all rooftops are guessed. The map has 700 and 1400 touching, so
  the loading lane between them and its gateway are left out.
