# AGENTS.md — MicGuard

Lightweight Windows-only native `.NET 4.0+` `AnyCPU` tray utility + CLI locking mic input volumes via CoreAudio `IAudioEndpointVolumeCallback` and disabling Windows Audio Exclusive Mode (`PKEY_AudioEndpoint` `,3`/`,4`).

---

## 1. Token-Efficiency & Reuse Rules (PRIORITY #1)

1. **Read `.cache/` FIRST**: Open `.cache/codebase_index.md` before scanning `src/` or build scripts.
2. **Scope searches strictly**: Search only inside `src/`, `.cache/`, `build.ps1`, and `test.ps1`. `.ignore` excludes `dist/` and `docs/*.jpg` from blind scans.
3. **Read targeted line ranges**: Use exact `sym:Line` ranges from `.cache/codebase_index.md` or `rg` hits; skip full-file reads unless `< 200` lines.
4. **Reuse Before Creating**: Check **Shared Helpers** in `.cache/codebase_index.md` (`CoreAudio`, `ConfigStore`) before adding helpers. Always reuse `CoreAudio.SummarizeExclusiveResults`, `CoreAudio.DisableExclusiveModeForFlow`, `CoreAudio.TryEnforceEndpoint`, `CoreAudio.ReleaseCom`, and `AppConfig.Clone`.
5. **Batch parallel calls**: Group independent reads, searches, and edits in one turn; never repeat unchanged reads.
6. **Refresh cache after source edits**: Run `python tools/refresh_cache.py`. Update `.cache/runtime_limits.md` when COM, threading, manifest, or compiler rules change.

## 2. Cache Index

| Cache File | Purpose | Open When |
|---|---|---|
| `.cache/codebase_index.md` | Module map, exports (`sym:Line`), **Shared Helpers**, **Duplicate Radar** | **Start of every code/audit task** |
| `.cache/runtime_limits.md` | C# 5 / `.NET 4.0` ceiling, x86 COM ABI, threading/COM/GDI & Session-0 rules | Editing CoreAudio, engine callbacks, config I/O, or UI |

## 3. Build, Test & Hard Invariants

- **Test (non-destructive 64-bit AnyCPU + 32-bit WOW64):** `.\test.ps1`
- **Build & Install:** `.\build.ps1` (`-Install` stops/overwrites `%USERPROFILE%\.local\bin\MicGuard.exe`; stop Session-1 tray first, never launch tray from Session 0).
- **Refresh Cache:** `python tools/refresh_cache.py`
- **Hard Invariants:**
  - Strict **C# 5** syntax + **`.NET Framework 4.0`** APIs only under `/warn:4 /warnaserror+` (`/platform:anycpu`).
  - Keep `MicGuard.exe` **100% offline** (no HTTP requests or subprocess auto-updaters) and atomic on `config.json` writes.
  - Keep `test.ps1` non-destructive (isolated `%TEMP%` `APPDATA` for `--enforce`).
