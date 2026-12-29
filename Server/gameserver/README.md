# Unity Linux server build goes here

`docker build --target unity` copies this folder to `/opt/game`. It needs:

| Path | What it is |
|---|---|
| `OpenTownServer.arm64` or `OpenTownServer.x86_64` | the program, named for the machine the image is for |
| `UnityPlayer.so` | the engine |
| `OpenTownServer_Data/` | the game's data |
| `GameAssembly.so` (ARM64) or `MonoBleedingEdge/` (x86-64) | the game's code, or the runtime for it |

Make it with `Builder.LinuxServerArm` or `Builder.LinuxServer`: `docs/vworld-runbook.md`, section 2.
