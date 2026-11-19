# Project Overview
- Game Title: Existing DMVRGame project (working identifier; no title change).
- High-Level Concept: Match the existing Mercenary Swordsman humanoid to the existing VR player in the dungeon scene. Preserve the PC scrying-camera experience while providing a visible, tracking-driven body for the VR wearer.
- Players: Existing VR player and PC observer/controller; this change adds no networking.
- Inspiration / Reference Games: None supplied; preserve existing gameplay.
- Tone / Art Direction: Existing low-poly fantasy mercenary and dungeon assets.
- Target Platform: Current editor target StandaloneOSX; actual VR device/platform must be verified during implementation. Do not switch platforms automatically.
- Screen Orientation / Resolution: Existing PC landscape view and headset stereo output; unchanged.
- Render Pipeline: URP 17.6.0, Unity 6000.6.7f1.

# Game Mechanics
## Core Gameplay Loop
Preserve existing VR locomotion and interaction and PC scrying viewpoint selection. The avatar mirrors headset and hand/controller movement; hips, knees and feet are estimated to improve embodiment and communicate the VR player's actions to the PC player. This is visual representation only: it must not become a second locomotion or collision authority.

## Controls and Input Methods
- Existing project supports both input backends; Input System package 1.20.1 is installed.
- Consume already-established Meta tracking poses, not new legacy input bindings. Preserve existing locomotion and interactors.
- User selected **full body approximation**, visible to **both players**.
- Head and hands use measured tracking; lower body is procedural. No body-tracking permissions, new hardware assumptions or true full-body tracking claims.
- Provide inspector-callable calibration/recalibration; no new menu or gameplay button binding is required.

# UI
No menus/HUD changes. Preserve Scrying Controls, PC EventSystem and viewpoint switching.

Visibility sketch:
```
VR stereo cameras: mercenary torso + arms + legs; no mercenary head/hair/eyebrows
PC scrying camera: complete mercenary, including head/hair/eyebrows
```
Keep Meta hand/controller interaction components active. Suppress redundant visual meshes only once avatar hands are successfully tracking, and restore them on avatar disable/failure. Do not disable synthetic hand providers or grab/ray interactors. Scarf/shoulder geometry needs a headset clipping check; hide additional offending renderers from VR only if necessary.

# Key Asset & Context
## Verified state
- Scene: `Assets/Scene.unity`.
- Source prefab: `Assets/Standout7/LOWPO_Mercenary/Prefabs/Characters/Mercenary_Swordsman.prefab`.
- Source model: `Assets/Standout7/LOWPO_Mercenary/Mesh/Characters/Mercenary_Swordsman.fbx`.
- Valid existing human Avatar `Mercenary_SwordsmanAvatar`; rigged SkinnedMeshRenderers. No Animator Controller currently assigned.
- Mapped humanoid bones include Hips=`spine`, Head=`spine.005`, hands=`hand.L`/`hand.R`, feet=`foot.L`/`foot.R`.
- Existing scene hierarchy: `OVRCameraRig/VR Player Model/Mercenary_Swordsman`.
- `VR Player Model` has scale 1.3 and an active PositionConstraint sourced from CenterEyeAnchor with zero offset.
- Swordsman has local position approximately (-9.23, -0.91, 0.17), resulting in world X=-12. The body is not aligned to the player.
- Existing Meta core/interaction packages are 209.0.0. No Unity Animation Rigging package appears in manifest.
- Tracking targets: CenterEyeAnchor, LeftHandAnchor, RightHandAnchor; inspect actual hand pose sources for wrist versus controller-grip calibration.
- Existing FirstPersonLocomotor references are correctly assigned: player origin=OVRCameraRig, eyes=CenterEyeAnchor, controller=existing PlayerController. Existing Meta CharacterController capsule, head and feet references are assigned.
- Separate Head, Hair, Eyebrow renderers make per-camera head hiding feasible. Materials already use URP/Lit.
- `Assets/DMVRGame/PCPlayer/ScryingCameraController.cs` uses simple public serialized references; leave it unchanged.
- Existing project layers include VRComfort and VR Ceiling; do not repurpose those.
- Source prefab is used by the active scene and vendor Demo scene; avoid modifying it or its FBX/Avatar.
- Existing console error: AndroidPlayer build target directory missing during Meta editor setup. Treat separately from avatar regressions; a device build may require platform support installation.

## Assets to create/modify
- Create reusable wrapper `Assets/DMVRGame/VRPlayer/Prefabs/MercenaryVRAvatar.prefab` containing a nested instance of the unchanged source prefab.
- Create `Assets/DMVRGame/VRPlayer/VRAvatarDriver.cs`: calibrated tracking adapter, root/body estimation, ordered pose application, validity checks and lifecycle cleanup.
- Create `Assets/DMVRGame/VRPlayer/TwoBoneIKSolver.cs`: reusable arm/leg solver with reach limits, bend hints and degeneracy safeguards.
- Create `Assets/DMVRGame/VRPlayer/ProceduralFootPlacement.cs`: grounded stance, stepping, slope queries and discontinuity resets.
- Create `Assets/DMVRGame/VRPlayer/VRAvatarVisibility.cs`: renderer-layer assignments, VR camera filtering and reversible duplicate-visual handling.
- Modify `Assets/Scene.unity`: reuse the VR Player Model integration point; replace the faulty position constraint and nested instance with the wrapper, assign tracking/ground/camera references explicitly.
- Modify `ProjectSettings/TagManager.asset` only to add an unused dedicated avatar-head visibility layer, after checking all layer slots.
- Optional tests under `Assets/DMVRGame/Tests/Editor/VRAvatarPoseTests.cs`, using the project's available test setup; do not install test dependencies without approval.

## Implementation approach
Use a deterministic, visual-only LateUpdate pose solver built from existing humanoid bone mappings. Cache reference local poses and segment lengths, restore the baseline before each solve, and apply root/hips/spine/head, arms, then legs. No generated animation clips, rerigging, replacement Avatar, new CharacterController or new PlayerInput component.

Alternative: Unity Animation Rigging constraints provide editor-visible IK authoring but require an additional package and graph/Animator setup. Recommended approach avoids this dependency and works with the existing controller-less rig, at the cost of maintaining explicit pose-solving code. If investigation reveals an incompatible evaluation order, report it and revise the plan rather than install a package silently.

# Implementation Steps
1. **Preflight integration and calibration.**
   - Reinspect scene and dependency impacts before edits, including source prefab, Scene.unity and TagManager.
   - Read installed Meta tracking/locomotion code to determine origin enum semantics, ground/feet anchors, wrist poses, tracking-validity interfaces and update timing. Verify package assembly references for new scripts.
   - Confirm source forward axis, eye-to-head-bone offset, bind-pose proportions, actual local renderer/bone measurements and suitable ground layers. Do not calibrate against placeholder edit-mode hand anchors, whose positions overlap the headset.
   - Inventory active VR/PC camera masks and hand/controller renderer ownership.
   - Dependency: none.
2. **Build visual wrapper and fix offset.**
   - Create wrapper and reuse valid existing Avatar. Normalize wrapper scale and source local transform; remove the roughly 12 m sideways offset.
   - Remove/disable the VR Player Model PositionConstraint so it cannot compete with the pose driver.
   - Preserve the current rig/locomotor transform and collision components. Do not move the headset to fit the mesh.
   - Fit the visual eye position and feet using calibrated measurements, not renderer bounds alone.
   - Dependency: Step 1.
3. **Implement tracking adapter and torso/head pose.**
   - Wire existing head and left/right tracked sources with explicit references and inspector-configurable grip/wrist offsets.
   - Calibrate uniform avatar scale from a valid neutral standing height; do not rescale every frame when crouching. Offer manual height override for seated users and explicit recalibration after recenter.
   - Estimate root under the headset in the correct origin/ground frame. Apply body-yaw dead zone/smoothing so casual head looks do not force immediate whole-body rotation.
   - Estimate hips height, spine bend and crouching with reach/anatomical clamps. Align the visual eye to the headset while retaining head-bone orientation correction.
   - Reset estimated pose state after teleport, snap turn, recenter or large tracking discontinuities. Avoid double-applying rig translation/rotation.
   - Dependency: Steps 1–2.
4. **Implement head/arm tracking and IK.**
   - Solve both arm chains using cached lengths, calibrated wrist orientation and stable elbow hints.
   - Clamp unreachable targets, avoid zero-distance divisions and prevent knee/elbow flip singularities.
   - Keep latency-sensitive hand/head following separate from smoothed torso estimation. Verify pose ordering against Meta LateControllerUpdate; do not add an independent before-render bone writer unless its complete evaluation order is tested.
   - Maintain last valid tracked pose briefly on loss, then blend to a safe rest pose; recovery must not jump across the scene.
   - Finger animation is outside scope; retain source neutral fingers unless existing approved tracked finger data can be mapped without another dependency.
   - Dependency: Step 3.
5. **Implement procedural hips/legs/feet.**
   - Estimate standing foot positions around the pelvis. Plant feet in world space while stationary; trigger alternating steps on root displacement/turn thresholds with step arcs and bounded stride length.
   - Query existing floor geometry with a dedicated ground mask that excludes avatar/player/interaction colliders. Clamp ground-normal alignment and handle missing ground with a stable reference-floor fallback.
   - Solve leg IK with knee hints and reach limits. Handle physical crouching, stationary rotation, forward/backward/sideways movement and changes in elevation.
   - On teleports/snap turns/recenter, reset planted feet and velocity rather than interpolating across the dungeon. Airborne movement must not artificially pin legs to remote ground.
   - Dependency: Steps 3–4.
6. **Configure both-player visibility.**
   - Add a dedicated head visibility layer in a verified free slot. Assign Head, Hair and Eyebrow renderers to it; exclude it from all VR eye camera masks and include it in PC camera masks.
   - Preserve unrelated layer bits, ceiling/comfort visibility and PC scrying behavior. Do not globally disable head renderers.
   - Suppress redundant Meta visuals without stopping their active-state/provider logic; account for renderer reactivation by SDK visual controllers and restore original state on disable/failure.
   - Verify scarf/shoulder clipping in headset and adjust only avatar-local offsets or per-VR visibility if needed.
   - Dependency: Steps 2–5.
7. **Save and validate integration.**
   - Save reusable wrapper and scene with one canonical swordsman avatar. Scene-only rig/camera references remain explicit rather than leaking into prefab asset references.
   - Verify no vendor assets, package source, locomotion behavior, input settings or unrelated cameras/UI have changed.
   - Document calibration fields and the approximate nature of lower-body motion.
   - Dependency: Steps 1–6.

