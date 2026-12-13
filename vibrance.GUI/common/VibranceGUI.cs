using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Krypton.Toolkit;
using Microsoft.Win32;
using Application = System.Windows.Forms.Application;
using MessageBox = System.Windows.Forms.MessageBox;

namespace vibrance.GUI.common
{
    public partial class VibranceGUI : Form
    {
        private readonly int _minTrackBarValue;
        private readonly int _maxTrackBarValue;
        private readonly int _defaultIngameValue;
        private readonly Func<int, int> _levelToPercentage;
        private readonly IVibranceProxy _v;
        private IRegistryController _registryController;
        private const string AppName = "vibranceGUI";
        private const string SaveError = "Your settings could not be saved. Check that the settings folder is writable.";
        private const string ProfilesUnreadableError = "Your game profiles could not be read.";
        private const string ProfilesBackupError = "Your game profiles could not be read. A copy of the file was saved as {0}.";
        private const string NewVersionButton = "New version";
        private const string NewVersionBalloon = "vibranceGUI {0} is available. Click here to open the download page.";
        private const string HotkeyInUse = "That shortcut is already used by another program.";
        private const string NoHotkey = "None";
        private const string ProfilesFileFilter = "vibranceGUI profiles";
        private const string NoProfilesToExport = "There are no game profiles to export.";
        private const string ProfilesExported = "The profiles were exported to {0}.";
        private const string ProfilesExportError = "The profiles could not be exported.";
        private const string ProfilesImportInvalid = "The file does not contain vibranceGUI game profiles.";
        private const string ProfilesImportConfirm = "Import {0} profiles? {1} are new and {2} will replace the profile for the same executable.";
        private const string ProfilesImported = "{0} profiles imported.";
        private const string MissingExecutableHint = "Executable not found. The profile still applies to processes with this name.";
        private const string TrayHint = "vibranceGUI is still running in the notification area.";
        private const string DriverInitFailed = "The graphics driver could not be initialized. Press OK to open the support page.";
        internal const string SupportLink = "https://github.com/rekznoz/vibranceGUI/issues";
        private const long MaxLogBytes = 1024 * 1024;
        private static readonly object LogLock = new object();

        private bool _allowVisible;
        private readonly List<Action> _languageBindings = new List<Action>();
        private string _statusText = "Starting";
        private bool _vibranceEnabled = true;
        private ListViewItem _editingProfile;
        private bool _settingsLoaded;
        private bool _settingsDirty;
        private bool _startupScheduled;
        private bool _confirmingProfileChanges;
        private bool _systemEventsSubscribed;
        private Timer _displayRefreshTimer;
        private List<ApplicationSetting> _applicationSettings;
        private Keys _toggleHotkey = Keys.None;
        private Version _newerVersion;
        private bool _updateBalloonShown;
        private readonly Dictionary<string, List<ResolutionModeWrapper>> _supportedResolutionModes =
            new Dictionary<string, List<ResolutionModeWrapper>>(StringComparer.OrdinalIgnoreCase);
        private List<ResolutionModeWrapper> _supportedResolutionList;
        private readonly List<ResolutionModeWrapper> _profileResolutionModes = new List<ResolutionModeWrapper>();
        private ResolutionModeWrapper _selectedProfileResolution;
        private uint[] _profileRefreshRates = new uint[0];
        private uint[] _profileScalingModes = new uint[0];

        public VibranceGUI(
            Func<List<ApplicationSetting>, Dictionary<string, List<ResolutionModeWrapper>>, IVibranceProxy> getProxy,
            int defaultWindowsLevel,
            int minTrackBarValue,
            int maxTrackBarValue,
            int defaultIngameValue,
            Func<int, int> levelToPercentage)
        {
            _minTrackBarValue = minTrackBarValue;
            _maxTrackBarValue = maxTrackBarValue;
            _defaultIngameValue = defaultIngameValue;
            _levelToPercentage = levelToPercentage;
            _allowVisible = true;

            InitializeComponent();

            trackBarWindowsLevel.Minimum = minTrackBarValue;
            trackBarWindowsLevel.Maximum = maxTrackBarValue;
            trackBarWindowsLevel.Value = defaultWindowsLevel;
            ShowVibranceValue(windowsVibranceValue, trackBarWindowsLevel);
            profileVibranceSlider.Maximum = maxTrackBarValue;
            profileVibranceSlider.Minimum = minTrackBarValue;
            // The controls stay disabled until the driver and the settings are ready.
            SetGuiEnabledFlag(false);

            LoadSupportedResolutionModes();
            _applicationSettings = new List<ApplicationSetting>();
            _v = getProxy(_applicationSettings, _supportedResolutionModes);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ScaleMinimumSize(this, new Size(868, 655));
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!_allowVisible)
            {
                value = false;
                if (!this.IsHandleCreated)
                {
                    CreateHandle();
                }
            }
            base.SetVisibleCore(value);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDarkCaption(Handle);

            // A new handle needs the shortcut registered again.
            if (_toggleHotkey != Keys.None && !ToggleHotkey.Register(Handle, _toggleHotkey))
                Log(new Exception("Could not register the on/off shortcut " + ToggleHotkey.Format(_toggleHotkey)));

