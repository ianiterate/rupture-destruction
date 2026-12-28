namespace UnityEngine;

/// <summary>How something is drawn for a frame.</summary>
public struct RenderParams
{
    public Material material;
    public Rendering.ShadowCastingMode shadowCastingMode;
    public bool receiveShadows;
    public int layer;
    public Camera camera;
    public uint renderingLayerMask;
    public Rendering.LightProbeUsage lightProbeUsage;
    public RenderParams(Material m) { this = default; material = m; }
}
