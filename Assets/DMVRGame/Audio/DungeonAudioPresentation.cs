using UnityEngine;

[DefaultExecutionOrder(14000)]
public class DungeonAudioPresentation : MonoBehaviour
{
    [SerializeField] private GameAudio _audio;
    [SerializeField] private DungeonRunController _run;
    [SerializeField] private CursorPlacementController _cursor;
    [SerializeField] private RealtimeAttackController _attacks;
    [SerializeField] private TrapPlacementController _traps;
    private Vector3 _previousFeet;
    private bool _sampleValid;
    private bool _grounded;
    private float _stride;
    private float _lastStep;
    private float _airborneAt;
    private int _revision;
    private CursorPlacementController.Tool _lastTool;
    private float _lastCooldown;

    private void OnEnable()
    {
        _run.BeforeResetRun += ResetAudio;
        _run.ResetRun += StartRun;
        _run.StateChanged += OnState;
        _run.Player.PlayerHealth.Damaged += OnPlayerDamaged;
        foreach (var room in _run.Rooms)
        {
            room.WhenCleared += OnRoomCleared;
        }
    }

    private void OnDisable()
    {
        _run.BeforeResetRun -= ResetAudio;
        _run.ResetRun -= StartRun;
        _run.StateChanged -= OnState;
        _run.Player.PlayerHealth.Damaged -= OnPlayerDamaged;
        foreach (var room in _run.Rooms)
        {
            room.WhenCleared -= OnRoomCleared;
        }
        ResetAudio();
    }

    private void ResetAudio()
    {
        _audio.StopAll();
        _sampleValid = false;
        _stride = 0;
        _lastCooldown = 0;
        _lastTool = CursorPlacementController.Tool.None;
    }

    private void StartRun()
    {
        _audio.Play(GameSound.RunStart, Vector3.zero);
    }

    private void OnState(DungeonRunController.RunState state)
    {
        if (state == DungeonRunController.RunState.Playing)
        {
            return;
        }
        ResetAudio();
        if (state == DungeonRunController.RunState.Won)
        {
            _audio.Play(GameSound.AdventurerWins, Vector3.zero);
        }
        else if (state == DungeonRunController.RunState.Defeated)
        {
            _audio.Play(GameSound.DungeonMasterWins, Vector3.zero);
        }
    }

    private void OnPlayerDamaged(float amount, Vector3 position)
    {
        _audio.Play(GameSound.PlayerHurt, position);
    }

    private void OnRoomCleared(DungeonRoom room)
    {
        _audio.Play(GameSound.RoomClear, Vector3.zero);
        _audio.Play(GameSound.Gate, room.GatePosition);
    }

    private void LateUpdate()
    {
        if (!_run.Playing)
        {
            return;
        }
        bool combat = _run.LivingCount > 0;
        _audio.SetLoop(GameSound.Exploration, transform, combat ? 0 : 1);
        _audio.SetLoop(GameSound.Encounter, transform, combat ? 1 : 0);
        var target = _run.Player.GameplayTarget;
        bool heartbeat = target.Valid && _run.Player.PlayerHealth.Current > 0
            && _run.Player.PlayerHealth.Current < _run.Player.PlayerHealth.Maximum * 0.25f;
        _audio.SetLoop(GameSound.Heartbeat, _run.Player.Head, heartbeat ? 1 : 0);
        UpdateFootsteps(target);
        UpdateCooldown();
    }

    private void UpdateFootsteps(PlayerTargetSnapshot target)
    {
        if (!target.Valid || target.Discontinuous || !_sampleValid || target.Revision != _revision)
        {
            _sampleValid = target.Valid && !target.Discontinuous;
            _previousFeet = target.Feet;
            _revision = target.Revision;
            _grounded = target.Grounded;
            _stride = 0;
            return;
        }
        Vector3 movement = target.Feet - _previousFeet;
        movement.y = 0;
        _previousFeet = target.Feet;
        if (movement.magnitude > 0.75f)
        {
            _stride = 0;
            return;
        }
        if (!target.Grounded && _grounded)
        {
            _airborneAt = Time.time;
        }
        if (target.Grounded && !_grounded && Time.time - _airborneAt > 0.15f)
        {
            _audio.Play(GameSound.Land, target.Feet);
        }
        _grounded = target.Grounded;
        if (!target.Grounded)
        {
            _stride = 0;
            return;
        }
        // Suppress tiny positional jitter and head motion while standing still.
        if (movement.magnitude < 0.15f * Time.deltaTime)
        {
            return;
        }
        _stride += movement.magnitude;
        if (_stride >= 0.8f && Time.time - _lastStep >= 0.28f)
        {
            _audio.Play(GameSound.Footstep, target.Feet);
            _lastStep = Time.time;
            _stride = 0;
        }
    }

    private void UpdateCooldown()
    {
        var tool = _cursor.Selected;
        float remaining = tool == CursorPlacementController.Tool.Poison ? _attacks.PoisonCooldownRemaining
            : tool == CursorPlacementController.Tool.Boulder ? _attacks.BoulderCooldownRemaining
            : tool == CursorPlacementController.Tool.Trap ? _traps.CooldownRemaining
            : tool == CursorPlacementController.Tool.None ? 0 : _run.CooldownRemaining;
        if (tool == _lastTool && tool != CursorPlacementController.Tool.None && _lastCooldown > 0 && remaining <= 0)
        {
            _audio.Play(GameSound.Ready, Vector3.zero);
        }
        _lastCooldown = remaining;
        _lastTool = tool;
    }
}
