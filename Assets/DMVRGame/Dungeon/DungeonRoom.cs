using UnityEngine;

public class DungeonRoom : MonoBehaviour
{
    [SerializeField]
    private string _title;

    [SerializeField]
    private Bounds _bounds;

    [SerializeField]
    private Bounds _outgoingCorridor;

    [SerializeField]
    private GameObject _gate;

    [SerializeField]
    private Transform[] _spawns;

    [SerializeField]
    private Transform[] _pickups;

    [SerializeField]
    private Transform[] _views;

    [SerializeField]
    private Bounds[] _trapSafeZones = new Bounds[0];
    [Header("Realtime boulder path")]
    [SerializeField]
    private Transform _boulderEntrance;

    [SerializeField]
    private Transform _boulderExit;

    public Transform BoulderEntrance => _boulderEntrance;
    public Transform BoulderExit => _boulderExit;

    public Bounds[] TrapSafeZones => _trapSafeZones;

    public void SetTrapSafeZones(Bounds[] zones) => _trapSafeZones = zones;

    public string Title => _title;
    public Vector3 GatePosition => _gate != null ? _gate.transform.position : _bounds.center;
    public Bounds RoomBounds => _bounds;
    public Bounds CorridorBounds => _outgoingCorridor;
    public Transform[] Spawns => _spawns;
    public Transform[] PickupSockets => _pickups;
    public Transform[] Views => _views;
    public bool Cleared { get; private set; }
    public bool Visited { get; set; }
    public int EnemyPlacements { get; set; }
    public int TrapPlacements { get; set; }
    public event System.Action<DungeonRoom> WhenCleared;

    public void ResetRoom()
    {
        Visited = false;
        EnemyPlacements = 0;
        TrapPlacements = 0;
        SetCleared(false);
    }

    public bool Contains(Vector3 p)
    {
        p.y = _bounds.center.y;
        return _bounds.Contains(p);
    }

    public void SetCleared(bool value)
    {
        bool changed = Cleared != value;
        Cleared = value;
        if (_gate != null)
            _gate.SetActive(!value);
        if (changed && value)
            WhenCleared?.Invoke(this);
    }

    public void Configure(
        string title,
        Bounds bounds,
        Bounds corridor,
        GameObject gate,
        Transform[] spawns,
        Transform[] pickups,
        Transform[] views
    )
    {
        _title = title;
        _bounds = bounds;
        _outgoingCorridor = corridor;
        _gate = gate;
        _spawns = spawns;
        _pickups = pickups;
        _views = views;
    }
}
