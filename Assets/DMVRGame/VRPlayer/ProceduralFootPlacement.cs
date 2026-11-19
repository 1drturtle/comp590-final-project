using UnityEngine;

public class ProceduralFootPlacement : MonoBehaviour
{
    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private LayerMask _groundMask = 1;

    [SerializeField]
    private float _stepThreshold = 0.22f;

    [SerializeField]
    private float _stepDuration = 0.22f;

    [SerializeField]
    private float _stepHeight = 0.10f;

    [SerializeField]
    private float _maximumStride = 0.45f;

    [SerializeField]
    private float _turnThreshold = 35f;

    [SerializeField]
    private float _maxSlope = 45f;
    private Transform[] _upper,
        _lower,
        _feet;
    private Vector3[] _stance,
        _planted;
    private Quaternion[] _footCorrection,
        _plantedRotation;
    private float[] _ankleHeight;
    private int _moving = -1,
        _next;
    private float _progress;
    private Vector3 _start,
        _destination,
        _previousRoot;
    private Quaternion _startRotation,
        _destinationRotation;
    private bool _ready,
        _reset = true;
    private Transform _excludedRig;
    private readonly RaycastHit[] _groundHits = new RaycastHit[24];

    public void ExcludeRig(Transform rig)
    {
        _excludedRig = rig;
    }

    public Vector3 LeftPlantedFoot => _planted != null ? _planted[0] : Vector3.zero;
    public Vector3 RightPlantedFoot => _planted != null ? _planted[1] : Vector3.zero;

    // Called by the driver before any pose is solved; avoids depending on component Awake order.
    public void Initialize(Animator animator, float soleHeight)
    {
        _animator = animator;
        _upper = new Transform[2];
        _lower = new Transform[2];
        _feet = new Transform[2];
        _stance = new Vector3[2];
        _planted = new Vector3[2];
        _footCorrection = new Quaternion[2];
        _plantedRotation = new Quaternion[2];
        _ankleHeight = new float[2];
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            _upper[i] = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg
            );
            _lower[i] = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg
            );
            _feet[i] = animator.GetBoneTransform(
                left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot
            );
            if (_upper[i] == null || _lower[i] == null || _feet[i] == null)
                return;
            _stance[i] = transform.InverseTransformPoint(_feet[i].position);
            _ankleHeight[i] = _stance[i].y - soleHeight;
            _stance[i].y = 0f;
            _footCorrection[i] = Quaternion.Inverse(transform.rotation) * _feet[i].rotation;
        }
        _ready = true;
        _reset = true;
    }

    private void OnEnable()
    {
        _reset = true;
    }

    private void GroundPose(
        Vector3 point,
        float floor,
        int i,
        out Vector3 position,
        out Quaternion rotation
    )
    {
        Vector3 up = Vector3.up;
        float y = floor;
        int count = Physics.RaycastNonAlloc(
            new Vector3(point.x, floor + 0.5f, point.z),
            Vector3.down,
            _groundHits,
            0.8f,
            _groundMask,
            QueryTriggerInteraction.Ignore
        );
        float nearest = float.PositiveInfinity;
        for (int n = 0; n < count; n++)
        {
            var hit = _groundHits[n];
            if (
                hit.collider == null
                || (_excludedRig != null && hit.collider.transform.IsChildOf(_excludedRig))
            )
                continue;
            if (hit.distance >= nearest || Vector3.Angle(hit.normal, Vector3.up) > _maxSlope)
                continue;
            nearest = hit.distance;
            y = hit.point.y;
            up = hit.normal;
        }
        position = new Vector3(point.x, y + _ankleHeight[i] * transform.lossyScale.y, point.z);
        rotation =
            Quaternion.FromToRotation(Vector3.up, up) * transform.rotation * _footCorrection[i];
    }

    public void SolveFeet(float floor, float deltaTime, bool reset)
    {
        if (!_ready || !enabled)
            return;
        reset |= _reset;
        float scale = transform.lossyScale.y;
        Vector3 motion = Vector3.ProjectOnPlane(transform.position - _previousRoot, Vector3.up);
        Vector3 prediction =
            deltaTime > 0.0001f
                ? Vector3.ClampMagnitude(motion / deltaTime * _stepDuration * 0.5f, _maximumStride)
                : Vector3.zero;
        if (reset)
        {
            for (int i = 0; i < 2; i++)
                GroundPose(
                    transform.TransformPoint(_stance[i]),
                    floor,
                    i,
                    out _planted[i],
                    out _plantedRotation[i]
                );
            _moving = -1;
            _next = 0;
            _reset = false;
            prediction = Vector3.zero;
        }
        // When the pelvis is elevated by a jump, feet follow the body instead of anchoring to distant ground.
        bool airborne = transform.position.y - floor > 0.45f;
        if (airborne)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 target = transform.TransformPoint(_stance[i]);
                target.y =
                    _upper[i].position.y
                    - (
                        Vector3.Distance(_upper[i].position, _lower[i].position)
                        + Vector3.Distance(_lower[i].position, _feet[i].position)
                    ) * 0.85f;
                SolveLeg(i, target, transform.rotation * _footCorrection[i]);
            }
            _reset = true;
            _previousRoot = transform.position;
            return;
        }
        if (_moving < 0)
        {
            for (int n = 0; n < 2; n++)
            {
                int i = (_next + n) % 2;
                Vector3 desired = transform.TransformPoint(_stance[i]);
                float error = Vector3.ProjectOnPlane(desired - _planted[i], Vector3.up).magnitude;
                float turn = Quaternion.Angle(
                    _plantedRotation[i],
                    transform.rotation * _footCorrection[i]
                );
                if (error > _stepThreshold * scale || turn > _turnThreshold)
                {
                    _moving = i;
                    _progress = 0f;
                    _start = _planted[i];
                    _startRotation = _plantedRotation[i];
                    desired += prediction;
                    desired =
                        _planted[i]
                        + Vector3.ClampMagnitude(desired - _planted[i], _maximumStride * scale);
                    GroundPose(desired, floor, i, out _destination, out _destinationRotation);
                    break;
                }
            }
        }
        if (_moving >= 0)
        {
            _progress = Mathf.Clamp01(_progress + deltaTime / Mathf.Max(0.05f, _stepDuration));
            float t = Mathf.SmoothStep(0f, 1f, _progress);
            _planted[_moving] =
                Vector3.Lerp(_start, _destination, t)
                + Vector3.up * Mathf.Sin(_progress * Mathf.PI) * _stepHeight * scale;
            _plantedRotation[_moving] = Quaternion.Slerp(_startRotation, _destinationRotation, t);
            if (_progress >= 1f)
            {
                _next = 1 - _moving;
                _moving = -1;
            }
        }
        for (int i = 0; i < 2; i++)
            SolveLeg(i, _planted[i], _plantedRotation[i]);
        _previousRoot = transform.position;
    }

    private void SolveLeg(int i, Vector3 position, Quaternion rotation)
    {
        Vector3 hint =
            _upper[i].position
            + transform.forward * 0.7f
            + transform.right * (i == 0 ? -0.1f : 0.1f);
        TwoBoneIKSolver.Solve(_upper[i], _lower[i], _feet[i], position, hint, rotation);
    }
}
