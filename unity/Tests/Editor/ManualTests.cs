using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>The help button of every component opens the page the manual has about it.</summary>
    public class ManualTests
    {
        [Test]
        public void EveryPageOfTheManualIsBehindAHelpButton()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(BreakableObject).Assembly);
            var pages = Directory.GetFiles(Path.Combine(package.resolvedPath, "Documentation~", "components"), "*.md").Select(Path.GetFileNameWithoutExtension).ToList();
            Assert.That(pages, Is.Not.Empty);
            var kinds = typeof(BreakableObject).Assembly.GetTypes().Where(t => t.IsPublic && !t.IsAbstract).ToList();
            Assert.That(pages.Except(kinds.Select(k => k.Name)), Is.Empty, "pages about nothing");
            foreach (var kind in kinds.Where(t => t.IsSubclassOf(typeof(MonoBehaviour)) || t.IsSubclassOf(typeof(ScriptableObject))))
            {
                string help = kind.GetCustomAttribute<HelpURLAttribute>(false)?.URL;
                string menu = kind.GetCustomAttribute<AddComponentMenu>(false)?.componentMenu;
                Assert.That(help, Is.EqualTo(pages.Contains(kind.Name) ? Manual.Components + kind.Name + ".md" : null), kind.Name);
                if (!string.IsNullOrEmpty(menu)) Assert.That(help, Is.Not.Null, kind.Name + " can be added by hand, so it has a page");
            }
        }
    }
}