# Verification & Testing
- Compilation: new scripts compile against the existing installed assemblies; no new errors attributable to avatar setup. Distinguish the existing Android support error.
- Automated/pure math checks where test infrastructure exists: two-bone reachable target, overreach clamping, folded/zero-distance targets, mirrored hints, finite output, transform/scale conversion, planted-foot reset and calibration scale limits.
- Scene inspection: one canonical avatar, valid source Avatar, source prefab unchanged, no competing position constraint, all head/hand/ground/camera references assigned, no additional player collision controller.
- Pose checks in Play mode with controlled targets: neutral arms/head, bend/extend arms, reach extremes, crouch, asymmetric poses, movement/rotation; verify no cumulative bone drift or NaNs.
- Device checks: standing eye/feet calibration, look left/right/up/down, hands near face and across body, physical room-scale motion, locomotion slide, teleport and snap turn; verify natural bends, stable feet and no 12 m offset.
- Tracking robustness: absent device, disconnected controller, hand/controller mode switch, recenter, focus loss and avatar component disable/re-enable. Existing interaction visuals return if avatar tracking is unavailable.
- Camera checks: body/arms/legs visible in both VR eyes, no head/hair/eyebrow clipping in VR; full model visible from every PC scrying viewpoint. Existing comfort/ceiling layers and UI remain functional.
- Performance: no per-frame allocations or repeated hierarchy searches; cache bones/renderers and bound ground raycasts. Check frame pacing on the actual target VR device before declaring headset validation complete.
- If headset testing cannot be performed in this editor/environment, report editor-only verification clearly. Android platform support may need separate setup for a Quest device build; do not claim successful device execution without evidence.

## Original Avatar Scope Boundaries
The original avatar implementation added no new character mesh, retopology, rig generation, animations, weapons/combat, networking, true tracked legs, body-tracking SDK installation or changes to Meta package source. Preserve locomotion as authority and let the avatar follow it. The combat/dungeon extension below explicitly supersedes the earlier exclusions for weapons, enemy animations, gameplay UI, and combat; preserve all completed avatar behavior.

---

# Project Overview
## Extension: Ten-room dungeon combat and PC encounter direction
- Game Title: `comp590-final` (existing product name; no rename).
- High-Level Concept: An asymmetric local dungeon game: the VR adventurer fights through ten connected fantasy rooms while the PC player observes through scrying cameras and chooses limited monster reinforcements. Random heals and temporary buffs reward exploration; clearing every room unlocks a final victory goal.
- Players: Existing VR adventurer and PC controller in the same application, versus AI monsters. No networking, additional PC combatant, or backend services.
- Inspiration / Reference Games: No specific games supplied. Use readable cartoon fantasy combat and distinct room encounters.
- Tone / Art Direction: Existing low-poly dungeon, Polyart monster variants, requested sword and painted shield. Bold health feedback and cartoon floating numbers; themed props built from existing map assets and simple URP primitives where no suitable prop exists.
- Target Platform: Preserve current StandaloneOSX editor target. Actual headset/device build remains to be verified; no automatic platform switch or promise of VR support on macOS. Existing Meta Android support error is a separate prerequisite for device builds.
- Screen Orientation / Resolution: Existing 1920×1080 landscape PC presentation plus headset stereo output; responsive desktop UI and comfortable world-space VR HUD.
- Render Pipeline: URP 17.6.0, Unity 6000.6.7f1.

## Confirmed User Decisions
- Add **nine connected rooms** to the existing starting room, for ten rooms total, with distinct flavor/objects and a goal in the last room.
- Player cannot proceed until all monsters in the current room are defeated.
- PC selects a room using the existing controls, then uses Chest/Beholder buttons at authored safe spawn points.
- Chest monsters chase along the ground; beholders fly toward the VR player.
- Fixed encounter budget: small initial waves and at most two optional PC reinforcements per active room, with an 8-second shared cooldown. When the last living enemy dies, the room permanently clears and no more enemies can be spawned there.
- Defeat displays a message and requires a manual full-run restart from the beginning room.
- Pickups are **entirely random**, not PC-placed or PC-biased. PC can observe them and plan monster choices around them.
- Initial balancing values below are tunable implementation defaults, not additional user decisions.

# Game Mechanics
## Core Gameplay Loop
1. Begin in room 1 with full health, a right-hand sword and left-hand shield equipped automatically. Provide inspector-configurable handedness/grip offsets; no inventory or grabbing requirement.
2. Enter the room encounter: activate its authored initial wave, close the forward exit, reveal enemy health bars, and enable PC reinforcements for that active room only. Room 1 activates at run start.
3. Fight using genuine tracked sword swings and physical shield placement. Monsters telegraph attacks before a bounded damage window; attacks cannot hit through walls or deliver damage every frame.
4. Explore for random health/offense/defense pickups and use their benefits. PC switches scrying views and chooses reinforcement types, constrained by cooldown and budget.
5. Once all living enemies die, clear the room immediately, cancel attacks, disable further spawning, and open its exit. Unused reinforcement budget is forfeited; PC is never required to click a finish button.
6. Repeat through ten rooms. Only clearing all ten rooms enables the final goal interaction; reaching it shows victory and offers a new run.
7. At zero player health, stop combat/spawns/pickup collection and show defeat. A PC restart resets the entire dungeon, rather than only the current encounter.

### Room progression and pacing
- Room state: `Unvisited -> Active -> Cleared`; run state: `Playing -> Defeated` or `Won`. State changes are idempotent and authoritative within this local application.
- Only one room encounter is active at a time. PC may inspect any room but cannot spawn in unvisited or cleared rooms. Show reasons when buttons are disabled.
- Author an ordered, connected, non-overlapping path with real door openings and corridors, not decorative gates over continuous walls. Keep walking routes wide enough for player and monster clearance.
- Physical exit blockers plus teleport destination filtering enforce progression. Merely ignoring a room trigger is not sufficient. Do not permit teleport into a later room, through a locked exit, or outside dungeon bounds.
- Cleared rooms remain accessible for backtracking, but later encounters cannot be activated out of order. Enemies are room-confined; entry boundaries prevent pursuit into cleared rooms without trapping the player inside geometry.
- Suggested initial waves: rooms 1–2 have 1 enemy, rooms 3–5 have 2, rooms 6–9 have 3, final room has 4; mix both types after the introductory rooms. Two optional reinforcements maximum each room, global living-enemy cap 6. Tune after headset tests.
- Shared spawn cooldown: 8 seconds from successful reinforcement spawn, not invalid clicks. First reinforcement may be available when the encounter starts. Spawn validation and count registration occur before evaluating clear state to avoid same-frame races.

### Combat and health defaults
- VR player: 100 maximum HP. Chest: 60 HP; beholder: 45 HP. Sword base damage: 20 per valid slash.
- Genuine slash qualification: approximately 1.0 m/s rig-relative blade motion threshold, configurable. Swept blade sampling detects fast motion; one damage application per enemy per slash, with about 0.3 seconds minimum re-hit separation and reset/hysteresis for the next slash.
- Compute swing motion in a consistent tracking/rig frame so walking, snap turning, teleporting, recentering and restart do not create damage. Reset previous samples on tracking loss/recovery or pose discontinuities. Idle contact does not damage.
- Sword collision queries use blade endpoints/segments, layer masks, bounded nonalloc buffers, and obstacle occlusion. Child colliders resolve to a single health owner; dead enemies cannot receive additional damage.
- Equip weapons using the existing valid Meta grip/hand pose sources, not the smoothed avatar bones or ray-pointer poses. Follow the existing wrist calibration conventions with separate weapon grip corrections. Hide weapons/disable combat on invalid tracking; do not turn off tracking providers or locomotion.
- Chest pursues on a baked NavMesh at approximately 1.5 m/s and bites within an authored close range; beholder pursues at approximately 2.0 m/s with ground-route guidance and an independent hovering visual/collision body around reachable torso height, gentle bobbing, and collision-tested altitude limits.
- Beholder follows a route around walls and through doors, never a raw straight-line translation through dungeon geometry. The NavMesh route is horizontal guidance, not a claim of unrestricted 3D aerial pathfinding. Sphere sweeps and floor/ceiling clearance constrain its actual flying body. No gravity on the flying body.
- Suggested enemy attack: 0.6-second telegraph, 0.15–0.25-second strike, then recovery; chest 12 damage, beholder 10, approximately 2-second attack cadence. Determine final reach from scaled mesh/hitbox dimensions and selected animations.
- Shield blocks when its oriented blocking surface physically intercepts the attack segment toward the tracked player hurt volume, with an appropriate facing-angle check. It cannot block a rear attack merely because it is equipped. Evaluate wall occlusion first and shield interception before health damage. One block/hit result per attack ID.
- Block feedback: brief shield flash and `BLOCK!`, optionally existing compatible controller haptic API if verified; no forced camera shake or knockback of the VR rig.
- Enemy death disables attacks, hurtboxes and movement immediately; play supplied death animation, remove health UI, notify room once, and clean up after a short delay. Do not count corpse lifetime against room clearing or spawn caps.

### Random pickups
- At new-run setup, randomly place 0–2 pickups per room at safe authored sockets, outside doors, walls, enemy spawn positions and traversal corridors. A guaranteed early heal socket can be included in room 2 to teach pickups without making every drop deterministic.
- Types: heal +25 HP capped at max; sword damage boost ×1.5 for 20 seconds; protection boost halves unblocked damage for 20 seconds. Blocking remains positional; protection is not omnidirectional shield blocking.
- Nonstacking buffs refresh their duration. Use game time and suspend on defeat/victory. At full HP do not consume a heal; display a concise full-health hint if needed.
- Collect once via proximity to the authoritative tracked player body, no extra grab button. Require active play and an accessible/current-or-cleared room; no collection through walls or across room boundaries.
- Primitive-based cartoon pickups: red heart-like healing token, orange crossed-blade token, blue shield token, gentle bob/rotation and a small readable label. These require no external art package or generated character meshes.
- Clear all buffs, pickups and old timers on restart and generate a fresh layout. Optional inspector seed supports repeatable QA, not persisted progression.

## Controls and Input Methods
- Verified `activeInputHandler=2` (Both); Input System 1.20.1 and existing `InputSystemUIInputModule` are in use. Preserve settings and existing Meta locomotion.
- Existing PC Q/E room switching and A/D viewpoint switching remain intact. New PC actions use existing uGUI button callbacks; any optional key shortcuts use event-driven InputActions with proper enable/disable cleanup, not new legacy polling.
- Extend `ScryingCameraController` with read-only selected-room index and a room-selection event, or equivalent small public contract, so spawn controls follow actual camera selection without maintaining a second room index.
- VR sword slash and shield block are tracked physical gestures. Existing move, teleport and turn controls stay unchanged, except progression-valid teleport targets must be filtered using a verified SDK integration point.
- Full restart may relocate the rig only after an explicit PC restart request, with a comfortable fade and correct existing locomotion/recenter integration. Never reset by assigning a headset child transform or forcibly moving it during live combat.

# UI
Use existing **uGUI**, `UnityEngine.UI.Text`, and the existing PC EventSystem; no TMP migration or new EventSystem required. New gameplay UI is included explicitly in this extension.

Desktop wireframe:
```
+------------------------------------------------------------+
| Room 3 / 10: Fallen Armory            VR HP [======] 75/100 |
| Existing scrying viewpoint buttons                          |
|                                                            |
|                    PC dungeon view                         |
|                                                            |
| [Chest] [Beholder]  Spawn ready / 6.2s  Reinforcements: 1/2 |
| Enemies: 2   Exit: LOCKED / CLEARED   Active room: 3          |
| Q/E Rooms • A/D Views                   Buff icons + timers |
+------------------------------------------------------------+
```
- Keep the existing purple scrying styling; add clear enabled/disabled states, text reasons, cooldown progress and active-room versus observed-room indicators. Do not cover existing viewpoint controls.
- Defeat/victory overlay: large title, short instruction, `[Restart Entire Run]`. PC overlay is confined to the PC camera; equivalent VR message is rendered comfortably in world space.

