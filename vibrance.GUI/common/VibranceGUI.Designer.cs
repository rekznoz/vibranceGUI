using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace vibrance.GUI.common
{
    partial class VibranceGUI
    {
        internal static readonly Color PageColor = Color.FromArgb(17, 20, 29);
        internal static readonly Color CardColor = Color.FromArgb(26, 31, 43);
        internal static readonly Color InsetColor = Color.FromArgb(20, 24, 34);
        internal static readonly Color TextColor = Color.FromArgb(240, 244, 249);
        internal static readonly Color MutedColor = Color.FromArgb(164, 178, 196);
        private static readonly Color AccentColor = Color.FromArgb(175, 194, 255);
        private static readonly Color ActiveColor = Color.FromArgb(148, 225, 184);
        internal static readonly Color ButtonColor = Color.FromArgb(40, 48, 61);
        internal static readonly Color BorderColor = Color.FromArgb(54, 64, 85);
        private static readonly Color WarningColor = Color.FromArgb(255, 156, 153);

        private IContainer components;
        private KryptonCustomPaletteBase comboPalette;
        private Bitmap[] switchImages;
        private NotifyIcon notifyIcon;
        private ToolStripMenuItem trayToggleItem;
        private Timer settingsSaveTimer;
        private KryptonCheckBox checkBoxAutostart;
        private KryptonCheckBox checkBoxPrimaryMonitorOnly;
        private KryptonCheckBox checkBoxNeverChangeResolutions;
        private TextBox windowsVibranceValue;
        private KryptonTrackBar trackBarWindowsLevel;
        private KryptonButton statusButton;
        private Label emptyProfilesLabel;
        private KryptonButton buttonProcessExplorer;
        private KryptonButton buttonAddProgram;
        private KryptonButton buttonRemoveProgram;
        private KryptonButton profilesMenuButton;
        private KryptonButton updatesButton;
        private KryptonTextBox hotkeyBox;
        private ListView listApplications;
        private Panel profileEditor;
        private KryptonButton saveProfileButton;
        private Label profileEditorPlaceholder;
        private Label profileEditorTitle;
        private TextBox profileVibranceValue;
        private KryptonTrackBar profileVibranceSlider;
        private KryptonCheckBox profileChangeResolution;
        private KryptonComboBox profileRefreshRateFilter;
        private KryptonComboBox profileScalingFilter;
        private KryptonComboBox profileResolution;
        private Label profileResolutionHint;

        private static float? _dpiScale;

        /// <summary>
        /// Ratio between the screen DPI and 96. WinForms scales control bounds, paddings and table rows
        /// by itself, but not bitmaps, image lists, grid rows or sizes used while drawing.
        /// </summary>
        internal static float DpiScale
        {
            get
            {
                if (_dpiScale == null)
                {
                    using (var graphics = Graphics.FromHwnd(IntPtr.Zero))
                        _dpiScale = Math.Max(1F, graphics.DpiX / 96F);
                }
                return _dpiScale.Value;
            }
        }

        internal static int ScaleLogical(int value)
        {
            return (int)Math.Round(value * DpiScale);
        }

        internal static Size ScaleLogical(Size size)
        {
            return new Size(ScaleLogical(size.Width), ScaleLogical(size.Height));
        }

        /// <summary>
        /// WinForms does not scale MinimumSize at startup. Taking the larger value keeps this safe
        /// if a future WinForms version starts doing it.
        /// </summary>
        internal static void ScaleMinimumSize(Form form, Size logicalMinimum)
        {
            var scaled = ScaleLogical(logicalMinimum);
            form.MinimumSize = new Size(Math.Max(form.MinimumSize.Width, scaled.Width),
                Math.Max(form.MinimumSize.Height, scaled.Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();

            base.Dispose(disposing);
            if (disposing && switchImages != null)
            {
                foreach (var image in switchImages)
                    image.Dispose();
                switchImages = null;
            }
        }

        private void InitializeComponent()
        {
            components = new Container();
            var theme = new KryptonManager(components) { GlobalPaletteMode = PaletteMode.Microsoft365BlackDarkMode };
            var toolTip = new ToolTip(components);
            var resources = new ComponentResourceManager(typeof(VibranceGUI));
            var trayMenu = new ContextMenuStrip(components);
            var openItem = new ToolStripMenuItem();
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            BindTranslation("Open", text => openItem.Text = text);
            openItem.Click += openToolStripMenuItem_Click;
            trayToggleItem = new ToolStripMenuItem { Enabled = false };
            trayToggleItem.Click += trayToggleItem_Click;
            var exitItem = new ToolStripMenuItem();
            BindTranslation("Exit", text => exitItem.Text = text);
            exitItem.Click += exitToolStripMenuItem_Click;
            trayMenu.Items.AddRange(new ToolStripItem[] { openItem, trayToggleItem, new ToolStripSeparator(), exitItem });
            StyleMenu(trayMenu);

            notifyIcon = new NotifyIcon(components);
            notifyIcon.Icon = (Icon)resources.GetObject("notifyIcon.Icon");
            notifyIcon.ContextMenuStrip = trayMenu;
            notifyIcon.Text = "vibranceGUI";
            notifyIcon.BalloonTipTitle = "vibranceGUI";
            notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
            notifyIcon.MouseClick += notifyIcon_MouseClick;
            notifyIcon.BalloonTipClicked += notifyIcon_BalloonTipClicked;
            notifyIcon.BalloonTipClosed += (sender, e) => _updateBalloonShown = false;
            notifyIcon.Visible = true;

            settingsSaveTimer = new Timer(components);
            settingsSaveTimer.Interval = 5000;
            settingsSaveTimer.Tick += settingsSaveTimer_Tick;

            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Font;
            AutoScaleDimensions = new SizeF(7F, 15F);
            Font = new Font("Segoe UI", 9F);
            BackColor = PageColor;
            ForeColor = TextColor;
            ClientSize = new Size(928, 652);
            MinimumSize = new Size(868, 655);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "VibranceGUI";
            Text = "vibranceGUI";

            var dashboard = CreateTable(1, 5);
            dashboard.Padding = new Padding(24, 18, 24, 12);
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            var header = CreateTable(4, 1);
            header.Padding = new Padding(0, 0, 0, 12);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
            var updates = CreateDashboardButton();
            updatesButton = updates;
            BindTranslation("Updates", text => ShowUpdatesButtonText());
            updates.Margin = new Padding(0, 0, 8, 0);
            updates.Click += (sender, e) => OpenLink(UpdateChecker.ReleasesPage);
            var contact = CreateButton("Contact");
            contact.Click += (sender, e) => OpenLink("https://steamcommunity.com/id/rekznoz/");
            header.Controls.Add(updates, 0, 0);
            header.Controls.Add(contact, 1, 0);
            statusButton = CreateDashboardButton();
            statusButton.Text = UiLanguage.Translate(_statusText);
            trayToggleItem.Text = statusButton.Text;
            statusButton.Enabled = false;
            statusButton.Click += statusButton_Click;
            header.Controls.Add(statusButton, 3, 0);
            dashboard.Controls.Add(header, 0, 0);

            var desktop = CreateTable(2, 3);
            desktop.Padding = new Padding(16, 10, 16, 10);
            desktop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            desktop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            desktop.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            desktop.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
            desktop.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            desktop.Controls.Add(CreateLabel("Desktop vibrance", TextColor, 13F, FontStyle.Bold), 0, 0);
            desktop.Controls.Add(CreateLabel("Color level when no game profile is active.", MutedColor), 0, 1);
            trackBarWindowsLevel = CreateSlider("Desktop vibrance");
            desktop.Controls.Add(trackBarWindowsLevel, 0, 2);
            windowsVibranceValue = CreateVibranceInput(trackBarWindowsLevel, "Desktop vibrance");
            desktop.Controls.Add(windowsVibranceValue, 1, 2);
            trackBarWindowsLevel.ValueChanged += trackBarWindowsLevel_ValueChanged;
            dashboard.Controls.Add(CreateCard(desktop, new Padding(0, 0, 0, 12)), 0, 1);

            var workspace = CreateTable(2, 1);
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 348));
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var profiles = CreateTable(1, 4);
            profiles.Padding = new Padding(16, 12, 16, 12);
            profiles.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            profiles.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            profiles.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            profiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var profilesHeader = CreateTable(2, 1);
            profilesHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            profilesHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
            profilesHeader.Controls.Add(CreateLabel("Game profiles", TextColor, 13F, FontStyle.Bold), 0, 0);
            var profilesMenu = new ContextMenuStrip(components);
            var exportProfilesItem = new ToolStripMenuItem();
            BindTranslation("Export profiles…", text => exportProfilesItem.Text = text);
            exportProfilesItem.Click += exportProfiles_Click;
            var importProfilesItem = new ToolStripMenuItem();
            BindTranslation("Import profiles…", text => importProfilesItem.Text = text);
            importProfilesItem.Click += importProfiles_Click;
            profilesMenu.Items.AddRange(new ToolStripItem[] { exportProfilesItem, importProfilesItem });
            StyleMenu(profilesMenu);
            profilesMenuButton = CreateDashboardButton();
            profilesMenuButton.Text = "⋯";
            profilesMenuButton.Margin = new Padding(0, 0, 0, 2);
            BindTranslation("Export or import profiles", text =>
            {
                profilesMenuButton.AccessibleName = text;
                toolTip.SetToolTip(profilesMenuButton, text);
            });
            profilesMenuButton.Click += (sender, e) => profilesMenu.Show(profilesMenuButton, new Point(0, profilesMenuButton.Height));
            profilesHeader.Controls.Add(profilesMenuButton, 1, 0);
            profiles.Controls.Add(profilesHeader, 0, 0);
            profiles.Controls.Add(CreateLabel("Select a game to edit its profile.", MutedColor), 0, 1);
            var profileActions = CreateTable(3, 1);
            profileActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            profileActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            profileActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            buttonProcessExplorer = CreateButton("Add running game", primary: true);
            buttonAddProgram = CreateButton("Browse…");
            buttonRemoveProgram = CreateButton("Remove");
            buttonProcessExplorer.Margin = new Padding(0, 0, 5, 6);
            buttonAddProgram.Margin = new Padding(0, 0, 5, 6);
            buttonRemoveProgram.Margin = new Padding(0, 0, 0, 6);
            buttonProcessExplorer.Click += buttonProcessExplorer_Click;
            buttonAddProgram.Click += buttonAddProgram_Click;
            buttonRemoveProgram.Click += buttonRemoveProgram_Click;
            profileActions.Controls.Add(buttonProcessExplorer, 0, 0);
            profileActions.Controls.Add(buttonAddProgram, 1, 0);
            profileActions.Controls.Add(buttonRemoveProgram, 2, 0);
            profiles.Controls.Add(profileActions, 0, 2);

            var profileListArea = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0), BackColor = InsetColor };
            listApplications = new ListView
            {
                Name = "listApplications",
                Dock = DockStyle.Fill,
                BackColor = InsetColor,
                ForeColor = TextColor,
                BorderStyle = BorderStyle.None,
                View = View.Details,
                HeaderStyle = ColumnHeaderStyle.None,
                FullRowSelect = true,
                OwnerDraw = true,
                HideSelection = false,
                ShowItemToolTips = true,
                UseCompatibleStateImageBehavior = false
            };
            BindTranslation("Game profiles", text => listApplications.AccessibleName = text);
            BindTranslation("Select a game to edit its profile.", text => listApplications.AccessibleDescription = text);
            var gameColumn = listApplications.Columns.Add("");
            BindTranslation("Game profiles", text => gameColumn.Text = text);
            listApplications.Resize += listApplications_Resize;
            listApplications.DrawSubItem += listApplications_DrawSubItem;
            listApplications.SelectedIndexChanged += listApplications_SelectedIndexChanged;
            emptyProfilesLabel = CreateLabel("No game profiles yet\r\nAdd a running game or browse for an executable.", MutedColor);
            emptyProfilesLabel.TextAlign = ContentAlignment.MiddleCenter;
            profileListArea.Controls.AddRange(new Control[] { emptyProfilesLabel, listApplications });
            profiles.Controls.Add(profileListArea, 0, 3);
            workspace.Controls.Add(CreateCard(profiles, new Padding(0, 0, 12, 0)), 0, 0);

            var editor = CreateTable(2, 9);
            profileEditor = editor;
            editor.Padding = new Padding(16, 12, 16, 12);
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
            foreach (int height in new[] { 33, 23, 33, 33, 33, 33, 22 })
                editor.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            profileEditorTitle = CreateLabel("", TextColor, 15F, FontStyle.Bold, translate: false);
            editor.Controls.Add(profileEditorTitle, 0, 0);
            editor.SetColumnSpan(profileEditorTitle, 2);
            editor.Controls.Add(CreateLabel("In-game vibrance", MutedColor), 0, 1);
            profileVibranceSlider = CreateSlider("In-game vibrance");
            profileVibranceSlider.ValueChanged += profileVibranceSlider_ValueChanged;
            editor.Controls.Add(profileVibranceSlider, 0, 2);
            profileVibranceValue = CreateVibranceInput(profileVibranceSlider, "In-game vibrance");
            editor.Controls.Add(profileVibranceValue, 1, 2);
            profileChangeResolution = CreateCheckBox("Change resolution in-game");
            profileChangeResolution.CheckedChanged += profileChangeResolution_CheckedChanged;
            editor.Controls.Add(profileChangeResolution, 0, 3);
            editor.SetColumnSpan(profileChangeResolution, 2);

            var resolutionFilters = CreateTable(2, 1);
            resolutionFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            resolutionFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            profileRefreshRateFilter = CreateCombo("Refresh rate");
            profileRefreshRateFilter.Margin = new Padding(0, 0, 8, 4);
            profileRefreshRateFilter.ComboBox.SelectionChangeCommitted += profileResolutionFilter_Changed;
            resolutionFilters.Controls.Add(profileRefreshRateFilter, 0, 0);
            profileScalingFilter = CreateCombo("Scaling mode");
            profileScalingFilter.Margin = new Padding(0, 0, 0, 4);
            profileScalingFilter.ComboBox.SelectionChangeCommitted += profileResolutionFilter_Changed;
            resolutionFilters.Controls.Add(profileScalingFilter, 1, 0);
            editor.Controls.Add(resolutionFilters, 0, 4);
            editor.SetColumnSpan(resolutionFilters, 2);

            profileResolution = CreateCombo("In-game resolution");
            profileResolution.SelectedIndexChanged += profileResolution_SelectedIndexChanged;
            editor.Controls.Add(profileResolution, 0, 5);
            editor.SetColumnSpan(profileResolution, 2);
            profileResolutionHint = CreateLabel("Windowed or borderless mode only", MutedColor, 8.5F, translate: false);
            editor.Controls.Add(profileResolutionHint, 0, 6);
            editor.SetColumnSpan(profileResolutionHint, 2);

            var editorActions = CreateTable(3, 1);
            editorActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            editorActions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
            editorActions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
            var cancelProfile = CreateButton("Cancel");
            saveProfileButton = CreateButton("Save", primary: true);
            saveProfileButton.Margin = new Padding(8, 0, 0, 0);
            cancelProfile.Click += cancelProfile_Click;
            saveProfileButton.Click += saveProfile_Click;
            editorActions.Controls.Add(cancelProfile, 1, 0);
            editorActions.Controls.Add(saveProfileButton, 2, 0);
            editor.Controls.Add(editorActions, 0, 8);
            editor.SetColumnSpan(editorActions, 2);

            var editorArea = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            profileEditorPlaceholder = CreateLabel("Select a game to edit its profile.", MutedColor);
            profileEditorPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
            editorArea.Controls.AddRange(new Control[] { profileEditorPlaceholder, profileEditor });
            workspace.Controls.Add(CreateCard(editorArea, Padding.Empty), 1, 0);
            dashboard.Controls.Add(workspace, 0, 2);

            var preferences = CreateTable(3, 1);
            preferences.Padding = new Padding(16, 8, 16, 8);
            for (int column = 0; column < 3; column++)
                preferences.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3));
            preferences.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            checkBoxAutostart = CreateCheckBox("Start with Windows");
            checkBoxPrimaryMonitorOnly = CreateCheckBox("Primary monitor only");
            checkBoxNeverChangeResolutions = CreateCheckBox("Keep Windows resolution");
            checkBoxAutostart.CheckedChanged += checkBoxAutostart_CheckedChanged;
            checkBoxPrimaryMonitorOnly.CheckedChanged += checkBoxPrimaryMonitorOnly_CheckedChanged;
            checkBoxNeverChangeResolutions.CheckedChanged += checkBoxNeverChangeResolutions_CheckedChanged;
            BindTranslation("Apply the desktop level only to the primary monitor. Games always change only the monitor they run on.", text => toolTip.SetToolTip(checkBoxPrimaryMonitorOnly, text));
            BindTranslation("Prevent game profiles from changing the display resolution.", text => toolTip.SetToolTip(checkBoxNeverChangeResolutions, text));
            preferences.Controls.Add(checkBoxAutostart, 0, 0);
            preferences.Controls.Add(checkBoxPrimaryMonitorOnly, 1, 0);
            preferences.Controls.Add(checkBoxNeverChangeResolutions, 2, 0);
            dashboard.Controls.Add(CreateCard(preferences, new Padding(0, 12, 0, 0)), 0, 3);

            var footer = CreateTable(5, 1);
            footer.Padding = new Padding(0, 9, 0, 0);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            footer.Controls.Add(CreateLabel("Desktop settings autosave", MutedColor), 0, 0);
            footer.Controls.Add(CreateLabel("Shortcut", MutedColor), 1, 0);
            hotkeyBox = CreateHotkeyBox();
            hotkeyBox.KeyDown += hotkeyBox_KeyDown;
            BindTranslation("Shortcut", text => hotkeyBox.AccessibleName = text);
            BindTranslation("Press Ctrl or Alt with a key to turn vibranceGUI on or off from any program. Backspace removes it.",
                text => toolTip.SetToolTip(hotkeyBox, text));
            footer.Controls.Add(hotkeyBox, 2, 0);
            footer.Controls.Add(CreateLabel("Language", MutedColor), 3, 0);
            var languageSelector = CreateCombo("Language");
            languageSelector.Name = "languageSelector";
            languageSelector.Items.AddRange(new object[] { "English", "Español", "Português" });
            languageSelector.SelectedIndex = UiLanguage.SelectedIndex;
            languageSelector.SelectedIndexChanged += languageSelector_SelectedIndexChanged;
            footer.Controls.Add(languageSelector, 4, 0);
            dashboard.Controls.Add(footer, 0, 4);

            Controls.Add(dashboard);
            UpdateProfileActions();
            FormClosing += Form1_FormClosing;
            Resize += Form1_Resize;
            ResumeLayout(true);
        }

        internal static TableLayoutPanel CreateTable(int columns, int rows)
        {
            return new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns,
                RowCount = rows,
                Margin = Padding.Empty
            };
        }

        internal static KryptonGroup CreateCard(Control content, Padding margin)
        {
            var card = new KryptonGroup { Dock = DockStyle.Fill, Margin = margin };
            card.StateCommon.Back.Color1 = CardColor;
            card.StateCommon.Back.Color2 = CardColor;
            card.StateCommon.Border.Color1 = BorderColor;
            card.StateCommon.Border.Color2 = BorderColor;
            card.StateCommon.Border.DrawBorders = PaletteDrawBorders.All;
            card.StateCommon.Border.Width = 1;
            card.StateCommon.Border.Rounding = 12;
            content.BackColor = CardColor;
            card.Panel.Controls.Add(content);
            return card;
        }

        private Label CreateLabel(string text, Color color, float size = 9F, FontStyle style = FontStyle.Regular, bool translate = true)
        {
            var label = new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AutoEllipsis = true,
                ForeColor = color,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", size, style)
            };
            if (translate)
                BindTranslation(text, translation => label.Text = translation);
            return label;
        }

        private KryptonButton CreateButton(string text, bool primary = false)
        {
            var button = CreateDashboardButton(primary);
            BindTranslation(text, translation => button.Text = translation);
            return button;
        }

        internal static KryptonButton CreateDashboardButton(bool primary = false)
        {
            var button = new KryptonButton { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var background = primary ? AccentColor : ButtonColor;
            var border = primary ? AccentColor : BorderColor;
            button.StateCommon.Back.Color1 = background;
            button.StateCommon.Back.Color2 = background;
            button.StateCommon.Border.Color1 = border;
            button.StateCommon.Border.Color2 = border;
            button.StateCommon.Border.DrawBorders = PaletteDrawBorders.All;
            button.StateCommon.Border.Rounding = 7;
            button.StateCommon.Border.Width = 1;
            button.StateCommon.Content.ShortText.Color1 = primary ? PageColor : TextColor;
            button.StateCommon.Content.ShortText.Color2 = primary ? PageColor : TextColor;
            button.OverrideFocus.Back.Color1 = background;
            button.OverrideFocus.Back.Color2 = background;
            button.OverrideFocus.Border.Color1 = AccentColor;
            button.OverrideFocus.Border.Color2 = AccentColor;
            button.OverrideDefault.Back.Color1 = background;
            button.OverrideDefault.Back.Color2 = background;
            button.StateTracking.Back.Color1 = primary ? Color.FromArgb(197, 211, 255) : BorderColor;
            button.StateTracking.Back.Color2 = button.StateTracking.Back.Color1;
            button.StatePressed.Back.Color1 = primary ? Color.FromArgb(149, 171, 239) : CardColor;
            button.StatePressed.Back.Color2 = button.StatePressed.Back.Color1;
            button.StateDisabled.Content.ShortText.Color1 = MutedColor;
            return button;
        }

        private KryptonCheckBox CreateCheckBox(string text)
        {
            var checkBox = new KryptonCheckBox { Dock = DockStyle.Fill, Margin = Padding.Empty, AutoSize = false };
            checkBox.StateCommon.ShortText.Color1 = TextColor;
            checkBox.StateCommon.ShortText.Color2 = TextColor;
            checkBox.StateCommon.AdjacentGap = 8;
            if (switchImages == null)
            {
                switchImages = new[]
                {
                    DrawSwitch(false, BorderColor, MutedColor),
                    DrawSwitch(false, Color.FromArgb(74, 87, 115), TextColor),
                    DrawSwitch(false, ButtonColor, Color.FromArgb(108, 121, 141)),
                    DrawSwitch(true, AccentColor, PageColor),
                    DrawSwitch(true, Color.FromArgb(197, 211, 255), PageColor),
                    DrawSwitch(true, Color.FromArgb(84, 98, 137), CardColor)
                };
            }
            checkBox.Images.UncheckedNormal = switchImages[0];
            checkBox.Images.UncheckedTracking = checkBox.Images.UncheckedPressed = switchImages[1];
            checkBox.Images.UncheckedDisabled = switchImages[2];
            checkBox.Images.CheckedNormal = switchImages[3];
            checkBox.Images.CheckedTracking = checkBox.Images.CheckedPressed = switchImages[4];
            checkBox.Images.CheckedDisabled = switchImages[5];
            BindTranslation(text, translation => checkBox.Text = translation);
            return checkBox;
        }

        private static Bitmap DrawSwitch(bool enabled, Color trackColor, Color thumbColor)
        {
            var image = new Bitmap(ScaleLogical(34), ScaleLogical(20));
            using (var graphics = Graphics.FromImage(image))
            using (var track = new SolidBrush(trackColor))
            using (var thumb = new SolidBrush(thumbColor))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                // The shapes below are in 96 DPI units.
                graphics.ScaleTransform(DpiScale, DpiScale);
                graphics.FillEllipse(track, 1, 2, 16, 16);
                graphics.FillEllipse(track, 17, 2, 16, 16);
                graphics.FillRectangle(track, 9, 2, 16, 16);
                graphics.FillEllipse(thumb, enabled ? 19 : 3, 4, 12, 12);
            }
            return image;
        }

        private TextBox CreateVibranceInput(KryptonTrackBar slider, string name)
        {
            var input = new TextBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = Padding.Empty,
                BackColor = CardColor,
                ForeColor = AccentColor,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right
            };
            BindTranslation(name, translation => input.AccessibleName = translation);
            input.Leave += (sender, e) => CommitVibranceInput(input, slider);
            input.KeyDown += (sender, e) =>
            {
                if (e.KeyCode != Keys.Enter)
                    return;

                e.SuppressKeyPress = true;
                CommitVibranceInput(input, slider);
                input.SelectAll();
            };
            return input;
        }

        private KryptonTrackBar CreateSlider(string name)
        {
            var slider = new KryptonTrackBar
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = Padding.Empty,
                AutoSize = false,
                Height = 22,
                Maximum = 63,
                TickStyle = TickStyle.None,
                TrackBarSize = PaletteTrackBarSize.Medium,
                DrawBackground = false
            };
            slider.StateCommon.Track.Color1 = BorderColor;
            slider.StateCommon.Track.Color2 = BorderColor;
            slider.StateCommon.Position.Color1 = AccentColor;
            slider.StateCommon.Position.Color2 = AccentColor;
            slider.StateTracking.Position.Color1 = TextColor;
            slider.StateTracking.Position.Color2 = TextColor;
            BindTranslation(name, text => slider.AccessibleName = text);
            return slider;
        }

        /// <summary>Gives a menu the colors of the cards instead of the default light-gray margin.</summary>
        private static void StyleMenu(ContextMenuStrip menu)
        {
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };
            menu.ShowImageMargin = false;
            menu.BackColor = CardColor;
            menu.ForeColor = TextColor;
            menu.Padding = new Padding(4);
            foreach (ToolStripItem item in menu.Items)
            {
                item.ForeColor = TextColor;
                if (item is ToolStripMenuItem)
                    item.Padding = new Padding(8, 5, 8, 5);
            }
            menu.HandleCreated += (sender, e) => ApplyRoundedCorners(((Control)sender).Handle);
        }

        /// <summary>Asks Windows 11 for small rounded corners. Older versions ignore it.</summary>
        private static void ApplyRoundedCorners(IntPtr handle)
        {
            const int windowCornerPreference = 33;
            int roundSmall = 3;
            DwmSetWindowAttribute(handle, windowCornerPreference, ref roundSmall, sizeof(int));
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public MenuColors()
            {
                UseSystemColors = false;
            }

            public override Color ToolStripDropDownBackground => CardColor;
            public override Color MenuBorder => BorderColor;
            public override Color MenuItemBorder => ButtonColor;
            public override Color MenuItemSelected => ButtonColor;
            public override Color MenuItemSelectedGradientBegin => ButtonColor;
            public override Color MenuItemSelectedGradientEnd => ButtonColor;
            public override Color MenuItemPressedGradientBegin => ButtonColor;
            public override Color MenuItemPressedGradientEnd => ButtonColor;
            public override Color ImageMarginGradientBegin => CardColor;
            public override Color ImageMarginGradientMiddle => CardColor;
            public override Color ImageMarginGradientEnd => CardColor;
            public override Color SeparatorDark => BorderColor;
            public override Color SeparatorLight => CardColor;
        }

        /// <summary>A read-only field with the same rounded dark look as the language selector.</summary>
        private static KryptonTextBox CreateHotkeyBox()
        {
            var box = new KryptonTextBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 0, 12, 0),
                ReadOnly = true,
                ShortcutsEnabled = false,
                TextAlign = HorizontalAlignment.Center,
                Cursor = Cursors.Hand,
                Enabled = false
            };
            box.StateCommon.Back.Color1 = InsetColor;
            box.StateCommon.Content.Color1 = TextColor;
            box.StateCommon.Border.DrawBorders = PaletteDrawBorders.All;
            box.StateCommon.Border.Color1 = BorderColor;
            box.StateCommon.Border.Color2 = BorderColor;
            box.StateCommon.Border.Rounding = 6;
            box.StateCommon.Border.Width = 1;
            // The accent border shows that the field is waiting for a key combination.
            box.StateActive.Border.Color1 = AccentColor;
            box.StateActive.Border.Color2 = AccentColor;
            box.StateDisabled.Back.Color1 = InsetColor;
            box.StateDisabled.Content.Color1 = MutedColor;
            // Selecting the whole text shows that the next combination replaces it.
            box.Enter += (sender, e) => box.SelectAll();
            box.MouseUp += (sender, e) => box.SelectAll();
            return box;
        }

        private KryptonComboBox CreateCombo(string name)
        {
            if (comboPalette == null)
            {
                comboPalette = new KryptonCustomPaletteBase(components)
                {
                    BasePalette = KryptonManager.CurrentGlobalPalette,
                    BaseRenderer = new ComboChevronRenderer()
                };
                var dropButton = comboPalette.ButtonStyles.ButtonLowProfile.StateCommon;
                dropButton.Back.Draw = InheritBool.False;
                dropButton.Border.Draw = InheritBool.False;
            }
            var combo = new KryptonComboBox
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DropButtonStyle = ButtonStyle.LowProfile,
                LocalCustomPalette = comboPalette
            };
            combo.StateCommon.ComboBox.Back.Color1 = InsetColor;
            combo.StateCommon.ComboBox.Content.Color1 = TextColor;
            combo.StateCommon.ComboBox.Border.DrawBorders = PaletteDrawBorders.All;
            combo.StateCommon.ComboBox.Border.Color1 = BorderColor;
            combo.StateCommon.ComboBox.Border.Rounding = 6;
            BindTranslation(name, text => combo.AccessibleName = text);
            return combo;
        }

        private sealed class ComboChevronRenderer : RenderStandard
        {
            public override void DrawInputControlDropDownGlyph(RenderContext context, Rectangle bounds,
                IPaletteContent palette, PaletteState state)
            {
                var graphics = context.Graphics;
                float scale = graphics.DpiX / 96F;
                float x = bounds.Left + bounds.Width / 2F;
                float y = bounds.Top + bounds.Height / 2F;
                Color color = state == PaletteState.Disabled ? MutedColor : AccentColor;
                var smoothing = graphics.SmoothingMode;
                try
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var pen = new Pen(color, 1.5F * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        graphics.DrawLines(pen, new[]
                        {
                            new PointF(x - 3.5F * scale, y - 1.5F * scale),
                            new PointF(x, y + 2F * scale),
                            new PointF(x + 3.5F * scale, y - 1.5F * scale)
                        });
                    }
                }
                finally
                {
                    graphics.SmoothingMode = smoothing;
                }
            }
        }
    }
}
