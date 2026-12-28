using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The checks of what breaks things: projectiles, blades, cutters, bombs and wind.
    public static partial class RuptureChecker
    {
        static void CheckStrikers(List<RuptureFinding> found)
        {
            foreach (var one in All<RuptureProjectile>()) CheckProjectile(one, found);
            foreach (var one in All<RuptureBlade>()) CheckBlade(one, found);
            foreach (var one in All<RuptureCutter>()) CheckCutter(one, found);
            foreach (var one in All<RuptureBomb>())
                if (one.energy <= 0f) found.Wrong(one, $"{one.name}: a Rupture Bomb with no energy breaks nothing.");
            foreach (var one in All<RuptureWind>())
                if (Mathf.Approximately(one.strength, 0f)) found.Doubtful(one, $"{one.name}: a Rupture Wind of no strength moves nothing.");
        }

        static void CheckProjectile(RuptureProjectile one, List<RuptureFinding> found)
        {
            if (one.TryGetComponent<Rigidbody>(out var body) && body.isKinematic)
                found.Doubtful(one, $"{one.name}: a Rupture Projectile on a kinematic body breaks nothing, as it has no momentum of its own. Untick Is Kinematic, or use a Rupture Activator for scripted destruction.");
            if (!one.GetComponentInChildren<Collider>())
                found.Wrong(one, $"{one.name}: a Rupture Projectile needs a collider to strike with.");
        }

        static void CheckBlade(RuptureBlade one, List<RuptureFinding> found)
        {
            if (!one.TryGetComponent<Collider>(out var touches))
                found.Wrong(one, $"{one.name}: a Rupture Blade needs a collider on the same object: it cuts what the collider touches. (Without one it cuts only when Cut is called.)", () => GiveSlab(one));
            else if (touches.isTrigger && !one.GetComponentInParent<Rigidbody>())
                found.Doubtful(one, $"{one.name}: a trigger with no Rigidbody only notices things that have one. Add a kinematic Rigidbody to the blade so it cuts standing objects too.", () => GiveBody(one));
        }

        // A thin trigger slab along its cutting plane, and a kinematic body so it notices what stands still.
        static void GiveSlab(RuptureBlade blade)
        {
            var size = Vector3.one * 2f;
            size[(int)blade.planeAxis] = 0.05f;
            var slab = Undo.AddComponent<BoxCollider>(blade.gameObject);
            slab.size = size;
            slab.isTrigger = true;
            if (!blade.GetComponentInParent<Rigidbody>()) GiveBody(blade);
        }

        static void GiveBody(RuptureBlade blade) => Undo.AddComponent<Rigidbody>(blade.gameObject).isKinematic = true;

        static void CheckCutter(RuptureCutter one, List<RuptureFinding> found)
        {
            const int Many = 200;
            var shape = one.Shape;
            if (!shape)
            {
                found.Wrong(one, $"{one.name}: a Rupture Cutter needs a shape: a mesh in Shape, or a Mesh Filter on the same object.");
                return;
            }

            if (!shape.isReadable)
            {
                found.Wrong(one, $"{one.name}: its shape {shape.name} is not readable, so it cannot cut. Tick Read/Write in the mesh's import settings.");
                return;
            }

            int triangles = 0;
            for (int part = 0; part < shape.subMeshCount; part++) triangles += (int)shape.GetIndexCount(part) / 3;
            if (triangles > Many)
                found.Doubtful(one, $"{one.name}: its shape has {triangles} triangles. A cut costs a slice for each face of the shape: use a simpler mesh, or tick Off The Frame.");
        }
    }
}
