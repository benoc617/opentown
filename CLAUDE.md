# OpenTown

Working title. A 3D open-world game, ESRB Teen, somewhere between GTA 3 and
Wobbly Life (see also Lego City Undercover): NPCs, missions, cartoon tools
(zappers, foam bats), cars, trucks, motorcycles, planes and helicopters.
Couch co-op on Apple TV with paired controllers; online multiplayer on the
other platforms. Start small and grow outward.

## Stack

- Unity 6000.7.1f1 (Unity 6.7 LTS), URP, Input System. The repo root is the Unity project.
- Chosen over Swift/SceneKit so PC/Steam and consoles stay possible, and over Godot because Apple TV is a target.
- Installed build support: iOS, tvOS, Mac (IL2CPP), Windows (Mono).
- Keep it portable: no Apple-only services (for example Game Center) for multiplayer.

## Commands

Use the `unity` CLI (Homebrew cask `unity-cli`). Batch commands need the editor closed on this project.

```bash
unity test . --mode PlayMode   # all gameplay tests, about a minute; writes test-results.xml (ignored)
unity build . --target StandaloneOSX -o "$PWD/Builds/Mac/OpenTown.app"
```

To look at the running game, drive the editor through the Pipeline package:

```bash
unity open . && unity status --until-ready --project-path "$PWD"
unity command editor set_auto_tick
unity command editor.playmode start
unity command capture game_view -- --source screen --output-path Screenshots/shot.png
unity command editor.playmode stop && unity close "$PWD"
```

The first capture after entering play mode can be flat cyan while shaders compile; capture again.
`unity skill show` prints the CLI's own guide.

## Layout

- `Assets/Game/` — all game code, assembly `OpenTown`.
  - `Game.cs` starts itself after scene load, builds the town, spawns vehicles, and keeps one player per gamepad (one keyboard player when there are none).
  - `Town.cs`, `Build.cs` — the world and every model are generated from primitives at runtime.
  - `Player.cs` — walking, riding, bailing out, follow camera, prompt HUD.
  - `Vehicle.cs` — arcade ground vehicles and the helicopter.
  - `Controls.cs` — reads gamepad and keyboard directly.
- `Assets/Tests/` — PlayMode tests that drive real input through `InputTestFixture`.
- `Assets/Scenes/SampleScene.unity` — template scene; the game does not depend on its contents.

## Conventions

- Code-first: build the world, models and UI from code. Avoid hand-edited scenes and prefabs until real art arrives.
- Every gameplay behaviour gets a PlayMode test. Run the suite before saying something works.
- Rebuild the Mac app after gameplay changes so there is something to play.

## Things that have bitten us

- Runtime materials must come from `Resources/Paint.mat`. A primitive's built-in default material does not render in URP player builds.
- Place a `Rigidbody` by setting `body.position` and `body.rotation` as well as the transform, or interpolation snaps it back to the origin.
- `CharacterController.minMoveDistance` must be 0, or movement stalls at very high frame rates.
- In tests, queue one input event per frame (`Hold` and `Tap` do this). Two in one frame overwrite each other's key state.
- Unity 6.7 warns on static state (UAL0010/UAL0013). Mark such types `[AutoStaticsCleanup]` and `partial`.

## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move / steer | W A S D | Left stick; triggers accelerate and reverse |
| Look | Arrow keys | Right stick |
| Jump / brake / climb | Space | A |
| Descend (helicopter) | Left Shift | B |
| Enter, exit, bail out | E | Y |

## Status

Playable on Mac: town, walking, car, truck, motorcycle, helicopter, bail-out tumble, split-screen for up to four gamepads.

Not done yet: iOS and tvOS builds, touch controls, Windows build, mouse look, NPCs, missions, tools, planes, online multiplayer, audio, real art. Product name, company name and bundle ID are placeholders. Apple Team ID is `YOUR_TEAM_ID`.

## Only the user can

Accept Unity or Apple terms, activate licences, sign in to accounts, and approve large downloads.
