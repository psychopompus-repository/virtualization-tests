# run-v1.ps1 - reruns test V1 (resolution of a virtualization vs data) exactly as registered.
# Code: ..\Virtualization.cs. Predictions: ..\virtualization_predictions.md. Original output: ..\virtualization_results.txt
# Usage: powershell -NoProfile -File run-v1.ps1 [-OutDir <folder>]   (default: theseus\rerun\v1; the registered results are never overwritten)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v1" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization.cs")
$out = [Virtualization]::RunV1(20)
$out | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization_results.txt")
"V1 done -> $OutDir"
