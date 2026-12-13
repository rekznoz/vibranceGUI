using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace vibrance.GUI.common
{
    /// <summary>
    /// Reads the name and executable path of other processes with the same Windows calls that
    /// earlier versions used. A build that called OpenProcess and QueryFullProcessImageName
    /// directly was reported as a trojan by Windows Defender.
    /// </summary>
    internal static class ProcessPathHelper
    {
        private const int MaxPathLength = 1024;

        [DllImport("psapi.dll")]
        private static extern uint GetModuleFileNameEx(IntPtr process, IntPtr module, StringBuilder path, uint size);

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        /// <summary>
        /// Returns the process name without extension. It does not open the process, so it is cheap
        /// enough for every foreground change and does not touch anti-cheat protected games.
        /// </summary>
        internal static string TryGetProcessName(uint processId)
        {
            if (processId == 0)
                return null;

            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                    return process.ProcessName;
            }
            catch (ArgumentException)
            {
                // The process has already exited.
            }
            catch (InvalidOperationException)
            {
                // The process has exited or has no identifier.
            }
            return null;
        }

        /// <summary>
        /// Returns the full path of the process executable, or null when Windows does not allow reading it.
        /// This opens the process, so it is only used when the user lists processes or when two profiles
        /// have the same executable name.
        /// </summary>
        internal static string TryGetImagePath(uint processId)
        {
            if (processId == 0)
                return null;

            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                    return TryGetImagePath(process);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        internal static string TryGetImagePath(Process process)
        {
            try
            {
                var path = new StringBuilder(MaxPathLength);
                if (GetModuleFileNameEx(process.Handle, IntPtr.Zero, path, (uint)path.Capacity) != 0)
                    return path.ToString();
            }
            catch (Exception ex) when (IsAccessError(ex))
            {
                // Elevated or protected process.
            }

            try
            {
                // Works when the target has the same bitness as this 32-bit application.
                return process.MainModule?.FileName;
            }
            catch (Exception ex) when (IsAccessError(ex))
            {
                return null;
            }
        }

        private static bool IsAccessError(Exception ex)
        {
            return ex is Win32Exception || ex is InvalidOperationException || ex is NotSupportedException;
        }
    }
}
