using System.Collections.Generic;
using UnityEngine;

public sealed class RealtimeAttackValidator
{
    private readonly Dictionary<Collider, DungeonRoom> _floors = new Dictionary<Collider, DungeonRoom>();
    private readonly Collider[] _overlaps = new Collider[64];
    private readonly RaycastHit[] _hits = new RaycastHit[64];
    private readonly int _solids;

    public RealtimeAttackValidator(DungeonRoom[] rooms, int solids)
    {
        _solids = solids;
        foreach (var room in rooms)
            foreach (var surface in room.GetComponentsInChildren<PlacementSurface>(true))
                _floors[surface.GetComponent<Collider>()] = room;
    }

    public static bool Eligible(DungeonRunController run, int index, out string reason)
    {
        reason = "Live attacks: active room only";
        if (!run.Playing || index != run.ActiveRoomIndex || index != run.ObservedRoomIndex)
            return false;
        var room = run.Rooms[index];
        if (!room.Visited || room.Cleared) { reason = "Room cleared"; return false; }
        if (!run.Player.PlayerHealth.Alive) { reason = "Player defeated"; return false; }
        var target = run.Player.GameplayTarget;
        if (!target.Valid) { reason = "Waiting for headset"; return false; }
        if (!room.Contains(target.Feet)) { reason = "Player outside active room"; return false; }
        reason = "Ready";
        return true;
    }

    private bool Support(DungeonRoom room, Vector3 point)
    {
        if (!Physics.Raycast(point + Vector3.up * 0.3f, Vector3.down, out var hit,
                0.5f, _solids, QueryTriggerInteraction.Ignore)) return false;
        return _floors.TryGetValue(hit.collider, out var owner) && owner == room
            && hit.normal.y > 0.9f && Mathf.Abs(hit.point.y - point.y) < 0.15f;
    }

    private bool Footprint(DungeonRoom room, Vector3 point, float radius)
    {
        var b = room.RoomBounds;
        if (point.x < b.min.x + radius || point.x > b.max.x - radius
            || point.z < b.min.z + radius || point.z > b.max.z - radius || !Support(room, point)) return false;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2 / 16;
            if (!Support(room, point + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius)) return false;
        }
        return true;
    }

    private bool Overlap(Vector3 centre, Vector3 halfSize)
    {
        int count = Physics.OverlapBoxNonAlloc(centre, halfSize, _overlaps,
            Quaternion.identity, _solids, QueryTriggerInteraction.Ignore);
        if (count == _overlaps.Length) return true;
        for (int i = 0; i < count; i++) if (!_floors.ContainsKey(_overlaps[i])) return true;
        return false;
    }

    public bool Poison(DungeonRoom room, Vector3 point, float radius, out string reason)
    {
        reason = "Circle needs clear supported room floor";
        if (!Footprint(room, point, radius)
            || Overlap(point + Vector3.up * 0.25f, new Vector3(radius, 0.2f, radius))) return false;
        foreach (var zone in room.TrapSafeZones)
        {
            var expanded = zone;
            expanded.Expand(new Vector3(radius * 2, 0, radius * 2));
            var p = point; p.y = zone.center.y;
            if (expanded.Contains(p)) { reason = "Doorway safe zone"; return false; }
        }
        reason = "Click to cast poison";
        return true;
    }

    public bool Boulder(DungeonRoom room, Vector3 point, float radius, out Vector3 start, out Vector3 end, out string reason)
    {
        start = end = point;
        reason = "Boulder path not configured";
        if (room.BoulderEntrance == null || room.BoulderExit == null) return false;
        var direction = room.BoulderEntrance.position - room.BoulderExit.position;
        direction.y = 0;
        if (direction.sqrMagnitude < 0.01f) return false;
        direction.Normalize();
        var side = Vector3.Cross(Vector3.up, direction);
        float lateral = Vector3.Dot(point - room.BoulderExit.position, side);
        start = room.BoulderExit.position + side * lateral;
        end = room.BoulderEntrance.position + side * lateral;
        start.y = end.y = point.y;
        reason = "Lane blocked or unsupported: choose another lane";
        float length = Vector3.Distance(start, end);
        int steps = Mathf.CeilToInt(length / 0.5f);
        for (int i = 0; i <= steps; i++)
        {
            var p = Vector3.Lerp(start, end, (float)i / steps);
            if (!Footprint(room, p, radius)) return false;
        }
        var centre = start + Vector3.up * (radius + 0.03f);
        if (Overlap(centre, Vector3.one * radius)
            || Sweep(centre, radius, direction, length, out _)) return false;
        reason = "Click to launch boulder: exit to entrance";
        return true;
    }

    public bool Sweep(Vector3 from, float radius, Vector3 direction, float distance, out float wallDistance)
    {
        wallDistance = distance;
        int count = Physics.SphereCastNonAlloc(from, radius, direction, _hits, distance,
            _solids, QueryTriggerInteraction.Ignore);
        if (count == _hits.Length) { wallDistance = 0; return true; }
        bool wall = false;
        for (int i = 0; i < count; i++)
        {
            if (_floors.ContainsKey(_hits[i].collider)) continue;
            if (_hits[i].distance < wallDistance) { wallDistance = _hits[i].distance; wall = true; }
        }
        return wall;
    }
}