VR wireframe:
```
  Enemy overhead: [======---] 45/60
                   20!  (brief orange/yellow outlined pop)

  Low peripheral HUD at comfortable world-space distance:
  HP [=======---] 75/100   [Sword 14s] [Protection 8s]
  Room 3/10 • Defeat remaining enemies to unlock exit
```
- Use a compact softly following head-relative world-space HUD, approximately 1.5–2 m away with tunable scale/offset, rather than a desktop screen overlay inside the headset. Avoid rigid large panels over the central fighting area.
- Enemy health bars always visible while alive, positioned above measured scaled bounds; depth-tested/occluded by walls. Use per-camera billboarding or separate camera-specific display instances for PC versus VR; never orient one shared world bar repeatedly toward competing cameras.
- Cartoon damage numbers: bold warm-colored text, dark outline, quick scale pop, slight randomized lateral arc, upward float and fade over approximately 0.8 seconds. Pool a bounded number of effects; no damage text on each contact frame. No screen shake or headset movement.
- Label healing/buffs and state transitions without relying exclusively on color. Noninteractive world indicators must not intercept PC/XR rays.
- Dedicated, verified free layers isolate desktop HUD, VR HUD and world combat indicators while preserving `VRAvatarHead`, `VR Ceiling` and comfort camera masks.

# Key Asset & Context
## Verified current project
- Scene `Assets/Scene.unity` has one `Dungeon Room`, dimensions roughly 24×18 m, floor at y=0, walls to y=6 and ceiling y≈6.2. The north/south wall colliders are continuous even where a decorative gate exists; carve real door geometry for connections.
- Existing scrying room list contains only `Dungeon Room`, with `West Watch`, `East Watch`, `Gate Watch`. Extend to all ten rooms with per-room viewpoint transforms.
- Completed `MercenaryVRAvatar` instance exists under `OVRCameraRig/VR Player Model`, with `VRAvatarDriver`, `ProceduralFootPlacement` and `VRAvatarVisibility`; retain it and its calibration.
- Meta SDK 209.0.0 handles locomotion and both hand/controller tracking. Driver has execution order 10000; weapon pose sampling, damage checks and hurt-volume following require explicit tested ordering, with no competing bone writer.
- `VRAvatarDriver` exposes `HeadTracked`, `HandsTracked`, `GroundHeight`, `BodyForward`, `AvatarAnimator`. Prefer independent per-hand validity from configured sources where aggregate `HandsTracked` is insufficient.
- Existing `Level/Floor` may be redundant with the dungeon floor; inspect its bounds before navigation/physics changes to avoid long-range unintended walkable surfaces.
- No NavMesh surfaces, agents, obstacles, links or baked triangles detected. `com.unity.ai.navigation` is absent from manifest. Install a Unity-6000.6-compatible stable AI Navigation release only after this extension is approved; verify/pin its exact version. No package source edits or compatibility defines.
- Enemy vendor controllers contain named animation states with no parameters. Do not guess `Speed`, `Attack`, or `Dead` parameters or rely on demo-controller transitions.
- Requested source assets have **Standard shaders** and **no colliders**. Clone needed materials into project-owned URP/Lit materials and apply wrapper renderer overrides; preserve vendor materials/prefabs/models/animations.
- Dependency and dependent inspection was performed with read-only AssetDatabase inspection: source monster prefabs are used by vendor `PolyartDefault.unity`; sword prefab is used by vendor demo scene; ScryingCameraController and avatar wrapper are used by `Assets/Scene.unity`. Avoid changes propagating into these demos.

## Source assets (unchanged)
- `Assets/Waycore Studio/Low Poly Fantasy Weapons/Swords/Prefabs/one_handed_sword_1.prefab` and its model/material/texture dependencies.
- `Assets/Painted/shields/Prefabs/shield3.prefab` and its mesh, two materials and albedo texture.
- `Assets/RPGMonsterPartnersPBRPolyart/Prefabs/Character/BeholderPolyartDefault.prefab` with valid `BeholderPolyartMeshAvatar`.
- `Assets/RPGMonsterPartnersPBRPolyart/Prefabs/Character/ChestMonsterPolyartDefault.prefab` with valid `ChestMonsterPolyartMeshAvatar`.
- `Assets/RPGMonsterPartnersPBRPolyart/Animations/Beholder/`: IdleNormal, IdleBattle, WalkFWD/Run, Attack01, GetHit, Die available.
- `Assets/RPGMonsterPartnersPBRPolyart/Animations/Chest Monster/`: IdleChest, IdleNormal, WalkFWD/Run, Attack01/02, GetHit, Die available.
- Reuse `Assets/DMVRGame/Map/Prefabs/` floor, wall block, stone pillar, wall torch and existing map materials where suitable.

## Proposed project-owned assets
- `Assets/DMVRGame/Combat/`: `Health.cs`, `DamageInfo.cs`, `VRCombatRig.cs`, `SwordCombat.cs`, `ShieldBlocker.cs`, `PlayerHurtbox.cs`, `MonsterBrain.cs`, `GroundMonsterMotor.cs`, `FlyingMonsterMotor.cs`, `MonsterAnimationDriver.cs`, tuning assets as needed.
- `Assets/DMVRGame/Combat/Prefabs/`: EquippedSword, EquippedShield, ChestEnemy, BeholderEnemy wrapper prefabs containing unchanged nested vendor instances and new hitbox/movement components.
- `Assets/DMVRGame/Combat/Animation/`: project-owned ChestCombat and BeholderCombat controllers reusing existing clips, with authored idle/move/attack/hit/death transitions and no root-motion locomotion conflict.
- `Assets/DMVRGame/Combat/Materials/`: weapon, shield and monster URP material copies preserving albedo/tint/metallic settings as supported.
- `Assets/DMVRGame/Dungeon/`: `DungeonRunController.cs`, `DungeonRoom.cs`, `RoomGate.cs`, `DungeonGoal.cs`, `RoomSpawnPoint.cs`, progression teleport-target adapter, and reproducible editor authoring/setup helper if warranted.
- `Assets/DMVRGame/Dungeon/Prefabs/`: modular room/corridor/gate/goal/prop wrappers; `Navigation/` baked NavMesh data.
- `Assets/DMVRGame/Pickups/`: `Pickup.cs`, `PlayerBuffs.cs`, `RandomPickupSpawner.cs`, Heal/Damage/Protection prefabs and project-owned materials.
- `Assets/DMVRGame/UI/Combat/`: `PCEncounterPanel.cs`, `HealthBarView.cs`, `VRCombatHUD.cs`, `WorldCombatIndicator.cs`, `DamageNumberPool.cs`, `DamageNumber.cs`, `RunResultView.cs`, reusable UI prefabs.
- Modify `Assets/DMVRGame/PCPlayer/ScryingCameraController.cs` only for selected-room/event contract and safe expanded-room handling; preserve existing input/viewpoint behavior.
- Modify `Assets/Scene.unity` for dungeon geometry, ten rooms, spawn/pickup sockets, goal/gates/navigation, tracking integration and UI. Modify `ProjectSettings/TagManager.asset` only for verified free relevant layers if required.
- Modify package manifest/lock only for the approved compatible AI Navigation dependency. No other installations or platform changes.
- Tests under `Assets/DMVRGame/Tests/` if current test infrastructure supports them; otherwise create editor validation harnesses and record manual checks without silently installing test packages.
- `Assets/DMVRGame/Dungeon/README.md`: controls, balancing, room layout, rebaking and device-test limitations.

## Ten room themes and layout
Plan a linear, connected dungeon with alternating bends or a nonoverlapping serpentine arrangement, each room approximately 12–18 m across as needed, using the existing larger starting room. Exact world coordinates are authored after corridor and teleport clearance measurements.
1. **Scrying Keep**: retain current room, gate, torches, pillars; introductory chest encounter.
2. **Fallen Armory**: weapon racks/shield plaques built using requested weapon meshes as decorative noncombat copies; introduce healing.
3. **Crystal Gallery**: glowing colored crystal primitives and pedestal clusters; introduce beholder hovering.
4. **Overgrown Crypt**: tomb slabs, muted green vines/leaf-like primitive clusters, low obstacles.
5. **Flooded Cistern**: inset visual water patches outside the walkable main path, stepping platforms purely decorative unless traversal tested; no swimming mechanic.
6. **Runic Library**: shelves/stacked book-shaped props and rune slabs; keep shelf collision outside clear routes.
7. **Forge Hall**: anvils, ember furnace and iron trim with static emissive material accents; no damage hazards or new lighting system required.
8. **Alchemist's Vault**: colored bottle-like primitives, worktables and reagent pedestals; highlight pickup visibility.
9. **Beholder Observatory**: eye/star ornaments, ring structures and elevated scenery; remain a ground-traversable room.
10. **Crown Sanctum**: gold accents, symmetric pillars, final mixed wave and clearly marked goal pedestal beyond the exit/progression boundary.
Keep doors and central paths unobstructed, use restrained static decoration, and avoid adding gameplay hazards, puzzles, parkour or unrelated loot systems.

## Approaches and rationale
- **Selected:** authored fixed waves plus limited PC reinforcements, scripted combat, NavMesh-guided ground/flying pursuit. Clear budget and telegraphs support fair challenge and combat mastery (MDA/SDT), while room/spawn-type choices preserve PC agency. Requires geometry authoring and navigation setup, but scales to ten rooms reliably.
- **Alternative:** direct steering/physics-only chase and unconstrained PC floor-click spawning. Lower initial navigation setup, higher risk of stuck monsters or wall penetration in the expanded dungeon; more placement UI and less predictable encounter pacing. Not selected.
- **UI:** match existing uGUI rather than introduce another runtime framework. Separate camera-facing presentation solves simultaneous PC/headset readability at some extra display cost; bound pools and update frequency.

# Implementation Steps
1. **Integration preflight and compatibility.**
   - Reinspect dependency impacts before editing Scene.unity, ScryingCameraController, avatar integration, layers and package manifest. Verify build settings, actual headset transport and available test infrastructure.
   - Confirm exact compatible AI Navigation version and install/pin after approval; inspect its installed APIs before using surface/link methods.
   - Read installed Meta tracking, teleport target filtering, locomotion/recenter and fade interfaces. Identify a supported target validation point that can reject locked-room destinations without package modification. If no supported point exists, report and revise rather than silently disable teleport or claim gating works.
   - Measure weapons' grip axes/scale, enemy animated bounds, floor collider overlap and camera masks. Decide tested update timing and query layers. Dependency: approval.
2. **Author ten connected themed rooms.**
   - Preserve starting-room identity and avatar spawn; build nine project-owned room assemblies, actual door openings, collision-complete corridors, gates, progression volumes and readable goal.
   - Reuse map assets and simple thematic props listed above. Preserve ceiling visibility behavior, PC viewpoints and VR comfort. Add ten scrying entries and safe spawn/pickup sockets.
   - Create navigation surface(s) restricted to dungeon structural geometry, excluding player, props that should not affect routes, UI, pickups and enemies. Bake/snapshot data and validate corridor connectivity at chosen agent dimensions. Add links only for actual verified disconnected transitions, not to bypass locked doors.
   - Dependency: Step 1.
