using System;
using UnityEngine;

public static class CombatSignals
{
    public static event Action<string, Vector3, Color> Feedback;

    public static void Show(string text, Vector3 point, Color color) =>
        Feedback?.Invoke(text, point, color);
}

public class Health : MonoBehaviour
{
    [SerializeField, Min(1)]
    private float _maximum = 100;

    public float Maximum => _maximum;
    public float Current { get; private set; }
    public bool Alive => Current > 0;
    public bool Damageable { get; set; } = true;
    public event Action<Health> Changed;
    public event Action<Health> Died;
    public event Action<float, Vector3> Damaged;

    private void Awake() => ResetHealth();

    public void ResetHealth()
    {
        Current = _maximum;
        Damageable = true;
        Changed?.Invoke(this);
    }

    public bool Damage(float amount, Vector3 point)
    {
        if (!Damageable || !Alive || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount))
            return false;
        Current = Mathf.Max(0, Current - amount);
        Damaged?.Invoke(amount, point);
        Changed?.Invoke(this);
        if (!Alive)
        {
            Damageable = false;
            Died?.Invoke(this);
        }
        return true;
    }

    public bool Heal(float amount)
    {
        if (
            !Alive
            || amount <= 0
            || float.IsNaN(amount)
            || float.IsInfinity(amount)
            || Current >= _maximum
        )
            return false;
        Current = Mathf.Min(_maximum, Current + amount);
        Changed?.Invoke(this);
        return true;
    }
}
