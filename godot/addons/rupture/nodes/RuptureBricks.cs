using System.Runtime.InteropServices;
using Godot;

namespace Rupture;

/// <summary>
/// Where the mortar is in a brick wall, for a RuptureObject that is cut in the Bricks pattern: it breaks along the joints you see.
/// Give it the height map of the wall's texture and it finds them, or say how many bricks there are.
/// </summary>
[Tool]
[GlobalClass]
public partial class RuptureBricks : Resource
{
    BrickLayout layout;
    Texture2D heights;
    float tile = 1f, shift = 0.5f, uneven = 0.1f;
    int up = 14, along = 5, start = 1;

    /// <summary>Initializes a new instance of the <see cref="RuptureBricks"/> class.</summary>
    public RuptureBricks() => Kept.Add(this);

    /// <summary>The height map of the wall's texture, one tile of it: where it is dark there is mortar. Empty: a plain bond, as the numbers below say.</summary>
    [Export] public Texture2D HeightMap { get => heights; set { heights = value; Forget(); NotifyPropertyListChanged(); } }

    /// <summary>How large one tile of the texture is on the wall, m.</summary>
    [Export(PropertyHint.Range, "0.05,20,0.01,or_greater")] public float TileSize { get => tile; set { tile = value; Forget(); } }

    /// <summary>A plain bond: rows of bricks up one tile.</summary>
    [Export(PropertyHint.Range, "1,100,1")] public int Rows { get => up; set { up = System.Math.Max(1, value); Forget(); } }

    /// <summary>A plain bond: bricks along one row of a tile.</summary>
    [Export(PropertyHint.Range, "1,100,1")] public int BricksInARow { get => along; set { along = System.Math.Max(1, value); Forget(); } }

    /// <summary>A plain bond: how far every other row is moved along, in bricks. Half a brick, and no joint is above another.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float RowOffset { get => shift; set { shift = value; Forget(); } }

    /// <summary>A plain bond: how much the bricks differ in length, as a share of it.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float Variation { get => uneven; set { uneven = value; Forget(); } }

    /// <summary>A plain bond: the same seed gives the same bricks.</summary>
    [Export] public int Seed { get => start; set { start = value; Forget(); } }

    /// <inheritdoc />
    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        // (With a picture the bricks are those in it.)
        if (heights == null || property["name"].AsString() is not (nameof(Rows) or nameof(BricksInARow) or nameof(RowOffset) or nameof(Variation) or nameof(Seed))) return;
        property["usage"] = property["usage"].AsInt64() & ~(long)PropertyUsageFlags.Editor;
    }

    /// <summary>The joints, worked out the first time they are asked for.</summary>
    /// <returns>Them, row by row.</returns>
    public BrickLayout Layout()
    {
        if (layout) return layout;
        var picture = heights?.GetImage();
        layout = picture != null ? BrickLayout.FromHeight(Heights(picture), tile) : BrickLayout.RunningBond(tile, up, along, shift, uneven, start);
        return layout;
    }

    // The red of each point, from the bottom row up. (A picture's rows run down.)
    static float[,] Heights(Image picture)
    {
        if (picture.IsCompressed()) picture.Decompress();
        picture.ClearMipmaps();
        picture.Convert(Image.Format.Rf);
        var reds = MemoryMarshal.Cast<byte, float>(picture.GetData());
        int wide = picture.GetWidth(), high = picture.GetHeight();
        var found = new float[wide, high];
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) found[x, high - 1 - y] = reds[y * wide + x];
        return found;
    }

    void Forget()
    {
        layout = null;
        EmitChanged();
    }
}
