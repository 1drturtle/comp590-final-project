# Project Todo List

## PC Player

- [x] Create the PC player view.
- [x] Add camera switching for the first room.
- [x] Verify PC controls work while the VR player is active.
- [X] Add cameras for each new room.
- [x] Add per-room placement limits and cooldowns.
- [X] Select and place monsters and traps during the run.
- [X] Show valid placement locations and placement feedback.
- [x] Add placement limits for the PC player's abilities.
- [x] Playtest and balance placement limits and cooldowns.

## VR Player

- [x] Create the VR player view.
- [x] Test movement, combat and comfort in the headset.
- [X] Add health and damage feedback.
- [x] Add melee weapon hit detection.
- [x] Add an offhand shield that can block attacks.
- [x] Verify weapon and shield reliability with tracked controllers.
- [X] Add a way to claim the prize or reach the exit.
- [x] Polish combat, movement, and interaction feedback.

## Level Design

- [x] Create a basic dungeon room.
- [X] Design a short route from the start to the prize.
- [X] Expand the dungeon to several connected rooms.
- [X] Set up two or three useful PC camera views per room.
- [X] Add locations suited to monster and trap placement.
- [x] Improve props, textures, lighting, and atmosphere.
- [x] Test that the route is navigable and fair for both players.

## Monsters

- [X] Create one basic monster.
- [X] Add health, damage, hit feedback, and defeat behavior.
- [X] Add player detection, pursuit, and attacks.
- [X] Make the monster placeable by the PC player.
- [X] Add a small variety of monster types after the first works.
- [x] Ensure monsters are balanced and fair.

## Traps

- [X] Create one basic trap.
- [X] Add activation, damage or hazard behavior, and feedback.
  - NOTE: Current implementation does flat damage to player. Test to see if additional effects may be more entertaining.
- [X] Make the trap placeable by the PC player.
- [x] Add a visible pressure plate to the trap.
- [x] Playtest pressure-plate visibility and fairness in the headset.
- [ ] Add more trap types after the first works.

## Match and Game Flow

- [X] Add a match start and restart.
- [x] Trigger a VR win when the player reaches the pedestal after clearing the final room.
- [x] Trigger a PC win when the VR player dies.
- [x] Show the result clearly to both players.
- [x] Test a full match from start through restart.

## Polish and Testing

- [ ] Rebuild the GDD PDF from the LaTeX source to include the audio attribution.
- [x] Add sound cues for monsters, traps, combat, and match events.
- [x] Add the PC audio settings panel and connect its shared volume sliders.
- [x] Test headset and PC audio mirroring, direction, mix balance, and full-match audio cleanup.
- [x] Improve animations and feedback.
- [x] Add concise instructions for each role.
- [x] Playtest with two people and balance both roles.
- [x] Test performance and comfort on the PC and headset together.
- [x] Prepare a reliable course demo build.
