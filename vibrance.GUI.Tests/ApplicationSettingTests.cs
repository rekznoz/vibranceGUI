using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using vibrance.GUI.common;

namespace vibrance.GUI.Tests
{
    [TestClass]
    public class ApplicationSettingTests
    {
        private static ApplicationSetting Profile(string path, int level = 10)
        {
            // The name is the file name without extension, as vibranceGUI saves it.
            string name = path.Substring(path.LastIndexOf('\\') + 1).Replace(".exe", "");
            return new ApplicationSetting(name, path, level, null, false);
        }

        [TestMethod]
        public void SamePath_IgnoresCase()
        {
            Assert.IsTrue(ApplicationSetting.SamePath(@"C:\Games\CS2.exe", @"c:\games\cs2.EXE"));
            Assert.IsFalse(ApplicationSetting.SamePath(@"C:\Games\cs2.exe", @"D:\Games\cs2.exe"));
        }

        [TestMethod]
        public void Equals_IgnoresPathCase_AndHashCodesMatch()
        {
            var first = Profile(@"C:\Games\CS2.exe");
            var second = Profile(@"c:\games\cs2.exe");

            Assert.AreEqual(first, second);
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
            Assert.AreEqual(1, new HashSet<ApplicationSetting> { first, second }.Count);
        }

        [TestMethod]
        public void GetHashCode_WithoutFileName_DoesNotThrow()
        {
            var profile = new ApplicationSetting();
            profile.GetHashCode();
            Assert.AreNotEqual(profile, Profile(@"C:\Games\cs2.exe"));
        }

        [TestMethod]
        public void FindForProcess_OneProfileWithTheName_DoesNotReadThePath()
        {
            var profiles = new List<ApplicationSetting> { Profile(@"C:\Games\cs2.exe"), Profile(@"C:\Games\dota2.exe") };

            var found = ApplicationSetting.FindForProcess(profiles, "CS2",
                () => throw new AssertFailedException("The path should only be read when two profiles share a name."));

            Assert.AreSame(profiles[0], found);
        }

        [TestMethod]
        public void FindForProcess_TwoProfilesWithTheSameName_UsesThePath()
        {
            var profiles = new List<ApplicationSetting> { Profile(@"C:\GameA\game.exe", 10), Profile(@"D:\GameB\game.exe", 20) };

            var found = ApplicationSetting.FindForProcess(profiles, "game", () => @"d:\gameb\GAME.exe");

            Assert.AreSame(profiles[1], found);
        }

        [TestMethod]
        public void FindForProcess_TwoProfilesWithTheSameName_UnknownPath_UsesTheFirst()
        {
            var profiles = new List<ApplicationSetting> { Profile(@"C:\GameA\game.exe"), Profile(@"D:\GameB\game.exe") };

            Assert.AreSame(profiles[0], ApplicationSetting.FindForProcess(profiles, "game", () => null));
        }

        [TestMethod]
        public void FindForProcess_NoMatch_ReturnsNull()
        {
            var profiles = new List<ApplicationSetting> { Profile(@"C:\Games\cs2.exe") };

            Assert.IsNull(ApplicationSetting.FindForProcess(profiles, "notepad", () => null));
            Assert.IsNull(ApplicationSetting.FindForProcess(profiles, null, () => null));
            Assert.IsNull(ApplicationSetting.FindForProcess(new List<ApplicationSetting>(), "cs2", () => null));
        }
    }
}
