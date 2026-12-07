using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(12000)]
public class DungeonRunController : MonoBehaviour
{
    public enum RunState
    {
        Playing,
        Defeated,
        Won,
        Restarting,
    }

    [SerializeField]
    private DungeonRoom[] _rooms;

    [SerializeField]
    private VRCombatRig _player;

    [SerializeField]
    private ScryingCameraController _scrying;

    [SerializeField]
    private MonsterBrain _chestPrefab;

    [SerializeField]
    private MonsterBrain _beholderPrefab;

    [SerializeField]
    private Transform _goal;

    [SerializeField]
    private Oculus.Interaction.Locomotion.FirstPersonLocomotor _locomotor;

    [SerializeField]
    private Oculus.Interaction.Locomotion.TeleportInteractor[] _teleporters;

    [SerializeField]
    private float _spawnCooldown = 8;

    [SerializeField]
    private float _startingGrace = 30;

    [SerializeField]
    private int _enemyLimit = 3;

    [SerializeField]
    private LayerMask _walls = 1;

    [SerializeField]
    private UnityEngine.UI.Image _restartFade;
    private readonly HashSet<Health> _living = new HashSet<Health>();
    private readonly List<MonsterBrain> _spawned = new List<MonsterBrain>();
    private Oculus.Interaction.Locomotion.TeleportInteractor.AcceptDestinationComputer[] _previousFilters;
    private Oculus.Interaction.Locomotion.TeleportInteractor.AcceptDestinationComputer[] _ourFilters;
    private int _active;
    private int _defeatedInRoom;
    private float _nextSpawn,
        _graceEnd;
    public event Action BeforeResetRun;
    public event Action ResetRun;
    public event Action<RunState> StateChanged;
    public event Action<MonsterBrain> EnemySpawned;
    public event Action<bool> PlacementToolRequested;
    public RunState State { get; private set; } = RunState.Restarting;
    public bool Playing => State == RunState.Playing;
    public DungeonRoom[] Rooms => _rooms;
    public VRCombatRig Player => _player;
    public int ActiveRoomIndex => _active;
    public int LivingCount => _living.Count;
    public int ExtrasRemaining =>
        Mathf.Max(0, _enemyLimit - _rooms[_scrying.SelectedRoomIndex].EnemyPlacements);
    public float GraceRemaining => Mathf.Max(0, _graceEnd - Time.time);
    public float CooldownRemaining => Mathf.Max(0, _nextSpawn - Time.time);
    public IReadOnlyList<MonsterBrain> Spawned => _spawned;
    private int _agentType;

    private void Awake() => _agentType = _chestPrefab.GetComponent<NavMeshAgent>().agentTypeID;

    public int AgentType => _agentType;
    public int ObservedRoomIndex => _scrying.SelectedRoomIndex;

    private void OnEnable()
    {
        _previousFilters =
            new Oculus.Interaction.Locomotion.TeleportInteractor.AcceptDestinationComputer[
                _teleporters.Length
            ];
        _ourFilters =
            new Oculus.Interaction.Locomotion.TeleportInteractor.AcceptDestinationComputer[
                _teleporters.Length
            ];
        for (int i = 0; i < _teleporters.Length; i++)
        {
            int index = i;
            var t = _teleporters[i];
            _previousFilters[i] = t.AcceptDestination;
            _ourFilters[i] = (interactable, pose) =>
                CanTeleport(pose.position)
                && (_previousFilters[index] == null || _previousFilters[index](interactable, pose));
            t.AcceptDestination = _ourFilters[i];
        }
        _player.PlayerHealth.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        for (int i = 0; i < _teleporters.Length; i++)
            if (_teleporters[i] != null && _teleporters[i].AcceptDestination == _ourFilters[i])
                _teleporters[i].AcceptDestination = _previousFilters[i];
        _player.PlayerHealth.Died -= OnPlayerDied;
    }

    private void Start() => NewRun();

