using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.Rendering;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Rupture.Showcase.Setup
{
    /// <summary>All that the testing hall needs of a project: a few packages, and the settings for light that bounces.</summary>
    static class Needs
    {
        const string InputHandling = "activeInputHandler", Waits = "Rupture.Showcase.StartAgain";
        const int OldInputOnly = 0, BothInputs = 2;
        const bool IsNew =
#if UNITY_6000_7_OR_NEWER
            true;
#else
            false;
#endif

        /// <summary>All of them.</summary>
        internal static IReadOnlyList<Need> All { get; } = new[]
        {
            new Need("Unity 6.7 or later", "The light that bounces came with it. Rupture itself, and its other demos, work from Unity 6.5 on.", () => IsNew, null),
            Package("com.unity.render-pipelines.universal", "Universal Render Pipeline", "The hall is drawn with it."),
            Package("com.unity.inputsystem", "Input System", "Keys and mouse."),
            Package("com.unity.modules.uielements", "UI Toolkit", "The panels, the menu and the title."),
            Package("com.unity.modules.vehicles", "Vehicles module", "The wheels of the dozer."),
            new Need("Active Input Handling: Both", "With only the old input no key or button is heard. The Editor starts again for it. What your own scenes use goes on working.", () => InputHandler.intValue != OldInputOnly, ListenToBoth),
            new Need("Color Space: Linear", "The hall is lit for it, as nearly every new project is. Scenes that you made in Gamma will look different.", () => PlayerSettings.colorSpace == ColorSpace.Linear, () => PlayerSettings.colorSpace = ColorSpace.Linear),
            new Need("Static Batching off", "The light that bounces (picture High) reads the meshes as they are.", () => !PlayerSettings.GetStaticBatchingForPlatform(Target), () => PlayerSettings.SetStaticBatchingForPlatform(Target, false)),
            new Need("Default Mesh Buffer Target: Raw", "The same.", () => EditorGraphicsSettings.defaultMeshBufferTarget == DefaultMeshBufferTarget.Raw, () => EditorGraphicsSettings.defaultMeshBufferTarget = DefaultMeshBufferTarget.Raw),
        };

        /// <summary>Whether what is missing can be given to the project.</summary>
        internal static bool CanBeMet => IsNew;

        /// <summary>Whether the project has all of it.</summary>
        internal static bool AreMet => All.All(one => one.IsMet());

        /// <summary>Whether the Editor has to start again: input is chosen as it starts.</summary>
        internal static bool HasToStartAgain => SessionState.GetBool(Waits, false);

        /// <summary>Starts the Editor again with this project.</summary>
        internal static void StartAgain() => EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());

        static BuildTarget Target => EditorUserBuildSettings.activeBuildTarget;

        static SerializedProperty InputHandler => new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton(nameof(PlayerSettings))).FindProperty(InputHandling);

        static Need Package(string name, string what, string why) => new(what, why, () => PackageInfo.FindForPackageName(name) != null, null, name);

        /// <summary>Gives the project all that it lacks. The packages come last: with them the scripts of the hall are compiled.</summary>
        internal static void MeetAll()
        {
            var lacks = All.Where(one => !one.IsMet()).ToArray();
            foreach (var one in lacks) one.Meet?.Invoke();
            AssetDatabase.SaveAssets();
            string[] packages = lacks.Where(one => one.Package != null).Select(one => one.Package).ToArray();
            if (packages.Length > 0) Client.AddAndRemove(packages);
        }

        static void ListenToBoth()
        {
            var handler = InputHandler;
            handler.intValue = BothInputs;
            handler.serializedObject.ApplyModifiedProperties();
            SessionState.SetBool(Waits, true);
        }
    }
}
