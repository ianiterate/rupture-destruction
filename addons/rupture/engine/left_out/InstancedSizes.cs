namespace Rupture;

/// <summary>In a browser Unity makes a shader program for every size of instanced draw. Godot makes one for all, so none has to be made ahead.</summary>
static class InstancedSizes
{
    internal static void Forget()
    {
        // (None was drawn ahead.)
    }
}
