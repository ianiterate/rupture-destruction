using System;

namespace UnityEngine;

public class Renderer : Behaviour
{
    protected Material[] looks = Array.Empty<Material>();
    protected Rendering.ShadowCastingMode shadows = Rendering.ShadowCastingMode.On;
    public virtual Bounds bounds => new(transform.position, Vector3.zero);
    /// <summary>Round what it draws, in its own space.</summary>
    public virtual Bounds localBounds => default;
    /// <summary>Unity's own way to keep something out of the picture: nothing here does so.</summary>
    public bool forceRenderingOff => false;
    public Matrix4x4 localToWorldMatrix => transform.localToWorldMatrix;
    public Rendering.LightProbeUsage lightProbeUsage { get; set; }
    public bool receiveShadows { get; set; } = true;
    public uint renderingLayerMask { get; set; } = 1;
    public Material sharedMaterial { get => sharedMaterials is { Length: > 0 } all ? all[0] : null; set => sharedMaterials = new[] { value }; }
    public virtual Material[] sharedMaterials { get => looks; set => looks = value; }
    public virtual Rendering.ShadowCastingMode shadowCastingMode { get => shadows; set => shadows = value; }
}