3. **Implement health and combat wrappers.**
   - Shared clamped health/change/death contract, unique damage/attack identifiers, neutral local ownership, exactly-once death events and explicit damageability state.
   - Create URP material copies and nested wrapper prefabs; normalize dimensions using measured source meshes, retain valid monster Avatars. Add project-owned hurtboxes and kinematic physics as appropriate; no second player locomotion controller.
   - Dependency: Step 1.
4. **Equip VR sword/shield and implement physical combat.**
   - Wire existing right/left pose sources and validity; author tunable grips and correctly sized sword blade/shield blocking surface. Do not rescale weapons every frame with the avatar.
   - Implement rig-relative swing detection, swept hits, slash hysteresis/deduplication, wall occlusion and tracking/teleport resets. Hurt volume follows current tracked body rather than arbitrary static rig-root height.
   - Implement oriented physical shield interception and block feedback; preserve avatar visibility handling and active Meta interactions.
   - Dependency: Step 3 and Meta timing from Step 1.
5. **Implement chest/hovering beholder AI and animation.**
   - Ground motor follows baked navigation; flying motor uses valid horizontal route guidance and collision-checked independent hover body. Clamp monsters to active room and verified clearance.
   - Add idle/pursuit/telegraph/strike/recovery/dead states, range/occlusion checks, shield-first damage resolution and deterministic cancellation on death/defeat.
   - Create minimal gameplay controllers using supplied compatible clips; disable root motion and prevent hit-react transitions from producing extra attack events. Keep gameplay timing explicit and configurable against visual clips.
   - Dependency: Steps 2–4.
6. **Implement encounter spawning and hard progression gates.**
   - Room/run state machines, initial wave activation, two-reinforcement budget, shared cooldown and live cap. PC requests validate observed versus active room, navigation position, world overlap, player safety distance and remaining budget before spawning.
   - Register wave/spawn health owners before evaluating clear. Each death unregisters once; disable further spawning atomically when zero remain. Inaccessible spawn requests neither consume budget nor start cooldown.
   - Gates coordinate visuals, physics blockers, room volumes and navigation carving/obstacles where needed. Teleport filter rejects all inaccessible rooms and crossings; also test snap turn, room-scale motion and locomotion edge cases.
   - Goal checks all ten room-clear states and genuine player proximity before declaring victory.
   - Dependency: Steps 2 and 5.
7. **Add random pickups and buffs.**
   - Create three bounded pickup types and safe socket selection; randomize each new run, with optional reproducible debug seed. Add visible token models, modest bobbing and labels.
   - Implement single-use proximity/room/occlusion checks, capped healing, timed nonstacking boost refresh and health/buff notifications. Clean lifecycle handlers and all timers on run reset.
   - Dependency: Steps 3, 4 and 6.
8. **Add PC, VR and enemy UI.**
   - Extend scrying controller selected-room contract; add PC spawn buttons/status, observed/active room distinction, HP/buffs and run-result overlay using current EventSystem.
   - Build comfortable VR health/status HUD and per-camera enemy bars; layer-filter camera-specific displays. Pool outlined cartoon damage numbers and block feedback.
   - Check response to health/buff/room events without hierarchy searches each frame. Configure panel layout at multiple PC aspect ratios and UI raycast behavior.
   - Dependency: Steps 3–7.
9. **Implement full restart and polish.**
   - On defeat freeze combat/spawns and show messages, but preserve head tracking and comfort systems. Restart is explicit; reset all ten states, gates, mobs, corpses, pools, health, buffs, pickup RNG/layout and selected PC view.
   - Fade during return to the initial rig pose using verified locomotion-safe integration, retaining current headset-to-rig tracking offsets. Reset avatar stance and sword pose history; never produce a false slash during return.
   - Win state stops combat similarly and offers full restart. Repeated restart cannot duplicate listeners, HUDs or initial waves.
   - Save reusable assets and scene; document balancing, rebaking, controls and incomplete device tests. Dependency: Steps 6–8.
10. **Validate and tune complete run.**
    - Execute automated/editor checks and full manual ten-room traversal; tune pacing, weapon offsets, hover clearance, HUD readability and VR frame timing on the actual headset where available.
    - Confirm vendor/package sources and unrelated settings are unchanged; distinguish existing SDK/platform errors from new regressions. Dependency: Steps 1–9.

# Verification & Testing
- **Compilation/compatibility:** all new scripts compile against installed versions; NavMesh package compatible and pinned; no generated Unity defines or weakened guards. Missing headset/Android support is reported separately.
- **Asset integrity:** requested vendor prefabs/models/controllers/materials remain unchanged; wrapper references valid, all new materials render in URP with no magenta surfaces, source Avatars valid and no missing scripts.
- **Scene structure:** exactly ten ordered rooms plus connecting corridors; real wall openings; each has safe sockets/viewpoints/entry/exit volumes, a navigable player path and unique props. No redundant floor causes navigation outside dungeon.
- **Navigation:** all intended floor islands/corridors connected for correct agent type; verify valid chest paths and beholder route guidance around props. Flying body respects floor/ceiling/wall clearance, does not clip doors, and never has a dynamic Rigidbody fighting a NavMeshAgent. No agent and obstacle simultaneously active on the same monster.
- **Health math:** clamp to [0,max], ignore invalid/dead damage, heal cap, one death event, shield resolution precedes HP loss, correct temporary multipliers and reset.
- **Sword tests:** idle contact zero damage; valid fast slash hits once; new distinct slash hits again; multiple child colliders deduplicated; fast blade movement does not tunnel; targets behind walls untouched. Walking/snap-turn/teleport/recenter/restart/tracking recovery generate zero false hits. Slow or stationary blade cannot farm damage.
- **Shield tests:** front intercepted attack blocks; rear/side attacks and incorrectly facing shield do not; wall occlusion blocks all attacks; shield cannot block by proximity alone. Dead/paused enemies cannot damage. No forced rig movement on block/hit.
- **AI tests:** telegraphs readable, one strike result per attack, miss if player moves out of range, hit reaction cannot retrigger damage, attacks cancel immediately on death. Test target tracking loss, room exit, distant target, unavailable navigation and simultaneous enemy deaths.
- **Spawn tests:** PC selected-room matches camera; cooldown about 8 seconds, rejects rapid clicks/double callbacks; max two extras; live cap; no occupied/wall/player-overlapping spawns. Invalid attempts consume nothing. Unvisited/cleared/defeated/won rooms reject spawns with useful UI status.
- **Progression tests:** every exit stays closed while any living enemy remains, opens exactly once at zero, unused extras cannot reseal it. Reject forward teleport through locked gates/from high viewpoints/around corners and into later rooms. Backtracking through cleared rooms works; trigger jitter does not activate twice. Final goal remains locked until all ten rooms cleared.
- **Pickup tests:** safe random positions, 0–2 per room, all three types exercised, collect once, no wall/locked-room collection, heal not wasted at full HP, durations/multipliers correct and refreshed not stacked. New run clears buffs and spawns a new layout; seeded tests reproducible.
- **HUD tests:** PC-only controls never appear in VR; VR health visible and comfortable in both eyes; PC HP tracks same health; bars/numbers face each camera correctly, remain occluded by geometry, and do not steal input. Pool caps and cleanup verified under rapid multi-target damage.
- **Full-run tests:** traverse and clear all ten rooms, encounter both enemies, collect pickups, reach goal and win. Die in room 1 and room 9; verify manual restart returns to room 1 with all ten rooms reset and no old monsters/buffs/listeners. Repeat defeat/restart and victory/restart multiple times.
- **Performance/comfort:** bound active enemies and pools, cache references and query buffers, avoid per-frame allocations and whole-scene searches. Profile expanded scene and shadow/light counts on target VR device; reduce unnecessary distant-room rendering/decorative cost without removing requested themes. No full-scene runtime rebakes per spawn.
- **Verification report:** list editor-tested results versus actual device-tested results. Do not claim headset comfort, motion accuracy or successful VR builds without device evidence.

## Original Extension Scope Boundaries
The original ten-room extension excluded networking, PC health/combat body, new tracking hardware, inventory/grab weapon systems, enemy ranged spells, bosses, permanent upgrades, procedural dungeon geometry, puzzles, swimming, traps, art purchases, TMP migration, and vendor/package source modifications. The revision below explicitly adds traps and cursor placement; all other exclusions and existing gameplay safeguards remain in effect.

---

# Project Overview
## Revision: Cursor placement, hidden traps, headset-free testing, and consistent room styling
- Game Title: Existing `comp590-final`; unchanged.
- High-Level Concept: Expand the existing ten-room asymmetric dungeon with tactical mouse placement for the PC director, single-use hidden floor traps, and a consistent decorated keep style in every room. Fix empty button captions and provide an explicit editor test target so enemy pursuit, traps, and pickups can be exercised without a headset.
- Players: Local PC director plus VR adventurer versus AI; no networking or second player health system.
- Inspiration / Reference Games: None specified; preserve the existing fantasy dungeon concept.
- Tone / Art Direction: Existing low-poly brick keep, carved pillars, torch flames, and iron gate frames, overlaid with each room's existing unique thematic props.
- Target Platform: Preserve StandaloneOSX editor target and existing VR configuration. Do not change device/platform settings; missing AndroidPlayer support remains separate.
- Screen Orientation / Resolution: Existing 1920×1080 PC reference layout, responsive camera-space uGUI, stereo VR presentation.
- Render Pipeline: Verified URP, Unity 6000.6.7f1. Existing Input System 1.20.1; Project Settings `activeInputHandler=2` (Both).

## Confirmed revision decisions
These decisions supersede the completed game's automatic later-room waves, active-room reinforcement policy, two-extra budgets and six-enemy global limit.
- **Select then click floor:** Chest, Beholder, or Trap selects a tool; left-click attempts placement, right-click/Escape cancels.
- **Room 1:** exactly three guaranteed starting enemies. Its exit opens only after **both** the initial **30-second grace period** has elapsed **and** all three enemies are defeated. The countdown starts when the first encounter/run starts, not when the enemies die, and resets on full-run restart.
- **PC preparation only:** place enemies and traps in **unvisited future rooms**, never the occupied/active room or an already-cleared room. Entry seals that room's placement roster permanently for that run; leaving/backtracking does not reopen its budget.
- **Rooms 2–10:** no automatic enemy waves. PC prepares each room with up to **three enemies and three traps**, independently counted. The three guaranteed room-1 enemies occupy its entire enemy budget; PC cannot place there at run start.
- Limits count total successful placements per room per run, not remaining living/armed objects; death/activation never refunds slots. Enemy placement has a shared **8-second cooldown** and trap placement an independent shared **8-second cooldown**, both spanning room switches and charging only successful commits.
- **Single-use traps:** 15 damage once, consumed afterward, invisible before activation to VR but marked for PC. Prepared traps arm for gameplay only when their owning room encounter activates, after the placement arming delay. Clearing a room removes its remaining traps.
- **Empty future room:** clears on entry because no enemies remain; trap-only rooms therefore clear/remove their traps immediately on entry. The PC must add at least one enemy if they want an active encounter in which traps can trigger. This consequence is shown in preparation UI rather than introducing automatic enemies or letting traps block exits.
- **Editor test target:** explicit editor-only simulation target, movable with Scene View transform handles, used consistently for enemy pursuit/attacks, traps, pickups, progression, and player health testing. It does not manufacture real headset or controller tracking.
- Preserve permanent room-clear rules after activation, sword/shield combat, health/pickups, real tracking-loss safety and full-run restart.
- Repeat the first room's brickwork, pillar rhythm, base/crown trim, torches and gate/door styling in rooms 2–10, retaining their unique props and the existing starting room.
- Trap dimensions, exclusions and lighting numbers below are inspector-tunable initial defaults, not fixed user requirements.

