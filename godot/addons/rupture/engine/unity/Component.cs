using System.Collections.Generic;

namespace UnityEngine;

public class Component : Object
{
    public GameObject gameObject { get; internal set; }
    public override string name { get => gameObject.name; set => gameObject.name = value; }
    public Transform transform => gameObject.transform;
    internal virtual void OnMade() { }
    internal virtual void OnShown() { }
    /// <summary>Adds one like it to a copy of its object.</summary>
    internal virtual void CopyTo(GameObject made) => throw new System.NotSupportedException(GetType().Name + " is not copied here");
    internal override void OnGone() { if (isGone) return; isGone = true; gameObject.parts.Remove(this); }
    public T GetComponent<T>()
        where T : class => gameObject.GetComponent<T>();
    public bool TryGetComponent<T>(out T t)
        where T : class => gameObject.TryGetComponent(out t);
    public T[] GetComponents<T>()
        where T : class
    {
        var found = new List<T>();
        foreach (var part in gameObject.parts) if (part is T t && !part.isGone) found.Add(t);
        return found.ToArray();
    }
    public T GetComponentInParent<T>(bool inactive = false)
        where T : class => gameObject.GetComponentInParent<T>(inactive);
    public T GetComponentInChildren<T>(bool inactive = false)
        where T : class => gameObject.GetComponentInChildren<T>(inactive);
    public void GetComponentsInChildren<T>(List<T> into)
        where T : class
    {
        into.Clear();
        gameObject.GetComponentsInChildren(false, into);
    }
    public T[] GetComponentsInChildren<T>()
        where T : class => GetComponentsInChildren<T>(false);
    public T[] GetComponentsInChildren<T>(bool inactive)
        where T : class
    {
        var found = new List<T>();
        gameObject.GetComponentsInChildren(inactive, found);
        return found.ToArray();
    }
}
