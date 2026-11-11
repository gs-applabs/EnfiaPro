# Χρήση:  powershell -File installer\build.ps1   (δεν χρειάζεται -ExecutionPolicy Bypass αν το script είναι τοπικό αρχείο)
# Απαιτεί: .NET 10 SDK και Inno Setup 7 (ή 6.1+) (ISCC.exe). Το Greek.isl (πλήρης ελληνική μετάφραση) βρίσκεται δίπλα στο .iss.
# Παράγει: installer\output\EnfiaPro-Setup-<έκδοση>.exe  και  release\<έκδοση>-assets\ (installer + .sha256, τοπικά — ΔΕΝ δημοσιεύεται τίποτα).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$ver  = ([xml](Get-Content "$root\EnfiaPro.csproj")).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

Remove-Item "$root\publish" -Recurse -Force -ErrorAction SilentlyContinue
# Framework-dependent (μικρό αρχείο· το runtime κατεβαίνει από τον installer αν λείπει)
dotnet publish "$root\EnfiaPro.csproj" -c Release -r win-x64 --self-contained false -o "$root\publish" -m:1 -p:UseSharedCompilation=false -nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$iscc = $null
foreach ($c in @("$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe", "$env:ProgramFiles\Inno Setup 7\ISCC.exe",
                 "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe")) { if (Test-Path $c) { $iscc = $c; break } }
if (-not $iscc) { throw "Inno Setup (ISCC.exe) not found" }
& $iscc "/DAppVersion=$ver" "$root\installer\EnfiaPro.iss"
if ($LASTEXITCODE -ne 0) { throw "ISCC failed" }
Write-Host "Έτοιμο: installer\output\EnfiaPro-Setup-$ver.exe"

# release\<έκδοση>-assets: installer + .sha256 (μορφή «hash *αρχείο»)
$assets = Join-Path $root "release\$ver-assets"; New-Item -ItemType Directory $assets -Force | Out-Null
$exe = Join-Path $assets "EnfiaPro-Setup-$ver.exe"; Copy-Item "$root\installer\output\EnfiaPro-Setup-$ver.exe" $exe -Force
$h = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()
[System.IO.File]::WriteAllText("$exe.sha256", "$h *EnfiaPro-Setup-$ver.exe`n")
Write-Host "Assets: $assets  (SHA-256 $h)"

# Εναλλακτικά (χωρίς καμία προαπαίτηση, ~70 MB): self-contained
#   dotnet publish -c Release -r win-x64 --self-contained true -o publish
