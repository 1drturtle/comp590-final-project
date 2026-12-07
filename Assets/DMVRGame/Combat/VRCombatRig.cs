using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(11000)]
public class VRCombatRig : MonoBehaviour
{
    [Header("Existing tracked rig")]
    [SerializeField]
    private Transform _rigRoot;

    [SerializeField]
    private Transform _head;

    [SerializeField]
    private VRAvatarDriver _avatar;

    [SerializeField]
    private Oculus.Interaction.Input.Controller _rightController;

    [SerializeField]
    private Oculus.Interaction.Input.Controller _leftController;

    [SerializeField]
    private Oculus.Interaction.Input.Hand _rightHand;

    [SerializeField]
    private Oculus.Interaction.Input.Hand _leftHand;

    [SerializeField]
    private Transform _rightAnchor;

    [SerializeField]
    private Transform _leftAnchor;

    [Header("Combat references")]
    [SerializeField]
    private GameObject _sword;

    [SerializeField]
    private GameObject _shield;

    [SerializeField]
    private BoxCollider _shieldSurface;

    [SerializeField]
    private Health _health;

    [SerializeField]
    private PlayerBuffs _buffs;

    [Header("Grip calibration (controller-local metres)")]
    [SerializeField]
    private Vector3 _swordGrip = new Vector3(0, 0, -0.04f);

    [SerializeField]
    private Vector3 _swordRotation = new Vector3(0, 0, 0);

    [SerializeField]
    private Vector3 _shieldGrip = new Vector3(0, 0, 0.08f);

    [SerializeField]
    private Vector3 _shieldRotation;

    [Header("Slash tuning")]
    [SerializeField]
    private Vector3 _bladeBase = new Vector3(0, 0.18f, 0);

    [SerializeField]
    private Vector3 _bladeTip = new Vector3(0, 0.87f, 0);

    [SerializeField]
    private float _slashSpeed = 1.0f;

    [SerializeField]
    private float _bladeRadius = 0.075f;

    [SerializeField]
    private float _baseDamage = 20;

    [SerializeField]
    private float _reHitDelay = 0.3f;

    [SerializeField]
    private LayerMask _enemies = 1 << 13;

    [SerializeField]
    private LayerMask _walls = 1;
    public bool Playing { get; set; }
    public bool HeadValid => _avatar != null && _avatar.HeadTracked;
    public Vector3 Feet =>
        new Vector3(_head.position.x, _avatar != null ? _avatar.GroundHeight : 0, _head.position.z);
    public Vector3 HurtPoint => Vector3.Lerp(Feet, _head.position, 0.65f);
    public Health PlayerHealth => _health;
    public PlayerBuffs Buffs => _buffs;
    public Transform Head => _head;
    private Vector3 _lastBase,
        _lastTip,
        _lastRigPosition;
    private Quaternion _lastRigRotation;
    private bool _sampleValid,
        _slashing,
        _shieldValid;
    private float _slashStart,
        _quietTime;
    private readonly HashSet<Health> _hitThisSlash = new HashSet<Health>();
    private readonly Dictionary<Health, float> _lastHits = new Dictionary<Health, float>();
    private readonly Collider[] _overlaps = new Collider[32];
    private readonly RaycastHit[] _sweepHits = new RaycastHit[32];

    private bool PoseFor(
        Oculus.Interaction.Input.Controller controller,
        Oculus.Interaction.Input.Hand hand,
        Transform anchor,
        out Pose pose
    )
    {
        pose = Pose.identity;
        if (controller != null && controller.IsConnected && controller.TryGetPose(out pose))
        {
            if (anchor != null)
                pose = new Pose(anchor.position, anchor.rotation);
            return true;
        }
        return hand != null
            && hand.IsConnected
            && hand.IsHighConfidence
            && hand.GetRootPose(out pose);
    }

    private Vector3 _previousTarget;
    private bool _previousValid;
    private int _targetRevision;
    private int _noSweepUntilFrame = -1;

    [SerializeField]
    private Oculus.Interaction.Locomotion.FirstPersonLocomotor _locomotor;

    private void OnEnable()
    {
        if (_locomotor != null)
            _locomotor.WhenLocomotionEventHandled += OnLocomotion;
    }

