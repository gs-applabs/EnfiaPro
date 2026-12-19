# Χρήση:  powershell -File installer\build.ps1   (δεν χρειάζεται -ExecutionPolicy Bypass αν το script είναι τοπικό αρχείο)
# Απαιτεί: .NET 11 SDK και Inno Setup 7 (ή 6.1+) (ISCC.exe). Το Greek.isl (πλήρης ελληνική μετάφραση) βρίσκεται δίπλα στο .iss.
# Παράγει: installer\output\EnfiaPro-Setup-<έκδοση>.exe  και  release\<έκδοση>-assets\ (installer + .sha256, τοπικά — ΔΕΝ δημοσιεύεται τίποτα).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$ver  = ([xml](Get-Content "$root\EnfiaPro.csproj")).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

Remove-Item "$root\publish" -Recurse -Force -ErrorAction SilentlyContinue
# Framework-dependent (μικρό αρχείο· το runtime κατεβαίνει από τον installer αν λείπει)
dotnet publish "$root\EnfiaPro.csproj" -c Release -r win-x64 --self-contained false -o "$root\publish" -m:1 -p:UseSharedCompilation=false -nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# Do not package a stale or incompatible publish tree. The project already verifies
# the approved input pin; independently verify the actual files about to be shipped.
$published = Join-Path $root 'publish'
foreach ($name in @('EnfiaPro.exe','EnfiaPro.dll','EnfiaPro.runtimeconfig.json','Opsis.UI.Wpf.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $published $name) -PathType Leaf)) {
        throw "Missing published payload: $name"
    }
}
$config = Get-Content -LiteralPath (Join-Path $published 'EnfiaPro.runtimeconfig.json') -Raw | ConvertFrom-Json
$frameworks = @($config.runtimeOptions.frameworks) + @($config.runtimeOptions.framework)
$desktop = @($frameworks | Where-Object { $_ -and $_.name -eq 'Microsoft.WindowsDesktop.App' })
if ($config.runtimeOptions.tfm -ne 'net11.0' -or $desktop.Count -ne 1 -or
    -not ([string]$desktop[0].version).StartsWith('11.0.')) {
    throw 'Refusing installer: published payload must target .NET 11 Windows Desktop.'
}
# Files the installer may overwrite; it backs exactly these up so a failed upgrade can be undone.
$manifest = @(Get-ChildItem -LiteralPath $published -Recurse -File | ForEach-Object { $_.FullName.Substring($published.Length + 1) } | Sort-Object)
[IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'rollback-manifest.txt'), [string[]]$manifest, [Text.UTF8Encoding]::new($true))
$sourceUi = Join-Path $root 'libs/Opsis.UI.Wpf.dll'
$shippedUi = Join-Path $published 'Opsis.UI.Wpf.dll'
$sourceHash = (Get-FileHash -LiteralPath $sourceUi -Algorithm SHA256).Hash
$shippedHash = (Get-FileHash -LiteralPath $shippedUi -Algorithm SHA256).Hash
if ($sourceHash -ne $shippedHash) { throw 'Refusing installer: deployed WPF DLL differs from pinned input.' }
$identity = [Reflection.AssemblyName]::GetAssemblyName($shippedUi)
if ($identity.Name -ne 'Opsis.UI.Wpf' -or $identity.Version.ToString() -ne '0.6.1.0') {
    throw 'Refusing installer: unexpected WPF assembly identity.'
}
Write-Host "Verified publish payload: .NET 11 WindowsDesktop / WPF ABI 0.6.1.0 / SHA256 $shippedHash"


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
