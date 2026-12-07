using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(13100)]
public class CursorPlacementController : MonoBehaviour
{
    public enum Tool
    {
        None,
        Chest,
        Beholder,
        Trap,
        Poison,
        Boulder,
    }

    [SerializeField]
    private RealtimeAttackController _attacks;

    [SerializeField]
    private DungeonRunController _run;

    [SerializeField]
    private TrapPlacementController _traps;

    [SerializeField]
    private ScryingCameraController _scrying;

    [SerializeField]
    private UnityEngine.EventSystems.EventSystem _events;

    [SerializeField]
    private Material _previewMaterial;
    private InputAction _point,
        _click,
        _cancel;
    private Vector2 _pointer;
    private bool _pending;
    private int _selectedFrame;
    private UnityEngine.EventSystems.PointerEventData _pointerData;
    private readonly List<UnityEngine.EventSystems.RaycastResult> _uiHits =
        new List<UnityEngine.EventSystems.RaycastResult>();
    private LineRenderer _preview;
    private readonly Dictionary<Collider, PlacementSurface> _surfaces =
        new Dictionary<Collider, PlacementSurface>();
    public Tool Selected { get; private set; }
    public string Status { get; private set; } = "Select Chest, Beholder or Trap";

    private void Awake()
    {
        foreach (var room in _run.Rooms)
        foreach (var surface in room.GetComponentsInChildren<PlacementSurface>(true))
            _surfaces[surface.GetComponent<Collider>()] = surface;
        _point = new InputAction("Placement pointer", InputActionType.Value, "<Mouse>/position");
        _click = new InputAction("Place", InputActionType.Button, "<Mouse>/leftButton");
        _cancel = new InputAction("Cancel placement", InputActionType.Button);
        _cancel.AddBinding("<Mouse>/rightButton");
        _cancel.AddBinding("<Keyboard>/escape");
        _pointerData = new UnityEngine.EventSystems.PointerEventData(_events);
        var go = new GameObject("PC-only placement preview");
        go.transform.SetParent(transform, false);
        go.layer = 11;
        _preview = go.AddComponent<LineRenderer>();
        _preview.sharedMaterial = _previewMaterial;
        _preview.useWorldSpace = false;
        _preview.loop = true;
        _preview.widthMultiplier = 0.06f;
        _preview.positionCount = 32;
        _preview.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _preview.receiveShadows = false;
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI * 2 / 32;
            _preview.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.65f, 0.05f, Mathf.Sin(a) * 0.65f));
        }
        go.SetActive(false);
    }

    private void OnEnable()
    {
        _point.performed += OnPoint;
        _click.performed += OnClick;
        _cancel.performed += OnCancel;
        _point.Enable();
        _click.Enable();
        _cancel.Enable();
        _run.PlacementToolRequested += OnEnemyTool;
        _run.BeforeResetRun += Cancel;
        _scrying.RoomSelected += OnRoom;
    }

    private void OnDisable()
    {
        _point.performed -= OnPoint;
        _click.performed -= OnClick;
        _cancel.performed -= OnCancel;
        _point.Disable();
        _click.Disable();
        _cancel.Disable();
        _run.PlacementToolRequested -= OnEnemyTool;
        _run.BeforeResetRun -= Cancel;
        _scrying.RoomSelected -= OnRoom;
        Cancel();
    }

    private void OnDestroy()
    {
        _point.Dispose();
        _click.Dispose();
        _cancel.Dispose();
    }

    private void OnPoint(InputAction.CallbackContext context) =>
        _pointer = context.ReadValue<Vector2>();

    private void OnClick(InputAction.CallbackContext context) => _pending = true;

    private void OnCancel(InputAction.CallbackContext context)
    {
        if (Selected != Tool.None)
        {
            GameplaySoundSignals.Emit(GameSound.Cancel, Vector3.zero);
        }
        Cancel();
    }

    private void OnRoom(int room) => Cancel();

    private void OnEnemyTool(bool flying) => Select(flying ? Tool.Beholder : Tool.Chest);

    public void SelectTrap() => Select(Tool.Trap);
    public void SelectPoison() => Select(Tool.Poison);
    public void SelectBoulder() => Select(Tool.Boulder);

    public void Select(Tool tool)
    {
        Selected = tool;
        GameplaySoundSignals.Emit(GameSound.Select, Vector3.zero);
        _selectedFrame = Time.frameCount;
        _pending = false;
        Status = "Click floor to place " + tool + " - right-click/Esc cancels";
    }

    public void Cancel()
    {
        Selected = Tool.None;
        _pending = false;
        if (_preview != null)
            _preview.gameObject.SetActive(false);
        Status = "Select Chest, Beholder or Trap";
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus)
            Cancel();
    }

    public bool TryPointer(Vector2 pointer, out Vector3 position, out string reason)
    {
        position = Vector3.zero;
        reason = "";
        if (Selected == Tool.None)
        {
            reason = "Select a placement tool";
            return false;
        }
        if (!_scrying.pcCamera.pixelRect.Contains(pointer))
        {
            reason = "Outside PC camera";
            return false;
        }
        _pointerData.position = pointer;
        _uiHits.Clear();
        _events.RaycastAll(_pointerData, _uiHits);
        if (_uiHits.Count > 0)
        {
            reason = "Pointer over UI";
            return false;
        }
        var ray = _scrying.pcCamera.ScreenPointToRay(pointer);
        if (!Physics.Raycast(ray, out var hit, 500, 1, QueryTriggerInteraction.Ignore))
        {
            reason = "Aim at floor";
            return false;
        }
        position = hit.point;
        _surfaces.TryGetValue(hit.collider, out var surface);
        if (surface == null || Vector3.Dot(hit.normal, Vector3.up) < 0.9f)
        {
            reason = "Not a room floor";
            return false;
        }
        int index = _scrying.SelectedRoomIndex;
        if (surface.Room != _run.Rooms[index])
        {
            reason = "Wrong room floor";
            return false;
        }
        if (Selected == Tool.Poison)
            return _attacks.ValidatePoison(index, hit.point, out position, out reason);
        if (Selected == Tool.Boulder)
            return _attacks.ValidateBoulder(index, hit.point, out _, out _, out reason);
        return Selected == Tool.Trap
            ? _traps.Validate(index, hit.point, out position, out reason)
            : _run.ValidateEnemyPlacement(
                index,
                Selected == Tool.Beholder,
                hit.point,
                out position,
                out reason
            );
    }

    private void LateUpdate()
    {
        if (!_run.Playing)
        {
            Cancel();
            return;
        }
        if (Selected == Tool.None || Mouse.current == null)
        {
            _pending = false;
            _preview.gameObject.SetActive(false);
            return;
        }
        bool valid = TryPointer(_pointer, out var point, out var reason);
        _preview.gameObject.SetActive(reason != "Pointer over UI" && reason != "Outside PC camera");
        _preview.transform.position = point;
        if (Selected == Tool.Boulder && _attacks.Geometry.Boulder(
            _run.Rooms[_scrying.SelectedRoomIndex], point, _attacks.BoulderRadius,
            out var laneStart, out var laneEnd, out _))
        {
            _preview.useWorldSpace = true;
            _preview.loop = false;
            _preview.positionCount = 5;
            var direction = (laneEnd - laneStart).normalized;
            var side = Vector3.Cross(Vector3.up, direction);
            var tip = laneEnd + Vector3.up * 0.07f;
            _preview.SetPosition(0, laneStart + Vector3.up * 0.07f);
            _preview.SetPosition(1, tip);
            _preview.SetPosition(2, tip - direction * 0.8f + side * 0.5f);
            _preview.SetPosition(3, tip);
            _preview.SetPosition(4, tip - direction * 0.8f - side * 0.5f);
        }
        else
        {
            _preview.useWorldSpace = false;
            _preview.loop = true;
            _preview.positionCount = 32;
            float radius = Selected == Tool.Poison ? _attacks.PoisonRadius : 0.65f;
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI * 2 / 32;
                _preview.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.05f, Mathf.Sin(angle) * radius));
            }
        }
        _preview.startColor = _preview.endColor = valid ? Color.green : Color.red;
        Status = Selected + ": " + (valid ? (Selected == Tool.Boulder ? "Click to choose lane" : "Click floor") : reason)
            + " | right-click/Esc cancels";
        if (_pending)
        {
            _pending = false;
            if (Time.frameCount <= _selectedFrame + 1)
            {
                return;
            }
            if (!valid)
            {
                if (reason != "Pointer over UI" && reason != "Outside PC camera")
                {
                    GameplaySoundSignals.Emit(GameSound.Reject, Vector3.zero);
                }
                return;
            }
            bool placed;
            if (Selected == Tool.Poison)
                placed = _attacks.TryCastPoison(_scrying.SelectedRoomIndex, point, out reason);
            else if (Selected == Tool.Boulder)
                placed = _attacks.TryCastBoulder(_scrying.SelectedRoomIndex, point, out reason);
            else if (Selected == Tool.Trap)
                placed = _traps.TryPlace(_scrying.SelectedRoomIndex, point, out reason);
            else
                placed = _run.TryPlaceEnemy(_scrying.SelectedRoomIndex, Selected == Tool.Beholder, point, out reason);
            GameplaySoundSignals.Emit(placed ? GameSound.Confirm : GameSound.Reject, Vector3.zero);
            Status = reason;
        }
    }
}