    private void OnDisable()
    {
        if (_locomotor != null)
            _locomotor.WhenLocomotionEventHandled -= OnLocomotion;
    }

    private void OnLocomotion(Oculus.Interaction.Locomotion.LocomotionEvent e, Pose pose)
    {
        if (Playing && GameplayTarget.Valid
            && (e.Translation == Oculus.Interaction.Locomotion.LocomotionEvent.TranslationType.Absolute
                || e.Translation == Oculus.Interaction.Locomotion.LocomotionEvent.TranslationType.AbsoluteEyeLevel))
        {
            GameplaySoundSignals.Emit(GameSound.Teleport, pose.position);
        }

        if (
            e.Translation == Oculus.Interaction.Locomotion.LocomotionEvent.TranslationType.Absolute
            || e.Translation
                == Oculus.Interaction.Locomotion.LocomotionEvent.TranslationType.AbsoluteEyeLevel
            || e.Rotation == Oculus.Interaction.Locomotion.LocomotionEvent.RotationType.Absolute
            || e.Rotation == Oculus.Interaction.Locomotion.LocomotionEvent.RotationType.Relative
        )
        {
            _targetRevision++;
            _noSweepUntilFrame = Time.frameCount + 2;
            ResetSwordHistory();
        }
    }

    public PlayerTargetSnapshot GameplayTarget
    {
        get
        {
            bool valid = HeadValid;
            bool grounded = valid && _locomotor != null && _locomotor.IsGrounded;
            return new PlayerTargetSnapshot
            {
                Valid = valid,
                Grounded = grounded,
                Discontinuous = Time.frameCount <= _noSweepUntilFrame,
                Feet = Feet,
                Hurt = HurtPoint,
                Revision = _targetRevision,
            };
        }
    }

    public bool ReceiveEnvironmentalDamage(float damage, Vector3 point)
    {
        return Playing
            && GameplayTarget.Valid
            && _health.Alive
            && _health.Damage(damage * _buffs.ProtectionMultiplier, point);
    }

