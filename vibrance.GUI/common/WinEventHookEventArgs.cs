using System;

namespace vibrance.GUI.common
{
    class WinEventHookEventArgs : EventArgs
    {
        public uint ProcessId { get; set; }
        public string ProcessName { get; set; }
        /// <summary>Full executable path, or null when Windows does not allow reading it.</summary>
        public string ProcessPath { get; set; }
        public IntPtr Handle { get; set; }
    }
}
