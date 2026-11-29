[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host '=== 1. Build ==='
& (Join-Path $root 'build.ps1')
$exe = Join-Path $root 'dist\MicGuard.exe'

Write-Host '=== 2. --help ==='
$helpOut = (& $exe --help | Out-String)
if ($LASTEXITCODE -ne 0) { throw "--help failed ($LASTEXITCODE)" }
if ($helpOut -notmatch '--disable-exclusive') {
    throw '--help output missing expected flags'
}
Write-Host 'PASS: --help'

Write-Host '=== 3. --list-devices ==='
$listOut = (& $exe --list-devices | Out-String)
if ($LASTEXITCODE -ne 0) { throw "--list-devices failed ($LASTEXITCODE)" }
if ($listOut -notmatch 'Capture Devices' -or $listOut -notmatch 'Render Devices') {
    throw '--list-devices output missing Capture/Render sections'
}
Write-Host 'PASS: --list-devices'

Write-Host '=== 4. Config serialization smoke test (isolated TEMP APPDATA) ==='
$tmpAppData = Join-Path $env:TEMP ("micguard-test-" + [guid]::NewGuid().ToString('N'))
New-Item -Path $tmpAppData -ItemType Directory -Force | Out-Null
$origAppData = $env:APPDATA
try {
    $env:APPDATA = $tmpAppData
    $null = (& $exe --enforce | Out-String)
    if ($LASTEXITCODE -ne 0) { throw "--enforce failed in isolated APPDATA ($LASTEXITCODE)" }
    $cfgPath = Join-Path $tmpAppData 'MicGuard\config.json'
    if (-not (Test-Path -LiteralPath $cfgPath -PathType Leaf)) {
        throw "Expected config.json at $cfgPath"
    }
    $cfg = Get-Content -LiteralPath $cfgPath -Raw | ConvertFrom-Json
    if ($cfg.DefaultTargetPercent -ne 100) {
        throw "Expected DefaultTargetPercent=100, got $($cfg.DefaultTargetPercent)"
    }
    Write-Host 'PASS: config round-trip'
}
finally {
    $env:APPDATA = $origAppData
    Remove-Item -LiteralPath $tmpAppData -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host 'ALL SMOKE TESTS PASSED.'
