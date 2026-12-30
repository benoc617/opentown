# OpenTown

A small 3D open-world town to walk, drive, fish, work and play in, alone, on one screen with
friends, or together over a network. Working title; everything in it is built from code at run time,
with no art assets yet.

It is made with Unity and runs on Mac and iPad today; Apple TV and Windows builds are planned. Friends
can play together on one screen, on one network, or over the internet in a world run by a small
self-hosted server (`Server/`, with its guide in `docs/vworld-runbook.md`).

## What is in it

- A town of streets on a grid, an old town with a ring road, a river with bridges, a lake and a sea
  front, and the first piece of a real place: Central Square in Cambridge, Massachusetts.
- Cars, trucks, motorcycles, bicycles, boats and a helicopter, with a vehicle store and an auto shop.
- Townspeople on foot and in traffic, traffic lights and walk signs.
- Homes to furnish, clothes to buy, characters to make and save.
- Work: counter shifts, taxi fares, delivery rounds, fishing, and missions from a notice board.
- Split screen for up to four gamepads, and online play for up to four players.

`CLAUDE.md` has the full description, the controls and a guide to the code. `TODO.md` lists what is
planned.

## Running it

You need Unity 6000.7.1f1 (Unity 6.7 LTS) and the `unity` command-line tool. Then:

```bash
unity build . --target StandaloneOSX -o "$PWD/Builds/Mac/OpenTown.app"
```

```bash
open -n Builds/Mac/OpenTown.app
```

`docs/runbook.md` covers testing, the iPad simulator, online play and re-importing the map.

## Credits

**Map data.** The streets, building outlines and place names of Central Square are from
[OpenStreetMap](https://www.openstreetmap.org/): © OpenStreetMap contributors, available under the
[Open Database License](https://opendatacommons.org/licenses/odbl/1-0/). The extract was fetched
through the [Overpass API](https://overpass-api.de/). See `MapData/LICENSE.md`.

**Building details.** For most of the real buildings, the wall material, roof type, number of storeys
and age are from the City of Cambridge Assessing Department's open property data, and roof colours
were read from the MassGIS 2025 aerial imagery. Wall colours and textures are drawn by the game, not
photographed. `docs/texture-sources.md` explains what was considered and why.

**Engine and tools.** Made with [Unity](https://unity.com/) 6, its Universal Render Pipeline, Input
System and Test Framework. Unity is a trademark of Unity Technologies; OpenTown is not sponsored by
or affiliated with Unity Technologies. The world server and the map importer are plain Python 3.

**Places and names.** Central Square's streets, public buildings and businesses appear under their
real names. The game is not endorsed by or affiliated with the City of Cambridge or anyone named in
it.

**Ideas this learned from.** The plan for importing real places draws on reading about
[Cycle Dash](https://dash.dfeldman.org/index.html) and its
[cityengine](https://github.com/dfeldman/cityengine), the list of real-city games at
[Neon Gamewall](https://neongamewall.com/real-city-games), and the
[Open Cambridge atlas](https://burhanazeem.github.io/open-cambridge/Cambridge.html); none of their
code or data is used here. `docs/world-model.md` has the notes. The game itself sits in the
tradition of friendly open-world town games.

**Written with.** Much of the code was written with Anthropic's
[Claude Code](https://claude.com/claude-code).

## Licence

The code is under the [MIT licence](LICENSE). The map data is under the Open Database License, as
described in `MapData/LICENSE.md`.
