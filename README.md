# Dungeon Rush

A top-down action dungeon crawler by Assylzhan & Yerdaulet.

![Screenshot](Docs/Screenshots/act1_start.png)

## Requirements

- Unity 6000.6.0f1 with the Universal Render Pipeline (URP)
- Package `com.unity.cloud.gltfast` (glTFast 6.21.0), needed to import the KayKit `.glb`/`.gltf` models. It is listed in `Packages/manifest.json`; without it the scenes render empty.

## How to open

1. Add the project folder in Unity Hub and open it with Unity 6000.6.0f1.
2. Open `Assets/_DungeonRush/Scenes/MainMenu.unity` and press Play.

## Documentation

- [Docs/ONBOARDING.md](Docs/ONBOARDING.md): developer guide (project layout, how the builders and main systems work, rules). Read this first.
- [Docs/DEFENSE.md](Docs/DEFENSE.md): rubric walkthrough for the project defense.
- [Docs/Screenshots/](Docs/Screenshots/): reference screenshots of the builder output.

## Project layout (short)

- `Assets/_DungeonRush/`: all our own work (`Scripts/`, `Editor/` builders, `Scenes/`, `Resources/`, `Generated/` builder output).
- `Assets/ThirdParty/`: CC0 KayKit and Kenney models.
- `Assets/Settings/`: URP pipeline assets and the Input System actions asset.

## Scenes (play order)

1. `MainMenu`
2. `Act1_Crownhall`
3. `Act2_Forge`
4. `Act3_Throne`
5. `Credits`

`Sandbox` and `Prototype_Crownhall` are development scenes and are disabled in the build settings.

## Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Aim | Mouse | Right stick |
| Attack | Left mouse | West button |
| Heavy attack | Right mouse | North button |
| Roll | Space | South button |
| Interact | E | East button |
| Flask | F | D-pad up |
| Dash | Left Shift | Left trigger |
| Parry | R | Right trigger |
| Swap weapon | Q | Right shoulder |

## Credits

Third-party art is CC0 (KayKit by Kay Lousberg; Kenney, kenney.nl). See [CREDITS.txt](CREDITS.txt).
