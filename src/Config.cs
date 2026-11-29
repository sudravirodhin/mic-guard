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

        public DeviceRule Clone()
        {
            DeviceRule copy = new DeviceRule();
            copy.DeviceId = DeviceId;
            copy.Name = Name;
            copy.Locked = Locked;
            copy.TargetPercent = TargetPercent;
            copy.PreventAutoMute = PreventAutoMute;
            return copy;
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

        public AppConfig Clone()
        {
            AppConfig copy = new AppConfig();
            copy.Enabled = Enabled;
            copy.DefaultTargetPercent = DefaultTargetPercent;
            copy.NotifyOnSnapBack = NotifyOnSnapBack;
            copy.NotificationCooldownSeconds = NotificationCooldownSeconds;
            copy.AutoDisableExclusiveCapture = AutoDisableExclusiveCapture;
            copy.AutoDisableExclusiveRender = AutoDisableExclusiveRender;
            copy.LockAllActiveMics = LockAllActiveMics;
            if (Devices != null)
            {
                for (int i = 0; i < Devices.Count; i++)
                {
                    DeviceRule r = Devices[i];
                    if (r != null)
                    {
                        copy.Devices.Add(r.Clone());
                    }
                }
            }
            return copy;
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

            UTF8Encoding utf8NoBom = new UTF8Encoding(false);
            string rawJson;
            using (MemoryStream ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, utf8NoBom, true))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
                    serializer.WriteObject(writer, config);
                    writer.Flush();
                }

                rawJson = utf8NoBom.GetString(ms.ToArray());
            }

            string formattedJson = FormatJson(rawJson);
            byte[] bytes = utf8NoBom.GetBytes(formattedJson);
            using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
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

        private static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(json.Length * 2);
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (inString)
                {
                    sb.Append(ch);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (char.IsWhiteSpace(ch))
                {
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    sb.Append(ch);
                }
                else if (ch == '{' || ch == '[')
                {
                    sb.Append(ch);
                    char expectedClose = ch == '{' ? '}' : ']';
                    int next = i + 1;
                    while (next < json.Length && char.IsWhiteSpace(json[next]))
                    {
                        next++;
                    }
                    if (next < json.Length && json[next] == expectedClose)
                    {
                        sb.Append(expectedClose);
                        i = next;
                    }
                    else
                    {
                        indent++;
                        sb.Append(Environment.NewLine);
                        AppendIndent(sb, indent);
                    }
                }
                else if (ch == '}' || ch == ']')
                {
                    indent = Math.Max(0, indent - 1);
                    sb.Append(Environment.NewLine);
                    AppendIndent(sb, indent);
                    sb.Append(ch);
                }
                else if (ch == ',')
                {
                    sb.Append(',');
                    sb.Append(Environment.NewLine);
                    AppendIndent(sb, indent);
                }
                else if (ch == ':')
                {
                    sb.Append(": ");
                }
                else
                {
                    sb.Append(ch);
                }
            }

            sb.Append(Environment.NewLine);
            return sb.ToString();
        }

        private static void AppendIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++)
            {
                sb.Append("  ");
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
