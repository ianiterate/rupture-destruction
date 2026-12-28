using System.Collections.Generic;
using Rupture.Baked;

namespace Rupture.Editor;

public static partial class StructureBaker
{
    internal static BakedStructure MakeAsset(IList<BakeElement> elements, IList<BakeJoint> joints, string name, BakeOptions options)
    {
        var draft = new Draft(elements);
        try
        {
            var baked = Make(draft, joints, options ?? new BakeOptions());
            baked.name = name;
            return baked;
        }
        finally
        {
            ForgetSurfaces();
            draft.decorations.Forget();
        }
    }
}