# Game Mechanics
## Core Gameplay Loop
Room 1 begins with three guaranteed monsters while the PC uses the first 30 seconds to prepare future rooms. Defeating those monsters early does not release its exit before the countdown finishes; taking longer than 30 seconds does not release the exit while monsters remain. Afterward, the VR adventurer enters each future room's PC-prepared roster; entry activates its enemies/traps and forbids additional placement there. Defeat all its living enemies to clear it and continue. Empty rooms clear immediately on entry. The PC chooses a placement tool, inspects an unvisited room from its existing scrying viewpoints, previews a position under the mouse and commits only valid placements. Explicit safe entry and pickup zones prevent cheap unavoidable damage (MDA), while precise mouse preparation increases PC planning agency (SDT).

### Cursor enemy placement
- Clicking Chest/Beholder selects the tool; it no longer immediately creates an enemy at an authored socket.
- Raycast from the explicitly assigned PC scrying camera through the current pointer position. Require the pointer to be inside that camera's pixel rectangle and outside interactive UI.
- Use an explicit placement-surface marker on genuine room floor colliders. Walls, ceilings, props, monsters, UI, decorative water and door leaves are not placement surfaces. Respect the first solid obstacle hit; do not raycast past foreground geometry to an unseen floor.
- Surface marker identifies owning room; require it to be the observed **unvisited future room**, with an unsealed roster. Reject the active/occupied room, visited/cleared rooms, corridors, goal alcove, paused/finished runs, occupied positions and positions within the existing 3 m player safety radius. Check both canonical encounter state and actual gameplay-target occupancy so an out-of-order test-target move cannot permit placement under the player.
- Sample the correct agent-type NavMesh using a small tolerance around the exact hit. Reject samples drifting into another room, onto another elevation, through a wall, or too far from the cursor. Require a usable route within that prepared room (to a safe interior goal, not through a locked door to the current player) and appropriate ground/flying-body clearance.
- Ground enemy is placed at validated floor position; flying wrapper positions its hover body above that same point. Prepared enemies remain dormant and not damageable until their owning room activates; they do not chase the VR player through closed rooms, attack, or affect the current room's living count. Their models are visible to PC scrying for planning.
- Store prepared enemies by room, separate from the active encounter's living-health set. On entry, seal the roster and activate exactly those enemies; only active-room deaths may clear that room. Keep authored sockets solely for the three guaranteed room-1 enemies, with safe retries that never grant premature clear if initialization is incomplete. No later-room automatic spawns.
- Enforce three successful enemy placements per room including guaranteed room-1 enemies; no death refund and no six-enemy global cap. Up to 27 dormant future enemies plus the first room's three can exist. Bound active AI to the current room and avoid allocating health indicators for every prepared room at once.
- Commit budget/cooldown only after a valid placement succeeds; invalid mouse clicks change neither. Revalidate room occupancy/roster state at click time even if the previous frame's preview was valid.
- Selection and valid/invalid previews are PC-only and non-raycastable. Room/viewpoint switches recompute preview from the current camera; changing rooms or ending/restarting a run cancels pending placement. Suppress the button-selection click from also placing an object behind the UI.

### Trap placement and damage
- Trap budget: **three total placements per room per run**, independent of the three-enemy limit. Triggering/consuming a trap does not refund its budget. Shared trap-placement cooldown is 8 seconds, independent of enemy placement cooldown; it advances only on successful placement and cannot be bypassed by changing rooms.
- Only the currently observed **unvisited future room** with an unsealed roster can receive traps. The player-occupied/active room, all visited/cleared rooms, corridors, entrances, final-goal alcove and defeated/won/restarting runs reject them. Player entry seals both enemy and trap rosters; leaving does not permit more preparation there.
- Suggested footprint: 0.65 m radius. Validate the complete footprint, not only its center, against floor bounds, wall/prop overlap, existing traps and exclusion volumes.
- Author entrance/exit safe volumes around both portal thresholds and their approach lanes: approximately 4 m doorway width plus lateral margin, and 3 m depth into the room. Expand by trap radius when checking overlap. Include the starting adventurer spawn area as an additional safe volume.
- Reject placements within approximately 1.5 m of live pickups, expanded by trap footprint. Protect all authored pickup sockets as well so preparation cannot cover a pickup location or exploit an absent/consumed pickup. Use planar comparisons projected onto validated floor height, rather than measuring to the bobbing pickup center in 3D.
- Reject placement on or near the current gameplay target (initial 2 m safety clearance), including just in front of the feet. A trap requires approximately 1 second after placement and an active owning encounter before it can trigger; a prepared room never damages the player before entry. Revalidate exclusions and room occupancy on commit.
- Use a renderer-free logical trap with an analytic floor footprint or trigger adapter verified against the existing Meta player controller. Resolve the player's canonical gameplay feet; do not rely on unrelated SDK hand colliders invoking `OnTriggerEnter`.
- One damage application per trap: mark consumed before notifying health/feedback to prevent duplicate events, then remove the logical trap and its PC marker. Require the player in the same room, alive, in active play, sufficiently close vertically to the floor, and walking/standing in its footprint.
- Avoid sweeping teleport/recenter/restart discontinuities through every crossed trap. Normal movement can use previous/current feet sampling to catch steps across the footprint; entering/landing inside an armed trap may trigger it, but crossing its footprint only in a teleport path must not.
- Environmental trap damage bypasses directional sword/shield interception, but respects the existing temporary protection multiplier. Add a dedicated environmental-damage entry point rather than abusing `ReceiveAttack` with an artificial attack direction.
- After activation, brief damage feedback is permitted for both players, but no advance VR marker, renderer, glow, shadow, debug collider or world health indicator reveals the trap. PC-only markers remain visible to the director for preparation; they do not contribute navigation geometry or block mouse placement.
- Traps never count as living enemies and never hold exits shut. Clear a room removes its remaining traps; full restart clears traps, markers, budgets, cooldown and movement history. Use explicit room-cleared events or equivalent cached state handling.

### Headset-free test target and tracking safety
- Verified cause of stationary enemies: `MonsterBrain.Update()` stops the agent when `!_target.Playing || !_target.HeadValid`. `VRCombatRig.HeadValid` reads `VRAvatarDriver.HeadTracked`, which checks the actual XR head device. This is deliberate production tracking-loss safety, not evidence that navigation is unconfigured.
- Separate **real headset validity** from **gameplay target availability**. Keep real HeadValid and valid tracked hands mandatory for sword/shield pose following and slash detection.
- Add a player-target snapshot contract (validity, source, feet, torso/hurt point and discontinuity/reset state) used by AI, environmental damage, pickups, progression and placement clearance. Real tracked target takes precedence; do not let an active editor helper override an attached tracked headset.
- Add a project-owned editor simulation helper with a serialized target transform and explicit enable control. Show a visible PC-only debug target and `EDITOR TEST TARGET` status, or `WAITING FOR HEADSET` when neither source is available.
- Move the test target in Play Mode using Scene View transform handles/Inspector; no new A/D or Q/E keyboard bindings that conflict with PC scrying. Editor controls register/unregister the test source and clean up on disable, Play Mode exit and domain reload. Test-only visual components are stripped or inactive in builds.
- Gameplay simulation may apply enemy/trap damage to the existing VR-player Health and collect pickups; it must not pretend controllers are present, move the real headset, write avatar bones, or enable weapon damage from fake hand poses.
- When real tracking becomes available or is lost, switch sources explicitly and reset movement/sword/trap histories to avoid false hits or damage sweeps. Runtime builds preserve pause-on-tracking-loss behavior.
- Restart resets the editor target to the starting-room test pose as well as using the existing locomotor for real VR restart. Do not leave a test target in room 10 after the full run resets.

## Controls and Input Methods
- Preserve Both input backend settings, existing InputSystemUIInputModule and existing PC A/D viewpoints and Q/E rooms.
- New PC placement uses event-driven InputActions for point, primary click, cancel click and Escape, with lifecycle enable/disable/disposal. No new legacy polling or duplicate PlayerInput/EventSystem.
- Use `EventSystem.IsPointerOverGameObject` or an explicit UI raycast at input-consumption time; defer input callbacks where necessary so UI input processing is current. Handle no mouse, focus loss, camera-rect edges, UI clicks and cancellation consistently.
- Main buttons: `[Chest] [Beholder] [Trap]`; restart: `[Restart Run]`. Tool selection is highlighted and the instruction `Click floor to place • Right-click/Esc cancel` appears when active.

# UI
Keep existing uGUI and the already assigned LegacyRuntime font; no TMP migration or font package installation.

```
PC preparation panel
HP [===================] 100/100
Player: Room 1 • Observed: Room 3 • Target: EDITOR TEST / VR / WAITING
Room 1 exit: grace 18.4s • Starting enemies remaining: 2/3
Observed room: PREPARABLE / OCCUPIED-SEALED / CLEARED
Enemies placed: 2/3 • Enemy placement cooldown: 6.4s
Traps placed: 1/3 • Trap placement cooldown: Ready
[Chest] [Beholder] [Trap]              [Restart Run, on defeat/win]
Selected: Trap • Invalid: entrance safe zone
Click floor to place • Right-click/Esc cancel
```
- Display total slots spent, not just living/armed counts. Warn on a trap-only prepared room: `No enemies: room clears on entry and unused traps are removed`.
- During room 1, VR sees both remaining enemies and remaining grace time. If only one condition is satisfied, state the other explicitly rather than showing EXIT OPEN prematurely.
- Fix actual empty `.text` values on existing Chest, Beholder and Restart Label children. Verified fonts, colors, active state and nonzero label dimensions are already correct, so do not rebuild the hierarchy as a speculative layout fix.
- Use short labels that fit the current 32-pixel label height; explicitly set labels both in scene authoring and through the reusable UI configuration path. Test enabled, selected and disabled states.
- Rewire old immediate-spawn listeners rather than stacking new callbacks. CombatPresentation no longer calls `SpawnChest/SpawnBeholder` directly for manual button presses; those select tools through the placement controller.
- Add Trap button and status lines by minimally extending the existing panel and adjusting child layout. Preserve existing scrying UI and camera isolation; noninteractive label/preview graphics have raycastTarget=false.
- PC-only preview: footprint/ring colored green for valid and red for invalid; include reason text so legality is not conveyed by color alone. Trap markers and debug target are excluded from every VR eye camera.
- VR retains health/buffs and combat indicators. No hidden-trap previews or markers appear in VR. Test status is explicit on PC without falsely claiming headset tracking.

