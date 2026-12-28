using System.Collections.Generic;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What the heaters of the open scene do, shown in the Scene view before the game plays: meltable objects sag and melt as
    /// they will in play, and the parts of baked buildings are coloured by the strength they have left. Nothing in the scene changes.
    /// </summary>
    static class HeatPreview
    {
        /// <summary>The longest time it shows, seconds.</summary>
        internal const float Longest = 60f;
        const double Budget = 0.04;           // s of work for each repaint

        static readonly Dictionary<MeltableObject, Melt> melts = new();

        /// <summary>How many seconds of heat are shown. 0: none.</summary>
        internal static float Seconds { get; private set; }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Drop;
            EditorApplication.playModeStateChanged += _ => Drop();
            Selection.selectionChanged += () => { if (!IsAbout(Selection.activeGameObject)) Drop(); };
            SceneView.duringSceneGui += _ => Draw();
            // (Handed to the camera before it draws, so that it has the light and the shadows of the scene, in every pipeline.)
            Camera.onPreCull += Submit;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += (_, camera) => Submit(camera);
        }

        static bool IsAbout(GameObject go) => go && (go.TryGetComponent<RuptureHeater>(out _) || go.TryGetComponent<MeltableObject>(out _));

        /// <summary>The slider, for the inspectors of what it is about.</summary>
        internal static void Slider()
        {
            float to = EditorGUILayout.Slider(new GUIContent(
                "Preview heat",
                "Shows in the Scene view what the scene's heaters have done after this many seconds: meltable objects sag and melt, and a baked building's parts are coloured by the strength they have left, red nothing. Nothing in the scene changes. No Play mode needed."), Seconds, 0f, Longest);
            if (!Mathf.Approximately(to, Seconds)) Show(to);
        }

        /// <summary>Shows what is so after this many seconds. 0: nothing.</summary>
        internal static void Show(float seconds)
        {
            Seconds = seconds;
            if (seconds <= 0f) Drop();
            SceneView.RepaintAll();
        }

        internal static void Drop()
        {
            Seconds = 0f;
            foreach (var melt in melts.Values) melt.Dispose();
            melts.Clear();
        }

        static List<RuptureHeater> Heaters()
        {
            var all = new List<RuptureHeater>(Object.FindObjectsByType<RuptureHeater>(FindObjectsInactive.Exclude));
            // (A selected one counts though it is off: many are switched on by the game.)
            all.RemoveAll(h => !h.enabled && !Selection.Contains(h.gameObject));
            return all;
        }

        static void Draw()
        {
            if (Seconds <= 0f || Application.isPlaying || Event.current.type != EventType.Repaint) return;
            var heaters = Heaters();
            if (Follow(heaters, Budget)) SceneView.RepaintAll();
            foreach (var building in Object.FindObjectsByType<BakedBuilding>(FindObjectsInactive.Exclude)) if (building.structure) Colour(building, heaters);
        }

        static void Submit(Camera camera)
        {
            if (Seconds <= 0f || Application.isPlaying || camera.cameraType != CameraType.SceneView) return;
            foreach (var melt in melts.Values) melt.Paint(camera);
        }

        /// <summary>Brings every meltable object nearer to the time shown, for so many seconds of work. True while there is more to do.</summary>
        internal static bool Follow(List<RuptureHeater> heaters, double budget)
        {
            int now = 17;
            foreach (var h in heaters) now = System.HashCode.Combine(now, h.transform.localToWorldMatrix, h.temperature, h.radius, h.range, h.speed);
            bool more = false;
            foreach (var one in Object.FindObjectsByType<MeltableObject>(FindObjectsInactive.Exclude))
            {
                int key = System.HashCode.Combine(now, SettingsOf(one));
                bool goesOn = melts.TryGetValue(one, out var melt) && melt.key == key && !melt.trial.IsPast(Seconds);
                if (!goesOn)
                {
                    // From the start: something was changed, or an earlier moment is asked for.
                    melt?.Dispose();
                    melts.Remove(one);
                    if (!Melt.TryBegin(one, key, out melt)) continue;
                    melts[one] = melt;
                }

                more |= melt.Run(heaters, Seconds, budget);
            }

            return more;
        }

        // A number that changes with where it stands and with every setting that shapes how it melts.
        static int SettingsOf(MeltableObject one)
        {
            var sum = default(System.HashCode);
            sum.Add(one.transform.localToWorldMatrix);
            sum.Add(one.Matter.Heat);
            sum.Add(one.heldBy);
            sum.Add(one.detail);
            sum.Add(one.flow);
            sum.Add(one.load);
            sum.Add(one.coolTime);
            sum.Add(one.drops);
            sum.Add(one.glowLight);
            return sum.ToHashCode();
        }

        // The parts of a building in the heat, by what is left of their strength: yellow most of it, red none.
        static void Colour(BakedBuilding building, List<RuptureHeater> heaters)
        {
            using var plain = PlainHandles.Begin();
            foreach (var (m, strength) in HeatReach.StrengthLeft(building, heaters, Seconds))
                PreviewDraw.Box(building.transform.localToWorldMatrix, building.structure.elements[m].bounds, 0.03f,
                    Color.Lerp(new Color(1f, 0.15f, 0.05f, 0.8f), new Color(1f, 0.85f, 0.3f, 0.2f), strength));
        }

        /// <summary>The mesh of an object as it is shown now, or null.</summary>
        internal static Mesh MeshOf(MeltableObject one) => melts.TryGetValue(one, out var melt) ? melt.trial.Hot.Mesh : null;

        /// <summary>The share of an object that has melted in what is shown now. False: it is not shown.</summary>
        internal static bool TryGetMelted(MeltableObject one, out float share)
        {
            bool isShown = melts.TryGetValue(one, out var melt);
            share = isShown ? melt.trial.Hot.Melted : 0f;
            return isShown;
        }

        // One object as it is drawn while it melts.
        sealed class Melt : System.IDisposable
        {
            internal int key;
            internal HeatTrial trial;
            MeltableObject one;
            readonly GlowLight shine = new(HideFlags.HideAndDontSave);
            readonly HiddenRenderers standIn = new();

            internal static bool TryBegin(MeltableObject one, int key, out Melt melt)
            {
                melt = null;
                var filter = one.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return false;   // (its Inspector says so)
                if (!HeatTrial.TryBegin(one, out var trial)) return false;
                melt = new Melt { one = one, key = key, trial = trial };
                melt.standIn.Hide(one.GetComponents<Renderer>());
                return true;
            }

            /// <summary>True while it has not come to the time shown.</summary>
            internal bool Run(List<RuptureHeater> heaters, float seconds, double budget)
            {
                bool more = trial.Run(heaters, seconds, budget);
                shine.Show(trial.Hot, one.glowLight, one.name, one.gameObject.scene);
                return more;
            }

            internal void Paint(Camera camera)
            {
                if (!one || !one.TryGetComponent<Renderer>(out var shown)) return;
                var materials = shown.sharedMaterials;
                var matrix = one.transform.localToWorldMatrix;
                var mesh = trial.Hot.Mesh;
                for (int sub = 0; sub < mesh.subMeshCount && materials.Length > 0; sub++)
                {
                    var material = materials[Mathf.Min(sub, materials.Length - 1)];
                    Graphics.RenderMesh(PreviewDraw.Lit(material ? material : PreviewDraw.Material, one.gameObject.layer, camera), mesh, sub, matrix);
                }

                trial.Hot.Draw(matrix, shown, false, one.glow, camera);
            }

            public void Dispose()
            {
                standIn.Show();
                shine.Remove();
                trial.Dispose();
            }
        }
    }
}
