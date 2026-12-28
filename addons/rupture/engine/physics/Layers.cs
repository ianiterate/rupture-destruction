using Godot;

namespace UnityEngine;

/// <summary>The physics layers: the game's own by their numbers, counted from 0, and at the end those that are Rupture's.</summary>
static class Layers
{
    /// <summary>All of a building or an object is on this one, standing and loose, but for light rubble. A game's bodies are made to meet it.</summary>
    internal const int Pieces = 31;
    /// <summary>Rubble that has become ground, which debris lands on, is on this one too.</summary>
    internal const int Ground = 30;
    /// <summary>Light rubble that does not meet its like, and light rubble that vehicles drive through (see RuptureManager).</summary>
    internal const int Rubble = 29, Debris = 28;
    const uint Own = (1u << Pieces) | (1u << Rubble) | (1u << Debris);

    static readonly uint[] past = new uint[32];     // for each layer, the layers that what is on it goes through

    /// <summary>A layer by its name: Rupture's own, or one the project gave that name. -1: there is none.</summary>
    internal static int Named(string name)
    {
        if (name == Rupture.RuptureManager.RubbleLayerName) return Rubble;
        if (name == Rupture.RuptureManager.DebrisLayerName) return Debris;
        for (int i = 0; i < Debris; i++) if (NameOf(i) == name) return i;
        return -1;
    }

    /// <summary>What the project calls a layer; nothing if it has no name.</summary>
    internal static string NameOf(int layer) => ProjectSettings.GetSetting($"layer_names/3d_physics/layer_{layer + 1}", "").AsString();

    /// <summary>The layer that something of ours counts as being on, of those it was put on.</summary>
    internal static int First(uint bits)
    {
        // (One with rules of its own goes first: a vehicle that is on the layer of the walls too is still a vehicle.)
        for (int i = 0; i < Debris; i++) if ((bits >> i & 1u) != 0u && past[i] != 0u) return i;
        return bits == 0u ? 0 : System.Numerics.BitOperations.TrailingZeroCount(bits);
    }

    /// <summary>The engine's layers for what is on one of ours.</summary>
    internal static uint Bits(int layer) => layer is Rubble or Debris ? 1u << layer : (1u << Pieces) | (1u << layer);

    /// <summary>What a body of Rupture's on a layer meets.</summary>
    internal static uint Meets(int layer) => ~past[layer];

    /// <summary>What a body of the game's own meets: what it was told to, and of Rupture's all that its layer does not go through.</summary>
    internal static uint Meets(CollisionObject3D node) => (node.CollisionMask & ~Own) | (Own & ~past[First(node.CollisionLayer)]);

    /// <summary>From now on what is on these two goes through each other, or no longer.</summary>
    internal static void Ignore(int a, int b, bool ignore)
    {
        uint wasA = past[a], wasB = past[b];
        past[a] = ignore ? past[a] | (1u << b) : past[a] & ~(1u << b);
        past[b] = ignore ? past[b] | (1u << a) : past[b] & ~(1u << a);
        if (past[a] == wasA && past[b] == wasB) return;
        foreach (var host in Host.all.Values) host.PutOnLayers();
    }

    /// <summary>The game ends: nothing goes through anything any more.</summary>
    internal static void Forget() => System.Array.Clear(past);
}
