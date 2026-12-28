namespace UnityEngine;

/// <summary>One shape of a body that is the game's own: only looked at, never changed.</summary>
public class TheirCollider : Collider
{
    internal Bounds box;
    internal override Bounds Own => box;
    internal override void OnMade()
    {
        // (Its body is the game's own: there is nothing to make.)
    }
}
