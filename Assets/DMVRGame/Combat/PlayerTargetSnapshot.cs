using UnityEngine;

public struct PlayerTargetSnapshot
{
    public bool Valid;
    public bool Grounded;
    public bool Discontinuous;
    public Vector3 Feet;
    public Vector3 Hurt;
    public int Revision;
}
