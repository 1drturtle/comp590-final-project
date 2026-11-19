using UnityEngine;

[DefaultExecutionOrder(12600)]
public class RealtimeAttackController : MonoBehaviour
{
    [SerializeField] private DungeonRunController _run;
    [SerializeField] private RealtimeAttackEffect _poisonPrefab;
    [SerializeField] private RealtimeAttackEffect _boulderPrefab;
    [SerializeField] private float _poisonRadius = 1.5f;
    [SerializeField] private float _boulderRadius = 0.65f;
    [SerializeField] private float _poisonCooldown = 10;
    [SerializeField] private float _boulderCooldown = 12;
    [SerializeField] private LayerMask _solids = 1;
    private RealtimeAttackEffect _poison, _boulder;
    private float _nextPoison, _nextBoulder;
    public RealtimeAttackValidator Geometry { get; private set; }
    public float PoisonRadius => _poisonRadius;
    public float BoulderRadius => _boulderRadius;
    public float PoisonCooldownRemaining => Mathf.Max(0, _nextPoison - Time.time);
    public float BoulderCooldownRemaining => Mathf.Max(0, _nextBoulder - Time.time);
    public bool PoisonActive => _poison != null && _poison.gameObject.activeInHierarchy;
    public bool BoulderActive => _boulder != null && _boulder.gameObject.activeInHierarchy;

    private void Awake() => Geometry = new RealtimeAttackValidator(_run.Rooms, _solids);
    private void OnEnable() => _run.BeforeResetRun += ResetAttacks;
    private void OnDisable()
    {
        if (_run != null) _run.BeforeResetRun -= ResetAttacks;
        ResetAttacks();
    }
    private void ResetAttacks()
    {
        if (_poison != null) _poison.Cancel();
        if (_boulder != null) _boulder.Cancel();
        _poison = _boulder = null;
        _nextPoison = _nextBoulder = 0;
    }

    public string Status(bool boulder)
    {
        if (!isActiveAndEnabled) return "Live attacks disabled";
        if (!RealtimeAttackValidator.Eligible(_run, _run.ObservedRoomIndex, out var reason))
            return reason;
        if (boulder ? BoulderActive : PoisonActive) return "Active";
        float remaining = boulder ? BoulderCooldownRemaining : PoisonCooldownRemaining;
        return remaining > 0 ? remaining.ToString("F1") + "s" : "Ready";
    }
    public bool CanCast(bool boulder) => Status(boulder) == "Ready";

    public bool ValidatePoison(int index, Vector3 point, out Vector3 position, out string reason)
    {
        position = point;
        if (!Available(index, false, out reason)) return false;
        return Geometry.Poison(_run.Rooms[index], point, _poisonRadius, out reason);
    }
    public bool ValidateBoulder(int index, Vector3 point, out Vector3 start, out Vector3 end, out string reason)
    {
        start = end = point;
        if (!Available(index, true, out reason)) return false;
        return Geometry.Boulder(_run.Rooms[index], point, _boulderRadius, out start, out end, out reason);
    }
    private bool Available(int index, bool boulder, out string reason)
    {
        reason = "Live attacks disabled";
        if (!isActiveAndEnabled || !RealtimeAttackValidator.Eligible(_run, index, out reason)) return false;
        if ((boulder ? _boulderPrefab : _poisonPrefab) == null) { reason = "Attack prefab missing"; return false; }
        if (boulder ? BoulderActive : PoisonActive) { reason = "Attack already active"; return false; }
        float remaining = boulder ? BoulderCooldownRemaining : PoisonCooldownRemaining;
        if (remaining > 0) { reason = "Cooldown " + remaining.ToString("F1") + "s"; return false; }
        return true;
    }
    public bool TryCastPoison(int index, Vector3 point, out string reason)
    {
        if (!ValidatePoison(index, point, out var position, out reason)) return false;
        _poison = Instantiate(_poisonPrefab, position, Quaternion.identity, transform);
        _nextPoison = Time.time + _poisonCooldown;
        _poison.Initialize(_run, _run.Rooms[index], position, position);
        reason = "Poison cast";
        return true;
    }
    public bool TryCastBoulder(int index, Vector3 point, out string reason)
    {
        if (!ValidateBoulder(index, point, out var start, out var end, out reason)) return false;
        _boulder = Instantiate(_boulderPrefab, start, Quaternion.identity, transform);
        _nextBoulder = Time.time + _boulderCooldown;
        _boulder.Initialize(_run, _run.Rooms[index], start, end);
        reason = "Boulder launched";
        return true;
    }
}
