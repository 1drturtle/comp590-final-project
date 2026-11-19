# Dungeon campaign

Open `Assets/Scene.unity`, the enabled build scene. The campaign connects ten rooms from the starting keep to the crown sanctum and the final pedestal. The VR adventurer and PC dungeon master play in the same scene with separate cameras and UI.

## Playing a run

- The VR player begins with 100 health. The first room's gate opens after at least 30 seconds. The run controller does not automatically spawn enemies in that room.
- In rooms 2–10, prepared enemies activate when the VR player enters. A room clears after at least one enemy in that room has been defeated and no active encounter enemies remain. If a room has no enemy, the PC player can place its first enemy after entry; the room otherwise stays locked. Traps alone do not clear a room.
- The PC player uses Q/E to select a room and A/D to change the viewpoint. Select Chest, Beholder, or Trap and left-click a valid floor location. Right-click or Escape cancels. The footprint and status text indicate placement validity, and separate enemy and trap counts show the room limits; UI clicks do not place objects behind the UI.
- Enemies and traps can be placed in unvisited future rooms. The first-enemy exception above also allows an enemy in the active room if none was placed there. Traps cannot be added to the active room. Each room has three enemy slots and three trap slots per run. Enemy and trap placements have separate eight-second cooldowns shared across rooms; defeating or triggering one does not refund a slot.
- The right-hand sword damages enemies when swung; idle contact does not deal damage. Face an incoming attack with the left-hand shield between the attacker and the player to block it.
- A floor trap has a visible, marked pressure plate matching its 0.65-metre trigger radius. It arms one second after placement and triggers once while its room is active, dealing 15 damage. A separate PC-only footprint helps identify its placement. Protection reduces the damage, but the shield does not block it. Unused traps are removed when their room clears.
- Red pickups heal 25 health; orange pickups grant 1.5 times sword damage for 20 seconds; blue pickups halve unblocked damage for 20 seconds. Timed buffs refresh rather than stack, and a heal is not consumed at full health. Room 2 has at least one heal.
- Clear room 10 and approach the pedestal to win. The player loses when health reaches zero. **Restart Run** resets rooms, placements, traps, pickups, health, buffs, and the opening timer.

## Tracking and configuration

Gameplay targets the tracked VR player. When the target is invalid, enemy pursuit and attacks, trap damage, pickup collection, and tracked-player progression wait for tracking. The PC interface reports `WAITING FOR HEADSET`. Preparation and the opening timer can still run. Simulator input can supply tracking when configured; the project has no separate editor dummy target.

`Dungeon Campaign` holds the run controller, combat presentation, and navigation surface. Its Inspector references include the ordered rooms, enemy prefabs, goal, locomotor and teleporters. `OVRCameraRig/VR Combat` holds the player's health, buffs and combat rig. Sword and shield grip offsets, hit parameters, and orientation should be calibrated with the target controllers. See [the VR avatar README](../VRPlayer/README.md) for avatar setup.

`PC Cursor and Traps` owns cursor placement and the trap controller. Placement validation checks room ownership, obstacles, navigation, and protected areas; trap validation also checks other traps and live pickups. Enemy wrappers in `Assets/DMVRGame/Combat/Prefabs` use project-owned controllers and supplied monster animations. The ground monster uses the navigation mesh; the beholder follows horizontal navigation with a separately hovering body constrained by collision checks.

The campaign uses AI Navigation 2.0.16. Its navigation surface uses Default-layer physics colliders, and closed gates carve the navigation mesh. For a rebake, temporarily deactivate the `Locked exit` objects, bake and save the surface data, then restore the gates. Do not rerun `DungeonAuthoring.Build()` on the authored scene; it rejects duplicate construction.

## Verification

Earlier Play Mode checks covered a previous automatic-wave ruleset using controlled poses. They do not establish that the current preparation and room-clear rules work through a full match. Test simultaneous PC/headset input, all ten rooms, both outcomes and restart on the current build. Real sword motion, shield alignment, tracking recovery, HUD readability, comfort, and frame timing also require headset validation.