# Key Asset & Context
## Verified implementation state
- `Assets/Scene.unity` contains all ten rooms, correctly assigned PC scrying camera, existing camera-isolated encounter panel, Meta VR rig and baked AI Navigation 2.0.16.
- `DungeonRunController` currently samples six safe sockets for both initial waves and PC extras. Refactor manual placement while preserving initial-wave socket behavior.
- `CombatPresentation.Awake()` wires buttons directly to immediate spawn methods. Existing Chest, Beholder and Restart Text children have empty strings; assigned LegacyRuntime font, size 19, opaque white color, active state and nonzero rects were verified.
- Existing `VRCombatRig.ReceiveAttack` requires HeadValid and runs shield interception, so it is not appropriate for raw floor-trap damage. Existing `Pickup.Update` also requires real HeadValid and will need consistent target adaptation for editor tests.
- First-room `Masonry`: 51 renderers, no colliders. Source pillars, torches and wall trim are also visual-only. Preserve existing structural colliders rather than giving every decorative brick a new collider.
- First-room `Gate`: 14 renderers, no colliders; includes stationary jambs/lintel plus opaque shadow, bars and crossbars that currently remain visually closed independently of the functional Locked exit. Separate frame from leaf visuals and tie leaf visibility to room-clear state, including the starting room.
- First-room base/crown trims are sized for the 24 m room. Later rooms are 18 m wide with 4 m portal openings; adapt spacing/lengths to these bounds rather than simply cloning the complete first room with overlapping walls/props.
- Lighting: 11 realtime, shadowless Point lights: nine later-room ambient lanterns (intensity 2.5, range 17) plus two starting-room torch lights (intensity 25, range 9). Ambient mode Skybox, intensity 1; no assigned LightingSettings asset. Do not introduce lightmap baking, APV or environment changes for this request.
- Read-only dependency inspection covered scene/scripts and reusable map prefabs; repeat dependency/impact analysis before approved edits, including new wrappers and navigation data. Vendor/package sources remain unchanged.

## Files to create
- `Assets/DMVRGame/PCPlayer/CursorPlacementController.cs`: tool selection, event-driven pointer actions, UI rejection, preview and commit/cancel handling.
- `Assets/DMVRGame/Dungeon/PlacementSurface.cs`: explicit room-owned floor classification.
- `Assets/DMVRGame/Dungeon/PlacementValidator.cs`: shared footprint, room, NavMesh, height, occupancy, player safety and reason codes; separate enemy/trap rules.
- `Assets/DMVRGame/Traps/FloorTrap.cs`, `TrapPlacementController.cs`, and a renderer-free FloorTrap prefab; PC-only marker/preview prefab(s) under a project-owned folder.
- `Assets/DMVRGame/Combat/PlayerTargetSnapshot.cs` and editor test-target integration, with editor helper under `Assets/DMVRGame/Tests/Editor/` or existing Editor convention. Use genuine automatically supplied compiler guards only if required; never add Unity symbols to Scripting Define Symbols.
- `Assets/DMVRGame/Dungeon/Editor/DungeonStyleAuthoring.cs`: idempotent in-place style retrofit, parameterized from room bounds; reusable style/gate wrapper prefabs if appropriate.

## Files/assets to modify
- `Assets/DMVRGame/Dungeon/DungeonRunController.cs`: future-room placement entry point, per-room prepared registries/slot counts, room-entry sealing/activation, three guaranteed room-1 enemies, and initial 30-second exit grace. Keep current living-health set isolated from prepared enemies, share health/spawn initialization, and add clear/reset notifications. Remove old later automatic waves, active-room reinforcements, two-extra counters and global six-enemy placement cap.
- `Assets/DMVRGame/Dungeon/DungeonRoom.cs`: unvisited/active/cleared and roster-sealed metadata, independent three-enemy/three-trap totals, portal safe volumes, style/gate visual linkage and clear event. Clearing only applies to activated encounters; prepared empty rooms cannot clear before entry.
- `Assets/DMVRGame/Combat/VRCombatRig.cs`: gameplay target snapshot access and environment-damage entry point, without weakening real weapon tracking checks.
- `Assets/DMVRGame/Combat/MonsterBrain.cs`: consume canonical gameplay target and report waiting/navigation state rather than treating the editor dummy as a real headset.
- `Assets/DMVRGame/Pickups/Pickup.cs`, `RandomPickupSpawner.cs`: target consistency and exposed/cached pickup/socket exclusion information.
- `Assets/DMVRGame/UI/Combat/CombatPresentation.cs`: selection callbacks, labels, target/placement/trap status, and PC-only preview/marker integration.
- `Assets/DMVRGame/Dungeon/Editor/DungeonAuthoring.cs`: keep new-room authoring consistent with retrofit style and meaningful button caption setup where applicable; do not rerun its duplicate-rejecting full Build on the existing scene.
- `Assets/Scene.unity`: add floor markers, cursor/trap/test-target references and safe zones; fix labels; style rooms 2–10; link all gate leaves to room state.
- `Assets/DMVRGame/Dungeon/Navigation/TenRoomDungeon.asset`: rebake after structural/style clearance verification if geometry contributing to navigation changes; gates open during bake, restored afterward.
- `Assets/DMVRGame/Dungeon/README.md`: new controls, trap legality, editor target workflow and actual validation results.
- Reuse `Assets/DMVRGame/Map/Prefabs/Wall Block.prefab`, `Stone Pillar.prefab`, `Wall Torch.prefab`, and existing URP map materials unchanged.

## Room-style retrofit
- Add a single named, project-owned `Keep Wall Details` group in each later room. Repeat staggered brick courses, base/crown trim and carved pillars along all room walls, skipping real door openings and keeping meshes clear of themed props and pickup lanes.
- Adapt the first room's pillar rhythm to each wall length instead of leaving only four corner pillars. Shared mesh/material references; no unnecessary dynamic scripts or colliders per brick.
- Repeat torch meshes/flames at similar wall intervals and portal flanks. Avoid duplicating an intensity-25 light on every torch: retain existing lanterns initially and add at most two shadowless local torch lights per later room (starting estimate intensity 5, range 6), tuning against screenshots and headset performance.
- Create stationary door frame and a separate iron leaf/bar assembly. Reuse first-room source detail with corrected pivots/offsets; attach leaf/shadow to the room's logical exit state. Hide only the opaque cube renderer when a styled leaf replaces its appearance; retain the canonical collider and carving obstacle.
- First room keeps its decorative frame but static bars/shadow must stop appearing closed when its exit is cleared. Do not remove a working collider or leave a decorative opaque plane across the open passage.
- Retrofit is idempotent: rerunning updates the existing named style group and does not duplicate pillars, torches, lights or gate leaves. Preserve room themes, safe sockets, viewpoints and goal.

## Selected approach and alternatives
- **Selected:** explicit marked floor surfaces and one shared validation/commit path, with separate trap accounting. More implementation work than a bare raycast, but precise legality previews and consistent previews/commits support fair tactical placement.
- **Alternative:** unrestricted raycast/nearest NavMesh spawn and physics-trigger-only traps. Faster initially, but risks snapping through walls, placing on props, empty/no mouse targets, or triggering on SDK hand colliders; not selected.
- **Selected testing:** explicit editor test target instead of globally changing HeadValid. More setup, but avoids manufacturing tracking and preserves real-device safety.
- **Selected styling:** parameterized retrofit using existing mesh/material sources, not a full room clone. Preserves room themes and correct dimensions/portals at the cost of authoring reusable details.

# Implementation Steps
1. **Preflight the existing completed game and capture baselines.**
   - Repeat dependencies/impact analysis for scene, affected scripts, source style assets and navigation data; verify input, cameras, EventSystem, labels and target references.
   - Inspect installed Input System action/UI timing APIs and actual floor/portal transforms; choose narrow validation masks and safe-zone coordinates.
   - Capture current PC UI, first-room style and one later room. Use EntityId-compatible image APIs when available; do not claim visual success from nonzero rectangles alone.
   - Dependency: approval of this revision.
2. **Fix empty captions in place.**
   - Set Chest, Beholder and Restart text explicitly; verify font, width/height and selected/disabled colors. Add a small authoring/configuration safeguard for future scene setup.
   - Do not replace the existing Canvas, fonts or EventSystem.
   - Dependency: Step 1.
3. **Add canonical gameplay targeting and editor-only test target.**
   - Implement target snapshot/source selection; keep real HeadValid/hand pose gates intact for weapons.
   - Adapt AI, player environmental/attack damage, pickups, placement safety and progression to the same valid gameplay target.
   - Add explicit editor enable/reset controls and a PC-only movable dummy. Reset histories and handle tracking arrival/loss and full restart safely.
   - Verify agents actually navigate toward the selected source, not a different camera or stale anchor.
   - Dependency: Step 1.
4. **Implement prepared-room encounter state and validated cursor placement.**
   - Mark room floors, add validator with useful reasons and matching agent-type clearance, expose position-specific placement restricted to observed unvisited future rooms.
   - Add InputActions, selection tools, PC preview, UI-click suppression and cancellation; replace old immediate-spawn listeners.
   - Create per-room dormant enemy registries and three-total slot accounting. Entry seals/activates that room's prepared roster; do not let dormant deaths or empty unvisited rooms clear the current encounter. Apply shared 8-second successful-placement cooldown across room switches.
   - Replace later-room automatic waves with prepared rosters. Spawn exactly three guaranteed enemies in room 1 via safe sockets and retries; gate its exit on elapsed 30 seconds AND zero living enemies. A cleared empty later-room encounter may open immediately on entry.
   - Preserve hard ordered progression, source precedence and full restart; restart refreshes all per-room budgets/rosters and the 30-second grace clock.
   - Dependency: Steps 2–3.
5. **Implement traps and protected preparation zones.**
   - Add portal/approach/start-area safe volumes and pickup/socket clearance rules using complete footprints.
   - Implement independent three-total placements per room, shared trap cooldown across room switches, 1-second arming plus owning-encounter activation, single-use environmental damage and PC-only markers.
   - Reject active/occupied and visited/sealed rooms; integrate room-clear/restart/defeat cleanup and discontinuity-safe foot sampling. Traps do not block navigation or progression; empty/trap-only later rooms clear/remove traps on entry with a clear PC warning.
   - Dependency: Steps 3–4.
6. **Retrofit keep-style wall details and functional door visuals.**
   - Create/update room-bound style groups, shared brick meshes, trim, pillar rhythm and torch meshes using unchanged sources. Preserve unique themes.
   - Separate static gate frame from dynamic leaf for all ten rooms, retaining canonical colliders/carving and avoiding duplicate closed shadow planes.
   - Respect existing lighting workflow; bound new shadowless light counts and tune only new lights unless existing-light adjustment is needed and approved.
   - Validate portal/ceiling/prop/pickup clearances; rebake navigation if contributing geometry changes, with gates open and data restored/saved.
   - Dependency: Steps 1 and 5 safe-zone data.
