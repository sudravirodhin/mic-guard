# MicGuard

Lightweight native Windows tray utility + CLI that **locks microphone input volumes** against WebRTC / meeting-app auto-gain-control (Google Meet, Zoom, Discord, Teams) and **disables Windows Audio Exclusive Mode** across input and output devices.

![MicGuard Settings UI](docs/screenshot.jpg)

## Why MicGuard?

1. **Google Meet & Zoom silently drag down your Windows mic slider:** Chromium permanently removed the `chrome://flags/#enable-webrtc-allow-input-volume-adjustment` toggle, and meeting apps keep adjusting the OS capture endpoint directly.
2. **Event-driven, 0% idle CPU (< 5 ms snap-back):** Unlike polling scripts that leave you quiet for up to a minute, MicGuard hooks Windows CoreAudio's `IAudioEndpointVolumeCallback` and snaps the mic right back the moment another app modifies it.
3. **One-click Exclusive Mode removal (no admin required on Windows 10/11):** Uses `IMMDevice.OpenPropertyStore(STGM_READWRITE)` to clear *"Allow applications to take exclusive control"* and *"Give exclusive mode applications priority"* (`PKEY_AudioEndpoint` `,3` and `,4`)—ideal for locked-down work PCs too.

## Features

- **Per-device configurable Target %** (defaults to `100%`) plus optional **Block Mute**.
- **Works across virtual-mic chains** (e.g., lock both your physical Antlion ModMic / Realtek input *and* Krisp Microphone).
- **Rate-limited tray notifications** so you actually notice when an app tries to drop your mic, without spam.
- **Auto-disables Exclusive Mode** on startup and on newly plugged/enabled audio devices (toggleable separately for Capture & Render).
- **Single ~40 KB native `.exe`** built with Windows' built-in `.NET Framework 4.8` `csc.exe`—zero third-party dependencies, zero runtime installs.

## Build & Install

Requires only Windows 10/11 (uses built-in `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`):

```powershell
# Compile dist\MicGuard.exe
.\build.ps1

# Compile and install to %USERPROFILE%\.local\bin\MicGuard.exe
.\build.ps1 -Install

# Run build + non-destructive CLI smoke tests
.\test.ps1
```

## CLI Usage

```powershell
MicGuard.exe                    # Start system tray guard (single-instance)
MicGuard.exe --settings         # Start tray guard and open Settings window immediately
MicGuard.exe --list-devices     # List active Capture & Render devices, volumes, and Exclusive Mode status
MicGuard.exe --disable-exclusive          # Disable Exclusive Mode on all active Capture & Render devices
MicGuard.exe --disable-exclusive-capture  # Disable Exclusive Mode on active microphones only
MicGuard.exe --disable-exclusive-render   # Disable Exclusive Mode on active playback devices only
MicGuard.exe --enforce          # Apply locked target volumes once and exit
MicGuard.exe --headless-guard   # Run real-time CoreAudio guard loop without tray icon
MicGuard.exe --help             # Show CLI options
```

## Configuration

Settings and event history are stored under `%APPDATA%\MicGuard\`:
- `config.json` — device rules (`TargetPercent`, `Locked`, `PreventAutoMute`), `AutoDisableExclusiveCapture`, `AutoDisableExclusiveRender`, and notification cooldowns.
- `events.log` — compact log of snap-back restorations and Exclusive Mode changes (automatically rotated above 256 KB).
