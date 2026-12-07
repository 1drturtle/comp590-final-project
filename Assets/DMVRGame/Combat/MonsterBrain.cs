using UnityEngine;
using UnityEngine.AI;

public class MonsterBrain : MonoBehaviour
{
    private enum AttackPhase
    {
        Ready,
        Windup,
        Recovery,
    }

    [SerializeField]
    private bool _flying;

    [SerializeField]
    private Transform _hoverBody;

    [SerializeField]
    private Animator _animator;

    [SerializeField]
    private float _attackDamage = 12;

    [SerializeField]
    private float _reach = 1.7f;

    [SerializeField]
    private float _windup = 0.6f;

    [SerializeField]
    private float _recovery = 1.4f;

    [SerializeField]
    private float _hoverRadius = 0.6f;

    [Header("Ranged attack (leave empty for melee)")]
    [SerializeField]
    private BeholderProjectile _projectilePrefab;

    [SerializeField]
    private float _projectileSpawnOffset = 0.7f;

    [SerializeField]
    private LayerMask _walls = 1;
    private VRCombatRig _target;
    private DungeonRoom _room;
    private NavMeshAgent _agent;
    private Health _health;
    private Collider[] _hurtboxes;
    private float _nextPath;
    private float _phaseEnd;
    private AttackPhase _phase;
    private string _animation;
    public bool Flying => _flying;
    public Health Health => _health;
    public Vector3 IndicatorPoint =>
        _flying ? _hoverBody.position + Vector3.up * 1.0f : transform.position + Vector3.up * 2.0f;
    public Vector3 AttackOrigin =>
        _flying ? _hoverBody.position : transform.position + Vector3.up * 0.95f;
    public bool Telegraphing => _phase == AttackPhase.Windup;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _health = GetComponent<Health>();
        _hurtboxes = GetComponentsInChildren<Collider>(true);
        _agent.updatePosition = !_flying;
        _agent.updateRotation = true;
        _health.Damaged += OnDamage;
        _health.Died += OnDeath;
    }

    private void OnDestroy()
    {
        if (_health != null)
        {
            _health.Damaged -= OnDamage;
            _health.Died -= OnDeath;
        }
    }

    public void Initialize(VRCombatRig target, DungeonRoom room, Vector3 point)
    {
        _target = target;
        _room = room;
        transform.position = point;
        _agent.enabled = true;
        if (!_agent.Warp(point))
        {
            Debug.LogError("Enemy spawn was not on a valid NavMesh.", this);
            _agent.enabled = false;
        }
        _phase = AttackPhase.Ready;
        _phaseEnd = Time.time + 0.75f;
        Play("Idle");
    }

    public bool EncounterActive { get; private set; }
    public bool TargetActive => _target != null && _target.Playing && _target.GameplayTarget.Valid;
    public DungeonRoom Room => _room;

    public void Prepare(VRCombatRig target, DungeonRoom room, Vector3 point)
    {
        Initialize(target, room, point);
        SetEncounterActive(false);
    }

    public void SetEncounterActive(bool active)
    {
        if (active && !EncounterActive)
        {
            GameplaySoundSignals.Emit(_flying ? GameSound.BeholderWake : GameSound.ChestWake, transform.position);
        }
        EncounterActive = active;
        _health.Damageable = active && _health.Alive;
        _agent.enabled = active && _health.Alive;
        if (active && _agent.enabled)
        {
            _agent.Warp(transform.position);
        }
    }

    private void Update()
    {
        if (_target == null || !_health.Alive || !_agent.enabled || !_agent.isOnNavMesh)
        {
            return;
        }

        if (!_target.Playing || !_target.GameplayTarget.Valid)
        {
            _agent.isStopped = true;
            return;
        }
        if (_flying)
        {
            MoveHover();
        }

        Vector3 destination = _target.GameplayTarget.Feet;
        destination = _room.RoomBounds.ClosestPoint(
            new Vector3(destination.x, 0.1f, destination.z)
        );
        destination.y = transform.position.y;
        bool targetInside = _room.Contains(_target.GameplayTarget.Feet);
        float distance = Vector3.Distance(AttackOrigin, _target.GameplayTarget.Hurt);
        bool visible =
            targetInside
            && !Physics.Linecast(
                AttackOrigin,
                _target.GameplayTarget.Hurt,
                _walls,
                QueryTriggerInteraction.Ignore
            );
        if (_phase == AttackPhase.Windup)
        {
            _agent.isStopped = true;
            if (Time.time >= _phaseEnd)
            {
                if (visible)
                {
                    if (_projectilePrefab != null)
                    {
                        Vector3 direction = (_target.GameplayTarget.Hurt - AttackOrigin).normalized;
                        Vector3 origin = AttackOrigin + direction * _projectileSpawnOffset;
                        if (!Physics.Linecast(AttackOrigin, origin, _walls, QueryTriggerInteraction.Ignore))
                        {
                            var projectile = Instantiate(_projectilePrefab, origin, Quaternion.LookRotation(direction));
                            projectile.Launch(this, _target, direction, _attackDamage, _walls);
                            GameplaySoundSignals.Emit(GameSound.BeholderAttack, AttackOrigin);
                        }
                    }
                    else
                    {
                        GameplaySoundSignals.Emit(GameSound.ChestAttack, AttackOrigin);
                        _target.ReceiveAttack(_attackDamage, AttackOrigin, _reach);
                    }
                }

                _phase = AttackPhase.Recovery;
                _phaseEnd = Time.time + _recovery;
            }
            return;
        }
        if (_phase == AttackPhase.Recovery)
        {
            _agent.isStopped = true;
            if (Time.time >= _phaseEnd)
            {
                _phase = AttackPhase.Ready;
                Play("Idle");
            }
            return;
        }
        if (visible && distance <= _reach && Time.time >= _phaseEnd)
        {
            _agent.isStopped = true;
            var dir = _target.GameplayTarget.Hurt - AttackOrigin;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }

            GameplaySoundSignals.Emit(_flying ? GameSound.BeholderWindup : GameSound.ChestWindup, AttackOrigin);
            _phase = AttackPhase.Windup;
            _phaseEnd = Time.time + _windup;
            Play("Attack");
            CombatSignals.Show("!", IndicatorPoint, Color.red);
            return;
        }
        if (_projectilePrefab != null && visible && distance <= _reach)
        {
            _agent.isStopped = true;
            Play("Idle");
            return;
        }
        _agent.isStopped = false;
        if (Time.time >= _nextPath)
        {
            _nextPath = Time.time + 0.25f;
            if (
                NavMesh.SamplePosition(destination, out var hit, 1.5f, NavMesh.AllAreas)
                && _room.Contains(hit.position)
            )
            {
                _agent.SetDestination(hit.position);
            }
        }
        Play(_agent.velocity.sqrMagnitude > 0.02f ? "Move" : "Idle");
        if (!_room.Contains(transform.position))
        {
            var p = _room.RoomBounds.ClosestPoint(transform.position);
            p.y = transform.position.y;
            if (NavMesh.SamplePosition(p, out var hit, 1, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }
        }
    }

    private void MoveHover()
    {
        var candidate = _agent.nextPosition;
        candidate.y = transform.position.y;
        var delta = candidate - transform.position;
        // The flying hurtbody, rather than only the ground navigation cylinder, must fit along the route.
        if (delta.sqrMagnitude > 0.000001f)
        {
            if (
                Physics.SphereCast(
                    _hoverBody.position,
                    _hoverRadius,
                    delta.normalized,
                    out var hit,
                    delta.magnitude,
                    _walls,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                delta = delta.normalized * Mathf.Max(0, hit.distance - 0.02f);
            }
            transform.position += delta;
            _agent.nextPosition = transform.position;
        }
        float height =
            Mathf.Clamp(_target.GameplayTarget.Hurt.y - transform.position.y, 1.1f, 2.2f)
            + Mathf.Sin(Time.time * 2.5f) * 0.1f;
        var desired = transform.position + Vector3.up * height;
        var vertical = desired - _hoverBody.position;
        if (
            vertical.sqrMagnitude > 0.00001f
            && Physics.SphereCast(
                _hoverBody.position,
                _hoverRadius,
                vertical.normalized,
                out var ceiling,
                vertical.magnitude,
                _walls,
                QueryTriggerInteraction.Ignore
            )
        )
        {
            desired =
                _hoverBody.position + vertical.normalized * Mathf.Max(0, ceiling.distance - 0.02f);
        }
        _hoverBody.position = Vector3.MoveTowards(
            _hoverBody.position,
            desired,
            Time.deltaTime * 1.5f
        );
    }

    private void OnDamage(float amount, Vector3 point)
    {
        if (_health.Alive)
        {
            GameplaySoundSignals.Emit(_flying ? GameSound.BeholderHurt : GameSound.ChestHurt, point);
        }
        CombatSignals.Show(Mathf.RoundToInt(amount) + "!", point, new Color(1, 0.65f, 0.05f));
        if (_health.Alive)
        {
            _phase = AttackPhase.Recovery;
            _phaseEnd = Time.time + 0.3f;
            Play("Hit");
        }
    }

    private void OnDeath(Health h)
    {
        GameplaySoundSignals.StopLoops(transform);
        GameplaySoundSignals.Emit(_flying ? GameSound.BeholderDeath : GameSound.ChestDeath, transform.position);
        foreach (var c in _hurtboxes)
        {
            c.enabled = false;
        }
        _agent.enabled = false;
        Play("Die");
        Destroy(gameObject, 1.4f);
    }

    private void Play(string state)
    {
        if (_animation == state || _animator == null)
        {
            return;
        }

        _animation = state;
        _animator.CrossFadeInFixedTime(state, 0.08f);
    }
}
