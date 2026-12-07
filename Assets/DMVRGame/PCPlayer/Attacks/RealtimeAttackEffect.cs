using UnityEngine;

public abstract class RealtimeAttackEffect : MonoBehaviour
{
    protected DungeonRunController Run { get; private set; }
    protected DungeonRoom Room { get; private set; }
    protected Vector3 StartPoint { get; private set; }
    protected Vector3 EndPoint { get; private set; }
    protected float Started { get; private set; }

    public void Initialize(DungeonRunController run, DungeonRoom room, Vector3 start, Vector3 end)
    {
        Run = run;
        Room = room;
        StartPoint = start;
        EndPoint = end;
        Started = Time.time;
        room.WhenCleared += OnClear;
        run.BeforeResetRun += Cancel;
        Begin();
    }

    protected abstract void Begin();
    protected abstract void Tick();

    protected virtual void LateUpdate()
    {
        if (Run == null || !Run.Playing || Room == null || Room.Cleared
            || Run.Rooms[Run.ActiveRoomIndex] != Room || !Run.Player.PlayerHealth.Alive)
        {
            Cancel();
            return;
        }
        var target = Run.Player.GameplayTarget;
        if (target.Valid && !Room.Contains(target.Feet))
        {
            Cancel();
            return;
        }
        Tick();
    }

    private void OnClear(DungeonRoom room) => Cancel();

    public void Cancel()
    {
        GameplaySoundSignals.StopLoops(transform);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    protected virtual void OnDisable()
    {
        GameplaySoundSignals.StopLoops(transform);
    }

    protected virtual void OnDestroy()
    {
        if (Room != null) Room.WhenCleared -= OnClear;
        if (Run != null) Run.BeforeResetRun -= Cancel;
    }
}
