# run-v2b2.ps1 - reruns test V2b-2 (the long-past window M_W) as registered: calibration at G = 0.6, 1.0, 1.5,
# then the main run at G = 0.6 and 1.5 (Run2 with minFlag800 = 5, minFlag1600 = 3, as in the original run).
# Code: ..\Virtualization2b.cs. Predictions: ..\virtualization2b2_predictions.md.
# Original outputs: ..\virtualization2b2_calibration.txt, ..\virtualization2b2_results.txt, ..\virtualization2b2_perseed_G0.6/1.5.csv
# Usage: powershell -NoProfile -File run-v2b2.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2b2)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2b2" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization2b.cs")
$cal = [Virtualization2b]::Calibrate()
foreach ($g in 1.0, 1.5) { [Virtualization2b]::Gt = $g; $cal += "`r`nTarget size G = $g`r`n" + [Virtualization2b]::Calibrate() }
$cal | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b2_calibration.txt")
$out = ""
foreach ($g in 0.6, 1.5) {
  [Virtualization2b]::Gt = $g
  $out += "`r`n===== Target size G = $g =====`r`n" + [Virtualization2b]::Run2(20, (Join-Path $OutDir ("virtualization2b2_perseed_G" + $g + ".csv")), 5, 3)
}
[Virtualization2b]::Gt = 0.6
$out | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b2_results.txt")
"V2b-2 done -> $OutDir"
