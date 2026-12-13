using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace vibrance.GUI.common
{
    /// <summary>
    /// Reads the executable path of other processes without opening them with full access.
    /// PROCESS_QUERY_LIMITED_INFORMATION also works for elevated processes and for 64-bit
    /// processes from this 32-bit application.
    /// </summary>
    internal static class ProcessPathHelper
    {
        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const uint GwOwner = 4;
        private const int MaxPathLength = 1024;

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "QueryFullProcessImageNameW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder exeName, ref uint size);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hwnd, uint command);

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        /// <summary>Returns the full path of the process executable, or null if Windows denies access.</summary>
        internal static string TryGetImagePath(uint processId)
        {
            if (processId == 0)
                return null;

            IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, processId);
            if (handle == IntPtr.Zero)
                return null;

            try
            {
                var buffer = new StringBuilder(MaxPathLength);
                uint size = (uint)buffer.Capacity;
                return QueryFullProcessImageName(handle, 0, buffer, ref size)
                    ? buffer.ToString(0, (int)size)
                    : null;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        /// <summary>
        /// Returns the process name without extension, as Process.ProcessName does, and the executable
        /// path when Windows allows reading it.
        /// </summary>
        internal static bool TryGetProcessInfo(uint processId, out string processName, out string imagePath)
        {
            imagePath = TryGetImagePath(processId);
            if (imagePath != null)
            {
                processName = Path.GetFileNameWithoutExtension(imagePath);
                return true;
            }

            // Slower fallback for processes that block OpenProcess, for example some anti-cheat protected games.
            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    processName = process.ProcessName;
                    return true;
                }
            }
            catch (ArgumentException)
            {
                // The process has already exited.
            }
            catch (InvalidOperationException)
            {
                // The process has exited or has no identifier.
            }

            processName = null;
            return false;
        }

        /// <summary>
        /// Returns the ids of processes that own a visible top-level window without an owner,
        /// the same windows that Process.MainWindowHandle looks for, in a single pass.
        /// </summary>
        internal static List<uint> GetProcessesWithMainWindow()
        {
            var processIds = new List<uint>();
            var seen = new HashSet<uint>();
            EnumWindowsProc callback = (hwnd, lParam) =>
            {
                if (IsWindowVisible(hwnd) && GetWindow(hwnd, GwOwner) == IntPtr.Zero)
                {
                    GetWindowThreadProcessId(hwnd, out uint processId);
                    if (processId != 0 && seen.Add(processId))
                        processIds.Add(processId);
                }
                return true;
            };

            EnumWindows(callback, IntPtr.Zero);
            GC.KeepAlive(callback);
            return processIds;
        }
    }
}
