using System.Collections.Generic;
using UnityEngine;

public class TrapPlacementController : MonoBehaviour
{
    [SerializeField]
    private DungeonRunController _run;

    [SerializeField]
    private FloorTrap _prefab;

    [SerializeField]
    private RandomPickupSpawner _pickups;

    [SerializeField]
    private float _cooldown = 8;

    [SerializeField]
    private int _limit = 3;
    private float _nextPlacement;
    private readonly List<FloorTrap> _traps = new List<FloorTrap>();
    private readonly List<Pickup> _livePickups = new List<Pickup>();
    public float CooldownRemaining => Mathf.Max(0, _nextPlacement - Time.time);
    public IReadOnlyList<FloorTrap> Traps => _traps;

    public bool CanPlace(int index) =>
        _run.CanPrepare(index)
        && _run.Rooms[index].TrapPlacements < _limit
        && CooldownRemaining <= 0;

    private void OnEnable()
    {
        _run.BeforeResetRun += ResetTraps;
        _pickups.PickupSpawned += OnPickup;
    }

    private void OnDisable()
    {
        _run.BeforeResetRun -= ResetTraps;
        _pickups.PickupSpawned -= OnPickup;
    }

    private void OnPickup(Pickup pickup) => _livePickups.Add(pickup);

    private void ResetTraps()
    {
        foreach (var trap in _traps)
            if (trap != null)
            {
                trap.gameObject.SetActive(false);
                Destroy(trap.gameObject);
            }
        _traps.Clear();
        _livePickups.Clear();
        _nextPlacement = 0;
    }

    public bool Validate(int index, Vector3 point, out Vector3 position, out string reason)
    {
        position = point;
        reason = "";
        if (index != _run.ObservedRoomIndex || !_run.CanPrepare(index))
        {
            reason = "OCCUPIED";
            return false;
        }
        if (_run.Rooms[index].TrapPlacements >= _limit)
        {
            reason = "Trap slots spent (3/3)";
            return false;
        }
        if (CooldownRemaining > 0)
        {
            reason = "Trap cooldown " + CooldownRemaining.ToString("F1") + "s";
            return false;
        }
        if (
            !PlacementValidator.Validate(
                _run.Rooms[index],
                _run.Player.GameplayTarget,
                point,
                true,
                _run.AgentType,
                out position,
                out reason
            )
        )
            return false;
        foreach (var trap in _traps)
            if (
                trap != null
                && !trap.Consumed
                && Vector3.ProjectOnPlane(position - trap.transform.position, Vector3.up).magnitude
                    < 0.65f + trap.Radius
            )
            {
                reason = "Overlaps another trap";
                return false;
            }
        foreach (var pickup in _livePickups)
            if (
                pickup != null
                && pickup.gameObject.activeInHierarchy
                && Vector3
                    .ProjectOnPlane(position - pickup.transform.position, Vector3.up)
                    .magnitude < 2.15f
            )
            {
                reason = "Powerup safe zone";
                return false;
            }
        return true;
    }

    public bool TryPlace(int index, Vector3 point, out string reason)
    {
        if (!Validate(index, point, out var position, out reason))
            return false;
        var trap = Instantiate(_prefab, position, Quaternion.identity, transform);
        trap.Initialize(_run, _run.Rooms[index]);
        _traps.Add(trap);
        _run.Rooms[index].TrapPlacements++;
        _nextPlacement = Time.time + _cooldown;
        reason = "Trap placed";
        return true;
    }
}
