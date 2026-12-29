# Map data licence

The files under `MapData/cambridge/` that come from OpenStreetMap (`central-slice.json`), and the
district generated from them (`Assets/Resources/Maps/central.json`), are

**© OpenStreetMap contributors**, made available under the
[Open Database License](https://opendatacommons.org/licenses/odbl/1-0/) (ODbL).
See <https://www.openstreetmap.org/copyright>.

They are not covered by the MIT licence that applies to the rest of this repository. If you share
or publish a changed version of these files, the ODbL asks that you keep this credit and offer your
version under the same licence.

## Other sources folded into the district

- **Wall material, roof type, storeys and year built** for about three quarters of the buildings are
  from the Cambridge Assessing Department's open property data
  (<https://data.cambridgema.gov>, "Cambridge Property Database FY2026"). Only building
  characteristics were taken; the records themselves are not kept in this repository. The portal
  lists no licence for this dataset.
- **Roof colours** (`roof-colours.json`) were read from the MassGIS 2025 aerial imagery, whose
  record says "No restrictions apply to these data."

The patch file (`central-slice.patch.json`) holds this project's own choices and is under the MIT
licence like the code.
