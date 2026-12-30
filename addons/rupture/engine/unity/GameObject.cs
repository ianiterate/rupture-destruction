using System.Collections.Generic;

namespace UnityEngine;

public sealed class GameObject : Object
{
    internal readonly List<Component> parts = new();
    public Transform transform { get; }
    public SceneManagement.Scene scene => default;
    public int layer
    {
        get
        {
            return on;
        }

        set
        {
            if (on == value) return;
            on = value;
            foreach (var part in parts)
            {
                var host = (part as Rigidbody)?.host ?? (part as Collider)?.host;
                if (host is { theirs: false } && ReferenceEquals(host.frame, transform)) { host.PutOnLayers(); break; }
            }
        }
    }
    int on = Layers.Pieces;

    /// <summary>The node of the game's scene that it stands for, if there is one.</summary>
    internal Godot.Node Node { get; init; }

    // (What Unity calls a tag is a group here.)
    public bool CompareTag(string s) => Godot.GodotObject.IsInstanceValid(Node) && Node.IsInGroup(s);
    public bool activeSelf { get; private set; } = true;
    public bool activeInHierarchy => activeSelf && (transform.parent is null || transform.parent.gameObject.activeInHierarchy);
    public GameObject(string name = "") { this.name = name; transform = new Transform { gameObject = this }; parts.Add(transform); }

    public T AddComponent<T>()
        where T : Component, new()
    {
        var c = new T { gameObject = this };
        parts.Add(c);
        if (c is Rigidbody made) moving ??= made;
        c.OnMade();
        return c;
    }

    // The body on it, kept at hand: a storey has hundreds of colliders on one object, and each asks for it as it is made.
    Rigidbody moving;

    /// <summary>The body that carries it: its own, or that of what it is under.</summary>
    internal Rigidbody Carrier
    {
        get
        {
            for (var t = transform; t is not null; t = t.parent) if (t.gameObject.moving is { isGone: false } found) return found;
            return null;
        }
    }

    public void SetActive(bool on)
    {
        if (activeSelf == on) return;
        activeSelf = on;
        Tell(this);
    }

    static void Tell(GameObject g)
    {
        for (int i = 0; i < g.parts.Count; i++) g.parts[i].OnShown();
        foreach (var c in g.transform.children) Tell(c.gameObject);
    }

    /// <summary>Whether it is being taken away, with all that is on it.</summary>
    internal bool Going { get; private set; }

    internal override Object Copy()
    {
        var made = new GameObject(name) { layer = layer };
        made.SetActive(activeSelf);
        made.transform.SetLocalPositionAndRotation(transform.localPosition, transform.localRotation);
        made.transform.localScale = transform.localScale;
        // (Its body first: a collider made before it would get a body of its own, only to be taken off it again.)
        moving?.CopyTo(made);
        foreach (var part in parts) if (part is not Transform && !ReferenceEquals(part, moving)) part.CopyTo(made);
        foreach (var child in transform.children.ToArray())
        {
            var below = (GameObject)child.gameObject.Copy();
            below.transform.SetParent(made.transform, false);
        }

        return made;
    }

    internal override void OnGone()
    {
        if (isGone) return;
        Going = true;
        foreach (var c in transform.children.ToArray()) c.gameObject.OnGone();
        foreach (var c in parts.ToArray()) if (c is not Transform) c.OnGone();
        transform.SetParent(null, false);
        isGone = transform.isGone = true;
    }

    public T GetComponent<T>()
        where T : class
    {
        foreach (var c in parts) if (c is T t && !c.isGone) return t;
        return null;
    }
    public bool TryGetComponent<T>(out T t)
        where T : class
    {
        t = GetComponent<T>();
        return t != null;
    }
    public T GetComponentInParent<T>(bool inactive = false)
        where T : class
    {
        for (var t = transform; t is not null; t = t.parent) if (t.gameObject.GetComponent<T>() is { } found) return found;
        return null;
    }
    public T GetComponentInChildren<T>(bool inactive = false)
        where T : class
    {
        if (GetComponent<T>() is { } own) return own;
        foreach (var c in transform.children) if (c.gameObject.GetComponentInChildren<T>(inactive) is { } found) return found;
        return null;
    }
    public T[] GetComponentsInChildren<T>()
        where T : class => GetComponentsInChildren<T>(false);
    public T[] GetComponentsInChildren<T>(bool inactive)
        where T : class
    {
        var found = new List<T>();
        GetComponentsInChildren(inactive, found);
        return found.ToArray();
    }
    public void GetComponentsInChildren<T>(bool inactive, List<T> into)
        where T : class
    {
        if (!inactive && !activeInHierarchy) return;
        foreach (var c in parts) if (c is T t && !c.isGone) into.Add(t);
        foreach (var c in transform.children) c.gameObject.GetComponentsInChildren(inactive, into);
    }
}
