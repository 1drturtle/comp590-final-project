using UnityEngine;

public class Pickup : MonoBehaviour
{
    public enum Kind
    {
        Heal,
        Damage,
        Protection,
    }

    [SerializeField]
    private Kind _kind;

    [SerializeField]
    private float _healAmount = 25;

    [SerializeField]
    private float _collectRadius = 1.25f;

    [SerializeField]
    private LayerMask _walls = 1;
    private DungeonRunController _run;
    private DungeonRoom _room;
    private Vector3 _base;
    private bool _consumed;
    public string Label =>
        _kind == Kind.Heal ? "HEAL +25"
        : _kind == Kind.Damage ? "SWORD BOOST"
        : "PROTECTION";

    public void Initialize(DungeonRunController run, DungeonRoom room)
    {
        _run = run;
        _room = room;
        _base = transform.position;
    }

    private void Update()
    {
        if (_run == null || !_run.Playing || _consumed)
            return;
        transform.position = _base + Vector3.up * (Mathf.Sin(Time.time * 2) * 0.1f);
        transform.Rotate(0, Time.deltaTime * 35, 0, Space.World);
        var player = _run.Player;
        var target = player.GameplayTarget;
        if (
            !target.Valid
            || !_room.Contains(target.Feet)
            || Vector3.Distance(target.Hurt, transform.position) > _collectRadius
        )
            return;
        if (
            Physics.Linecast(
                target.Hurt,
                transform.position,
                _walls,
                QueryTriggerInteraction.Ignore
            )
        )
            return;
        if (_kind == Kind.Heal && !player.PlayerHealth.Heal(_healAmount))
            return;
        if (_kind == Kind.Damage)
            player.Buffs.GrantDamage();
        if (_kind == Kind.Protection)
            player.Buffs.GrantProtection();
        _consumed = true;
        GameplaySoundSignals.Emit(_kind == Kind.Heal ? GameSound.Heal
            : _kind == Kind.Damage ? GameSound.DamageBoost : GameSound.Protection, transform.position);
        CombatSignals.Show(
            Label,
            transform.position,
            _kind == Kind.Heal ? Color.green : Color.cyan
        );
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
