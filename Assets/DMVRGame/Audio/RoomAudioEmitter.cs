using UnityEngine;

public class RoomAudioEmitter : MonoBehaviour
{
    [SerializeField] private GameAudio _audio;
    [SerializeField] private DungeonRunController _run;
    [SerializeField] private DungeonRoom _room;
    [SerializeField] private GameSound _sound;

    private void Update()
    {
        var target = _run.Player.GameplayTarget;
        bool audible = _run.Playing && target.Valid && _room.Contains(target.Feet);
        _audio.SetLoop(_sound, transform, audible ? 1 : 0);
    }

    private void OnDisable()
    {
        _audio.StopOwnedLoops(transform);
    }
}
