using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace MicGuard
{
    [DataContract]
    public sealed class DeviceRule
    {
        [DataMember(Order = 1)]
        public string DeviceId { get; set; }

        [DataMember(Order = 2)]
        public string Name { get; set; }

        [DataMember(Order = 3)]
        public bool Locked { get; set; }

        [DataMember(Order = 4)]
        public int TargetPercent { get; set; }

        [DataMember(Order = 5)]
        public bool PreventAutoMute { get; set; }

        public DeviceRule()
        {
            DeviceId = string.Empty;
            Name = string.Empty;
            Locked = false;
            TargetPercent = 100;
            PreventAutoMute = false;
        }
    }

    [DataContract]
    public sealed class AppConfig
    {
        [DataMember(Order = 1)]
        public bool Enabled { get; set; }

        [DataMember(Order = 2)]
        public int DefaultTargetPercent { get; set; }

        [DataMember(Order = 3)]
        public bool NotifyOnSnapBack { get; set; }

        [DataMember(Order = 4)]
        public int NotificationCooldownSeconds { get; set; }

        [DataMember(Order = 5)]
        public bool AutoDisableExclusiveCapture { get; set; }

        [DataMember(Order = 6)]
        public bool AutoDisableExclusiveRender { get; set; }

        [DataMember(Order = 7)]
        public bool LockAllActiveMics { get; set; }

        [DataMember(Order = 8)]
        public List<DeviceRule> Devices { get; set; }

        public AppConfig()
        {
            Enabled = true;
            DefaultTargetPercent = 100;
            NotifyOnSnapBack = true;
            NotificationCooldownSeconds = 15;
            AutoDisableExclusiveCapture = true;
            AutoDisableExclusiveRender = true;
            LockAllActiveMics = false;
            Devices = new List<DeviceRule>();
        }

        public static AppConfig CreateDefault()
        {
            return new AppConfig();
        }

        public void Normalize()
        {
            if (DefaultTargetPercent < 1 || DefaultTargetPercent > 100)
            {
                DefaultTargetPercent = 100;
            }
            if (NotificationCooldownSeconds < 0)
            {
                NotificationCooldownSeconds = 15;
            }
            if (Devices == null)
            {
                Devices = new List<DeviceRule>();
            }
            for (int i = 0; i < Devices.Count; i++)
            {
                DeviceRule rule = Devices[i];
                if (rule == null)
                {
                    continue;
                }
                if (rule.DeviceId == null)
                {
                    rule.DeviceId = string.Empty;
                }
                if (rule.Name == null)
                {
                    rule.Name = string.Empty;
                }
                if (rule.TargetPercent < 1 || rule.TargetPercent > 100)
                {
                    rule.TargetPercent = DefaultTargetPercent;
                }
            }
        }

        public DeviceRule FindRule(string deviceId, string deviceName)
        {
            if (Devices == null)
            {
                return null;
            }
            for (int i = 0; i < Devices.Count; i++)
            {
                DeviceRule r = Devices[i];
                if (r != null && !string.IsNullOrEmpty(deviceId) &&
                    string.Equals(r.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                {
                    return r;
                }
            }
            for (int i = 0; i < Devices.Count; i++)
            {
                DeviceRule r = Devices[i];
                if (r != null && !string.IsNullOrEmpty(deviceName) &&
                    string.Equals(r.Name, deviceName, StringComparison.OrdinalIgnoreCase))
                {
                    return r;
                }
            }
            return null;
        }
    }

    public static class ConfigStore
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "MicGuard";

        public static string GetConfigDir()
        {
            string appData = Environment.GetEnvironmentVariable("APPDATA");
            if (string.IsNullOrEmpty(appData))
            {
                appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            }
            return Path.Combine(appData, "MicGuard");
        }

        public static string GetConfigPath()
        {
            return Path.Combine(GetConfigDir(), "config.json");
        }

        public static string GetLogPath()
        {
            return Path.Combine(GetConfigDir(), "events.log");
        }

        public static AppConfig LoadOrCreate()
        {
            string path = GetConfigPath();
            if (!File.Exists(path))
            {
                AppConfig fresh = AppConfig.CreateDefault();
                Save(fresh);
                return fresh;
            }

            try
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                using (FileStream fs = File.OpenRead(path))
                {
                    AppConfig loaded = (AppConfig)serializer.ReadObject(fs);
                    if (loaded == null)
                    {
                        loaded = AppConfig.CreateDefault();
                    }
                    loaded.Normalize();
                    return loaded;
                }
            }
            catch
            {
                AppConfig fallback = AppConfig.CreateDefault();
                fallback.Normalize();
                return fallback;
            }
        }

        public static void Save(AppConfig config)
        {
            if (config == null)
            {
                return;
            }
            config.Normalize();

            string dir = GetConfigDir();
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string path = GetConfigPath();
            string tmpPath = path + ".tmp";

            DataContractJsonSerializerSettings settings = new DataContractJsonSerializerSettings();
            using (MemoryStream ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, new UTF8Encoding(false), true, true, "  "))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig), settings);
                    serializer.WriteObject(writer, config);
                    writer.Flush();
                }

                byte[] bytes = ms.ToArray();
                using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
            }

            if (File.Exists(path))
            {
                File.Replace(tmpPath, path, null, true);
            }
            else
            {
                File.Move(tmpPath, path);
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStartEnabled(bool enable, string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null)
                {
                    return;
                }
                if (enable)
                {
                    key.SetValue(RunValueName, "\"" + exePath + "\"", RegistryValueKind.String);
                }
                else
                {
                    if (key.GetValue(RunValueName) != null)
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
        }
    }
}
