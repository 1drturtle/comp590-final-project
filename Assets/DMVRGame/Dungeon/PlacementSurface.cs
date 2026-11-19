using UnityEngine;

public class PlacementSurface : MonoBehaviour
{
    [SerializeField]
    private DungeonRoom _room;
    public DungeonRoom Room => _room;

    public void Configure(DungeonRoom room) => _room = room;
}
