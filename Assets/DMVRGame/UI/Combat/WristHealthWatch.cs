using UnityEngine;

public class WristHealthWatch : MonoBehaviour
{
    [SerializeField]
    private Health _health;

    [SerializeField]
    private LineRenderer _healthRing;

    [SerializeField]
    private float _ringRadius = 0.027f;

    [SerializeField]
    private int _ringSegments = 64;

    private void OnEnable()
    {
        _health.Changed += UpdateHealth;
        UpdateHealth(_health);
    }

    private void OnDisable()
    {
        _health.Changed -= UpdateHealth;
    }

    private void UpdateHealth(Health health)
    {
        float fraction = Mathf.Clamp01(health.Current / health.Maximum);
        int segments = Mathf.CeilToInt(_ringSegments * fraction);
        _healthRing.positionCount = segments == 0 ? 0 : segments + 1;

        for (int i = 0; i <= segments && segments > 0; i++)
        {
            float angle = Mathf.PI * 2f * fraction * i / segments;
            _healthRing.SetPosition(
                i,
                new Vector3(Mathf.Sin(angle) * _ringRadius, 0f, Mathf.Cos(angle) * _ringRadius)
            );
        }
    }
}
