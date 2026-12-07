using UnityEngine;

[DefaultExecutionOrder(12510)]
public class RollingBoulderAttack : RealtimeAttackEffect
{
    [SerializeField] private float _radius = 0.65f;
    [SerializeField] private float _speed = 4;
    [SerializeField] private float _warning = 1;
    [SerializeField] private float _damage = 20;
    [SerializeField] private float _targetRadius = 0.3f;
    [SerializeField] private Transform _stone;
    [SerializeField] private LineRenderer _lane;
    private RealtimeAttackValidator _geometry;
    private Vector3 _direction, _finish;
    private bool _hitPlayer;
    private bool _rolling;

    protected override void OnDisable()
    {
        GameplaySoundSignals.StopLoops(_stone);
        base.OnDisable();
    }

    protected override void Begin()
    {
        _geometry = new RealtimeAttackValidator(Run.Rooms, 1);
        GameplaySoundSignals.Emit(GameSound.BoulderWarning, StartPoint);
        _direction = (EndPoint - StartPoint).normalized;
        _finish = EndPoint + Vector3.up * (_radius + 0.03f);
        _stone.position = StartPoint + Vector3.up * (_radius + 0.03f);
        _lane.useWorldSpace = true;
        _lane.loop = false;
        _lane.positionCount = 5;
        var side = Vector3.Cross(Vector3.up, _direction);
        Vector3 tip = EndPoint + Vector3.up * 0.07f;
        _lane.SetPositions(new[] { StartPoint + Vector3.up * 0.07f, tip,
            tip - _direction * 0.8f + side * 0.5f, tip,
            tip - _direction * 0.8f - side * 0.5f });
        CombatSignals.Show("BOULDER INCOMING", _stone.position + Vector3.up, Color.yellow);
    }
    protected override void Tick()
    {
        float elapsed = Time.time - Started;
        if (elapsed < _warning) return;
        if (!_rolling)
        {
            _rolling = true;
            GameplaySoundSignals.StartLoop(GameSound.BoulderRoll, _stone);
        }
        _lane.gameObject.SetActive(false);
        if (elapsed > _warning + Vector3.Distance(StartPoint, EndPoint) / Mathf.Max(_speed, 0.1f) + 2)
        { Cancel(); return; }
        float distance = Mathf.Min(_speed * Time.deltaTime, Vector3.Distance(_stone.position, _finish));
        if (distance <= 0.0001f) { Cancel(); return; }
        var from = _stone.position;
        bool wall = _geometry.Sweep(from, _radius, _direction, distance, out var clipped);
        if (wall) distance = Mathf.Max(0, clipped - 0.01f);
        var target = Run.Player.GameplayTarget;
        if (!_hitPlayer && target.Valid && Room.Contains(target.Feet))
        {
            float along = Mathf.Clamp(Vector3.Dot(target.Hurt - from, _direction), 0, distance);
            var closest = from + _direction * along;
            float reach = _radius + _targetRadius;
            if ((target.Hurt - closest).sqrMagnitude <= reach * reach
                && !Physics.Linecast(closest, target.Hurt, 1, QueryTriggerInteraction.Ignore))
            {
                _hitPlayer = true;
                GameplaySoundSignals.Emit(GameSound.BoulderImpact, closest);
                Run.Player.ReceiveEnvironmentalDamage(_damage, closest);
                if (!Run.Playing) { Cancel(); return; }
            }
        }
        _stone.position = from + _direction * distance;
        _stone.Rotate(Vector3.Cross(Vector3.up, _direction), distance / _radius * Mathf.Rad2Deg, Space.World);
        if (wall)
        {
            GameplaySoundSignals.Emit(GameSound.BoulderImpact, _stone.position);
        }
        if (wall || Vector3.Distance(_stone.position, _finish) < 0.001f)
        {
            Cancel();
        }
    }
}
