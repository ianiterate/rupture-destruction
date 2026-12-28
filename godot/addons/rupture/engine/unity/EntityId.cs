using System;

namespace UnityEngine;

public readonly struct EntityId : IEquatable<EntityId>
{
    readonly int id;
    public EntityId(int id) => this.id = id;

    /// <summary>Initializes a new instance of the <see cref="EntityId"/> struct that knows what it is of.</summary>
    internal EntityId(int id, Object of) : this(id) => Of = of;

    /// <summary>What it is of.</summary>
    internal Object Of { get; }

    public bool Equals(EntityId other) => id == other.id;
    public override bool Equals(object obj) => obj is EntityId other && Equals(other);
    public override int GetHashCode() => id;
    public override string ToString() => id.ToString(System.Globalization.CultureInfo.InvariantCulture);
    public static bool operator ==(EntityId a, EntityId b) => a.id == b.id;
    public static bool operator !=(EntityId a, EntityId b) => a.id != b.id;
}
