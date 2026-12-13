using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using vibrance.GUI.NVIDIA;

namespace vibrance.GUI.common
{

    class SettingsController : ISettingsController
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetPrivateProfileString(
           string lpAppName,
           string lpKeyName,
           string lpDefault,
           StringBuilder lpReturnedString,
           uint nSize,
           string lpFileName);


        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool WritePrivateProfileString(string lpAppName,
          string lpKeyName, string lpString, string lpFileName);

        const string SzSectionName = "Settings";
        const string SzKeyNameInactive = "inactiveValue";
        const string SzKeyNameAffectPrimaryMonitorOnly = "affectPrimaryMonitorOnly";
        const string SzKeyNameNeverSwitchResolution = "neverSwitchResolution";
        const string SzKeyNameLanguage = "language";
        internal const string SzKeyNameTrayHintShown = "trayHintShown";
        const string SzKeyNameToggleHotkey = "toggleHotkey";
        internal const string SzKeyNameCheckForUpdates = "checkForUpdates";
        internal const string SzKeyNameLastUpdateCheck = "lastUpdateCheck";

        private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vibranceGUI");
        private readonly string _fileName = Path.Combine(SettingsDirectory, "vibranceGUI.ini");
        private readonly string _fileNameApplicationSettings = Path.Combine(SettingsDirectory, "applicationData.xml");

        /// <summary>True when applicationData.xml exists but could not be read during the last ReadVibranceSettings call.</summary>
        internal bool ProfilesUnreadable { get; private set; }

        /// <summary>Copy of the unreadable profiles file, or null if no copy could be made.</summary>
        internal string ProfilesBackupPath { get; private set; }

        /// <summary>Default, minimum and maximum vibrance levels for each graphics provider.</summary>
        internal static void GetLevelRange(GraphicsAdapter graphicsAdapter, out int defaultLevel, out int minLevel, out int maxLevel)
        {
            if (graphicsAdapter == GraphicsAdapter.Amd)
            {
                defaultLevel = 100;
                minLevel = 0;
                maxLevel = 300;
                return;
            }

            defaultLevel = NvidiaDynamicVibranceProxy.NvapiDefaultLevel;
            minLevel = NvidiaDynamicVibranceProxy.NvapiDefaultLevel;
            maxLevel = NvidiaDynamicVibranceProxy.NvapiMaxLevel;
        }

