using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MicGuard
{
    public sealed class TrayApp : ApplicationContext
    {
        private readonly AudioGuardEngine _engine;
        private readonly string _exePath;
        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;
        private readonly Control _uiMarshaler;

        private ToolStripMenuItem _pauseItem;
        private ToolStripMenuItem _notifyItem;
        private ToolStripMenuItem _autoStartItem;
        private Font _boldMenuFont;
        private SettingsForm _settingsForm;

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public TrayApp(AudioGuardEngine engine, string exePath, bool openSettingsOnStart)
        {
            _engine = engine;
            _exePath = exePath;

            _uiMarshaler = new Control();
            _uiMarshaler.CreateControl();

            _activeIcon = BuildTrayIcon(Color.FromArgb(34, 197, 94));
            _pausedIcon = BuildTrayIcon(Color.FromArgb(245, 158, 11));

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Visible = true;
            _notifyIcon.ContextMenuStrip = BuildContextMenu();
            _notifyIcon.DoubleClick += delegate { ShowSettings(); };

            _engine.SnapBackOccurred += OnSnapBackOccurred;
            _engine.StateChanged += delegate { InvokeOnUi(RefreshTrayVisuals); };

            RefreshTrayVisuals();

            if (openSettingsOnStart)
            {
                ShowSettings();
            }
        }

        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Settings...");
            _boldMenuFont = new Font(settingsItem.Font, FontStyle.Bold);
            settingsItem.Font = _boldMenuFont;
            settingsItem.Click += delegate { ShowSettings(); };

            ToolStripMenuItem enforceItem = new ToolStripMenuItem("Enforce Locked Volumes Now");
            enforceItem.Click += delegate { _engine.EnforceLockedVolumes(); };

            ToolStripMenuItem disableExclItem = new ToolStripMenuItem("Disable Exclusive Mode (All Devices)");
            disableExclItem.Click += delegate
            {
                List<ExclusiveModeUpdateResult> res = _engine.DisableExclusiveModeAll(true, true);
                int changed;
                int denied;
                CoreAudio.SummarizeExclusiveResults(res, out changed, out denied);
                string msg = denied > 0
                    ? string.Format("Access denied on {0} device(s). Open Settings to retry elevated.", denied)
                    : (changed > 0
                        ? string.Format("Disabled Exclusive Mode on {0} device(s).", changed)
                        : "Exclusive Mode is already Off on all devices.");
                _notifyIcon.ShowBalloonTip(3000, "MicGuard", msg, denied > 0 ? ToolTipIcon.Warning : ToolTipIcon.Info);
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.LoadCurrentState();
                }
            };

            _pauseItem = new ToolStripMenuItem("Pause Volume Lock");
            _pauseItem.Click += delegate
            {
                AppConfig cfg = _engine.Config;
                cfg.Enabled = !cfg.Enabled;
                _engine.UpdateConfig(cfg, true);
            };

            _notifyItem = new ToolStripMenuItem("Show Snap-Back Alerts");
            _notifyItem.Click += delegate
            {
                AppConfig cfg = _engine.Config;
                cfg.NotifyOnSnapBack = !cfg.NotifyOnSnapBack;
                _engine.UpdateConfig(cfg, true);
            };

            _autoStartItem = new ToolStripMenuItem("Start with Windows");
            _autoStartItem.Checked = ConfigStore.IsAutoStartEnabled();
            _autoStartItem.Click += delegate
            {
                bool next = !ConfigStore.IsAutoStartEnabled();
                ConfigStore.SetAutoStartEnabled(next, _exePath);
                _autoStartItem.Checked = ConfigStore.IsAutoStartEnabled();
            };

            menu.Opening += delegate
            {
                _autoStartItem.Checked = ConfigStore.IsAutoStartEnabled();
            };

            ToolStripMenuItem openFolderItem = new ToolStripMenuItem("Open Config && Log Folder");
            openFolderItem.Click += delegate
            {
                try
                {
                    System.Diagnostics.Process.Start("explorer.exe", ConfigStore.GetConfigDir());
                }
                catch
                {
                }
            };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ExitThread(); };

            menu.Items.Add(settingsItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(enforceItem);
            menu.Items.Add(disableExclItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_pauseItem);
            menu.Items.Add(_notifyItem);
            menu.Items.Add(_autoStartItem);
            menu.Items.Add(openFolderItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            return menu;
        }

        private void ShowSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_engine, _exePath);
            }
            else
            {
                _settingsForm.LoadCurrentState();
            }

            if (!_settingsForm.Visible)
            {
                _settingsForm.Show();
            }
            if (_settingsForm.WindowState == FormWindowState.Minimized)
            {
                _settingsForm.WindowState = FormWindowState.Normal;
            }
            _settingsForm.Activate();
        }

        private void OnSnapBackOccurred(object sender, SnapBackEventArgs e)
        {
            InvokeOnUi(delegate
            {
                string title = "MicGuard prevented mic volume drop";
                string text = e.Unmuted
                    ? string.Format("{0}: {1:0}% (muted) -> {2}%", e.DeviceName, e.ObservedPercent, e.RestoredPercent)
                    : string.Format("{0}: {1:0}% -> restored to {2}%", e.DeviceName, e.ObservedPercent, e.RestoredPercent);
                _notifyIcon.ShowBalloonTip(2500, title, text, ToolTipIcon.Info);
                if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
                {
                    _settingsForm.RefreshLiveSnapBack(e);
                }
            });
        }

        private void RefreshTrayVisuals()
        {
            bool enabled;
            bool notifyOnSnapBack;
            int lockedCount;
            int snapBackCount;
            _engine.GetTrayStatus(out enabled, out notifyOnSnapBack, out lockedCount, out snapBackCount);

            _notifyIcon.Icon = enabled ? _activeIcon : _pausedIcon;
            _pauseItem.Checked = !enabled;
            _notifyItem.Checked = notifyOnSnapBack;

            string tip = enabled
                ? string.Format("MicGuard: Active ({0} mic(s) locked, {1} snap-back(s))", lockedCount, snapBackCount)
                : "MicGuard: Paused";
            if (tip.Length > 63)
            {
                tip = tip.Substring(0, 63);
            }
            _notifyIcon.Text = tip;

            if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
            {
                _settingsForm.RefreshStats();
            }
        }

        private void InvokeOnUi(Action action)
        {
            if (_uiMarshaler.IsDisposed || !_uiMarshaler.IsHandleCreated)
            {
                return;
            }
            if (_uiMarshaler.InvokeRequired)
            {
                try
                {
                    _uiMarshaler.BeginInvoke(action);
                }
                catch
                {
                }
            }
            else
            {
                action();
            }
        }

        internal static Icon BuildTrayIcon(Color accentColor)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(24, 24, 27)))
                    using (Pen border = new Pen(accentColor, 2.2f))
                    {
                        g.FillEllipse(bg, 2, 2, 28, 28);
                        g.DrawEllipse(border, 2, 2, 28, 28);
                    }

                    using (SolidBrush micBrush = new SolidBrush(Color.White))
                    using (Pen standPen = new Pen(accentColor, 2.2f))
                    {
                        g.FillRectangle(micBrush, 13, 7, 6, 11);
                        g.FillEllipse(micBrush, 13, 6, 6, 4);
                        g.FillEllipse(micBrush, 13, 15, 6, 4);
                        g.DrawArc(standPen, 10, 12, 12, 10, 0, 180);
                        g.DrawLine(standPen, 16, 22, 16, 25);
                        g.DrawLine(standPen, 12, 25, 20, 25);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        protected override void ExitThreadCore()
        {
            _notifyIcon.Visible = false;
            if (_notifyIcon.ContextMenuStrip != null)
            {
                _notifyIcon.ContextMenuStrip.Dispose();
            }
            _notifyIcon.Dispose();
            if (_boldMenuFont != null)
            {
                _boldMenuFont.Dispose();
                _boldMenuFont = null;
            }
            _activeIcon.Dispose();
            _pausedIcon.Dispose();
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Close();
                _settingsForm.Dispose();
            }
            _uiMarshaler.Dispose();
            base.ExitThreadCore();
        }
    }
}
