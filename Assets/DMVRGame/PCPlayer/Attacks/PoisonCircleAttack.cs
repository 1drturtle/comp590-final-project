using UnityEngine;

[DefaultExecutionOrder(12500)]
public class PoisonCircleAttack : RealtimeAttackEffect
{
    [SerializeField] private float _radius = 1.5f;
    [SerializeField] private float _warning = 0.8f;
    [SerializeField] private float _duration = 6;
    [SerializeField] private float _damage = 4;
    [SerializeField] private float _interval = 0.5f;
    [SerializeField] private float _floorTolerance = 0.25f;
    [SerializeField] private LineRenderer _ring;
    [SerializeField] private GameObject _cloud;
    private float _nextTick;
    private bool _inside, _active;
    private int _revision;

    protected override void Begin()
    {
        _cloud.SetActive(false);
        GameplaySoundSignals.Emit(GameSound.PoisonWarning, StartPoint);
        _ring.startColor = _ring.endColor = Color.yellow;
        CombatSignals.Show("POISON INCOMING", StartPoint + Vector3.up * 0.6f, Color.yellow);
    }
    protected override void Tick()
    {
        float elapsed = Time.time - Started;
        if (elapsed >= _warning + _duration) { Cancel(); return; }
        if (elapsed < _warning) return;
        if (!_active)
        {
            _active = true;
            GameplaySoundSignals.StartLoop(GameSound.PoisonLoop, transform);
            _cloud.SetActive(true);
            _ring.startColor = _ring.endColor = Color.green;
        }
        var target = Run.Player.GameplayTarget;
        Vector3 delta = target.Feet - StartPoint;
        bool inside = target.Valid && target.Grounded && !target.Discontinuous
            && Room.Contains(target.Feet) && Mathf.Abs(delta.y) <= _floorTolerance
            && new Vector2(delta.x, delta.z).sqrMagnitude <= _radius * _radius;
        if (!inside) { _inside = false; return; }
        if (!_inside || target.Revision != _revision)
        {
            _inside = true;
            _revision = target.Revision;
            _nextTick = Time.time + Mathf.Max(0.05f, _interval);
            return;
        }
        if (Time.time < _nextTick) return;
        _nextTick = Time.time + Mathf.Max(0.05f, _interval);
        Run.Player.ReceiveEnvironmentalDamage(_damage, StartPoint);
    }
}
