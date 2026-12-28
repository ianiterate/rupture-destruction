using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The checks of one Breakable Object.
    public static partial class RuptureChecker
    {
        static void CheckObject(BreakableObject one, List<RuptureFinding> found)
        {
            if (!HasMesh(one, found, out var mesh)) return;
            CheckShape(one, mesh, found);
            CheckColliders(one, found);
            CheckSavedCut(one, found);
            CheckSettings(one, mesh, found);
        }

        static bool HasMesh(BreakableObject one, List<RuptureFinding> found, out Mesh mesh)
        {
            mesh = ShownMesh.OrSkin(one.gameObject);
            if (!mesh)
            {
                found.Wrong(one, $"{one.name}: a Breakable Object needs a Mesh Filter or a Skinned Mesh Renderer with a mesh.");
                return false;
            }

            if (mesh.isReadable) return true;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mesh)) as ModelImporter;
            found.Wrong(one, $"{one.name}: its mesh {mesh.name} is not readable, so it cannot be cut. Tick Read/Write in the mesh's import settings.",
                importer ? () => { importer.isReadable = true; importer.SaveAndReimport(); } : null);
            return false;
        }

        static void CheckShape(BreakableObject one, Mesh mesh, List<RuptureFinding> found)
        {
            if (IsStatic(one.gameObject))
                found.Wrong(one, $"{one.name}: it is marked Batching Static. In a build its mesh is merged with others and cannot be cut. Untick Static.",
                    () => UntickStatic(one.gameObject));
            if (Mathf.Abs(one.transform.localToWorldMatrix.determinant) < 1e-9f)
                found.Wrong(one, $"{one.name}: its scale is zero along an axis, so it has no volume to break.");
            if (!one.closeHoles && MeshSlicer.HasHoles(MeshSlicer.FromMesh(mesh)))
                found.Doubtful(one, $"{one.name}: its mesh is open (it has holes or is a sheet) and Close Holes is off, so its pieces will be hollow or the cut may fail. Tick Close Holes.",
                    () => { Undo.RecordObject(one, "Tick Close Holes"); one.closeHoles = true; });
        }

        static void CheckColliders(BreakableObject one, List<RuptureFinding> found)
        {
            if (!one.GetComponentInChildren<Collider>())
            {
                System.Action add = one.TryGetComponent<MeshFilter>(out _) ? () => Undo.AddComponent<MeshCollider>(one.gameObject).convex = true : null;
                string message = $"{one.name}: it has no collider, so nothing can strike it. Add a collider.";
                if (one.breakOnCollision) found.Wrong(one, message, add);
                else found.Doubtful(one, message, add);
            }

            if (one.TryGetComponent<MeshCollider>(out var hull) && !hull.convex && one.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
                found.Wrong(one, $"{one.name}: a moving body cannot have a Mesh Collider that is not convex. Tick Convex.",
                    () => { Undo.RecordObject(hull, "Tick Convex"); hull.convex = true; });
        }

        static void CheckSavedCut(BreakableObject one, List<RuptureFinding> found)
        {
            if (one.baked)
            {
                if (!BreakableObjectBaker.UpToDate(one))
                    found.Doubtful(one, $"{one.name}: its saved cut was made before its mesh, scale or settings changed, so it is cut again in play. Press Save Cut.",
                        () => BreakableObjectBaker.Bake(one));
            }
            else if (one.pieces > 300 && one.brokenVersions.Count == 0)
            {
                string when = one.cutAhead ? "" : " and happens at the first blow";
                found.Doubtful(one, $"{one.name}: {one.pieces} pieces are cut while the game runs, which takes a moment in the background{when}. Press Save Cut to have it cut in the Editor.");
            }
        }

        static void CheckSettings(BreakableObject one, Mesh mesh, List<RuptureFinding> found)
        {
            if (one.followBones && !(one.holdTogether && one.TryGetComponent<SkinnedMeshRenderer>(out _)))
                found.Doubtful(one, $"{one.name}: Follow Bones needs a Skinned Mesh Renderer and Hold Together.");
            foreach (var version in one.brokenVersions)
                if (version && version.GetComponentsInChildren<MeshFilter>(true).Length == 0)
                    found.Wrong(one, $"{one.name}: its broken version {version.name} has no meshes, so it would break into nothing.");
            if (one.useBreakRegion && !one.breakRegion.Intersects(mesh.bounds))
                found.Doubtful(one, $"{one.name}: its Break Region lies outside its mesh, so nothing of it breaks.");
            if (one.GetComponentInParent<BreakableBuilding>())
                found.Doubtful(one, $"{one.name}: it is a Breakable Object inside a Breakable Building. The building bakes it as one of its pieces and it also breaks by itself: remove one of the two (a Breakable Piece sets how a building's piece is cut).");
            if (one.breakOnCollision && one.brokenBy.value == 0)
                found.Doubtful(one, $"{one.name}: Broken By has no layer ticked, so no collision breaks it.");
        }
    }
}
