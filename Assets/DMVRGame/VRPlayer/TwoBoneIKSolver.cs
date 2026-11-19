using UnityEngine;

public static class TwoBoneIKSolver
{
    public static Vector3 Solve(
        Transform upper,
        Transform lower,
        Transform end,
        Vector3 target,
        Vector3 hint,
        Quaternion endRotation
    )
    {
        if (upper == null || lower == null || end == null)
            return Vector3.zero;
        Vector3 origin = upper.position;
        float a = Vector3.Distance(origin, lower.position);
        float b = Vector3.Distance(lower.position, end.position);
        if (a < 0.00001f || b < 0.00001f)
            return end.position;
        Vector3 direction = target - origin;
        float distance = direction.magnitude;
        direction = distance > 0.00001f ? direction / distance : (end.position - origin).normalized;
        if (direction.sqrMagnitude < 0.5f)
            direction = Vector3.forward;
        distance = Mathf.Clamp(distance, Mathf.Abs(a - b) + 0.00001f, a + b - 0.00001f);
        Vector3 bend = Vector3.ProjectOnPlane(hint - origin, direction);
        if (bend.sqrMagnitude < 0.000001f)
            bend = Vector3.ProjectOnPlane(lower.position - origin, direction);
        if (bend.sqrMagnitude < 0.000001f)
            bend = Vector3.Cross(
                direction,
                Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right
            );
        bend.Normalize();
        float along = (a * a + distance * distance - b * b) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = origin + direction * along + bend * height;
        Vector3 reachable = origin + direction * distance;
        upper.rotation =
            Quaternion.FromToRotation(lower.position - origin, elbow - origin) * upper.rotation;
        lower.rotation =
            Quaternion.FromToRotation(end.position - lower.position, reachable - lower.position)
            * lower.rotation;
        end.rotation = endRotation;
        return end.position;
    }
}
