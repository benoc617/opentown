# Where real building appearance can come from

Checked 28 December 2026, for the Central Square and The Port import (about 610 buildings). This is a developer's reading of the terms, not legal advice. "(E)" marks an estimate.

## Summary

The city gives away **real 3D shapes, including roofs, but no wall textures**. No source found offers facade imagery that is both good and clearly free to ship in a public MIT repository. So keep drawing walls in code, and make them match each real building.

**Use now**

- Cambridge assessing attributes (wall type, roof, style, storeys) to pick the wall style. This is already being wired in.
- CC0 textures (ambientCG, Poly Haven) for brick, clapboard and shingle.
- Cambridge's 3D building models for real roof shapes and heights.
- MassGIS aerial photos to sample each roof's colour, and OSM `roof:colour` where present.
- A colour per building in the patch file, noted by a person, starting with the Mass Ave landmarks.

**Consider later**

- Your own street photos of landmarks: the one clean route to real facades.
- Lidar for trees and for roofs the city model lacks.
- Mapillary, only as a separately licensed CC BY-SA asset folder.

**Avoid**

- Anything from Google, Apple or Bing: the terms forbid copying or tracing it.
- Shipping the assessor's building photos, or bulk-fetching them.
- Shipping the city's 2025 aerial photo until its terms are clear.

## Sources

