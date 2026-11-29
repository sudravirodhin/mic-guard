using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace MicGuard
{
    public sealed class SnapBackEventArgs : EventArgs
    {
        public string DeviceName { get; set; }
        public float ObservedPercent { get; set; }
        public int RestoredPercent { get; set; }
        public bool Unmuted { get; set; }
    }

    public sealed class AudioGuardEngine : IDisposable
    {
        public static readonly Guid SelfEventContext = new Guid("A47E2B61-9C2F-4D1B-8E7A-3F09D21A7B4C");
        private const int MaxLogBytes = 262144;
        private const int KeepLogLines = 300;

        private readonly object _sync = new object();
        private readonly object _reloadSync = new object();
        private static readonly object _logSync = new object();
        private readonly Dictionary<string, EndpointSubscription> _subscriptions = new Dictionary<string, EndpointSubscription>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _lastNotifyByDevice = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private AppConfig _config;
        private IMMDeviceEnumerator _enumerator;
        private NotificationClientImpl _notificationClient;
        private Timer _topologyTimer;
        private bool _disposed;
        private int _snapBackCount;
        private string _lastSnapSummary = "None yet";

        public event EventHandler<SnapBackEventArgs> SnapBackOccurred;
        public event EventHandler StateChanged;

        public AudioGuardEngine(AppConfig config)
        {
            _config = config != null ? config.Clone() : AppConfig.CreateDefault();
            _config.Normalize();
        }

        public AppConfig Config
        {
            get
            {
                lock (_sync)
                {
                    return _config.Clone();
                }
            }
        }

        public int SnapBackCount
        {
            get
            {
                lock (_sync)
                {
                    return _snapBackCount;
                }
            }
        }

        public string LastSnapSummary
        {
            get
            {
                lock (_sync)
                {
                    return _lastSnapSummary;
                }
            }
        }

        public int LockedDeviceCount
        {
            get
            {
                lock (_sync)
                {
                    return _subscriptions.Count;
                }
            }
        }

        public void Start()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException("AudioGuardEngine");
                }
                if (_enumerator == null)
                {
                    _enumerator = CoreAudio.CreateEnumerator();
                    _notificationClient = new NotificationClientImpl(this);
                    _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
                }
            }

            ApplyAutoExclusivePolicy();
            ReloadSubscriptionsAndEnforce();
        }

        public void UpdateConfig(AppConfig newConfig, bool saveToDisk)
        {
            if (newConfig == null)
            {
                return;
            }
            AppConfig copy = newConfig.Clone();
            copy.Normalize();
            lock (_sync)
            {
                _config = copy;
            }
            if (saveToDisk)
            {
                ConfigStore.Save(copy);
            }
            ApplyAutoExclusivePolicy();
            ReloadSubscriptionsAndEnforce();
            RaiseStateChanged();
        }

        private static void RunExclusiveForFlow(AudioFlow flow, string logPrefix, List<ExclusiveModeUpdateResult> sink)
        {
            List<ExclusiveModeUpdateResult> results = CoreAudio.DisableExclusiveModeForFlow(flow);
            for (int i = 0; i < results.Count; i++)
            {
                ExclusiveModeUpdateResult r = results[i];
                if (sink != null)
                {
                    sink.Add(r);
                }
                if (r.Succeeded && r.WasEnabled)
                {
                    AppendEventLog(string.Format("{0} Exclusive Mode on {1}: {2}", logPrefix, flow, r.Name));
                }
            }
        }

        public List<ExclusiveModeUpdateResult> DisableExclusiveModeAll(bool capture, bool render)
        {
            List<ExclusiveModeUpdateResult> results = new List<ExclusiveModeUpdateResult>();
            if (capture)
            {
                RunExclusiveForFlow(AudioFlow.Capture, "Disabled", results);
            }
            if (render)
            {
                RunExclusiveForFlow(AudioFlow.Render, "Disabled", results);
            }
            return results;
        }

        public void ApplyAutoExclusivePolicy()
        {
            bool cap;
            bool ren;
            lock (_sync)
            {
                cap = _config.AutoDisableExclusiveCapture;
                ren = _config.AutoDisableExclusiveRender;
            }

            if (cap)
            {
                RunExclusiveForFlow(AudioFlow.Capture, "Auto-disabled", null);
            }

            if (ren)
            {
                RunExclusiveForFlow(AudioFlow.Render, "Auto-disabled", null);
            }
        }

        public int EnforceLockedVolumes()
        {
            AppConfig cfg;
            lock (_sync)
            {
                cfg = _config;
                if (!cfg.Enabled)
                {
                    return 0;
                }
            }

            int enforced = 0;
            List<AudioDeviceInfo> mics = CoreAudio.ListDevices(AudioFlow.Capture);
            for (int i = 0; i < mics.Count; i++)
            {
                AudioDeviceInfo mic = mics[i];
                DeviceRule rule = ResolveEffectiveRule(cfg, mic.Id, mic.Name);
                if (rule == null || !rule.Locked)
                {
                    continue;
                }

                if (Math.Abs(mic.VolumePercent - rule.TargetPercent) < 1.0f && !(rule.PreventAutoMute && mic.Muted))
                {
                    continue;
                }

                float observedPct;
                bool observedMuted;
                bool restoredVol;
                bool unmuted;
                if (CoreAudio.TryEnforceEndpoint(
                    mic.Id,
                    rule.TargetPercent,
                    rule.PreventAutoMute,
                    SelfEventContext,
                    out observedPct,
                    out observedMuted,
                    out restoredVol,
                    out unmuted) && (restoredVol || unmuted))
                {
                    enforced++;
                    AppendEventLog(string.Format("Enforced {0}: {1:0}% (muted={2}) -> {3}%",
                        mic.Name, observedPct, observedMuted, rule.TargetPercent));
                }
            }
            return enforced;
        }

        public void ReloadSubscriptionsAndEnforce()
        {
            lock (_reloadSync)
            {
                ClearSubscriptions();

                AppConfig cfg;
                lock (_sync)
                {
                    if (_disposed)
                    {
                        return;
                    }
                    cfg = _config;
                }

                List<AudioDeviceInfo> mics = CoreAudio.ListDevices(AudioFlow.Capture);
                IMMDeviceEnumerator en = null;
                try
                {
                    en = CoreAudio.CreateEnumerator();
                    for (int i = 0; i < mics.Count; i++)
                    {
                        AudioDeviceInfo mic = mics[i];
                        DeviceRule rule = ResolveEffectiveRule(cfg, mic.Id, mic.Name);
                        if (rule == null || !rule.Locked)
                        {
                            continue;
                        }

                        IMMDevice dev = null;
                        IAudioEndpointVolume epv = null;
                        try
                        {
                            if (en.GetDevice(mic.Id, out dev) != 0 || dev == null)
                            {
                                continue;
                            }
                            epv = CoreAudio.ActivateEndpointVolume(dev);
                            EndpointCallbackImpl cb = new EndpointCallbackImpl(this, mic.Id, mic.Name);
                            int hr = epv.RegisterControlChangeNotify(cb);
                            if (hr == 0)
                            {
                                EndpointSubscription sub = new EndpointSubscription();
                                sub.DeviceId = mic.Id;
                                sub.DeviceName = mic.Name;
                                sub.EndpointVolume = epv;
                                sub.Callback = cb;

                                lock (_sync)
                                {
                                    _subscriptions[mic.Id] = sub;
                                }
                                epv = null; // owned by subscription now
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            CoreAudio.ReleaseCom(epv);
                            CoreAudio.ReleaseCom(dev);
                        }
                    }
                }
                finally
                {
                    CoreAudio.ReleaseCom(en);
                }

                EnforceLockedVolumes();
                RaiseStateChanged();
            }
        }

        private static DeviceRule ResolveEffectiveRule(AppConfig cfg, string deviceId, string deviceName)
        {
            DeviceRule explicitRule = cfg.FindRule(deviceId, deviceName);
            if (explicitRule != null)
            {
                return explicitRule;
            }
            if (cfg.LockAllActiveMics)
            {
                DeviceRule fallback = new DeviceRule();
                fallback.DeviceId = deviceId;
                fallback.Name = deviceName;
                fallback.Locked = true;
                fallback.TargetPercent = cfg.DefaultTargetPercent;
                fallback.PreventAutoMute = false;
                return fallback;
            }
            return null;
        }

        internal void HandleVolumeNotification(string deviceId, string deviceName, AudioVolumeNotificationHeader header)
        {
            if (header.guidEventContext == SelfEventContext)
            {
                return;
            }

            AppConfig cfg;
            lock (_sync)
            {
                if (_disposed || !_config.Enabled)
                {
                    return;
                }
                cfg = _config;
            }

            DeviceRule rule = ResolveEffectiveRule(cfg, deviceId, deviceName);
            if (rule == null || !rule.Locked)
            {
                return;
            }

            float observedPct = header.fMasterVolume * 100f;
            bool observedMuted = header.bMuted != 0;
            bool needsVolFix = Math.Abs(observedPct - rule.TargetPercent) >= 1.0f;
            bool needsUnmute = rule.PreventAutoMute && observedMuted;

            if (!needsVolFix && !needsUnmute)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                RestoreOnWorker(deviceId, deviceName);
            });
        }

        private void RestoreOnWorker(string deviceId, string deviceName)
        {
            Thread.Sleep(15);

            AppConfig cfg;
            lock (_sync)
            {
                if (_disposed || !_config.Enabled)
                {
                    return;
                }
                cfg = _config;
            }

            DeviceRule rule = ResolveEffectiveRule(cfg, deviceId, deviceName);
            if (rule == null || !rule.Locked)
            {
                return;
            }

            float livePct;
            bool liveMuted;
            bool restoredVol;
            bool unmuted;
            if (!CoreAudio.TryEnforceEndpoint(
                deviceId,
                rule.TargetPercent,
                rule.PreventAutoMute,
                SelfEventContext,
                out livePct,
                out liveMuted,
                out restoredVol,
                out unmuted))
            {
                return;
            }

            if (!restoredVol && !unmuted)
            {
                return;
            }

            bool shouldNotify = false;
            lock (_sync)
            {
                _snapBackCount++;
                _lastSnapSummary = string.Format("{0}: {1:0}% -> {2}% ({3})", deviceName, livePct, rule.TargetPercent, DateTime.Now.ToString("HH:mm:ss"));

                if (cfg.NotifyOnSnapBack)
                {
                    DateTime lastSent;
                    DateTime now = DateTime.UtcNow;
                    if (!_lastNotifyByDevice.TryGetValue(deviceId, out lastSent) ||
                        (now - lastSent).TotalSeconds >= cfg.NotificationCooldownSeconds)
                    {
                        _lastNotifyByDevice[deviceId] = now;
                        shouldNotify = true;
                    }
                }
            }

            AppendEventLog(string.Format("Snap-back: {0} changed to {1:0}% (muted={2}) -> restored to {3}%",
                deviceName, livePct, liveMuted, rule.TargetPercent));

            RaiseStateChanged();

            if (shouldNotify)
            {
                EventHandler<SnapBackEventArgs> handler = SnapBackOccurred;
                if (handler != null)
                {
                    SnapBackEventArgs args = new SnapBackEventArgs();
                    args.DeviceName = deviceName;
                    args.ObservedPercent = livePct;
                    args.RestoredPercent = rule.TargetPercent;
                    args.Unmuted = unmuted;
                    handler(this, args);
                }
            }
        }

        internal void HandleEndpointTopologyChange()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }
                if (_topologyTimer == null)
                {
                    _topologyTimer = new Timer(OnTopologyTimerTick, null, 350, Timeout.Infinite);
                }
                else
                {
                    try
                    {
                        _topologyTimer.Change(350, Timeout.Infinite);
                    }
                    catch (ObjectDisposedException)
                    {
                    }
                }
            }
        }

        private void OnTopologyTimerTick(object state)
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }
            }
            ApplyAutoExclusivePolicy();
            ReloadSubscriptionsAndEnforce();
        }

        private void ClearSubscriptions()
        {
            List<EndpointSubscription> items;
            lock (_sync)
            {
                items = new List<EndpointSubscription>(_subscriptions.Values);
                _subscriptions.Clear();
            }

            for (int i = 0; i < items.Count; i++)
            {
                EndpointSubscription sub = items[i];
                try
                {
                    if (sub.EndpointVolume != null && sub.Callback != null)
                    {
                        sub.EndpointVolume.UnregisterControlChangeNotify(sub.Callback);
                    }
                }
                catch
                {
                }
                finally
                {
                    CoreAudio.ReleaseCom(sub.EndpointVolume);
                }
            }
        }

        private void RaiseStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        public static void AppendEventLog(string message)
        {
            lock (_logSync)
            {
                try
                {
                    string dir = ConfigStore.GetConfigDir();
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    string logPath = ConfigStore.GetLogPath();
                    UTF8Encoding utf8NoBom = new UTF8Encoding(false);

                    if (File.Exists(logPath))
                    {
                        FileInfo fi = new FileInfo(logPath);
                        if (fi.Length > MaxLogBytes)
                        {
                            string[] lines = File.ReadAllLines(logPath, utf8NoBom);
                            int start = Math.Max(0, lines.Length - KeepLogLines);
                            string[] kept = new string[lines.Length - start];
                            Array.Copy(lines, start, kept, 0, kept.Length);
                            File.WriteAllLines(logPath, kept, utf8NoBom);
                        }
                    }

                    string line = string.Format("[{0}] {1}{2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), message, Environment.NewLine);
                    File.AppendAllText(logPath, line, utf8NoBom);
                }
                catch
                {
                }
            }
        }

        public void Dispose()
        {
            Timer timerToDispose;
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }
                _disposed = true;
                timerToDispose = _topologyTimer;
                _topologyTimer = null;
            }

            if (timerToDispose != null)
            {
                try
                {
                    timerToDispose.Dispose();
                }
                catch
                {
                }
            }

            ClearSubscriptions();

            IMMDeviceEnumerator en = _enumerator;
            NotificationClientImpl nc = _notificationClient;
            _enumerator = null;
            _notificationClient = null;

            if (en != null && nc != null)
            {
                try
                {
                    en.UnregisterEndpointNotificationCallback(nc);
                }
                catch
                {
                }
            }
            CoreAudio.ReleaseCom(en);
        }

        private sealed class EndpointSubscription
        {
            public string DeviceId;
            public string DeviceName;
            public IAudioEndpointVolume EndpointVolume;
            public EndpointCallbackImpl Callback;
        }

        [ComVisible(true)]
        [ClassInterface(ClassInterfaceType.None)]
        private sealed class EndpointCallbackImpl : IAudioEndpointVolumeCallback
        {
            private readonly AudioGuardEngine _owner;
            private readonly string _deviceId;
            private readonly string _deviceName;

            public EndpointCallbackImpl(AudioGuardEngine owner, string deviceId, string deviceName)
            {
                _owner = owner;
                _deviceId = deviceId;
                _deviceName = deviceName;
            }

            public int OnNotify(IntPtr pNotifyData)
            {
                if (pNotifyData == IntPtr.Zero)
                {
                    return 0;
                }
                try
                {
                    AudioVolumeNotificationHeader header = (AudioVolumeNotificationHeader)Marshal.PtrToStructure(
                        pNotifyData, typeof(AudioVolumeNotificationHeader));
                    _owner.HandleVolumeNotification(_deviceId, _deviceName, header);
                }
                catch
                {
                }
                return 0;
            }
        }

        [ComVisible(true)]
        [ClassInterface(ClassInterfaceType.None)]
        private sealed class NotificationClientImpl : IMMNotificationClient
        {
            private readonly AudioGuardEngine _owner;

            public NotificationClientImpl(AudioGuardEngine owner)
            {
                _owner = owner;
            }

            public int OnDeviceStateChanged(string deviceId, int newState)
            {
                _owner.HandleEndpointTopologyChange();
                return 0;
            }

            public int OnDeviceAdded(string pwstrDeviceId)
            {
                _owner.HandleEndpointTopologyChange();
                return 0;
            }

            public int OnDeviceRemoved(string deviceId)
            {
                _owner.HandleEndpointTopologyChange();
                return 0;
            }

            public int OnDefaultDeviceChanged(int flow, int role, string pwstrDefaultDeviceId)
            {
                return 0;
            }

            public int OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
            {
                return 0;
            }
        }
    }
}
