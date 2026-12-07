using UnityEngine;

[DefaultExecutionOrder(12500)]
public class FloorTrap : MonoBehaviour
{
    [SerializeField]
    private float _damage = 15;

    [SerializeField]
    private float _radius = 0.65f;

    [SerializeField]
    private float _armDelay = 1;

    [SerializeField]
    private Material _markerMaterial;
    private DungeonRunController _run;
    private DungeonRoom _room;
    private float _armTime;
    private Vector3 _previousFeet;
    private int _revision;
    private bool _sampleValid;
    private bool _consumed;
    public float Radius => _radius;
    public bool Consumed => _consumed;
    public DungeonRoom Room => _room;

    public void Initialize(DungeonRunController run, DungeonRoom room)
    {
        _run = run;
        _room = room;
        _armTime = Time.time + _armDelay;
        room.WhenCleared += OnRoomCleared;
        var go = new GameObject("PC-only trap footprint");
        go.transform.SetParent(transform, false);
        go.layer = 11;
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = _markerMaterial;
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = 0.07f;
        line.positionCount = 32;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2 / 32;
            line.SetPosition(
                i,
                new Vector3(Mathf.Cos(angle) * _radius, 0.05f, Mathf.Sin(angle) * _radius)
            );
        }
    }

    private void OnRoomCleared(DungeonRoom room)
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (_room != null)
        {
            _room.WhenCleared -= OnRoomCleared;
        }
    }

    private void LateUpdate()
    {
        if (
            _run == null
            || _consumed
            || !_run.Playing
            || !_room.Visited
            || _room.Cleared
            || Time.time < _armTime
        )
        {
            _sampleValid = false;
            return;
        }
        var target = _run.Player.GameplayTarget;
        if (!target.Valid || !target.Grounded || !_room.Contains(target.Feet))
        {
            _sampleValid = false;
            return;
        }
        bool swept =
            _sampleValid
            && !target.Discontinuous
            && target.Revision == _revision
            && Vector3.Distance(target.Feet, _previousFeet) < 0.75f;
        Vector3 sweepStart = swept ? _previousFeet : target.Feet;
        Vector3 sweepEnd = target.Feet;
        sweepStart.y = transform.position.y;
        sweepEnd.y = transform.position.y;
        Vector3 sweepDelta = sweepEnd - sweepStart;
        float closestFraction =
            sweepDelta.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(
                    Vector3.Dot(transform.position - sweepStart, sweepDelta)
                    / sweepDelta.sqrMagnitude
                )
                : 0;
        Vector3 closestPoint = sweepStart + sweepDelta * closestFraction;
        bool hit = Vector3.Distance(closestPoint, transform.position) <= _radius;
        _previousFeet = target.Feet;
        _revision = target.Revision;
        _sampleValid = true;
        if (!hit)
        {
            return;
        }

        _consumed = true;
        GameplaySoundSignals.Emit(GameSound.Trap, transform.position);
        _run.Player.ReceiveEnvironmentalDamage(_damage, transform.position);
        CombatSignals.Show(
            "TRAP!",
            transform.position + Vector3.up * 0.7f,
            new Color(1, 0.2f, 0.15f)
        );
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
