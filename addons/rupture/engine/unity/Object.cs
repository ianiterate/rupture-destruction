using System;
using System.Collections.Generic;

namespace UnityEngine;

public class Object
{
    static int made;
    readonly int id = ++made;
    internal bool isGone;
    public virtual string name { get; set; } = "";
    public HideFlags hideFlags { get; set; }
    public EntityId GetEntityId() => new(id, this);
    /// <summary>The how manieth that was made.</summary>
    internal int Born => id;
    public static implicit operator bool(Object o) => o is not null && !o.isGone;
    public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || ((a is null || a.isGone) && (b is null || b.isGone));
    public static bool operator !=(Object a, Object b) => !(a == b);
    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => id;
    public static void Destroy(Object o, float after = 0f) { if (o) o.OnGone(); }
    public static void DestroyImmediate(Object o) => Destroy(o);
    internal virtual void OnGone() => isGone = true;
    internal virtual Object Copy() => throw new NotSupportedException(GetType().Name + " is not copied here");
    public static T Instantiate<T>(T of)
        where T : Object => (T)of.Copy();
    public static T Instantiate<T>(T of, Transform parent)
        where T : Object
    {
        var copy = (T)of.Copy();
        (copy as GameObject)?.transform.SetParent(parent, false);
        return copy;
    }
    public static GameObject Instantiate(GameObject of, Vector3 position, Quaternion rotation, Transform parent)
    {
        var copy = Instantiate(of, parent);
        copy.transform.SetPositionAndRotation(position, rotation);
        return copy;
    }
    public static T FindAnyObjectByType<T>()
        where T : class
       {
        foreach (var b in Loop.all) if (b && b is T t) return t;
        return null;
    }

    public static T[] FindObjectsByType<T>(FindObjectsInactive which)
        where T : class => FindObjectsByType<T>();
    public static T[] FindObjectsByType<T>()
        where T : class
    {
        var found = new List<T>();
        if (typeof(T) == typeof(Rigidbody))
            foreach (var host in Host.all.Values) if (host.body is T body && host.body.gameObject.activeInHierarchy) found.Add(body);
        foreach (var b in Loop.all) if (b && b is T t) found.Add(t);
        return found.ToArray();
    }
}
