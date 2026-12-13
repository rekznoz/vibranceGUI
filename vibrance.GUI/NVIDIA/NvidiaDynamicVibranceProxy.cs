using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using vibrance.GUI.common;

namespace vibrance.GUI.NVIDIA
{
    class NvidiaDynamicVibranceProxy : IVibranceProxy
    {
        #region DllImports
        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?initializeLibrary@vibrance@vibranceDLL@@QAE_NXZ",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern bool initializeLibrary();

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?unloadLibrary@vibrance@vibranceDLL@@QAE_NXZ",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern bool unloadLibrary();


        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?getActiveOutputs@vibrance@vibranceDLL@@QAEHQAPAH0@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern int getActiveOutputs([In, Out] int[] gpuHandles, [In, Out] int[] outputIds);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?enumeratePhsyicalGPUs@vibrance@vibranceDLL@@QAEXQAPAH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern void enumeratePhsyicalGPUs([In, Out] int[] gpuHandles);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?getGpuName@vibrance@vibranceDLL@@QAE_NQAPAHPAD@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Ansi)]
        static extern bool getGpuName([In, Out] int[] gpuHandles, StringBuilder szName);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?enumerateNvidiaDisplayHandle@vibrance@vibranceDLL@@QAEHH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern int enumerateNvidiaDisplayHandle(int index);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?setDVCLevel@vibrance@vibranceDLL@@QAE_NHH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern bool setDVCLevel([In] int defaultHandle, [In] int level);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?equalsDVCLevel@vibrance@vibranceDLL@@QAE_NHH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern bool equalsDVCLevel([In] int defaultHandle, [In] int level);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?getGpuSystemType@vibrance@vibranceDLL@@QAEHPAH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Auto)]
        static extern NvSystemType getGpuSystemType(int gpuHandle);

        [DllImport(
            "vibranceDLL.dll",
            EntryPoint = "?getAssociatedNvidiaDisplayHandle@vibrance@vibranceDLL@@QAEHPBDH@Z",
            CallingConvention = CallingConvention.StdCall,
            CharSet = CharSet.Ansi)]
        static extern int getAssociatedNvidiaDisplayHandle(string deviceName, [In] int length);
        #endregion


        public const int NvapiMaxPhysicalGpus = 64;
        public const int NvapiMaxLevel = 63;
        public const int NvapiDefaultLevel = 0;
        private const int MaxDisplayHandles = 64;

        public const string NvapiErrorSystypeUnknown = "The NVIDIA system type could not be determined.";

        private static VibranceInfo _vibranceInfo;
        private static List<ApplicationSetting> _applicationSettings;
        private static Dictionary<string, List<ResolutionModeWrapper>> _supportedResolutionModes;
        private WinEventHook _hook;
        private static int _gameDisplayHandle = -1;
        private static bool _vibranceEnabled = true;

        public NvidiaDynamicVibranceProxy(List<ApplicationSetting> savedApplicationSettings, Dictionary<string, List<ResolutionModeWrapper>> supportedResolutionModes)
        {
            _applicationSettings = savedApplicationSettings;
            _supportedResolutionModes = supportedResolutionModes;
            _vibranceInfo = new VibranceInfo { displayHandles = new List<int>() };
            bool reportedError = false;
            try
            {
                if (initializeLibrary())
                    reportedError = !InitializeProxy();

                if (_vibranceInfo.isInitialized)
                {
                    _hook = WinEventHook.GetInstance();
                    _hook.WinEventHookHandler += OnWinEventHook;
                }
            }
            catch (Exception ex)
            {
                VibranceGUI.Log(ex);
                _vibranceInfo.isInitialized = false;
            }

            if (!_vibranceInfo.isInitialized && !reportedError)
                VibranceGUI.ShowDriverInitError();
        }

        /// <summary>Returns false when it already told the user why NVIDIA cannot be used.</summary>
        private bool InitializeProxy()
        {
            int[] gpuHandles = new int[NvapiMaxPhysicalGpus];
            int[] outputIds = new int[NvapiMaxPhysicalGpus];
            enumeratePhsyicalGPUs(gpuHandles);

            foreach (int gpuHandle in gpuHandles)
            {
                if(gpuHandle != 0)
                {
                    NvSystemType systemType = getGpuSystemType(gpuHandle);
                    if (systemType == NvSystemType.NvSystemTypeUnknown)
                    {
                        MessageBox.Show(UiLanguage.Translate(NvapiErrorSystypeUnknown), UiLanguage.Translate("vibranceGUI Error"),
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        _vibranceInfo.isInitialized = false; 
                        return false;
                    }
                }
            }

            EnumerateDisplayHandles();

            _vibranceInfo.activeOutput = getActiveOutputs(gpuHandles, outputIds);
            StringBuilder buffer = new StringBuilder(64);
            getGpuName(gpuHandles, buffer);
            _vibranceInfo.szGpuName = buffer.ToString();
            _vibranceInfo.defaultHandle = enumerateNvidiaDisplayHandle(0);

            _vibranceInfo.isInitialized = true;
            return true;
        }

        private static void OnWinEventHook(object sender, WinEventHookEventArgs e)
        {
            if (!_vibranceInfo.shouldRun || e.Handle != WinEventHook.GetForegroundWindow())
                return;

            var profile = ApplicationSetting.FindForProcess(_applicationSettings, e.ProcessName, () => e.ProcessPath);
            if (profile == null)
            {
                ResolutionHelper.RestoreProfileResolutions();
                ApplyDesktopVibrance();
                return;
            }

            Screen screen = Screen.FromHandle(e.Handle);
            var resolution = !_vibranceInfo.neverChangeResolution && profile.IsResolutionChangeNeeded
                ? profile.ResolutionSettings : null;
            ResolutionHelper.ApplyProfileResolution(screen.DeviceName, resolution, _supportedResolutionModes);

            if (!_vibranceEnabled)
                return;

            // The game level only goes to the monitor that shows the game.
            int displayHandle = GetDisplayHandle(screen);
            if (_gameDisplayHandle != displayHandle)
                SetDisplayVibrance(_gameDisplayHandle, DesktopLevelFor(_gameDisplayHandle, _vibranceInfo.userVibranceSettingDefault));
            _gameDisplayHandle = displayHandle;
            SetDisplayVibrance(displayHandle, profile.IngameLevel);
        }

        private static void EnumerateDisplayHandles()
        {
            _vibranceInfo.displayHandles.Clear();
            // The DLL returns -1 after the last display. The limit only guards against a driver that never does.
            for (int i = 0; i < MaxDisplayHandles; i++)
            {
                int displayHandle = enumerateNvidiaDisplayHandle(i);
                if (displayHandle == -1)
                    break;
                _vibranceInfo.displayHandles.Add(displayHandle);
            }
        }

        private static int GetDisplayHandle(Screen screen)
        {
            return screen == null ? -1 : getAssociatedNvidiaDisplayHandle(screen.DeviceName, screen.DeviceName.Length);
        }

        private static void SetDisplayVibrance(int handle, int level)
        {
            if (handle != -1 && !equalsDVCLevel(handle, level))
                setDVCLevel(handle, level);
        }

        private static void ApplyDesktopVibrance()
        {
            int level = _vibranceEnabled ? _vibranceInfo.userVibranceSettingDefault : NvapiDefaultLevel;
            if (_vibranceInfo.affectPrimaryMonitorOnly)
            {
                SetDisplayVibrance(GetPrimaryDisplayHandle(), level);
            }
            else
            {
                _vibranceInfo.displayHandles.ForEach(handle => SetDisplayVibrance(handle, level));
            }
            SetDisplayVibrance(_gameDisplayHandle, DesktopLevelFor(_gameDisplayHandle, level));
            _gameDisplayHandle = -1;
        }

        private static int GetPrimaryDisplayHandle()
        {
            int primary = GetDisplayHandle(Screen.PrimaryScreen);
            return primary == -1 ? _vibranceInfo.defaultHandle : primary;
        }

        /// <summary>
        /// With "primary monitor only", the other monitors go back to neutral instead of the desktop level.
        /// </summary>
        private static int DesktopLevelFor(int handle, int desktopLevel)
        {
            return _vibranceInfo.affectPrimaryMonitorOnly && handle != GetPrimaryDisplayHandle()
                ? NvapiDefaultLevel
                : desktopLevel;
        }

        public void SetApplicationSettings(List<ApplicationSetting> refApplicationSettings)
        {
            _applicationSettings = refApplicationSettings;
        }

        public void SetShouldRun(bool shouldRun)
        {
            _vibranceInfo.shouldRun = shouldRun;
        }

        public void SetVibranceEnabled(bool enabled)
        {
            _vibranceEnabled = enabled;
            ApplyDesktopVibrance();
            if (enabled)
                _hook?.RefreshForegroundWindow();
        }

        public void RefreshDisplays()
        {
            if (!_vibranceInfo.isInitialized)
                return;

            EnumerateDisplayHandles();
            _vibranceInfo.defaultHandle = enumerateNvidiaDisplayHandle(0);
            // Handles from before the change may no longer be valid.
            _gameDisplayHandle = -1;
            if (_vibranceInfo.shouldRun)
            {
                ApplyDesktopVibrance();
                _hook?.RefreshForegroundWindow();
            }
        }

        public void SetNeverSwitchResolution(bool neverChangeResolution)
        {
            _vibranceInfo.neverChangeResolution = neverChangeResolution;
        }

        public void SetVibranceWindowsLevel(int vibranceWindowsLevel)
        {
            _vibranceInfo.userVibranceSettingDefault = vibranceWindowsLevel;
            if (_vibranceInfo.shouldRun && !WinEventHook.HasForegroundProfile(_applicationSettings))
                ApplyDesktopVibrance();
        }

        public void SetVibranceIngameLevel(int vibranceIngameLevel)
        {
            _vibranceInfo.userVibranceSettingActive = vibranceIngameLevel;
        }

        public void SetAffectPrimaryMonitorOnly(bool affectPrimaryMonitorOnly)
        {
            _vibranceInfo.affectPrimaryMonitorOnly = affectPrimaryMonitorOnly;
            if (_vibranceInfo.shouldRun && !WinEventHook.HasForegroundProfile(_applicationSettings))
                ApplyDesktopVibrance();
        }

        public VibranceInfo GetVibranceInfo()
        {
            return _vibranceInfo;
        }

        public GraphicsAdapter GraphicsAdapter { get; } = GraphicsAdapter.Nvidia;

        public bool UnloadLibraryEx()
        {
            _hook?.RemoveWinEventHook();
            return unloadLibrary();
        }

        public void HandleDvcExit()
        {
            if (_hook != null)
                _hook.WinEventHookHandler -= OnWinEventHook;
            ResolutionHelper.RestoreProfileResolutions();
            if (_vibranceInfo.shouldRun)
                SetVibranceEnabled(false);
        }
    }
}
