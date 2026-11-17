# Mercenary VR avatar

`Prefabs/MercenaryVRAvatar.prefab` wraps the vendor Mercenary Swordsman without changing its mesh, Avatar or source prefab. The scene instance is under `OVRCameraRig/VR Player Model`.

## Calibration
- The driver uses a default **standing eye height of 1.59 metres**, not total height. Change Standing Eye Height before entering Play mode for seated users or a known different height.
- Once wearing the headset and standing neutrally on the ground, use the driver component context menu **Calibrate From Current Standing Pose**. Do not calibrate while crouched or jumping. Calibration requires a valid headset.
- **Reset Estimated Stance** replants feet. Teleports, large positional discontinuities and rig snap turns reset automatically. Recalibrate manually after recenter if the tracking height changes.
- Eye Offset is measured in source-avatar root axes, from head bone to visual eyes. The measured head bone is at Y=1.26, while eyebrows are at Y=1.60–1.63. The face-eye offset is therefore (0, 0.32, 0.16), placing the eyes just below the brows, not at the neck pivot. The measured sole Y is -0.1698878. Fine-tune in the headset.
- Each arm's Grip Offset maps the controller grip to the wrist (default 4 cm behind the grip). Controller Rotation Offset and Hand Rotation Offset are independent Euler corrections; these need a final device check. Wrist tracking uses Meta Hand.GetRootPose with connection and confidence checks; controllers use the existing controller-grip anchor, not pointer rays.

## Wiring
The scene overrides explicitly assign head, tracking origin, rig root, two controller sources, two hand sources and both hand anchors. Prefab assets contain only internal avatar references; for another scene, assign the equivalent existing rig sources and camera arrays.

`VRAvatarHead` (layer 10) is excluded from all three eye cameras and included by the PC camera. Head, Hair and Eyebrow are hidden in VR only, not globally. Body and arms remain visible. Meta hand/controller renderers are force-hidden only when both avatar arms and headset are valid; interaction/provider components are never disabled. The original renderer state is restored on tracking loss or component disable.

## Implementation and limitations
- Visual-only LateUpdate driver; the existing Meta locomotor and capsule remain the sole movement/collision authority.
- Existing humanoid bones are cached and baseline local poses restored before every solve. Arms and legs use length-preserving two-bone IK with reach limits and bend hints.
- Hips/spine, feet, crouching and gait are **estimates**, not body/leg tracking. Fingers stay neutral. Extreme reaches clamp at the avatar's arm length.
- Feet alternate steps and sample existing Default-layer floors; rays ignore the entire rig hierarchy and triggers. Change both Ground Mask fields if floors use another layer. Ray buffers are preallocated.
- Set standing height once; crouching changes the pose, never the avatar scale. No animation clips, new input bindings, additional movement controllers or body-tracking permissions are required.
- Meta can update anchors again before rendering. This driver intentionally has one LateUpdate writer, avoiding competing IK writes; actual headset latency and alignment should be checked on the target device.
- Headless/editor operation uses safe arm/rest poses and preserves SDK visuals. Headset comfort, wrist rotation, scarf/shoulder clipping, recentering and performance require device validation.
- The project currently reports missing AndroidPlayer platform support in Meta editor setup. No build platform or SDK settings were changed by this feature.