| Source | What it gives | Licence or terms | Access | Verdict |
|---|---|---|---|---|
| [Cambridge 3D buildings](https://www.cambridgema.gov/GIS/3D/3ddata) | Roof-level shapes, untextured | "free and open"; no licence named on the 3D pages | No account | **Use**, after confirming licence |
| [Cambridge footprints](https://data.cambridgema.gov/d/5zhg-nwb3) | Outlines, ground, eave and peak heights | [PDDL](https://opendatacommons.org/licenses/pddl/1.0/) (public domain) | No account | **Use** |
| [Property database](https://data.cambridgema.gov/d/waa7-ibdu) | Wall, roof, style, storeys, year | No licence listed | No account | **Use** facts |
| [Assessor photos](https://www.cambridgema.gov/propertydatabase) | Sharp street photo per property | Site is for "individual, non-commercial use" | Web pages; robots.txt disallows | **Look only** |
| [City 2021 orthophoto](https://www.cambridgema.gov/GIS/gisdatadictionary/Images/Orthophotos/Cambridge2021) | Sharp top-down photo | PDDL | No account | **Use** |
| [City 2025 orthophoto](https://www.cambridgema.gov/GIS/3D/3ddata/orthojpg) | 3 inch (7.5 cm) pixels | No licence shown; flown by Nearmap, a commercial firm | No account | **Ask first** |
| [MassGIS 2025 imagery](https://www.arcgis.com/home/item.html?id=a3bbd504c80746ac9aedc7b5ca4e0d00) | 15 cm top-down, leaf-off | "No restrictions apply to these data." | No account | **Use** |
| [USGS 2021 lidar](https://www.fisheries.noaa.gov/inport/item/69417) | 3D points | "Data Access Constraints: None"; no licence named | No account | Later |
| [NAIP](https://imagery.nationalmap.gov/arcgis/rest/services/USGSNAIPPlus/ImageServer) | Coarser top-down photo (30–60 cm) | Generally [public domain](https://developers.google.com/earth-engine/datasets/catalog/USDA_NAIP_DOQQ) | No account | Not needed |
| [Google Street View](https://cloud.google.com/maps-platform/terms) | Street imagery | **Not allowed** | Key and billing | Avoid |
| [Google 3D Tiles](https://developers.google.com/maps/documentation/tile/policies) | Textured 3D city | **Not allowed** to extract or use offline | Key and billing | Avoid |
| [Apple Look Around](https://www.apple.com/legal/internet-services/maps/terms-en.html) | Street imagery | **Not allowed** | Apple services | Avoid |
| [Bing Streetside](https://www.microsoft.com/en-us/maps/bing-maps/product) | Street imagery | **Not allowed**; service being retired | Key | Avoid |
| [Mapillary](https://www.mapillary.com/terms) | Crowd street photos | **Conditions**: CC BY-SA, attribution | Account and token for the API | Later, maybe |
| [KartaView](https://wiki.openstreetmap.org/wiki/Street-level_imagery_services) | Crowd street photos | **Conditions**: CC BY-SA | Site did not respond | Unconfirmed |
| [Wikimedia Commons](https://commons.wikimedia.org/wiki/Commons:Reusing_content_outside_Wikimedia) | Scattered photos | **Conditions**: set per file | No account | Landmarks only |
| [OpenStreetMap](https://www.openstreetmap.org/copyright) | Some roof shapes and colours | ODbL | No account | Already used |
| [Overture buildings](https://docs.overturemaps.org/attribution/) | Heights, roof shapes | ODbL | No account | Heights only |
| [Microsoft footprints](https://github.com/microsoft/USBuildingFootprints) | Outlines | ODbL | No account | Not needed |
| [Google Open Buildings](https://sites.research.google/gr/open-buildings/) | Outlines | Does not cover the US | — | No |
| [ambientCG](https://docs.ambientcg.com/license/), [Poly Haven](https://polyhaven.com/license) | Generic materials | CC0 | No account | **Use** |

## City of Cambridge

**Licence.** The city [adopted PDDL dataset by dataset](https://www.cambridgema.gov/Departments/opendata/News/2024/02/cambridgeadoptspddllicenseforopendataamilestoneforenhancedusabilityandpublictrust): "The PDDL will be applied on a per-dataset basis". The footprint layer and 2021 orthophoto carry it; the 3D pages and the property database do not say. Separately, the [website disclaimer](https://www.cambridgema.gov/disclaimer) limits site contents to non-commercial use.

**3D models.** Pick tiles on the [download map](https://www.cambridgema.gov/gis/3d/3ddata/3ddatadownloadmap). The area falls in F-3 and F-4, with slivers in G-3 and G-4. Direct links follow one pattern:

`https://cambmagisdata.blob.core.windows.net/camb3d/Camb3D_F-3_2023_Bulding_Models_OBJ.zip` ("Bulding" is their spelling)

| Tile | OBJ zip |
|---|---|
| F-3 | 16.5 MB |
| F-4 | 7.3 MB |
| G-3 | 7.9 MB |
| G-4 | 2.2 MB |

I opened G-4: 355 buildings, one folder each with an `.obj`, a plain `.mtl` (no texture images) and `attributes.json` holding the footprint, ground and peak heights and source date. Units are Massachusetts State Plane feet (EPSG:2249), offset by X 731,100 and Y 2,902,900. The city describes [roof detail over 1 m, level of detail 2](https://www.cambridgema.gov/GIS/3D/3ddata/esrishapefile), from imagery of 2010 to 2023, so some buildings are old or missing.

Also offered: [SketchUp](https://www.cambridgema.gov/gis/3d/3ddata/sketchupskp) (13–54 MB a tile), a citywide [multipatch geodatabase](https://cambmagisdata.blob.core.windows.net/camb3d/Camb3D_Active_20220810.gdb.zip) (18 MB) and a [scene layer](https://cambridgegis.maps.arcgis.com/home/item.html?id=ee1756ebea674f2596aeb52d5f80a927). I found no CityGML.

**Photos from above.** [Orthophotos](https://www.cambridgema.gov/GIS/gisdatadictionary/Images/Orthophotos) from 1995 to 2021, plus 2025 tiles (35–53 MB each). I found no oblique (angled) imagery.

**Building photos.** Property pages show full-size photos at paths like `/PropertyDatabase/Photos/00/05/51/38.jpg` (my one sample was 4608×3456, 850 KB). I found no bulk download and no reuse permission, and [robots.txt](https://www.cambridgema.gov/robots.txt) says `Disallow: /propertydatabase/`. A person may look one up in a browser and write down "sage green shingle, white trim". Do not script it.

## State and federal

MassGIS imagery is served as [map tiles](https://tiles.arcgis.com/tiles/hGdibHYSPO59RG1h/arcgis/rest/services/Massachusetts_Aerial_Imagery_2025/MapServer) up to zoom level 20 (about 15 cm a pixel), fetched as `.../MapServer/tile/{z}/{y}/{x}`. A few hundred tiles cover the area (E). Acknowledging MassGIS is "appreciated".

The 2021 lidar averages about 13.75 first returns per square metre, as LAZ point files. A surface model (roofs and trees) has to be built from them.

## Street-level imagery

The operative words:

- Google: "Customer will not create content based on Google Maps Content." For 3D Tiles, nothing may be [traced "by hand or machine"](https://developers.google.com/maps/documentation/tile/policies). So do not even pick colours from Street View.
- Apple: you may not "copy, extract, scrape or reutilize any portion of the Service".
- Bing: "You will not modify or create a derivative work based on any Content".
- Mapillary: other users' content is "subject to the Creative Commons Share Alike (CC BY-SA) license".

**Share-alike in an MIT repository.** A texture cut from a CC BY-SA photo is an adaptation and must stay [CC BY-SA](https://creativecommons.org/licenses/by-sa/4.0/); it cannot be relicensed as MIT. It could sit in its own folder with its own licence file and per-photo credits, with credit in the game too. The code stays MIT, but anyone reusing the repository has two sets of rules.

Coverage here is unconfirmed for Mapillary (needs a token) and KartaView (timed out). A Commons search of the area hit its 500-result limit, but many results were events and food.

## OpenStreetMap and Overture

Counted today over the whole bounding box (wider than the imported area):

| Attribute | OSM (3,234 buildings) | [Overture 2026-12-16](https://stac.overturemaps.org/2026-12-16.0/buildings/catalog.json) (3,591) |
|---|---|---|
| Height | 113 | 3,102 |
| Storeys | 1,499 | 1,391 |
| Roof shape | 1,363 | 1,260 |
| Roof colour | 237 | 225 |
| Wall colour | 11 | 10 |
| Wall material | 12 | 12 |

Overture adds heights (partly from lidar), not appearance. OSM also has 445 [`building:part`](https://wiki.openstreetmap.org/wiki/Simple_3D_Buildings) outlines. No building links a [3D Model Repository](https://wiki.openstreetmap.org/wiki/3D_Model_Repository) model. [F4Map](https://demo.f4map.com/), [OSM Buildings](https://osmbuildings.org/) and [Streets GL](https://github.com/StrandedKitty/streets-gl) draw OSM's tags, so they add no data.

## What similar projects do

None of those checked was found to use photo facades or Google 3D Tiles.

- [Cycle Dash / cityengine](https://github.com/dfeldman/cityengine/blob/HEAD/README.md): textures generated in code, seven styles. It [tried having a vision model label Mapillary photos](https://github.com/dfeldman/cityengine/blob/HEAD/docs/APPEARANCE-RESEARCH.md) for colour and style, and paused it as not accurate enough.
- [Open Cambridge](https://github.com/burhanazeem/open-cambridge): the closest match. City 3D meshes, assessing data, illustrated facades and estimated paint colours. For some houses a [person or AI reads the assessor's photo](https://github.com/burhanazeem/open-cambridge/blob/HEAD/building-models/READING.md), which is "never a texture". Its code is MIT.
- [True Scale Earth](https://github.com/isaiahmacadam/true-scale-earth) (Vancouver): everything drawn in code from laser scan, OSM and city data.
- [City Walk](https://neongamewall.com/game/city-walk) (Shinjuku, OSM plus Japan's city models) and [Manhattan](https://neongamewall.com/game/manhattan-blendi): texturing not confirmed.

## Pipelines

**1. Attributes plus CC0 materials (start here).** Inputs: assessing JSON, footprints, a few ambientCG materials. Match by point-in-outline in `Tools/osm_import.py`, then write wall style, material and colour per building. Manual effort: none, plus about a minute for each hand-noted colour (E). Size: under 100 KB of data and 5–20 MB of 1K textures (E). Needs no account. Credit is optional for CC0; acknowledge the city and keep the OSM notice.

**2. Real roofs from the city models.** Inputs: the four OBJ zips. An offline script matches each model's footprint to the OSM outline, converts feet to latitude and longitude, applies the importer's scale and street warp, separates walls from roof faces, and writes a compact mesh per building that Unity loads from `Resources`. Manual effort: checking mismatches, a few hours in total (E). Size: G-4 averages about 200 faces a building, so about 125,000 faces and 3–5 MB for 600 (E). Keep the zips out of git.

The catch is scale: the game halves distances but keeps real heights, so roof slopes will need checking.

**3. Roof colour from the air.** Script: fetch MassGIS tiles, take the median pixel inside each footprint (trimmed inward, to avoid trees and roof lean), snap it to a palette, write it to the map JSON. No manual effort beyond spot checks; a few KB; no account. Commit the colours, not the tiles.

**Real facades, landmarks only.** Photograph them yourself, straighten one wall per image, and release the textures under a licence you choose. Effort: 30–60 minutes a building; 0.2–0.5 MB each (E). Blur people and number plates.

## Needs the owner's decision

- Ask Cambridge GIS whether the 3D models are PDDL, and whether the 2025 orthophoto may be reused. Using the models before an answer is a judgement call.
- Whether to take your own photos.
- Whether to accept CC BY-SA assets at all. Mapillary would also need your account.
- Using assessor photos beyond looking at them needs the city's permission.

## Not confirmed

- A licence for the 3D models, the property database or the 2025 orthophoto.
- Who owns the assessor photos, and when they were taken.
- Mapillary and KartaView coverage here.
- How many of our 610 buildings have a matching city model (only G-4 opened).