    private void LateUpdate()
    {
        if (!Playing)
            return;
        CheckClear();
        var target = _player.GameplayTarget;
        if (
            target.Valid
            && _rooms[_active].Cleared
            && _active < _rooms.Length - 1
            && _rooms[_active + 1].Contains(target.Feet)
        )
            BeginRoom(_active + 1);
        if (
            target.Valid
            && _active == _rooms.Length - 1
            && _rooms[_active].Cleared
            && Vector3.Distance(target.Feet, new Vector3(_goal.position.x, 0, _goal.position.z))
                < 1.6f
        )
            SetState(RunState.Won);
    }

    public bool CanTeleport(Vector3 destination)
    {
        if (!Playing || destination.y > 0.6f || destination.y < -0.5f)
            return false;
        int frontier = _active + (_rooms[_active].Cleared && _active < _rooms.Length - 1 ? 1 : 0);
        bool accessible = false;
        for (int i = 0; i <= frontier; i++)
        {
            if (_rooms[i].Contains(destination))
                accessible = true;
            if (_rooms[i].Cleared)
            {
                var p = destination;
                p.y = _rooms[i].CorridorBounds.center.y;
                if (_rooms[i].CorridorBounds.Contains(p))
                    accessible = true;
            }
        }
        return accessible
            && !Physics.Linecast(
                _player.Head.position,
                destination + Vector3.up * 0.2f,
                _walls,
                QueryTriggerInteraction.Ignore
            );
    }

    public bool CanPrepare(int index)
    {
        return Playing
            && index > _active
            && index < _rooms.Length
            && !_rooms[index].Visited
            && !_rooms[index].Cleared
            && (
                !_player.GameplayTarget.Valid
                || !_rooms[index].Contains(_player.GameplayTarget.Feet)
            );
    }

    public string SpawnStatus(int observed)
    {
        if (!Playing)
            return "Run finished - restart from room 1";
        if (!CanPlaceEnemyInRoom(observed))
            return "OCCUPIED";
        if (_rooms[observed].EnemyPlacements >= _enemyLimit)
            return "Enemy slots spent (3/3)";
        if (CooldownRemaining > 0)
            return "Enemy cooldown " + CooldownRemaining.ToString("F1") + "s";
        return "PREPARABLE - click floor to place";
    }

    private bool CanPlaceEnemyInRoom(int index)
    {
        if (index < 0 || index >= _rooms.Length || !Playing)
        {
            return false;
        }

        bool awaitingFirstMonster =
            index == _active
            && index > 0
            && !_rooms[index].Cleared
            && _rooms[index].EnemyPlacements == 0;
        return awaitingFirstMonster || CanPrepare(index);
    }

    public bool CanSpawn(int observed) =>
        CanPlaceEnemyInRoom(observed)
        && _rooms[observed].EnemyPlacements < _enemyLimit
        && CooldownRemaining <= 0;

    // Existing buttons remain compatible, but now request a placement tool rather than spawning immediately.
    public void SpawnChest() => PlacementToolRequested?.Invoke(false);

    public void SpawnBeholder() => PlacementToolRequested?.Invoke(true);

    public bool TryReinforce(bool flying)
    {
        PlacementToolRequested?.Invoke(flying);
        return false;
    }

    public bool ValidateEnemyPlacement(
        int index,
        bool flying,
        Vector3 point,
        out Vector3 position,
        out string reason
    )
    {
        position = point;
        reason = SpawnStatus(index);
        if (index != _scrying.SelectedRoomIndex || !CanSpawn(index))
            return false;
        if (
            !PlacementValidator.Validate(
                _rooms[index],
                _player.GameplayTarget,
                point,
                false,
                AgentType,
                out position,
                out reason
            )
        )
            return false;
        if (
            flying
            && Physics.CheckSphere(
                position + Vector3.up * 1.5f,
                0.65f,
                _walls | (1 << 13),
                QueryTriggerInteraction.Collide
            )
        )
        {
            reason = "Hover body blocked";
            return false;
        }
        return true;
    }

