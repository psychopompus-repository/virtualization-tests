# run-all.ps1 - reruns every virtualization test, each in its own PowerShell process (Add-Type cannot reload a type,
# and V2R and V2b-2 change static settings), into theseus\rerun\ by default. Total time: roughly 30 minutes, mostly V2E.
# Then compares every rerun output with the registered original (see compare-rerun.ps1).
# Usage: powershell -NoProfile -File run-all.ps1 [-OutRoot <folder>] [-Skip v2e,v2b3]
param([string]$OutRoot = "", [string[]]$Skip = @())
$ErrorActionPreference = "Stop"
$code = Split-Path -Parent $PSScriptRoot
if ($OutRoot -eq "") { $OutRoot = Join-Path $code "rerun" }
$plan = @(
  @{ n = "v1";   f = "run-v1.ps1";   a = @() },
  @{ n = "v2";   f = "run-v2.ps1";   a = @() },
  @{ n = "v2r";  f = "run-v2r.ps1";  a = @() },
  @{ n = "v4";   f = "run-v4.ps1";   a = @() },
  @{ n = "v2e";  f = "run-v2e.ps1";  a = @() },
  @{ n = "v2b";  f = "run-v2b.ps1";  a = @() },
  @{ n = "v2b2"; f = "run-v2b2.ps1"; a = @() },
  @{ n = "v2b3"; f = "run-v2b3.ps1"; a = @() },
  @{ n = "v2b4"; f = "run-calibrated-test.ps1"; a = @("-Test", "2b4") },
  @{ n = "v2b5"; f = "run-calibrated-test.ps1"; a = @("-Test", "2b5") },
  @{ n = "v2b6"; f = "run-calibrated-test.ps1"; a = @("-Test", "2b6") },
  @{ n = "v2b6b"; f = "run-calibrated-test.ps1"; a = @("-Test", "2b6b") },
  @{ n = "v2b6c"; f = "run-calibrated-test.ps1"; a = @("-Test", "2b6c") }
)
foreach ($p in $plan) {
  if ($Skip -contains $p.n) { "skip $($p.n)"; continue }
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $args2 = @("-NoProfile", "-File", (Join-Path $PSScriptRoot $p.f)) + $p.a + @("-OutDir", (Join-Path $OutRoot $p.n))
  & powershell.exe @args2
  "{0}: {1:F0} s" -f $p.n, $sw.Elapsed.TotalSeconds
}
& powershell.exe -NoProfile -File (Join-Path $PSScriptRoot "compare-rerun.ps1") -OutRoot $OutRoot
