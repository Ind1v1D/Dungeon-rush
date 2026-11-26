# Dungeon Rush

A top-down action dungeon crawler by Assylzhan & Yerdaulet.

![Screenshot](Screenshots/act1_start.png)

## Requirements

- Unity 6000.6.0f1 with the Universal Render Pipeline (URP)
- Package `com.unity.cloud.gltfast` (glTFast 6.21.0), needed to import the KayKit `.glb`/`.gltf` models. It is listed in `Packages/manifest.json`; without it the scenes render empty.

## How to open

1. Add the project folder in Unity Hub and open it with Unity 6000.6.0f1.
2. Open `Assets/_DungeonRush/Scenes/MainMenu.unity` and press Play.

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
