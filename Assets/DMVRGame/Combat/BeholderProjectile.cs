using UnityEngine;

[DefaultExecutionOrder(11500)]
public class BeholderProjectile : MonoBehaviour
{
    [SerializeField]
    private float _speed = 6;

    [SerializeField]
    private float _lifetime = 4;

    [SerializeField]
    private float _radius = 0.12f;

    [SerializeField]
    private float _targetRadius = 0.3f;

    private MonsterBrain _owner;
    private VRCombatRig _target;
    private Vector3 _direction;
    private float _damage;
    private float _expires;
    private LayerMask _walls;

    public void Launch(MonsterBrain owner, VRCombatRig target, Vector3 direction, float damage, LayerMask walls)
    {
        _owner = owner;
        _target = target;
        _direction = direction.normalized;
        _damage = damage;
        _walls = walls;
        _expires = Time.time + _lifetime;
        transform.rotation = Quaternion.LookRotation(_direction);
    }

    private void LateUpdate()
    {
        if (_owner == null || !_owner.EncounterActive || !_owner.Health.Alive
            || _target == null || !_target.Playing || !_target.GameplayTarget.Valid
            || Time.time >= _expires)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 from = transform.position;
        float distance = _speed * Time.deltaTime;
        if (distance <= 0)
            return;

        // Clip the sweep at the first wall so a player behind it cannot be hit.
        bool wall = Physics.SphereCast(from, _radius, _direction, out var hit,
            distance, _walls, QueryTriggerInteraction.Ignore);
        if (Physics.CheckSphere(from, _radius, _walls, QueryTriggerInteraction.Ignore))
        {
            Destroy(gameObject);
            return;
        }
        if (wall)
            distance = hit.distance;
        Vector3 to = from + _direction * distance;
        if (_target.Blocks(from, to))
        {
            _target.ReportBlock(to);
            Destroy(gameObject);
            return;
        }

        Vector3 hurt = _target.GameplayTarget.Hurt;
        float along = Mathf.Clamp(Vector3.Dot(hurt - from, _direction), 0, distance);
        Vector3 closest = from + _direction * along;
        float reach = _radius + _targetRadius;
        if ((hurt - closest).sqrMagnitude <= reach * reach)
        {
            // Preserve the existing shield, protection buffs and damage validation.
            _target.ReceiveAttack(_damage, closest - _direction * _radius, reach + _radius);
            GameplaySoundSignals.Emit(GameSound.ProjectileImpact, closest);
            Destroy(gameObject);
            return;
        }

        transform.position = to;
        if (wall)
        {
            GameplaySoundSignals.Emit(GameSound.ProjectileImpact, transform.position);
            Destroy(gameObject);
        }
    }
}
