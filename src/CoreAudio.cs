using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MicGuard
{
    public enum AudioFlow
    {
        Render = 0,
        Capture = 1
    }

    public sealed class AudioDeviceInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public AudioFlow Flow { get; set; }
        public float VolumePercent { get; set; }
        public bool Muted { get; set; }
        public bool IsDefaultConsole { get; set; }
        public bool IsDefaultComm { get; set; }
        public bool AllowExclusive { get; set; }
        public bool ExclusivePriority { get; set; }
        public bool ExclusiveReadable { get; set; }

        public bool ExclusiveEnabled
        {
            get { return AllowExclusive || ExclusivePriority; }
        }
    }

    public sealed class ExclusiveModeUpdateResult
    {
        public string DeviceId { get; set; }
        public string Name { get; set; }
        public AudioFlow Flow { get; set; }
        public bool WasEnabled { get; set; }
        public bool Succeeded { get; set; }
        public bool AccessDenied { get; set; }
        public string ErrorMessage { get; set; }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PropertyKey
    {
        public Guid fmtid;
        public uint pid;

        public PropertyKey(Guid fmtid, uint pid)
        {
            this.fmtid = fmtid;
            this.pid = pid;
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct PropVariant
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(2)] public ushort wReserved1;
        [FieldOffset(4)] public ushort wReserved2;
        [FieldOffset(6)] public ushort wReserved3;
        [FieldOffset(8)] public IntPtr ptrVal;
        [FieldOffset(8)] public uint uintVal;
        [FieldOffset(8)] public int intVal;
        [FieldOffset(8)] public short boolVal;

        public static PropVariant FromUInt32(uint value)
        {
            PropVariant pv = new PropVariant();
            pv.vt = 19; // VT_UI4
            pv.uintVal = value;
            return pv;
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct AudioVolumeNotificationHeader
    {
        [FieldOffset(0)] public Guid guidEventContext;
        [FieldOffset(16)] public int bMuted;
        [FieldOffset(20)] public float fMasterVolume;
        [FieldOffset(24)] public uint nChannels;
    }

    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), ComImport]
    internal class MMDeviceEnumeratorComObject
    {
    }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IMMNotificationClient pClient);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IMMNotificationClient pClient);
    }

    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IMMDeviceCollection
    {
        [PreserveSig]
        int GetCount(out uint pcDevices);

        [PreserveSig]
        int Item(uint nDevice, out IMMDevice ppDevice);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

        [PreserveSig]
        int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

        [PreserveSig]
        int GetState(out int pdwState);
    }

    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out uint cProps);

        [PreserveSig]
        int GetAt(uint iProp, out PropertyKey pkey);

        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropVariant pv);

        [PreserveSig]
        int SetValue(ref PropertyKey key, ref PropVariant pv);

        [PreserveSig]
        int Commit();
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig]
        int RegisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

        [PreserveSig]
        int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

        [PreserveSig]
        int GetChannelCount(out uint pnChannelCount);

        [PreserveSig]
        int SetMasterVolumeLevel(float fLevelDB, [In] ref Guid pguidEventContext);

        [PreserveSig]
        int SetMasterVolumeLevelScalar(float fLevel, [In] ref Guid pguidEventContext);

        [PreserveSig]
        int GetMasterVolumeLevel(out float pfLevelDB);

        [PreserveSig]
        int GetMasterVolumeLevelScalar(out float pfLevel);

        [PreserveSig]
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, [In] ref Guid pguidEventContext);

        [PreserveSig]
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, [In] ref Guid pguidEventContext);

        [PreserveSig]
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

        [PreserveSig]
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

        [PreserveSig]
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, [In] ref Guid pguidEventContext);

        [PreserveSig]
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);

        [PreserveSig]
        int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);

        [PreserveSig]
        int VolumeStepUp([In] ref Guid pguidEventContext);

        [PreserveSig]
        int VolumeStepDown([In] ref Guid pguidEventContext);

        [PreserveSig]
        int QueryHardwareSupport(out uint pdwHardwareSupportMask);

        [PreserveSig]
        int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
    }

    [Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IAudioEndpointVolumeCallback
    {
        [PreserveSig]
        int OnNotify(IntPtr pNotifyData);
    }

    [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [ComImport]
    internal interface IMMNotificationClient
    {
        [PreserveSig]
        int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int newState);

        [PreserveSig]
        int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);

        [PreserveSig]
        int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

        [PreserveSig]
        int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string pwstrDefaultDeviceId);

        [PreserveSig]
        int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, PropertyKey key);
    }

    public static class CoreAudio
    {
        public const int DEVICE_STATE_ACTIVE = 0x00000001;
        public const int CLSCTX_ALL = 23;
        public const int STGM_READ = 0;
        public const int STGM_READWRITE = 2;
        public const int E_ACCESSDENIED = unchecked((int)0x80070005);

        private static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        private static readonly PropertyKey PKEY_Device_FriendlyName = new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
        private static readonly PropertyKey PKEY_AudioEndpoint_AllowExclusive = new PropertyKey(new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc"), 3);
        private static readonly PropertyKey PKEY_AudioEndpoint_ExclusivePriority = new PropertyKey(new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc"), 4);

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropVariant pvar);

        internal static IMMDeviceEnumerator CreateEnumerator()
        {
            return (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
        }

        public static bool CheckCompatibility(out string errorMessage)
        {
            OperatingSystem os = Environment.OSVersion;
            if (os.Platform != PlatformID.Win32NT || os.Version.Major < 6)
            {
                errorMessage = "MicGuard requires Windows Vista / 7 or newer. Windows CoreAudio (WASAPI) is not available on Windows XP or earlier.";
                return false;
            }

            IMMDeviceEnumerator enumerator = null;
            try
            {
                enumerator = CreateEnumerator();
                errorMessage = null;
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Windows CoreAudio could not be initialized (" + ex.Message + "). Ensure you are running Windows 7 or newer and the Windows Audio service is running.";
                return false;
            }
            finally
            {
                ReleaseCom(enumerator);
            }
        }

        private static string GetDefaultId(IMMDeviceEnumerator enumerator, int flow, int role)
        {
            IMMDevice dev = null;
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(flow, role, out dev) == 0 && dev != null)
                {
                    string id;
                    if (dev.GetId(out id) == 0)
                    {
                        return id ?? string.Empty;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseCom(dev);
            }
            return string.Empty;
        }

        private static string ReadStringProperty(IPropertyStore store, PropertyKey key)
        {
            PropVariant pv = new PropVariant();
            try
            {
                if (store.GetValue(ref key, out pv) == 0 && pv.vt == 31 && pv.ptrVal != IntPtr.Zero)
                {
                    return Marshal.PtrToStringUni(pv.ptrVal) ?? string.Empty;
                }
            }
            catch
            {
            }
            finally
            {
                PropVariantClear(ref pv);
            }
            return string.Empty;
        }

        private static bool ReadBoolPropertyOrDefault(IPropertyStore store, PropertyKey key, bool defaultIfEmpty)
        {
            PropVariant pv = new PropVariant();
            try
            {
                if (store.GetValue(ref key, out pv) == 0)
                {
                    if (pv.vt == 0)
                    {
                        return defaultIfEmpty;
                    }
                    if (pv.vt == 19) // VT_UI4
                    {
                        return pv.uintVal != 0;
                    }
                    if (pv.vt == 3) // VT_I4
                    {
                        return pv.intVal != 0;
                    }
                    if (pv.vt == 11) // VT_BOOL
                    {
                        return pv.boolVal != 0;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                PropVariantClear(ref pv);
            }
            return defaultIfEmpty;
        }

        private static bool IsExclusiveEnabled(IPropertyStore store)
        {
            bool allow = ReadBoolPropertyOrDefault(store, PKEY_AudioEndpoint_AllowExclusive, true);
            bool prio = ReadBoolPropertyOrDefault(store, PKEY_AudioEndpoint_ExclusivePriority, true);
            return allow || prio;
        }

        internal static string GetDeviceFriendlyName(IMMDevice device)
        {
            IPropertyStore store = null;
            try
            {
                if (device.OpenPropertyStore(STGM_READ, out store) == 0 && store != null)
                {
                    string name = ReadStringProperty(store, PKEY_Device_FriendlyName);
                    if (!string.IsNullOrEmpty(name))
                    {
                        return name;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseCom(store);
            }
            return "(Unknown Audio Device)";
        }

        internal static IAudioEndpointVolume ActivateEndpointVolume(IMMDevice device)
        {
            object obj = null;
            Guid iid = IID_IAudioEndpointVolume;
            int hr = device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out obj);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
            return (IAudioEndpointVolume)obj;
        }

        public static List<AudioDeviceInfo> ListDevices(AudioFlow flow)
        {
            List<AudioDeviceInfo> list = new List<AudioDeviceInfo>();
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection col = null;
            try
            {
                enumerator = CreateEnumerator();
                string defConsoleId = GetDefaultId(enumerator, (int)flow, 0);
                string defCommId = GetDefaultId(enumerator, (int)flow, 2);

                int hr = enumerator.EnumAudioEndpoints((int)flow, DEVICE_STATE_ACTIVE, out col);
                if (hr != 0 || col == null)
                {
                    return list;
                }

                uint count;
                col.GetCount(out count);
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice dev = null;
                    IPropertyStore store = null;
                    IAudioEndpointVolume epv = null;
                    try
                    {
                        if (col.Item(i, out dev) != 0 || dev == null)
                        {
                            continue;
                        }

                        string id;
                        if (dev.GetId(out id) != 0 || string.IsNullOrEmpty(id))
                        {
                            continue;
                        }

                        string name = "(Unknown Audio Device)";
                        bool allowExcl = true;
                        bool exclPrio = true;
                        bool exclRead = false;

                        if (dev.OpenPropertyStore(STGM_READ, out store) == 0 && store != null)
                        {
                            string fn = ReadStringProperty(store, PKEY_Device_FriendlyName);
                            if (!string.IsNullOrEmpty(fn))
                            {
                                name = fn;
                            }
                            allowExcl = ReadBoolPropertyOrDefault(store, PKEY_AudioEndpoint_AllowExclusive, true);
                            exclPrio = ReadBoolPropertyOrDefault(store, PKEY_AudioEndpoint_ExclusivePriority, true);
                            exclRead = true;
                        }

                        float volPct = 0f;
                        bool muted = false;
                        try
                        {
                            epv = ActivateEndpointVolume(dev);
                            float scalar;
                            if (epv.GetMasterVolumeLevelScalar(out scalar) == 0)
                            {
                                volPct = scalar * 100f;
                            }
                            bool m;
                            if (epv.GetMute(out m) == 0)
                            {
                                muted = m;
                            }
                        }
                        catch
                        {
                        }

                        AudioDeviceInfo info = new AudioDeviceInfo();
                        info.Id = id;
                        info.Name = name;
                        info.Flow = flow;
                        info.VolumePercent = volPct;
                        info.Muted = muted;
                        info.IsDefaultConsole = string.Equals(id, defConsoleId, StringComparison.OrdinalIgnoreCase);
                        info.IsDefaultComm = string.Equals(id, defCommId, StringComparison.OrdinalIgnoreCase);
                        info.AllowExclusive = allowExcl;
                        info.ExclusivePriority = exclPrio;
                        info.ExclusiveReadable = exclRead;
                        list.Add(info);
                    }
                    finally
                    {
                        ReleaseCom(epv);
                        ReleaseCom(store);
                        ReleaseCom(dev);
                    }
                }
            }
            finally
            {
                ReleaseCom(col);
                ReleaseCom(enumerator);
            }
            return list;
        }

        public static bool TryGetVolumeAndMute(string deviceId, out float volumePercent, out bool muted)
        {
            volumePercent = 0f;
            muted = false;
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            IAudioEndpointVolume epv = null;
            try
            {
                enumerator = CreateEnumerator();
                if (enumerator.GetDevice(deviceId, out dev) != 0 || dev == null)
                {
                    return false;
                }
                epv = ActivateEndpointVolume(dev);
                float scalar;
                if (epv.GetMasterVolumeLevelScalar(out scalar) != 0)
                {
                    return false;
                }
                bool m;
                if (epv.GetMute(out m) != 0)
                {
                    m = false;
                }
                volumePercent = scalar * 100f;
                muted = m;
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(epv);
                ReleaseCom(dev);
                ReleaseCom(enumerator);
            }
        }

        public static bool TrySetVolumeScalar(string deviceId, float scalar, Guid eventContext)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            IAudioEndpointVolume epv = null;
            try
            {
                enumerator = CreateEnumerator();
                if (enumerator.GetDevice(deviceId, out dev) != 0 || dev == null)
                {
                    return false;
                }
                epv = ActivateEndpointVolume(dev);
                float clamped = Math.Max(0f, Math.Min(1f, scalar));
                Guid ctx = eventContext;
                return epv.SetMasterVolumeLevelScalar(clamped, ref ctx) == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(epv);
                ReleaseCom(dev);
                ReleaseCom(enumerator);
            }
        }

        public static bool TrySetMute(string deviceId, bool muted, Guid eventContext)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            IAudioEndpointVolume epv = null;
            try
            {
                enumerator = CreateEnumerator();
                if (enumerator.GetDevice(deviceId, out dev) != 0 || dev == null)
                {
                    return false;
                }
                epv = ActivateEndpointVolume(dev);
                Guid ctx = eventContext;
                return epv.SetMute(muted, ref ctx) == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(epv);
                ReleaseCom(dev);
                ReleaseCom(enumerator);
            }
        }

        internal static bool TryEnforceEndpointVolume(
            IAudioEndpointVolume epv,
            int targetPercent,
            bool preventAutoMute,
            Guid eventContext,
            out float observedPercent,
            out bool observedMuted,
            out bool restoredVolume,
            out bool unmuted)
        {
            observedPercent = 0f;
            observedMuted = false;
            restoredVolume = false;
            unmuted = false;
            if (epv == null)
            {
                return false;
            }
            try
            {
                float scalar;
                if (epv.GetMasterVolumeLevelScalar(out scalar) != 0)
                {
                    return false;
                }
                bool muted;
                if (epv.GetMute(out muted) != 0)
                {
                    muted = false;
                }

                observedPercent = scalar * 100f;
                observedMuted = muted;

                if (Math.Abs(observedPercent - targetPercent) >= 1.0f)
                {
                    float clamped = Math.Max(0f, Math.Min(1f, targetPercent / 100f));
                    Guid ctx = eventContext;
                    if (epv.SetMasterVolumeLevelScalar(clamped, ref ctx) == 0)
                    {
                        restoredVolume = true;
                    }
                }

                if (preventAutoMute && observedMuted)
                {
                    Guid ctx = eventContext;
                    if (epv.SetMute(false, ref ctx) == 0)
                    {
                        unmuted = true;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryEnforceEndpoint(
            string deviceId,
            int targetPercent,
            bool preventAutoMute,
            Guid eventContext,
            out float observedPercent,
            out bool observedMuted,
            out bool restoredVolume,
            out bool unmuted)
        {
            observedPercent = 0f;
            observedMuted = false;
            restoredVolume = false;
            unmuted = false;

            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            IAudioEndpointVolume epv = null;
            try
            {
                enumerator = CreateEnumerator();
                if (enumerator.GetDevice(deviceId, out dev) != 0 || dev == null)
                {
                    return false;
                }
                epv = ActivateEndpointVolume(dev);
                return TryEnforceEndpointVolume(
                    epv,
                    targetPercent,
                    preventAutoMute,
                    eventContext,
                    out observedPercent,
                    out observedMuted,
                    out restoredVolume,
                    out unmuted);
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(epv);
                ReleaseCom(dev);
                ReleaseCom(enumerator);
            }
        }

        public static void SummarizeExclusiveResults(List<ExclusiveModeUpdateResult> results, out int changed, out int denied)
        {
            changed = 0;
            denied = 0;
            if (results == null)
            {
                return;
            }
            for (int i = 0; i < results.Count; i++)
            {
                ExclusiveModeUpdateResult r = results[i];
                if (r == null)
                {
                    continue;
                }
                if (r.Succeeded && r.WasEnabled)
                {
                    changed++;
                }
                else if (r.AccessDenied)
                {
                    denied++;
                }
            }
        }

        internal static void ForEachActiveDevice(AudioFlow flow, Action<IMMDevice> visitor)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection col = null;
            try
            {
                enumerator = CreateEnumerator();
                int hr = enumerator.EnumAudioEndpoints((int)flow, DEVICE_STATE_ACTIVE, out col);
                if (hr != 0 || col == null)
                {
                    return;
                }

                uint count;
                if (col.GetCount(out count) != 0)
                {
                    return;
                }
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice dev = null;
                    try
                    {
                        if (col.Item(i, out dev) != 0 || dev == null)
                        {
                            continue;
                        }
                        visitor(dev);
                    }
                    finally
                    {
                        ReleaseCom(dev);
                    }
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseCom(col);
                ReleaseCom(enumerator);
            }
        }

        public static void CountExclusiveMode(AudioFlow flow, out int enabledCount, out int totalCount)
        {
            int enabled = 0;
            int total = 0;
            ForEachActiveDevice(flow, delegate(IMMDevice dev)
            {
                string id;
                if (dev.GetId(out id) != 0 || string.IsNullOrEmpty(id))
                {
                    return;
                }
                total++;
                IPropertyStore store = null;
                try
                {
                    if (dev.OpenPropertyStore(STGM_READ, out store) == 0 && store != null)
                    {
                        if (IsExclusiveEnabled(store))
                        {
                            enabled++;
                        }
                    }
                    else
                    {
                        enabled++;
                    }
                }
                catch
                {
                    enabled++;
                }
                finally
                {
                    ReleaseCom(store);
                }
            });
            enabledCount = enabled;
            totalCount = total;
        }

        public static List<ExclusiveModeUpdateResult> DisableExclusiveModeForFlow(AudioFlow flow)
        {
            List<ExclusiveModeUpdateResult> results = new List<ExclusiveModeUpdateResult>();
            ForEachActiveDevice(flow, delegate(IMMDevice dev)
            {
                string id;
                if (dev.GetId(out id) != 0 || string.IsNullOrEmpty(id))
                {
                    return;
                }
                results.Add(DisableExclusiveModeOnDevice(dev, id, null, flow));
            });
            return results;
        }

        public static ExclusiveModeUpdateResult DisableExclusiveMode(string deviceId, string friendlyName, AudioFlow flow)
        {
            IMMDeviceEnumerator enumerator = null;
            try
            {
                enumerator = CreateEnumerator();
                return DisableExclusiveModeWithEnumerator(enumerator, deviceId, friendlyName, flow);
            }
            catch (Exception ex)
            {
                ExclusiveModeUpdateResult err = new ExclusiveModeUpdateResult();
                err.DeviceId = deviceId;
                err.Name = friendlyName;
                err.Flow = flow;
                err.ErrorMessage = ex.Message;
                return err;
            }
            finally
            {
                ReleaseCom(enumerator);
            }
        }

        internal static ExclusiveModeUpdateResult DisableExclusiveModeWithEnumerator(
            IMMDeviceEnumerator enumerator,
            string deviceId,
            string friendlyName,
            AudioFlow flow)
        {
            ExclusiveModeUpdateResult result = new ExclusiveModeUpdateResult();
            result.DeviceId = deviceId;
            result.Name = friendlyName;
            result.Flow = flow;

            IMMDevice dev = null;
            try
            {
                int hr = enumerator.GetDevice(deviceId, out dev);
                if (hr != 0 || dev == null)
                {
                    result.ErrorMessage = string.Format("GetDevice failed (0x{0:X8})", hr);
                    return result;
                }
                return DisableExclusiveModeOnDevice(dev, deviceId, friendlyName, flow);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                return result;
            }
            finally
            {
                ReleaseCom(dev);
            }
        }

        private static ExclusiveModeUpdateResult DisableExclusiveModeOnDevice(
            IMMDevice dev,
            string deviceId,
            string friendlyName,
            AudioFlow flow)
        {
            ExclusiveModeUpdateResult result = new ExclusiveModeUpdateResult();
            result.DeviceId = deviceId;
            result.Name = friendlyName;
            result.Flow = flow;

            IPropertyStore readStore = null;
            IPropertyStore writeStore = null;
            try
            {
                if (dev.OpenPropertyStore(STGM_READ, out readStore) == 0 && readStore != null)
                {
                    if (string.IsNullOrEmpty(result.Name))
                    {
                        string fn = ReadStringProperty(readStore, PKEY_Device_FriendlyName);
                        result.Name = !string.IsNullOrEmpty(fn) ? fn : "(Unknown Audio Device)";
                    }
                    result.WasEnabled = IsExclusiveEnabled(readStore);
                    if (!result.WasEnabled)
                    {
                        result.Succeeded = true;
                        return result;
                    }
                }
                else
                {
                    if (string.IsNullOrEmpty(result.Name))
                    {
                        result.Name = "(Unknown Audio Device)";
                    }
                    result.WasEnabled = true;
                }

                ReleaseCom(readStore);
                readStore = null;

                int hr = dev.OpenPropertyStore(STGM_READWRITE, out writeStore);
                if (hr != 0 || writeStore == null)
                {
                    result.AccessDenied = (hr == E_ACCESSDENIED);
                    result.ErrorMessage = result.AccessDenied
                        ? "Access denied (0x80070005)"
                        : string.Format("OpenPropertyStore(RW) failed (0x{0:X8})", hr);
                    return result;
                }

                PropertyKey kAllow = PKEY_AudioEndpoint_AllowExclusive;
                PropertyKey kPrio = PKEY_AudioEndpoint_ExclusivePriority;
                PropVariant zeroAllow = PropVariant.FromUInt32(0);
                PropVariant zeroPrio = PropVariant.FromUInt32(0);

                hr = writeStore.SetValue(ref kAllow, ref zeroAllow);
                if (hr != 0)
                {
                    result.AccessDenied = (hr == E_ACCESSDENIED);
                    result.ErrorMessage = string.Format("SetValue(AllowExclusive) failed (0x{0:X8})", hr);
                    return result;
                }

                hr = writeStore.SetValue(ref kPrio, ref zeroPrio);
                if (hr != 0)
                {
                    result.AccessDenied = (hr == E_ACCESSDENIED);
                    result.ErrorMessage = string.Format("SetValue(ExclusivePriority) failed (0x{0:X8})", hr);
                    return result;
                }

                hr = writeStore.Commit();
                if (hr != 0)
                {
                    result.AccessDenied = (hr == E_ACCESSDENIED);
                    result.ErrorMessage = string.Format("Commit failed (0x{0:X8})", hr);
                    return result;
                }

                result.Succeeded = true;
                return result;
            }
            catch (Exception ex)
            {
                if (string.IsNullOrEmpty(result.Name))
                {
                    result.Name = "(Unknown Audio Device)";
                }
                result.ErrorMessage = ex.Message;
                return result;
            }
            finally
            {
                ReleaseCom(writeStore);
                ReleaseCom(readStore);
            }
        }

        internal static void ReleaseCom(object comObject)
        {
            if (comObject != null && Marshal.IsComObject(comObject))
            {
                try
                {
                    Marshal.FinalReleaseComObject(comObject);
                }
                catch
                {
                }
            }
        }
    }
}
