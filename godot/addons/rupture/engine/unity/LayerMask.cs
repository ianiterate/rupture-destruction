namespace UnityEngine;

public struct LayerMask
{
    int bits;
    public int value => bits;
    public static implicit operator int(LayerMask m) => m.bits;
    public static implicit operator LayerMask(int i) => new() { bits = i };
    public static int NameToLayer(string name) => Layers.Named(name);
    public static string LayerToName(int layer) => Layers.NameOf(layer);
}
