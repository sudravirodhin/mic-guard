# Codebase Index
Auto-generated map of `9` source files (3,394 LOC). Read target `sym:Line` slices instead of whole files; reuse **Shared Helpers** before adding new utilities.

## 1. Shared Helpers & Canonical Utilities
- `src/Config.cs` (429L): `DeviceRule:12`, `Clone:38`, `AppConfig:51`, `CreateDefault:89`, `Normalize:118`, `FindRule:154`, `ConfigStore:182`, `GetConfigDir:187`, `GetConfigPath:197`, `GetLogPath:202`, `LoadOrCreate:207`, `Save:239`, `FormatJson:288`, `AppendIndent:379`, `IsAutoStartEnabled:387`, `SetAutoStartEnabled:407`
- `src/CoreAudio.cs` (929L): `AudioFlow:7`, `AudioDeviceInfo:13`, `ExclusiveModeUpdateResult:32`, `PropertyKey:44`, `PropVariant:57`, `FromUInt32:68`, `AudioVolumeNotificationHeader:78`, `MMDeviceEnumeratorComObject:87`, `IMMDeviceEnumerator:93`, `IMMDeviceCollection:113`, `IMMDevice:124`, `IPropertyStore:141`, `IAudioEndpointVolume:161`, `IAudioEndpointVolumeCallback:220`, `IMMNotificationClient:228`, `CoreAudio:246`, `CreateEnumerator:262`, `CheckCompatibility:267`, `GetDefaultId:294`, `ReadStringProperty:318` *(+14)*

## 2. Duplicate Symbol Radar (Consolidation Candidates)
- *(no non-lifecycle cross-module symbol duplicates detected)*

## 3. Module Map
- `build.ps1` (83L)
- `src/AssemblyInfo.cs` (8L)
- `src/AudioGuardEngine.cs` (689L): `SnapBackEventArgs:10`, `AudioGuardEngine:18`, `Start:91`, `UpdateConfig:111`, `RunExclusiveForFlow:132`, `DisableExclusiveModeAll:149`, `ApplyAutoExclusivePolicy:163`, `EnforceLockedVolumes:184`, `ReloadSubscriptionsAndEnforce:234`, `ResolveEffectiveRule:310`, `HandleVolumeNotification:330`, `RestoreOnWorker:369`, `HandleEndpointTopologyChange:450`, `OnTopologyTimerTick:475`, `ClearSubscriptions:488`, `RaiseStateChanged:517`, `AppendEventLog:526`, `Dispose:562`, `EndpointSubscription:607`, `EndpointCallbackImpl:617` *(+7)*
- `src/Config.cs` (429L): `DeviceRule:12`, `Clone:38`, `AppConfig:51`, `CreateDefault:89`, `Normalize:118`, `FindRule:154`, `ConfigStore:182`, `GetConfigDir:187`, `GetConfigPath:197`, `GetLogPath:202`, `LoadOrCreate:207`, `Save:239`, `FormatJson:288`, `AppendIndent:379`, `IsAutoStartEnabled:387`, `SetAutoStartEnabled:407`
- `src/CoreAudio.cs` (929L): `AudioFlow:7`, `AudioDeviceInfo:13`, `ExclusiveModeUpdateResult:32`, `PropertyKey:44`, `PropVariant:57`, `FromUInt32:68`, `AudioVolumeNotificationHeader:78`, `MMDeviceEnumeratorComObject:87`, `IMMDeviceEnumerator:93`, `IMMDeviceCollection:113`, `IMMDevice:124`, `IPropertyStore:141`, `IAudioEndpointVolume:161`, `IAudioEndpointVolumeCallback:220`, `IMMNotificationClient:228`, `CoreAudio:246`, `CreateEnumerator:262`, `CheckCompatibility:267`, `GetDefaultId:294`, `ReadStringProperty:318` *(+14)*
- `src/Program.cs` (318L): `Program:10`, `Main:33`, `IsStdoutRedirected:163`, `RunCoreAudioCli:183`, `RunWithConsole:197`, `PrintVersion:219`, `PrintHelp:238`, `PrintDevices:256`, `PrintFlowSection:264`, `RunDisableExclusive:278`, `RunEnforceOnce:307`
- `src/SettingsForm.cs` (548L): `SettingsForm:9`, `S:53`, `InitializeComponents:58`, `LoadCurrentState:323`, `OnDisableExclusiveClick:391`, `OnApplyClick:443`, `Dispose:520`
- `src/TrayApp.cs` (285L): `TrayApp:10`, `BuildContextMenu:55`, `ShowSettings:140`, `OnSnapBackOccurred:162`, `RefreshTrayVisuals:178`, `InvokeOnUi:196`, `BuildTrayIcon:218`, `ExitThreadCore:261`
- `test.ps1` (105L)
