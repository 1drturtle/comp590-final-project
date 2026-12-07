using UnityEngine;

public class PlayerBuffs : MonoBehaviour
{
    [SerializeField]
    private float _duration = 20;

    [SerializeField]
    private float _damageMultiplier = 1.5f;

    [SerializeField]
    private float _protectionMultiplier = 0.5f;
    public bool Playing { get; set; }
    public float DamageSeconds { get; private set; }
    public float ProtectionSeconds { get; private set; }
    public float DamageMultiplier => DamageSeconds > 0 ? _damageMultiplier : 1;
    public float ProtectionMultiplier => ProtectionSeconds > 0 ? _protectionMultiplier : 1;

    private void Update()
    {
        if (!Playing)
            return;
        bool hadDamage = DamageSeconds > 0;
        bool hadProtection = ProtectionSeconds > 0;
        DamageSeconds = Mathf.Max(0, DamageSeconds - Time.deltaTime);
        ProtectionSeconds = Mathf.Max(0, ProtectionSeconds - Time.deltaTime);
        if ((hadDamage && DamageSeconds == 0) || (hadProtection && ProtectionSeconds == 0))
        {
            GameplaySoundSignals.Emit(GameSound.BuffExpired, transform.position);
        }
    }

    public void GrantDamage() => DamageSeconds = _duration;

    public void GrantProtection() => ProtectionSeconds = _duration;

    public void ResetBuffs()
    {
        DamageSeconds = 0;
        ProtectionSeconds = 0;
    }
}
