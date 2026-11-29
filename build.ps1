[CmdletBinding()]
param(
    [switch]$Install,
    [string]$InstallDir = (Join-Path $env:USERPROFILE '.local\bin'),
    [string]$CscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not (Test-Path -LiteralPath $CscPath -PathType Leaf)) {
    throw "C# compiler not found at: $CscPath"
}

$distDir = Join-Path $root 'dist'
if (-not (Test-Path -LiteralPath $distDir -PathType Container)) {
    New-Item -Path $distDir -ItemType Directory -Force | Out-Null
}

$outExe = Join-Path $distDir 'MicGuard.exe'
$manifest = Join-Path $root 'src\app.manifest'
$sources = Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object { $_.FullName }
if (-not $sources -or $sources.Count -eq 0) {
    throw 'No .cs source files found under src\.'
}

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/warn:4',
    '/warnaserror+',
    "/win32manifest:$manifest",
    "/out:$outExe",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll'
) + $sources

& $CscPath @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

$fi = Get-Item -LiteralPath $outExe
Write-Host ("Built {0} ({1:N1} KB)" -f $fi.FullName, ($fi.Length / 1KB))

if ($Install) {
    if (-not (Test-Path -LiteralPath $InstallDir -PathType Container)) {
        New-Item -Path $InstallDir -ItemType Directory -Force | Out-Null
    }
    $targetExe = Join-Path $InstallDir 'MicGuard.exe'
    Copy-Item -LiteralPath $outExe -Destination $targetExe -Force
    Write-Host "Installed $targetExe"
}
