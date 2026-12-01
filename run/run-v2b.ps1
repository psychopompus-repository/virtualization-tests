# run-v2b.ps1 - reruns test V2b (goal versus mood, by pushes) as registered.
# Code: ..\Virtualization2b.cs. Predictions: ..\virtualization2b_predictions.md.
# Original outputs: ..\virtualization2b_validation.txt, ..\virtualization2b_results.txt, ..\virtualization2b_perseed.csv
# Usage: powershell -NoProfile -File run-v2b.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2b)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2b" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path (Join-Path $code "Virtualization2b.cs")
$v = [Virtualization2b]::Validate()
$v | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b_validation.txt")
$r = [Virtualization2b]::Run(20, (Join-Path $OutDir "virtualization2b_perseed.csv"))
$r | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2b_results.txt")
"V2b done -> $OutDir"
