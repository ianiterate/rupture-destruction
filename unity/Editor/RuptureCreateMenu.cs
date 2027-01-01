using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>GameObject > Rupture: each scene component ready-made, with what it needs to work at once.</summary>
    public static class RuptureCreateMenu
    {
        [MenuItem("GameObject/Rupture/Blade", false, 30)]
        static void Blade(MenuCommand command)
        {
            var go = Make<RuptureBlade>("Rupture Blade", command);
            // A thin trigger slab along its cutting plane, and a kinematic body so it notices what stands still.
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.05f, 2f, 2f);
            box.isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;
        }

        [MenuItem("GameObject/Rupture/Cutter", false, 30)]
        static void Cutter(MenuCommand command)
        {
            // A cylinder to begin with: its own mesh is the shape, drawn in the scene view and hidden in play.
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Rupture Cutter";
            go.AddComponent<RuptureCutter>();
            Place(go, command, inView: true);
        }

        [MenuItem("GameObject/Rupture/Bomb", false, 31)]
        static void Bomb(MenuCommand command) => Make<RuptureBomb>("Rupture Bomb", command);

        [MenuItem("GameObject/Rupture/Activator", false, 32)]
        static void Activator(MenuCommand command) => Make<RuptureActivator>("Rupture Activator", command);

        [MenuItem("GameObject/Rupture/Foundation Box", false, 33)]
        static void Foundation(MenuCommand command) => Make<RuptureFoundation>("Rupture Foundation", command);

        [MenuItem("GameObject/Rupture/Wind", false, 34)]
        static void Wind(MenuCommand command) => Make<RuptureWind>("Rupture Wind", command);

        [MenuItem("GameObject/Rupture/Vortex", false, 35)]
        static void Vortex(MenuCommand command) => Make<RuptureVortex>("Rupture Vortex", command);

        [MenuItem("GameObject/Rupture/Heater", false, 35)]
        static void Heater(MenuCommand command) => Make<RuptureHeater>("Rupture Heater", command);

        [MenuItem("GameObject/Rupture/Make Meltable", false, 35)]
        static void Meltable()
        {
            foreach (var go in Selection.gameObjects)
                if (go.GetComponent<MeshFilter>() && !go.GetComponent<MeltableObject>()) Undo.AddComponent<MeltableObject>(go);
        }

        [MenuItem("GameObject/Rupture/Make Meltable", true)]
        static bool CanMakeMeltable() => System.Array.Exists(Selection.gameObjects, go => go.GetComponent<MeshFilter>() && !go.GetComponent<MeltableObject>());

        [MenuItem("GameObject/Rupture/Make Dentable", false, 35)]
        static void Dentable()
        {
            foreach (var go in Selection.gameObjects)
                if (CanDent(go)) Undo.AddComponent<DentableObject>(go);
        }

        [MenuItem("GameObject/Rupture/Make Dentable", true)]
        static bool CanMakeDentable() => System.Array.Exists(Selection.gameObjects, CanDent);

        [MenuItem("GameObject/Rupture/Make Layered", false, 35)]
        static void Layered()
        {
            foreach (var go in Selection.gameObjects)
                if (CanLayer(go)) Undo.AddComponent<BreakableLayers>(go);
        }

        [MenuItem("GameObject/Rupture/Make Layered", true)]
        static bool CanMakeLayered() => System.Array.Exists(Selection.gameObjects, CanLayer);

        // (One that breaks by itself already would break twice.)
        static bool CanLayer(GameObject go) => go.GetComponent<MeshFilter>() && go.GetComponent<MeshRenderer>() && !go.GetComponent<BreakableObject>() && !go.GetComponent<BreakableLayers>();

        // (A car's own object often has no mesh: its parts have.)
        static bool CanDent(GameObject go) => go.GetComponentInChildren<MeshFilter>() && !go.GetComponent<DentableObject>();

        [MenuItem("GameObject/Rupture/Marks", false, 36)]
        static void Marks(MenuCommand command) => Make<RuptureMarks>("Rupture Marks", command);

        [MenuItem("GameObject/Rupture/Field/Shockwave", false, 35)]
        static void Shockwave(MenuCommand command) => Field("Rupture Shockwave", command, FieldKinds.Shockwave);

        [MenuItem("GameObject/Rupture/Field/Earthquake", false, 35)]
        static void Earthquake(MenuCommand command) => Field("Rupture Earthquake", command, FieldKinds.Earthquake);

        [MenuItem("GameObject/Rupture/Field/Gust", false, 35)]
        static void Gust(MenuCommand command) => Field("Rupture Gust", command, FieldKinds.Gust);

        [MenuItem("GameObject/Rupture/Field/Weak Zone", false, 35)]
        static void WeakZone(MenuCommand command) => Field("Rupture Weak Zone", command, FieldKinds.WeakZone);

        [MenuItem("GameObject/Rupture/Field/Hold in Mid-Air", false, 35)]
        static void Hold(MenuCommand command) => Field("Rupture Hold in Mid-Air", command, FieldKinds.Hold);

        static void Field(string name, MenuCommand command, System.Action<RuptureField> kind) => kind(Make<RuptureField>(name, command).GetComponent<RuptureField>());

        [MenuItem("GameObject/Rupture/Dust", false, 36)]
        static void Dust(MenuCommand command) => Make<RuptureDust>("Rupture Dust", command);

        [MenuItem("GameObject/Rupture/Sound", false, 37)]
        static void Sound(MenuCommand command) => Make<RuptureSound>("Rupture Sound", command);

        [MenuItem("GameObject/Rupture/Recorder", false, 38)]
        static void Recorder(MenuCommand command) => Make<RuptureRecorder>("Rupture Recorder", command);

        [MenuItem("GameObject/Rupture/World", false, 39)]
        static void World(MenuCommand command) => Make<RuptureWorld>("Rupture World", command);

        [MenuItem("GameObject/Rupture/Projectile", false, 30)]
        static void Projectile(MenuCommand command)
        {
            // A steel ball of half a metre: heavy enough to go through a wall. Give it a speed, or hang it on a joint.
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Rupture Projectile";
            go.AddComponent<RuptureProjectile>().GetComponent<Rigidbody>().mass = 500f;
            Place(go, command, inView: true);
        }

        [MenuItem("GameObject/Rupture/Manager", false, 39)]
        static void Manager(MenuCommand command) => Make<RuptureManager>("Rupture Manager", command);

        static GameObject Make<T>(string name, MenuCommand command)
            where T : Component
        {
            var go = new GameObject(name, typeof(T));
            Place(go, command, inView: true);
            return go;
        }

        // As Unity's own create menu does it: under the object that was clicked, or in the middle of the view, in the prefab that
        // is open if one is, selected, and undone in one step.
        internal static void Place(GameObject go, MenuCommand command, bool inView = false)
        {
            StageUtility.PlaceGameObjectInCurrentStage(go);
            if (command.context is GameObject parent) GameObjectUtility.SetParentAndAlign(go, parent);
            else if (inView && SceneView.lastActiveSceneView) go.transform.position = SceneView.lastActiveSceneView.pivot;
            GameObjectUtility.EnsureUniqueNameForSibling(go);
            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeGameObject = go;
        }
    }
}
