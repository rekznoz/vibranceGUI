using System;

namespace vibrance.GUI.common
{
    class WinEventHookEventArgs : EventArgs
    {
        private string _processPath;
        private bool _processPathRead;

        public uint ProcessId { get; set; }
        public string ProcessName { get; set; }
        public IntPtr Handle { get; set; }

        /// <summary>
        /// Full executable path, or null when Windows does not allow reading it.
        /// It is read on first use, because reading it opens the process.
        /// </summary>
        public string ProcessPath
        {
            get
            {
                if (!_processPathRead)
                {
                    _processPath = ProcessPathHelper.TryGetImagePath(ProcessId);
                    _processPathRead = true;
                }
                return _processPath;
            }
        }
    }
}
