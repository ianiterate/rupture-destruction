using System.Collections.Generic;

namespace UnityEngine;

public struct ContactPoint
{
    public Vector3 point, normal;
    internal Vector3 meets;
    /// <summary>The collider that is touched, of whoever is told.</summary>
    public Collider thisCollider { get; internal set; }
    /// <summary>How far apart they still are, m. (Godot tells only of what touches.)</summary>
    public float separation { get; internal set; }
}

public sealed class Collision
{
    internal readonly List<ContactPoint> at = new();
    /// <summary>They did not touch a step ago.</summary>
    internal bool begins;
    public Collider collider { get; internal set; }
    public Rigidbody rigidbody => collider.attachedRigidbody;
    public GameObject gameObject => rigidbody ? rigidbody.gameObject : collider.gameObject;
    public Vector3 relativeVelocity { get; internal set; }
    public Vector3 impulse { get; internal set; }
    public int contactCount => at.Count;
    public ContactPoint GetContact(int i) => at[i];
}
