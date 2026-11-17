# Project Todo List

## PC Player

- [x] Create the PC player view.
- [x] Add camera switching for the first room.
- [ ] Verify PC controls work while the VR player is active.
- [X] Add cameras for each new room.
- [X] Add a resource budget and display.
  - NOTE: Current implementation is a basic cooldown for spawns. Determine if this is balanced or if this should be changed.
- [X] Select and place monsters and traps during the run.
- [X] Show valid placement locations and placement feedback.
- [X] Add placement limits and balance the PC player's abilities.

## VR Player

- [x] Create the VR player view.
- [ ] Test movement, combat and comfort in the headset.
- [X] Add health and damage feedback.
- [X] Add one melee weapon with reliable hit detection.
- [X] Add shield in offhand which can reliably defend against enemy attacks.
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
- [ ] Give the VR player a fair chance to recognize and avoid it.
  - NOTE: It is currently invisible to the VR player, may want to adjust current implementation.
- [ ] Add more trap types after the first works.

## Match and Game Flow

- [X] Add a match start and restart.
- [ ] Trigger a VR win when the player claims the prize or reaches the exit.
- [ ] Trigger a PC win when the VR player dies.
- [ ] Show the result clearly to both players.
- [ ] Test a full match from start through restart.

## Polish and Testing

- [ ] Add sound cues for monsters, traps, combat, and match events.
- [ ] Improve animations and feedback.
- [ ] Add concise instructions for each role.
- [ ] Playtest with two people and balance both roles.
- [ ] Test performance and comfort on the PC and headset together.
- [ ] Prepare a reliable course demo build.
