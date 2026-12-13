using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using vibrance.GUI.common;

namespace vibrance.GUI.Tests
{
    [TestClass]
    public class SettingsControllerTests
    {
        private string _file;

        [TestInitialize]
        public void CreateTemporaryFile()
        {
            _file = Path.Combine(Path.GetTempPath(), "vibranceGUI-test-" + Guid.NewGuid().ToString("N") + ".xml");
        }

        [TestCleanup]
        public void DeleteTemporaryFile()
        {
            if (File.Exists(_file))
                File.Delete(_file);
        }

        [TestMethod]
        public void GetLevelRange_MatchesEachDriver()
        {
            SettingsController.GetLevelRange(GraphicsAdapter.Nvidia, out int nvidiaDefault, out int nvidiaMin, out int nvidiaMax);
            Assert.AreEqual(0, nvidiaDefault);
            Assert.AreEqual(0, nvidiaMin);
            Assert.AreEqual(63, nvidiaMax);

            SettingsController.GetLevelRange(GraphicsAdapter.Amd, out int amdDefault, out int amdMin, out int amdMax);
            Assert.AreEqual(100, amdDefault);
            Assert.AreEqual(0, amdMin);
            Assert.AreEqual(300, amdMax);
        }

        [TestMethod]
        public void ExportThenImport_KeepsTheProfiles()
        {
            var resolution = new ResolutionModeWrapper { DmPelsWidth = 1280, DmPelsHeight = 960, DmBitsPerPel = 32, DmDisplayFrequency = 240 };
            var profiles = new List<ApplicationSetting>
            {
                new ApplicationSetting("cs2", @"C:\Games\cs2.exe", 40, resolution, true),
                new ApplicationSetting("dota2", @"C:\Games\dota2.exe", 20, null, false)
            };

            SettingsController.ExportProfiles(_file, profiles);
            var imported = SettingsController.ImportProfiles(_file, GraphicsAdapter.Nvidia);

            Assert.AreEqual(2, imported.Count);
            Assert.AreEqual("cs2", imported[0].Name);
            Assert.AreEqual(40, imported[0].IngameLevel);
            Assert.IsTrue(imported[0].IsResolutionChangeNeeded);
            Assert.AreEqual(resolution, imported[0].ResolutionSettings);
            Assert.IsNull(imported[1].ResolutionSettings);
        }

        [TestMethod]
        public void Import_CleansUpTheProfiles()
        {
            var profiles = new List<ApplicationSetting>
            {
                // Forward slashes are also valid Windows paths, and keep this test portable.
                new ApplicationSetting("", "C:/Games/cs2.exe", 500, null, false),
                new ApplicationSetting("duplicate", "c:/games/CS2.exe", 10, null, false),
                new ApplicationSetting("empty", "", 10, null, false),
                new ApplicationSetting("low", @"C:\Games\low.exe", -5, null, false)
            };
            SettingsController.ExportProfiles(_file, profiles);

            var imported = SettingsController.ImportProfiles(_file, GraphicsAdapter.Nvidia);

            CollectionAssert.AreEqual(new[] { "C:/Games/cs2.exe", @"C:\Games\low.exe" }, imported.Select(p => p.FileName).ToArray());
            Assert.AreEqual("cs2", imported[0].Name, "A missing name comes from the executable.");
            Assert.AreEqual(63, imported[0].IngameLevel, "Levels above the NVIDIA maximum are lowered.");
            Assert.AreEqual(0, imported[1].IngameLevel, "Levels below the minimum are raised.");
        }

        [TestMethod]
        public void Import_KeepsAmdLevelsUpTo300()
        {
            SettingsController.ExportProfiles(_file, new List<ApplicationSetting> { new ApplicationSetting("cs2", @"C:\Games\cs2.exe", 250, null, false) });

            Assert.AreEqual(250, SettingsController.ImportProfiles(_file, GraphicsAdapter.Amd)[0].IngameLevel);
        }

        [TestMethod]
        public void Import_FileThatIsNotAProfileList_ReturnsNull()
        {
            File.WriteAllText(_file, "this is not xml");
            Assert.IsNull(SettingsController.ImportProfiles(_file, GraphicsAdapter.Nvidia));

            File.WriteAllText(_file, "<?xml version=\"1.0\"?><Something />");
            Assert.IsNull(SettingsController.ImportProfiles(_file, GraphicsAdapter.Nvidia));
        }

        [TestMethod]
        public void Import_MissingFile_ReturnsNull()
        {
            Assert.IsNull(SettingsController.ImportProfiles(_file, GraphicsAdapter.Nvidia));
        }
    }
}