7. **Complete PC preparation/grace/test status presentation and lifecycle.**
   - Add Trap button, selected tool highlight, separate three-slot spent counters/cooldown labels, occupied/sealed/preparable room state, validity reason and editor target/waiting message. Expose room-1 countdown plus remaining-enemy condition to PC and VR.
   - Ensure previews, traps and test dummy appear only to PC; VR sees only triggered feedback. Avoid duplicate listeners and new input conflicts.
   - Bound paired enemy indicators to the observed/active rooms or otherwise budget enough capacity for the prepared campaign; do not silently lose labels when 27 future enemies plus pickups exceed the old 32-slot pool. Dormant enemies do not run pursuit/attack updates.
   - Reset selection, previews, all per-room budgets/rosters, traps, grace clock and test target on full restart; preserve full room progress/reset behavior.
   - Dependency: Steps 4–6.
8. **Verify and document the revision.**
   - Run the tests below in editor, plus headset checks where available. Record programmatic and perceived visual results separately; report blocked device/visual tests honestly.
   - Save scene, style/trap prefabs and navigation data. Update README and remove temporary test assets; confirm vendor/package sources, input settings and platform remain unchanged.
   - Dependency: Steps 1–7.

# Verification & Testing
- **Captions/UI:** all action buttons show meaningful labels in edit and Play Mode; selected and disabled states stay readable. No clipping or UI overlap at 1920×1080 and narrower aspect ratios; original viewpoint controls work.
- **Input:** selection button click never also places an object. Left-click valid floor places exactly once; UI, outside camera rect, wall/prop/ceiling, no mouse/focus and invalid floor clicks place nothing. Right-click/Escape cancels; view/room switches recompute/cancel safely. No duplicated listeners after restart/enable-disable.
- **Enemy preparation:** position is under the cursor within the agreed tolerance; no snap across wall/room/elevation. Ground and hover clearance valid; only observed unvisited future rooms accept placements. Third total enemy permitted, fourth rejected; enemy death never refunds a slot. Shared 8-second cooldown spans room switches; invalid placements consume nothing. Room entry seals its roster; backtracking does not re-enable it. Dormant enemies cannot chase, attack, take damage or clear another room.
- **Room 1 grace/roster:** exactly three guaranteed starting enemies register before clear evaluation. Kill them before 30 seconds: exit remains locked until the countdown ends. Let 30 seconds elapse with enemies alive: exit remains locked until all die. Initialization failure/retry never grants premature clear. No PC placement in the occupied first room. Full restart restores three enemies and the complete 30-second countdown.
- **Later-room roster:** no automatic enemies on entry; activate precisely the prepared 0–3 enemies and permitted traps, only when its turn arrives. Empty/trap-only rooms clear/remove traps on entry, never during preparation. Only active-room living enemies determine its exit condition. Prepare all nine rooms to capacity without the old global cap or lost indicators.
- **Trap legality/budget:** test footprint just inside/outside each safe-zone boundary, both portal approaches, starting spawn, each pickup/socket, occupied/overlapping positions, corridor/goal/cleared room and player proximity. Third total trap permitted, fourth rejected; activation never refunds a slot. Reject occupied/active or visited/sealed rooms and accept only observed unvisited future rooms. Preview and commit return the same reasons; entry-race clicks cannot add to a sealed roster.
- **Trap damage:** normal walking/stepping triggers once, idle overlap after triggering does not repeat, arming cannot hit on creation, same-frame double checks stay single-use. Test floor-height mismatch, room mismatch, tracking loss, jumping and teleport/recenter/restart discontinuities; do not sweep teleport paths through traps. Protection halves damage; directional shield cannot block floor damage. No damage after defeat/win.
- **Visibility:** every VR eye camera excludes PC trap markers/previews/test dummy; logical trap has no renderer/shadow or leaking world label before activation. PC markers remain readable and do not block pointer rays; activation feedback appears once.
- **No-headset testing:** with helper disabled, AI waits with an explicit reason. With helper enabled, both enemy types pursue the movable dummy, attack reduces the existing player health, traps/pickups use the same target and room progression remains ordered. No fake sword/hand tracking. Disable helper or build the game: no editor-source bypass. Real tracking takes precedence and transitions reset histories.
- **Navigation:** verify each agent enabled/on correct NavMesh, destination valid and path complete before diagnosing speed. Recheck all nine open corridor connections after gate carving settles. Monsters cannot pass through props/walls or leave their encounter rooms.
- **Styling:** later rooms have brick courses, base/crown trim, comparable pillar rhythm, torches and gate frames while retaining themes. No duplicate details on rerun, geometry overlap, blocked portal, closed visual leaf after clear, obscured pickup or view clipped by a wall.
- **Lighting/performance:** compare new rooms with the first-room style in PC/VR views; limit new realtime light/shadow counts and shared material/mesh usage. Inspect profiler/frame pacing on the actual headset before claiming performance validation. No bake or unrelated environment change.
- **Regression/full run:** prepare future rooms under both three-slot limits and cooldowns while fighting/waiting in room 1; clear its three enemies and 30-second grace, then traverse all prepared/empty rooms in order. Verify goal, defeat/restart and victory/restart. Reset removes all prepared/active enemies, traps/markers/previews, refreshes pickups/health and three guaranteed starting enemies, resets the 30-second clock and target to room 1, and preserves existing avatar/locomotion and gate enforcement.

## Revision Scope Boundaries
This revision supersedes earlier fixed-socket manual spawning, active-room reinforcements, automatic later-room waves, two-extra budgets, six-enemy global placement cap and the no-traps exclusion. It adds future-room preparation with independent three-enemy/three-trap total limits and a room-1 exit gated by three enemies plus 30 seconds. No networking, vendor/package source edits, new input backend, TMP migration, body/controller tracking fabrication, permanent tracking-validity bypass, extra movement controller for real VR, placement in occupied/visited rooms, new light-baking workflow, purchases, bosses or unrelated mechanics. Ordered room clearing, existing combat/pickups, successful-placement cooldowns and full-run reset safety remain preserved.

---

# Project Overview
## Extension: PC realtime poison circle and rolling boulder
- Game Title: Existing `comp590-final`; unchanged.
- High-Level Concept: Give the PC dungeon director two active attacks against the VR adventurer during a live room encounter: a temporary poison area and a dodgeable boulder rolling from the far exit side toward the entrance. Keep existing enemy/trap preparation separate from realtime attacks.
- Players: Existing local PC director and VR human adventurer versus AI; no networking or second health system.
- Inspiration / Reference Games: None supplied; preserve current asymmetric fantasy dungeon gameplay.
- Tone / Art Direction: Existing low-poly fantasy; readable green poison floor effect and a faceted stone boulder, with visible warnings for both players.
- Target Platform: Preserve StandaloneOSX and current VR integration. Actual headset validation remains separate.
- Screen Orientation / Resolution: Existing landscape PC presentation and stereo VR; do not change project resolution.
- Render Pipeline: Existing URP, Unity 6000.6.7f1.

## Confirmed decisions and precedence
- User selected **click-to-aim**: choose Poison or Boulder, then click the active room floor.
- User selected **exit toward entrance** boulder travel. The click selects the lateral lane, not the launch depth or camera-relative direction.
- This extension permits these two live attacks in the occupied active uncleared room only. It does NOT relax future-room rules for existing hidden traps or enemy preparation.
- Preserve actual current scripts if they differ from historical sections above. Verified current room 1 clears after its grace timer; later rooms require at least one defeated enemy and zero living enemies. Do not restore earlier starting-wave/empty-room rules as part of this feature.
- Preserve the already implemented beholder ranged projectiles and existing combat, pickup and reset behavior.

# Game Mechanics
## Core Gameplay Loop
1. PC observes the adventurer's active room and selects Poison or Boulder.
2. Hovering the floor previews the poison footprint or the complete boulder lane, with a reason when invalid.
3. A valid click commits one attack and starts that attack's cooldown. Both PC and VR see a brief warning before damage becomes possible.
4. VR escapes the poison circle or dodges the rolling boulder while continuing the encounter. The PC waits for cooldowns or switches to preparation tools.
5. Room clear, room change, run finish, restart or controller disable immediately cancels the affected live attacks. These effects never count as monsters or hold exits closed.

### Tunable starting balance (not fixed user requirements)
| Attack | Initial settings | Behavior |
|---|---|---|
| Poison | Radius 1.5 m; warning 0.8 s; damaging lifetime 6 s; 4 damage every 0.5 s; cooldown 10 s | 8 HP/s while grounded inside the circle; no lingering poison after leaving |
| Boulder | Radius 0.65 m; warning 1 s; speed 4 m/s; 20 impact damage; cooldown 12 s | Fixed straight lane from exit side to entrance side; one player hit per boulder |
- Separate global cooldowns span camera/room switches and charge only a successful commit, not selection or invalid clicks. Do not spend enemy/trap slots.
- Limit to one active poison and one active boulder, including warnings. Reject another of the same type while it exists; no poison stacking or per-frame boulder damage.
- Environmental damage bypasses the directional shield and uses existing `ReceiveEnvironmentalDamage`, so protection buffs still reduce damage. No forced headset movement or knockback.
- Allow poison aimed at the player's current floor position: the warning is its dodge window. Do not reuse enemy/trap near-player exclusion rules that would prevent an aimed attack.
- Cast only while run is Playing, selected room equals ActiveRoomIndex, room is visited and uncleared, player is alive, and a valid gameplay target is currently inside that room. Reject future rooms, backtracked rooms, corridors and finished runs.

### Poison mechanics
- Validate the full circular footprint against owning room floor and solid obstruction boundaries; reject clipping walls, unsupported floor or protected doorway approach volumes. Do not silently snap to a distant NavMesh point.
- Warning ring/fill visible to both players; transition to a green translucent floor patch with low-cost mist or particles. Keep the floor readable; no full-screen shader, new lighting or postprocessing dependency.
- Use canonical snapshot Feet, Grounded and vertical floor tolerance, plus a same-room check. No SDK hand-trigger damage.
- Tick at fixed game-time intervals while inside. Leaving, tracking loss, airborne state or teleport discontinuity resets eligibility/tick history; returning does not apply banked damage. First tick occurs after a full interval, not on creation.
- Handle frame hitches with a bounded tick policy: at most one tick per update, schedule the next from current game time, and never replay missed ticks after tracking loss or pause. Mark/update tick state before damage callbacks because lethal damage may end the run immediately.
- Never sweep the teleport path through poison; only the current/landing position may become eligible.

### Boulder mechanics and movement approach
- **Selected implementation:** deterministic scripted translation plus visual rotation and swept collision. Predictable straight travel and analytic player hits match the canonical tracked target; no new physics player body or NavMesh rebake. Costs explicit sweep/collision logic.
- **Alternative:** dynamic Rigidbody rolling with continuous collision detection. Gives physical bumps and natural slope behavior, but floor/prop collisions can derail the requested lane, yield nondeterministic damage, or require additional SDK body-collider integration. Not selected for this fixed-room traversal attack.
- Author explicit entrance/exit travel anchors per room, derived from verified geometry and room order, so direction never depends on the PC camera. Current rooms progress along +Z; exit-to-entrance is -Z. Confirm first/final room anchors explicitly.
- Project the clicked floor point onto the lateral axis of those anchors. Start/end inside room bounds with radius/skin margins. Boulder centre stays at floor height + radius + small clearance; the click does not start a boulder next to the player.
- Preview the complete lane and arrow on PC; show the warning lane/spawn indicator in VR too after committing.
- Validate radius clearance and continuous supported floor along the lane, excluding genuine floor surfaces from obstacle checks while retaining walls/solid props. Reject blocked lanes with a readable reason rather than rolling through scenery or into locked gates.
- Rotate the visual around the rolling axis by travelled distance/radius; keep the faceted mesh aligned with its collision radius.
- During travel sweep the boulder volume from previous to next position. Clip at the first solid wall/prop, then compare against a small canonical player hurt volume so low frame rates cannot tunnel through the adventurer or hit through walls.
- Use only current player position after discontinuities; do not connect old/new player positions across teleport/recenter. Require same room and valid tracking. No physical rig pushing.
- Mark player-hit state before calling environmental damage. Continue visual travel after the single hit, but never damage again; terminate on obstacle, endpoint, timeout, room/run invalidation or reset.

