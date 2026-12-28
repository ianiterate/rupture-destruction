namespace UnityEngine;

/// <summary>Sees to it that every collider belongs to the nearest body above it, or to none, as things are taken apart and put together.</summary>
static class Bodies
{
    /// <summary>What is under an object belongs to its body from here on, or is looked after by none: the body was made, or went.</summary>
    internal static void Changed(GameObject on)
    {
        // (By index: a collider that changes hands leaves the list as it is.)
        for (int i = 0; i < on.parts.Count; i++) if (on.parts[i] is Collider one) one.Rehost();
        foreach (var child in on.transform.children) if (child.gameObject.GetComponent<Rigidbody>() is null) Changed(child.gameObject);
    }

    /// <summary>An object hangs under something else now: what is solid in it belongs to the body there.</summary>
    internal static void Reparented(GameObject moved)
    {
        if (moved.Going || moved.GetComponent<Rigidbody>() is not null || FirstOf(moved) is not { host: { } host }) return;
        var above = moved.GetComponentInParent<Rigidbody>();
        if (!ReferenceEquals(above, host.body)) Changed(moved);
    }

    // One of the colliders that has no body of its own: they all belong to the same.
    static Collider FirstOf(GameObject under)
    {
        foreach (var part in under.parts) if (part is Collider one) return one;
        foreach (var child in under.transform.children)
            if (child.gameObject.GetComponent<Rigidbody>() is null && FirstOf(child.gameObject) is { } found) return found;
        return null;
    }
}
