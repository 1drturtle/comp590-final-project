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

## Scope Boundaries
No new character mesh, retopology, rig generation, animations, weapons/combat, networking, true tracked legs, body-tracking SDK installation or changes to Meta package source. Preserve locomotion as authority and let the avatar follow it.