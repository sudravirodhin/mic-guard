# Codebase Index
Auto-generated map of `9` source files (3,654 LOC). Read target `sym:Line` slices instead of whole files; reuse **Shared Helpers** before adding new utilities.

## 1. Shared Helpers & Canonical Utilities
- `src/Config.cs` (429L): `DeviceRule:12`, `Clone:38`, `AppConfig:51`, `CreateDefault:89`, `Normalize:118`, `FindRule:154`, `ConfigStore:182`, `GetConfigDir:187`, `GetConfigPath:197`, `GetLogPath:202`, `LoadOrCreate:207`, `Save:239`, `FormatJson:288`, `AppendIndent:379`, `IsAutoStartEnabled:387`, `SetAutoStartEnabled:407`
- `src/CoreAudio.cs` (1021L): `AudioFlow:7`, `AudioDeviceInfo:13`, `ExclusiveModeUpdateResult:32`, `PropertyKey:44`, `PropVariant:57`, `FromUInt32:68`, `AudioVolumeNotificationHeader:78`, `MMDeviceEnumeratorComObject:87`, `IMMDeviceEnumerator:93`, `IMMDeviceCollection:113`, `IMMDevice:124`, `IPropertyStore:141`, `IAudioEndpointVolume:161`, `IAudioEndpointVolumeCallback:220`, `IMMNotificationClient:228`, `CoreAudio:246`, `CreateEnumerator:262`, `CheckCompatibility:267`, `GetDefaultId:294`, `ReadStringProperty:318` *(+18)*

## 2. Duplicate Symbol Radar (Consolidation Candidates)
- *(no non-lifecycle cross-module symbol duplicates detected)*

## 3. Module Map
- `build.ps1` (83L)
- `src/AssemblyInfo.cs` (8L)
- `src/AudioGuardEngine.cs` (796L): `SnapBackEventArgs:10`, `AudioGuardEngine:21`, `GetTrayStatus:96`, `Start:107`, `UpdateConfig:127`, `RunExclusiveForFlow:148`, `DisableExclusiveModeAll:165`, `ApplyAutoExclusivePolicy:179`, `EnforceLockedVolumes:200`, `VisitLockedCaptureDevices:224`, `TryEnforceAndLog:259`, `ReloadSubscriptionsAndEnforce:282`, `ResolveEffectiveRule:343`, `HandleVolumeNotification:363`, `OnRestoreTimerTick:416`, `RestoreOnWorker:442`, `HandleEndpointTopologyChange:524`, `OnTopologyTimerTick:549`, `ClearSubscriptions:562`, `RaiseStateChanged:591` *(+13)*
- `src/Config.cs` (429L): `DeviceRule:12`, `Clone:38`, `AppConfig:51`, `CreateDefault:89`, `Normalize:118`, `FindRule:154`, `ConfigStore:182`, `GetConfigDir:187`, `GetConfigPath:197`, `GetLogPath:202`, `LoadOrCreate:207`, `Save:239`, `FormatJson:288`, `AppendIndent:379`, `IsAutoStartEnabled:387`, `SetAutoStartEnabled:407`
- `src/CoreAudio.cs` (1021L): `AudioFlow:7`, `AudioDeviceInfo:13`, `ExclusiveModeUpdateResult:32`, `PropertyKey:44`, `PropVariant:57`, `FromUInt32:68`, `AudioVolumeNotificationHeader:78`, `MMDeviceEnumeratorComObject:87`, `IMMDeviceEnumerator:93`, `IMMDeviceCollection:113`, `IMMDevice:124`, `IPropertyStore:141`, `IAudioEndpointVolume:161`, `IAudioEndpointVolumeCallback:220`, `IMMNotificationClient:228`, `CoreAudio:246`, `CreateEnumerator:262`, `CheckCompatibility:267`, `GetDefaultId:294`, `ReadStringProperty:318` *(+18)*
- `src/Program.cs` (318L): `Program:10`, `Main:33`, `IsStdoutRedirected:163`, `RunCoreAudioCli:183`, `RunWithConsole:197`, `PrintVersion:219`, `PrintHelp:238`, `PrintDevices:256`, `PrintFlowSection:264`, `RunDisableExclusive:278`, `RunEnforceOnce:307`
- `src/SettingsForm.cs` (594L): `SettingsForm:9`, `S:53`, `InitializeComponents:58`, `LoadCurrentState:323`, `RefreshLiveSnapBack:389`, `RefreshStats:420`, `UpdateStatsLabel:425`, `FormatLiveVolume:432`, `OnDisableExclusiveClick:437`, `OnApplyClick:489`, `Dispose:566`
- `src/TrayApp.cs` (300L): `TrayApp:10`, `BuildContextMenu:55`, `ShowSettings:146`, `OnSnapBackOccurred:168`, `RefreshTrayVisuals:184`, `InvokeOnUi:211`, `BuildTrayIcon:233`, `ExitThreadCore:276`
- `test.ps1` (105L)
