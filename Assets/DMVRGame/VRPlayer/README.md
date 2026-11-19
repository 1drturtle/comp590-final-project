# Mercenary VR avatar

`Prefabs/MercenaryVRAvatar.prefab` wraps the Standout7 Mercenary Swordsman. The scene instance is under `OVRCameraRig/VR Player Model`. The driver controls the visible body; the existing Meta locomotor and collision capsule remain responsible for movement.

## Configuration and calibration

The scene assigns the headset, tracking origin, rig root, hand and controller sources, and camera references in the Inspector. When reusing the prefab in another scene, assign the corresponding rig sources and cameras.

The default standing eye height is 1.59 metres. Set it for the player before Play mode. With a tracked headset, stand neutrally on the floor and use the driver's **Calibrate From Current Standing Pose** context menu. Do not calibrate while crouching or jumping. **Reset Estimated Stance** replants the feet; teleports and large pose changes also trigger a reset. Recalibrate after recentering if tracking height changes.

Eye and grip offsets align the source model to the headset and controller poses. Controller and hand rotation offsets can be tuned independently. Check head alignment, wrist rotation and equipment grips on the target headset.

## Pose and visibility

The LateUpdate driver restores the baseline bone pose and applies inverse kinematics to the arms and legs. Head and hand poses follow available tracking; hips, crouching, feet and gait are estimates, not body tracking. Arm reach is limited by the model's bone lengths, and fingers remain in their neutral pose. Foot placement samples Default-layer floors and ignores the rig and triggers. Update the ground masks if floors use a different layer.

The avatar head, hair and eyebrows use the `VRAvatarHead` layer, which is excluded from the VR eye cameras while remaining visible to the PC camera. The body and arms remain visible in VR. SDK hand and controller renderers are hidden when the avatar and tracking are valid, and their prior state is restored on tracking loss or disable.

Device testing is still needed for alignment, recentering, tracking loss, clipping, comfort and performance. Editor poses alone do not validate real headset motion.
