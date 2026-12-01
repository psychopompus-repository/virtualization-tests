# run-v2b3.ps1 - reruns test V2b-3 (a push across the boundary: goal vs double well) as registered after Amendment 1:
# calibration v2, Part B, the primary readout (b = 0) and the secondary readout (median boundary) on the same seeds.
# Calibration v1 used the pre-amendment code (median boundary in the matching); the current file is post-amendment,
# so v1 is not reproduced here (its output is kept in ..\virtualization2b3_calibration_v1.txt/.csv).
# Code: ..\Virtualization2b.cs + ..\Virtualization2b3.cs. Predictions: ..\virtualization2b3_predictions.md.
# Original outputs: ..\virtualization2b3_calibration_v2.txt, ..\virtualization2b3_calibration.csv, ..\virtualization2b3_results.txt,
#                   ..\virtualization2b3_perseed_G*.csv and ..\virtualization2b3_perseed_median_G*.csv. About 5 minutes.
# Usage: powershell -NoProfile -File run-v2b3.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2b3)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2b3" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path @((Join-Path $code "Virtualization2b.cs"), (Join-Path $code "Virtualization2b3.cs"))
$cal = Join-Path $OutDir "virtualization2b3_calibration.csv"
[Virtualization2b3]::Calibrate($cal) | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b3_calibration_v2.txt")
[Virtualization2b3]::PartB($cal) | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b3_partB.md")
$p = [Virtualization2b3]::Run(20, (Join-Path $OutDir "virtualization2b3_perseed"), $cal, $false)
$m = [Virtualization2b3]::Run(20, (Join-Path $OutDir "virtualization2b3_perseed_median"), $cal, $true)
($p + "`r`n################ SECONDARY READOUT ################`r`n" + $m) | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b3_results.txt")
"V2b-3 done -> $OutDir"