        public bool SetVibranceSettings(string windowsLevel, string affectPrimaryMonitorOnly, string neverSwitchResolution, List<ApplicationSetting> applicationSettings)
        {
            string temporaryFile = _fileNameApplicationSettings + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                XmlSerializer serializer = new XmlSerializer(typeof(List<ApplicationSetting>));
                using (var writer = XmlWriter.Create(temporaryFile, new XmlWriterSettings { Indent = true }))
                {
                    serializer.Serialize(writer, applicationSettings);
                }

                if (!WritePrivateProfileString(SzSectionName, SzKeyNameInactive, windowsLevel, _fileName) ||
                    !WritePrivateProfileString(SzSectionName, SzKeyNameAffectPrimaryMonitorOnly, affectPrimaryMonitorOnly, _fileName) ||
                    !WritePrivateProfileString(SzSectionName, SzKeyNameNeverSwitchResolution, neverSwitchResolution, _fileName))
                {
                    return false;
                }

                if (File.Exists(_fileNameApplicationSettings))
                    File.Replace(temporaryFile, _fileNameApplicationSettings, null);
                else
                    File.Move(temporaryFile, _fileNameApplicationSettings);

                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                Trace.TraceError("Could not save vibranceGUI settings: {0}", ex);
                return false;
            }
            finally
            {
                try
                {
                    File.Delete(temporaryFile);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Trace.TraceWarning("Could not delete temporary settings file: {0}", ex);
                }
            }
        }

        public bool SetVibranceSetting(string szKeyName, string value)
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                return WritePrivateProfileString(SzSectionName, szKeyName, value, _fileName);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Trace.TraceError("Could not save vibranceGUI setting: {0}", ex);
                return false;
            }
        }

        /// <summary>Returns the saved language code, or an empty string if none was saved yet.</summary>
        internal string ReadLanguage()
        {
            return ReadValue(SzKeyNameLanguage, "");
        }

        internal bool SaveLanguage(string language)
        {
            return SetVibranceSetting(SzKeyNameLanguage, language);
        }

        /// <summary>The saved on/off shortcut, or Keys.None when there is none or it is not valid.</summary>
        internal System.Windows.Forms.Keys ReadToggleHotkey()
        {
            var keys = int.TryParse(ReadValue(SzKeyNameToggleHotkey, "0"), out int value)
                ? (System.Windows.Forms.Keys)value
                : System.Windows.Forms.Keys.None;
            return ToggleHotkey.IsValid(keys) ? keys : System.Windows.Forms.Keys.None;
        }

        internal bool SaveToggleHotkey(System.Windows.Forms.Keys keys)
        {
            return SetVibranceSetting(SzKeyNameToggleHotkey, ((int)keys).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        internal bool ReadFlag(string szKeyName)
        {
            return bool.TryParse(ReadValue(szKeyName, "false"), out bool value) && value;
        }

        internal string ReadSetting(string szKeyName, string defaultValue)
        {
            return ReadValue(szKeyName, defaultValue);
        }

        private string ReadValue(string szKeyName, string defaultValue)
        {
            var value = new StringBuilder(1024);
            GetPrivateProfileString(SzSectionName, szKeyName, defaultValue, value, (uint)value.Capacity, _fileName);
            return value.ToString().Trim();
        }

        public void ReadVibranceSettings(GraphicsAdapter graphicsAdapter, out int vibranceWindowsLevel, out bool affectPrimaryMonitorOnly, out bool neverSwitchResolution, out List<ApplicationSetting> applicationSettings)
        {
            GetLevelRange(graphicsAdapter, out int defaultLevel, out int minLevel, out int maxLevel);

            vibranceWindowsLevel = defaultLevel;
            affectPrimaryMonitorOnly = false;
            neverSwitchResolution = false;
            applicationSettings = new List<ApplicationSetting>();
            ProfilesUnreadable = false;
            ProfilesBackupPath = null;

            // Each value falls back to its own default, so one unreadable value never discards the others.
            if (File.Exists(_fileName))
            {
                if (int.TryParse(ReadValue(SzKeyNameInactive, ""), out int level) && level >= minLevel && level <= maxLevel)
                    vibranceWindowsLevel = level;
                affectPrimaryMonitorOnly = ReadFlag(SzKeyNameAffectPrimaryMonitorOnly);
                neverSwitchResolution = ReadFlag(SzKeyNameNeverSwitchResolution);
            }

            if (File.Exists(_fileNameApplicationSettings))
            {
                try
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(List<ApplicationSetting>));
                    using (var reader = XmlReader.Create(_fileNameApplicationSettings))
                    {
                        applicationSettings = (List<ApplicationSetting>)serializer.Deserialize(reader) ?? new List<ApplicationSetting>();
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is XmlException || ex is IOException || ex is UnauthorizedAccessException)
                {
                    Trace.TraceError("Could not read vibranceGUI game profiles: {0}", ex);
                    applicationSettings = new List<ApplicationSetting>();
                    ProfilesUnreadable = true;
                    ProfilesBackupPath = BackUpFile(_fileNameApplicationSettings);
                }
            }

            applicationSettings = NormalizeProfiles(applicationSettings, minLevel, maxLevel);
        }

        /// <summary>Writes the game profiles to a file chosen by the user, in the same format as applicationData.xml.</summary>
        internal static void ExportProfiles(string path, List<ApplicationSetting> profiles)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(List<ApplicationSetting>));
            using (var writer = XmlWriter.Create(path, new XmlWriterSettings { Indent = true }))
                serializer.Serialize(writer, profiles);
        }

        /// <summary>
        /// Reads game profiles exported by vibranceGUI, or an applicationData.xml copy.
        /// Returns null when the file cannot be read or is not a profiles file.
        /// </summary>
        internal static List<ApplicationSetting> ImportProfiles(string path, GraphicsAdapter graphicsAdapter)
        {
            GetLevelRange(graphicsAdapter, out _, out int minLevel, out int maxLevel);
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(List<ApplicationSetting>));
                using (var reader = XmlReader.Create(path))
                {
                    var profiles = (List<ApplicationSetting>)serializer.Deserialize(reader);
                    return profiles == null ? null : NormalizeProfiles(profiles, minLevel, maxLevel);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is XmlException || ex is IOException || ex is UnauthorizedAccessException)
            {
                Trace.TraceError("Could not import vibranceGUI game profiles from {0}: {1}", path, ex);
                return null;
            }
        }

        /// <summary>Drops empty entries and duplicates, fills missing names and keeps levels in range.</summary>
        private static List<ApplicationSetting> NormalizeProfiles(List<ApplicationSetting> profiles, int minLevel, int maxLevel)
        {
            var result = new List<ApplicationSetting>();
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ApplicationSetting profile in profiles.Where(profile => profile != null && !string.IsNullOrWhiteSpace(profile.FileName)))
            {
                if (!paths.Add(profile.FileName))
                    continue;

                if (string.IsNullOrWhiteSpace(profile.Name))
                    profile.Name = Path.GetFileNameWithoutExtension(profile.FileName);
                profile.IngameLevel = Math.Max(minLevel, Math.Min(maxLevel, profile.IngameLevel));
                result.Add(profile);
            }
            return result;
        }

        private static string BackUpFile(string path)
        {
            string backup = path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
            try
            {
                File.Copy(path, backup, true);
                return backup;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Trace.TraceError("Could not back up {0}: {1}", path, ex);
                return null;
            }
        }
    }
}
