using UnityEngine;
using UnityEngine.AI;

public static class PlacementValidator
{
    private static readonly NavMeshPath _path = new NavMeshPath();

    public static bool Validate(
        DungeonRoom room,
        PlayerTargetSnapshot target,
        Vector3 point,
        bool trap,
        int agentType,
        out Vector3 position,
        out string reason
    )
    {
        position = point;
        reason = "";
        float radius = 0.65f;
        var bounds = room.RoomBounds;

        if (
            !room.Contains(point)
            || point.x < bounds.min.x + radius
            || point.x > bounds.max.x - radius
            || point.z < bounds.min.z + radius
            || point.z > bounds.max.z - radius
        )
        {
            reason = "Outside room floor";
            return false;
        }

        if (
            target.Valid
            && Vector3.ProjectOnPlane(point - target.Feet, Vector3.up).magnitude < (trap ? 2 : 3)
        )
        {
            reason = "Too close to player";
            return false;
        }

        var filter = new NavMeshQueryFilter
        {
            agentTypeID = agentType,
            areaMask = NavMesh.AllAreas,
        };
        if (
            !NavMesh.SamplePosition(point, out var sample, 0.4f, filter)
            || Mathf.Abs(sample.position.y - point.y) > 0.2f
            || !room.Contains(sample.position)
        )
        {
            reason = "No valid floor navigation";
            return false;
        }

        position = sample.position;
        if (
            Physics.CheckBox(
                position + Vector3.up * (trap ? 0.12f : 0.85f),
                new Vector3(radius, trap ? 0.05f : 0.65f, radius),
                Quaternion.identity,
                1 | (trap ? 0 : 1 << 13),
                QueryTriggerInteraction.Collide
            )
        )
        {
            reason = "Blocked or occupied";
            return false;
        }

        if (trap)
        {
            foreach (var zone in room.TrapSafeZones)
            {
                var expanded = zone;
                expanded.Expand(new Vector3(radius * 2, 0, radius * 2));
                var pointAtZoneHeight = position;
                pointAtZoneHeight.y = expanded.center.y;
                if (expanded.Contains(pointAtZoneHeight))
                {
                    reason = "Entrance safe zone";
                    return false;
                }
            }

            foreach (var socket in room.PickupSockets)
            {
                if (
                    Vector3.ProjectOnPlane(position - socket.position, Vector3.up).magnitude
                    < 1.5f + radius
                )
                {
                    reason = "Powerup safe zone";
                    return false;
                }
            }
        }

        var center = bounds.center;
        center.y = position.y;
        var path = _path;
        if (
            !NavMesh.SamplePosition(center, out var interior, 1, filter)
            || !NavMesh.CalculatePath(position, interior.position, filter, path)
            || path.status != NavMeshPathStatus.PathComplete
        )
        {
            reason = "Unreachable floor area";
            return false;
        }

        return true;
    }
}
