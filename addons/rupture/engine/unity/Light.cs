using Godot;
using RS = Godot.RenderingServer;

namespace UnityEngine;

/// <summary>A light that shines from one point.</summary>
public sealed class Light : Behaviour
{
    readonly Rid lamp = RS.OmniLightCreate();
    Rid shown;
    Color tint = Color.white;
    float bright = 1f, reach = 10f;

    public LightType type { get; set; }
    public LightShadows shadows { get; set; }
    public Color color { get => tint; set { tint = value; RS.LightSetColor(lamp, value.G); } }

    public float intensity
    {
        get
        {
            return bright;
        }

        set
        {
            bright = value;
            RS.LightSetParam(lamp, RS.LightParam.Energy, value);
            // (It is moved, and then told how bright it is.)
            RS.InstanceSetTransform(shown, new Transform3D(Basis.Identity, transform.position.G));
        }
    }

    public float range { get => reach; set { reach = value; RS.LightSetParam(lamp, RS.LightParam.Range, value); } }

    internal override void OnMade()
    {
        base.OnMade();
        // (As in Unity it falls off with the square of how far it is.)
        RS.LightSetParam(lamp, RS.LightParam.Attenuation, 2f);
        shown = Stage.Show(lamp);
    }

    internal override void OnShown() => RS.InstanceSetVisible(shown, isActiveAndEnabled);

    internal override void OnGone()
    {
        if (isGone) return;
        Stage.Free(shown);
        RS.FreeRid(lamp);
        base.OnGone();
    }
}

public enum LightType { Spot, Directional, Point }

public enum LightShadows { None, Hard, Soft }
