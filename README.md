# DM-VR

DM-VR is a local asymmetric dungeon game for a VR adventurer and a PC dungeon master. The adventurer fights through ten rooms toward a pedestal while the PC player prepares monsters and visible pressure-plate traps. The project uses Unity 6000.6.7f1, the Universal Render Pipeline, Unity Input System, AI Navigation and Meta XR packages.

## Open and play

Open the project in Unity and load `Assets/Scene.unity`, the enabled build scene. Connect and configure a compatible tracked headset and controllers, or configure an XR simulator that supplies tracking. Start Play mode with both the headset and PC controls available.

The PC player uses **Q/E** to choose rooms and **A/D** to choose camera viewpoints. Choose **Chest**, **Beholder** or **Trap**, then left-click a valid floor position. Right-click or Escape cancels. The VR player uses tracked movement and the configured locomotion, swings the right-hand sword and blocks with the left-hand shield. Clear the rooms and reach the pedestal to win; reaching zero health ends the run in the PC player's favor. Use **Restart Run** to reset.

The first gate opens after a 30-second grace period. Later rooms require at least one defeated enemy and no living encounter enemies. The PC can place the first enemy in an occupied later room if it was left empty. For placement limits, pickups, tracking behavior, and current verification limitations, see the [dungeon README](Assets/DMVRGame/Dungeon/README.md).

## Project guide

- [VR avatar configuration](Assets/DMVRGame/VRPlayer/README.md)
- [Project pitch](docs/COMP590%20Project%20Pitch.pdf), [implementation roadmap](docs/PLAN.md), and [task list](docs/TODO.md)
- [Game design document](docs/DM-VR-GDD.pdf) and [editable LaTeX source](docs/DM-VR-GDD.tex)
- [Developer tooling setup](DEV-SETUP.md)

The roadmap and task list capture planning and may not reflect every implementation change. A complete two-player playtest of the current rules and headset calibration remains necessary.

## Audio

Gameplay uses a shared mix with spatial sounds centered on the VR headset, alongside PC interface cues and music. To also hear it through a PC-connected speaker when using Quest Link or Air Link, follow the [audio setup instructions](DEV-SETUP.md#audio-testing). Headset playback has been reported working; simultaneous speaker playback and the two-player mix still need verification.

## Asset Citations

Player Character Prefab
https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/lowpo-mercenary-company-low-poly-characters-weapons-395164

Monster Prefabs
https://assetstore.unity.com/packages/3d/characters/creatures/rpg-monster-partners-pbr-polyart-168251

Sword Prefab
https://assetstore.unity.com/packages/3d/props/weapons/3d-low-poly-fantasy-swords-pack-320189

Shield Prefab
https://assetstore.unity.com/packages/3d/props/weapons/3d-low-poly-shields-239460



