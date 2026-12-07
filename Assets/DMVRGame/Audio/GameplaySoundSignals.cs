using System;
using UnityEngine;

// Gameplay announces confirmed transitions. Presentation owns clips and playback.
public static class GameplaySoundSignals
{
    public static event Action<GameSound, Vector3> Emitted;
    public static event Action<GameSound, Transform> LoopStarted;
    public static event Action<Transform> LoopsStopped;

    public static void Emit(GameSound sound, Vector3 position)
    {
        Emitted?.Invoke(sound, position);
    }

    public static void StartLoop(GameSound sound, Transform owner)
    {
        LoopStarted?.Invoke(sound, owner);
    }

    public static void StopLoops(Transform owner)
    {
        LoopsStopped?.Invoke(owner);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSubscribers()
    {
        Emitted = null;
        LoopStarted = null;
        LoopsStopped = null;
    }
}
