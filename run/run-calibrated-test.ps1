# run-calibrated-test.ps1 - reruns one of the calibrated tests V2b-4, V2b-5, V2b-6, V2b-6b or V2b-6c exactly as registered:
# calibration (population values + replicate frequencies), Part B intervals, then the 20-seed main run with scoring.
# All five share one interface: Calibrate(calPath), PartB(calPath), Run(20, csvPrefix, calPath).
# Usage: powershell -NoProfile -File run-calibrated-test.ps1 -Test 2b4|2b5|2b6|2b6b|2b6c [-OutDir <folder>]
#        (default OutDir: theseus\rerun\v<Test>; the registered results in theseus\ are never overwritten)
param([Parameter(Mandatory = $true)][ValidateSet("2b4", "2b5", "2b6", "2b6b", "2b6c")][string]$Test, [string]$OutDir = "")
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutDir -eq "") { $OutDir = Join-Path $code ("rerun\v" + $Test) }
New-Item -ItemType Directory -Force $OutDir | Out-Null
[Environment]::CurrentDirectory = $OutDir; Set-Location $OutDir
$type = "Virtualization" + $Test; $stem = "virtualization" + $Test
Add-Type -Path (Join-Path $code ($type + ".cs"))
$t = [Type]$type
$cal = Join-Path $OutDir ($stem + "_calibration.csv")
$sw = [Diagnostics.Stopwatch]::StartNew()
$c = $t::Calibrate($cal)
("{0} calibration, rerun {1} UTC, {2:F0} s`r`n{3}" -f $type, [DateTime]::UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), $sw.Elapsed.TotalSeconds, $c) | Out-File -Encoding utf8 (Join-Path $OutDir ($stem + "_calibration.txt"))
$t::PartB($cal) | Out-File -Encoding utf8 (Join-Path $OutDir ($stem + "_partB.md"))
$sw.Restart()
$r = $t::Run(20, (Join-Path $OutDir ($stem + "_perseed")), $cal)
("{0} main run, rerun {1} UTC, {2:F0} s`r`n{3}" -f $type, [DateTime]::UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), $sw.Elapsed.TotalSeconds, $r) | Out-File -Encoding utf8 (Join-Path $OutDir ($stem + "_results.txt"))
"$type done -> $OutDir"
