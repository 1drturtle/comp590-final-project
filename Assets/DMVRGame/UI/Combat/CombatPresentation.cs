using UnityEngine;

[DefaultExecutionOrder(13000)]
public class CombatPresentation : MonoBehaviour
{
    [SerializeField]
    private DungeonRunController _run;

    [SerializeField]
    private RandomPickupSpawner _pickups;

    [SerializeField]
    private ScryingCameraController _scrying;

    [SerializeField]
    private Camera _pcCamera;

    [SerializeField]
    private Camera _vrCamera;

    [SerializeField]
    private Font _font;

    [SerializeField]
    private UnityEngine.UI.Text _pcStatus;

    [SerializeField]
    private RectTransform _pcHealthFill;

    [SerializeField]
    private UnityEngine.UI.Button _chestButton;

    [SerializeField]
    private UnityEngine.UI.Button _beholderButton;

    [SerializeField]
    private UnityEngine.UI.Button _restartButton;

    [SerializeField]
    private UnityEngine.UI.Button _trapButton;

    [SerializeField]
    private CursorPlacementController _placement;

    [SerializeField]
    private TrapPlacementController _traps;

    [Header("Realtime attacks")]
    [SerializeField] private RealtimeAttackController _attacks;
    [SerializeField] private UnityEngine.UI.Button _poisonButton;
    [SerializeField] private UnityEngine.UI.Button _boulderButton;
    [SerializeField] private UnityEngine.UI.Text _attackStatus;

    [SerializeField]
    private int _indicatorCapacity = 64;

    [SerializeField]
    private int _numberCapacity = 24;

    private sealed class Display
    {
        public Transform Root;
        public UnityEngine.UI.Text Text;
        public RectTransform Fill;
    }

    private sealed class Indicator
    {
        public MonsterBrain Enemy;
        public Pickup Pickup;
        public Display[] Views;
        public float LastHealth = -1;
        public bool LastTelegraph;
    }

    private sealed class Number
    {
        public Display[] Views;
        public bool Active;
        public Vector3 Origin;
        public Vector3 Drift;
        public float Start;
    }

    private Indicator[] _indicators;
    private Number[] _numbers;
    private int _numberIndex;
    private float _nextHUD;
    private Camera[] _cameras;

    private void Awake()
    {
        _cameras = new[] { _pcCamera, _vrCamera };
        _indicators = new Indicator[_indicatorCapacity];
        _numbers = new Number[_numberCapacity];
        for (int i = 0; i < _indicators.Length; i++)
            _indicators[i] = new Indicator { Views = MakePair(true) };
        for (int i = 0; i < _numbers.Length; i++)
            _numbers[i] = new Number { Views = MakePair(false) };
        _chestButton.onClick.AddListener(_run.SpawnChest);
        _beholderButton.onClick.AddListener(_run.SpawnBeholder);
        _restartButton.onClick.AddListener(_run.RestartEntireRun);
        _trapButton.onClick.AddListener(_placement.SelectTrap);
        if (_poisonButton != null) _poisonButton.onClick.AddListener(_placement.SelectPoison);
        if (_boulderButton != null) _boulderButton.onClick.AddListener(_placement.SelectBoulder);
        if (_poisonButton != null) _poisonButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Poison";
        if (_boulderButton != null) _boulderButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Boulder";
        _chestButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Chest";
        _beholderButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Beholder";
        _trapButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Trap";
        _restartButton.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Restart Run";
    }

    private void OnEnable()
    {
        CombatSignals.Feedback += ShowNumber;
        _run.EnemySpawned += AddEnemy;
        _run.BeforeResetRun += Clear;
        _pickups.PickupSpawned += AddPickup;
    }

    private void OnDisable()
    {
        CombatSignals.Feedback -= ShowNumber;
        _run.EnemySpawned -= AddEnemy;
        _run.BeforeResetRun -= Clear;
        _pickups.PickupSpawned -= AddPickup;
    }

