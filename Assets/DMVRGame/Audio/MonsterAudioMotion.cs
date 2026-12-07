using UnityEngine;
using UnityEngine.AI;

public class MonsterAudioMotion : MonoBehaviour
{
    [SerializeField] private MonsterBrain _monster;
    [SerializeField] private NavMeshAgent _agent;
    private float _nextStep;
    private bool _hovering;

    private void Update()
    {
        bool active = _monster.EncounterActive && _monster.Health.Alive && _monster.TargetActive;
        if (_monster.Flying)
        {
            if (active && !_hovering)
            {
                GameplaySoundSignals.StartLoop(GameSound.BeholderHover, transform);
            }
            else if (!active && _hovering)
            {
                GameplaySoundSignals.StopLoops(transform);
            }
            _hovering = active;
        }
        else if (active && _agent.enabled && _agent.velocity.sqrMagnitude > 0.1f && Time.time >= _nextStep)
        {
            GameplaySoundSignals.Emit(GameSound.ChestStep, transform.position);
            _nextStep = Time.time + 0.6f;
        }
    }

    private void OnDisable()
    {
        GameplaySoundSignals.StopLoops(transform);
        _hovering = false;
    }
}