## Controls and Input Methods
- Verified project activeInputHandler=2 (Both). `CursorPlacementController` already uses event-driven InputActions for mouse position, left click and right-click/Escape cancellation; extend this single owner rather than add conflicting actions or legacy polling.
- `[Poison]` / `[Boulder]` select new tools. Left-click valid floor commits; right-click/Escape cancels. Preserve Chest/Beholder/Trap behavior and existing Q/E room and A/D viewpoint controls.
- Preserve UI raycast rejection, camera pixel-rect checks, same-frame selection suppression, focus-loss cancellation and room-selection cancellation. Revalidate at commit time, including room clear/death races.

# UI
Preserve existing camera-isolated uGUI, Text/LegacyRuntime font and EventSystem. No TMP migration or UI framework change.
```
[Chest] [Beholder] [Trap]       (existing preparation)
[Poison] [Boulder]             (new realtime attacks)
Live attacks: active room only
Poison: Ready / 7.2s    Boulder: Ready / 9.1s
Selected: Boulder — click floor to choose lane
Right-click / Esc cancels
```
- Keep action captions readable; use a second row rather than squeezing five buttons into the existing three-button footprint. Inspect panel bounds before resizing status text or controls.
- Buttons show readiness/disabled reason when viewing another room, no valid player target, room cleared or run finished. Selected tool remains highlighted; status updates when an effect or cooldown ends.
- Cursor preview is PC-only and non-raycastable. Committed telegraphs and damaging visuals must be visible in both VR eyes and PC camera, on appropriate existing world layers rather than the PC marker layer 11.
- Poison warning and boulder lane use shape/direction cues and short labels in addition to color. Keep existing HP, trap/enemy counters, restart and scrying controls unobstructed.

# Key Asset & Context
## Verified current architecture
- `Assets/Scene.unity`: ten axis-aligned rooms from Z=2 to Z=200; first room 24x18 m, remaining rooms 18x18 m, floor near Y=0. Forward outgoing corridors are +Z. Existing `Dungeon Campaign` holds run/presentation; `PC Cursor and Traps` holds enabled placement controller.
- `PCPlayer/CursorPlacementController.cs`: owns marked floor lookup, mouse InputActions, PC preview, UI suppression, validation and commit. Current Tool enum None/Chest/Beholder/Trap.
- `Traps/TrapPlacementController.cs` / `FloorTrap.cs`: future-room placement and single-use hidden environmental damage; keep unchanged unless minimal shared helper extraction is justified.
- `Combat/VRCombatRig.cs`: `GameplayTarget` currently uses real `HeadValid`; exposes Feet/Hurt/Grounded/Discontinuous/Revision. `ReceiveEnvironmentalDamage(float, Vector3)` validates live target and applies protection. No functioning editor simulation source appears in the current snapshot getter; do not assume one exists or add a permanent tracking bypass.
- `Dungeon/DungeonRoom.cs`: RoomBounds, CorridorBounds, WhenCleared and metadata. Add explicit boulder path anchors rather than infer direction from viewpoint transforms.
- `Dungeon/PlacementValidator.cs`: enemy/trap validator has fixed 0.65 m radius and 2/3 m player exclusions; unsuitable as-is for live attacks. Use separate realtime validation instead of weakening existing trap/enemy rules.
- `UI/Combat/CombatPresentation.cs`: current uGUI button callbacks and periodic status text; extend this presentation path and preserve listener cleanup.
- Read-only AssetDatabase dependency inspection confirms Scene.unity directly references the affected controllers, floor markers and combat systems. Script assets have no asset-level dependencies; inspect code callers and all scene/prefab references during approved preflight as well.

## Proposed additions
Under `Assets/DMVRGame/PCPlayer/Attacks/`:
- `RealtimeAttackController.cs`: validation/commit authority, independent cooldowns, active-effect tracking, cleanup and UI-facing status; public APIs such as `ValidatePoison`, `TryCastPoison`, `ValidateBoulder`, `TryCastBoulder` with explicit room index, point, resolved geometry and reason.
- `PoisonCircleAttack.cs`: warning, lifetime, bounded damage ticks and target eligibility.
- `RollingBoulderAttack.cs`: warning, deterministic roll, collision sweep and once-only impact.
- `RealtimeAttackValidator.cs`: live-room eligibility, footprint/support tests and lane clearance; share only geometry utilities that do not alter preparation legality.
- `Prefabs/PoisonCircle.prefab`, `Prefabs/RollingBoulder.prefab`; project-owned green translucent/unlit and stone URP materials. Use simple reusable primitive/procedural visuals; no asset purchases or generation-service dependency.

## Existing files to modify
- `PCPlayer/CursorPlacementController.cs`: Poison/Boulder tools and shared floor-ray path dispatch; ring/lane preview, new selection entry points and commit calls.
- `UI/Combat/CombatPresentation.cs`: attack controller/buttons, cooldown/availability labels, selected state and symmetric event cleanup.
- `Dungeon/DungeonRoom.cs`: explicit boulder entrance/exit references or equivalent authored travel data.
- `Assets/Scene.unity`: attack controller, prefab references, all ten room path anchors, two buttons and minimal panel layout changes.
- Relevant existing project-owned dungeon/UI editor authoring code: only keep reusable scene setup consistent; do not rerun full scene rebuild or change room themes/navigation.
- `Dungeon/README.md`: controls, direction, balance fields, lifetime and test limitations.
- Existing plan file refined in place; no new plan requested.

# Implementation Steps
1. **Preflight references and impacts.** Inspect actual scene/prefab dependencies and code callers before edits. Verify all button/controller references, PC/VR camera masks, floor marker bounds, solid collider layers, current health/buffs and reset ordering. Measure each room's entrance/exit and floor/prop clearance. Dependencies: approval of this extension.
2. **Create geometry/eligibility and lifecycle controller.** Add RealtimeAttackController/Validator with one validate/commit authority, two successful-cast cooldowns, one-active-per-type limits and BeforeResetRun cleanup. Subscribe to room clear, detect active-room/run invalidation and clean on disable. Keep preparation rules and progression unchanged. Dependencies: Step 1.
3. **Author boulder paths and reusable visuals.** Add two travel anchors per room and wire data on DungeonRoom. Create shared low-cost poison warning/active visuals and faceted boulder prefabs/materials; warnings visible to both players, previews PC-only. No colliders/nav obstacles on poison or UI. Dependencies: Steps 1–2.
4. **Implement poison warning and damage ticks.** Use current snapshot/ground/floor eligibility, delayed activation, fixed bounded tick schedule, protection-aware environmental damage, no stacked effects or banked ticks. Cancel on room/run lifecycle and handle damage callbacks safely. Dependencies: Steps 2–3.
5. **Implement deterministic boulder rolling.** Resolve lane from click and authored anchors, validate full supported path, show warning, advance at tuned speed, rotate by travelled distance, sweep solid obstacles and canonical player hurt volume in distance order. Apply damage once, finish at endpoint/obstacle/timeout and clean on invalidation. Dependencies: Steps 2–3.
6. **Extend existing PC input/preview owner.** Add Poison/Boulder tool enum/selectors and validator/commit dispatch without duplicating input listeners. Distinguish circle preview radius and directional lane; preserve UI/focus/cancel/room-change behavior. Revalidate on click and charge only successful casts. Dependencies: Steps 2–5.
7. **Wire new buttons and presentation.** Add second-row controls and ready/cooldown/reason states through CombatPresentation; preserve font, camera isolation and scrying/restart functionality. Update reusable authoring only where affected. Save prefabs/scene. Dependencies: Steps 3–6.
8. **Test, tune and document.** Run isolated multi-frame Play Mode tests with explicitly simulated canonical target setup where needed, never production tracking fabrication. Exercise input/UI and visually inspect PC and VR-camera output; device comfort needs real headset checks. Remove temporary harnesses, update README and report verified versus blocked tests. Dependencies: Steps 1–7.

# Verification & Testing
- **Eligibility/commits:** active uncleared observed room with live valid player accepts attacks; future/backtracked/cleared rooms, corridors, no tracking, dead player and non-Playing run reject. Invalid clicks never start cooldown. Race room clear/death with commit; no post-clear spawn.
- **Input/UI:** selecting a button does not cast behind UI; one valid click creates one attack. UI, wall, prop, ceiling and outside-camera clicks fail. Right-click/Escape/focus loss cancel. Q/E room and A/D viewpoints remain intact; cooldown cannot be bypassed by selection/view switching. Existing preparation retains its own budgets/rules.
- **Poison:** no damage in warning or immediately at creation; stationary valid grounded target loses 4 HP per 0.5 s after eligibility starts; leaving halts damage, returning waits a fresh interval. Outside radius, floor-height mismatch, airborne, wrong room and invalid tracking do not tick. Protection halves damage; shield does not block. Test radius edge, teleport landing versus swept path, frame hitch, expiry and lethal tick reentrancy.
- **Boulder:** all ten room paths point exit-to-entrance independent of PC viewpoint; clicked X/lateral lane respected. Reject unsupported/blocked paths and wall-adjacent lanes at radius margins. Visual rotation matches travel. Player impact is exactly 20 HP once (10 with protection); dodge and teleport avoid false swept-player hits; no tunneling at low FPS, no through-wall hit, no hand-collider damage or headset push. Stops at endpoint/first obstacle and never enters corridor or next room.
- **Cooldown/caps:** separate 10/12 s defaults charged once per valid commit; reject second active effect of same type, no stacking or frame damage spam, enemy/trap slots unchanged. Full restart resets both timers; room switching alone does not.
- **Lifecycle:** room clear/change, defeat, victory, restart and component disable remove warning/active visuals and prevent all further damage. Repeated enable/disable/restart has no duplicate listeners or orphan objects.
- **Presentation:** new captions fit panel at current resolution and narrower landscape; HP/status/restart/scrying controls remain unobstructed. PC preview only on PC; committed poison and lane/spawn warning visible in both eyes and PC with no magenta materials, floor z-fighting or excessive opaque mist.
- **Regression/performance:** beholder projectiles, sword/shield, pickup protection, trap preparation and current progression unchanged. Bound effects/queries, cache references, no per-frame whole-scene searches, runtime navigation rebake, package install or vendor changes. Actual headset comfort/performance is not claimed without device validation.

## Extension Scope Boundaries
Adds only two PC live-room attacks and their input/UI/visuals. Does not introduce networking, PC avatar/health, camera shake, knockback, dynamic dungeon physics, poison persistence after leaving, stacking, new player collision authority, package changes, real tracking bypasses or unrelated corrections to historical plan versus current game behavior.