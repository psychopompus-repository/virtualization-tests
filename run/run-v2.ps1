# run-v2.ps1 - reruns test V2 (one learner, one readout, six sources) exactly as registered.
# Code: ..\Virtualization2.cs. Predictions: ..\virtualization2_predictions.md. Original output: ..\virtualization2_results.txt
# Usage: powershell -NoProfile -File run-v2.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization2.cs")
$out = [Virtualization2]::RunV2(20)
$out | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2_results.txt")
"V2 done -> $OutDir"
