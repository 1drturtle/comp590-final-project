using UnityEngine;

[DefaultExecutionOrder(10000)]
public class VRAvatarDriver : MonoBehaviour
{
    [Header("Existing VR Rig")]
    [SerializeField]
    private Transform _headTarget;

    [SerializeField]
    private Transform _trackingOrigin;

    [SerializeField]
    private Transform _rigRoot;

    [SerializeField]
    private Animator _animator;

    [Header("Calibration")]
    [Tooltip("Standing eye height in metres. Set before starting; crouching never changes scale.")]
    [SerializeField]
    private float _standingEyeHeight = 1.59f;

    [Tooltip("Head bone to visual eyes in avatar-root axes, at source scale 1.")]
    [SerializeField]
    private Vector3 _eyeOffset = new Vector3(0f, 0.32f, 0.16f);

    [SerializeField]
    private float _soleHeight = 0f;

    [Header("Body Estimation")]
    [SerializeField]
    private LayerMask _groundMask = 1;

    [SerializeField]
    private float _yawDeadZone = 35f;

    [SerializeField]
    private float _bodyTurnSpeed = 180f;

    [SerializeField]
    private float _teleportDistance = 0.8f;

    [SerializeField]
    private float _snapTurnAngle = 35f;

    [SerializeField]
    private float _minimumHipFraction = 0.45f;

    [System.Serializable]
    private class TrackedArm
    {
        [SerializeField]
        private Oculus.Interaction.Input.Hand _hand;

        [SerializeField]
        private Oculus.Interaction.Input.Controller _controller;

        [SerializeField]
        private Transform _anchor;

        [Tooltip("Controller grip to wrist, in controller-local metres.")]
        [SerializeField]
        private Vector3 _gripOffset = new Vector3(0f, 0f, -0.04f);

        [SerializeField]
        private Vector3 _controllerRotationOffset;

        [SerializeField]
        private Vector3 _handRotationOffset;
        private Transform _upper,
            _lower,
            _wrist;
        private Quaternion _wristCorrection;
        private Pose _lastPose;
        private float _lastValidTime = float.NegativeInfinity;
        private float _side;