    private void OnDestroy()
    {
        _chestButton.onClick.RemoveListener(_run.SpawnChest);
        _beholderButton.onClick.RemoveListener(_run.SpawnBeholder);
        _restartButton.onClick.RemoveListener(_run.RestartEntireRun);
        _trapButton.onClick.RemoveListener(_placement.SelectTrap);
        if (_poisonButton != null) _poisonButton.onClick.RemoveListener(_placement.SelectPoison);
        if (_boulderButton != null) _boulderButton.onClick.RemoveListener(_placement.SelectBoulder);
    }

    private void AddEnemy(MonsterBrain enemy)
    {
        foreach (var slot in _indicators)
            if (slot.Enemy == null && slot.Pickup == null)
            {
                slot.Enemy = enemy;
                slot.LastHealth = -1;
                Activate(slot.Views, true);
                return;
            }
    }

    private void AddPickup(Pickup pickup)
    {
        foreach (var slot in _indicators)
            if (slot.Enemy == null && slot.Pickup == null)
            {
                slot.Pickup = pickup;
                Activate(slot.Views, true);
                foreach (var v in slot.Views)
                    v.Text.text = pickup.Label;
                return;
            }
    }

    private void Clear()
    {
        foreach (var slot in _indicators)
        {
            slot.Enemy = null;
            slot.Pickup = null;
            Activate(slot.Views, false);
        }
        foreach (var n in _numbers)
        {
            n.Active = false;
            Activate(n.Views, false);
        }
    }

    private void ShowNumber(string text, Vector3 point, Color color)
    {
        var slot = _numbers[_numberIndex++ % _numbers.Length];
        slot.Active = true;
        slot.Origin = point;
        slot.Start = Time.time;
        slot.Drift = new Vector3(Random.Range(-0.35f, 0.35f), 0.8f, Random.Range(-0.1f, 0.1f));
        Activate(slot.Views, true);
        foreach (var v in slot.Views)
        {
            v.Text.text = text;
            v.Text.color = color;
        }
    }

    private static void Activate(Display[] views, bool value)
    {
        foreach (var view in views)
            view.Root.gameObject.SetActive(value);
    }

