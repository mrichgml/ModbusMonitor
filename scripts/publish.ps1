#!/usr/bin/env pwsh
<#
.SYNOPSIS
  Publish single-file self-contained ModbusMonitor builds.

.PARAMETER Rid
  Runtime identifier. Defaults to both win-x64 and linux-x64.
#>
param(
    [string[]]$Rid = @("win-x64", "linux-x64")
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src/ModbusMonitor.App/ModbusMonitor.App.csproj"
$outRoot = Join-Path $root "artifacts/publish"

foreach ($runtime in $Rid) {
    $outDir = Join-Path $outRoot $runtime
    Write-Host "Publishing $runtime → $outDir" -ForegroundColor Cyan
    dotnet publish $project `
        -c Release `
        -r $runtime `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $outDir
    if ($LASTEXITCODE -ne 0) {
        throw "Publish failed for $runtime"
    }

    Get-ChildItem $outDir -Filter "*.pdb" -ErrorAction SilentlyContinue | Remove-Item -Force
}

Write-Host "Done. Outputs under $outRoot" -ForegroundColor Green
Get-ChildItem $outRoot -Recurse -File | Select-Object FullName, @{N = "MB"; E = { [math]::Round($_.Length / 1MB, 1) } }
