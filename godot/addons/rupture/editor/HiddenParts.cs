#if TOOLS
using System;
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>
/// The meshes under a node, not drawn while something else is shown in their place. (Only in the drawing: their own Visible stays as
/// it is, or a scene saved during a look would come back without its parts.)
/// </summary>
sealed class HiddenParts : IDisposable
{
    readonly List<MeshInstance3D> hidden = new();

    /// <summary>Initializes a new instance of the <see cref="HiddenParts"/> class, and hides them.</summary>
    /// <param name="under">The node.</param>
    internal HiddenParts(Node under) => Hide(under);

    /// <summary>Initializes a new instance of the <see cref="HiddenParts"/> class, and hides one mesh.</summary>
    /// <param name="part">The mesh.</param>
    internal HiddenParts(MeshInstance3D part) => Hide(part);

    void Hide(MeshInstance3D part)
    {
        if (!part.IsVisibleInTree()) return;
        hidden.Add(part);
        RenderingServer.InstanceSetVisible(part.GetInstance(), false);
    }

    void Hide(Node under)
    {
        foreach (var child in under.GetChildren())
        {
            if (child is MeshInstance3D part) Hide(part);
            Hide(under: child);
        }
    }

    /// <summary>They are drawn again.</summary>
    public void Dispose()
    {
        foreach (var part in hidden) if (GodotObject.IsInstanceValid(part)) RenderingServer.InstanceSetVisible(part.GetInstance(), part.IsVisibleInTree());
        hidden.Clear();
    }
}
#endif
