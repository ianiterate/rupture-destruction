using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The skills that tell an AI coding agent how to work with Rupture: which component fits a task, the
    /// calls to make, the rules that keep a break working and how to check the result. They ship in the
    /// package's <c>Skills~</c> folder as <c>SKILL.md</c> files; <see cref="Install"/> copies them into a
    /// project, where an agent such as Claude Code finds them.
    /// </summary>
    public static class RuptureSkills
    {
        /// <summary>Where the skills are copied when no folder is given, from the project folder: <c>.claude/skills</c>.</summary>
        public const string DefaultFolder = ".claude/skills";

        /// <summary>The folder in the package that holds the skills, or null when the package cannot be found.</summary>
        public static string SourceFolder
        {
            get
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(RuptureSkills).Assembly);
                string folder = package != null ? Path.Combine(package.resolvedPath, "Skills~") : null;
                return folder != null && Directory.Exists(folder) ? folder : null;
            }
        }

        /// <summary>
        /// Copy the skills into the project, replacing an earlier copy of each. Other skills in the folder are
        /// left alone. Call it again after updating Rupture.
        /// </summary>
        /// <param name="folder">Where to put them, from the project folder or as a full path. Null: <see cref="DefaultFolder"/>.</param>
        /// <returns>How many skills were copied (0 when the package's skills cannot be found, said in the Console).</returns>
        public static int Install(string folder = null)
        {
            string source = SourceFolder;
            if (source == null)
            {
                Debug.LogWarning("Rupture: the package's Skills~ folder was not found, so no skills were installed.");
                return 0;
            }
            string project = Path.GetDirectoryName(Application.dataPath);
            string target = Path.GetFullPath(Path.Combine(project, folder ?? DefaultFolder));
            int copied = 0;
            foreach (string skill in Directory.GetDirectories(source))
            {
                if (!File.Exists(Path.Combine(skill, "SKILL.md"))) continue;
                string to = Path.Combine(target, Path.GetFileName(skill));
                Directory.CreateDirectory(to);
                foreach (string file in Directory.GetFiles(skill))
                    File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
                copied++;
            }
            return copied;
        }

        [MenuItem("Window/Rupture/Install AI Skills")]
        static void InstallFromMenu()
        {
            int copied = Install();
            if (copied > 0) Debug.Log($"Rupture: {copied} skills for AI coding agents installed in {DefaultFolder} in the project folder.");
        }
    }
}
