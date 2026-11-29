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

        private DataGridView _grid;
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
            InitializeComponents();
            LoadCurrentState();
        }

        private void InitializeComponents()
        {
            Text = "MicGuard — Input Volume Lock & Exclusive Mode";
            Size = new Size(820, 560);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9f);
            MaximizeBox = false;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            Label headerLabel = new Label();
            headerLabel.Text = "Microphones (Capture Devices) — Lock input slider against Google Meet / Zoom / WebRTC auto-gain:";
            headerLabel.AutoSize = true;
            headerLabel.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            headerLabel.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(headerLabel, 0, 0);

            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BackgroundColor = SystemColors.Window;
            _grid.BorderStyle = BorderStyle.FixedSingle;

            DataGridViewCheckBoxColumn colLock = new DataGridViewCheckBoxColumn();
            colLock.Name = "Lock";
            colLock.HeaderText = "Lock";
            colLock.FillWeight = 10f;

            DataGridViewTextBoxColumn colName = new DataGridViewTextBoxColumn();
            colName.Name = "Device";
            colName.HeaderText = "Microphone";
            colName.ReadOnly = true;
            colName.FillWeight = 44f;

            DataGridViewTextBoxColumn colLive = new DataGridViewTextBoxColumn();
            colLive.Name = "LiveVol";
            colLive.HeaderText = "Live";
            colLive.ReadOnly = true;
            colLive.FillWeight = 12f;

            DataGridViewTextBoxColumn colTarget = new DataGridViewTextBoxColumn();
            colTarget.Name = "TargetPct";
            colTarget.HeaderText = "Target %";
            colTarget.FillWeight = 13f;

            DataGridViewCheckBoxColumn colUnmute = new DataGridViewCheckBoxColumn();
            colUnmute.Name = "BlockMute";
            colUnmute.HeaderText = "Block Mute";
            colUnmute.FillWeight = 13f;

            DataGridViewTextBoxColumn colExcl = new DataGridViewTextBoxColumn();
            colExcl.Name = "Exclusive";
            colExcl.HeaderText = "Exclusive";
            colExcl.ReadOnly = true;
            colExcl.FillWeight = 12f;

            _grid.Columns.AddRange(new DataGridViewColumn[] { colLock, colName, colLive, colTarget, colUnmute, colExcl });
            root.Controls.Add(_grid, 0, 1);

            GroupBox grpExclusive = new GroupBox();
            grpExclusive.Text = "Windows Audio Exclusive Mode";
            grpExclusive.Dock = DockStyle.Fill;
            grpExclusive.AutoSize = true;
            grpExclusive.Padding = new Padding(10, 6, 10, 8);
            grpExclusive.Margin = new Padding(0, 8, 0, 4);

            FlowLayoutPanel exclLayout = new FlowLayoutPanel();
            exclLayout.Dock = DockStyle.Fill;
            exclLayout.FlowDirection = FlowDirection.TopDown;
            exclLayout.WrapContents = false;
            exclLayout.AutoSize = true;
            grpExclusive.Controls.Add(exclLayout);

            _exclusiveSummaryLabel = new Label();
            _exclusiveSummaryLabel.AutoSize = true;
            _exclusiveSummaryLabel.Margin = new Padding(0, 2, 0, 6);
            exclLayout.Controls.Add(_exclusiveSummaryLabel);

            FlowLayoutPanel exclChecks = new FlowLayoutPanel();
            exclChecks.AutoSize = true;
            exclChecks.FlowDirection = FlowDirection.LeftToRight;
            exclChecks.WrapContents = true;

            _chkAutoExclCap = new CheckBox();
            _chkAutoExclCap.Text = "Auto-disable on microphones (startup & hotplug)";
            _chkAutoExclCap.AutoSize = true;
            _chkAutoExclCap.Margin = new Padding(0, 2, 16, 2);

            _chkAutoExclRen = new CheckBox();
            _chkAutoExclRen.Text = "Auto-disable on playback/headset devices";
            _chkAutoExclRen.AutoSize = true;
            _chkAutoExclRen.Margin = new Padding(0, 2, 16, 2);

            _btnDisableExcl = new Button();
            _btnDisableExcl.Text = "Disable Exclusive Mode on All Devices Now";
            _btnDisableExcl.AutoSize = true;
            _btnDisableExcl.Padding = new Padding(8, 2, 8, 2);
            _btnDisableExcl.Click += OnDisableExclusiveClick;

            exclChecks.Controls.Add(_chkAutoExclCap);
            exclChecks.Controls.Add(_chkAutoExclRen);
            exclChecks.Controls.Add(_btnDisableExcl);
            exclLayout.Controls.Add(exclChecks);
            root.Controls.Add(grpExclusive, 0, 2);

            GroupBox grpGeneral = new GroupBox();
            grpGeneral.Text = "Guard Behavior & Startup";
            grpGeneral.Dock = DockStyle.Fill;
            grpGeneral.AutoSize = true;
            grpGeneral.Padding = new Padding(10, 6, 10, 8);
            grpGeneral.Margin = new Padding(0, 4, 0, 6);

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

            _chkEnabled = new CheckBox();
            _chkEnabled.Text = "Enable real-time volume lock";
            _chkEnabled.AutoSize = true;
            _chkEnabled.Margin = new Padding(0, 2, 16, 2);

            _chkNotify = new CheckBox();
            _chkNotify.Text = "Show tray alert when an app tries to change mic volume";
            _chkNotify.AutoSize = true;
            _chkNotify.Margin = new Padding(0, 2, 16, 2);

            genRow1.Controls.Add(_chkEnabled);
            genRow1.Controls.Add(_chkNotify);
            genLayout.Controls.Add(genRow1);

            FlowLayoutPanel genRow2 = new FlowLayoutPanel();
            genRow2.AutoSize = true;
            genRow2.FlowDirection = FlowDirection.LeftToRight;
            genRow2.WrapContents = true;

            _chkLockAllNew = new CheckBox();
            _chkLockAllNew.Text = "Lock all active mics (even newly added ones at 100%)";
            _chkLockAllNew.AutoSize = true;
            _chkLockAllNew.Margin = new Padding(0, 2, 16, 2);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = "Start MicGuard when Windows starts";
            _chkAutoStart.AutoSize = true;
            _chkAutoStart.Margin = new Padding(0, 2, 16, 2);

            genRow2.Controls.Add(_chkLockAllNew);
            genRow2.Controls.Add(_chkAutoStart);
            genLayout.Controls.Add(genRow2);

            _statsLabel = new Label();
            _statsLabel.AutoSize = true;
            _statsLabel.ForeColor = SystemColors.GrayText;
            _statsLabel.Margin = new Padding(0, 4, 0, 0);
            genLayout.Controls.Add(_statsLabel);

            root.Controls.Add(grpGeneral, 0, 3);

            FlowLayoutPanel btnBar = new FlowLayoutPanel();
            btnBar.Dock = DockStyle.Fill;
            btnBar.FlowDirection = FlowDirection.RightToLeft;
            btnBar.AutoSize = true;

            _btnClose = new Button();
            _btnClose.Text = "Close";
            _btnClose.Width = 90;
            _btnClose.Click += delegate { Close(); };

            _btnApply = new Button();
            _btnApply.Text = "Apply && Enforce";
            _btnApply.Width = 120;
            _btnApply.Click += OnApplyClick;

            _btnRefresh = new Button();
            _btnRefresh.Text = "Refresh";
            _btnRefresh.Width = 90;
            _btnRefresh.Click += delegate { LoadCurrentState(); };

            btnBar.Controls.Add(_btnClose);
            btnBar.Controls.Add(_btnApply);
            btnBar.Controls.Add(_btnRefresh);
            root.Controls.Add(btnBar, 0, 4);

            AcceptButton = _btnApply;
            CancelButton = _btnClose;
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
            List<AudioDeviceInfo> renderDevices = CoreAudio.ListDevices(AudioFlow.Render);

            _grid.Rows.Clear();
            int capExclOn = 0;
            for (int i = 0; i < _captureDevices.Count; i++)
            {
                AudioDeviceInfo dev = _captureDevices[i];
                if (dev.AllowExclusive || dev.ExclusivePriority)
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

                string exclText = (dev.AllowExclusive || dev.ExclusivePriority) ? "ON" : "Off";
                string liveText = string.Format("{0:0}%{1}", dev.VolumePercent, dev.Muted ? " (M)" : "");

                int rowIdx = _grid.Rows.Add(locked, dev.Name + tag, liveText, target.ToString(), blockMute, exclText);
                _grid.Rows[rowIdx].Tag = dev;
            }

            int renExclOn = 0;
            for (int i = 0; i < renderDevices.Count; i++)
            {
                AudioDeviceInfo r = renderDevices[i];
                if (r.AllowExclusive || r.ExclusivePriority)
                {
                    renExclOn++;
                }
            }

            _exclusiveSummaryLabel.Text = string.Format(
                "Capture devices with Exclusive Mode ON: {0}/{1}   |   Playback/Render devices with Exclusive Mode ON: {2}/{3}",
                capExclOn, _captureDevices.Count, renExclOn, renderDevices.Count);

            _statsLabel.Text = string.Format(
                "Snap-backs this session: {0}   |   Last event: {1}",
                _engine.SnapBackCount, _engine.LastSnapSummary);
        }

        private void OnDisableExclusiveClick(object sender, EventArgs e)
        {
            List<ExclusiveModeUpdateResult> results = _engine.DisableExclusiveModeAll(true, true);
            int disabledNow = 0;
            int denied = 0;
            for (int i = 0; i < results.Count; i++)
            {
                ExclusiveModeUpdateResult r = results[i];
                if (r.Succeeded && r.WasEnabled)
                {
                    disabledNow++;
                }
                else if (r.AccessDenied)
                {
                    denied++;
                }
            }

            LoadCurrentState();

            if (denied > 0)
            {
                DialogResult ans = MessageBox.Show(
                    this,
                    string.Format("Windows denied non-elevated property edits on {0} device(s).\n\nRetry elevated as Administrator?", denied),
                    "MicGuard — Elevation Needed",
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

            AppConfig updated = new AppConfig();
            updated.Enabled = _chkEnabled.Checked;
            updated.DefaultTargetPercent = _engine.Config.DefaultTargetPercent;
            updated.NotifyOnSnapBack = _chkNotify.Checked;
            updated.NotificationCooldownSeconds = _engine.Config.NotificationCooldownSeconds;
            updated.AutoDisableExclusiveCapture = _chkAutoExclCap.Checked;
            updated.AutoDisableExclusiveRender = _chkAutoExclRen.Checked;
            updated.LockAllActiveMics = _chkLockAllNew.Checked;

            // Preserve any previously saved disconnected device rules.
            AppConfig prior = _engine.Config;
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
    }
}