    private void LateUpdate()
    {
        var player = _run.Player;
        foreach (var slot in _indicators)
        {
            if (slot.Enemy != null && slot.Enemy.Health.Alive)
            {
                var enemy = slot.Enemy;
                Face(slot.Views, enemy.IndicatorPoint);
                slot.Views[0]
                    .Root.gameObject.SetActive(
                        enemy.Room == _run.Rooms[_scrying.SelectedRoomIndex]
                    );
                slot.Views[1].Root.gameObject.SetActive(enemy.EncounterActive);
                float fraction = enemy.Health.Current / enemy.Health.Maximum;
                string label = null;
                if (
                    slot.LastHealth != enemy.Health.Current
                    || slot.LastTelegraph != enemy.Telegraphing
                )
                {
                    slot.LastHealth = enemy.Health.Current;
                    slot.LastTelegraph = enemy.Telegraphing;
                    label = enemy.Telegraphing
                        ? "ATTACK!"
                        : (enemy.Flying ? "BEHOLDER" : "CHEST")
                            + "  "
                            + Mathf.CeilToInt(enemy.Health.Current)
                            + " / "
                            + enemy.Health.Maximum;
                }
                foreach (var v in slot.Views)
                {
                    v.Fill.gameObject.SetActive(true);
                    v.Fill.localScale = new Vector3(fraction, 1, 1);
                    if (label != null)
                        v.Text.text = label;
                }
            }
            else if (slot.Pickup != null && slot.Pickup.gameObject.activeInHierarchy)
            {
                Face(slot.Views, slot.Pickup.transform.position + Vector3.up * 0.45f);
                foreach (var v in slot.Views)
                    v.Fill.gameObject.SetActive(false);
            }
            else
            {
                slot.Enemy = null;
                slot.Pickup = null;
                Activate(slot.Views, false);
            }
        }
        foreach (var slot in _numbers)
        {
            if (!slot.Active)
                continue;
            float t = (Time.time - slot.Start) / 0.85f;
            if (t >= 1)
            {
                slot.Active = false;
                Activate(slot.Views, false);
                continue;
            }
            Face(slot.Views, slot.Origin + slot.Drift * t);
            foreach (var v in slot.Views)
            {
                var color = v.Text.color;
                color.a = 1 - t;
                v.Text.color = color;
                v.Root.localScale =
                    Vector3.one
                    * (0.005f * (1 + Mathf.Sin(Mathf.Clamp01(t * 4) * Mathf.PI) * 0.35f));
            }
        }
        if (Time.unscaledTime < _nextHUD)
            return;
        _nextHUD = Time.unscaledTime + 0.1f;
        float hp = player.PlayerHealth.Current / player.PlayerHealth.Maximum;
        _pcHealthFill.localScale = new Vector3(hp, 1, 1);
        string buffs =
            (
                player.Buffs.DamageSeconds > 0
                    ? "  SWORD " + Mathf.CeilToInt(player.Buffs.DamageSeconds) + "s"
                    : ""
            )
            + (
                player.Buffs.ProtectionSeconds > 0
                    ? "  ARMOR " + Mathf.CeilToInt(player.Buffs.ProtectionSeconds) + "s"
                    : ""
            );
        string progress =
            "Room "
            + (_run.ActiveRoomIndex + 1)
            + " / 10: "
            + _run.Rooms[_run.ActiveRoomIndex].Title;
        string health =
            "HP "
            + Mathf.CeilToInt(player.PlayerHealth.Current)
            + " / "
            + player.PlayerHealth.Maximum
            + buffs;
        if (_run.Playing)
        {
            int observed = _scrying.SelectedRoomIndex;
            var room = _run.Rooms[observed];
            var target = player.GameplayTarget;
            string trackingWarning = target.Valid ? "" : "\nWAITING FOR HEADSET";
            string grace =
                _run.ActiveRoomIndex == 0
                    ? "Exit opens in " + _run.GraceRemaining.ToString("F1") + "s"
                    : (
                        _run.LivingCount == 0 && !_run.Rooms[_run.ActiveRoomIndex].Cleared
                            ? "Waiting for PC player to place a monster"
                            : "Defeat all monsters: " + _run.LivingCount + " remaining"
                    );
            string warning =
                room.TrapPlacements > 0 && room.EnemyPlacements == 0
                    ? "\nPlace a monster to unlock this room"
                    : "";
            _pcStatus.text =
                health
                + "\nPlayer room "
                + (_run.ActiveRoomIndex + 1)
                + " | View "
                + (observed + 1)
                + ": "
                + room.Title
                + trackingWarning
                + "\n"
                + grace
                + "\nEnemies "
                + room.EnemyPlacements
                + "/3\nTraps "
                + room.TrapPlacements
                + "/3\n"
                + _run.SpawnStatus(observed)
                + "\n"
                + _placement.Status
                + warning;
        }
        else
        {
            string result =
                _run.State == DungeonRunController.RunState.Won ? "VICTORY! Crown reached"
                : _run.State == DungeonRunController.RunState.Defeated
                    ? "DEFEATED - return to room 1"
                : "Restarting dungeon...";
            _pcStatus.text = result + "\nRestart Entire Run to begin again.";
        }
        bool canSpawn = _run.CanSpawn(_scrying.SelectedRoomIndex);
        _chestButton.interactable = canSpawn;
        _beholderButton.interactable = canSpawn;
        _trapButton.interactable = _traps.CanPlace(_scrying.SelectedRoomIndex);
        _chestButton.image.color =
            _placement.Selected == CursorPlacementController.Tool.Chest
                ? new Color(0.65f, 0.35f, 0.8f)
                : new Color(0.45f, 0.24f, 0.57f);
        _beholderButton.image.color =
            _placement.Selected == CursorPlacementController.Tool.Beholder
                ? new Color(0.65f, 0.35f, 0.8f)
                : new Color(0.45f, 0.24f, 0.57f);
        _trapButton.image.color =
            _placement.Selected == CursorPlacementController.Tool.Trap
                ? new Color(0.65f, 0.35f, 0.8f)
                : new Color(0.45f, 0.24f, 0.57f);
        if (_attacks != null && _poisonButton != null && _boulderButton != null)
        {
            _poisonButton.interactable = _attacks.CanCast(false);
            _boulderButton.interactable = _attacks.CanCast(true);
            _poisonButton.image.color = _placement.Selected == CursorPlacementController.Tool.Poison
                ? new Color(0.35f, 0.7f, 0.3f) : new Color(0.2f, 0.4f, 0.18f);
            _boulderButton.image.color = _placement.Selected == CursorPlacementController.Tool.Boulder
                ? new Color(0.7f, 0.55f, 0.3f) : new Color(0.4f, 0.3f, 0.18f);
            if (_attackStatus != null)
                _attackStatus.text = "LIVE ATTACKS — active room only\nPoison: " + _attacks.Status(false)
                    + " | Boulder: " + _attacks.Status(true);
        }
        _restartButton.gameObject.SetActive(!_run.Playing);
        _restartButton.interactable = _run.State != DungeonRunController.RunState.Restarting;
    }

