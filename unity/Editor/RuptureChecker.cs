using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rupture.Editor
{
    /// <summary>
    /// Looks through the open scenes for set-ups that will not break as meant: a mesh that cannot be read, a
    /// building never baked or baked before its pieces moved, a piece nothing holds up, a blade with no
    /// collider, and so on. <c>RuptureChecker.Check()</c> returns the findings; Window > Rupture > Scene Check
    /// lists them, selects what each is about, and fixes the simple ones with a click.
    /// </summary>
    public static partial class RuptureChecker
    {
        /// <summary>Check everything in the open scenes.</summary>
        /// <returns>What was found, errors first.</returns>
        public static List<RuptureFinding> Check()
        {
            var found = new List<RuptureFinding>();
            foreach (var one in Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Include)) CheckObject(one, found);
            foreach (var one in Object.FindObjectsByType<BreakableBuilding>(FindObjectsInactive.Include)) CheckBuilding(one, found);
            CheckBaked(found);
            CheckStrikers(found);
            CheckScene(found);
            CheckHeat(found);
            CheckFields(found);
            found.Sort((x, y) => y.Error.CompareTo(x.Error));
            return found;
        }

        static T[] All<T>()
            where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);

        // It will not work as it is.
        static void Wrong(this List<RuptureFinding> found, Object about, string message, Action fix = null) =>
            found.Add(new RuptureFinding(true, message, about, fix));

        // It works, but probably not as meant.
        static void Doubtful(this List<RuptureFinding> found, Object about, string message, Action fix = null) =>
            found.Add(new RuptureFinding(false, message, about, fix));

        static bool IsStatic(GameObject go) => (GameObjectUtility.GetStaticEditorFlags(go) & StaticEditorFlags.BatchingStatic) != 0;

        static void UntickStatic(GameObject go)
        {
            Undo.RecordObject(go, "Untick Batching Static");
            GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) & ~StaticEditorFlags.BatchingStatic);
        }
    }
}
