#!/usr/bin/env pwsh
<#
.SYNOPSIS
  Publish the Windows build and compile the installer that upgrades a previous install.

.PARAMETER Version
  Product version written into the installer. Defaults to the Version in Directory.Build.props, or 1.0.0.
#>
param(
    [string]$Version
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($Version)) {
    $props = Join-Path $root "Directory.Build.props"
    $match = Select-String -Path $props -Pattern "<Version>([^<]+)</Version>" | Select-Object -First 1
    $Version = if ($match) { $match.Matches[0].Groups[1].Value } else { "1.0.0" }
}

& (Join-Path $PSScriptRoot "publish.ps1") -Rid win-x64
if ($LASTEXITCODE -ne 0) {
    throw "Publish failed."
}

$exe = Join-Path $root "artifacts/publish/win-x64/ModbusMonitor.App.exe"
if (-not (Test-Path $exe)) {
    throw "Published executable was not found: $exe"
}

$makensis = Get-Command makensis -ErrorAction SilentlyContinue
if (-not $makensis) {
    $candidates = @(
        "${env:ProgramFiles(x86)}\NSIS\makensis.exe",
        "$env:ProgramFiles\NSIS\makensis.exe"
    )
    $found = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $found) {
        throw "makensis was not found. Install NSIS and run this script again."
    }
    $makensisPath = $found
} else {
    $makensisPath = $makensis.Source
}

$outDir = Join-Path $root "artifacts/installer"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$script = Join-Path $root "installer/ModbusMonitor.nsi"
Push-Location (Join-Path $root "installer")
try {
    & $makensisPath "-DPRODUCT_VERSION=$Version" $script
    if ($LASTEXITCODE -ne 0) {
        throw "Installer compile failed."
    }
} finally {
    Pop-Location
}
if ($LASTEXITCODE -ne 0) {
    throw "Installer compile failed."
}

Get-ChildItem $outDir -Filter "ModbusMonitor-Setup-*.exe" | Select-Object FullName, @{N = "MB"; E = { [math]::Round($_.Length / 1MB, 1) } }
