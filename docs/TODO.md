# Project Todo List

## PC Player

- [x] Create the PC player view.
- [x] Add camera switching for the first room.
- [ ] Verify PC controls work while the VR player is active.
- [X] Add cameras for each new room.
- [x] Add per-room placement limits and cooldowns.
- [X] Select and place monsters and traps during the run.
- [X] Show valid placement locations and placement feedback.
- [x] Add placement limits for the PC player's abilities.
- [ ] Playtest and balance placement limits and cooldowns.

## VR Player

- [x] Create the VR player view.
- [ ] Test movement, combat and comfort in the headset.
- [X] Add health and damage feedback.
- [x] Add melee weapon hit detection.
- [x] Add an offhand shield that can block attacks.
- [ ] Verify weapon and shield reliability with tracked controllers.
- [X] Add a way to claim the prize or reach the exit.
- [ ] Polish combat, movement, and interaction feedback.

## Level Design

- [x] Create a basic dungeon room.
- [X] Design a short route from the start to the prize.
- [X] Expand the dungeon to several connected rooms.
- [X] Set up two or three useful PC camera views per room.
- [X] Add locations suited to monster and trap placement.
- [ ] Improve props, textures, lighting, and atmosphere.
- [ ] Test that the route is navigable and fair for both players.

## Monsters

- [X] Create one basic monster.
- [X] Add health, damage, hit feedback, and defeat behavior.
- [X] Add player detection, pursuit, and attacks.
- [X] Make the monster placeable by the PC player.
- [X] Add a small variety of monster types after the first works.
- [ ] Ensure monsters are balanced and fair.

## Traps

- [X] Create one basic trap.
- [X] Add activation, damage or hazard behavior, and feedback.
  - NOTE: Current implementation does flat damage to player. Test to see if additional effects may be more entertaining.
- [X] Make the trap placeable by the PC player.
- [x] Add a visible pressure plate to the trap.
- [ ] Playtest pressure-plate visibility and fairness in the headset.
- [ ] Add more trap types after the first works.

## Match and Game Flow

- [X] Add a match start and restart.
- [x] Trigger a VR win when the player reaches the pedestal after clearing the final room.
- [x] Trigger a PC win when the VR player dies.
- [ ] Show the result clearly to both players.
- [ ] Test a full match from start through restart.

## Polish and Testing

- [ ] Add sound cues for monsters, traps, combat, and match events.
- [ ] Improve animations and feedback.
- [ ] Add concise instructions for each role.
- [ ] Playtest with two people and balance both roles.
- [ ] Test performance and comfort on the PC and headset together.
- [ ] Prepare a reliable course demo build.
- [ ] Record a narrated two-player walkthrough and add its link to the GDD.
