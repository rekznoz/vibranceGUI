using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace vibrance.GUI.common
{
    class RegistryController : IRegistryController
    {
        private const string RunKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";

        public bool RegisterProgram(string appName, string pathToExe)
        {
            try
            {
                using (RegistryKey startupKey = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (startupKey == null)
                        return false;
                    startupKey.SetValue(appName, pathToExe);
                    return true;
                }
            }
            catch (Exception ex) when (IsRegistryError(ex))
            {
                return false;
            }
        }

        public bool UnregisterProgram(string appName)
        {
            try
            {
                using (RegistryKey startupKey = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    // A missing key or value means the program is already unregistered.
                    startupKey?.DeleteValue(appName, false);
                    return true;
                }
            }
            catch (Exception ex) when (IsRegistryError(ex))
            {
                return false;
            }
        }

        public bool IsProgramRegistered(string appName)
        {
            try
            {
                using (RegistryKey startupKey = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return startupKey?.GetValue(appName) != null;
                }
            }
            catch (Exception ex) when (IsRegistryError(ex))
            {
                return false;
            }
        }

        public bool IsStartupPathUnchanged(string appName, string pathToExe)
        {
            try
            {
                using (RegistryKey startupKey = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return string.Equals(startupKey?.GetValue(appName) as string, pathToExe, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception ex) when (IsRegistryError(ex))
            {
                return false;
            }
        }

        private static bool IsRegistryError(Exception ex)
        {
            return ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException;
        }
    }
}
