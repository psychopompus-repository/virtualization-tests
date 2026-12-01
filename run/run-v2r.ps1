# run-v2r.ps1 - reruns test V2R (V2's frozen learner and readout in a changed world; SeedSalt 5003).
# Code: ..\Virtualization2.cs (UseV2R). Predictions: ..\virtualization2R_predictions.md. Original output: ..\virtualization2R_results.txt
# Run in its own PowerShell process: UseV2R() changes static settings of the Virtualization2 type.
# Usage: powershell -NoProfile -File run-v2r.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2r)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2r" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization2.cs")
$out = [Virtualization2]::RunV2R(20)
$out | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2R_results.txt")
"V2R done -> $OutDir"
