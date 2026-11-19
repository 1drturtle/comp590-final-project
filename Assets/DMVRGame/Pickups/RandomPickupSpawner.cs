using System;
using System.Collections.Generic;
using UnityEngine;

public class RandomPickupSpawner : MonoBehaviour
{
    [SerializeField]
    private DungeonRunController _run;

    [SerializeField]
    private Pickup[] _prefabs;

    [SerializeField]
    private int _debugSeed = -1;
    public event Action<Pickup> PickupSpawned;
    private readonly List<Pickup> _pickups = new List<Pickup>();

    private void OnEnable() => _run.ResetRun += SpawnRun;

    private void OnDisable() => _run.ResetRun -= SpawnRun;

    private void SpawnRun()
    {
        foreach (var pickup in _pickups)
            if (pickup != null)
            {
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
        _pickups.Clear();
        var random = _debugSeed >= 0 ? new System.Random(_debugSeed) : new System.Random();
        for (int roomIndex = 0; roomIndex < _run.Rooms.Length; roomIndex++)
        {
            var room = _run.Rooms[roomIndex];
            int count = roomIndex == 1 ? Math.Max(1, random.Next(3)) : random.Next(3);
            var sockets = room.PickupSockets;
            int offset = random.Next(sockets.Length);
            for (int i = 0; i < count; i++)
            {
                int type = roomIndex == 1 && i == 0 ? 0 : random.Next(_prefabs.Length);
                var pickup = Instantiate(
                    _prefabs[type],
                    sockets[(offset + i) % sockets.Length].position,
                    Quaternion.identity,
                    transform
                );
                pickup.Initialize(_run, room);
                _pickups.Add(pickup);
                PickupSpawned?.Invoke(pickup);
            }
        }
    }
}