            // The handle can be created again later, for example when ShowInTaskbar changes. Start only once.
            if (!_startupScheduled)
            {
                _startupScheduled = true;
                BeginInvoke((MethodInvoker)StartVibrance);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_toggleHotkey != Keys.None)
                ToggleHotkey.Unregister(Handle);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == ToggleHotkey.WmHotkey && m.WParam.ToInt32() == ToggleHotkey.Id)
            {
                ToggleVibrance();
                return;
            }
            base.WndProc(ref m);
        }

        private void hotkeyBox_KeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys keys = e.KeyData;
            if (keys == Keys.Back || keys == Keys.Delete || keys == Keys.Escape)
            {
                SetToggleHotkey(Keys.None);
                return;
            }
            if (keys == Keys.Tab || keys == (Keys.Tab | Keys.Shift))
            {
                SelectNextControl(hotkeyBox, keys == Keys.Tab, true, true, true);
                return;
            }
            if (ToggleHotkey.IsValid(keys))
                SetToggleHotkey(keys);
        }

        private void SetToggleHotkey(Keys keys)
        {
            if (keys == _toggleHotkey)
                return;

            if (_toggleHotkey != Keys.None)
                ToggleHotkey.Unregister(Handle);

            if (keys != Keys.None && !ToggleHotkey.Register(Handle, keys))
            {
                // Put the previous shortcut back.
                if (_toggleHotkey != Keys.None)
                    ToggleHotkey.Register(Handle, _toggleHotkey);
                MessageBox.Show(this, UiLanguage.Translate(HotkeyInUse), AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _toggleHotkey = keys;
            ShowToggleHotkey();
            if (!new SettingsController().SaveToggleHotkey(keys))
                ShowSaveError();
        }

        /// <summary>
        /// Looks for a newer release at most once a day. Set checkForUpdates=false in vibranceGUI.ini to turn it off.
        /// </summary>
        private async void CheckForUpdatesOncePerDay()
        {
            var settingsController = new SettingsController();
            if (!bool.TryParse(settingsController.ReadSetting(SettingsController.SzKeyNameCheckForUpdates, "true"), out bool enabled) || !enabled)
                return;
            if (settingsController.ReadSetting(SettingsController.SzKeyNameLastUpdateCheck, "") == UpdateChecker.Today)
                return;

            Version newer;
            try
            {
                newer = await UpdateChecker.FindNewerVersionAsync();
            }
            catch (Exception ex)
            {
                // An update check must never take the app down.
                Log(ex);
                return;
            }
            settingsController.SetVibranceSetting(SettingsController.SzKeyNameLastUpdateCheck, UpdateChecker.Today);
            if (newer == null || IsDisposed)
                return;

            _newerVersion = newer;
            ShowUpdatesButtonText();
            updatesButton.StateCommon.Content.ShortText.Color1 = AccentColor;
            updatesButton.StateCommon.Content.ShortText.Color2 = AccentColor;
            _updateBalloonShown = true;
            notifyIcon.BalloonTipText = string.Format(UiLanguage.Translate(NewVersionBalloon), newer);
            notifyIcon.ShowBalloonTip(5000);
        }

        private void ShowUpdatesButtonText()
        {
            updatesButton.Text = UiLanguage.Translate(_newerVersion == null ? "Updates" : NewVersionButton);
        }

        private void notifyIcon_BalloonTipClicked(object sender, EventArgs e)
        {
            if (_updateBalloonShown)
                OpenLink(UpdateChecker.ReleasesPage);
            _updateBalloonShown = false;
        }

        private void ShowToggleHotkey()
        {
            hotkeyBox.Text = _toggleHotkey == Keys.None ? UiLanguage.Translate(NoHotkey) : ToggleHotkey.Format(_toggleHotkey);
            // An empty shortcut reads as a hint, a set one in the accent color like the vibrance values.
            hotkeyBox.StateCommon.Content.Color1 = _toggleHotkey == Keys.None ? MutedColor : AccentColor;
            if (hotkeyBox.ContainsFocus)
                hotkeyBox.SelectAll();
        }

        internal static void ApplyDarkCaption(IntPtr handle)
        {
            if (!SystemInformation.HighContrast)
            {
                const int useImmersiveDarkMode = 20;
                int enabled = 1;
                DwmSetWindowAttribute(handle, useImmersiveDarkMode, ref enabled, sizeof(int));
            }
        }

        public void SetAllowVisible(bool value)
        {
            _allowVisible = value;
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                bool wasVisible = this.Visible;
                this.Hide();
                if (wasVisible)
                    ShowTrayHintOnce();
            }
        }

        private void ShowTrayHintOnce()
        {
            var settingsController = new SettingsController();
            if (settingsController.ReadFlag(SettingsController.SzKeyNameTrayHintShown))
                return;

            _updateBalloonShown = false;
            notifyIcon.BalloonTipText = UiLanguage.Translate(TrayHint);
            notifyIcon.ShowBalloonTip(3000);
            settingsController.SetVibranceSetting(SettingsController.SzKeyNameTrayHintShown, bool.TrueString);
        }

        private void StartVibrance()
        {
            try
            {
                ReadVibranceSettings(out int vibranceWindowsLevel, out bool affectPrimaryMonitorOnly, out bool neverSwitchResolution);

                if (!_v.GetVibranceInfo().isInitialized)
                {
                    SetStatusText("●  Unavailable", WarningColor);
                    return;
                }

                _v.SetApplicationSettings(_applicationSettings);
                _v.SetAffectPrimaryMonitorOnly(affectPrimaryMonitorOnly);
                _v.SetNeverSwitchResolution(neverSwitchResolution);
                _v.SetShouldRun(true);
                _v.SetVibranceWindowsLevel(vibranceWindowsLevel);
                SetGuiEnabledFlag(true);
                SetStatusText("●  Active", ActiveColor);
                SetStatusAvailable(true);

                SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
                SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
                _systemEventsSubscribed = true;

                Keys savedHotkey = new SettingsController().ReadToggleHotkey();
                if (savedHotkey != Keys.None)
                {
                    if (ToggleHotkey.Register(Handle, savedHotkey))
                        _toggleHotkey = savedHotkey;
                    else
                        Log(new Exception("Could not register the on/off shortcut " + ToggleHotkey.Format(savedHotkey)));
                }
                ShowToggleHotkey();
                CheckForUpdatesOncePerDay();
            }
            catch (Exception ex)
            {
                Log(ex);
                SetStatusText("●  Unavailable", WarningColor);
                MessageBox.Show(this, UiLanguage.Translate("An unexpected error occurred. The details were saved to vibranceGUI.log."),
                    UiLanguage.Translate("vibranceGUI Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
                ConfirmPendingProfileChanges();

            CommitVibranceInput(windowsVibranceValue, trackBarWindowsLevel);
            if (_settingsDirty)
                ForceSaveVibranceSettings(e.CloseReason == CloseReason.UserClosing);

            CleanUp();
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowFromTray();
        }

        internal static void OpenLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                Log(ex);
            }
        }

        internal static void ShowDriverInitError()
        {
            if (MessageBox.Show(UiLanguage.Translate(DriverInitFailed), UiLanguage.Translate("vibranceGUI Error"),
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK)
            {
                OpenLink(SupportLink);
            }
        }

        private void trackBarWindowsLevel_ValueChanged(object sender, EventArgs e)
        {
            _v?.SetVibranceWindowsLevel(trackBarWindowsLevel.Value);
            ShowVibranceValue(windowsVibranceValue, trackBarWindowsLevel);
            QueueSettingsSave();
        }

        private void ShowVibranceValue(TextBox input, KryptonTrackBar slider)
        {
            input.Text = _levelToPercentage(slider.Value) + "%";
        }

        private void CommitVibranceInput(TextBox input, KryptonTrackBar slider)
        {
            string text = input.Text.Trim();
            if (text.EndsWith("%", StringComparison.Ordinal))
                text = text.Substring(0, text.Length - 1);

            if (int.TryParse(text, out int percentage) && percentage != _levelToPercentage(slider.Value))
            {
                percentage = Math.Max(percentage, _levelToPercentage(slider.Minimum));
                // Choose the highest matching level because NVIDIA can display the same percentage for adjacent levels.
                slider.Value = Enumerable.Range(slider.Minimum, slider.Maximum - slider.Minimum + 1)
                    .Last(level => _levelToPercentage(level) <= percentage);
            }
            ShowVibranceValue(input, slider);
        }

        private void QueueSettingsSave()
        {
            if (!_settingsLoaded)
                return;

            _settingsDirty = true;
            settingsSaveTimer.Stop();
            settingsSaveTimer.Start();
        }

        private void settingsSaveTimer_Tick(object sender, EventArgs e)
        {
            if (_settingsDirty)
                ForceSaveVibranceSettings();
        }

        private void statusButton_Click(object sender, EventArgs e)
        {
            ToggleVibrance();
        }

        private void trayToggleItem_Click(object sender, EventArgs e)
        {
            ToggleVibrance();
        }

        private void ToggleVibrance()
        {
            if (!statusButton.Enabled)
                return;

            bool enabled = !_vibranceEnabled;
            _v.SetVibranceEnabled(enabled);
            _vibranceEnabled = enabled;
            SetStatusText(enabled ? "●  Active" : "●  Inactive", enabled ? ActiveColor : WarningColor);
        }

        private void SetStatusText(string english, Color color)
        {
            _statusText = english;
            statusButton.Text = UiLanguage.Translate(english);
            trayToggleItem.Text = statusButton.Text;
            statusButton.StateCommon.Content.ShortText.Color1 = color;
            statusButton.StateCommon.Content.ShortText.Color2 = color;
            statusButton.OverrideFocus.Content.ShortText.Color1 = color;
            statusButton.OverrideFocus.Content.ShortText.Color2 = color;
        }

        private void SetStatusAvailable(bool available)
        {
            statusButton.Enabled = available;
            trayToggleItem.Enabled = available;
        }

        private void BindTranslation(string english, Action<string> apply)
        {
            Action update = () => apply(UiLanguage.Translate(english));
            _languageBindings.Add(update);
            update();
        }

        private void languageSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            int index = ((KryptonComboBox)sender).SelectedIndex;
            if (index < 0)
                return;

            bool saved = UiLanguage.Select(index);
            foreach (Action update in _languageBindings)
                update();
            statusButton.Text = UiLanguage.Translate(_statusText);
            trayToggleItem.Text = statusButton.Text;
            UpdateProfileEditorTitle();
            UpdateMissingExecutableHints();
            ShowToggleHotkey();
            if (_editingProfile != null)
                RefreshProfileResolutionFilters(profileRefreshRateFilter.SelectedIndex, profileScalingFilter.SelectedIndex);

            foreach (var explorer in Application.OpenForms.OfType<ProcessExplorer>())
                explorer.RefreshLanguage();

            if (!saved)
                ShowSaveError();
        }

        private void notifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            // The right button opens the tray menu; only the left button opens the window.
            if (e.Button == MouseButtons.Left)
                ShowFromTray();
        }

        private void ShowFromTray()
        {
            _allowVisible = true;
            this.Show();

            this.WindowState = FormWindowState.Normal;
            this.Visible = true;

            this.Refresh();
            this.ShowInTaskbar = true;
            this.Activate();
        }

        private void checkBoxPrimaryMonitorOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (this._v == null)
            {
                return;
            }

            this._v.SetAffectPrimaryMonitorOnly(this.checkBoxPrimaryMonitorOnly.Checked);
            QueueSettingsSave();
        }

        private void checkBoxNeverChangeResolutions_CheckedChanged(object sender, EventArgs e)
        {
            if (this._v == null)
            {
                return;
            }

            this._v.SetNeverSwitchResolution(this.checkBoxNeverChangeResolutions.Checked);
            QueueSettingsSave();
        }

        private void checkBoxAutostart_CheckedChanged(object sender, EventArgs e)
        {
            RegistryController autostartController = new RegistryController();
            if (this.checkBoxAutostart.Checked)
            {
                string pathToExe = "\"" + Application.ExecutablePath + "\" -minimized";
                if (!autostartController.IsProgramRegistered(AppName))
                {
                    this.notifyIcon.BalloonTipText = UiLanguage.Translate(autostartController.RegisterProgram(AppName, pathToExe)
                        ? "Registered to Autostart!"
                        : "Registering to Autostart failed!");
                }
                else if (!autostartController.IsStartupPathUnchanged(AppName, pathToExe))
                {
                    this.notifyIcon.BalloonTipText = UiLanguage.Translate(autostartController.RegisterProgram(AppName, pathToExe)
                        ? "Updated Autostart Path!"
                        : "Updating Autostart Path failed!");
                }
                else
                {
                    return;
                }
            }
            else
            {
                this.notifyIcon.BalloonTipText = UiLanguage.Translate(autostartController.UnregisterProgram(AppName)
                    ? "Unregistered from Autostart!"
                    : "Unregistering from Autostart failed!");
            }

            _updateBalloonShown = false;
            notifyIcon.ShowBalloonTip(250);
        }

        private void SetGuiEnabledFlag(bool flag)
        {
            this.trackBarWindowsLevel.Enabled = flag;
            this.windowsVibranceValue.Enabled = flag;
            this.checkBoxAutostart.Enabled = flag;
            this.checkBoxPrimaryMonitorOnly.Enabled = flag;
            this.checkBoxNeverChangeResolutions.Enabled = flag;
            this.buttonAddProgram.Enabled = flag;
            this.buttonProcessExplorer.Enabled = flag;
            this.listApplications.Enabled = flag;
            this.profilesMenuButton.Enabled = flag;
            this.hotkeyBox.Enabled = flag;
            UpdateProfileActions();
        }

        private void CleanUp()
        {
            try
            {
                if (_systemEventsSubscribed)
                {
                    // SystemEvents keeps static references to its handlers.
                    SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
                    SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
                    _systemEventsSubscribed = false;
                }
                _displayRefreshTimer?.Stop();
                if (_toggleHotkey != Keys.None && IsHandleCreated)
                    ToggleHotkey.Unregister(Handle);

                SetStatusAvailable(false);
                SetStatusText("Closing...", WarningColor);
                this.Update();
                if (_v != null && _v.GetVibranceInfo().isInitialized)
                {
                    _v.HandleDvcExit();
                    _v.SetShouldRun(false);
                    _v.UnloadLibraryEx();
                }
            }
            catch (Exception ex)
            {
                Log(ex);
            }
        }

        /// <summary>
        /// Best-effort restore of the desktop resolution and neutral vibrance when the process is about to
        /// end because of an unhandled error.
        /// </summary>
        internal void RestoreDisplayDefaults()
        {
            try
            {
                if (_v != null && _v.GetVibranceInfo().isInitialized)
                    _v.HandleDvcExit();
            }
            catch (Exception ex)
            {
                Log(ex);
            }
        }

        public static void Log(Exception ex)
        {
            try
            {
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "vibranceGUI.log");
                string entry = string.Format("{0:yyyy-MM-dd HH:mm:ss} {1}{2}{3}{2}",
                    DateTime.Now, ex, Environment.NewLine, new string('-', 31));

                lock (LogLock)
                {
                    // Keep one previous file so the log never grows without limit.
                    var file = new FileInfo(path);
                    if (file.Exists && file.Length > MaxLogBytes)
                    {
                        string previous = path + ".old";
                        File.Delete(previous);
                        File.Move(path, previous);
                    }
                    File.AppendAllText(path, entry);
                }
            }
            catch (Exception logError) when (logError is IOException || logError is UnauthorizedAccessException)
            {
                Trace.TraceError("Could not write the vibranceGUI log: {0}", logError);
            }
        }

        private void ReadVibranceSettings(out int vibranceWindowsLevel, out bool affectPrimaryMonitorOnly, out bool neverSwitchResolution)
        {
            _registryController = new RegistryController();
            this.checkBoxAutostart.Checked = _registryController.IsProgramRegistered(AppName);

            SettingsController settingsController = new SettingsController();
            settingsController.ReadVibranceSettings(_v.GraphicsAdapter, out vibranceWindowsLevel, out affectPrimaryMonitorOnly, out neverSwitchResolution, out _applicationSettings);

            //no null check needed, SettingsController always returns values inside the slider range.
            trackBarWindowsLevel.Value = vibranceWindowsLevel;
            ShowVibranceValue(windowsVibranceValue, trackBarWindowsLevel);
            checkBoxPrimaryMonitorOnly.Checked = affectPrimaryMonitorOnly;
            checkBoxNeverChangeResolutions.Checked = neverSwitchResolution;

            InitializeApplicationList();
            listApplications.BeginUpdate();
            try
            {
                // Profiles stay even when their executable is missing, for example on a disconnected drive:
                // detection uses the process name, so they still work, and the next save keeps them.
                foreach (ApplicationSetting application in _applicationSettings)
                    AddProfileListItem(application);
            }
            finally
            {
                listApplications.EndUpdate();
            }
            UpdateMissingExecutableHints();
            UpdateProfileActions();
            _settingsLoaded = true;

            if (settingsController.ProfilesUnreadable)
            {
                string message = settingsController.ProfilesBackupPath == null
                    ? UiLanguage.Translate(ProfilesUnreadableError)
                    : string.Format(UiLanguage.Translate(ProfilesBackupError), settingsController.ProfilesBackupPath);
                MessageBox.Show(this, message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private ListViewItem AddProfileListItem(ApplicationSetting application)
        {
            using (Icon icon = GetProgramIcon(application.FileName))
                this.listApplications.LargeImageList.Images.Add(icon);
            var item = new ListViewItem(application.Name)
            {
                ImageIndex = this.listApplications.Items.Count,
                Tag = application.FileName
            };
            this.listApplications.Items.Add(item);
            return item;
        }

        private void exportProfiles_Click(object sender, EventArgs e)
        {
            ConfirmPendingProfileChanges();
            if (_applicationSettings.Count == 0)
            {
                MessageBox.Show(this, UiLanguage.Translate(NoProfilesToExport), AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dialog = new SaveFileDialog
            {
                Filter = UiLanguage.Translate(ProfilesFileFilter) + " (*.xml)|*.xml",
                FileName = "vibranceGUI-profiles.xml",
                OverwritePrompt = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    SettingsController.ExportProfiles(dialog.FileName, _applicationSettings);
                    MessageBox.Show(this, string.Format(UiLanguage.Translate(ProfilesExported), dialog.FileName), AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
                {
                    Log(ex);
                    MessageBox.Show(this, UiLanguage.Translate(ProfilesExportError), AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void importProfiles_Click(object sender, EventArgs e)
        {
            ConfirmPendingProfileChanges();
            List<ApplicationSetting> imported;
            using (var dialog = new OpenFileDialog
            {
                Filter = UiLanguage.Translate(ProfilesFileFilter) + " (*.xml)|*.xml",
                CheckFileExists = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                imported = SettingsController.ImportProfiles(dialog.FileName, _v.GraphicsAdapter);
            }

            if (imported == null || imported.Count == 0)
            {
                MessageBox.Show(this, UiLanguage.Translate(ProfilesImportInvalid), AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int replaced = imported.Count(profile => FindSavedProfile(profile.FileName) != null);
            var answer = MessageBox.Show(this,
                string.Format(UiLanguage.Translate(ProfilesImportConfirm), imported.Count, imported.Count - replaced, replaced),
                AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;

            // The proxy holds the same list, so it is changed in place.
            foreach (ApplicationSetting profile in imported)
            {
                int index = _applicationSettings.FindIndex(saved => ApplicationSetting.SamePath(saved.FileName, profile.FileName));
                if (index < 0)
                    _applicationSettings.Add(profile);
                else
                    _applicationSettings[index] = profile;
            }
            ForceSaveVibranceSettings();
            ReloadProfileList();
            _v.SetApplicationSettings(_applicationSettings);

            MessageBox.Show(this, string.Format(UiLanguage.Translate(ProfilesImported), imported.Count), AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Rebuilds the list from the saved profiles, for example after an import.</summary>
        private void ReloadProfileList()
        {
            InitializeApplicationList();
            listApplications.BeginUpdate();
            try
            {
                // Clearing the selection first closes the editor without asking again.
                listApplications.SelectedIndices.Clear();
                listApplications.Items.Clear();
                listApplications.LargeImageList.Images.Clear();
                foreach (ApplicationSetting application in _applicationSettings)
                    AddProfileListItem(application);
            }
            finally
            {
                listApplications.EndUpdate();
            }
            UpdateMissingExecutableHints();
            UpdateProfileActions();
        }

        /// <summary>Returns the executable's icon, or the generic application icon when it cannot be read.</summary>
        private static Icon GetProgramIcon(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    Icon icon = Icon.ExtractAssociatedIcon(path);
                    if (icon != null)
                        return icon;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException)
            {
                // UNC paths and unreadable files fall back to the generic icon.
            }
            return (Icon)SystemIcons.Application.Clone();
        }

        private void UpdateMissingExecutableHints()
        {
            foreach (ListViewItem item in listApplications.Items)
            {
                bool missing = !File.Exists(item.Tag as string);
                item.ForeColor = missing ? MutedColor : TextColor;
                item.ToolTipText = missing ? UiLanguage.Translate(MissingExecutableHint) : "";
            }
        }

        private void ForceSaveVibranceSettings(bool showError = true)
        {
            settingsSaveTimer.Stop();
            SettingsController settingsController = new SettingsController();
            _settingsDirty = !settingsController.SetVibranceSettings(
                trackBarWindowsLevel.Value.ToString(),
                checkBoxPrimaryMonitorOnly.Checked.ToString(),
                checkBoxNeverChangeResolutions.Checked.ToString(),
                _applicationSettings
            );

            if (_settingsDirty && showError)
                ShowSaveError();
        }

        private void ShowSaveError()
        {
            MessageBox.Show(this, UiLanguage.Translate(SaveError), AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void buttonAddProgram_Click(object sender, EventArgs e)
        {
            InitializeApplicationList();

            using (OpenFileDialog fileDialog = new OpenFileDialog())
            {
                fileDialog.Title = UiLanguage.Translate("Select a game executable");
                DialogResult result = fileDialog.ShowDialog(this);
                if (result == DialogResult.OK && fileDialog.CheckFileExists && fileDialog.SafeFileName != null)
                {
                    using (Icon icon = GetProgramIcon(fileDialog.FileName))
                    {
                        ProcessExplorerEntry processExplorerEntry = new ProcessExplorerEntry(fileDialog.FileName, icon, Path.GetFileNameWithoutExtension(fileDialog.FileName));
                        AddProgramIntern(processExplorerEntry);
                    }
                }
            }
        }

        public void AddProgramExtern(ProcessExplorerEntry processExplorerEntry)
        {
            if(this.InvokeRequired)
            {
                this.Invoke((MethodInvoker)delegate
                {
                    AddProgramIntern(processExplorerEntry);
                });
            }
            else
            {
                AddProgramIntern(processExplorerEntry);
            }
        }

        private void AddProgramIntern(ProcessExplorerEntry processExplorerEntry)
        {
            InitializeApplicationList();

            if (!File.Exists(processExplorerEntry.Path))
                return;

            string path = processExplorerEntry.Path;
            ListViewItem item = listApplications.Items.Cast<ListViewItem>()
                .FirstOrDefault(row => ApplicationSetting.SamePath(row.Tag as string, path));
            if (item == null)
            {
                // The image list keeps its own copy of the icon.
                if (processExplorerEntry.Icon != null)
                    listApplications.LargeImageList.Images.Add(processExplorerEntry.Icon);
                else
                    using (Icon icon = GetProgramIcon(path))
                        listApplications.LargeImageList.Images.Add(icon);
                item = new ListViewItem(Path.GetFileNameWithoutExtension(path), listApplications.Items.Count) { Tag = path };
                listApplications.Items.Add(item);
                UpdateProfileActions();
            }

            if (listApplications.SelectedItems.Count != 1 || !item.Selected)
            {
                listApplications.SelectedIndices.Clear();
                item.Selected = true;
            }
            item.Focused = true;
            item.EnsureVisible();
        }

        private void InitializeApplicationList()
        {
            if (this.listApplications.LargeImageList == null)
            {
                ImageList imageList = new ImageList(components);
                int rowHeight = ScaleLogical(36);
                // In the details view the image height also sets the row height.
                imageList.ImageSize = new Size(rowHeight, rowHeight);
                imageList.ColorDepth = ColorDepth.Depth32Bit;
                this.listApplications.LargeImageList = imageList;
                this.listApplications.SmallImageList = imageList;
            }
        }

        private void listApplications_Resize(object sender, EventArgs e)
        {
            listApplications.Columns[0].Width = Math.Max(0, listApplications.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        }

        private void listApplications_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            bool selected = e.Item.Selected;
            Rectangle row = e.Bounds;
            using (var background = new SolidBrush(selected ? ButtonColor : InsetColor))
                e.Graphics.FillRectangle(background, row);

            if (selected)
            {
                using (var accent = new SolidBrush(AccentColor))
                    e.Graphics.FillRectangle(accent, row.Left, row.Top, ScaleLogical(3), row.Height);
            }

            int iconSize = ScaleLogical(26);
            var imageList = listApplications.SmallImageList;
            if (imageList != null && e.Item.ImageIndex >= 0 && e.Item.ImageIndex < imageList.Images.Count)
                imageList.Draw(e.Graphics, row.Left + ScaleLogical(11), row.Top + (row.Height - iconSize) / 2, iconSize, iconSize, e.Item.ImageIndex);

            // Profiles whose executable is missing use the muted color set in UpdateMissingExecutableHints.
            int textLeft = ScaleLogical(47);
            var textBounds = new Rectangle(row.Left + textLeft, row.Top, Math.Max(0, row.Width - textLeft - ScaleLogical(8)), row.Height);
            TextRenderer.DrawText(e.Graphics, e.Item.Text, listApplications.Font, textBounds, e.Item.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (listApplications.Focused && e.Item.Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(row, -ScaleLogical(4), -1), TextColor, ButtonColor);
        }

        private ApplicationSetting FindSavedProfile(string path)
        {
            return _applicationSettings.FirstOrDefault(profile => ApplicationSetting.SamePath(profile.FileName, path));
        }

        private void LoadProfileEditor()
        {
            var setting = FindSavedProfile((string)_editingProfile.Tag);
            int level = setting?.IngameLevel ?? _defaultIngameValue;
            profileVibranceSlider.Value = Math.Max(_minTrackBarValue, Math.Min(_maxTrackBarValue, level));
            ShowVibranceValue(profileVibranceValue, profileVibranceSlider);

            _profileResolutionModes.Clear();
            if (_supportedResolutionList != null)
                _profileResolutionModes.AddRange(_supportedResolutionList);

            var resolution = setting?.ResolutionSettings;
            if (resolution != null && !_profileResolutionModes.Contains(resolution))
                _profileResolutionModes.Add(resolution);
            _selectedProfileResolution = resolution ?? _profileResolutionModes.FirstOrDefault();
            _profileRefreshRates = _profileResolutionModes.Select(mode => mode.DmDisplayFrequency).Distinct().OrderBy(rate => rate).ToArray();
            _profileScalingModes = _profileResolutionModes.Select(mode => mode.DmDisplayFixedOutput).Distinct().OrderBy(mode => mode).ToArray();

            profileChangeResolution.Enabled = _profileResolutionModes.Count > 0;
            profileChangeResolution.Checked = profileChangeResolution.Enabled && (setting?.IsResolutionChangeNeeded ?? false);
            RefreshProfileResolutionFilters(0, 0);
            UpdateProfileDirtyState();
        }

        private void RefreshProfileResolutionFilters(int refreshRateIndex, int scalingIndex)
        {
            profileRefreshRateFilter.Items.Clear();
            profileRefreshRateFilter.Items.Add(UiLanguage.Translate("All refresh rates"));
            profileRefreshRateFilter.Items.AddRange(_profileRefreshRates.Select(rate => rate + " Hz").ToArray());
            profileRefreshRateFilter.SelectedIndex = refreshRateIndex;

            profileScalingFilter.Items.Clear();
            profileScalingFilter.Items.Add(UiLanguage.Translate("All scaling modes"));
            profileScalingFilter.Items.AddRange(_profileScalingModes.Select(ResolutionModeWrapper.GetScalingLabel).ToArray());
            profileScalingFilter.SelectedIndex = scalingIndex;
            RefreshProfileResolutions();
        }

        private void profileResolutionFilter_Changed(object sender, EventArgs e)
        {
            RefreshProfileResolutions();
        }

        private void RefreshProfileResolutions()
        {
            int refreshRateIndex = profileRefreshRateFilter.SelectedIndex;
            int scalingIndex = profileScalingFilter.SelectedIndex;
            var modes = _profileResolutionModes.Where(mode =>
                (refreshRateIndex <= 0 || mode.DmDisplayFrequency == _profileRefreshRates[refreshRateIndex - 1]) &&
                (scalingIndex <= 0 || mode.DmDisplayFixedOutput == _profileScalingModes[scalingIndex - 1])).ToArray();

            profileResolution.ComboBox.BeginUpdate();
            profileResolution.SelectedIndexChanged -= profileResolution_SelectedIndexChanged;
            try
            {
                profileResolution.Items.Clear();
                profileResolution.Items.AddRange(modes);
                profileResolution.SelectedIndex = Array.IndexOf(modes, _selectedProfileResolution);
            }
            finally
            {
                profileResolution.SelectedIndexChanged += profileResolution_SelectedIndexChanged;
                profileResolution.ComboBox.EndUpdate();
            }
            UpdateProfileResolutionControls();
        }

        private void profileResolution_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (profileResolution.SelectedItem is ResolutionModeWrapper resolution)
                _selectedProfileResolution = resolution;
            UpdateProfileResolutionControls();
            UpdateProfileDirtyState();
        }

        private void UpdateProfileEditorTitle()
        {
            if (_editingProfile != null)
            {
                string title = string.Format(UiLanguage.Translate("Settings for “{0}”"), _editingProfile.Text);
                profileEditorTitle.Text = IsProfileEditorDirty() ? title + "  •" : title;
            }
        }

        private void profileVibranceSlider_ValueChanged(object sender, EventArgs e)
        {
            ShowVibranceValue(profileVibranceValue, profileVibranceSlider);
            UpdateProfileDirtyState();
        }

        private void profileChangeResolution_CheckedChanged(object sender, EventArgs e)
        {
            UpdateProfileResolutionControls();
            UpdateProfileDirtyState();
        }

        private void UpdateProfileResolutionControls()
        {
            bool enabled = profileChangeResolution.Checked;
            bool hasMatches = profileResolution.Items.Count > 0;
            profileRefreshRateFilter.Enabled = enabled;
            profileScalingFilter.Enabled = enabled;
            profileResolution.Enabled = enabled && hasMatches;

            string hint = "Windowed or borderless mode only";
            if (enabled && !hasMatches)
                hint = "No matching resolutions";
            else if (enabled && profileResolution.SelectedIndex < 0)
                hint = "The selected resolution is hidden by the filters.";
            profileResolutionHint.Text = UiLanguage.Translate(hint);
        }

        /// <summary>True when the editor shows values that differ from the saved profile, or the game was never saved.</summary>
        private bool IsProfileEditorDirty()
        {
            if (_editingProfile == null)
                return false;

            var saved = FindSavedProfile((string)_editingProfile.Tag);
            if (saved == null)
                return true;

            return saved.IngameLevel != profileVibranceSlider.Value ||
                saved.IsResolutionChangeNeeded != profileChangeResolution.Checked ||
                (profileChangeResolution.Checked && !Equals(saved.ResolutionSettings, _selectedProfileResolution));
        }

        private void UpdateProfileDirtyState()
        {
            if (saveProfileButton == null)
                return;

            saveProfileButton.Enabled = IsProfileEditorDirty();
            UpdateProfileEditorTitle();
        }

        /// <summary>Asks whether to save the profile being edited before the editor shows another one.</summary>
        private void ConfirmPendingProfileChanges()
        {
            if (_confirmingProfileChanges || _editingProfile == null || _editingProfile.ListView == null || !listApplications.Enabled)
                return;

            _confirmingProfileChanges = true;
            try
            {
                CommitVibranceInput(profileVibranceValue, profileVibranceSlider);
                if (!IsProfileEditorDirty())
                    return;

                var answer = MessageBox.Show(this,
                    string.Format(UiLanguage.Translate("Save the changes to “{0}”?"), _editingProfile.Text),
                    AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SaveEditingProfile();
            }
            finally
            {
                _confirmingProfileChanges = false;
            }
        }

        private void saveProfile_Click(object sender, EventArgs e)
        {
            CommitVibranceInput(profileVibranceValue, profileVibranceSlider);
            SaveEditingProfile();
        }

        private void SaveEditingProfile()
        {
            string path = (string)_editingProfile.Tag;
            var setting = new ApplicationSetting(_editingProfile.Text, path, profileVibranceSlider.Value,
                _selectedProfileResolution, profileChangeResolution.Checked);
            int index = _applicationSettings.FindIndex(profile => ApplicationSetting.SamePath(profile.FileName, path));
            if (index < 0)
                _applicationSettings.Add(setting);
            else
                _applicationSettings[index] = setting;

            ForceSaveVibranceSettings();
            UpdateProfileDirtyState();
        }

        private void cancelProfile_Click(object sender, EventArgs e)
        {
            if (FindSavedProfile((string)_editingProfile.Tag) != null)
                LoadProfileEditor();
            else
                removeApplicationListItem(_editingProfile);
        }

        private void buttonRemoveProgram_Click(object sender, EventArgs e)
        {
            foreach (ListViewItem eachItem in listApplications.SelectedItems.Cast<ListViewItem>().ToArray())
            {
                removeApplicationListItem(eachItem);
                _applicationSettings.RemoveAll(x => ApplicationSetting.SamePath(x.FileName, eachItem.Tag as string));
            }

            ForceSaveVibranceSettings();
        }

        private void removeApplicationListItem(ListViewItem item)
        {
            for (int i = item.Index + 1; i < listApplications.Items.Count; i++)
                listApplications.Items[i].ImageIndex--;

            Image img = this.listApplications.LargeImageList.Images[item.ImageIndex];
            this.listApplications.LargeImageList.Images.RemoveAt(item.ImageIndex);
            img.Dispose();
            this.listApplications.Items.Remove(item);
            UpdateProfileActions();
        }

        private void listApplications_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateProfileActions();
        }

        private void UpdateProfileActions()
        {
            int selected = listApplications.SelectedItems.Count;
            buttonRemoveProgram.Enabled = listApplications.Enabled && selected > 0;
            bool hasProfiles = listApplications.Items.Count > 0;
            listApplications.Visible = hasProfiles;
            emptyProfilesLabel.Visible = !hasProfiles;

            var item = listApplications.Enabled && selected == 1 ? listApplications.SelectedItems[0] : null;
            if (_editingProfile != item)
            {
                ConfirmPendingProfileChanges();
                _editingProfile = item;
                if (item != null)
                    LoadProfileEditor();
            }
            profileEditor.Visible = item != null;
            profileEditorPlaceholder.Visible = item == null;
        }

        private void buttonProcessExplorer_Click(object sender, EventArgs e)
        {
            ProcessExplorer ex = new ProcessExplorer(this);
            ex.Show(this);
        }

        /// <summary>Reads the display modes of every monitor. Only 32-bit modes are offered in the profile editor.</summary>
        private void LoadSupportedResolutionModes()
        {
            _supportedResolutionModes.Clear();
            _supportedResolutionList = null;
            foreach (Screen screen in Screen.AllScreens)
            {
                List<ResolutionModeWrapper> availableResolutions = ResolutionHelper.EnumerateSupportedResolutionModes(screen.DeviceName);
                _supportedResolutionModes[screen.DeviceName] = availableResolutions;
                if (screen.Primary)
                {
                    var trueColorModes = availableResolutions.Where(mode => mode.DmBitsPerPel >= 32).ToList();
                    _supportedResolutionList = trueColorModes.Count > 0 ? trueColorModes : availableResolutions;
                }
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            ScheduleDisplayRefresh();
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            // Some drivers reset vibrance after sleep, so apply the current profile again on resume.
            if (e.Mode == PowerModes.Resume)
                ScheduleDisplayRefresh();
        }

        private void ScheduleDisplayRefresh()
        {
            // Windows raises several events for one change. Wait until they settle.
            if (_displayRefreshTimer == null)
            {
                _displayRefreshTimer = new Timer(components) { Interval = 2000 };
                _displayRefreshTimer.Tick += (sender, e) =>
                {
                    _displayRefreshTimer.Stop();
                    RefreshDisplays();
                };
            }
            _displayRefreshTimer.Stop();
            _displayRefreshTimer.Start();
        }

        private void RefreshDisplays()
        {
            if (_v == null || !_v.GetVibranceInfo().isInitialized)
                return;

            try
            {
                LoadSupportedResolutionModes();
                _v.RefreshDisplays();
            }
            catch (Exception ex)
            {
                Log(ex);
            }
        }
    }
}