    private void Face(Display[] views, Vector3 point)
    {
        for (int i = 0; i < views.Length; i++)
        {
            views[i].Root.position = point;
            views[i].Root.rotation = _cameras[i].transform.rotation;
        }
    }

    private Display[] MakePair(bool bar)
    {
        var views = new Display[2];
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject(
                bar ? "World combat label" : "Cartoon damage number",
                typeof(RectTransform),
                typeof(Canvas)
            );
            go.transform.SetParent(transform);
            go.layer = i == 0 ? 11 : 12;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(230, 60);
            rect.localScale = Vector3.one * 0.004f;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var textGO = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(UnityEngine.UI.Text),
                typeof(UnityEngine.UI.Outline)
            );
            textGO.transform.SetParent(go.transform, false);
            textGO.layer = go.layer;
            var text = textGO.GetComponent<UnityEngine.UI.Text>();
            text.font = _font;
            text.fontSize = bar ? 22 : 40;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            var tr = (RectTransform)textGO.transform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var outline = textGO.GetComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.08f, 0.02f, 0.1f, 1);
            outline.effectDistance = new Vector2(2, -2);
            var display = new Display { Root = rect, Text = text };
            if (bar)
            {
                var bg = new GameObject(
                    "Health background",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image)
                );
                bg.transform.SetParent(go.transform, false);
                bg.layer = go.layer;
                var b = (RectTransform)bg.transform;
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 0);
                b.anchoredPosition = new Vector2(0, -3);
                b.sizeDelta = new Vector2(200, 8);
                bg.GetComponent<UnityEngine.UI.Image>().color = new Color(0.12f, 0.05f, 0.15f);
                bg.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                var fill = new GameObject(
                    "Health fill",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image)
                );
                fill.transform.SetParent(bg.transform, false);
                fill.layer = go.layer;
                var f = (RectTransform)fill.transform;
                f.anchorMin = f.anchorMax = new Vector2(0, 0.5f);
                f.pivot = new Vector2(0, 0.5f);
                f.sizeDelta = new Vector2(200, 8);
                fill.GetComponent<UnityEngine.UI.Image>().color = new Color(0.9f, 0.15f, 0.3f);
                fill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                display.Fill = f;
            }
            go.SetActive(false);
            views[i] = display;
        }
        return views;
    }
}