    private void LateUpdate()
    {
        var target = GameplayTarget;
        if (
            target.Valid != _previousValid
            || Vector3.Distance(target.Feet, _previousTarget) > 0.75f
        )
        {
            _targetRevision++;
            ResetSwordHistory();
        }
        _previousValid = target.Valid;
        _previousTarget = target.Feet;
        Pose swordPose = Pose.identity,
            shieldPose = Pose.identity;
        bool right =
            HeadValid && PoseFor(_rightController, _rightHand, _rightAnchor, out swordPose);
        _shieldValid =
            HeadValid && PoseFor(_leftController, _leftHand, _leftAnchor, out shieldPose);
        _sword.SetActive(right);
        _shield.SetActive(_shieldValid);
        if (_shieldValid)
            _shield.transform.SetPositionAndRotation(
                shieldPose.position + shieldPose.rotation * _shieldGrip,
                shieldPose.rotation * Quaternion.Euler(_shieldRotation)
            );
        if (!right || !Playing || !_health.Alive)
        {
            ResetSwordHistory();
            return;
        }
        _sword.transform.SetPositionAndRotation(
            swordPose.position + swordPose.rotation * _swordGrip,
            swordPose.rotation * Quaternion.Euler(_swordRotation)
        );
        var currentBase = _rigRoot.InverseTransformPoint(
            _sword.transform.TransformPoint(_bladeBase)
        );
        var currentTip = _rigRoot.InverseTransformPoint(_sword.transform.TransformPoint(_bladeTip));
        bool discontinuity =
            Vector3.Distance(_lastRigPosition, _rigRoot.position) > 0.35f
            || Quaternion.Angle(_lastRigRotation, _rigRoot.rotation) > 15
            || Vector3.Distance(currentTip, _lastTip) > 0.6f;
        float dt = Time.deltaTime;
        if (!_sampleValid || discontinuity || dt <= 0 || dt > 0.1f)
        {
            SaveSample(currentBase, currentTip);
            _slashing = false;
            _hitThisSlash.Clear();
            return;
        }
        float speed =
            Mathf.Max((currentTip - _lastTip).magnitude, (currentBase - _lastBase).magnitude) / dt;
        if (speed < _slashSpeed * 0.45f)
        {
            _quietTime += dt;
            if (_quietTime > 0.08f)
                _slashing = false;
        }
        else
            _quietTime = 0;
        if (speed >= _slashSpeed)
        {
            if (!_slashing)
            {
                _slashing = true;
                _slashStart = Time.time;
                GameplaySoundSignals.Emit(GameSound.Swing, _sword.transform.position);
                _hitThisSlash.Clear();
            }
            // One sustained swing does not repeatedly hit the same enemy.
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                Vector3 from = _rigRoot.TransformPoint(Vector3.Lerp(_lastBase, _lastTip, t));
                Vector3 to = _rigRoot.TransformPoint(Vector3.Lerp(currentBase, currentTip, t));
                int count = Physics.OverlapSphereNonAlloc(
                    to,
                    _bladeRadius,
                    _overlaps,
                    _enemies,
                    QueryTriggerInteraction.Collide
                );
                for (int k = 0; k < count; k++)
                    TryHit(_overlaps[k], to);
                var delta = to - from;
                if (delta.sqrMagnitude > 0.000001f)
                {
                    count = Physics.SphereCastNonAlloc(
                        from,
                        _bladeRadius,
                        delta.normalized,
                        _sweepHits,
                        delta.magnitude,
                        _enemies,
                        QueryTriggerInteraction.Collide
                    );
                    for (int k = 0; k < count; k++)
                        TryHit(_sweepHits[k].collider, _sweepHits[k].point);
                }
            }
        }
        SaveSample(currentBase, currentTip);
    }

    private void SaveSample(Vector3 b, Vector3 t)
    {
        _lastBase = b;
        _lastTip = t;
        _lastRigPosition = _rigRoot.position;
        _lastRigRotation = _rigRoot.rotation;
        _sampleValid = true;
    }

    private void TryHit(Collider collider, Vector3 point)
    {
        var health = collider.GetComponentInParent<Health>();
        if (health == null || !health.Alive || _hitThisSlash.Contains(health))
            return;
        if (_lastHits.TryGetValue(health, out float last) && Time.time - last < _reHitDelay)
            return;
        if (
            Physics.Linecast(
                _sword.transform.position,
                point,
                _walls,
                QueryTriggerInteraction.Ignore
            )
        )
            return;
        if (health.Damage(_baseDamage * _buffs.DamageMultiplier, point))
        {
            GameplaySoundSignals.Emit(GameSound.SwordHit, point);
            _hitThisSlash.Add(health);
            _lastHits[health] = Time.time;
        }
    }

    public bool Blocks(Vector3 attackOrigin, Vector3 target)
    {
        if (!_shieldValid || !_shieldSurface.enabled || !_shield.activeInHierarchy)
            return false;
        var delta = target - attackOrigin;
        if (delta.sqrMagnitude < 0.0001f)
            return false;
        Vector3 outward = _shield.transform.forward;
        if (Vector3.Dot(outward, (attackOrigin - _shield.transform.position).normalized) < 0.25f)
            return false;
        return _shieldSurface.Raycast(
                new Ray(attackOrigin, delta.normalized),
                out var hit,
                delta.magnitude
            )
            && hit.distance < delta.magnitude;
    }

    public bool ReceiveAttack(float damage, Vector3 attackOrigin, float reach)
    {
        if (!Playing || !GameplayTarget.Valid || !_health.Alive)
            return false;
        Vector3 target = GameplayTarget.Hurt;
        if (
            Vector3.Distance(attackOrigin, target) > reach
            || Physics.Linecast(attackOrigin, target, _walls, QueryTriggerInteraction.Ignore)
        )
            return false;
        if (Blocks(attackOrigin, target))
        {
            ReportBlock(_shield.transform.position);
            return false;
        }
        return _health.Damage(damage * _buffs.ProtectionMultiplier, target);
    }

    public void ReportBlock(Vector3 point)
    {
        CombatSignals.Show("BLOCK!", point, Color.cyan);
        GameplaySoundSignals.Emit(GameSound.Block, point);
    }

    public void ResetSwordHistory()
    {
        _sampleValid = false;
        _slashing = false;
        _quietTime = 0;
        _hitThisSlash.Clear();
    }

    public void ResetCombat()
    {
        ResetSwordHistory();
        _lastHits.Clear();
        _targetRevision++;
        if (_avatar != null)
            _avatar.ResetStance();
    }
}
