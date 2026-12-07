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

## PC realtime attacks

The new **Poison** and **Boulder** buttons select click-to-aim tools. Observe the adventurer's current **uncleared** room, select an attack, then left-click its floor. Right-click/Escape cancels. These are live attacks, not future-room preparation: they do not use enemy/trap slots. UI clicks and invalid floor/lane requests do not consume cooldowns.

- **Poison:** a 1.5 m radius circle warns for 0.8 s, then remains damaging for 6 s. A grounded adventurer inside takes 4 damage every 0.5 s. Leaving stops damage immediately; reentry waits a fresh interval. Tracking loss, airborne state and teleport discontinuities reset tick history rather than replaying missed damage. A yellow warning ring becomes green with a translucent floor patch/mist. Cooldown: 10 s.
- **Boulder:** click chooses a lateral lane. A yellow lane arrow warns for 1 s; a 0.65 m radius faceted boulder rolls at 4 m/s from the far **exit side toward the entrance**, independent of the scrying viewpoint. Impact deals 20 damage **once per boulder**. It can be dodged; blocked/unsupported lanes are rejected and solid obstacles stop travel. Cooldown: 12 s.
- Both attacks bypass directional shield blocking but respect protection buffs. They do not physically push the headset/player. At most one poison circle and one boulder can exist at once. Cooldowns persist across viewpoint/room selection, and full restart resets them.
- Casting requires a valid live tracked target inside the observed active room. Cleared/future/backtracked rooms, corridors and finished runs reject casts. Room clear/change, defeat/victory, restart and controller disable cancel effects and prevent further damage.

`PC Cursor and Traps` now also has `RealtimeAttackController`. Its prefab/radius/cooldown fields and the attack prefab components under `Assets/DMVRGame/PCPlayer/Attacks/Prefabs` expose balancing values. Keep controller and effect radius fields consistent if changing footprint sizes. Each `DungeonRoom` has explicit `Boulder Exit Launch` and `Boulder Entrance Finish` anchors; changing cameras does not change these paths. This feature requires no physics player body, navigation rebake, new package or generated art service.

Editor Play Mode tests with a temporary simulated tracked/grounded target verified: warning periods cause no damage; poison damages in 4 HP ticks, stops on leaving and waits on reentry; protection reduces a poison tick to 2 HP; boulder hits for 20 HP once and can be dodged; duplicate effects and future/cleared/no-tracking casts are rejected; cooldown/reset, room-clear/disable cleanup, button selection callbacks and cancellation work. EditMode geometry checks found usable supported boulder lanes in all ten rooms and nonzero new UI rectangles contained by their panel. Runtime screenshots were captured, but image-viewer compatibility prevented inspecting them; perceived effect/UI appearance and actual headset comfort remain manual checks. Real PC/headset simultaneous play, low-frame-rate/dynamic-obstacle edge cases and full-match regression testing remain unverified.

## Tracking and configuration

Gameplay targets the tracked VR player.When the target is invalid, enemy pursuit and attacks, trap damage, pickup collection, and tracked-player progression wait for tracking. The PC interface reports `WAITING FOR HEADSET`. Preparation and the opening timer can still run. Simulator input can supply tracking when configured; the project has no separate editor dummy target.

`Dungeon Campaign` holds the run controller, combat presentation, and navigation surface. Its Inspector references include the ordered rooms, enemy prefabs, goal, locomotor and teleporters. `OVRCameraRig/VR Combat` holds the player's health, buffs and combat rig. Sword and shield grip offsets, hit parameters, and orientation should be calibrated with the target controllers. See [the VR avatar README](../VRPlayer/README.md) for avatar setup.

`PC Cursor and Traps` owns cursor placement and the trap controller. Placement validation checks room ownership, obstacles, navigation, and protected areas; trap validation also checks other traps and live pickups. Enemy wrappers in `Assets/DMVRGame/Combat/Prefabs` use project-owned controllers and supplied monster animations. The ground monster uses the navigation mesh; the beholder follows horizontal navigation with a separately hovering body constrained by collision checks.

The campaign uses AI Navigation 2.0.16. Its navigation surface uses Default-layer physics colliders, and closed gates carve the navigation mesh. For a rebake, temporarily deactivate the `Locked exit` objects, bake and save the surface data, then restore the gates. Do not rerun `DungeonAuthoring.Build()` on the authored scene; it rejects duplicate construction.

## Verification

Earlier Play Mode checks covered a previous automatic-wave ruleset using controlled poses. They do not establish that the current preparation and room-clear rules work through a full match. Test simultaneous PC/headset input, all ten rooms, both outcomes and restart on the current build. Real sword motion, shield alignment, tracking recovery, HUD readability, comfort, and frame timing also require headset validation.

## Audio

The scene uses the VR center-eye listener and a shared mix for PC interface feedback, combat, hazards, pickups, progression, footsteps, music and room ambience. Audio cue assets and the DMVR mixer are in `Assets/DMVRGame/Audio`. Kenney CC0 recordings and original synthesized clips are credited in the audio folder. For Quest Link/Air Link speaker mirroring, see the [developer setup guide](../../../DEV-SETUP.md#audio-testing). Headset playback has been reported working; direction, speaker mirroring, mix balance and performance require a two-player playtest.
