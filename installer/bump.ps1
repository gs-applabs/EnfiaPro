# Αύξηση έκδοσης στο EnfiaPro.csproj:  bump.ps1 -Kind patch|minor|major
param([string]$Kind = "patch", [string]$Proj = "$PSScriptRoot\..\EnfiaPro.csproj")
$t = Get-Content $Proj -Raw -Encoding UTF8
if ($t -notmatch '<Version>(\d+)\.(\d+)\.(\d+)</Version>') { Write-Host "Δεν βρέθηκε <Version> στο csproj"; exit 1 }
$a = [int]$Matches[1]; $b = [int]$Matches[2]; $c = [int]$Matches[3]
switch ($Kind) { "major" { $a++; $b = 0; $c = 0 } "minor" { $b++; $c = 0 } default { $c++ } }
$n = "$a.$b.$c"
$t = $t -replace '<Version>[\d.]+</Version>', "<Version>$n</Version>"
[System.IO.File]::WriteAllText((Resolve-Path $Proj), $t, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Νέα έκδοση: $n  - προσθέστε εγγραφή στο Data\docs\changelog.md"
