# Unity Linux server build goes here

`docker build --target unity` copies this folder to `/opt/game`. It needs:

| Path | What it is |
|---|---|
| `OpenTownServer.x86_64` | the program (this exact name) |
| `UnityPlayer.so` | the engine |
| `OpenTownServer_Data/` | the game's data |
| `MonoBleedingEdge/` | the C# runtime (Mono builds) |

Make it with the command in `docs/vworld-runbook.md`, section 2. It can't be made yet: it needs Unity's
Linux Dedicated Server build support and the `Builder.LinuxServer` method (`docs/vworld.md`, change 1).