    public bool TryPlaceEnemy(int index, bool flying, Vector3 point, out string reason)
    {
        if (!ValidateEnemyPlacement(index, flying, point, out var position, out reason))
            return false;
        CreateEnemy(index, flying, position, index == _active);
        _nextSpawn = Time.time + _spawnCooldown;
        reason = "Placed";
        return true;
    }

    private MonsterBrain CreateEnemy(int index, bool flying, Vector3 point, bool active)
    {
        var enemy = Instantiate(
            flying ? _beholderPrefab : _chestPrefab,
            point,
            Quaternion.identity,
            transform
        );
        enemy.Prepare(_player, _rooms[index], point);
        _spawned.Add(enemy);
        _rooms[index].EnemyPlacements++;
        if (active)
            ActivateEnemy(enemy);
        EnemySpawned?.Invoke(enemy);
        return enemy;
    }

    private void ActivateEnemy(MonsterBrain enemy)
    {
        if (!_living.Add(enemy.Health))
            return;
        enemy.Health.Died += OnEnemyDied;
        enemy.SetEncounterActive(true);
    }

    private void BeginRoom(int index)
    {
        _active = index;
        _rooms[index].Visited = true;
        _defeatedInRoom = 0;

        foreach (var enemy in _spawned)
        {
            if (enemy != null && enemy.Room == _rooms[index] && enemy.Health.Alive)
            {
                ActivateEnemy(enemy);
            }
        }

        CheckClear();
    }

    private void OnEnemyDied(Health health)
    {
        health.Died -= OnEnemyDied;
        if (_living.Remove(health))
        {
            _defeatedInRoom++;
        }

        CheckClear();
    }

    private void CheckClear()
    {
        if (!Playing || !_rooms[_active].Visited)
        {
            return;
        }

        bool requirementMet =
            _active == 0 ? GraceRemaining <= 0 : _defeatedInRoom >= 1 && _living.Count == 0;

        if (requirementMet)
        {
            _rooms[_active].SetCleared(true);
        }
    }

    private void OnPlayerDied(Health health) => SetState(RunState.Defeated);

    private void SetState(RunState state)
    {
        State = state;
        _player.Playing = Playing;
        _player.Buffs.Playing = Playing;
        StateChanged?.Invoke(state);
    }

    private void NewRun()
    {
        BeforeResetRun?.Invoke();
        foreach (var enemy in _spawned)
            if (enemy != null)
            {
                enemy.Health.Died -= OnEnemyDied;
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
        _spawned.Clear();
        _living.Clear();
        foreach (var room in _rooms)
            room.ResetRoom();
        _active = 0;
        _nextSpawn = 0;
        _graceEnd = Time.time + Mathf.Max(30f, _startingGrace);
        _player.ResetCombat();
        _player.Buffs.ResetBuffs();
        _player.PlayerHealth.ResetHealth();
        SetState(RunState.Playing);
        _scrying.SelectRoom(0);
        ResetRun?.Invoke();
        BeginRoom(0);
    }

    public void RestartEntireRun()
    {
        if (State == RunState.Restarting)
            return;
        StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        SetState(RunState.Restarting);
        for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            Fade(t / 0.3f);
            yield return null;
        }
        Fade(1);
        _locomotor.Velocity = Vector3.zero;
        _locomotor.HandleLocomotionEvent(
            new Oculus.Interaction.Locomotion.LocomotionEvent(
                0,
                new Pose(Vector3.zero, Quaternion.identity),
                Oculus.Interaction.Locomotion.LocomotionEvent.TranslationType.Absolute,
                Oculus.Interaction.Locomotion.LocomotionEvent.RotationType.Absolute
            )
        );
        yield return new WaitForEndOfFrame();
        yield return null;
        _locomotor.EnableMovement();
        NewRun();
        for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            Fade(1 - t / 0.3f);
            yield return null;
        }
        Fade(0);
    }

    private void Fade(float alpha)
    {
        if (_restartFade != null)
        {
            var color = _restartFade.color;
            color.a = alpha;
            _restartFade.color = color;
        }
    }
}
