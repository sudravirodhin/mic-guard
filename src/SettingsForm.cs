using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace MicGuard
{
    public sealed class SettingsForm : Form
    {
        private readonly AudioGuardEngine _engine;
        private readonly string _exePath;
        private float _dpiScale = 1.0f;
        private Icon _windowIcon;
        private Font _baseFont;
        private Font _headerFont;
        private Font _gridHeaderFont;

        private DataGridView _grid;
        private Label _headerLabel;
        private Label _exclusiveSummaryLabel;
        private Label _statsLabel;
        private CheckBox _chkEnabled;
        private CheckBox _chkNotify;
        private CheckBox _chkLockAllNew;
        private CheckBox _chkAutoExclCap;
        private CheckBox _chkAutoExclRen;
        private CheckBox _chkAutoStart;
        private Button _btnDisableExcl;
        private Button _btnRefresh;
        private Button _btnApply;
        private Button _btnClose;

        private List<AudioDeviceInfo> _captureDevices = new List<AudioDeviceInfo>();

        public SettingsForm(AudioGuardEngine engine, string exePath)
        {
            _engine = engine;
            _exePath = exePath;

            using (Graphics g = CreateGraphics())
            {
                _dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }

            _windowIcon = TrayApp.BuildTrayIcon(Color.FromArgb(34, 197, 94));
            Icon = _windowIcon;

            InitializeComponents();
            LoadCurrentState();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        private void InitializeComponents()
        {
            SuspendLayout();

            Text = "MicGuard - Input Volume Lock & Exclusive Mode";
            AutoScaleMode = AutoScaleMode.None;
            _baseFont = new Font("Segoe UI", 9f);
            Font = _baseFont;
            ClientSize = new Size(S(900), S(600));
            MinimumSize = new Size(S(820), S(540));
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = true;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(S(14));
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            _headerLabel = new Label();
            _headerLabel.Text = "Microphones (Capture Devices) - Lock input levels against Meet / Zoom / WebRTC auto-gain:";
            _headerLabel.UseMnemonic = false;
            _headerLabel.AutoSize = true;
            _headerLabel.Dock = DockStyle.Fill;
            _headerFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _headerLabel.Font = _headerFont;
            _headerLabel.Margin = new Padding(0, 0, 0, S(8));
            _headerLabel.MaximumSize = new Size(Math.Max(S(400), ClientSize.Width - S(32)), 0);
            root.Controls.Add(_headerLabel, 0, 0);

            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            _grid.ScrollBars = ScrollBars.Vertical;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(243, 244, 246);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(24, 24, 27);
            _gridHeaderFont = new Font("Segoe UI", 9f, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Font = _gridHeaderFont;
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(S(4), S(6), S(4), S(6));
            _grid.DefaultCellStyle.Padding = new Padding(S(4), S(4), S(4), S(4));
            _grid.BackgroundColor = SystemColors.Window;
            _grid.BorderStyle = BorderStyle.FixedSingle;

            DataGridViewCheckBoxColumn colLock = new DataGridViewCheckBoxColumn();
            colLock.Name = "Lock";
            colLock.HeaderText = "Lock";
            colLock.FillWeight = 8f;
            colLock.MinimumWidth = S(55);

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn();
            colName.Name = "Device";
            colName.HeaderText = "Microphone";
            colName.ReadOnly = true;
            colName.FillWeight = 42f;
            colName.MinimumWidth = S(220);

            DataGridViewTextBoxColumn colLive = new DataGridViewTextBoxColumn();
            colLive.Name = "LiveVol";
            colLive.HeaderText = "Live";
            colLive.ReadOnly = true;
            colLive.FillWeight = 11f;
            colLive.MinimumWidth = S(65);

            DataGridViewTextBoxColumn colTarget = new DataGridViewTextBoxColumn();
            colTarget.Name = "TargetPct";
            colTarget.HeaderText = "Target %";
            colTarget.FillWeight = 12f;
            colTarget.MinimumWidth = S(75);

            DataGridViewCheckBoxColumn colUnmute = new DataGridViewCheckBoxColumn();
            colUnmute.Name = "BlockMute";
            colUnmute.HeaderText = "Block Mute";
            colUnmute.FillWeight = 14f;
            colUnmute.MinimumWidth = S(85);

            DataGridViewTextBoxColumn colExcl = new DataGridViewTextBoxColumn();
            colExcl.Name = "Exclusive";
            colExcl.HeaderText = "Exclusive";
            colExcl.ReadOnly = true;
            colExcl.FillWeight = 13f;
            colExcl.MinimumWidth = S(75);

            _grid.Columns.AddRange(new DataGridViewColumn[] { colLock, colName, colLive, colTarget, colUnmute, colExcl });
            root.Controls.Add(_grid, 0, 1);

            GroupBox grpExclusive = new GroupBox();
            grpExclusive.Text = "Windows Audio Exclusive Mode";
            grpExclusive.Dock = DockStyle.Fill;
            grpExclusive.AutoSize = true;
            grpExclusive.Padding = new Padding(S(12), S(8), S(12), S(10));
            grpExclusive.Margin = new Padding(0, S(10), 0, S(6));

            FlowLayoutPanel exclLayout = new FlowLayoutPanel();
            exclLayout.Dock = DockStyle.Fill;
            exclLayout.FlowDirection = FlowDirection.TopDown;
            exclLayout.WrapContents = false;
            exclLayout.AutoSize = true;
            grpExclusive.Controls.Add(exclLayout);

            _exclusiveSummaryLabel = new Label();
            _exclusiveSummaryLabel.UseMnemonic = false;
            _exclusiveSummaryLabel.AutoSize = true;
            _exclusiveSummaryLabel.Margin = new Padding(0, S(2), 0, S(6));
            exclLayout.Controls.Add(_exclusiveSummaryLabel);

            FlowLayoutPanel exclChecks = new FlowLayoutPanel();
            exclChecks.AutoSize = true;
            exclChecks.FlowDirection = FlowDirection.LeftToRight;
            exclChecks.WrapContents = true;
            exclChecks.Margin = new Padding(0);

            _chkAutoExclCap = new CheckBox();
            _chkAutoExclCap.Text = "Auto-disable on microphones (startup && hotplug)";
            _chkAutoExclCap.AutoSize = true;
            _chkAutoExclCap.Margin = new Padding(0, S(2), S(20), S(2));

            _chkAutoExclRen = new CheckBox();
            _chkAutoExclRen.Text = "Auto-disable on playback/headset devices";
            _chkAutoExclRen.AutoSize = true;
            _chkAutoExclRen.Margin = new Padding(0, S(2), S(12), S(2));

            exclChecks.Controls.Add(_chkAutoExclCap);
            exclChecks.Controls.Add(_chkAutoExclRen);
            exclLayout.Controls.Add(exclChecks);

            _btnDisableExcl = new Button();
            _btnDisableExcl.Text = "Disable Exclusive Mode on All Devices Now";
            _btnDisableExcl.AutoSize = true;
            _btnDisableExcl.MinimumSize = new Size(S(260), S(32));
            _btnDisableExcl.Padding = new Padding(S(12), S(4), S(12), S(4));
            _btnDisableExcl.Margin = new Padding(0, S(8), 0, S(2));
            _btnDisableExcl.Click += OnDisableExclusiveClick;
            exclLayout.Controls.Add(_btnDisableExcl);

            root.Controls.Add(grpExclusive, 0, 2);

            GroupBox grpGeneral = new GroupBox();
            grpGeneral.Text = "Guard Behavior && Startup";
            grpGeneral.Dock = DockStyle.Fill;
            grpGeneral.AutoSize = true;
            grpGeneral.Padding = new Padding(S(12), S(8), S(12), S(10));
            grpGeneral.Margin = new Padding(0, S(4), 0, S(8));

            FlowLayoutPanel genLayout = new FlowLayoutPanel();
            genLayout.Dock = DockStyle.Fill;
            genLayout.FlowDirection = FlowDirection.TopDown;
            genLayout.WrapContents = false;
            genLayout.AutoSize = true;
            grpGeneral.Controls.Add(genLayout);

            FlowLayoutPanel genRow1 = new FlowLayoutPanel();
            genRow1.AutoSize = true;
            genRow1.FlowDirection = FlowDirection.LeftToRight;
            genRow1.WrapContents = true;
            genRow1.Margin = new Padding(0);

            _chkEnabled = new CheckBox();
            _chkEnabled.Text = "Enable real-time volume lock";
            _chkEnabled.AutoSize = true;
            _chkEnabled.Margin = new Padding(0, S(2), S(20), S(2));

            _chkNotify = new CheckBox();
            _chkNotify.Text = "Show tray alert when an app tries to change mic volume";
            _chkNotify.AutoSize = true;
            _chkNotify.Margin = new Padding(0, S(2), S(12), S(2));

            genRow1.Controls.Add(_chkEnabled);
            genRow1.Controls.Add(_chkNotify);
            genLayout.Controls.Add(genRow1);

            FlowLayoutPanel genRow2 = new FlowLayoutPanel();
            genRow2.AutoSize = true;
            genRow2.FlowDirection = FlowDirection.LeftToRight;
            genRow2.WrapContents = true;
            genRow2.Margin = new Padding(0, S(4), 0, 0);

            _chkLockAllNew = new CheckBox();
            _chkLockAllNew.Text = "Lock all active mics (even newly added ones at 100%)";
            _chkLockAllNew.AutoSize = true;
            _chkLockAllNew.Margin = new Padding(0, S(2), S(20), S(2));

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = "Start MicGuard when Windows starts";
            _chkAutoStart.AutoSize = true;
            _chkAutoStart.Margin = new Padding(0, S(2), S(12), S(2));

            genRow2.Controls.Add(_chkLockAllNew);
            genRow2.Controls.Add(_chkAutoStart);
            genLayout.Controls.Add(genRow2);

            _statsLabel = new Label();
            _statsLabel.UseMnemonic = false;
            _statsLabel.AutoSize = true;
            _statsLabel.ForeColor = SystemColors.GrayText;
            _statsLabel.Margin = new Padding(0, S(6), 0, 0);
            genLayout.Controls.Add(_statsLabel);

            root.Controls.Add(grpGeneral, 0, 3);

            FlowLayoutPanel btnBar = new FlowLayoutPanel();
            btnBar.Dock = DockStyle.Fill;
            btnBar.FlowDirection = FlowDirection.RightToLeft;
            btnBar.WrapContents = false;
            btnBar.AutoSize = true;
            btnBar.Margin = new Padding(0, S(4), 0, 0);

            _btnClose = new Button();
            _btnClose.Text = "Close";
            _btnClose.AutoSize = true;
            _btnClose.MinimumSize = new Size(S(105), S(32));
            _btnClose.Padding = new Padding(S(10), S(4), S(10), S(4));
            _btnClose.Margin = new Padding(S(8), 0, 0, 0);
            _btnClose.Click += delegate { Close(); };

            _btnApply = new Button();
            _btnApply.Text = "Apply && Enforce";
            _btnApply.AutoSize = true;
            _btnApply.MinimumSize = new Size(S(130), S(32));
            _btnApply.Padding = new Padding(S(12), S(4), S(12), S(4));
            _btnApply.Margin = new Padding(S(8), 0, 0, 0);
            _btnApply.Click += OnApplyClick;

            _btnRefresh = new Button();
            _btnRefresh.Text = "Refresh";
            _btnRefresh.AutoSize = true;
            _btnRefresh.MinimumSize = new Size(S(105), S(32));
            _btnRefresh.Padding = new Padding(S(10), S(4), S(10), S(4));
            _btnRefresh.Margin = new Padding(0);
            _btnRefresh.Click += delegate { LoadCurrentState(); };

            btnBar.Controls.Add(_btnClose);
            btnBar.Controls.Add(_btnApply);
            btnBar.Controls.Add(_btnRefresh);
            root.Controls.Add(btnBar, 0, 4);

            Resize += delegate
            {
                if (_headerLabel != null)
                {
                    _headerLabel.MaximumSize = new Size(Math.Max(S(400), ClientSize.Width - S(32)), 0);
                }
            };

            AcceptButton = _btnApply;
            CancelButton = _btnClose;

            ResumeLayout(true);
        }

        public void LoadCurrentState()
        {
            AppConfig cfg = _engine.Config;
            _chkEnabled.Checked = cfg.Enabled;
            _chkNotify.Checked = cfg.NotifyOnSnapBack;
            _chkLockAllNew.Checked = cfg.LockAllActiveMics;
            _chkAutoExclCap.Checked = cfg.AutoDisableExclusiveCapture;
            _chkAutoExclRen.Checked = cfg.AutoDisableExclusiveRender;
            _chkAutoStart.Checked = ConfigStore.IsAutoStartEnabled();

            _captureDevices = CoreAudio.ListDevices(AudioFlow.Capture);
            int renExclOn;
            int renTotal;
            CoreAudio.CountExclusiveMode(AudioFlow.Render, out renExclOn, out renTotal);

            int capExclOn = 0;
            _grid.SuspendLayout();
            try
            {
                _grid.Rows.Clear();
                for (int i = 0; i < _captureDevices.Count; i++)
                {
                    AudioDeviceInfo dev = _captureDevices[i];
                    if (dev.ExclusiveEnabled)
                    {
                        capExclOn++;
                    }

                    DeviceRule rule = cfg.FindRule(dev.Id, dev.Name);
                    bool locked = rule != null ? rule.Locked : cfg.LockAllActiveMics;
                    int target = rule != null ? rule.TargetPercent : cfg.DefaultTargetPercent;
                    bool blockMute = rule != null ? rule.PreventAutoMute : false;

                    string tag = string.Empty;
                    if (dev.IsDefaultConsole && dev.IsDefaultComm)
                    {
                        tag = " [Default]";
                    }
                    else if (dev.IsDefaultComm)
                    {
                        tag = " [Default Comm]";
                    }
                    else if (dev.IsDefaultConsole)
                    {
                        tag = " [Default Audio]";
                    }

                    string exclText = dev.ExclusiveEnabled ? "ON" : "Off";
                    string liveText = FormatLiveVolume(dev.VolumePercent, dev.Muted);

                    int rowIdx = _grid.Rows.Add(locked, dev.Name + tag, liveText, target.ToString(), blockMute, exclText);
                    _grid.Rows[rowIdx].Tag = dev;
                }
            }
            finally
            {
                _grid.ResumeLayout();
            }

            _exclusiveSummaryLabel.Text = string.Format(
                "Capture devices with Exclusive Mode ON: {0}/{1}   |   Playback/Render devices with Exclusive Mode ON: {2}/{3}",
                capExclOn, _captureDevices.Count, renExclOn, renTotal);

            UpdateStatsLabel();
        }

        public void RefreshLiveSnapBack(SnapBackEventArgs e)
        {
            UpdateStatsLabel();
            if (e == null)
            {
                return;
            }

            string liveText = FormatLiveVolume(e.LivePercentAfter, e.MutedAfter);
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                DataGridViewRow row = _grid.Rows[i];
                AudioDeviceInfo dev = row.Tag as AudioDeviceInfo;
                if (dev == null)
                {
                    continue;
                }

                bool match = !string.IsNullOrEmpty(e.DeviceId)
                    ? string.Equals(dev.Id, e.DeviceId, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(dev.Name, e.DeviceName, StringComparison.OrdinalIgnoreCase);
                if (match)
                {
                    dev.VolumePercent = e.LivePercentAfter;
                    dev.Muted = e.MutedAfter;
                    row.Cells["LiveVol"].Value = liveText;
                    break;
                }
            }
        }

        internal void RefreshStats()
        {
            UpdateStatsLabel();
        }

        private void UpdateStatsLabel()
        {
            _statsLabel.Text = string.Format(
                "Snap-backs this session: {0}   |   Last event: {1}",
                _engine.SnapBackCount, _engine.LastSnapSummary);
        }

        private static string FormatLiveVolume(float volumePercent, bool muted)
        {
            return string.Format("{0:0}%{1}", volumePercent, muted ? " (M)" : "");
        }

        private void OnDisableExclusiveClick(object sender, EventArgs e)
        {
            List<ExclusiveModeUpdateResult> results = _engine.DisableExclusiveModeAll(true, true);
            int disabledNow;
            int denied;
            CoreAudio.SummarizeExclusiveResults(results, out disabledNow, out denied);

            LoadCurrentState();

            if (denied > 0)
            {
                DialogResult ans = MessageBox.Show(
                    this,
                    string.Format("Windows denied non-elevated property edits on {0} device(s).\n\nRetry elevated as Administrator?", denied),
                    "MicGuard - Elevation Needed",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (ans == DialogResult.Yes)
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(_exePath, "--disable-exclusive");
                        psi.Verb = "runas";
                        psi.UseShellExecute = true;
                        using (Process p = Process.Start(psi))
                        {
                            if (p != null)
                            {
                                p.WaitForExit();
                            }
                        }
                        LoadCurrentState();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Elevated run failed: " + ex.Message, "MicGuard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                return;
            }

            MessageBox.Show(
                this,
                disabledNow > 0
                    ? string.Format("Disabled Exclusive Mode on {0} device(s).", disabledNow)
                    : "Exclusive Mode is already Off on all active audio devices.",
                "MicGuard",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnApplyClick(object sender, EventArgs e)
        {
            _grid.EndEdit();

            AppConfig prior = _engine.Config;

            AppConfig updated = new AppConfig();
            updated.Enabled = _chkEnabled.Checked;
            updated.DefaultTargetPercent = prior.DefaultTargetPercent;
            updated.NotifyOnSnapBack = _chkNotify.Checked;
            updated.NotificationCooldownSeconds = prior.NotificationCooldownSeconds;
            updated.AutoDisableExclusiveCapture = _chkAutoExclCap.Checked;
            updated.AutoDisableExclusiveRender = _chkAutoExclRen.Checked;
            updated.LockAllActiveMics = _chkLockAllNew.Checked;
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                DataGridViewRow row = _grid.Rows[i];
                AudioDeviceInfo dev = row.Tag as AudioDeviceInfo;
                if (dev == null)
                {
                    continue;
                }

                bool locked = row.Cells["Lock"].Value is bool && (bool)row.Cells["Lock"].Value;
                bool blockMute = row.Cells["BlockMute"].Value is bool && (bool)row.Cells["BlockMute"].Value;
                int target = updated.DefaultTargetPercent;
                object rawTarget = row.Cells["TargetPct"].Value;
                if (rawTarget != null)
                {
                    int parsed;
                    if (!int.TryParse(rawTarget.ToString().Trim(), out parsed) || parsed < 1 || parsed > 100)
                    {
                        MessageBox.Show(
                            this,
                            string.Format("Invalid Target % for '{0}'. Enter a whole number from 1 to 100.", dev.Name),
                            "MicGuard",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                    target = parsed;
                }

                DeviceRule rule = new DeviceRule();
                rule.DeviceId = dev.Id;
                rule.Name = dev.Name;
                rule.Locked = locked;
                rule.TargetPercent = target;
                rule.PreventAutoMute = blockMute;
                updated.Devices.Add(rule);
            }

            if (prior.Devices != null)
            {
                for (int i = 0; i < prior.Devices.Count; i++)
                {
                    DeviceRule oldRule = prior.Devices[i];
                    if (oldRule != null && updated.FindRule(oldRule.DeviceId, oldRule.Name) == null)
                    {
                        updated.Devices.Add(oldRule);
                    }
                }
            }

            try
            {
                ConfigStore.SetAutoStartEnabled(_chkAutoStart.Checked, _exePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to update Windows startup setting: " + ex.Message, "MicGuard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            _engine.UpdateConfig(updated, true);
            LoadCurrentState();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                if (_windowIcon != null)
                {
                    _windowIcon.Dispose();
                    _windowIcon = null;
                }
                if (_baseFont != null)
                {
                    _baseFont.Dispose();
                    _baseFont = null;
                }
                if (_headerFont != null)
                {
                    _headerFont.Dispose();
                    _headerFont = null;
                }
                if (_gridHeaderFont != null)
                {
                    _gridHeaderFont.Dispose();
                    _gridHeaderFont = null;
                }
            }
        }
    }
}
