# MicGuard

Lightweight **Windows-only** native tray utility + CLI that **locks microphone input volumes** against WebRTC / meeting-app auto-gain-control (Google Meet, Zoom, Discord, Teams) and **disables Windows Audio Exclusive Mode** across input and output devices.

![MicGuard Settings UI](docs/screenshot.jpg)

![MicGuard System Tray Menu](docs/tray-menu.png)

## Platform Support & Compatibility

> **Note:** MicGuard is a **Windows-only** application built directly on Windows CoreAudio (`WASAPI`).

- **Windows 11 (64-bit):** **Tested and verified** (both Mic Volume Lock and non-elevated Exclusive Mode removal).
- **Windows 10, 8.1, 8, and 7 SP1 (32-bit & 64-bit) — Untested (YMMV):**
  - MicGuard is compiled as an **`AnyCPU` (32-bit & 64-bit)** `.NET Framework 4.0+` executable using standard Windows CoreAudio (`MMDevice` / `IAudioEndpointVolume`) APIs present since Windows Vista.
  - It **should work** on Windows 10, 8.1, 8, and 7 SP1, though it has not been tested on those versions yet—so **your mileage may vary**.
  - Windows 8 / 8.1 / 10 / 11 include `.NET Framework 4.x` out of the box; Windows 7 SP1 requires `.NET Framework 4.0` or newer.
  - Disabling Exclusive Mode on Windows 7 / 8 / 8.1 typically requires **Administrator** privileges. MicGuard catches `Access Denied` and prompts to retry elevated via UAC, while Mic Volume Lock runs non-elevated everywhere.
- **Windows XP / macOS / Linux:** **Not supported.**
  - Windows XP lacks Windows CoreAudio (`WASAPI`) and Exclusive Mode; MicGuard checks OS/CoreAudio compatibility on startup and exits cleanly with an explanatory message.
  - On modern **Linux (PipeWire)**, WebRTC volume overrides can usually be blocked server-side without an extra daemon using PipeWire's `block-source-volume` quirk in `~/.config/pipewire/pipewire-pulse.conf.d/`.

## Why MicGuard?

1. **Google Meet & Zoom silently drag down your Windows mic slider:** Chromium permanently removed the `chrome://flags/#enable-webrtc-allow-input-volume-adjustment` toggle, and meeting apps keep adjusting the OS capture endpoint directly.
2. **Event-driven, 0% idle CPU (< 5 ms snap-back):** Unlike polling scripts that leave you quiet for up to a minute, MicGuard hooks Windows CoreAudio's `IAudioEndpointVolumeCallback` and snaps the mic right back the moment another app modifies it.
3. **One-click Exclusive Mode removal (no admin required on Windows 10/11):** Uses `IMMDevice.OpenPropertyStore(STGM_READWRITE)` to clear *"Allow applications to take exclusive control"* and *"Give exclusive mode applications priority"* (`PKEY_AudioEndpoint` `,3` and `,4`)—ideal for locked-down work PCs too.

## Features

- **Per-device configurable Target %** (defaults to `100%`) plus optional **Block Mute**.
- **Works across virtual-mic chains** (e.g., lock both your physical Antlion ModMic / Realtek input *and* Krisp Microphone).
- **Rate-limited tray notifications** so you actually notice when an app tries to drop your mic, without spam.
- **Auto-disables Exclusive Mode** on startup and on newly plugged/enabled audio devices (toggleable separately for Capture & Render).
- **Single ~60 KB native `AnyCPU` `.exe`** built with Windows' built-in `.NET Framework 4.x` `csc.exe`—zero third-party dependencies, zero runtime installs on Windows 8+.

## Build & Install

Requires Windows with `.NET Framework 4.x` (`csc.exe` auto-detected under `Framework64\v4.0.30319\` or 32-bit `Framework\v4.0.30319\`):

```powershell
# Compile dist\MicGuard.exe (AnyCPU: runs natively on 32-bit & 64-bit Windows)
.\build.ps1

# Compile and install to %USERPROFILE%\.local\bin\MicGuard.exe
.\build.ps1 -Install

# Run build + non-destructive CLI + 32-bit WOW64 smoke tests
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
MicGuard.exe --version          # Show version, architecture, Windows NT, and CLR details
MicGuard.exe --help             # Show CLI options
```

## Configuration

Settings and event history are stored under `%APPDATA%\MicGuard\`:
- `config.json` — device rules (`TargetPercent`, `Locked`, `PreventAutoMute`), `AutoDisableExclusiveCapture`, `AutoDisableExclusiveRender`, and notification cooldowns.
- `events.log` — compact log of snap-back restorations and Exclusive Mode changes (automatically rotated above 256 KB).

---

## Development Methodology & AI Disclosure

> **Disclosure — AI-Assisted Development:**  
> AI / LLMs were used in the development of this tool. I'm a developer by trade and worked on this with an LLM in my free time alongside testing and polish. Included here for transparency — the full source, build script, and tests are open to inspect.
