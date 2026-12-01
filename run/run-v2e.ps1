# run-v2e.ps1 - reruns test V2E (the readout without a model: KSG information estimates) as registered.
# Code: ..\Virtualization2.cs + ..\Virtualization2E.cs. Predictions: ..\virtualization2E_predictions.md.
# Original outputs: ..\virtualization2E_validation.txt, ..\virtualization2E_results.txt, ..\virtualization2E_perseed.csv
# The main run takes about 15-20 minutes.
# Usage: powershell -NoProfile -File run-v2e.ps1 [-OutDir <folder>]   (default: theseus\rerun\v2e)
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code "rerun\v2e" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
Add-Type -Path @((Join-Path $code "Virtualization2.cs"), (Join-Path $code "Virtualization2E.cs"))
$v = [Virtualization2E]::Validate()
$v | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2E_validation.txt")
$r = [Virtualization2E]::Run(20, (Join-Path $OutDir "virtualization2E_perseed.csv"))
$r | Out-File -Encoding utf8 (Join-Path $OutDir "virtualization2E_results.txt")
"V2E done -> $OutDir"
