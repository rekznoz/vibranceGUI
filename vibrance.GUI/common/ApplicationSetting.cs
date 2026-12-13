using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace vibrance.GUI.common
{
    public class ApplicationSetting
    {
        public string Name { get; set; }
        public string FileName { get; set; }
        public int IngameLevel { get; set; }
        public bool IsResolutionChangeNeeded { get; set; }
        [XmlElement(IsNullable = true)]
        public ResolutionModeWrapper ResolutionSettings { get; set; }

        public ApplicationSetting(){ }

        public ApplicationSetting(string name, string fileName, int ingameLevel, ResolutionModeWrapper resolutionSettings, bool isResolutionChangeNeeded)
        {
            this.Name = name;
            this.FileName = fileName;
            this.IngameLevel = ingameLevel;
            this.ResolutionSettings = resolutionSettings;
            this.IsResolutionChangeNeeded = isResolutionChangeNeeded;
        }

        /// <summary>Windows paths are case-insensitive, so profiles compare them the same way.</summary>
        internal static bool SamePath(string first, string second)
        {
            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Finds the profile for a running process: an exact executable path first, so two games with the
        /// same file name keep separate profiles, then the process name as before.
        /// </summary>
        /// <summary>
        /// Finds the profile by executable name. Only when several profiles share that name is the
        /// full path read, because reading it opens the process.
        /// </summary>
        internal static ApplicationSetting FindForProcess(IList<ApplicationSetting> profiles, string processName, Func<string> getProcessPath)
        {
            if (profiles == null || profiles.Count == 0 || string.IsNullOrEmpty(processName))
                return null;

            var byName = profiles.Where(profile => string.Equals(profile.Name, processName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (byName.Count <= 1)
                return byName.FirstOrDefault();

            string processPath = getProcessPath?.Invoke();
            if (!string.IsNullOrEmpty(processPath))
            {
                ApplicationSetting byPath = byName.FirstOrDefault(profile => SamePath(profile.FileName, processPath));
                if (byPath != null)
                    return byPath;
            }
            return byName[0];
        }

        public override bool Equals(object obj)
        {
            // Check for null values and compare run-time types.
            if (obj == null || GetType() != obj.GetType())
                return false;

            ApplicationSetting that = (ApplicationSetting)obj;
            return SamePath(this.FileName, that.FileName);
        }

        public override int GetHashCode()
        {
            return this.FileName == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(this.FileName);
        }
    }
}
