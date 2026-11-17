# Ten-room dungeon campaign

Open `Assets/Scene.unity`. The existing VR rig, mercenary avatar and locomotion remain in place.

## Play (current preparation rules)
- **PC:** Q/E selects rooms, A/D changes viewpoint. Select **Chest**, **Beholder**, or **Trap**, then left-click an unobstructed room-floor spot under the cursor. Right-click/Escape cancels. Green/red footprints and status text show legality; clicking UI does not place behind it.
- Prepare **unvisited future rooms only**. The room occupied by the player is sealed to placement, and leaving/backtracking never reopens its roster. Each room permits **3 total enemies and 3 total traps** per run; deaths/activations do not refund slots. Enemy and trap placements have independent shared **8-second cooldowns** spanning room changes.
- **Room 1** starts with **three guaranteed enemies**. Its north exit opens only when **30 seconds have elapsed AND all three enemies are defeated**. Rooms 2–10 have no automatic waves: only the PC-prepared roster activates on entry. Empty rooms clear immediately. Trap-only rooms therefore clear/remove unused traps immediately; add at least one enemy if you want traps to remain active there.
- Traps are single-use, deal **15 damage**, and are invisible to VR before activation. PC-only footprint markers show their locations. Door/entrance approaches, starting area, powerup sockets/live pickups, walls/props, other traps and player proximity are protected. Traps arm after one second and require their owning encounter to activate. Protection buffs reduce trap damage; directional shield blocking does not stop floor traps.
- **VR:** sword is equipped to the right tracked grip and shield to the left. Swing the actual blade to damage; idle contact is harmless. Place the shield between the attack and your body, facing the attacker, to block. Weapons hide on tracking loss.
- Random red heals restore 25 HP, orange swords grant 1.5x damage for 20 seconds, blue shields halve unblocked damage for 20 seconds. Buffs refresh rather than stack; full-health heals are not consumed.
- Clear all rooms and approach the golden pedestal beyond room 10's exit to win. **Restart Run** resets all preparation budgets, placements, traps, health, buffs, pickups and the first-room 30-second grace period.

## Headset tracking
The editor dummy/simulation target has been removed. Enemies pursue the actual tracked VR player only. Without a connected, tracked headset, enemy pursuit/attacks, trap damage, pickup collection and player-driven progression wait for tracking, and PC status shows **WAITING FOR HEADSET**. Cursor preparation, traps, the 3/3 room limits, starting grace, wall decorations and all other game rules are unchanged.

## Configuration
- `Dungeon Campaign`: DungeonRunController, CombatPresentation, NavMeshSurface. Ordered room entries, two wrapper enemy prefabs, goal and existing locomotor are directly assigned.
- `OVRCameraRig/VR Combat`: Health (100 HP), PlayerBuffs, VRCombatRig. Tune independent grip positions/Euler rotations, blade endpoints, speed threshold, radius and damage. Defaults assume right-hand sword and left-hand shield. Final weapon grip calibration requires the target headset/controllers.
- Enemy wrappers: `Assets/DMVRGame/Combat/Prefabs`. Chest has 60 HP, Beholder 45 HP. MonsterBrain controls attack telegraph/recovery and movement. Supplied source clips drive project-owned controllers; root motion is disabled.
- `Random Room Pickups`: RandomPickupSpawner. Debug Seed -1 creates a fresh random layout. Room 2 includes at least one heal for onboarding.
- Camera layers: CombatPC (11), CombatVR (12), CombatEnemy (13), CombatEquipment (14). The existing avatar-head/comfort/ceiling layers are preserved. Separate billboard instances face PC versus VR, with world-space depth-tested canvases.
- Room health indicators (64 paired slots, covering at most 30 prepared/active enemies plus 20 pickups) and cartoon numbers (24 paired slots) are bounded/reused. Only the observed room's enemy bars draw for PC; only active enemies draw for VR. Noninteractive labels do not raycast.
- `PC Cursor and Traps`: CursorPlacementController and TrapPlacementController. Floor ownership and shared validator reject walls/ceilings/props and illegal placements. Room Trap Safe Zones are world-space Bounds around portal approaches; pickup sockets remain protected even without a live pickup.
- Rooms 2–10 now have `Keep Wall Details`: shared brick courses, wall trim, extra pillar rhythm, torches and styled iron frames. Gate bars/shadow follow the real Locked exit's state in all ten rooms; the hidden opaque cube renderer does not remove its collider/carving obstacle. `DungeonStyleAuthoring.Apply()` is idempotent and does not duplicate an existing detail group.

