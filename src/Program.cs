using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace MicGuard
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = @"Local\MicGuard_SingleInstance";
        private const int STD_OUTPUT_HANDLE = -11;
        private const uint FILE_TYPE_UNKNOWN = 0x0000;
        private const uint FILE_TYPE_CHAR = 0x0002;

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll")]
        private static extern bool FreeConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll")]
        private static extern uint GetFileType(IntPtr hFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [STAThread]
        private static int Main(string[] args)
        {
            bool openSettings = false;
            bool headless = false;

            if (args != null && args.Length > 0)
            {
                string flag = args[0].Trim().ToLowerInvariant();
                if (flag == "--help" || flag == "-h" || flag == "/?")
                {
                    return RunWithConsole(PrintHelp);
                }
                if (flag == "--version" || flag == "-v")
                {
                    return RunWithConsole(PrintVersion);
                }
                if (flag == "--list-devices")
                {
                    return RunCoreAudioCli(PrintDevices);
                }
                if (flag == "--disable-exclusive")
                {
                    return RunCoreAudioCli(delegate { return RunDisableExclusive(true, true); });
                }
                if (flag == "--disable-exclusive-capture")
                {
                    return RunCoreAudioCli(delegate { return RunDisableExclusive(true, false); });
                }
                if (flag == "--disable-exclusive-render")
                {
                    return RunCoreAudioCli(delegate { return RunDisableExclusive(false, true); });
                }
                if (flag == "--enforce")
                {
                    return RunCoreAudioCli(RunEnforceOnce);
                }
                if (flag == "--headless-guard")
                {
                    headless = true;
                }
                else if (flag == "--settings")
                {
                    openSettings = true;
                }
                else
                {
                    return RunWithConsole(delegate
                    {
                        Console.Error.WriteLine("Unknown option: " + args[0]);
                        PrintHelp();
                        return 2;
                    });
                }
            }

            if (headless)
            {
                string compatError;
                if (!CoreAudio.CheckCompatibility(out compatError))
                {
                    return RunWithConsole(delegate
                    {
                        Console.Error.WriteLine(compatError);
                        return 1;
                    });
                }

                AppConfig cfg = ConfigStore.LoadOrCreate();
                using (AudioGuardEngine engine = new AudioGuardEngine(cfg))
                {
                    engine.Start();
                    ManualResetEventSlim stopWait = new ManualResetEventSlim(false);
                    ConsoleCancelEventHandler handler = delegate(object s, ConsoleCancelEventArgs e)
                    {
                        e.Cancel = true;
                        stopWait.Set();
                    };
                    Console.CancelKeyPress += handler;
                    stopWait.Wait();
                    Console.CancelKeyPress -= handler;
                }
                return 0;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (openSettings)
                    {
                        MessageBox.Show(
                            "MicGuard is already running in your system tray (double-click the green mic icon to open Settings).",
                            "MicGuard",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string compatError;
                if (!CoreAudio.CheckCompatibility(out compatError))
                {
                    MessageBox.Show(
                        compatError,
                        "MicGuard - Unsupported System",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return 1;
                }

                AppConfig cfg = ConfigStore.LoadOrCreate();
                string exePath = Assembly.GetExecutingAssembly().Location;

                using (AudioGuardEngine engine = new AudioGuardEngine(cfg))
                {
                    engine.Start();
                    using (TrayApp tray = new TrayApp(engine, exePath, openSettings))
                    {
                        Application.Run(tray);
                    }
                }
            }

            return 0;
        }

        private static bool IsStdoutRedirected()
        {
            IntPtr hOut = GetStdHandle(STD_OUTPUT_HANDLE);
            if (hOut == IntPtr.Zero || hOut == new IntPtr(-1))
            {
                return false;
            }
            uint fileType = GetFileType(hOut);
            if (fileType == FILE_TYPE_UNKNOWN)
            {
                return false;
            }
            if (fileType == FILE_TYPE_CHAR)
            {
                uint mode;
                return !GetConsoleMode(hOut, out mode);
            }
            return true;
        }

        private static int RunCoreAudioCli(Func<int> action)
        {
            return RunWithConsole(delegate
            {
                string compatError;
                if (!CoreAudio.CheckCompatibility(out compatError))
                {
                    Console.Error.WriteLine(compatError);
                    return 1;
                }
                return action();
            });
        }

        private static int RunWithConsole(Func<int> action)
        {
            bool attached = false;
            if (!IsStdoutRedirected())
            {
                attached = AttachConsole(-1);
            }
            try
            {
                return action();
            }
            finally
            {
                Console.Out.Flush();
                Console.Error.Flush();
                if (attached)
                {
                    FreeConsole();
                }
            }
        }

        private static int PrintVersion()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string version = asm.GetName().Version.ToString();
            object[] attrs = asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
            if (attrs != null && attrs.Length > 0)
            {
                AssemblyInformationalVersionAttribute infoAttr = attrs[0] as AssemblyInformationalVersionAttribute;
                if (infoAttr != null && !string.IsNullOrEmpty(infoAttr.InformationalVersion))
                {
                    version = infoAttr.InformationalVersion;
                }
            }
            string arch = IntPtr.Size == 8 ? "64-bit" : "32-bit";
            Console.WriteLine(string.Format("MicGuard {0} ({1}, Windows NT {2}, .NET CLR {3})",
                version, arch, Environment.OSVersion.Version, Environment.Version));
            return 0;
        }

        private static int PrintHelp()
        {
            Console.WriteLine("MicGuard - Windows Microphone Volume Lock & Exclusive Mode Disabler");
            Console.WriteLine();
            Console.WriteLine("Usage: MicGuard.exe [option]");
            Console.WriteLine("  (no args)                    Launch system tray guard (single-instance)");
            Console.WriteLine("  --settings                   Launch tray guard and open Settings window");
            Console.WriteLine("  --list-devices               List active Capture & Render devices");
            Console.WriteLine("  --disable-exclusive          Disable Exclusive Mode on all active devices");
            Console.WriteLine("  --disable-exclusive-capture  Disable Exclusive Mode on active microphones only");
            Console.WriteLine("  --disable-exclusive-render   Disable Exclusive Mode on active playback devices only");
            Console.WriteLine("  --enforce                    Apply locked microphone volumes once and exit");
            Console.WriteLine("  --headless-guard             Run event-driven guard loop without tray UI");
            Console.WriteLine("  -v, --version                Show version and platform details");
            Console.WriteLine("  -h, --help                   Show this help text");
            return 0;
        }

        private static int PrintDevices()
        {
            PrintFlowSection("Capture Devices (Microphones)", CoreAudio.ListDevices(AudioFlow.Capture));
            Console.WriteLine();
            PrintFlowSection("Render Devices (Speakers/Headsets)", CoreAudio.ListDevices(AudioFlow.Render));
            return 0;
        }

        private static void PrintFlowSection(string title, List<AudioDeviceInfo> devices)
        {
            Console.WriteLine("=== " + title + " ===");
            for (int i = 0; i < devices.Count; i++)
            {
                AudioDeviceInfo d = devices[i];
                string excl = (d.AllowExclusive || d.ExclusivePriority) ? "ON" : "Off";
                string def = d.IsDefaultConsole && d.IsDefaultComm ? " [Default+Comm]"
                    : (d.IsDefaultComm ? " [DefaultComm]" : (d.IsDefaultConsole ? " [Default]" : string.Empty));
                Console.WriteLine(string.Format("{0}{1} | Vol={2:0.0}% | Muted={3} | Exclusive={4} | Id={5}",
                    d.Name, def, d.VolumePercent, d.Muted, excl, d.Id));
            }
        }

        private static int RunDisableExclusive(bool capture, bool render)
        {
            AppConfig cfg = AppConfig.CreateDefault();
            using (AudioGuardEngine engine = new AudioGuardEngine(cfg))
            {
                List<ExclusiveModeUpdateResult> results = engine.DisableExclusiveModeAll(capture, render);
                int denied = 0;
                int changed = 0;
                for (int i = 0; i < results.Count; i++)
                {
                    ExclusiveModeUpdateResult r = results[i];
                    if (r.Succeeded)
                    {
                        if (r.WasEnabled)
                        {
                            changed++;
                        }
                        Console.WriteLine(string.Format("[OK]     {0,-7} | {1} ({2})",
                            r.Flow, r.Name, r.WasEnabled ? "Exclusive disabled" : "Already Off"));
                    }
                    else
                    {
                        if (r.AccessDenied)
                        {
                            denied++;
                        }
                        Console.WriteLine(string.Format("[FAILED] {0,-7} | {1} -> {2}",
                            r.Flow, r.Name, r.ErrorMessage));
                    }
                }
                Console.WriteLine(string.Format("Summary: {0} updated, {1} total checked, {2} access denied.",
                    changed, results.Count, denied));
                return denied > 0 ? 1 : 0;
            }
        }

        private static int RunEnforceOnce()
        {
            AppConfig cfg = ConfigStore.LoadOrCreate();
            using (AudioGuardEngine engine = new AudioGuardEngine(cfg))
            {
                int count = engine.EnforceLockedVolumes();
                Console.WriteLine(string.Format("Enforced locked target volume on {0} device(s).", count));
            }
            return 0;
        }
    }
}
