using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace vibrance.GUI.common
{
    class WinEventHook
    {
        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr
           hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess,
           uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        // Events are delivered asynchronously through the message loop of the thread that installed the hook.
        private const uint WineventOutofcontext = 0x0000;
        private const uint EventSystemForeground = 0x0003;

        private static WinEventHook _instance;
        public event EventHandler<WinEventHookEventArgs> WinEventHookHandler;
        // Keep a reference to the delegate so the garbage collector does not free it while Windows still calls it.
        private readonly WinEventDelegate _procDelegate = new WinEventDelegate(WinEventProc);

        private readonly IntPtr _winEventHookHandle;

        private WinEventHook()
        {
            _winEventHookHandle = SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero, _procDelegate, 0, 0, WineventOutofcontext);
        }

        public void RemoveWinEventHook()
        {
            try
            {
                if (!UnhookWinEvent(_winEventHookHandle))
                    VibranceGUI.Log(new Exception("UnhookWinEvent(winEventHookHandle) failed. winEventHookHandle = " + _winEventHookHandle));
            }
            catch (Exception ex)
            {
                VibranceGUI.Log(ex);
            }
        }

        public static WinEventHook GetInstance()
        {
            if (_instance == null)
                _instance = new WinEventHook();
            return _instance;
        }

        internal static bool HasForegroundProfile(List<ApplicationSetting> profiles)
        {
            if (profiles == null || profiles.Count == 0)
                return false;

            ProcessPathHelper.GetWindowThreadProcessId(GetForegroundWindow(), out uint processId);
            return ProcessPathHelper.TryGetProcessInfo(processId, out string name, out string path) &&
                ApplicationSetting.FindForProcess(profiles, name, path) != null;
        }

        static void WinEventProc(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            // Windows calls this from native code inside the message loop. An exception that escapes here
            // bypasses Application.ThreadException, so it must be handled before returning to Windows.
            try
            {
                GetInstance().DispatchWindow(hwnd);
            }
            catch (Exception ex)
            {
                VibranceGUI.Log(ex);
            }
        }

        internal void RefreshForegroundWindow()
        {
            DispatchWindow(GetForegroundWindow());
        }

        private void DispatchWindow(IntPtr hwnd)
        {
            ProcessPathHelper.GetWindowThreadProcessId(hwnd, out uint processId);
            if (!ProcessPathHelper.TryGetProcessInfo(processId, out string processName, out string processPath))
                return;

            DispatchWinEventHookEvent(new WinEventHookEventArgs
            {
                Handle = hwnd,
                ProcessId = processId,
                ProcessName = processName,
                ProcessPath = processPath
            });
        }

        protected virtual void DispatchWinEventHookEvent(WinEventHookEventArgs e)
        {
            WinEventHookHandler?.Invoke(this, e);
        }
    }
}
