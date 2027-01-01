# How the town looks

The aim is to move toward photorealism, a step at a time. The town is still built from code; art that
is the same everywhere is authored by editor scripts and checked in.

## What the picture is made of

| Part | Where |
|---|---|
| Sun, sky, ambient light, reflections, haze, post-processing, quality levels | `Assets/Game/Picture.cs` |
| Sky shader (gradient, sun, clouds) | `Assets/Game/Resources/Art/Sky.shader` |
| Surface finishes (matte, satin, gloss, clear coat, chrome, window, rubber, glow), water, rounded boxes | `Assets/Game/Build.cs` |
| Wall and ground materials | `Assets/Game/Walls.cs` |
| Placing authored models | `ModelAsset.cs`, `Props.cs`, `Landmarks.cs`, `VehicleModels.cs` |

- **Daylight.** One warm directional sun standing in the real south (the map's `NorthBearing` turns it),
  three-tone ambient, a small generated reflection cube, haze from 130 m that never hides anything, and
  neutral tone mapping with mild grading.
- **Walls.** Each style and window type is a 512 px picture with a normal map. A wall picture stores which
  ink each pixel takes and how light it is, so a building keeps its colour from the map data; window glass
  is smooth and reflects, the wall round it does not.
- **Ground and roofs.** Grey pictures with normal maps (asphalt with cracks, paving, grass, gravel,
  shingles, planks, bark) tinted by each material's colour.
- **People.** `FigureMesh.cs` lofts them at run time: 4 renderers and about 3,200 vertices near (17 m or
  so), 3 renderers and about 940 beyond, against 29 and 7,000 when every limb was its own part.
- **Models.** Lofted vehicle bodies with wheel arches and glasshouses, lathed tyres and alloys; trees and
  palms with cut-out leaf cards; lamps, hydrants, bins, drains; City Hall
  and the Lafayette Square fire station. Vehicles, props and landmarks have a plainer far version.

## Authored art: sources and regenerating

| Asset | Source |
|---|---|
| `Resources/Art/{Walls,Ground,Roofs,Water}`, `Props/*.png` | `Assets/Editor/Art/TextureArt.cs` |
| `Resources/Art/Vehicles` | `Assets/Editor/Art/VehicleArt.cs` |
| `Resources/Art/Props/*.asset` | `Assets/Editor/Art/PropArt.cs` |
| `Resources/Art/Landmarks` | `Assets/Editor/Art/LandmarkArt.cs` (footprints read from `Maps/central.json`) |
| Base materials, pipeline and renderer settings | `Assets/Editor/Art/ArtAssets.cs` |
| The modelling kit the models share | `Assets/Editor/Art/Sculpt.cs` |

Change the script, then regenerate with the menu item OpenTown/Regenerate art, or with the editor closed:

```bash
unity run . -- -executeMethod OpenTown.Art.ArtAssets.All -logFile "$PWD/Logs/art.log"
```

Everything is our own drawing: nothing is downloaded, traced or branded. The two landmarks were modelled
after looking at photographs on the city's own pages (the photographs are not in the project):

- [Lafayette Square firehouse, Cambridge Fire Department](https://www.cambridgema.gov/cfd/aboutus/firehousesandapparatus/lafayettesquarecentralsquarearea)
- [City Hall facade restoration, Cambridge Public Works](https://www.cambridgema.gov/departments/publicworks/cityprojects/2023/cityhallfacaderestorationproject)

Only the street fronts were in those photographs. Sides and backs repeat the front's window rhythm and
are a guess.

## Quality levels

The game menu's Graphics row, or `-quality low|medium|high`. The default is High on desktop, Medium on
an iPad or Apple TV and Low on a phone. With two or more screens a desktop drops to at most Medium and a
phone or tablet to Low. A world server builds none of it.

| | Low | Medium | High |
|---|---|---|---|
| Shadow map, distance, cascades | 1024, 55 m, 2, hard | 2048, 75 m, 2, soft | 4096, 160 m, 4, soft |
| Anti-aliasing | none | 2x | 4x |
| Render scale | 0.8 | 0.85 | 1 |
| Clouds | no | yes | yes |
| Bloom | no | no | yes |
| Ambient occlusion (desktop only) | no | no | yes |
| Wall pictures (256 px on any phone or tablet) | 256 px | 512 px | 512 px |
| Car paint | gloss | clear coat | clear coat |
| Sides of a figure's lofted parts | 12 | 16 | 16 |

Shadows, anti-aliasing, scale and effects change at once. Picture sizes, bevels and paint follow from the
next start.

## Adding to it

- A new flat colour: `Build.Paint(colour, Finish.x)`. A textured surface: `Build.Surface(part, …)`,
  `Walls.Of(…)` or `Build.Lay(…)` for a floor that leaves its ceiling plain.
- A box that should not read as a box: `Build.Soften(part, radius)`. The collider is unchanged.
- A new prop: add a method to `PropArt`, list it in `All`, regenerate, and call `Props.Place`.
- A new landmark: a file of its own (`Editor/Art/Landmark<Name>.cs`), one line in `LandmarkArt.Drawn` and one entry in `Landmarks.Known`, by its name on the map. `docs/landmarks.md` describes the ten there are.
- A measurement run: `-stats -uncapped -view px,py,pz,tx,ty,tz -quality high -shot /path/to.png`.

## Measured costs

Mac (Apple silicon), player build at 1600x900, frame cap lifted, three fixed views, before and after
measured back to back. Another test run was loading the machine (load average about 10), so take the
frame rates as comparisons with each other.

| | Before | High | Medium | Low |
|---|---|---|---|---|
| Frames a second: grid street | 100 | 84 | 96 | 96 |
| Frames a second: Old Town plaza | 164 | 145 | 161 | 165 |
| Frames a second: Massachusetts Avenue | 166 | 138 | 151 | 153 |
| Triangles, grid street | 1.60 M | 3.71 M | 1.73 M | 1.65 M |
| Set-passes, grid street | 164 | 232 | 168 | 164 |
| Memory allocated | 478-490 MB | 688-730 MB | 662-689 MB | 628-658 MB |
| Town built in | 2.0 s | 0.6 s | 0.6 s | 0.5 s |
| First frame after launch | 4.2 s | 2.9 s | 2.9 s | 2.8 s |

Start-up is faster because wall pictures are now painted ahead of time and only coloured at run
time. The repository grows by about 42 MB of assets (20 MB compressed), most of it vehicle and
landmark meshes held as text.

**Not measured:** an iPad or iPhone, split screen, and the Linux world server build.

## Next

- **Measure on the iPad** before trusting Medium there; if it drops under 60 fps, start iPads on Low.
- **People** have a skinned body on the jointed skeleton and move by code. A neck, fingers, cloth that
  folds and authored animation clips would be the next step.
- Buildings are still extruded outlines: real reveals, sills, cornices and roof plant on the buildings
  players walk beside, from the same pictures.
- Baked or probe-based lighting indoors, and lamps that cast shadows.
- A wet-road or puddle variation, decals for patches and stains, and grass with blades near the camera.
- More landmarks, ideally from photographs of all four sides.