## Environment and navigation
Room 1 remains the original keep. Nine rooms extend north: armory, crystals, crypt, cistern, library, forge, alchemy vault, eye observatory and crown sanctum. Floor/corridor geometry and actual 4-metre door openings connect the rooms; theme props remain outside central routes.

AI Navigation **2.0.16** is pinned. NavMeshSurface uses Default-layer physics colliders under Dungeon Campaign, ignoring agents/obstacles. Existing source prefabs/materials/animations are unchanged; wrapper materials are URP copies.

For a rebake, temporarily deactivate all `Locked exit` objects, bake the campaign surface, save its data and restore gates. Runtime gate obstacles carve closed exits. Do not bake the permanently closed gates into the floor route. Do not run `DungeonAuthoring.Build()` again on the already-authored scene; it deliberately rejects duplicates.

Flying enemies use horizontal route guidance plus an independently hovering visible/hurt body and sphere-sweep wall/height constraints, rather than unrestricted aerial pathfinding. Ground enemies use the navigation mesh directly.

## Historical verification (before preparation-rule revision)
The results below describe the previous automatic-wave game, not the revised 3/3 preparation/grace rules. New revision tests are recorded separately after execution.
Two bounded Play Mode verification runs passed. Controlled editor poses were used where headset tracking was needed; these tests do not certify real device motion accuracy.
- All ten rooms activate their expected initial waves, clear at zero living enemies, and reject later reinforcements. Final goal wins only after the full sequence.
- Both PC spawn buttons are wired; inactive-room requests, immediate repeated requests, and a third reinforcement are rejected. The successful spawn starts an approximately eight-second shared cooldown.
- Ground chest and hovering beholder moved toward a controlled target; the beholder hurt body remained above the floor.
- Health damage/heal clamping, same-slash sword-hit deduplication, intervening-wall rejection, front shield interception and rear-attack rejection passed.
- All three pickup types collected correctly, heals could not apply twice or be wasted at full health, protection halved unblocked damage, and temporary buffs expired without stacking.
- Defeat and victory each restarted the full campaign with exactly one initial enemy, 100 HP, no buffs and all ten exits resealed. The tested restart player feet returned to approximately (0, 0, 0.10).
- All nine corridor connections yielded complete NavMesh paths after opening gates and allowing carving to update. Same-frame Edit Mode queries immediately after disabling carving obstacles are not valid connectivity evidence.
- All 30 pickup sockets have clear 0.3-metre geometry clearance after correcting themed-prop overlaps. Campaign has zero missing scripts/materials and zero remaining Standard-shader assignments.
- PC panel RectTransforms have nonzero dimensions; PC/VR presentation layers are correctly isolated for all three eye cameras and the PC camera. Exactly one EventSystem remains.

## Verification limitations
Real sword motion, shield grip calibration, headset comfort, Meta tracking recovery and VR frame timing require device validation. Runtime screenshot read-back could not resolve Unity 6000.6 EntityId-based texture identifiers, and multi-angle captures did not reveal the room interior; therefore perceived HUD layout/readability and final visual composition remain unverified, despite successful programmatic layout checks. Temporary test scripts/screenshots were cleaned up and the ceiling renderer was restored.

The editor still reports missing AndroidPlayer platform support from Meta setup; this work does not change the build platform or install Android support.
