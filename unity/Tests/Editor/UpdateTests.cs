using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Rupture.Editor;

namespace Rupture.Tests
{
    /// <summary>The look for a newer version: what it reads, when it looks, and that it tells of each version once.</summary>
    public class UpdateTests
    {
        static readonly DateTime Today = new(2027, 1, 10, 12, 0, 0, DateTimeKind.Utc);

        sealed class Notes : IUpdateNotes
        {
            readonly Dictionary<string, string> kept = new();

            public string Read(string name) => kept.TryGetValue(name, out string text) ? text : string.Empty;

            public void Write(string name, string text) => kept[name] = text;
        }

        static UpdateCheck Check(string there, string installed = "0.2.0") => new(installed, new Notes(), () => Task.FromResult(there));

        static bool Look(UpdateCheck check) => check.Look(Today).GetAwaiter().GetResult();

        [TestCase("0.3.0", "0.2.0", true)]
        [TestCase("0.10.0", "0.9.0", true)]
        [TestCase("1.0.0", "1.0.0-beta", true)]
        [TestCase("1.0.0-beta", "1.0.0", false)]
        [TestCase("0.2.0", "0.2.0", false)]
        [TestCase("0.1.9", "0.2.0", false)]
        [TestCase("soon", "0.2.0", false)]
        [TestCase("", "0.2.0", false)]
        public void KnowsWhichIsNewer(string one, string other, bool newer) => Assert.AreEqual(newer, UpdateCheck.IsNewer(one, other));

        [Test]
        public void ReadsBothEnginesFiles()
        {
            Assert.AreEqual("0.3.0", UpdateCheck.VersionIn("{\r\n  \"name\": \"x\",\r\n  \"version\": \"0.3.0\",\r\n  \"unity\": \"6000.5\"\r\n}"));
            Assert.AreEqual("0.3.0", UpdateCheck.VersionIn("[plugin]\n\nname=\"Rupture\"\nversion=\"0.3.0\"\nscript=\"RupturePlugin.cs\"\n"));
            foreach (string wrong in new[] { null, "", "404: Not Found", "<html>\"version\"</html>", "\"version\": \"soon\"" }) Assert.IsNull(UpdateCheck.VersionIn(wrong), wrong);
        }

        [Test]
        public void ReadsThePackagesOwnVersion()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UpdateCheck).Assembly);
            Assert.AreEqual(package.version, UpdateCheck.VersionIn(System.IO.File.ReadAllText(System.IO.Path.Combine(package.resolvedPath, "package.json"))));
        }

        [Test]
        public void TellsOfANewVersionOnce()
        {
            var check = Check("\"version\": \"0.3.0\"".Insert(0, "{ "));
            Assert.IsFalse(check.TellOnce(), "nothing was looked up yet");
            Assert.IsTrue(Look(check));
            Assert.IsTrue(check.IsBehind);
            StringAssert.Contains("0.3.0 is available", check.Words);
            Assert.IsTrue(check.TellOnce());
            Assert.IsFalse(check.TellOnce(), "once is enough");
        }

        [Test]
        public void SaysNothingWhenItIsTheNewest()
        {
            var check = Check("version=\"0.2.0\"");
            Assert.IsTrue(Look(check));
            Assert.IsFalse(check.TellOnce());
            StringAssert.Contains("the newest version", check.Words);
        }

        [Test]
        public void LooksOnceADayAndNotWhenOff()
        {
            var check = Check(null);
            Assert.IsTrue(check.IsDue(Today));
            Assert.IsFalse(Look(check), "nothing could be read");
            Assert.IsFalse(check.IsDue(Today.AddHours(23)), "a failed look counts too");
            Assert.IsTrue(check.IsDue(Today.AddHours(24)));
            Assert.IsTrue(check.IsDue(Today.AddYears(-1)), "the clock was set back");
            check.On = false;
            Assert.IsFalse(check.IsDue(Today.AddDays(9)));
            check.On = true;
            Assert.IsTrue(check.IsDue(Today.AddDays(9)));
            Assert.IsFalse(Check(null, null).IsDue(Today), "an unknown version cannot be behind");
        }
    }
}
