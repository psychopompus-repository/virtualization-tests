# compare-rerun.ps1 - compares every rerun output with the registered original in theseus\.
# CSV files must be byte-identical. Text files are compared line by line after normalizing line endings and dropping
# empty lines and the lines that carry run times (any line containing "UTC" or " took ", and V2E's hand-added
# "Integration check" note). Part B tables are compared with the rows pasted into each predictions file.
# Writes compare-report.txt in OutRoot and prints it.
# Usage: powershell -NoProfile -File compare-rerun.ps1 [-OutRoot <folder>]
param([string]$OutRoot = "")
$code = Split-Path -Parent $PSScriptRoot
if ($OutRoot -eq "") { $OutRoot = Join-Path $code "rerun" }
function Get-Lines([string]$path) {
  (Get-Content $path -Encoding UTF8) | ForEach-Object { $_.TrimEnd() } |
    Where-Object { $_ -ne "" -and $_ -notmatch "UTC" -and $_ -notmatch " took " -and $_ -notmatch "^Integration check" }
}
$report = New-Object System.Collections.Generic.List[string]
$report.Add("Rerun comparison, " + [DateTime]::UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC. Rerun root: $OutRoot")
$nSame = 0; $nDiff = 0; $nMissing = 0
foreach ($dir in Get-ChildItem $OutRoot -Directory | Sort-Object Name) {
  foreach ($f in Get-ChildItem $dir.FullName -File | Sort-Object Name) {
    if ($f.Name -like "*_partB.md") {
      $stem = $f.Name -replace "_partB\.md$", ""
      $pred = Join-Path $code ($stem + "_predictions.md")
      $a = (Get-Content $f.FullName -Encoding UTF8) | Where-Object { $_ -match '^\| [01]\.[56] \| [A-Z]' }
      $b = (Get-Content $pred -Encoding UTF8) | Where-Object { $_ -match '^\| [01]\.[56] \| [A-Z]' }
      if ($a.Count -gt 0 -and $null -eq (Compare-Object $a $b -SyncWindow 0)) { $report.Add("SAME      $($dir.Name)\$($f.Name)  (= the $($a.Count) Part B rows in $stem" + "_predictions.md)"); $nSame++ }
      else { $report.Add("DIFFERENT $($dir.Name)\$($f.Name)  (Part B rows differ from $stem" + "_predictions.md)"); $nDiff++ }
      continue
    }
    $orig = Join-Path $code $f.Name
    if (-not (Test-Path $orig)) { $report.Add("NO ORIG   $($dir.Name)\$($f.Name)"); $nMissing++; continue }
    if ($f.Extension -eq ".csv") {
      if ((Get-FileHash $f.FullName).Hash -eq (Get-FileHash $orig).Hash) { $report.Add("IDENTICAL $($dir.Name)\$($f.Name)"); $nSame++ }
      else { $report.Add("DIFFERENT $($dir.Name)\$($f.Name)  (bytes differ)"); $nDiff++ }
    } else {
      $a = @(Get-Lines $f.FullName); $b = @(Get-Lines $orig)
      $diff = Compare-Object $a $b -SyncWindow 0
      if ($null -eq $diff) { $report.Add("SAME      $($dir.Name)\$($f.Name)  ($($a.Count) lines)"); $nSame++ }
      else {
        $k = 0; while ($k -lt [Math]::Min($a.Count, $b.Count) -and $a[$k] -eq $b[$k]) { $k++ }
        $report.Add("DIFFERENT $($dir.Name)\$($f.Name)  (first difference at content line $($k + 1): rerun '" + ($(if ($k -lt $a.Count) { $a[$k] } else { "<end>" })) + "' vs original '" + ($(if ($k -lt $b.Count) { $b[$k] } else { "<end>" })) + "')"); $nDiff++
      }
    }
  }
}
$report.Add("Totals: $nSame same or identical, $nDiff different, $nMissing without an original.")
$report | Out-File -Encoding utf8 (Join-Path $OutRoot "compare-report.txt")
$report
