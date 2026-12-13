using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using vibrance.GUI.common;
using vibrance.GUI.NVIDIA;

namespace vibrance.GUI.Tests
{
    [TestClass]
    public class NvidiaVibranceValueWrapperTests
    {
        [TestMethod]
        public void Find_KeepsLevelsInsideTheNvidiaRange()
        {
            Assert.AreEqual(0, NvidiaVibranceValueWrapper.Find(-20).Value);
            Assert.AreEqual(63, NvidiaVibranceValueWrapper.Find(1000).Value);
        }

        [TestMethod]
        public void Find_LevelMissingFromTheTable_UsesTheNextOne()
        {
            Assert.AreEqual(3, NvidiaVibranceValueWrapper.Find(2).Value);
            Assert.AreEqual(50, NvidiaVibranceValueWrapper.Find(0).Percentage);
        }
    }

    [TestClass]
    public class ResolutionModeWrapperTests
    {
        private static ResolutionModeWrapper Mode(uint width, uint height, uint frequency)
        {
            return new ResolutionModeWrapper { DmPelsWidth = width, DmPelsHeight = height, DmBitsPerPel = 32, DmDisplayFrequency = frequency };
        }

        [TestMethod]
        public void EqualModes_HaveTheSameHashCode()
        {
            var modes = new HashSet<ResolutionModeWrapper> { Mode(1920, 1080, 144), Mode(1920, 1080, 144), Mode(1920, 1080, 60) };

            Assert.AreEqual(2, modes.Count);
            Assert.AreEqual(Mode(1280, 960, 240), Mode(1280, 960, 240));
            Assert.AreNotEqual(Mode(1280, 960, 240), Mode(1280, 1024, 240));
        }
    }

    [TestClass]
    public class ToggleHotkeyTests
    {
        [TestMethod]
        public void IsValid_NeedsCtrlOrAltAndARealKey()
        {
            Assert.IsTrue(ToggleHotkey.IsValid(Keys.Control | Keys.Alt | Keys.V));
            Assert.IsTrue(ToggleHotkey.IsValid(Keys.Alt | Keys.F5));
            Assert.IsFalse(ToggleHotkey.IsValid(Keys.V));
            Assert.IsFalse(ToggleHotkey.IsValid(Keys.Shift | Keys.V));
            Assert.IsFalse(ToggleHotkey.IsValid(Keys.Control | Keys.ControlKey));
            Assert.IsFalse(ToggleHotkey.IsValid(Keys.None));
        }

        [TestMethod]
        public void Format_ShowsReadableNames()
        {
            Assert.AreEqual("Ctrl + Alt + V", ToggleHotkey.Format(Keys.Control | Keys.Alt | Keys.V));
            Assert.AreEqual("Ctrl + Shift + 1", ToggleHotkey.Format(Keys.Control | Keys.Shift | Keys.D1));
            Assert.AreEqual("Alt + Num 5", ToggleHotkey.Format(Keys.Alt | Keys.NumPad5));
        }
    }

    [TestClass]
    public class UpdateCheckerTests
    {
        [TestMethod]
        public void ParseReleaseVersion_ReadsTheTag()
        {
            Assert.AreEqual(new Version(2, 6, 0), UpdateChecker.ParseReleaseVersion("{\"url\":\"x\",\"tag_name\": \"v2.6.0\",\"name\":\"2.6\"}"));
            Assert.AreEqual(new Version(3, 0, 0), UpdateChecker.ParseReleaseVersion("{\"tag_name\":\"3.0\"}"));
        }

        [TestMethod]
        public void ParseReleaseVersion_WithoutAVersionTag_ReturnsNull()
        {
            Assert.IsNull(UpdateChecker.ParseReleaseVersion("{\"message\":\"Not Found\"}"));
            Assert.IsNull(UpdateChecker.ParseReleaseVersion("{\"tag_name\":\"latest\"}"));
            Assert.IsNull(UpdateChecker.ParseReleaseVersion(null));
        }

        [TestMethod]
        public void Normalize_TreatsMissingPartsAsZero()
        {
            Assert.AreEqual(UpdateChecker.Normalize(new Version(2, 5)), UpdateChecker.Normalize(new Version(2, 5, 0, 0)));
            Assert.IsTrue(UpdateChecker.Normalize(new Version(2, 5, 1)) > UpdateChecker.Normalize(new Version(2, 5, 0, 0)));
        }
    }
}
