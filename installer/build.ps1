# Χρήση:  powershell -ExecutionPolicy Bypass -File installer\build.ps1
# Απαιτεί: .NET 10 SDK και Inno Setup 6.1+ (ISCC.exe). Το Greek.isl (πλήρης ελληνική μετάφραση) βρίσκεται δίπλα στο .iss.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$ver  = ([xml](Get-Content "$root\EnfiaPro.csproj")).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

Remove-Item "$root\publish" -Recurse -Force -ErrorAction SilentlyContinue
# Framework-dependent (μικρό αρχείο· το runtime κατεβαίνει από τον installer αν λείπει)
dotnet publish "$root\EnfiaPro.csproj" -c Release -r win-x64 --self-contained false -o "$root\publish"

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $iscc)) { $iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" }
if (-not (Test-Path $iscc)) { $iscc = "$env:ProgramFiles\Inno Setup 6\ISCC.exe" }
& $iscc "/DAppVersion=$ver" "$root\installer\EnfiaPro.iss"
Write-Host "Έτοιμο: installer\output\EnfiaPro-Setup-$ver.exe"

# Εναλλακτικά (χωρίς καμία προαπαίτηση, ~70 MB): self-contained
#   dotnet publish -c Release -r win-x64 --self-contained true -o publish
