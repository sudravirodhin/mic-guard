# Runtime Limits & Concurrency Hazards
Sources: `build.ps1`, `src/CoreAudio.cs`, `src/AudioGuardEngine.cs`, `src/Config.cs`, `src/Program.cs`, `src/TrayApp.cs`, `src/SettingsForm.cs`

## 1. Compiler & `.NET` Compatibility Ceiling
- **Compiler:** Windows built-in `csc.exe` v4.0.30319 (`Framework64` with `Framework` fallback) compiled with `/platform:anycpu` (`MSIL`), `/warn:4`, `/warnaserror+`.
- **Syntax ceiling:** **C# 5 only** — do NOT use `nameof`, `$""` interpolation, `?.`, expression-bodied members, or `out var`.
- **Forbidden `.NET 4.5+` APIs:** Do NOT call `Console.IsOutputRedirected`, `DataContractJsonSerializerSettings`, or 5-arg `JsonReaderWriterFactory.CreateJsonWriter`. Keep `.NET 4.0` equivalents (`IsStdoutRedirected` via Win32 handle/console checks; `ConfigStore.FormatJson`).
- **OS support floor:** CoreAudio (`WASAPI`) requires Vista/7+ (`OSVersion.Version.Major >= 6`). Windows XP exits cleanly via `CoreAudio.CheckCompatibility`.

## 2. Hard Limits & COM / Win32 ABI Traps
| Domain | Rule / Limit | Hazard if Violated | Ref |
|---|---|---|---|
| `IMMNotificationClient.OnPropertyValueChanged` | `PropertyKey` passed **by value** (20 B) | `IntPtr` corrupts 32-bit x86 stdcall stack | `src/CoreAudio.cs` |
| `PropVariant` union (`VT_BOOL = 11`) | Read 16-bit `short boolVal` at offset `8` | Reading `intVal` leaks upper 2 garbage bytes | `src/CoreAudio.cs` |
| Exclusive Mode writes | Skip `STGM_READWRITE` if already Off | Triggers needless `E_ACCESSDENIED` / UAC on Win 7/8 | `src/CoreAudio.cs` |
| Tray tooltip `NotifyIcon.Text` | Hard max `63` chars | Truncate before assign or WinForms throws | `src/TrayApp.cs` |
| `events.log` rotation | Max `262144` B (`MaxLogBytes`), keep `300` lines | Guard with `_logSync` to prevent multi-thread race | `src/AudioGuardEngine.cs` |

## 3. Concurrency, COM Lifetime & GDI Rules
- **Never block/call back into CoreAudio inside `OnNotify`:** `EndpointCallbackImpl.OnNotify` schedules a per-device coalescing `15 ms` `Timer` (`_restoreTimers`) instead of sleeping on `ThreadPool`, and stamps `SelfEventContext` to avoid feedback loops.
- **Coalesce hotplug bursts:** `HandleEndpointTopologyChange` resets a single `_topologyTimer` (`350 ms` one-shot) instead of spawning overlapping worker reloads; `ReloadSubscriptionsAndEnforce` serializes on `_reloadSync`.
- **Dispose `Timer` outside locks:** In `AudioGuardEngine.Dispose()`, swap `_topologyTimer` to `null` and drain `_restoreTimers` under `_sync`, then call `Dispose()` outside `_sync`.
- **Release COM objects:** Always release transient `IMMDeviceEnumerator`, `IMMDeviceCollection`, `IMMDevice`, `IPropertyStore`, and `IAudioEndpointVolume` instances in `finally` via `CoreAudio.ReleaseCom`.
- **Immutable config snapshots:** `AudioGuardEngine.Config` returns `Clone()`; `UpdateConfig` stores a cloned & normalized copy under `_sync`.
- **GDI handles:** Dispose owned `Icon` (`DestroyIcon` for `GetHicon`) and custom `Font` instances in `ExitThreadCore` / `Dispose(bool)` after `base.Dispose(disposing)`.

## 4. Privilege, Security & Windows Session Safety
- **Offline-only posture:** Keep `MicGuard.exe` 100% network-free (`0` HTTP/sockets/shell spawning) to avoid work-PC AV/EDR alerts.
- **Session 0 vs Desktop Session 1:** Never launch the GUI tray from a Session-0 agent shell (creates invisible ghost tray icon). Only run CLI checks (`--version`, `--list-devices`, `--enforce` in temp `APPDATA`).
