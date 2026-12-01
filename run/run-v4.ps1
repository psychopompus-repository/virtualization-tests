# run-v4.ps1 - reruns test V4 parts (d) fixed point vs tower and (e) forced opacity, as registered,
# then the exploratory longer runs of (d) (not pre-registered; reported as such in thesis section 7).
# Code: ..\Virtualization4.cs. Predictions: ..\virtualization4_predictions.md. Original output: ..\virtualization4_results.txt
# Usage: powershell -NoProfile -File run-v4.ps1 [-OutDir <folder>]   (default: theseus\rerun\v4)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v4" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization4.cs")
$out = [Virtualization4]::RunAll(20)
$out | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization4_results.txt")
$ex = [Virtualization4]::ExploreSingle(20)
("Exploratory, not pre-registered:`r`n" + $ex) | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization4_exploratory.txt")
"V4 done -> $OutDir"