        public void Initialize(Animator animator, Transform root, bool left)
        {
            _side = left ? -1f : 1f;
            _upper = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm
            );
            _lower = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm
            );
            _wrist = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand
            );
            if (_wrist == null)
                return;
            Vector3 fingerDirection = _wrist.position - _lower.position;
            var middle = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal
            );
            if (middle != null)
                fingerDirection = middle.position - _wrist.position;
            // A neutral grip points fingers forward with the palm facing inward.
            Quaternion wristFrame = Quaternion.LookRotation(fingerDirection.normalized, root.up);
            _wristCorrection = Quaternion.Inverse(wristFrame) * _wrist.rotation;
        }

        public bool Solve(Transform body, Pose headPose)
        {
            if (_upper == null || _lower == null || _wrist == null)
                return false;
            Pose pose = Pose.identity;
            bool valid = false;
            bool controller =
                _controller != null && _controller.IsConnected && _controller.TryGetPose(out pose);
            if (controller)
            {
                // Use the current anchor (also updated by the Meta rig), not its pointer/ray origin.
                if (_anchor != null)
                    pose = new Pose(_anchor.position, _anchor.rotation);
                pose.position += pose.rotation * _gripOffset;
                pose.rotation *= Quaternion.Euler(_controllerRotationOffset);
                valid = true;
            }
            else if (
                _hand != null
                && _hand.IsConnected
                && _hand.IsHighConfidence
                && _hand.GetRootPose(out pose)
            )
            {
                pose.rotation *= Quaternion.Euler(_handRotationOffset);
                valid = true;
            }
            if (valid)
            {
                _lastPose = pose;
                _lastValidTime = Time.unscaledTime;
            }
            float lostTime = Time.unscaledTime - _lastValidTime;
            Vector3 rest = body.position + body.rotation * new Vector3(_side * 0.22f, 0.8f, 0.08f);
            Quaternion restRotation = body.rotation * _wristCorrection;
            if (!valid)
            {
                float blend = Mathf.Clamp01((lostTime - 0.2f) / 0.3f);
                pose.position = Vector3.Lerp(_lastPose.position, rest, blend);
                pose.rotation = Quaternion.Slerp(
                    _lastPose.rotation,
                    restRotation * Quaternion.Inverse(_wristCorrection),
                    blend
                );
                if (float.IsInfinity(lostTime))
                    pose = new Pose(rest, body.rotation);
            }
            Vector3 hint =
                _upper.position + body.rotation * new Vector3(_side * 0.4f, -0.5f, -0.25f);
            TwoBoneIKSolver.Solve(
                _upper,
                _lower,
                _wrist,
                pose.position,
                hint,
                pose.rotation * _wristCorrection
            );
            return valid;
        }
    }

    [Header("Tracked Arms")]
    [SerializeField]
    private TrackedArm _leftArm = new TrackedArm();

    [SerializeField]
    private TrackedArm _rightArm = new TrackedArm();

    [SerializeField]
    private ProceduralFootPlacement _footPlacement;

    private Transform[] _bones;
    private Vector3[] _positions;
    private Quaternion[] _rotations;
    private Transform _hips,
        _spine,
        _head;
    private Quaternion _headCorrection;
    private Vector3 _eyeLocal,
        _hipLocal;
    private float _sourceEyeHeight,
        _scale,
        _yaw;
    private Vector3 _previousHead,
        _previousRig;
    private Quaternion _previousRigRotation;
    private bool _initialized,
        _needsReset = true;
    private bool _headTracked;
    private float _lastHeadTime = float.NegativeInfinity;
    private Pose _lastHeadPose;
    private readonly RaycastHit[] _groundHits = new RaycastHit[24];

    public bool HeadTracked => _headTracked;
    public bool HandsTracked { get; private set; }
    public float GroundHeight { get; private set; }
    public Vector3 BodyForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
    public Animator AvatarAnimator => _animator;

    private void Awake()
    {
        if (_animator == null || _animator.avatar == null || !_animator.avatar.isHuman)
        {
            Debug.LogError("VR avatar requires its existing humanoid Animator.", this);
            enabled = false;
            return;
        }
        _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
        _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
        _head = _animator.GetBoneTransform(HumanBodyBones.Head);
        if (_hips == null || _head == null)
        {
            enabled = false;
            return;
        }
        _bones = _animator.GetComponentsInChildren<Transform>(true);
        _positions = new Vector3[_bones.Length];
        _rotations = new Quaternion[_bones.Length];
        for (int i = 0; i < _bones.Length; i++)
        {
            _positions[i] = _bones[i].localPosition;
            _rotations[i] = _bones[i].localRotation;
        }
        _headCorrection = Quaternion.Inverse(transform.rotation) * _head.rotation;
        _eyeLocal = transform.InverseTransformPoint(_head.position) + _eyeOffset;
        _hipLocal = transform.InverseTransformPoint(_hips.position);
        _sourceEyeHeight = Mathf.Max(0.1f, _eyeLocal.y - _soleHeight);
        _scale = Mathf.Clamp(_standingEyeHeight / _sourceEyeHeight, 0.5f, 2f);
        _leftArm.Initialize(_animator, transform, true);
        _rightArm.Initialize(_animator, transform, false);
        if (_footPlacement != null)
        {
            _footPlacement.ExcludeRig(_rigRoot);
            _footPlacement.Initialize(_animator, _soleHeight);
        }
        transform.localScale = Vector3.one * _scale;
        _initialized = true;
    }

    private void OnEnable()
    {
        _needsReset = true;
    }

    private void OnDisable()
    {
        HandsTracked = false;
        _headTracked = false;
        RestorePose();
    }

    [ContextMenu("Calibrate From Current Standing Pose")]
    public void CalibrateStandingPose()
    {
        if (!_initialized || _headTarget == null || !IsHeadTrackingValid())
            return;
        float floor = SampleGround(_headTarget.position);
        _standingEyeHeight = Mathf.Clamp(_headTarget.position.y - floor, 0.8f, 2.2f);
        _scale = Mathf.Clamp(_standingEyeHeight / _sourceEyeHeight, 0.5f, 2f);
        transform.localScale = Vector3.one * _scale;
        _needsReset = true;
    }

    [ContextMenu("Reset Estimated Stance")]
    public void ResetStance()
    {
        _needsReset = true;
    }

    private bool IsHeadTrackingValid()
    {
        var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
        return device.isValid
            && (
                !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked)
                || tracked
            );
    }

    private float SampleGround(Vector3 point)
    {
        // Floor-level tracking origin follows existing locomotion, including room-scale motion.
        float reference = _trackingOrigin != null ? _trackingOrigin.position.y : 0f;
        if (
            global::OVRManager.instance != null
            && global::OVRManager.instance.trackingOriginType
                == global::OVRManager.TrackingOrigin.EyeLevel
        )
            reference -= _standingEyeHeight;
        int count = Physics.RaycastNonAlloc(
            new Vector3(point.x, reference + 0.5f, point.z),
            Vector3.down,
            _groundHits,
            4f,
            _groundMask,
            QueryTriggerInteraction.Ignore
        );
        float nearest = float.PositiveInfinity;
        float floor = reference;
        for (int i = 0; i < count; i++)
        {
            var hit = _groundHits[i];
            if (
                hit.collider == null
                || (_rigRoot != null && hit.collider.transform.IsChildOf(_rigRoot))
            )
                continue;
            if (Vector3.Angle(hit.normal, Vector3.up) > 45f || hit.distance >= nearest)
                continue;
            nearest = hit.distance;
            floor = hit.point.y;
        }
        return floor;
    }

    private void LateUpdate()
    {
        if (!_initialized || _headTarget == null || _rigRoot == null)
            return;
        _headTracked = IsHeadTrackingValid();
        if (_headTracked)
        {
            _lastHeadPose = new Pose(_headTarget.position, _headTarget.rotation);
            _lastHeadTime = Time.unscaledTime;
        }
        if (Time.unscaledTime - _lastHeadTime > 0.3f)
        {
            HandsTracked = false;
            Pose fallback = _lastHeadPose;
            if (float.IsNegativeInfinity(_lastHeadTime))
            {
                Vector3 position = _headTarget.position;
                // With no headset, FloorLevel anchors have local Y=0: that is the floor, not the eyes.
                float originY =
                    _trackingOrigin != null ? _trackingOrigin.position.y : SampleGround(position);
                bool eyeLevel =
                    global::OVRManager.instance != null
                    && global::OVRManager.instance.trackingOriginType
                        == global::OVRManager.TrackingOrigin.EyeLevel;
                position.y = originY + (eyeLevel ? 0f : _standingEyeHeight);
                fallback = new Pose(position, _headTarget.rotation);
            }
            ApplyPose(fallback, Time.deltaTime);
            return;
        }
        ApplyPose(_lastHeadPose, Time.deltaTime);
    }

    // Also allows deterministic pose validation without changing the real headset or locomotor.
    public void ApplyPose(Pose headPose, float deltaTime)
    {
        if (!_initialized)
            return;
        RestorePose();
        transform.localScale = Vector3.one * _scale;
        bool discontinuity =
            _needsReset
            || Vector3.Distance(headPose.position, _previousHead) > _teleportDistance
            || Vector3.Distance(_rigRoot != null ? _rigRoot.position : Vector3.zero, _previousRig)
                > _teleportDistance
            || (
                _rigRoot != null
                && Quaternion.Angle(_rigRoot.rotation, _previousRigRotation) > _snapTurnAngle
            );
        float headYaw = headPose.rotation.eulerAngles.y;
        if (discontinuity)
            _yaw = headYaw;
        float angle = Mathf.DeltaAngle(_yaw, headYaw);
        if (Mathf.Abs(angle) > _yawDeadZone)
            _yaw = Mathf.MoveTowardsAngle(
                _yaw,
                headYaw - Mathf.Sign(angle) * _yawDeadZone,
                _bodyTurnSpeed * deltaTime
            );
        Quaternion bodyRotation = Quaternion.Euler(0f, _yaw, 0f);
        GroundHeight = SampleGround(headPose.position);
        float eyeHeight = headPose.position.y - GroundHeight;
        float crouch = Mathf.Clamp(_standingEyeHeight - eyeHeight, 0f, _standingEyeHeight * 0.65f);
        Vector3 root =
            headPose.position - bodyRotation * new Vector3(_eyeLocal.x, 0f, _eyeLocal.z) * _scale;
        float originFloor = _trackingOrigin != null ? _trackingOrigin.position.y : GroundHeight;
        if (
            global::OVRManager.instance != null
            && global::OVRManager.instance.trackingOriginType
                == global::OVRManager.TrackingOrigin.EyeLevel
        )
            originFloor -= _standingEyeHeight;
        float elevation = Mathf.Max(0f, originFloor - GroundHeight);
        root.y = GroundHeight - _soleHeight * _scale + elevation;
        transform.SetPositionAndRotation(root, bodyRotation);
        Vector3 hip = _hips.position;
        hip.y =
            GroundHeight
            + Mathf.Max(
                _hipLocal.y * _scale * _minimumHipFraction,
                _hipLocal.y * _scale - crouch * 0.8f
            );
        hip -= BodyForward * Mathf.Min(crouch * 0.18f, 0.15f);
        _hips.position = hip;
        if (_spine != null)
            _spine.rotation =
                Quaternion.AngleAxis(Mathf.Clamp(crouch * 30f, 0f, 25f), transform.right)
                * _spine.rotation;
        _head.rotation = headPose.rotation * _headCorrection;
        Vector3 visualEye = _head.position + headPose.rotation * (_eyeOffset * _scale);
        // Residual eye error is shared by the torso instead of stretching the neck bone.
        _hips.position += headPose.position - visualEye;
        bool leftTracked = _leftArm.Solve(transform, headPose);
        bool rightTracked = _rightArm.Solve(transform, headPose);
        HandsTracked = _headTracked && leftTracked && rightTracked;
        if (_footPlacement != null)
            _footPlacement.SolveFeet(GroundHeight, deltaTime, discontinuity);
        _previousHead = headPose.position;
        _previousRig = _rigRoot != null ? _rigRoot.position : Vector3.zero;
        _previousRigRotation = _rigRoot != null ? _rigRoot.rotation : Quaternion.identity;
        _needsReset = false;
    }

    private void RestorePose()
    {
        if (_bones == null)
            return;
        for (int i = 0; i < _bones.Length; i++)
        {
            _bones[i].localPosition = _positions[i];
            _bones[i].localRotation = _rotations[i];
        }
    }
}
