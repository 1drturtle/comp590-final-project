using UnityEngine;

public enum GameSound
{
    Swing, SwordHit, Block, PlayerHurt, Heartbeat, Footstep, Land, Teleport,
    ChestWake, ChestStep, ChestWindup, ChestAttack, ChestHurt, ChestDeath,
    BeholderWake, BeholderHover, BeholderWindup, BeholderAttack, BeholderHurt,
    BeholderDeath, ProjectileImpact, Trap, PoisonWarning, PoisonLoop,
    BoulderWarning, BoulderRoll, BoulderImpact, Select, Cancel, Confirm, Reject,
    ViewChange, Ready, Heal, DamageBoost, Protection, BuffExpired,
    RunStart, RoomClear, Gate, AdventurerWins, DungeonMasterWins,
    Exploration, Encounter, DungeonBed, Fire, Water, Forge, Magic
}

public enum SoundCategory { Effects, Foley, UI, Ambience, Music }

[CreateAssetMenu(menuName = "DMVR/Audio cue")]
public class AudioCue : ScriptableObject
{
    public GameSound Id;
    public AudioClip[] Clips;
    public SoundCategory Category;
    [Range(0, 1)] public float Volume = 0.6f;
    public Vector2 Pitch = new Vector2(0.95f, 1.05f);
    public bool Spatial = true;
    public float MinimumDistance = 2;
    public float MaximumDistance = 18;
    [Range(0, 256)] public int Priority = 128;
    public float RetriggerInterval = 0.08f;
}
