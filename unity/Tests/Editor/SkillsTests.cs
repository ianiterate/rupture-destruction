using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rupture.Editor;

namespace Rupture.Tests
{
    // The skills for AI coding agents: each is well formed, points only at pages that exist, and installs.
    public class SkillsTests
    {
        [Test]
        public void EverySkillHasANameThatMatchesItsFolderAndADescription()
        {
            string source = RuptureSkills.SourceFolder;
            Assert.IsNotNull(source, "the package's Skills~ folder");
            string[] skills = Directory.GetDirectories(source);
            Assert.GreaterOrEqual(skills.Length, 6);
            foreach (string skill in skills)
            {
                string text = File.ReadAllText(Path.Combine(skill, "SKILL.md"));
                StringAssert.StartsWith("---\n", text, skill);
                Match name = Regex.Match(text, @"^name: (.+)$", RegexOptions.Multiline);
                Match description = Regex.Match(text, @"^description: (.+)$", RegexOptions.Multiline);
                Assert.AreEqual(Path.GetFileName(skill), name.Groups[1].Value.Trim(), skill);
                Assert.Greater(description.Groups[1].Value.Length, 80, skill + ": a description an agent can pick it by");
                Assert.Less(description.Groups[1].Value.Length, 1024, skill + ": description too long");
            }
        }

        [Test]
        public void EveryPageASkillPointsToExists()
        {
            string source = RuptureSkills.SourceFolder;
            string package = Path.GetDirectoryName(source);
            foreach (string file in Directory.GetFiles(source, "SKILL.md", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"`((?:Documentation~|Samples~|Runtime)/[^`<>]+)`"))
                {
                    string path = Path.Combine(package, m.Groups[1].Value);
                    Assert.IsTrue(File.Exists(path) || Directory.Exists(path), $"{Path.GetFileName(Path.GetDirectoryName(file))} points to {m.Groups[1].Value}, which is not in the package");
                }
        }

        [Test]
        public void InstallCopiesEverySkillAndLeavesOthersAlone()
        {
            string folder = Path.Combine(Path.GetTempPath(), "rupture-skills-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(folder, "someone-elses"));
                File.WriteAllText(Path.Combine(folder, "someone-elses", "SKILL.md"), "theirs");
                int copied = RuptureSkills.Install(folder);
                Assert.AreEqual(Directory.GetDirectories(RuptureSkills.SourceFolder).Length, copied);
                Assert.IsTrue(File.Exists(Path.Combine(folder, "rupture-unity", "SKILL.md")));
                Assert.AreEqual("theirs", File.ReadAllText(Path.Combine(folder, "someone-elses", "SKILL.md")));
                Assert.AreEqual(copied, RuptureSkills.Install(folder), "installing again replaces");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void EverySkillIsNamedForUnity()
        {
            foreach (string skill in Directory.GetDirectories(RuptureSkills.SourceFolder))
            {
                StringAssert.IsMatch("^rupture-unity(-[a-z-]+)?$", Path.GetFileName(skill));
                StringAssert.Contains("Unity", File.ReadAllLines(Path.Combine(skill, "SKILL.md"))[2], "its description says for which engine it is");
            }
        }

        [Test]
        public void InstallTakesAwayOnlyItsOwnCopiesUnderTheOldNames()
        {
            string folder = Path.Combine(Path.GetTempPath(), "rupture-skills-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string[] old = { "rupture", "rupture-breakable-object", "rupture-buildings", "rupture-heat", "rupture-impact", "rupture-scene", "rupture-troubleshooting", "rupture-weapons" };
                foreach (string name in old) Write(folder, name, Ours(name));
                Write(folder, "rupture-something", Ours("rupture-something"));
                int copied = RuptureSkills.Install(folder);
                foreach (string name in old) Assert.IsFalse(Directory.Exists(Path.Combine(folder, name)), name + " is gone");
                Assert.IsTrue(File.Exists(Path.Combine(folder, "rupture-something", "SKILL.md")), "a folder of somebody's own stays");
                Assert.AreEqual(copied + 1, Directory.GetDirectories(folder).Length);

                Write(folder, "rupture", "---\nname: rupture\ndescription: My own notes.\n---\n");
                Write(folder, "rupture-scene", "---\nname: my-scene\ndescription: Rupture in Unity.\n---\n");
                Write(folder, "rupture-impact", "---\nname: rupture-impact\ndescription: Rupture in Godot.\n---\n");
                Write(folder, "rupture-heat", Ours("rupture-heat"));
                File.WriteAllText(Path.Combine(folder, "rupture-heat", "notes.md"), "mine");
                Directory.CreateDirectory(Path.Combine(folder, "rupture-weapons"));
                RuptureSkills.Install(folder);
                foreach (string name in new[] { "rupture", "rupture-scene", "rupture-impact", "rupture-heat" })
                    Assert.IsTrue(File.Exists(Path.Combine(folder, name, "SKILL.md")), name + " is not Rupture's own or holds something else: it stays");
                Assert.IsTrue(File.Exists(Path.Combine(folder, "rupture-heat", "notes.md")));
                Assert.IsTrue(Directory.Exists(Path.Combine(folder, "rupture-weapons")), "an empty folder is not ours");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        static string Ours(string name) => $"---\nname: {name}\ndescription: Work with Rupture in Unity.\n---\n";

        static void Write(string folder, string skill, string text)
        {
            Directory.CreateDirectory(Path.Combine(folder, skill));
            File.WriteAllText(Path.Combine(folder, skill, "SKILL.md"), text);
        }
    }
}
