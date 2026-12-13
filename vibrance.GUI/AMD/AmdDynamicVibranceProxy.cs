using System;
using System.Collections.Generic;
using System.Windows.Forms;
using vibrance.GUI.AMD.vendor;
using vibrance.GUI.common;

namespace vibrance.GUI.AMD
{
    public class AmdDynamicVibranceProxy : IVibranceProxy
    {
        private const int NeutralSaturation = 100;
        private bool _vibranceEnabled = true;
        private readonly IAmdAdapter _amdAdapter;
        private List<ApplicationSetting> _applicationSettings;
        private readonly Dictionary<string, List<ResolutionModeWrapper>> _supportedResolutionModes;
        private VibranceInfo _vibranceInfo;
        private WinEventHook _hook;
        private string _gameDisplay;

        public AmdDynamicVibranceProxy(IAmdAdapter amdAdapter, List<ApplicationSetting> applicationSettings, Dictionary<string, List<ResolutionModeWrapper>> supportedResolutionModes)
        {
            _amdAdapter = amdAdapter;
            _applicationSettings = applicationSettings;
            _supportedResolutionModes = supportedResolutionModes;

            _vibranceInfo = new VibranceInfo();
            try
            {
                if (amdAdapter.IsAvailable())
                {
                    amdAdapter.Init();
                    _vibranceInfo.isInitialized = true;
                }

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

            if (!_vibranceInfo.isInitialized)
                VibranceGUI.ShowDriverInitError();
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

            // Read the adapter and display list again so new or reconnected monitors are included.
            _amdAdapter.Dispose();
            _amdAdapter.Init();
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

        public bool UnloadLibraryEx()
        {
            _hook?.RemoveWinEventHook();
            _amdAdapter.Dispose();
            return true;
        }

        public void HandleDvcExit()
        {
            if (_hook != null)
                _hook.WinEventHookHandler -= OnWinEventHook;
            ResolutionHelper.RestoreProfileResolutions();
            if (_vibranceInfo.shouldRun)
                SetVibranceEnabled(false);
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

        public GraphicsAdapter GraphicsAdapter { get; } = GraphicsAdapter.Amd;

        private void OnWinEventHook(object sender, WinEventHookEventArgs e)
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
            if (_gameDisplay != null && !SameDisplay(_gameDisplay, screen.DeviceName))
                _amdAdapter.SetSaturationOnDisplay(DesktopLevelFor(_gameDisplay, _vibranceInfo.userVibranceSettingDefault), _gameDisplay);
            _amdAdapter.SetSaturationOnDisplay(profile.IngameLevel, screen.DeviceName);
            _gameDisplay = screen.DeviceName;
        }

        private void ApplyDesktopVibrance()
        {
            int level = _vibranceEnabled ? _vibranceInfo.userVibranceSettingDefault : NeutralSaturation;
            if (_vibranceInfo.affectPrimaryMonitorOnly)
            {
                string primary = Screen.PrimaryScreen?.DeviceName;
                if (primary != null)
                    _amdAdapter.SetSaturationOnDisplay(level, primary);
                if (_gameDisplay != null && !SameDisplay(_gameDisplay, primary))
                    _amdAdapter.SetSaturationOnDisplay(NeutralSaturation, _gameDisplay);
            }
            else
            {
                _amdAdapter.SetSaturationOnAllDisplays(level);
            }
            _gameDisplay = null;
        }

        /// <summary>
        /// With "primary monitor only", the other monitors go back to neutral instead of the desktop level.
        /// </summary>
        private int DesktopLevelFor(string display, int desktopLevel)
        {
            return _vibranceInfo.affectPrimaryMonitorOnly && !SameDisplay(display, Screen.PrimaryScreen?.DeviceName)
                ? NeutralSaturation
                : desktopLevel;
        }

        private static bool SameDisplay(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
