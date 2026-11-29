[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host '=== 1. Build (AnyCPU) ==='
& (Join-Path $root 'build.ps1')
$exe = Join-Path $root 'dist\MicGuard.exe'

$arch = [System.Reflection.AssemblyName]::GetAssemblyName($exe).ProcessorArchitecture.ToString()
if ($arch -ne 'MSIL') {
    throw "Expected ProcessorArchitecture=MSIL (AnyCPU), got $arch"
}
Write-Host "PASS: AnyCPU metadata verified ($arch)"

Write-Host '=== 2. --help ==='
$helpOut = (& $exe --help | Out-String)
if ($LASTEXITCODE -ne 0) { throw "--help failed ($LASTEXITCODE)" }
if ($helpOut -notmatch '--disable-exclusive' -or $helpOut -notmatch '--version') {
    throw '--help output missing expected flags'
}
Write-Host 'PASS: --help'

Write-Host '=== 3. --version ==='
$verOut = (& $exe --version | Out-String).Trim()
if ($LASTEXITCODE -ne 0) { throw "--version failed ($LASTEXITCODE)" }
if ($verOut -notmatch '^MicGuard 1\.1\.1 \(') {
    throw "Unexpected --version output: $verOut"
}
Write-Host "PASS: --version ($verOut)"

Write-Host '=== 4. --list-devices ==='
$listOut = (& $exe --list-devices | Out-String)
if ($LASTEXITCODE -ne 0) { throw "--list-devices failed ($LASTEXITCODE)" }
if ($listOut -notmatch 'Capture Devices' -or $listOut -notmatch 'Render Devices') {
    throw '--list-devices output missing Capture/Render sections'
}
Write-Host 'PASS: --list-devices'

Write-Host '=== 5. Config serialization & reload smoke test (isolated TEMP APPDATA) ==='
$tmpAppData = Join-Path $env:TEMP ("micguard-test-" + [guid]::NewGuid().ToString('N'))
New-Item -Path $tmpAppData -ItemType Directory -Force | Out-Null
$origAppData = $env:APPDATA
try {
    $env:APPDATA = $tmpAppData
    $null = (& $exe --enforce | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "--enforce (create) failed in isolated APPDATA ($LASTEXITCODE)" }
    $cfgPath = Join-Path $tmpAppData 'MicGuard\config.json'
    if (-not (Test-Path -LiteralPath $cfgPath -PathType Leaf)) {
        throw "Expected config.json at $cfgPath"
    }
    $rawCfg = Get-Content -LiteralPath $cfgPath -Raw
    if (($rawCfg -split "\r?\n").Count -lt 5 -or $rawCfg -notmatch '(?m)^  "Enabled": true,') {
        throw "Expected indented multi-line config.json, got:`n$rawCfg"
    }
    $cfg = $rawCfg | ConvertFrom-Json
    if ($cfg.DefaultTargetPercent -ne 100) {
        throw "Expected DefaultTargetPercent=100, got $($cfg.DefaultTargetPercent)"
    }
    $null = (& $exe --enforce | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "--enforce (reload) failed in isolated APPDATA ($LASTEXITCODE)" }
    Write-Host 'PASS: config write & reload round-trip'
}
finally {
    $env:APPDATA = $origAppData
    Remove-Item -LiteralPath $tmpAppData -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host '=== 6. 32-bit (x86 WOW64) build & smoke test ==='
$tmpX86Dir = Join-Path $env:TEMP ("micguard-x86-" + [guid]::NewGuid().ToString('N'))
$tmpX86AppData = Join-Path $tmpX86Dir 'appdata'
$tmpX86Exe = Join-Path $tmpX86Dir 'MicGuard.x86.exe'
New-Item -Path $tmpX86AppData -ItemType Directory -Force | Out-Null
$origAppData = $env:APPDATA
try {
    & (Join-Path $root 'build.ps1') -Platform x86 -OutPath $tmpX86Exe
    $x86Arch = [System.Reflection.AssemblyName]::GetAssemblyName($tmpX86Exe).ProcessorArchitecture.ToString()
    if ($x86Arch -ne 'X86') {
        throw "Expected X86 build architecture, got $x86Arch"
    }

    $x86VerOut = (& $tmpX86Exe --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { throw "x86 --version failed ($LASTEXITCODE)" }
    if ($x86VerOut -notmatch '32-bit') {
        throw "Expected 32-bit in x86 --version output, got: $x86VerOut"
    }

    $x86ListOut = (& $tmpX86Exe --list-devices | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "x86 --list-devices failed ($LASTEXITCODE)" }
    if ($x86ListOut -notmatch 'Capture Devices' -or $x86ListOut -notmatch 'Render Devices') {
        throw 'x86 --list-devices output missing Capture/Render sections'
    }

    $env:APPDATA = $tmpX86AppData
    $null = (& $tmpX86Exe --enforce | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "x86 --enforce failed ($LASTEXITCODE)" }
    Write-Host "PASS: 32-bit WOW64 smoke test ($x86VerOut)"
}
finally {
    $env:APPDATA = $origAppData
    Remove-Item -LiteralPath $tmpX86Dir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host 'ALL SMOKE TESTS PASSED.'
