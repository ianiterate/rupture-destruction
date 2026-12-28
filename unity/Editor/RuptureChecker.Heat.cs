using System.Collections.Generic;

namespace Rupture.Editor
{
    // The checks that are about heat.
    public static partial class RuptureChecker
    {
        static void CheckHeat(List<RuptureFinding> found)
        {
            const float SoftensNothing = 200f;   // degrees: timber softens first
            foreach (var one in All<MeltableObject>()) CheckMeltable(one, found);
            foreach (var one in All<RuptureHeater>())
                if (one.temperature <= SoftensNothing)
                    found.Doubtful(one, $"{one.name}: at {one.temperature:0} degrees this Rupture Heater softens nothing. Timber softens from 200, concrete from 300, steel from 400.");
        }

        static void CheckMeltable(MeltableObject one, List<RuptureFinding> found)
        {
            var mesh = ShownMesh.Of(one.gameObject);
            if (!mesh) found.Wrong(one, $"{one.name}: a Meltable Object needs a Mesh Filter with a mesh on the same object.");
            else if (!mesh.isReadable) found.Wrong(one, $"{one.name}: its mesh {mesh.name} is not readable, so it cannot melt. Tick Read/Write in the mesh's import settings.");
            if (IsStatic(one.gameObject))
                found.Wrong(one, $"{one.name}: it is marked Batching Static, so its mesh cannot change. Untick Static on it.", () => UntickStatic(one.gameObject));
            if (one.GetComponentInParent<BreakableBuilding>())
                found.Doubtful(one, $"{one.name}: it is a Meltable Object inside a Breakable Building. The building draws its own pieces, and its steel bows by itself when it is heated: remove the Meltable Object.");
        }
    }
}
